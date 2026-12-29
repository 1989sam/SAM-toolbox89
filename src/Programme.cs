// SAM-toolbox89 - point d'entrée du programme.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Windows.Forms;

[assembly: AssemblyTitle("SAM-toolbox89")]
[assembly: AssemblyDescription("Boîte à outils de maintenance Windows")]
[assembly: AssemblyCompany("INFANTINO")]
[assembly: AssemblyProduct("SAM-toolbox89")]
[assembly: AssemblyCopyright("INFANTINO 2026")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace SamToolbox
{
    static class Programme
    {
        public static readonly bool EstAdmin = LireAdmin();
        public static string Dossier { get { return AppDomain.CurrentDomain.BaseDirectory; } }

        static bool LireAdmin()
        {
            try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
            catch (Exception) { return false; }
        }

        public static Image Logo()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"))
            using (Image i = Image.FromStream(s)) return new Bitmap(i);
        }

        // Relance le programme avec les droits administrateur. Renvoie faux si l'utilisateur refuse.
        public static bool RelancerEnAdmin(string onglet)
        {
            try
            {
                var i = new ProcessStartInfo(Application.ExecutablePath, "\"--onglet=" + onglet + "\"");
                i.UseShellExecute = true;
                i.Verb = "runas";
                Process.Start(i);
                return true;
            }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Environment.SetEnvironmentVariable("SAM_DOSSIER", Dossier); // lu par la sauvegarde des pilotes
            string onglet = "Accueil";
            foreach (string a in args) if (a.StartsWith("--onglet=")) onglet = a.Substring(9);
            Application.Run(new Fenetre(onglet));
        }
    }
}
