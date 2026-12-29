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

    // Jauge pour le processeur, la carte graphique, la mémoire et le disque.
    class Jauge : Control
    {
        readonly string nom;
        int valeur = -1;
        string detail = "";
        readonly bool avecTemperature;
        double temperature = double.NaN;

        public Jauge(string nom, bool avecTemperature)
        {
            this.nom = nom; this.avecTemperature = avecTemperature;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Style.Surface;
            AccessibleRole = AccessibleRole.ProgressBar;
        }

        public void ReglerTemperature(double t)
        {
            if (t.Equals(temperature)) return;
            temperature = t;
            AccessibleDescription = double.IsNaN(t) ? "Température inconnue" : Math.Round(t) + " degrés";
            Invalidate();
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
            if (avecTemperature)
            {
                bool connue = !double.IsNaN(temperature);
                Color c = !connue ? Style.TexteDoux : temperature >= 90 ? Style.Rouge : temperature >= 75 ? Style.Orange : Style.Texte;
                TextRenderer.DrawText(g, connue ? Math.Round(temperature) + " °C" : "-- °C", Style.Grand, new Rectangle(m, Style.E(28), Width - 2 * m, Style.E(32)), c, TextFormatFlags.Right | TextFormatFlags.NoPadding);
            }
            var r = new Rectangle(m, Height - Style.E(16), Width - 2 * m, h);
            using (var b = new SolidBrush(Style.SurfaceClaire)) g.FillRectangle(b, r);
            if (valeur > 0)
                using (var b = new SolidBrush(valeur >= 90 ? Style.Rouge : valeur >= 75 ? Style.Orange : Style.Vert))
                    g.FillRectangle(b, r.X, r.Y, r.Width * valeur / 100, h);
        }
    }

    // Icône d'état de la connexion : un globe avec une coche verte, un point d'exclamation orange ou une croix rouge.
    class TuileInternet : Control
    {
        EtatInternet etat;

        public TuileInternet()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Style.Surface;
            AccessibleName = "Internet";
        }

        public void Regler(EtatInternet e)
        {
            etat = e;
            AccessibleDescription = e.Resume;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool ok = etat != null && etat.Internet && etat.Dns, partiel = etat != null && !ok && (etat.Internet || etat.Reseau);
            Color c = etat == null ? Style.TexteDoux : ok ? Style.Vert : partiel ? Style.Orange : Style.Rouge;
            float k = Style.Echelle, x = 14 * k, y = 18 * k, d = 44 * k;
            using (var p = new Pen(c, 2 * k))
            {
                g.DrawEllipse(p, x, y, d, d);
                g.DrawEllipse(p, x + d * 0.28f, y, d * 0.44f, d);
                g.DrawLine(p, x, y + d / 2, x + d, y + d / 2);
                float r = d / 2, dy = d * 0.26f, dx = (float)Math.Sqrt(r * r - dy * dy);
                g.DrawLine(p, x + r - dx, y + r - dy, x + r + dx, y + r - dy);
                g.DrawLine(p, x + r - dx, y + r + dy, x + r + dx, y + r + dy);
            }
            if (etat != null)
            {
                float b = 22 * k, bx = x + d - b * 0.7f, by = y + d - b * 0.75f;
                using (var f = new SolidBrush(BackColor)) g.FillEllipse(f, bx - 2 * k, by - 2 * k, b + 4 * k, b + 4 * k);
                using (var f = new SolidBrush(c)) g.FillEllipse(f, bx, by, b, b);
                using (var p = new Pen(Style.Fond, 2.6f * k))
                {
                    p.StartCap = p.EndCap = LineCap.Round;
                    if (ok) g.DrawLines(p, new[] { new PointF(bx + b * .27f, by + b * .52f), new PointF(bx + b * .44f, by + b * .69f), new PointF(bx + b * .74f, by + b * .33f) });
                    else if (partiel) { g.DrawLine(p, bx + b * .5f, by + b * .24f, bx + b * .5f, by + b * .55f); g.DrawLine(p, bx + b * .5f, by + b * .75f, bx + b * .5f, by + b * .76f); }
                    else { g.DrawLine(p, bx + b * .32f, by + b * .32f, bx + b * .68f, by + b * .68f); g.DrawLine(p, bx + b * .68f, by + b * .32f, bx + b * .32f, by + b * .68f); }
                }
            }
            int tx = Style.E(76), l = Width - tx - Style.E(6);
            const TextFormatFlags tf = TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            string titre = etat == null ? "Test..." : ok ? "En ligne" : etat.Internet ? "DNS en panne" : etat.Reseau ? "Pas d'Internet" : "Hors ligne";
            string detail = etat == null ? "" : ok ? etat.Delai + " ms" : etat.Internet ? "Sites inaccessibles" : etat.Reseau ? "Réseau local seul" : "Câble ou Wi-Fi ?";
            TextRenderer.DrawText(g, "Internet", Style.Petit, new Rectangle(tx, Style.E(10), l, Style.E(18)), Style.TexteDoux, tf);
            TextRenderer.DrawText(g, titre, Style.Gras, new Rectangle(tx, Style.E(30), l, Style.E(22)), c, tf);
            TextRenderer.DrawText(g, detail, Style.Petit, new Rectangle(tx, Style.E(53), l, Style.E(18)), Style.TexteDoux, tf);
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
