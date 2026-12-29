// SAM-toolbox89 - températures et utilisation de la carte graphique.
// Carte graphique : lue directement dans Windows. Processeur : Windows ne donne pas de valeur fiable,
// elle est lue dans LibreHardwareMonitor s'il est ouvert avec son serveur web local.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace SamToolbox
{
    class Mesures
    {
        public double TempCpu = double.NaN, TempGpu = double.NaN;
        public int ChargeGpu = -1;
        public string NomGpu = "";
        public bool LhmOuvert; // LibreHardwareMonitor est lancé
    }

    static partial class InfosPC
    {
        static partial void MesuresDeTest(ref Mesures m);

        [StructLayout(LayoutKind.Sequential)]
        struct Adaptateur { public uint Poignee, LuidBas; public int LuidHaut; public uint Sources; public int Precis; }
        [StructLayout(LayoutKind.Sequential)]
        struct ListeAdaptateurs { public uint Nombre; public IntPtr Adresse; }
        [StructLayout(LayoutKind.Sequential)]
        struct Question { public uint Poignee; public int Type; public IntPtr Donnees; public uint Taille; }

        [DllImport("gdi32.dll")] static extern int D3DKMTEnumAdapters2(ref ListeAdaptateurs l);
        [DllImport("gdi32.dll")] static extern int D3DKMTQueryAdapterInfo(ref Question q);
        [DllImport("gdi32.dll")] static extern int D3DKMTCloseAdapter(ref uint poignee);

        class Gpu { public string Luid = "", Nom = ""; public double Temp = double.NaN; }

        static byte[] Interroger(uint poignee, int type, int taille)
        {
            IntPtr m = Marshal.AllocHGlobal(taille);
            try
            {
                var b = new byte[taille];
                Marshal.Copy(b, 0, m, taille);
                var q = new Question { Poignee = poignee, Type = type, Donnees = m, Taille = (uint)taille };
                if (D3DKMTQueryAdapterInfo(ref q) != 0) return null;
                Marshal.Copy(m, b, 0, taille);
                return b;
            }
            finally { Marshal.FreeHGlobal(m); }
        }

        static List<Gpu> ListerGpu()
        {
            var res = new List<Gpu>();
            IntPtr m = IntPtr.Zero;
            try
            {
                var l = new ListeAdaptateurs();
                if (D3DKMTEnumAdapters2(ref l) != 0 || l.Nombre == 0 || l.Nombre > 64) return res;
                int t = Marshal.SizeOf(typeof(Adaptateur));
                m = Marshal.AllocHGlobal(t * (int)l.Nombre);
                l.Adresse = m;
                if (D3DKMTEnumAdapters2(ref l) != 0) return res;
                for (int i = 0; i < l.Nombre; i++)
                {
                    var a = (Adaptateur)Marshal.PtrToStructure(new IntPtr(m.ToInt64() + i * t), typeof(Adaptateur));
                    try
                    {
                        var g = new Gpu();
                        g.Luid = "0x" + a.LuidHaut.ToString("X8") + "_0x" + a.LuidBas.ToString("X8");
                        byte[] nom = Interroger(a.Poignee, 8, 2080); // KMTQAITYPE_ADAPTERREGISTRYINFO
                        if (nom != null) g.Nom = Encoding.Unicode.GetString(nom, 0, 520).Split('\0')[0].Trim();
                        if (g.Nom.StartsWith("Microsoft Basic", StringComparison.OrdinalIgnoreCase)) continue;
                        byte[] perf = Interroger(a.Poignee, 62, 64); // KMTQAITYPE_ADAPTERPERFDATA, température en dixièmes de degré
                        if (perf != null) g.Temp = Plausible(BitConverter.ToUInt32(perf, 56) / 10.0);
                        res.Add(g);
                    }
                    finally { D3DKMTCloseAdapter(ref a.Poignee); }
                }
            }
            catch (EntryPointNotFoundException) { } // Windows 7
            finally { if (m != IntPtr.Zero) Marshal.FreeHGlobal(m); }
            return res;
        }

        static double Plausible(double t) { return t >= 5 && t <= 130 ? t : double.NaN; }

        // Même calcul que le Gestionnaire des tâches : le moteur le plus occupé de chaque carte.
        static Dictionary<string, double> ChargesGpu()
        {
            var moteurs = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (ManagementBaseObject o in Wmi("SELECT Name, UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine", @"root\cimv2"))
            {
                string n = Lire(o, "Name");
                int k = n.IndexOf("luid_", StringComparison.OrdinalIgnoreCase);
                if (k < 0) continue;
                n = n.Substring(k + 5);
                double v;
                moteurs.TryGetValue(n, out v);
                moteurs[n] = v + Nombre(Lire(o, "UtilizationPercentage"));
            }
            var cartes = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (var x in moteurs)
            {
                int k = x.Key.IndexOf("_phys", StringComparison.OrdinalIgnoreCase);
                if (k < 0) continue;
                string luid = x.Key.Substring(0, k);
                double v;
                if (!cartes.TryGetValue(luid, out v) || x.Value > v) cartes[luid] = x.Value;
            }
            return cartes;
        }

        // Lit une température dans la réponse de LibreHardwareMonitor.
        public static double TemperatureLhm(string json, string materiel, string[] preferes)
        {
            double max = double.NaN;
            int meilleur = int.MaxValue;
            foreach (Match x in Regex.Matches(json, "\\{[^{}]*\"SensorId\"\\s*:\\s*\"(" + materiel + ")[^\"]*/temperature/[^{}]*\\}", RegexOptions.IgnoreCase))
            {
                string nom = Regex.Match(x.Value, "\"Text\"\\s*:\\s*\"([^\"]*)\"").Groups[1].Value;
                if (nom.IndexOf("TjMax", StringComparison.OrdinalIgnoreCase) >= 0) continue; // écart avec le maximum, pas une température
                Match v = Regex.Match(x.Value, "\"RawValue\"\\s*:\\s*\"?(-?[0-9]+(?:[.,][0-9]+)?)");
                if (!v.Success) v = Regex.Match(x.Value, "\"Value\"\\s*:\\s*\"(-?[0-9]+(?:[.,][0-9]+)?)");
                double t;
                if (!v.Success || !double.TryParse(v.Groups[1].Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out t)) continue;
                t = Plausible(t);
                if (double.IsNaN(t)) continue;
                int rang = Array.IndexOf(preferes, nom);
                if (rang < 0) rang = preferes.Length;
                if (rang < meilleur) { meilleur = rang; max = t; }
                else if (rang == meilleur && t > max) max = t;
            }
            return max;
        }

        static string LireLhm()
        {
            try
            {
                var r = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:8085/data.json");
                r.Proxy = null; r.Timeout = 1500; r.ReadWriteTimeout = 1500;
                using (WebResponse p = r.GetResponse())
                using (var f = new StreamReader(p.GetResponseStream(), Encoding.UTF8)) return f.ReadToEnd();
            }
            catch (WebException) { return ""; }
            catch (IOException) { return ""; }
        }

        public static Mesures Mesurer()
        {
            Mesures test = null;
            MesuresDeTest(ref test);
            if (test != null) return test;

            var m = new Mesures();
            List<Gpu> cartes = ListerGpu();
            Dictionary<string, double> charges = ChargesGpu();
            Gpu choix = cartes.Find(delegate(Gpu g) { return !double.IsNaN(g.Temp); }); // la carte dédiée donne sa température
            double c = -1;
            if (choix == null)
            {
                foreach (Gpu g in cartes)
                {
                    double v;
                    if (!charges.TryGetValue(g.Luid, out v)) v = -1;
                    if (choix == null || v > c) { choix = g; c = v; }
                }
            }
            if (choix != null)
            {
                m.TempGpu = choix.Temp; m.NomGpu = choix.Nom;
                double v;
                // Aucun moteur listé pour cette carte alors que d'autres le sont : elle est au repos.
                if (charges.TryGetValue(choix.Luid, out v)) m.ChargeGpu = (int)Math.Min(100, Math.Round(v));
                else if (charges.Count > 0) m.ChargeGpu = 0;
            }
            else foreach (double v in charges.Values) m.ChargeGpu = Math.Max(m.ChargeGpu, (int)Math.Min(100, Math.Round(v)));

            Process[] lhm = Process.GetProcessesByName("LibreHardwareMonitor");
            m.LhmOuvert = lhm.Length > 0;
            foreach (Process p in lhm) p.Dispose();
            if (m.LhmOuvert)
            {
                string json = LireLhm();
                m.TempCpu = TemperatureLhm(json, "/(?:intel|amd)?cpu/", new[] { "CPU Package", "Core (Tctl/Tdie)", "Core (Tctl)", "Core (Tdie)", "Core Max" });
                if (double.IsNaN(m.TempGpu)) m.TempGpu = TemperatureLhm(json, "/gpu", new[] { "GPU Core" });
            }
            return m;
        }
    }
}
