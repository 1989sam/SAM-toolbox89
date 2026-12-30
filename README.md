# SAM-toolbox89

![Icône](logo/logo.png)

Boîte à outils de maintenance Windows, gratuite et sans installation, faite pour les cours de maintenance.
Fonctionne sous Windows 10 et 11, même sans Internet.

## Utilisation

1. Télécharger `SAM-toolbox89.exe` et le placer dans un dossier ou sur une clé USB.
2. Double-cliquer dessus.

Au premier lancement, Windows peut afficher « Windows a protégé votre ordinateur ». Le programme est signé avec un certificat personnel que Windows ne connaît pas. Cliquer sur « Informations complémentaires », puis « Exécuter quand même », seulement si le fichier vient bien de ce dépôt.

## Les onglets

| Onglet | À quoi ça sert |
|---|---|
| Accueil | Utilisation et température du processeur et de la carte graphique, connexion Internet, matériel, BIOS, disques, rapport à enregistrer |
| Scripts | Commandes réseau et système prêtes à cliquer |
| Disques | Santé, usure, espace libre, CHKDSK |
| Réparation | SFC, DISM, réseau, imprimante, Windows Update |
| Pilotes | Pilotes manquants, génériques ou anciens, recherche de mises à jour, sauvegarde |
| Sécurité | Antivirus, pare-feu, comptes |
| Windows | Raccourcis vers les outils de Windows et le BIOS |
| À distance | Assistance rapide, Bureau à distance, RustDesk, DWService, AnyDesk, TeamViewer |
| Tests matériel | Écran, clavier, haut-parleurs, webcam, RAM, note du PC (WinSAT) |
| Outils portables | Lance les logiciels rangés dans le dossier `Outils` |
| Notes | Carnet d'intervention |

La commande exacte s'affiche avant chaque résultat, pour apprendre en même temps.
Les boutons marqués « admin » demandent les droits administrateur.

## Outils portables

Les logiciels ne sont pas fournis : chaque bouton « à télécharger » ouvre la page officielle.
Une fois le logiciel décompressé dans le dossier `Outils`, le bouton passe à « prêt » et marche hors ligne.
Vérifier la licence de chaque logiciel avant de l'utiliser à l'école.

## Température du processeur

Windows ne la donne pas de façon fiable. Elle est lue dans LibreHardwareMonitor (gratuit), à placer dans `Outils`.
Le bouton de l'Accueil guide pas à pas. La température de la carte graphique, elle, s'affiche sans rien installer.

## Prise en main à distance

- Toujours avec l'accord de la personne dont on contrôle le PC.
- Ne jamais donner l'accès à un inconnu qui appelle ou à une fenêtre qui affiche un numéro : c'est une arnaque connue.
- AnyDesk et TeamViewer sont gratuits pour un usage privé seulement. À l'école, préférer l'Assistance rapide, le Bureau à distance, RustDesk ou DWService.

## Mise à jour

Le programme vérifie au démarrage s'il existe une version plus récente sur GitHub. Le bouton en haut à droite l'installe et relance le programme.
Seules les versions signées avec la clé INFANTINO sont acceptées. Sans Internet, tout le reste fonctionne.

## Modifier le programme

- Ajouter un bouton : copier une ligne dans `src/Catalogue.cs`.
- Fabriquer le .exe : double-cliquer sur `compiler.bat` (rien à installer).
- Publier une version : augmenter le numéro dans `src/Programme.cs`, compiler, puis faire glisser la clé `.pfx` sur `signer.bat`. Il signe le .exe et crée `maj.txt`. Envoyer les deux ensemble sur GitHub.
- La clé `.pfx` ne doit jamais être mise dans ce dépôt.
