// SAM-toolbox89 - liste de toutes les commandes et de tous les outils.
// C'est LE fichier à modifier pour ajouter un bouton : copier une ligne, changer les textes et la commande.
using System.Collections.Generic;

namespace SamToolbox
{
    enum Genre
    {
        Cmd,        // commande classique, résultat affiché dans la fenêtre
        PowerShell, // commande PowerShell, résultat affiché dans la fenêtre
        Console,    // commande ouverte dans une vraie fenêtre noire (quand il faut répondre à une question)
        Ouvrir,     // ouvre un programme, une page de réglages ou un outil de Windows
        Interne     // fonction intégrée au programme (tests matériel)
    }

    class Commande
    {
        public string Groupe, Titre, Description, Texte, Confirmation;
        public Genre Genre;
        public bool Admin;
        public bool Unicode; // SFC écrit son résultat en UTF-16

        public Commande(string groupe, string titre, string description, Genre genre, string texte)
        {
            Groupe = groupe; Titre = titre; Description = description; Genre = genre; Texte = texte;
        }
        public Commande EnAdmin() { Admin = true; return this; }
        public Commande Confirmer(string question) { Confirmation = question; return this; }
        public Commande EnUnicode() { Unicode = true; return this; }
    }

    class Onglet
    {
        public string Nom, Description;
        public Commande[] Commandes;
        public Onglet(string nom, string description, params Commande[] commandes)
        {
            Nom = nom; Description = description; Commandes = commandes;
        }
    }

    class OutilPortable
    {
        public string Groupe, Nom, Description, Motif, Site;
        public string[] Installe = new string[0]; // emplacements dans Program Files si le logiciel est déjà installé
        public OutilPortable(string groupe, string nom, string description, string motif, string site)
        {
            Groupe = groupe; Nom = nom; Description = description; Motif = motif; Site = site;
        }
        public OutilPortable OuInstalle(params string[] chemins) { Installe = chemins; return this; }
    }

    static class Catalogue
    {
        const Genre C = Genre.Cmd, P = Genre.PowerShell, O = Genre.Ouvrir;

        public const string ADistance = "À distance", Pilotes = "Pilotes";

