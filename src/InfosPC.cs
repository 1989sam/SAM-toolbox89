// SAM-toolbox89 - lecture des informations du PC (matériel, BIOS, disques, connexion).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace SamToolbox
{
    class Section
    {
        public string Titre;
        public List<string[]> Lignes = new List<string[]>();
        public Section(string titre) { Titre = titre; }
        public void Ajouter(string nom, string valeur)
        {
            Lignes.Add(new[] { nom, string.IsNullOrWhiteSpace(valeur) ? "Non communiqué" : valeur.Trim() });
        }
    }

    class EtatInternet
    {
        public bool Reseau, Internet, Dns;
        public long Delai;
        public string Resume
        {
            get
            {
                if (Internet && Dns) return "En ligne  (" + Delai + " ms)";
                if (Internet) return "Connecté, mais le DNS ne répond pas";
                if (Reseau) return "Réseau local seulement, pas d'Internet";
                return "Hors ligne";
            }
        }
    }

    static partial class InfosPC
    {
        // Permet aux tests d'injecter de fausses données ; sans effet dans le programme normal.
        static partial void DonneesDeTest(ref List<Section> sections);
        static partial void InternetDeTest(ref EtatInternet etat);

        static IEnumerable<ManagementBaseObject> Wmi(string requete, string espace)
        {
            var liste = new List<ManagementBaseObject>();
            try
            {
                using (var r = new ManagementObjectSearcher(espace, requete))
                    foreach (ManagementBaseObject o in r.Get()) liste.Add(o);
            }
            catch (Exception) { } // classe absente ou accès refusé : la ligne affichera "Non communiqué"
            return liste;
        }

        static string Lire(ManagementBaseObject o, string champ)
        {
            try { object v = o[champ]; return v == null ? "" : Convert.ToString(v, CultureInfo.CurrentCulture).Trim(); }
            catch (Exception) { return ""; }
        }

        static string LireDate(ManagementBaseObject o, string champ, string format)
        {
            try { return ManagementDateTimeConverter.ToDateTime(Lire(o, champ)).ToString(format); }
            catch (Exception) { return ""; }
        }

        static double Nombre(string s) { double d; return double.TryParse(s, out d) ? d : 0; }

        static string Registre(string cle, string valeur)
        {
            try
            {
                using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default))
                using (var k = b.OpenSubKey(cle))
                {
                    object v = k == null ? null : k.GetValue(valeur);
                    return v == null ? "" : v.ToString();
                }
            }
            catch (Exception) { return ""; }
        }

        public static List<Section> Lire()
        {
            List<Section> test = null;
            DonneesDeTest(ref test);
            if (test != null) return test;

            const string cim = @"root\cimv2";
            var res = new List<Section>();

            var s = new Section("Système");
            s.Ajouter("Nom du PC", Environment.MachineName);
            s.Ajouter("Session", Environment.UserName + (Programme.EstAdmin ? "  (administrateur)" : "  (droits normaux)"));
            foreach (var o in Wmi("SELECT Caption, OSArchitecture, InstallDate, LastBootUpTime FROM Win32_OperatingSystem", cim))
            {
                const string cv = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
                s.Ajouter("Windows", Lire(o, "Caption") + "  " + Registre(cv, "DisplayVersion"));
                s.Ajouter("Version", Registre(cv, "CurrentBuildNumber") + "." + Registre(cv, "UBR") + "   " + Lire(o, "OSArchitecture"));
                s.Ajouter("Installé le", LireDate(o, "InstallDate", "dd/MM/yyyy"));
                s.Ajouter("Démarré le", LireDate(o, "LastBootUpTime", "dd/MM/yyyy à HH:mm"));
            }
            res.Add(s);

            s = new Section("Matériel");
            foreach (var o in Wmi("SELECT Manufacturer, Model FROM Win32_ComputerSystem", cim))
                s.Ajouter("Modèle", Lire(o, "Manufacturer") + " " + Lire(o, "Model"));
            foreach (var o in Wmi("SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor", cim))
            {
                s.Ajouter("Processeur", Lire(o, "Name"));
                s.Ajouter("Cœurs / threads", Lire(o, "NumberOfCores") + " / " + Lire(o, "NumberOfLogicalProcessors"));
            }
            double ram = 0; int barrettes = 0; string vitesse = "";
            foreach (var o in Wmi("SELECT * FROM Win32_PhysicalMemory", cim))
            {
                ram += Nombre(Lire(o, "Capacity")); barrettes++;
                vitesse = Lire(o, "ConfiguredClockSpeed");
                if (vitesse == "") vitesse = Lire(o, "Speed");
            }
            s.Ajouter("Mémoire RAM", ram > 0 ? Math.Round(ram / 1073741824.0) + " Go en " + barrettes + (barrettes > 1 ? " barrettes" : " barrette") + (vitesse != "" ? ", " + vitesse + " MT/s" : "") : "");
            foreach (var o in Wmi("SELECT Name FROM Win32_VideoController", cim)) s.Ajouter("Carte graphique", Lire(o, "Name"));
            foreach (var o in Wmi("SELECT Manufacturer, Product FROM Win32_BaseBoard", cim))
                s.Ajouter("Carte mère", Lire(o, "Manufacturer") + " " + Lire(o, "Product"));
            res.Add(s);

            s = new Section("BIOS");
            foreach (var o in Wmi("SELECT Manufacturer, SMBIOSBIOSVersion, ReleaseDate, SerialNumber FROM Win32_BIOS", cim))
            {
                s.Ajouter("Fabricant", Lire(o, "Manufacturer"));
                s.Ajouter("Version", Lire(o, "SMBIOSBIOSVersion"));
                s.Ajouter("Date", LireDate(o, "ReleaseDate", "dd/MM/yyyy"));
                s.Ajouter("Numéro de série", Lire(o, "SerialNumber"));
            }
            s.Ajouter("Mode", ModeBios());
            string sb = Registre(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled");
            s.Ajouter("Secure Boot", sb == "1" ? "Activé" : sb == "0" ? "Désactivé" : "");
            res.Add(s);

            s = new Section("Disques");
            foreach (var o in Wmi("SELECT FriendlyName, HealthStatus, MediaType, Size FROM MSFT_PhysicalDisk", @"root\Microsoft\Windows\Storage"))
            {
                string h = Lire(o, "HealthStatus"), m = Lire(o, "MediaType");
                string sante = h == "0" ? "Sain" : h == "1" ? "ATTENTION" : h == "2" ? "EN PANNE" : "Santé inconnue";
                string type = m == "3" ? "HDD " : m == "4" ? "SSD " : "";
                s.Ajouter(sante, type + Lire(o, "FriendlyName") + "  (" + Math.Round(Nombre(Lire(o, "Size")) / 1e9) + " Go)");
            }
            if (s.Lignes.Count == 0) s.Ajouter("Santé", "");
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                    s.Ajouter("Lecteur " + d.Name.TrimEnd('\\'), Go(d.TotalFreeSpace) + " Go libres sur " + Go(d.TotalSize) + " Go");
                }
                catch (IOException) { }
            }
            res.Add(s);

            s = new Section("Réseau");
            try
            {
                foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    IPInterfaceProperties p = n.GetIPProperties();
                    if (p.GatewayAddresses.Count == 0) continue; // ignore les cartes virtuelles
                    s.Ajouter("Carte", n.Name);
                    foreach (UnicastIPAddressInformation a in p.UnicastAddresses)
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork) s.Ajouter("Adresse IP", a.Address.ToString());
                    foreach (GatewayIPAddressInformation g in p.GatewayAddresses)
                        if (g.Address.AddressFamily == AddressFamily.InterNetwork) s.Ajouter("Passerelle", g.Address.ToString());
                    foreach (IPAddress a in p.DnsAddresses)
                        if (a.AddressFamily == AddressFamily.InterNetwork) s.Ajouter("DNS", a.ToString());
                    s.Ajouter("Adresse MAC", BitConverter.ToString(n.GetPhysicalAddress().GetAddressBytes()));
                }
            }
            catch (Exception) { }
            if (s.Lignes.Count == 0) s.Ajouter("Carte", "Aucune carte connectée");
            res.Add(s);
            return res;
        }

        static string Go(long octets) { return Math.Round(octets / 1073741824.0).ToString("N0"); }

        public static EtatInternet TesterInternet()
        {
            EtatInternet test = null;
            InternetDeTest(ref test);
            if (test != null) return test;

            var e = new EtatInternet();
            try { e.Reseau = NetworkInterface.GetIsNetworkAvailable(); } catch (Exception) { }
            foreach (string ip in new[] { "1.1.1.1", "8.8.8.8" })
            {
                try
                {
                    var c = Stopwatch.StartNew();
                    using (var t = new TcpClient())
                    {
                        IAsyncResult r = t.BeginConnect(ip, 443, null, null);
                        if (!r.AsyncWaitHandle.WaitOne(3000)) continue;
                        t.EndConnect(r);
                        e.Internet = true; e.Delai = c.ElapsedMilliseconds;
                        break;
                    }
                }
                catch (Exception) { }
            }
            if (e.Internet)
                try { e.Dns = Dns.GetHostAddresses("www.google.be").Length > 0; } catch (Exception) { }
            return e;
        }

        public static string Rapport(List<Section> sections, EtatInternet internet, Mesures m)
        {
            var t = new StringBuilder();
            t.AppendLine("SAM-toolbox89 - rapport du " + DateTime.Now.ToString("dd/MM/yyyy à HH:mm"));
            if (internet != null) t.AppendLine("Internet : " + internet.Resume);
            if (!double.IsNaN(m.TempCpu)) t.AppendLine("Température du processeur : " + Math.Round(m.TempCpu) + " °C");
            if (!double.IsNaN(m.TempGpu)) t.AppendLine("Température de la carte graphique : " + Math.Round(m.TempGpu) + " °C");
            foreach (Section s in sections)
            {
                t.AppendLine().AppendLine("=== " + s.Titre + " ===");
                foreach (string[] l in s.Lignes) t.AppendLine(l[0].PadRight(18) + ": " + l[1]);
            }
            return t.ToString();
        }

        // ---- Mesures en direct -------------------------------------------------

        [StructLayout(LayoutKind.Sequential)]
        struct Memoire
        {
            public uint Taille, Charge;
            public ulong TotalPhys, LibrePhys, TotalPage, LibrePage, TotalVirt, LibreVirt, LibreEtendu;
        }
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool GlobalMemoryStatusEx(ref Memoire m);
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long repos, out long noyau, out long utilisateur);
        [DllImport("kernel32.dll")] static extern bool GetFirmwareType(out uint type);

        static string ModeBios()
        {
            try { uint t; if (GetFirmwareType(out t)) return t == 2 ? "UEFI" : t == 1 ? "BIOS classique (Legacy)" : ""; }
            catch (Exception) { } // fonction absente sous Windows 7
            return "";
        }

        static long dernierRepos, dernierTotal;

        public static int ChargeCpu()
        {
            try
            {
                long r, n, u;
                if (!GetSystemTimes(out r, out n, out u)) return -1;
                long total = n + u; // le temps noyau contient déjà le temps de repos
                long dr = r - dernierRepos, dt = total - dernierTotal;
                bool premier = dernierTotal == 0;
                dernierRepos = r; dernierTotal = total;
                if (premier || dt <= 0) return -1;
                return Math.Max(0, Math.Min(100, (int)(100 - 100.0 * dr / dt)));
            }
            catch (Exception) { return -1; }
        }

        public static int ChargeRam(out string detail)
        {
            detail = "";
            try
            {
                var m = new Memoire();
                m.Taille = (uint)Marshal.SizeOf(typeof(Memoire));
                if (!GlobalMemoryStatusEx(ref m)) return -1;
                detail = ((m.TotalPhys - m.LibrePhys) / 1073741824.0).ToString("0.0") + " / " + (m.TotalPhys / 1073741824.0).ToString("0.0") + " Go";
                return (int)m.Charge;
            }
            catch (Exception) { return -1; }
        }

        public static int ChargeDisque(out string detail)
        {
            detail = "";
            try
            {
                var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
                detail = Go(d.TotalFreeSpace) + " Go libres";
                return (int)(100 - 100.0 * d.TotalFreeSpace / d.TotalSize);
            }
            catch (Exception) { return -1; }
        }
    }
}
