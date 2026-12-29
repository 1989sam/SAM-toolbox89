// SAM-toolbox89 - fenêtre principale.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace SamToolbox
{
    class Fenetre : Form
    {
        readonly Dictionary<string, Control> pages = new Dictionary<string, Control>();
        readonly Dictionary<string, string> descriptions = new Dictionary<string, string>();
        readonly Dictionary<string, BoutonOnglet> boutons = new Dictionary<string, BoutonOnglet>();
        readonly HashSet<string> avecSortie = new HashSet<string>();
        readonly Panel corps = new Panel(), zoneSortie = new Panel();
        readonly Label description = Style.Etiquette("", Style.Normal, Style.TexteDoux);
        readonly RichTextBox sortie = new RichTextBox();
        readonly Label etat = Style.Etiquette("Prêt", Style.Petit, Style.TexteDoux);
        readonly TextBox notes = new TextBox();
        readonly TuileInternet internet = new TuileInternet();
        readonly AutoResetEvent reseauChange = new AutoResetEvent(false);
        Button bTemperature, bMaj;
        Nouveaute majDisponible;
        bool majEnCours;
        volatile bool accueilVisible;
        Mesures dernieresMesures = new Mesures();
        readonly Jauge jCpu = new Jauge("Processeur", true), jGpu = new Jauge("Carte graphique", true), jRam = new Jauge("Mémoire", false), jDisque = new Jauge("Disque système", false);
        readonly PanneauFluide infos = new PanneauFluide(), portables = new PanneauFluide();
        readonly Executeur executeur = new Executeur();
        readonly System.Windows.Forms.Timer horloge = new System.Windows.Forms.Timer();
        readonly ToolTip bulle = new ToolTip();
        Button bArreter;
        // Onglets avec des boutons fixes, suivis de logiciels à télécharger ; la valeur est le nombre de contrôles fixes.
        readonly Dictionary<string, PanneauFluide> mixtes = new Dictionary<string, PanneauFluide>();
        readonly Dictionary<string, int> fixes = new Dictionary<string, int>();
        List<Section> dernieresInfos = new List<Section>();
        EtatInternet dernierInternet;
        string ongletActif = "", commandeEnCours;
        DateTime debut;
        int tics, debutProvisoire = -1;
        bool lecture;

        public Fenetre(string ongletDepart)
        {
            using (Graphics g = CreateGraphics()) Style.Echelle = g.DpiX / 96f;
            Text = "SAM-toolbox89" + (Programme.EstAdmin ? "  (administrateur)" : "");
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            BackColor = Style.Fond; ForeColor = Style.Texte; Font = Style.Normal;
            Rectangle zone = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(Style.E(1180), zone.Width - 40), Math.Min(Style.E(780), zone.Height - 60));
            MinimumSize = new Size(Math.Min(Style.E(960), zone.Width), Math.Min(Style.E(520), zone.Height));
            StartPosition = FormStartPosition.CenterScreen;

            ConstruireSortie();
            corps.Dock = DockStyle.Fill;
            corps.Padding = new Padding(Style.E(20), Style.E(6), Style.E(10), 0);

            var bandeau = new Panel();
            bandeau.Dock = DockStyle.Top; bandeau.Height = Style.E(44);
            bandeau.Padding = new Padding(Style.E(20), Style.E(12), Style.E(20), 0);
            description.AutoSize = false; description.Dock = DockStyle.Fill; description.AutoEllipsis = true;
            bandeau.Controls.Add(description);

            var onglets = new FlowLayoutPanel();
            onglets.Dock = DockStyle.Top; onglets.AutoSize = true; onglets.BackColor = Style.Surface;
            onglets.Padding = new Padding(Style.E(8), 0, 0, 0);

            // Avec Dock, le dernier ajouté se place en premier : d'abord le centre, ensuite les bords.
            Controls.Add(corps);
            Controls.Add(zoneSortie);
            Controls.Add(bandeau);
            Controls.Add(onglets);
            Controls.Add(ConstruireEntete());

            AjouterPage(onglets, "Accueil", "Vue d'ensemble du PC : performances, connexion Internet, matériel, BIOS et disques.", PageAccueil(), false);
            foreach (Onglet o in Catalogue.Onglets) AjouterPage(onglets, o.Nom, o.Description, PageCommandes(o), true);
            AjouterPage(onglets, "Outils portables", "Logiciels gratuits gardés dans le dossier Outils, à côté du programme : ils se lancent même sans Internet.", PagePortables(), false);
            AjouterPage(onglets, "Notes", "Carnet d'intervention : ce qui a été constaté et réparé. Enregistré automatiquement.", PageNotes(), false);

            horloge.Interval = 100;
            horloge.Tick += delegate { Tic(); };
            Shown += delegate { Ecrire("Le résultat des commandes s'affiche ici.\n", Style.TexteDoux); Afficher(pages.ContainsKey(ongletDepart) ? ongletDepart : "Accueil"); horloge.Start(); RafraichirInfos(); DemarrerSurveillance(); VerifierMaj(false); };
            FormClosing += Fermeture;
        }

        // ---- Construction ------------------------------------------------------

        Control ConstruireEntete()
        {
            var t = new TableLayoutPanel();
            t.Dock = DockStyle.Top; t.Height = Style.E(82); t.BackColor = Style.Surface;
            t.ColumnCount = 5; t.RowCount = 1;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.Padding = new Padding(Style.E(16), Style.E(8), Style.E(16), Style.E(4));

            var logo = new PictureBox();
            logo.Image = Programme.Logo(); logo.SizeMode = PictureBoxSizeMode.Zoom;
            logo.Size = new Size(Style.E(70), Style.E(70)); logo.Margin = new Padding(0, 0, Style.E(12), 0);
            var titre = Style.Etiquette("SAM-toolbox89", Style.Grand, Style.Texte);
            titre.Anchor = AnchorStyles.Left;
            Control droits;
            if (Programme.EstAdmin) droits = Style.Etiquette("Mode administrateur", Style.Gras, Style.Vert);
            else droits = Style.Bouton("Passer en administrateur", delegate { PasserEnAdmin(); });
            droits.Anchor = AnchorStyles.Right; droits.Margin = Padding.Empty;
            var version = Style.Etiquette("version " + MiseAJour.Actuelle.ToString(2), Style.Petit, Style.TexteDoux);
            version.Anchor = AnchorStyles.Left; version.Margin = new Padding(Style.E(4), Style.E(8), 0, 0);
            bMaj = Style.Bouton("Mise à jour", delegate { CliquerMaj(); });
            bMaj.Anchor = AnchorStyles.Right; bMaj.Margin = new Padding(0, 0, Style.E(16), 0);
            bulle.SetToolTip(bMaj, "Vérifie sur GitHub si une version plus récente existe");
            t.Controls.Add(logo, 0, 0); t.Controls.Add(titre, 1, 0); t.Controls.Add(version, 2, 0); t.Controls.Add(bMaj, 3, 0); t.Controls.Add(droits, 4, 0);
            return t;
        }

        void AjouterPage(Control barre, string nom, string texte, Control page, bool sortieVisible)
        {
            page.Dock = DockStyle.Fill; page.Visible = false;
            corps.Controls.Add(page);
            pages[nom] = page; descriptions[nom] = texte;
            if (sortieVisible) avecSortie.Add(nom);
            var b = new BoutonOnglet(nom);
            b.Click += delegate { Afficher(nom); };
            barre.Controls.Add(b);
            boutons[nom] = b;
        }

        void Afficher(string nom)
        {
            if (nom == ongletActif) return;
            SuspendLayout();
            if (nom == "Outils portables" || mixtes.ContainsKey(nom)) RemplirPortables();
            foreach (var p in pages) p.Value.Visible = p.Key == nom;
            foreach (var b in boutons) b.Value.Actif = b.Key == nom;
            description.Text = descriptions[nom];
            zoneSortie.Visible = avecSortie.Contains(nom);
            ongletActif = nom;
            accueilVisible = nom == "Accueil";
            ResumeLayout(true);
        }

        void ConstruireSortie()
        {
            zoneSortie.Dock = DockStyle.Bottom; zoneSortie.Height = Style.E(270);
            zoneSortie.Padding = new Padding(Style.E(20), Style.E(8), Style.E(20), Style.E(14));
            zoneSortie.Visible = false;
            sortie.Dock = DockStyle.Fill; sortie.ReadOnly = true; sortie.BorderStyle = BorderStyle.None;
            sortie.BackColor = Color.FromArgb(9, 10, 12); sortie.ForeColor = Style.Texte; sortie.Font = Style.Console;
            sortie.WordWrap = false; sortie.DetectUrls = false; sortie.HideSelection = false;
            sortie.AccessibleName = "Résultat des commandes";

            var barre = new TableLayoutPanel();
            barre.Dock = DockStyle.Top; barre.Height = Style.E(42); barre.ColumnCount = 2; barre.RowCount = 1;
            barre.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); barre.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            barre.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            etat.Anchor = AnchorStyles.Left; etat.Margin = Padding.Empty;
            var boite = new FlowLayoutPanel();
            boite.AutoSize = true; boite.WrapContents = false; boite.Margin = Padding.Empty; boite.Anchor = AnchorStyles.Right;
            bArreter = Style.Bouton("Arrêter", delegate { executeur.Arreter(); });
            bArreter.Enabled = false;
            boite.Controls.Add(bArreter);
            boite.Controls.Add(Style.Bouton("Copier", delegate { if (sortie.TextLength > 0) Copier(sortie.SelectionLength > 0 ? sortie.SelectedText : sortie.Text); }));
            boite.Controls.Add(Style.Bouton("Enregistrer", delegate { Enregistrer(sortie.Text, "SAM-resultat"); }));
            var effacer = Style.Bouton("Effacer", delegate { sortie.Clear(); debutProvisoire = -1; });
            effacer.Margin = Padding.Empty;
            boite.Controls.Add(effacer);
            barre.Controls.Add(etat, 0, 0); barre.Controls.Add(boite, 1, 0);
            zoneSortie.Controls.Add(sortie); zoneSortie.Controls.Add(barre);
        }

        Control PageAccueil()
        {
            var page = new Panel();
            infos.Dock = DockStyle.Fill; infos.AutoScroll = true;
            infos.Padding = new Padding(0, Style.E(12), 0, 0);
            infos.Resize += delegate { AjusterInfos(); };

            var haut = new TableLayoutPanel();
            haut.Dock = DockStyle.Top; haut.Height = Style.E(84); haut.ColumnCount = 5; haut.RowCount = 1;
            haut.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            int k = 0;
            foreach (Control j in new Control[] { jCpu, jGpu, jRam, jDisque, internet })
            {
                haut.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
                j.Dock = DockStyle.Fill; j.Margin = new Padding(0, 0, Style.E(10), 0);
                haut.Controls.Add(j, k++, 0);
            }

            var bas = new TableLayoutPanel();
            bas.Dock = DockStyle.Top; bas.Height = Style.E(52); bas.ColumnCount = 2; bas.RowCount = 1;
            bas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); bas.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bas.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            bTemperature = Style.Bouton("Afficher la température du processeur", delegate { AideTemperature(); });
            bTemperature.Anchor = AnchorStyles.Left; bTemperature.Margin = Padding.Empty; bTemperature.Visible = false;
            var f = new FlowLayoutPanel();
            f.AutoSize = true; f.WrapContents = false; f.Anchor = AnchorStyles.Right; f.Margin = Padding.Empty;
            f.Controls.Add(Style.Bouton("Rafraîchir", delegate { RafraichirInfos(); }));
            f.Controls.Add(Style.Bouton("Copier", delegate { Copier(InfosPC.Rapport(dernieresInfos, dernierInternet, dernieresMesures)); }));
            f.Controls.Add(Style.Bouton("Enregistrer le rapport", delegate { Enregistrer(InfosPC.Rapport(dernieresInfos, dernierInternet, dernieresMesures), "SAM-rapport-" + Environment.MachineName); }));
            bas.Controls.Add(bTemperature, 0, 0); bas.Controls.Add(f, 1, 0);

            page.Controls.Add(infos); page.Controls.Add(bas); page.Controls.Add(haut);
            return page;
        }

        static Label TitreGroupe(string texte)
        {
            var l = Style.Etiquette(texte, Style.Groupe, Style.Texte);
            l.AutoSize = false; l.Height = Style.E(24);
            l.Margin = new Padding(0, Style.E(6), 0, Style.E(8));
            return l;
        }

        Control PageCommandes(Onglet o)
        {
            var p = new PanneauFluide();
            p.AutoScroll = true;
            string groupe = null;
            foreach (Commande c in o.Commandes)
            {
                if (c.Groupe != groupe)
                {
                    groupe = c.Groupe;
                    p.Controls.Add(TitreGroupe(groupe));
                }
                Commande choix = c;
                var carte = new Carte(c.Titre, c.Description, c.Admin ? "admin" : "", Style.Orange);
                carte.Click += delegate { Executer(choix); };
                if (c.Genre != Genre.Interne) bulle.SetToolTip(carte, c.Texte.Length > 160 ? c.Texte.Substring(0, 160) + "..." : c.Texte);
                p.Controls.Add(carte);
            }
            if (Array.Exists(Catalogue.Portables, delegate(OutilPortable x) { return x.Groupe == o.Nom; })) { mixtes[o.Nom] = p; fixes[o.Nom] = p.Controls.Count; }
            return p;
        }

        Control PageNotes()
        {
            var page = new Panel();
            page.Padding = new Padding(0, 0, Style.E(10), Style.E(16));
            notes.Multiline = true; notes.AcceptsReturn = true; notes.ScrollBars = ScrollBars.Vertical;
            notes.Dock = DockStyle.Fill; notes.BackColor = Style.Surface; notes.ForeColor = Style.Texte;
            notes.BorderStyle = BorderStyle.FixedSingle; notes.MaxLength = 0;
            notes.AccessibleName = "Notes d'intervention";
            try { if (File.Exists(FichierNotes)) notes.Text = File.ReadAllText(FichierNotes, Encoding.UTF8); }
            catch (Exception) { notes.ReadOnly = true; notes.Text = "Impossible de lire " + FichierNotes; }
            notes.Modified = false;
            notes.Leave += delegate { SauverNotes(); };
            var barre = new FlowLayoutPanel();
            barre.Dock = DockStyle.Top; barre.Height = Style.E(48);
            barre.Controls.Add(Style.Bouton("Nouvelle intervention", delegate
            {
                if (notes.ReadOnly) return;
                string t = (notes.TextLength > 0 ? "\r\n\r\n" : "") + "--- " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + "   " + Environment.MachineName + " ---\r\nProblème : \r\nConstat : \r\nRéparation : \r\n";
                notes.AppendText(t); notes.Modified = true; SauverNotes(); notes.Focus();
            }));
            barre.Controls.Add(Style.Bouton("Enregistrer une copie", delegate { Enregistrer(notes.Text, "SAM-notes"); }));
            page.Controls.Add(notes); page.Controls.Add(barre);
            return page;
        }

        static string FichierNotes { get { return Path.Combine(Programme.Dossier, "SAM-notes.txt"); } }

        bool SauverNotes()
        {
            if (!notes.Modified || notes.ReadOnly) return true;
            try { File.WriteAllText(FichierNotes, notes.Text, new UTF8Encoding(true)); notes.Modified = false; return true; }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Les notes ne peuvent pas être enregistrées à côté du programme :\n" + ex.Message + "\n\nUtiliser \"Enregistrer une copie\".", "Notes", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        // ---- Outils portables --------------------------------------------------

        static string DossierOutils { get { return Path.Combine(Programme.Dossier, "Outils"); } }

        Control PagePortables()
        {
            var page = new Panel();
            portables.Dock = DockStyle.Fill; portables.AutoScroll = true;
            var barre = new FlowLayoutPanel();
            barre.Dock = DockStyle.Top; barre.Height = Style.E(44);
            barre.Controls.Add(Style.Bouton("Ouvrir le dossier Outils", delegate
            {
                try { Directory.CreateDirectory(DossierOutils); Process.Start(DossierOutils); } catch (Exception ex) { Erreur(ex); }
            }));
            barre.Controls.Add(Style.Bouton("Rechercher à nouveau", delegate { RemplirPortables(); }));
            page.Controls.Add(portables); page.Controls.Add(barre);
            return page;
        }

        static void Chercher(string dossier, int niveau, List<string> trouves)
        {
            try
            {
                trouves.AddRange(Directory.GetFiles(dossier, "*.exe"));
                if (niveau > 0) foreach (string d in Directory.GetDirectories(dossier)) Chercher(d, niveau - 1, trouves);
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

        // Entre une version 32 et 64 bits du même outil, prend celle qui convient au PC.
        static int Preference(string chemin)
        {
            string n = Path.GetFileNameWithoutExtension(chemin).ToLowerInvariant();
            if (n.Contains("a64") || n.Contains("arm")) return 3;
            bool x64 = n.Contains("64");
            return x64 == Environment.Is64BitOperatingSystem ? 0 : 1;
        }

        void RemplirPortables()
        {
            var exes = new List<string>();
            if (Directory.Exists(DossierOutils)) Chercher(DossierOutils, 3, exes);
            portables.SuspendLayout();
            while (portables.Controls.Count > 0) portables.Controls[0].Dispose();
            foreach (var m in mixtes)
            {
                m.Value.SuspendLayout();
                while (m.Value.Controls.Count > fixes[m.Key]) m.Value.Controls[fixes[m.Key]].Dispose();
                m.Value.Controls.Add(TitreGroupe("Autres logiciels"));
            }

            var connus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string groupe = null;
            foreach (OutilPortable o in Catalogue.Portables)
            {
                List<string> l = exes.FindAll(delegate(string x) { return Regex.IsMatch(Path.GetFileName(x), o.Motif, RegexOptions.IgnoreCase); });
                foreach (string x in l) connus.Add(x);
                l.Sort(delegate(string a, string b) { return Preference(a).CompareTo(Preference(b)); });
                PanneauFluide cible;
                bool mixte = mixtes.TryGetValue(o.Groupe, out cible);
                if (!mixte) cible = portables;
                if (!mixte && o.Groupe != groupe) { groupe = o.Groupe; portables.Controls.Add(TitreGroupe(groupe)); }
                string chemin = l.Count > 0 ? l[0] : Installe(o);
                string site = o.Site;
                var carte = new Carte(o.Nom, o.Description, chemin != null ? "prêt" : "à télécharger", chemin != null ? Style.Vert : Style.TexteDoux);
                bulle.SetToolTip(carte, chemin ?? "Ouvre la page officielle : " + site);
                carte.Click += delegate { if (chemin != null) LancerOutil(chemin); else Ouvrir(site); };
                cible.Controls.Add(carte);
            }
            bool premier = true;
            foreach (string x in exes)
            {
                string nom = Path.GetFileNameWithoutExtension(x), chemin = x;
                if (connus.Contains(x) || nom.StartsWith("unins", StringComparison.OrdinalIgnoreCase)) continue;
                if (premier) { portables.Controls.Add(TitreGroupe("Mes autres outils")); premier = false; }
                string parent = Path.GetDirectoryName(x);
                var carte = new Carte(nom, string.Equals(parent, DossierOutils, StringComparison.OrdinalIgnoreCase) ? "Ajouté dans Outils" : "Dossier " + Path.GetFileName(parent), "prêt", Style.Vert);
                bulle.SetToolTip(carte, x);
                carte.Click += delegate { LancerOutil(chemin); };
                portables.Controls.Add(carte);
            }
            portables.ResumeLayout(true);
            foreach (var m in mixtes) m.Value.ResumeLayout(true);
        }

        static string Installe(OutilPortable o)
        {
            foreach (string v in new[] { "ProgramW6432", "ProgramFiles", "ProgramFiles(x86)" })
            {
                string racine = Environment.GetEnvironmentVariable(v);
                if (string.IsNullOrEmpty(racine)) continue;
                foreach (string c in o.Installe)
                    if (File.Exists(Path.Combine(racine, c))) return Path.Combine(racine, c);
            }
            return null;
        }

        void LancerOutil(string chemin)
        {
            try
            {
                var i = new ProcessStartInfo(chemin);
                i.UseShellExecute = true; i.WorkingDirectory = Path.GetDirectoryName(chemin);
                Process.Start(i);
            }
            catch (Win32Exception ex) { if (ex.NativeErrorCode != 1223) Erreur(ex); } // 1223 : refus de l'utilisateur
            catch (Exception ex) { Erreur(ex); }
        }

        // ---- Informations du PC ------------------------------------------------

        void RafraichirInfos()
        {
            if (lecture) return;
            lecture = true;
            reseauChange.Set();
            var t = new Thread(delegate()
            {
                List<Section> l;
                try { l = InfosPC.Lire(); }
                catch (Exception ex) { l = new List<Section>(); var s = new Section("Erreur"); s.Ajouter("Détail", ex.Message); l.Add(s); }
                Sur(delegate { dernieresInfos = l; MontrerInfos(); lecture = false; });
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.MTA);
            t.Start();
        }

        // Deux tâches de fond, actives seulement quand l'Accueil est affiché : capteurs et connexion Internet.
        void DemarrerSurveillance()
        {
            System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged += delegate { reseauChange.Set(); };
            Fond(delegate
            {
                while (true)
                {
                    if (accueilVisible)
                    {
                        Mesures m;
                        try { m = InfosPC.Mesurer(); } catch (Exception) { m = new Mesures(); }
                        Sur(delegate { MontrerMesures(m); });
                    }
                    Thread.Sleep(2500);
                }
            });
            Fond(delegate
            {
                while (true)
                {
                    if (accueilVisible)
                    {
                        EtatInternet e = InfosPC.TesterInternet();
                        Sur(delegate { dernierInternet = e; internet.Regler(e); bulle.SetToolTip(internet, "Internet : " + e.Resume); });
                    }
                    reseauChange.WaitOne(10000); // tout de suite si un câble ou le Wi-Fi change
                }
            });
        }

        static void Fond(ThreadStart action)
        {
            var t = new Thread(action);
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.MTA);
            t.Start();
        }

        void MontrerMesures(Mesures m)
        {
            dernieresMesures = m;
            jGpu.Regler(m.ChargeGpu, "");
            jGpu.ReglerTemperature(m.TempGpu);
            if (m.NomGpu != "" && bulle.GetToolTip(jGpu) != m.NomGpu) bulle.SetToolTip(jGpu, m.NomGpu);
            jCpu.ReglerTemperature(m.TempCpu);
            bTemperature.Visible = double.IsNaN(m.TempCpu);
        }

        void AideTemperature()
        {
            const string reglage = "Dans LibreHardwareMonitor :\n1. Accepter l'installation du pilote PawnIO s'il la propose.\n2. Menu Options, Remote Web Server, cocher Run.\n\nLe réglage est retenu. Laisser LibreHardwareMonitor ouvert : la température s'affiche ici.";
            if (dernieresMesures.LhmOuvert) { MessageBox.Show(this, reglage, "Température du processeur", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            OutilPortable o = Array.Find(Catalogue.Portables, delegate(OutilPortable x) { return x.Nom == "LibreHardwareMonitor"; });
            var exes = new List<string>();
            if (Directory.Exists(DossierOutils)) Chercher(DossierOutils, 3, exes);
            string chemin = exes.Find(delegate(string x) { return Regex.IsMatch(Path.GetFileName(x), o.Motif, RegexOptions.IgnoreCase); });
            string texte = "Windows ne donne pas la température du processeur de façon fiable. Elle est lue par LibreHardwareMonitor, gratuit.\n\n" +
                (chemin != null ? "Il va s'ouvrir. " + reglage : "Sa page officielle va s'ouvrir. Télécharger le zip, le décompresser dans le dossier Outils, puis recliquer sur ce bouton.");
            if (MessageBox.Show(this, texte, "Température du processeur", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return;
            if (chemin != null) LancerOutil(chemin); else Ouvrir(o.Site);
        }

        void Sur(MethodInvoker action)
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(action); }
            catch (InvalidOperationException) { } // fenêtre fermée entre-temps
        }

        void MontrerInfos()
        {
            infos.SuspendLayout();
            while (infos.Controls.Count > 0) infos.Controls[0].Dispose();
            foreach (Section s in dernieresInfos)
            {
                var t = new TableLayoutPanel();
                t.ColumnCount = 2; t.BackColor = Style.Surface; t.AutoSize = true;
                t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Style.E(128)));
                t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                t.Padding = new Padding(Style.E(14), Style.E(10), Style.E(14), Style.E(12));
                t.Margin = new Padding(0, 0, Style.E(10), Style.E(10));
                var titre = Style.Etiquette(s.Titre, Style.Groupe, Style.Texte);
                titre.Margin = new Padding(0, 0, 0, Style.E(6));
                t.Controls.Add(titre, 0, 0); t.SetColumnSpan(titre, 2);
                int r = 1;
                foreach (string[] l in s.Lignes)
                {
                    Color c = l[0] == "Sain" ? Style.Vert : l[0] == "ATTENTION" ? Style.Orange : l[0] == "EN PANNE" ? Style.Rouge : Style.TexteDoux;
                    var a = Style.Etiquette(l[0], Style.Petit, c); a.Margin = new Padding(0, Style.E(2), 0, Style.E(2));
                    var b = Style.Etiquette(l[1], Style.Petit, Style.Texte); b.Margin = a.Margin;
                    t.Controls.Add(a, 0, r); t.Controls.Add(b, 1, r); r++;
                }
                infos.Controls.Add(t);
            }
            AjusterInfos();
            infos.ResumeLayout(true);
        }

        void AjusterInfos()
        {
            int dispo = infos.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
            int colonnes = dispo >= Style.E(1050) ? 3 : dispo >= Style.E(640) ? 2 : 1;
            int largeur = dispo / colonnes - Style.E(10);
            if (largeur < 50) return;
            infos.SuspendLayout();
            foreach (Control c in infos.Controls)
            {
                c.MinimumSize = new Size(largeur, 0); c.MaximumSize = new Size(largeur, 0);
                foreach (Control l in c.Controls)
                    if (((TableLayoutPanel)c).GetColumn(l) == 1) l.MaximumSize = new Size(largeur - Style.E(158), 0); // retour à la ligne
            }
            infos.ResumeLayout(true);
        }

        // ---- Exécution des commandes -------------------------------------------

        bool PasserEnAdmin()
        {
            if (!SauverNotes()) return false;
            if (executeur.EnCours) { MessageBox.Show(this, "Attendre la fin de la commande en cours.", Text); return false; }
            if (!Programme.RelancerEnAdmin(ongletActif)) return false;
            Close();
            return true;
        }

        void Executer(Commande c)
        {
            bool dansFenetre = c.Genre == Genre.Cmd || c.Genre == Genre.PowerShell;
            if (dansFenetre && executeur.EnCours)
            {
                MessageBox.Show(this, "\"" + commandeEnCours + "\" est encore en cours. Attendre la fin ou cliquer sur Arrêter.", "SAM-toolbox89", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (c.Admin && !Programme.EstAdmin)
            {
                if (MessageBox.Show(this, "\"" + c.Titre + "\" demande les droits administrateur.\n\nRelancer le programme en administrateur ? Il faudra recliquer sur le bouton.", "Droits administrateur", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    PasserEnAdmin();
                return;
            }
            if (c.Confirmation != null && MessageBox.Show(this, c.Confirmation + "\n\nContinuer ?", c.Titre, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            try
            {
                if (c.Genre == Genre.Interne) { TestsMateriel.Lancer(c.Texte, this); return; }
                if (c.Genre == Genre.Ouvrir) { Ouvrir(c.Texte); return; }
                if (c.Genre == Genre.Console) { Process.Start(Executeur.Systeme("cmd.exe"), "/k " + c.Texte); return; }

                Ecrire((sortie.TextLength > 0 ? "\n" : "") + "=== " + c.Titre + " ===\n", Style.Orange);
                Ecrire((c.Genre == Genre.PowerShell ? "PS> " : "> ") + c.Texte + "\n\n", Style.TexteDoux);
                executeur.Lancer(c);
                commandeEnCours = c.Titre; debut = DateTime.Now; bArreter.Enabled = true;
            }
            catch (Exception ex) { Erreur(ex); }
        }

        void Ouvrir(string cible)
        {
            try
            {
                string programme = cible, arguments = "";
                int e = cible.IndexOf(' ');
                if (e > 0) { programme = cible.Substring(0, e); arguments = cible.Substring(e + 1); }
                // Chemin complet pour les outils de Windows, afin de ne jamais lancer un fichier du même nom placé ailleurs.
                if (programme.IndexOf(':') < 0)
                {
                    string s = programme == "powershell.exe" ? Executeur.Systeme(@"WindowsPowerShell\v1.0\powershell.exe") : Executeur.Systeme(programme);
                    if (!File.Exists(s)) s = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), programme);
                    programme = s;
                }
                var i = new ProcessStartInfo(programme, arguments);
                i.UseShellExecute = true;
                Process.Start(i);
            }
            catch (Win32Exception ex) { if (ex.NativeErrorCode != 1223) Erreur(ex); }
            catch (Exception ex) { Erreur(ex); }
        }

        void Tic()
        {
            if (tics++ % 10 == 0 && ongletActif == "Accueil")
            {
                string d;
                jCpu.Regler(InfosPC.ChargeCpu(), "");
                int v = InfosPC.ChargeRam(out d); jRam.Regler(v, d);
                v = InfosPC.ChargeDisque(out d); jDisque.Regler(v, d);
            }
            if (commandeEnCours == null) return;
            bool fini = !executeur.EnCours; // lu avant de vider la file, pour ne perdre aucune ligne
            List<LigneSortie> lignes = executeur.Recuperer();
            if (lignes.Count > 0) EcrireLignes(lignes);
            TimeSpan t = DateTime.Now - debut;
            string duree = t.TotalMinutes >= 1 ? (int)t.TotalMinutes + " min " + t.Seconds + " s" : (int)t.TotalSeconds + " s";
            if (!fini) { etat.Text = "En cours : " + commandeEnCours + "  (" + duree + ")"; etat.ForeColor = Style.Orange; return; }
            bool ok = executeur.CodeSortie == 0;
            etat.Text = commandeEnCours + (ok ? " : terminé en " : " : terminé avec le code " + executeur.CodeSortie + " en ") + duree;
            etat.ForeColor = ok ? Style.Vert : Style.Orange;
            commandeEnCours = null; bArreter.Enabled = false; debutProvisoire = -1;
        }

        void EcrireLignes(List<LigneSortie> lignes)
        {
            var b = new StringBuilder();
            foreach (LigneSortie l in lignes)
            {
                if (debutProvisoire >= 0 && l.Texte.Trim().Length == 0) continue;
                if (debutProvisoire >= 0) // remplace la ligne de progression
                {
                    sortie.Select(debutProvisoire, sortie.TextLength - debutProvisoire);
                    sortie.ReadOnly = false; sortie.SelectedText = ""; sortie.ReadOnly = true;
                    debutProvisoire = -1;
                }
                b.Append(l.Texte).Append('\n');
                if (l.Provisoire)
                {
                    int longueur = l.Texte.Length + 1;
                    Ecrire(b.ToString(), Style.Texte);
                    b.Length = 0;
                    debutProvisoire = sortie.TextLength - longueur;
                }
            }
            if (b.Length > 0) Ecrire(b.ToString(), Style.Texte);
        }

        void Ecrire(string texte, Color couleur)
        {
            if (sortie.TextLength > 2000000) { sortie.Clear(); debutProvisoire = -1; }
            sortie.Select(sortie.TextLength, 0);
            sortie.SelectionColor = couleur;
            sortie.AppendText(texte);
            sortie.Select(sortie.TextLength, 0);
            sortie.ScrollToCaret();
        }

        // ---- Mise à jour -----------------------------------------------------------

        // Au démarrage la vérification est muette ; après un clic, elle dit toujours ce qu'elle a trouvé.
        void VerifierMaj(bool clic)
        {
            if (majEnCours) return;
            majEnCours = true;
            if (clic) bMaj.Text = "Vérification...";
            Fond(delegate
            {
                if (!clic) { Thread.Sleep(3000); MiseAJour.Nettoyer(Application.ExecutablePath); }
                Nouveaute n = null; string erreur = null;
                try { n = MiseAJour.Chercher(); }
                catch (System.Net.WebException) { erreur = "GitHub ne répond pas. Vérifier la connexion Internet, ou le filtrage de l'école."; }
                catch (Exception ex) { erreur = ex.Message; }
                Sur(delegate
                {
                    majEnCours = false;
                    bMaj.Text = "Mise à jour";
                    if (erreur != null) { if (clic) MessageBox.Show(this, erreur, "Mise à jour", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (n.Version > MiseAJour.Actuelle)
                    {
                        majDisponible = n;
                        bMaj.Text = "Installer la version " + n.Version.ToString(2);
                        bMaj.BackColor = Style.Rouge; bMaj.FlatAppearance.BorderColor = Style.Rouge;
                        if (clic) InstallerMaj();
                        return;
                    }
                    bMaj.Text = "À jour"; bMaj.ForeColor = Style.Vert;
                    if (clic) MessageBox.Show(this, "Tu as la dernière version (" + MiseAJour.Actuelle.ToString(2) + ").", "Mise à jour", MessageBoxButtons.OK, MessageBoxIcon.Information);
                });
            });
        }

        void CliquerMaj() { if (majDisponible != null) InstallerMaj(); else VerifierMaj(true); }

        void InstallerMaj()
        {
            if (majEnCours) return;
            if (executeur.EnCours) { MessageBox.Show(this, "Attendre la fin de la commande en cours.", "Mise à jour"); return; }
            if (MessageBox.Show(this, "La version " + majDisponible.Version.ToString(2) + " est disponible (ici : " + MiseAJour.Actuelle.ToString(2) + ").\n\nNouveautés : " + majDisponible.Texte +
                "\n\nL'installer maintenant ? Le programme va redémarrer. Les notes et les outils sont gardés.", "Mise à jour", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (!SauverNotes()) return;
            majEnCours = true;
            string programme = Application.ExecutablePath;
            bMaj.Text = "Téléchargement...";
            Fond(delegate
            {
                Exception erreur = null;
                try { MiseAJour.Installer(majDisponible, programme, delegate(int p) { Sur(delegate { if (majEnCours) bMaj.Text = "Téléchargement " + p + " %"; }); }); }
                catch (Exception ex) { erreur = ex; }
                Sur(delegate
                {
                    majEnCours = false;
                    if (erreur == null)
                    {
                        bMaj.Text = "Redémarrage...";
                        if (executeur.EnCours) { bMaj.Text = "Relancer le programme"; bMaj.Enabled = false; return; } // la nouvelle version servira au prochain lancement
                        try { Process.Start(programme); Close(); } catch (Exception ex) { Erreur(ex); }
                        return;
                    }
                    bMaj.Text = "Installer la version " + majDisponible.Version.ToString(2);
                    string t = erreur is UnauthorizedAccessException ? "Pas le droit d'écrire dans ce dossier. Passer en administrateur, ou placer le programme dans un autre dossier." : erreur.Message;
                    if (MessageBox.Show(this, t + "\n\nOuvrir la page GitHub pour la télécharger à la main ?", "Mise à jour impossible", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) Ouvrir(MiseAJour.Page);
                });
            });
        }

        // ---- Divers --------------------------------------------------------------

        void Copier(string texte)
        {
            try { Clipboard.SetText(texte); } catch (Exception ex) { Erreur(ex); }
        }

        void Enregistrer(string texte, string nom)
        {
            using (var d = new SaveFileDialog())
            {
                d.Filter = "Fichier texte|*.txt"; d.FileName = nom + "-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".txt";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(d.FileName, texte.Replace("\r\n", "\n").Replace("\n", "\r\n"), new UTF8Encoding(true)); } catch (Exception ex) { Erreur(ex); }
            }
        }

        void Erreur(Exception ex) { MessageBox.Show(this, ex.Message, "SAM-toolbox89", MessageBoxButtons.OK, MessageBoxIcon.Error); }

        void Fermeture(object s, FormClosingEventArgs e)
        {
            if (!SauverNotes() && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; return; }
            if (executeur.EnCours && e.CloseReason == CloseReason.UserClosing &&
                MessageBox.Show(this, "\"" + commandeEnCours + "\" est encore en cours. Fermer quand même ?", "SAM-toolbox89", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                e.Cancel = true;
        }
    }
}