        // Règle pour les commandes PowerShell : apostrophes simples uniquement, jamais de guillemets doubles.
        public static readonly Onglet[] Onglets =
        {
            new Onglet("Scripts", "Commandes prêtes à cliquer pour diagnostiquer le réseau et le système. Les réparations sont dans l'onglet Réparation.",
                new Commande("Réseau", "Configuration IP complète", "Cartes, IP, passerelle, DNS, MAC", C, "ipconfig /all"),
                new Commande("Réseau", "Mon adresse IP", "L'adresse du PC sur le réseau local", P,
                    "Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' } | Format-Table InterfaceAlias, IPAddress, PrefixLength -AutoSize"),
                new Commande("Réseau", "Mon adresse IP publique", "L'adresse vue depuis Internet (api.ipify.org)", P,
                    "[Net.ServicePointManager]::SecurityProtocol = 'Tls12'; Invoke-RestMethod -Uri 'https://api.ipify.org' -TimeoutSec 8"),
                new Commande("Réseau", "Ping de la passerelle", "Vérifie le lien entre le PC et la box", P,
                    "$g = (Get-NetRoute -DestinationPrefix '0.0.0.0/0' -ErrorAction SilentlyContinue | Sort-Object RouteMetric | Select-Object -First 1).NextHop; if ($g) { 'Passerelle : ' + $g; ping.exe -n 4 $g } else { 'Aucune passerelle : le PC n est relié à aucun réseau.' }"),
                new Commande("Réseau", "Ping Internet", "Vérifie que le PC sort sur Internet", C, "ping -n 4 1.1.1.1"),
                new Commande("Réseau", "Test DNS", "Traduit un nom de site en adresse IP", C, "nslookup www.google.be"),
                new Commande("Réseau", "Chemin vers Internet", "Liste les routeurs traversés (1 à 2 min)", C, "tracert -d -h 15 1.1.1.1"),
                new Commande("Réseau", "Cartes réseau", "État, vitesse et adresse MAC", P,
                    "Get-NetAdapter | Format-Table Name, InterfaceDescription, Status, LinkSpeed, MacAddress -AutoSize"),
                new Commande("Réseau", "Connexion Wi-Fi", "Signal, canal, débit du Wi-Fi actuel", C, "netsh wlan show interfaces"),
                new Commande("Réseau", "Appareils voisins", "Table ARP : appareils vus sur le réseau", C, "arp -a"),
                new Commande("Réseau", "Ports et connexions", "Connexions ouvertes, avec le PID", C, "netstat -ano"),
                new Commande("Réseau", "Table de routage", "Par où passent les paquets", C, "route print"),
                new Commande("Réseau", "Vider le cache DNS", "Utile quand un site ne s'ouvre plus", C, "ipconfig /flushdns"),
                new Commande("Réseau", "Renouveler l'adresse IP", "Redemande une adresse au serveur DHCP", C, "ipconfig /release & ipconfig /renew")
                    .Confirmer("La connexion réseau va être coupée quelques secondes."),

                new Commande("Système", "Fiche système", "Résumé complet de Windows et du PC", C, "systeminfo"),
                new Commande("Système", "Erreurs récentes", "15 dernières erreurs du journal système", P,
                    "Get-WinEvent -FilterHashtable @{ LogName = 'System'; Level = 1, 2 } -MaxEvents 15 -ErrorAction SilentlyContinue | Select-Object TimeCreated, Id, ProviderName, @{ n = 'Message'; e = { ($_.Message -split '\\r?\\n')[0] } } | Format-List"),
                new Commande("Système", "Programmes au démarrage", "Ce qui se lance avec Windows", P,
                    "Get-CimInstance Win32_StartupCommand | Format-Table Name, User, Command -AutoSize"),
                new Commande("Système", "Processus gourmands", "Les 15 qui prennent le plus de mémoire", P,
                    "Get-Process | Sort-Object WorkingSet64 -Descending | Select-Object -First 15 | Format-Table ProcessName, Id, @{ n = 'Mémoire (Mo)'; e = { [math]::Round($_.WorkingSet64 / 1MB) } } -AutoSize"),
                new Commande("Système", "Logiciels installés", "Nom, version et éditeur", P,
                    "Get-ItemProperty 'HKLM:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*', 'HKLM:\\Software\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*', 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*' -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName } | Sort-Object DisplayName -Unique | Format-Table DisplayName, DisplayVersion, Publisher -AutoSize"),
                new Commande("Système", "Mises à jour installées", "Correctifs Windows présents", P,
                    "Get-HotFix | Sort-Object InstalledOn -Descending | Format-Table HotFixID, Description, InstalledOn -AutoSize"),
                new Commande("Système", "Activation de Windows", "Licence activée ou non", C, "cscript //nologo %SystemRoot%\\System32\\slmgr.vbs /xpr"),
                new Commande("Système", "État de la batterie", "Usure de la batterie (portables)", P,
                    "$f = Join-Path $env:TEMP 'SAM-batterie.html'; if (Get-CimInstance Win32_Battery) { powercfg.exe /batteryreport /output $f; Start-Process $f } else { 'Pas de batterie sur ce PC.' }")
            ),

            new Onglet("Disques", "Santé des disques durs et SSD, espace libre et vérification du système de fichiers.",
                new Commande("Santé", "Santé des disques", "Verdict de Windows : Healthy = sain", P,
                    "Get-PhysicalDisk | Format-Table FriendlyName, MediaType, BusType, @{ n = 'Taille (Go)'; e = { [math]::Round($_.Size / 1GB) } }, HealthStatus, OperationalStatus -AutoSize"),
                new Commande("Santé", "Usure et température", "Heures, usure SSD, erreurs de lecture", P,
                    "Get-PhysicalDisk | ForEach-Object { $c = $_ | Get-StorageReliabilityCounter; [pscustomobject]@{ 'Disque' = $_.FriendlyName; 'Santé' = $_.HealthStatus; 'Température (°C)' = $c.Temperature; 'Usure (%)' = $c.Wear; 'Heures allumé' = $c.PowerOnHours; 'Erreurs de lecture' = $c.ReadErrorsTotal; 'Erreurs d écriture' = $c.WriteErrorsTotal } } | Format-List; 'Une valeur vide : le disque ne donne pas cette information.'").EnAdmin(),
                new Commande("Santé", "Alerte de panne SMART", "True = panne annoncée, sauvegarder vite", P,
                    "$s = Get-CimInstance -Namespace 'root\\wmi' -ClassName MSStorageDriver_FailurePredictStatus -ErrorAction SilentlyContinue; if ($s) { $s | Format-Table InstanceName, PredictFailure -AutoSize } else { 'Ce type de disque ne répond pas à ce test (fréquent en NVMe). Utiliser Santé des disques.' }").EnAdmin(),

                new Commande("Espace", "Espace libre", "Place restante sur chaque lecteur", P,
                    "Get-Volume | Where-Object { $_.DriveLetter } | Sort-Object DriveLetter | Format-Table DriveLetter, FileSystemLabel, FileSystem, HealthStatus, @{ n = 'Libre (Go)'; e = { [math]::Round($_.SizeRemaining / 1GB, 1) } }, @{ n = 'Total (Go)'; e = { [math]::Round($_.Size / 1GB, 1) } } -AutoSize"),
                new Commande("Espace", "Partitions", "Découpage de chaque disque", P,
                    "Get-Partition | Format-Table DiskNumber, PartitionNumber, DriveLetter, Type, @{ n = 'Taille (Go)'; e = { [math]::Round($_.Size / 1GB, 1) } } -AutoSize"),
                new Commande("Espace", "Nettoyage de disque", "L'outil de nettoyage de Windows", O, "cleanmgr.exe"),

                new Commande("Vérification du disque système", "CHKDSK lecture seule", "Cherche les erreurs, ne modifie rien", C, "chkdsk %SystemDrive%").EnAdmin(),
                new Commande("Vérification du disque système", "CHKDSK en ligne", "Analyse sans redémarrer (NTFS)", C, "chkdsk %SystemDrive% /scan").EnAdmin(),
                new Commande("Vérification du disque système", "CHKDSK avec réparation", "Répare au prochain redémarrage", Genre.Console, "chkdsk %SystemDrive% /f").EnAdmin()
                    .Confirmer("Windows va proposer de vérifier le disque au prochain redémarrage : répondre O (oui) dans la fenêtre noire.\n\nSi le disque montre des signes de panne, sauvegarder les données AVANT."),
                new Commande("Vérification du disque système", "Optimiser le disque", "TRIM pour SSD, défragmentation pour HDD", C, "defrag %SystemDrive% /O /U").EnAdmin()
            ),

            new Onglet("Réparation", "Corrige les pannes courantes de Windows. Créer d'abord un point de restauration.",
                new Commande("Avant de commencer", "Point de restauration", "Permet de revenir en arrière", P,
                    "Checkpoint-Computer -Description 'SAM-toolbox89' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop; 'Demande envoyée. Derniers points de restauration :'; Get-ComputerRestorePoint | Select-Object -Last 3 | Format-Table SequenceNumber, Description, CreationTime -AutoSize; 'Windows limite à un point par 24 heures : si le nouveau n apparaît pas, le précédent est encore récent.'").EnAdmin(),
                new Commande("Avant de commencer", "Restaurer le système", "Revient à un point précédent", O, "rstrui.exe"),

                new Commande("Fichiers de Windows", "SFC", "Répare les fichiers système abîmés", C, "sfc /scannow").EnAdmin().EnUnicode(),
                new Commande("Fichiers de Windows", "DISM : contrôle rapide", "Dit si Windows est endommagé", C, "DISM /Online /Cleanup-Image /CheckHealth").EnAdmin(),
                new Commande("Fichiers de Windows", "DISM : réparation", "Répare Windows (Internet nécessaire, long)", C, "DISM /Online /Cleanup-Image /RestoreHealth").EnAdmin(),
                new Commande("Fichiers de Windows", "Nettoyer WinSxS", "Supprime les anciennes mises à jour", C, "DISM /Online /Cleanup-Image /StartComponentCleanup").EnAdmin(),

                new Commande("Pannes courantes", "Réinitialiser le réseau", "Remet Winsock et TCP/IP à zéro", C, "netsh winsock reset & netsh int ip reset & ipconfig /flushdns").EnAdmin()
                    .Confirmer("Les réglages IP manuels (adresse fixe) seront effacés. Il faudra redémarrer le PC ensuite."),
                new Commande("Pannes courantes", "Débloquer l'imprimante", "Vide la file d'impression bloquée", C, "net stop spooler & del /q /f \"%SystemRoot%\\System32\\spool\\PRINTERS\\*.*\" & net start spooler").EnAdmin()
                    .Confirmer("Tous les documents en attente d'impression seront supprimés."),
                new Commande("Pannes courantes", "Réparer Windows Update", "Repart d'un cache de mises à jour neuf", P,
                    "Stop-Service wuauserv, bits -Force -ErrorAction Stop; try { Rename-Item (Join-Path $env:SystemRoot 'SoftwareDistribution') ('SoftwareDistribution.' + (Get-Date -Format 'yyyyMMdd-HHmmss')) -ErrorAction Stop; 'Cache remplacé.' } finally { Start-Service bits, wuauserv }; 'Services relancés. Relancer la recherche de mises à jour.'").EnAdmin()
                    .Confirmer("Le cache de Windows Update va être mis de côté et l'historique des mises à jour affiché sera vidé."),
                new Commande("Pannes courantes", "Relancer l'Explorateur", "Bureau ou barre des tâches figés", P,
                    "Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue; Start-Sleep -Seconds 3; if (-not (Get-Process explorer -ErrorAction SilentlyContinue)) { Start-Process explorer.exe }; 'Explorateur relancé.'"),
                new Commande("Pannes courantes", "Remettre l'heure", "Synchronise l'horloge par Internet", C, "net start w32time & w32tm /resync").EnAdmin(),
                new Commande("Pannes courantes", "Vider les fichiers temporaires", "Ceux de plus de 24 h, de ta session", P,
                    "$d = (Get-Date).AddDays(-1); $f = @(Get-ChildItem -LiteralPath $env:TEMP -Recurse -File -Force -ErrorAction SilentlyContinue | Where-Object { $_.LastWriteTime -lt $d }); $n = 0; $t = 0; foreach ($x in $f) { try { $l = $x.Length; Remove-Item -LiteralPath $x.FullName -Force -ErrorAction Stop; $n++; $t += $l } catch { } }; [string]$n + ' fichiers supprimés, ' + [math]::Round($t / 1MB, 1) + ' Mo libérés. Les fichiers utilisés sont gardés.'")
                    .Confirmer("Les fichiers temporaires de plus de 24 heures seront supprimés définitivement.")
            ),

            new Onglet(Pilotes, "Un pilote ancien n'est pas forcément mauvais : si tout fonctionne, on le laisse, sauf carte graphique ou faille de sécurité.",
                new Commande("Ai-je les bons pilotes ?", "Pilotes manquants ou en erreur", "Ce qui ne marche pas, et pourquoi", P,
                    "$c = @{ 1 = 'mal configuré'; 10 = 'ne démarre pas'; 12 = 'conflit de ressources'; 14 = 'redémarrage nécessaire'; 18 = 'pilote à réinstaller'; 19 = 'configuration abîmée dans le Registre'; 22 = 'désactivé volontairement'; 24 = 'absent ou mal branché'; 28 = 'PILOTE MANQUANT'; 31 = 'pilote non chargé'; 32 = 'service du pilote désactivé'; 37 = 'pilote en échec au démarrage'; 39 = 'pilote abîmé ou absent'; 43 = 'arrêté : panne matérielle ou pilote'; 45 = 'non branché'; 52 = 'pilote non signé' }; $p = @(Get-CimInstance Win32_PnPEntity | Where-Object { $_.ConfigManagerErrorCode -ne 0 }); if ($p.Count) { $p | Select-Object @{ n = 'Périphérique'; e = { if ($_.Name) { $_.Name } else { 'Inconnu' } } }, @{ n = 'Problème'; e = { $m = $c[[int]$_.ConfigManagerErrorCode]; if ($m) { $m } else { 'voir le Gestionnaire de périphériques' } } }, @{ n = 'Code'; e = { $_.ConfigManagerErrorCode } }, @{ n = 'Identifiant'; e = { $_.DeviceID } } | Format-List; 'Pour un périphérique inconnu : chercher les codes VEN et DEV de son identifiant sur Internet.' } else { 'Tout va bien : aucun pilote manquant, aucun périphérique en erreur.' }"),
                new Commande("Ai-je les bons pilotes ?", "Pilotes génériques", "Pilote de base au lieu du vrai pilote", P,
                    "$g = @(Get-CimInstance Win32_PnPSignedDriver | Where-Object { $_.DriverProviderName -eq 'Microsoft' -and (($_.DeviceClass -eq 'DISPLAY' -and $_.DeviceID -like 'PCI\\*') -or ($_.DeviceClass -eq 'NET' -and $_.DeviceID -match '^(PCI|USB)\\\\') -or ($_.DeviceClass -eq 'MEDIA' -and $_.DeviceID -like 'HDAUDIO\\*')) }); if ($g.Count) { $g | Sort-Object DeviceClass | Select-Object @{ n = 'Périphérique'; e = { $_.DeviceName } }, @{ n = 'Conseil'; e = { if ($_.DeviceClass -eq 'DISPLAY') { 'A INSTALLER : le pilote de la marque (NVIDIA, AMD ou Intel)' } elseif ($_.DeviceClass -eq 'NET') { 'Réseau : à laisser si la connexion marche bien' } else { 'Son : à laisser si le son marche bien' } } } | Format-List } else { 'Carte graphique, réseau et son : aucun pilote générique, ce sont ceux des fabricants.' }"),
                new Commande("Ai-je les bons pilotes ?", "Mes pilotes", "Version et date, les plus anciens d'abord", P,
                    "$p = @(Get-CimInstance Win32_PnPSignedDriver | Where-Object { $_.DeviceName -and $_.DriverProviderName -and $_.DriverProviderName -ne 'Microsoft' } | Group-Object DeviceName, DriverVersion | ForEach-Object { $_.Group[0] } | Sort-Object DriverDate, DeviceName); if ($p.Count) { $p | Format-Table @{ n = 'Date'; e = { if ($_.DriverDate) { ([datetime]$_.DriverDate).ToString('dd/MM/yyyy') } } }, @{ n = 'Version'; e = { $_.DriverVersion } }, @{ n = 'Fournisseur'; e = { $_.DriverProviderName } }, @{ n = 'Périphérique'; e = { $_.DeviceName } } -AutoSize; 'Date de 1968 : normal, Intel antidate exprès les pilotes de ses chipsets.' } else { 'Seulement des pilotes fournis avec Windows.' }"),

                new Commande("Mettre à jour", "Chercher les mises à jour", "Ce que propose Windows, sans installer", P,
                    "'Recherche sur Windows Update, cela peut prendre quelques minutes...'; try { $s = (New-Object -ComObject Microsoft.Update.Session).CreateUpdateSearcher(); $t = @(foreach ($o in 0, 1) { foreach ($u in $s.Search('IsInstalled=0 and IsHidden=0 and Type=''Driver'' and BrowseOnly=' + $o).Updates) { $u } }); if ($t.Count) { $t | Select-Object @{ n = 'Mise à jour'; e = { $_.Title } }, @{ n = 'Date'; e = { if ($_.DriverVerDate) { ([datetime]$_.DriverVerDate).ToString('dd/MM/yyyy') } } }, @{ n = 'Matériel'; e = { $_.DriverModel } } | Format-List; 'Pour les installer : bouton Mises à jour facultatives.' } else { 'Windows Update ne propose aucun nouveau pilote pour ce PC. Pour la carte graphique, vérifier aussi le site de la marque.' } } catch { 'Recherche impossible : Internet coupé, ou Windows Update bloqué (fréquent à l école).'; $_.Exception.Message }"),
                new Commande("Mettre à jour", "Mises à jour facultatives", "La page de Windows avec les pilotes", O, "ms-settings:windowsupdate-optionalupdates"),
                new Commande("Mettre à jour", "Gestionnaire de périphériques", "Changer ou annuler un pilote à la main", O, "devmgmt.msc"),
                new Commande("Mettre à jour", "Sauvegarder les pilotes", "À faire avant de réinstaller Windows", P,
                    "$d = Join-Path $env:SAM_DOSSIER ('Pilotes-' + $env:COMPUTERNAME + '-' + (Get-Date -Format 'yyyyMMdd-HHmm')); New-Item -ItemType Directory -Path $d -ErrorAction Stop | Out-Null; 'Copie en cours, cela peut prendre plusieurs minutes...'; pnputil.exe /export-driver '*' $d | Out-Null; $r = $LASTEXITCODE; $n = @(Get-ChildItem -LiteralPath $d -Directory).Count; $m = [math]::Round((Get-ChildItem -LiteralPath $d -Recurse -File | Measure-Object Length -Sum).Sum / 1MB); $pc = Get-CimInstance Win32_ComputerSystem; Set-Content -LiteralPath (Join-Path $d 'LISEZ-MOI.txt') -Encoding UTF8 -Value ('Pilotes du PC ' + $env:COMPUTERNAME + ' (' + $pc.Manufacturer + ' ' + $pc.Model + ')'), 'Pour ce modèle de PC uniquement.', '', 'Pour les remettre après une réinstallation de Windows :', 'Gestionnaire de périphériques, clic droit sur le périphérique, Mettre à jour le pilote,', 'Parcourir mon poste de travail, choisir ce dossier et cocher Inclure les sous-dossiers.'; [string]$n + ' pilotes copiés (' + $m + ' Mo) dans : ' + $d; if ($r -ne 0) { 'ATTENTION : pnputil signale une erreur (code ' + $r + '), la copie est peut-être incomplète.' }").EnAdmin()
                    .Confirmer("Les pilotes ajoutés à Windows vont être copiés dans un dossier à côté du programme. Il faut parfois plusieurs Go de place libre."),

                new Commande("Sites officiels", "Site du fabricant de ce PC", "Reconnaît la marque et ouvre sa page", P,
                    "$pc = Get-CimInstance Win32_ComputerSystem; $cm = Get-CimInstance Win32_BaseBoard; $l = @(@('Dell|Alienware', 'https://www.dell.com/support/home/fr-be?app=drivers'), @('Hewlett|^HP', 'https://support.hp.com/be-fr/drivers'), @('Lenovo', 'https://pcsupport.lenovo.com'), @('ASUS', 'https://www.asus.com/support/download-center/'), @('Acer|Packard Bell', 'https://www.acer.com/us-en/support/drivers-and-manuals'), @('Micro-Star|^MSI', 'https://www.msi.com/support/download'), @('Gigabyte', 'https://www.gigabyte.com/Support')); 'PC          : ' + $pc.Manufacturer + ' ' + $pc.Model; 'Carte mère  : ' + $cm.Manufacturer + ' ' + $cm.Product; 'N° de série : ' + (Get-CimInstance Win32_BIOS).SerialNumber; $u = $null; foreach ($f in $pc.Manufacturer, $cm.Manufacturer) { foreach ($x in $l) { if (-not $u -and $f -match $x[0]) { $u = $x[1] } } }; if ($u) { ''; 'Page ouverte : ' + $u; 'Y chercher le modèle ci-dessus.'; Start-Process $u } else { ''; 'Marque non reconnue : chercher le modèle ci-dessus sur le site officiel de la marque.' }"),
                new Commande("Sites officiels", "NVIDIA", "Cartes graphiques GeForce, RTX, Quadro", O, "https://www.nvidia.com/en-us/drivers/"),
                new Commande("Sites officiels", "AMD", "Cartes Radeon et chipsets Ryzen", O, "https://www.amd.com/en/support/download/drivers.html"),
                new Commande("Sites officiels", "Intel", "Assistant : graphique, Wi-Fi, Bluetooth", O, "https://www.intel.com/content/www/us/en/support/detect.html")
            ),

            new Onglet("Sécurité", "Antivirus, pare-feu et comptes : vérifie que le PC est protégé et cherche les virus.",
                new Commande("Antivirus", "Antivirus présents", "Quel antivirus est installé", P,
                    "Get-CimInstance -Namespace 'root\\SecurityCenter2' -ClassName AntiVirusProduct | Format-Table displayName, pathToSignedProductExe -AutoSize"),
                new Commande("Antivirus", "État de Defender", "Protection active, date des signatures", P,
                    "Get-MpComputerStatus | Format-List AntivirusEnabled, RealTimeProtectionEnabled, AntivirusSignatureLastUpdated, QuickScanEndTime, FullScanEndTime"),
                new Commande("Antivirus", "Mettre à jour Defender", "Télécharge les dernières signatures", P,
                    "Update-MpSignature; Get-MpComputerStatus | Format-List AntivirusSignatureVersion, AntivirusSignatureLastUpdated").EnAdmin(),
                new Commande("Antivirus", "Analyse rapide", "Cherche les virus aux endroits habituels", P,
                    "'Analyse en cours, cela prend quelques minutes...'; Start-MpScan -ScanType QuickScan; 'Analyse terminée.'; $m = Get-MpThreatDetection | Sort-Object InitialDetectionTime -Descending | Select-Object -First 10; if ($m) { $m | Format-List InitialDetectionTime, Resources, ActionSuccess } else { 'Aucune menace dans l historique.' }").EnAdmin(),
                new Commande("Antivirus", "Menaces trouvées", "Historique des détections de Defender", P,
                    "$m = Get-MpThreatDetection; if ($m) { $m | Format-List InitialDetectionTime, Resources, ActionSuccess } else { 'Aucune menace dans l historique.' }").EnAdmin(),
                new Commande("Antivirus", "Sécurité Windows", "Ouvre le centre de sécurité", O, "windowsdefender:"),

                new Commande("Système", "État du pare-feu", "Actif ou non selon le réseau", C, "netsh advfirewall show allprofiles state"),
                new Commande("Système", "Fichier hosts", "Repère les sites détournés", C, "type %SystemRoot%\\System32\\drivers\\etc\\hosts"),
                new Commande("Système", "Comptes du PC", "Comptes locaux, actifs ou non", P, "Get-LocalUser | Format-Table Name, Enabled, LastLogon, Description -AutoSize"),
                new Commande("Système", "Administrateurs", "Qui a tous les droits sur le PC", P, "Get-LocalGroupMember -SID 'S-1-5-32-544' | Format-Table Name, ObjectClass, PrincipalSource -AutoSize"),
                new Commande("Système", "Chiffrement BitLocker", "Disques chiffrés ou non", C, "manage-bde -status").EnAdmin()
            ),

            new Onglet("Windows", "Raccourcis vers les outils déjà présents dans Windows, sans les chercher dans les menus.",
                new Commande("Outils", "Gestionnaire des tâches", "Programmes et performances", O, "taskmgr.exe"),
                new Commande("Outils", "Gestionnaire de périphériques", "Pilotes et matériel", O, "devmgmt.msc"),
                new Commande("Outils", "Gestion des disques", "Créer, formater, lettrer", O, "diskmgmt.msc"),
                new Commande("Outils", "Observateur d'événements", "Tous les journaux d'erreurs", O, "eventvwr.msc"),
                new Commande("Outils", "Services", "Démarrer ou arrêter un service", O, "services.msc"),
                new Commande("Outils", "Informations système", "Le détail complet du matériel", O, "msinfo32.exe"),
                new Commande("Outils", "Moniteur de ressources", "Qui utilise disque, réseau, CPU", O, "resmon.exe"),
                new Commande("Outils", "Historique de fiabilité", "Plantages, jour par jour", O, "perfmon.exe /rel"),
                new Commande("Outils", "Configuration du système", "Mode sans échec, démarrage", O, "msconfig.exe"),
                new Commande("Outils", "Diagnostic DirectX", "Carte graphique et son", O, "dxdiag.exe"),
                new Commande("Outils", "Éditeur du Registre", "Pour utilisateurs avertis", O, "regedit.exe"),
                new Commande("Outils", "Invite de commandes", "Terminal CMD", O, "cmd.exe"),
                new Commande("Outils", "PowerShell", "Terminal PowerShell", O, "powershell.exe"),
                new Commande("Réglages", "Windows Update", "Chercher les mises à jour", O, "ms-settings:windowsupdate"),
                new Commande("Réglages", "Désinstaller un programme", "La liste classique de Windows", O, "appwiz.cpl"),
                new Commande("Réglages", "Connexions réseau", "Cartes réseau et IP fixe", O, "ncpa.cpl"),
                new Commande("Redémarrage", "Redémarrer vers le BIOS", "Entre directement dans l'UEFI", C, "shutdown /r /fw /t 5").EnAdmin()
                    .Confirmer("Le PC va redémarrer dans 5 secondes et ouvrir le BIOS. Enregistrer son travail avant.\n\nFonctionne seulement sur les PC en UEFI."),
                new Commande("Redémarrage", "Options de démarrage avancées", "Dépannage, sans échec, clé USB", C, "shutdown /r /o /t 5")
                    .Confirmer("Le PC va redémarrer dans 5 secondes. Enregistrer son travail avant.")
            ),

            new Onglet(ADistance, "Prendre la main sur un PC pour le dépanner. Toujours avec l'accord de la personne, et jamais pour un inconnu qui appelle.",
                new Commande("Inclus dans Windows", "Assistance rapide", "Aider quelqu'un avec un code (Internet)", O, "ms-quick-assist:"),
                new Commande("Inclus dans Windows", "Bureau à distance", "Se connecter à un PC du réseau", O, "mstsc.exe"),
                new Commande("Inclus dans Windows", "Autoriser le Bureau à distance", "Réglage du PC à dépanner (Windows Pro)", O, "ms-settings:remotedesktop"),
                new Commande("Vérifier ce PC", "Ce PC est-il joignable ?", "Nom, adresse IP, Bureau à distance actif", P,
                    "$e = (Get-ItemProperty 'HKLM:\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion').EditionID; 'Nom du PC : ' + $env:COMPUTERNAME; 'Édition de Windows : ' + $e; if ($e -like 'Core*') { 'Windows Famille : ce PC peut se connecter à un autre, mais ne peut pas être contrôlé par le Bureau à distance.' } elseif ((Get-ItemProperty 'HKLM:\\SYSTEM\\CurrentControlSet\\Control\\Terminal Server').fDenyTSConnections -eq 0) { 'Bureau à distance : ACTIVÉ' } else { 'Bureau à distance : désactivé' }; Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' } | Format-Table InterfaceAlias, IPAddress -AutoSize"),
                new Commande("Vérifier ce PC", "Logiciels de contrôle présents", "Repère un accès laissé par un arnaqueur", P,
                    "$m = 'AnyDesk|TeamViewer|RustDesk|DWAgent|DWService|UltraViewer|Supremo|ScreenConnect|ConnectWise|LogMeIn|GoToAssist|Splashtop|AeroAdmin|Ammyy|VNC|Radmin|Remote Utilities|Atera|HopToDesk|Chrome Remote Desktop|chromoting'; $r = @(Get-Process | Where-Object { $_.ProcessName -match $m } | Select-Object @{ n = 'Type'; e = { 'En cours' } }, @{ n = 'Nom'; e = { $_.ProcessName } }); $r += @(Get-Service -ErrorAction SilentlyContinue | Where-Object { $_.Name -match $m -or $_.DisplayName -match $m } | Select-Object @{ n = 'Type'; e = { 'Service' } }, @{ n = 'Nom'; e = { $_.DisplayName } }); $r += @(Get-ItemProperty 'HKLM:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*', 'HKLM:\\Software\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*', 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*' -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -match $m } | Select-Object @{ n = 'Type'; e = { 'Installé' } }, @{ n = 'Nom'; e = { $_.DisplayName } }); if ($r.Count) { $r | Sort-Object Type, Nom -Unique | Format-Table -AutoSize; 'Si la personne n a pas demandé ce logiciel : couper Internet, le désinstaller, changer les mots de passe.' } else { 'Aucun logiciel connu de prise en main trouvé.' }")
            ),

            new Onglet("Tests matériel", "Vérifie que l'écran, le clavier et le son fonctionnent, et mesure la puissance du PC.",
                new Commande("Tests", "Écran", "Couleurs unies pour voir les pixels morts", Genre.Interne, "ecran"),
                new Commande("Tests", "Clavier", "Affiche chaque touche pressée", Genre.Interne, "clavier"),
                new Commande("Tests", "Haut-parleur gauche", "Joue un son à gauche", Genre.Interne, "gauche"),
                new Commande("Tests", "Haut-parleur droit", "Joue un son à droite", Genre.Interne, "droite"),
                new Commande("Tests", "Webcam", "Ouvre l'application Caméra", O, "microsoft.windows.camera:"),
                new Commande("Tests", "Micro et son", "Réglages du son de Windows", O, "ms-settings:sound"),
                new Commande("Tests", "Mémoire RAM", "Test au redémarrage (Windows)", O, "mdsched.exe"),
                new Commande("Note du PC (WinSAT)", "Calculer la note", "Mesure de Windows, plusieurs minutes", P,
                    "$w = Join-Path ([Environment]::SystemDirectory) 'winsat.exe'; if (-not (Test-Path $w)) { 'WinSAT est absent de ce Windows.' } elseif (Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue | Where-Object { $_.BatteryStatus -eq 1 }) { 'PC portable sur batterie : brancher le chargeur, puis recommencer.' } else { 'Mesure en cours, ne pas utiliser le PC...'; ''; $null = & $w formal -restart clean 2>&1; if ($LASTEXITCODE -ne 0) { 'WinSAT s est arrêté avec le code ' + $LASTEXITCODE + '. La note ci-dessous peut être ancienne.'; '' } $n = Get-CimInstance Win32_WinSAT -ErrorAction SilentlyContinue; if ($n -and $n.WinSPRLevel -gt 0) { 'Note du PC : {0:0.0} sur 9,9 (la plus basse des notes)' -f $n.WinSPRLevel; ''; 'Processeur : {0:0.0}' -f $n.CPUScore; 'Mémoire    : {0:0.0}' -f $n.MemoryScore; 'Graphismes : {0:0.0}' -f $n.GraphicsScore; 'Disque     : {0:0.0}' -f $n.DiskScore; if ($n.WinSATAssessmentState -eq 2) { ''; 'Le matériel a changé depuis cette mesure : la recalculer.' } } else { 'Pas encore de note : cliquer sur Calculer la note.' } }").EnAdmin(),
                new Commande("Note du PC (WinSAT)", "Voir la note", "Affiche la dernière note calculée", P,
                    "$n = Get-CimInstance Win32_WinSAT -ErrorAction SilentlyContinue; if ($n -and $n.WinSPRLevel -gt 0) { 'Note du PC : {0:0.0} sur 9,9 (la plus basse des notes)' -f $n.WinSPRLevel; ''; 'Processeur : {0:0.0}' -f $n.CPUScore; 'Mémoire    : {0:0.0}' -f $n.MemoryScore; 'Graphismes : {0:0.0}' -f $n.GraphicsScore; 'Disque     : {0:0.0}' -f $n.DiskScore; if ($n.WinSATAssessmentState -eq 2) { ''; 'Le matériel a changé depuis cette mesure : la recalculer.' } } else { 'Pas encore de note : cliquer sur Calculer la note.' }")
            )
        };

