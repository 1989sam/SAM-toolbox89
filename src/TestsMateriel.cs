// SAM-toolbox89 - tests de l'écran, du clavier et des haut-parleurs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Media;
using System.Text;
using System.Windows.Forms;

namespace SamToolbox
{
    static class TestsMateriel
    {
        public static void Lancer(string nom, Form parent)
        {
            if (nom == "ecran") using (var f = new TestEcran(Screen.FromControl(parent))) f.ShowDialog(parent);
            else if (nom == "clavier") using (var f = new TestClavier()) f.ShowDialog(parent);
            else Son(nom == "gauche");
        }

        // Fabrique un bip stéréo d'une seconde, d'un seul côté.
        public static byte[] Bip(bool gauche)
        {
            const int freq = 44100, n = freq;
            var m = new MemoryStream();
            var w = new BinaryWriter(m);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 4); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(freq); w.Write(freq * 4); w.Write((short)4); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 4);
            for (int i = 0; i < n; i++)
            {
                double doux = Math.Min(1.0, Math.Min(i, n - i) / 2000.0);
                short v = (short)(9000 * doux * Math.Sin(2 * Math.PI * 440 * i / freq));
                w.Write(gauche ? v : (short)0); w.Write(gauche ? (short)0 : v);
            }
            w.Flush();
            return m.ToArray();
        }

        static SoundPlayer lecteur;
        static void Son(bool gauche)
        {
            if (lecteur != null) lecteur.Dispose();
            lecteur = new SoundPlayer(new MemoryStream(Bip(gauche)));
            lecteur.Play();
        }
    }

    class TestEcran : Form
    {
        static readonly Color[] couleurs = { Color.Red, Color.Lime, Color.Blue, Color.White, Color.Black };
        int k = -1;

        public TestEcran(Screen ecran)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = ecran.Bounds;
            TopMost = true; ShowInTaskbar = false; KeyPreview = true;
            BackColor = Style.Fond; ForeColor = Style.Texte; Font = Style.Grand;
            var l = new Label();
            l.Dock = DockStyle.Fill; l.TextAlign = ContentAlignment.MiddleCenter;
            l.Text = "Cliquer pour passer d'une couleur à l'autre.\n\nUn point qui ne change jamais est un pixel mort.\n\nÉchap pour quitter.";
            Controls.Add(l);
            l.Click += delegate { Suivant(l); };
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); else Suivant(l); };
        }

        void Suivant(Label l)
        {
            if (++k >= couleurs.Length) { Close(); return; }
            l.Text = ""; l.BackColor = couleurs[k];
        }
    }

    class TestClavier : Form
    {
        readonly Label derniere = new Label(), liste = new Label();
        readonly List<string> vues = new List<string>();

        public TestClavier()
        {
            Text = "Test du clavier";
            BackColor = Style.Fond; ForeColor = Style.Texte; Font = Style.Normal;
            ClientSize = new Size(Style.E(640), Style.E(380));
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = false; ShowInTaskbar = false; KeyPreview = true;
            derniere.Dock = DockStyle.Top; derniere.Height = Style.E(90); derniere.Font = Style.Grand;
            derniere.TextAlign = ContentAlignment.MiddleCenter; derniere.Text = "Appuyer sur chaque touche";
            liste.Dock = DockStyle.Fill; liste.Padding = new Padding(Style.E(16)); liste.ForeColor = Style.TexteDoux; liste.UseMnemonic = false;
            Controls.Add(liste); Controls.Add(derniere);
        }

        // Intercepte aussi Tab, Entrée, Échap et les flèches.
        protected override bool ProcessCmdKey(ref Message msg, Keys touche)
        {
            if (touche == (Keys.Alt | Keys.F4)) return base.ProcessCmdKey(ref msg, touche);
            string n = (touche & Keys.KeyCode).ToString();
            derniere.Text = n;
            if (!vues.Contains(n)) vues.Add(n);
            liste.Text = vues.Count + " touches reconnues :\n\n" + string.Join("   ", vues.ToArray());
            return true;
        }
    }
}
