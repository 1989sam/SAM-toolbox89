// SAM-toolbox89 - mise à jour depuis GitHub.
// Le fichier maj.txt du dépôt donne : la version, l'empreinte SHA-256 du .exe, les nouveautés, puis la signature
// de ces trois lignes. Une version qui n'est pas signée avec la clé INFANTINO est refusée.
using System;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace SamToolbox
{
    class Nouveaute
    {
        public Version Version;
        public string Empreinte, Texte;
    }

    static partial class MiseAJour
    {
        public const string Page = "https://github.com/1989sam/SAM-toolbox89";
        const string Base = "https://raw.githubusercontent.com/1989sam/SAM-toolbox89/main/";
        // Clé PUBLIQUE : elle sert seulement à vérifier. La clé privée n'est jamais dans ce dépôt.
        const string ClePublique = "q+N6DEZ1m+DNokl1W3oj1eHQCiQAzt0YpldDFjWxANKLBiGFUk6fwuC45/j55bSzs9PYs0oRDmYhEWsdRFLzHReIWCJ/3nMY91eNqdzYoB1f5uoJGajaK/B0OBSgOsZO6pVqSPDikEVhMInrfBSXNkH4HmzJQqtSt3dqclt+H2RGnNwlJllbelKWhPMyfG9HbrLnhNGqVbEP28D8Ta9XLJ56i/HVEV3ZrLhlxfj0E5mGji4Ws9We1htzfOr6bYlwvRSQBDB4gBhrFIhlUcUPkANhsCjS7KeeShWpoF9T+zjTsyccyhEZJ4a+8tOLKDjEHHVcaknUBp438OKlj9kFiwFcmhxVLMZkAnSBCjZEHEw6UCVfkQAWmfdsigKm68McTi+8Izw0jelito2MYRPfkk6PeAhfxotiLNjZ9aByHbjewpGtrk25XIViAKvRPmf9EaXuuHD6EzjtYm2I3CvM1Zqi7WMamsqu3nDwCNDT44tnblj9sM7HIGc4KZE6fTnl";

        static partial void AdresseDeTest(ref string adresse); // sans effet dans le programme normal

        public static Version Actuelle { get { return Assembly.GetExecutingAssembly().GetName().Version; } }

        static HttpWebResponse Demander(string fichier, string parametre)
        {
            string adresse = Base;
            AdresseDeTest(ref adresse);
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
            var r = (HttpWebRequest)WebRequest.Create(adresse + fichier + "?" + parametre);
            r.Timeout = 10000; r.ReadWriteTimeout = 20000; r.UserAgent = "SAM-toolbox89";
            if (r.Proxy != null) r.Proxy.Credentials = CredentialCache.DefaultCredentials; // proxy d'école
            return (HttpWebResponse)r.GetResponse();
        }

        public static Nouveaute Analyser(string contenu)
        {
            string[] l = contenu.TrimStart('\uFEFF').Replace("\r", "").Split('\n');
            if (l.Length < 4) throw new InvalidDataException("Le fichier de mise à jour est incomplet.");
            byte[] signature;
            try { signature = Convert.FromBase64String(l[3].Trim()); }
            catch (FormatException) { throw new InvalidDataException("La signature de la mise à jour est illisible."); }
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.PersistKeyInCsp = false;
                rsa.ImportParameters(new RSAParameters { Modulus = Convert.FromBase64String(ClePublique), Exponent = new byte[] { 1, 0, 1 } });
                if (!rsa.VerifyData(Encoding.UTF8.GetBytes(l[0] + "\n" + l[1] + "\n" + l[2]), "SHA256", signature))
                    throw new InvalidDataException("Mise à jour refusée : elle n'est pas signée avec la clé INFANTINO.");
            }
            return new Nouveaute { Version = new Version(l[0]), Empreinte = l[1], Texte = l[2] };
        }

        // Renvoie la version en ligne, plus récente ou non.
        public static Nouveaute Chercher()
        {
            using (HttpWebResponse r = Demander("maj.txt", DateTime.UtcNow.Ticks.ToString()))
            using (var f = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
            {
                var tampon = new char[20000];
                return Analyser(new string(tampon, 0, f.ReadBlock(tampon, 0, tampon.Length)));
            }
        }

        // Télécharge, vérifie, puis remplace le programme. Un .exe en cours d'utilisation peut être renommé, pas écrasé.
        public static void Installer(Nouveaute n, string programme, Action<int> progression)
        {
            string nouveau = programme + ".nouveau";
            try
            {
                using (HttpWebResponse r = Demander("SAM-toolbox89.exe", n.Empreinte))
                using (Stream s = r.GetResponseStream())
                using (var f = new FileStream(nouveau, FileMode.Create, FileAccess.Write))
                {
                    var tampon = new byte[65536];
                    long total = 0; int lu;
                    while ((lu = s.Read(tampon, 0, tampon.Length)) > 0)
                    {
                        total += lu;
                        if (total > 100000000) throw new InvalidDataException("Le fichier téléchargé est anormalement gros.");
                        f.Write(tampon, 0, lu);
                        if (r.ContentLength > 0) progression((int)(100 * total / r.ContentLength));
                    }
                }
                string empreinte;
                using (var f = File.OpenRead(nouveau))
                using (var h = new SHA256CryptoServiceProvider()) empreinte = BitConverter.ToString(h.ComputeHash(f)).Replace("-", "");
                if (!string.Equals(empreinte, n.Empreinte, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Le fichier téléchargé ne correspond pas à la version annoncée. Réessayer dans quelques minutes.");
                string ancien = programme + ".ancien-" + DateTime.Now.Ticks;
                File.Move(programme, ancien);
                try { File.Move(nouveau, programme); }
                catch (Exception) { File.Move(ancien, programme); throw; }
            }
            catch (Exception) { try { File.Delete(nouveau); } catch (Exception) { } throw; }
        }

        [System.Runtime.InteropServices.DllImport("shell32.dll")]
        static extern void SHChangeNotify(int evenement, uint options, IntPtr a, IntPtr b);

        // Efface les anciennes versions laissées par une mise à jour.
        public static void Nettoyer(string programme)
        {
            try
            {
                string[] anciens = Directory.GetFiles(Path.GetDirectoryName(programme), Path.GetFileName(programme) + ".ancien-*");
                if (anciens.Length == 0) return;
                foreach (string f in anciens)
                    try { File.Delete(f); } catch (Exception) { } // encore ouverte : effacée la prochaine fois
                SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); // demande à Windows de relire les icônes
            }
            catch (Exception) { }
        }
    }
}
