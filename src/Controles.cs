// SAM-toolbox89 - couleurs et éléments graphiques.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SamToolbox
{
    static class Style
    {
        public static readonly Color Fond = Color.FromArgb(17, 18, 22);
        public static readonly Color Surface = Color.FromArgb(28, 30, 37);
        public static readonly Color SurfaceClaire = Color.FromArgb(41, 44, 54);
        public static readonly Color Bord = Color.FromArgb(58, 62, 74);
        public static readonly Color Rouge = Color.FromArgb(214, 34, 46);
        public static readonly Color Texte = Color.FromArgb(240, 241, 244);
        public static readonly Color TexteDoux = Color.FromArgb(172, 177, 190);
        public static readonly Color Vert = Color.FromArgb(82, 196, 120);
        public static readonly Color Orange = Color.FromArgb(240, 165, 70);

        public static float Echelle = 1f; // réglage d'affichage Windows (100 %, 125 %, 150 %...)
        public static int E(int px) { return (int)Math.Round(px * Echelle); }

        public static readonly Font Normal = new Font("Segoe UI", 9.75f);
        public static readonly Font Petit = new Font("Segoe UI", 9f);
        public static readonly Font Gras = new Font("Segoe UI Semibold", 10f);
        public static readonly Font Groupe = new Font("Segoe UI Semibold", 11.5f);
        public static readonly Font Grand = new Font("Segoe UI Semibold", 16f);
        public static readonly Font Console = new Font("Consolas", 9.75f);

        public static Button Bouton(string texte, EventHandler clic)
        {
            var b = new Button();
            b.Text = texte;
            b.Font = Normal;
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = SurfaceClaire;
            b.ForeColor = Texte;
            b.FlatAppearance.BorderColor = Bord;
            b.FlatAppearance.MouseOverBackColor = Bord;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.Padding = new Padding(E(8), E(3), E(8), E(3));
            b.Margin = new Padding(0, 0, E(8), 0);
            b.Click += clic;
            return b;
        }

        public static Label Etiquette(string texte, Font police, Color couleur)
        {
            var l = new Label();
            l.Text = texte; l.Font = police; l.ForeColor = couleur; l.AutoSize = true;
            l.UseMnemonic = false;
            return l;
        }
    }

    // Bouton avec un titre et, en dessous, quelques mots pour dire à quoi il sert.
    class Carte : Button
    {
        readonly string description, marque;
        readonly Color couleurMarque;
        bool survol;

        public Carte(string titre, string description, string marque, Color couleurMarque)
        {
            Text = titre; this.description = description; this.marque = marque; this.couleurMarque = couleurMarque;
            AccessibleName = titre;
            AccessibleDescription = description;
            UseMnemonic = false;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(Style.E(270), Style.E(62));
            Margin = new Padding(0, 0, Style.E(10), Style.E(10));
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { survol = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { survol = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var b = new SolidBrush(survol && Enabled ? Style.SurfaceClaire : Style.Surface)) g.FillRectangle(b, ClientRectangle);
            using (var p = new Pen(Focused || (survol && Enabled) ? Style.Rouge : Style.Bord)) g.DrawRectangle(p, r);

            int m = Style.E(12), droite = Width - m;
            const TextFormatFlags f = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            if (!string.IsNullOrEmpty(marque))
            {
                Size t = TextRenderer.MeasureText(g, marque, Style.Petit, Size, TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, marque, Style.Petit, new Point(droite - t.Width, Style.E(11)), couleurMarque, TextFormatFlags.NoPadding);
                droite -= t.Width + Style.E(8);
            }
            TextRenderer.DrawText(g, Text, Style.Gras, new Rectangle(m, Style.E(9), droite - m, Style.E(22)), Enabled ? Style.Texte : Style.TexteDoux, f);
            TextRenderer.DrawText(g, description, Style.Petit, new Rectangle(m, Style.E(33), Width - 2 * m, Style.E(20)), Style.TexteDoux, f);
        }
    }

    // Bouton d'onglet, souligné en rouge quand il est actif.
    class BoutonOnglet : Button
    {
        bool actif;
        public bool Actif { get { return actif; } set { actif = value; ForeColor = value ? Style.Texte : Style.TexteDoux; Invalidate(); } }

        public BoutonOnglet(string texte)
        {
            Text = texte;
            Font = Style.Gras;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            FlatAppearance.MouseOverBackColor = Style.SurfaceClaire;
            BackColor = Style.Surface;
            ForeColor = Style.TexteDoux;
            Margin = Padding.Empty;
            Size = new Size(TextRenderer.MeasureText(texte, Style.Gras).Width + Style.E(24), Style.E(42));
            AccessibleRole = AccessibleRole.PageTab;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!actif) return;
            using (var b = new SolidBrush(Style.Rouge)) e.Graphics.FillRectangle(b, 0, Height - Style.E(3), Width, Style.E(3));
        }
    }

    // Jauge simple pour le processeur, la mémoire et le disque.
    class Jauge : Control
    {
        readonly string nom;
        int valeur = -1;
        string detail = "";

        public Jauge(string nom)
        {
            this.nom = nom;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Style.Surface;
            AccessibleRole = AccessibleRole.ProgressBar;
        }

        public void Regler(int v, string d)
        {
            if (v == valeur && d == detail) return;
            valeur = v; detail = d;
            AccessibleName = nom + " " + (v < 0 ? "" : v + " %") + " " + d;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            int m = Style.E(14), h = Style.E(6);
            TextRenderer.DrawText(g, nom, Style.Petit, new Point(m, Style.E(10)), Style.TexteDoux, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, valeur < 0 ? "--" : valeur + " %", Style.Grand, new Point(m, Style.E(28)), Style.Texte, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, detail, Style.Petit, new Rectangle(m, Style.E(38), Width - 2 * m, Style.E(20)), Style.TexteDoux, TextFormatFlags.Right | TextFormatFlags.NoPadding);
            var r = new Rectangle(m, Height - Style.E(16), Width - 2 * m, h);
            using (var b = new SolidBrush(Style.SurfaceClaire)) g.FillRectangle(b, r);
            if (valeur > 0)
                using (var b = new SolidBrush(valeur >= 90 ? Style.Rouge : valeur >= 75 ? Style.Orange : Style.Vert))
                    g.FillRectangle(b, r.X, r.Y, r.Width * valeur / 100, h);
        }
    }

    class PanneauFluide : FlowLayoutPanel
    {
        public PanneauFluide() { DoubleBuffered = true; }

        // Un titre de groupe occupe toute la largeur : les boutons passent d'eux-mêmes à la ligne suivante.
        protected override void OnLayout(LayoutEventArgs e)
        {
            int l = Math.Max(50, ClientSize.Width - (VerticalScroll.Visible ? 0 : SystemInformation.VerticalScrollBarWidth) - Style.E(4));
            foreach (Control c in Controls)
                if (c is Label && c.Width != l) c.Width = l;
            base.OnLayout(e);
        }
    }
}
