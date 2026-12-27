// SAM-toolbox89 - lance une commande sans bloquer la fenêtre et transmet son résultat au fur et à mesure.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace SamToolbox
{
    class LigneSortie
    {
        public string Texte;
        public bool Provisoire; // ligne de progression, remplacée par la suivante
    }

    partial class Executeur
    {
        [DllImport("kernel32.dll")] static extern uint GetOEMCP();

        readonly Queue<LigneSortie> file = new Queue<LigneSortie>();
        Process processus;
        volatile bool enCours;
        int codeSortie;

        public bool EnCours { get { return enCours; } }
        public int CodeSortie { get { return codeSortie; } }

        partial void AdapterPourTest(ProcessStartInfo i, Commande c, ref Encoding e);

        public static string Systeme(string programme) { return Path.Combine(Environment.SystemDirectory, programme); }

        public static string ArgumentsPowerShell(string script)
        {
            // Sortie en UTF-8 et tableaux larges, pour garder les accents et ne pas couper les colonnes.
            return "-NoLogo -NoProfile -NonInteractive -Command \"$ProgressPreference = 'SilentlyContinue'; " +
                   "[Console]::OutputEncoding = New-Object Text.UTF8Encoding $false; & { " + script + " } | Out-String -Width 170 -Stream\"";
        }

        public void Lancer(Commande c)
        {
            if (enCours) throw new InvalidOperationException("Une commande est déjà en cours.");
            var i = new ProcessStartInfo();
            Encoding e;
            if (c.Genre == Genre.PowerShell)
            {
                i.FileName = Systeme(@"WindowsPowerShell\v1.0\powershell.exe");
                i.Arguments = ArgumentsPowerShell(c.Texte);
                e = new UTF8Encoding(false);
            }
            else
            {
                i.FileName = Systeme("cmd.exe");
                i.Arguments = "/d /s /c \"" + c.Texte + "\"";
                e = c.Unicode ? Encoding.Unicode : EncodageConsole();
            }
            AdapterPourTest(i, c, ref e);
            i.UseShellExecute = false;
            i.CreateNoWindow = true;
            i.RedirectStandardOutput = i.RedirectStandardError = i.RedirectStandardInput = true;
            i.StandardOutputEncoding = e;
            i.StandardErrorEncoding = c.Unicode ? EncodageConsole() : e;

            var p = Process.Start(i);
            p.StandardInput.Close(); // une commande qui attend une réponse s'arrête au lieu de rester bloquée
            processus = p;
            enCours = true;

            var sortie = Demarrer(delegate { LireFlux(p.StandardOutput); });
            var erreur = Demarrer(delegate { LireFlux(p.StandardError); });
            Demarrer(delegate
            {
                p.WaitForExit();
                sortie.Join(2000); erreur.Join(2000); // un programme lancé par la commande peut garder le flux ouvert
                try { codeSortie = p.ExitCode; } catch (Exception) { codeSortie = -1; }
                enCours = false;
            });
        }

        static Thread Demarrer(ThreadStart t)
        {
            var f = new Thread(t);
            f.IsBackground = true;
            f.Start();
            return f;
        }

        static Encoding EncodageConsole()
        {
            try { return Encoding.GetEncoding((int)GetOEMCP()); }
            catch (Exception) { return Encoding.Default; }
        }

        void LireFlux(StreamReader flux)
        {
            var ligne = new StringBuilder();
            bool retour = false;
            var tampon = new char[2048];
            try
            {
                int n;
                while ((n = flux.Read(tampon, 0, tampon.Length)) > 0)
                    for (int k = 0; k < n; k++)
                    {
                        char ch = tampon[k];
                        if (ch == '\0' || ch == '\uFEFF') continue;
                        if (ch == '\r') { retour = true; continue; }
                        if (ch == '\n') { Ajouter(ligne.ToString(), false); ligne.Length = 0; retour = false; continue; }
                        if (retour) // retour chariot seul : la ligne précédente était une progression
                        {
                            if (ligne.Length > 0) Ajouter(ligne.ToString(), true);
                            ligne.Length = 0; retour = false;
                        }
                        ligne.Append(ch);
                    }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            if (ligne.Length > 0) Ajouter(ligne.ToString(), false);
        }

        void Ajouter(string texte, bool provisoire)
        {
            lock (file) file.Enqueue(new LigneSortie { Texte = texte, Provisoire = provisoire });
        }

        public List<LigneSortie> Recuperer()
        {
            lock (file)
            {
                var l = new List<LigneSortie>(file);
                file.Clear();
                return l;
            }
        }

        public void Arreter()
        {
            if (!enCours || processus == null) return;
            try
            {
                var i = new ProcessStartInfo(Systeme("taskkill.exe"), "/T /F /PID " + processus.Id);
                i.UseShellExecute = false; i.CreateNoWindow = true;
                Process.Start(i);
            }
            catch (Exception)
            {
                try { processus.Kill(); } catch (Exception) { }
            }
        }
    }
}