        // Si le groupe porte le nom d'un onglet, le bouton s'affiche dans cet onglet.
        // Outils à déposer dans le dossier "Outils". Le motif reconnaît le nom du fichier .exe.
        public static readonly OutilPortable[] Portables =
        {
            new OutilPortable("Matériel", "CrystalDiskInfo", "Santé SMART détaillée des disques", @"^DiskInfo(64|32|A64)?S?\.exe$", "https://crystalmark.info/en/software/crystaldiskinfo/"),
            new OutilPortable("Matériel", "CPU-Z", "Processeur, carte mère, mémoire", @"^cpuz.*\.exe$", "https://www.cpuid.com/softwares/cpu-z.html"),
            new OutilPortable("Matériel", "LibreHardwareMonitor", "Températures et ventilateurs", @"^LibreHardwareMonitor.*\.exe$", "https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases"),
            new OutilPortable("Nettoyage", "BleachBit", "Nettoie les fichiers inutiles", @"^bleachbit\.exe$", "https://www.bleachbit.org/download/windows"),
            new OutilPortable("Nettoyage", "Bulk Crap Uninstaller", "Désinstalle proprement, en série", @"^BCUninstaller\.exe$", "https://www.bcuninstaller.com/"),
            new OutilPortable("Nettoyage", "WinDirStat", "Montre ce qui remplit le disque", @"^WinDirStat.*\.exe$", "https://windirstat.net/"),
            new OutilPortable("Virus", "AdwCleaner", "Enlève publicités et barres d'outils", @"^adwcleaner.*\.exe$", "https://www.malwarebytes.com/adwcleaner"),
            new OutilPortable("Virus", "Microsoft Safety Scanner", "Second avis (valable 10 jours)", @"^MSERT.*\.exe$", "https://learn.microsoft.com/defender-endpoint/safety-scanner-download"),
            new OutilPortable("Virus", "Autoruns", "Tout ce qui se lance au démarrage", @"^Autoruns(64a?)?\.exe$", "https://learn.microsoft.com/sysinternals/downloads/autoruns"),
            new OutilPortable("Virus", "Process Explorer", "Gestionnaire des tâches avancé", @"^procexp(64a?)?\.exe$", "https://learn.microsoft.com/sysinternals/downloads/process-explorer"),
            new OutilPortable("Récupération", "PhotoRec", "Récupère les fichiers supprimés", @"^qphotorec_win\.exe$", "https://www.cgsecurity.org/wiki/TestDisk_Download"),
            new OutilPortable("Récupération", "TestDisk", "Répare les partitions perdues", @"^testdisk_win\.exe$", "https://www.cgsecurity.org/wiki/TestDisk_Download"),
            new OutilPortable(Pilotes, "Snappy Driver (SDIO)", "Trouve les pilotes, même hors ligne", @"^SDIO.*\.exe$", "https://www.glenn.delahoy.com/snappy-driver-installer-origin/"),
            new OutilPortable(ADistance, "RustDesk", "Libre et gratuit, même à l'école", @"^rustdesk.*\.exe$", "https://github.com/rustdesk/rustdesk/releases/latest").OuInstalle(@"RustDesk\rustdesk.exe"),
            new OutilPortable(ADistance, "DWService", "Agent libre, contrôle par navigateur", @"^dwagent.*\.exe$", "https://www.dwservice.net/en/download.html"),
            new OutilPortable(ADistance, "AnyDesk", "Gratuit en usage privé seulement", @"^AnyDesk.*\.exe$", "https://anydesk.com/en/downloads/windows").OuInstalle(@"AnyDesk\AnyDesk.exe"),
            new OutilPortable(ADistance, "TeamViewer", "Complet, gratuit en usage privé", @"^TeamViewer(?!QS).*\.exe$", "https://www.teamviewer.com/en/download/windows/").OuInstalle(@"TeamViewer\TeamViewer.exe"),
            new OutilPortable(ADistance, "QuickSupport", "TeamViewer, côté PC à dépanner", @"^TeamViewerQS.*\.exe$", "https://www.teamviewer.com/en/download/windows/"),
            new OutilPortable("Clés USB", "Rufus", "Crée une clé USB de démarrage", @"^rufus.*\.exe$", "https://rufus.ie/fr/"),
            new OutilPortable("Clés USB", "Memtest86+", "Clé USB qui teste la RAM à fond", @"^mt86plus.*\.exe$", "https://www.memtest.org/")
        };
    }
}
