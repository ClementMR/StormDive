# STORMDIVE

Battle royale 3D en solo et en réseau local, développé avec Unity et URP.

Dans Unity Hub, ouvrez le dossier [Battle_Royal_3D](Battle_Royal_3D/) avec Unity **6000.3.11f1**. Ouvrez ensuite la scène `Assets/Scenes/Sillage.unity` et lancez la partie.

Pour générer le jeu, choisissez **STORMDIVE → Compiler pour Windows** ou **Compiler pour Linux** dans Unity. Pour Linux x86-64, ajoutez le module **Linux Build Support (Mono)** de la même version dans Unity Hub. Le jeu est généré dans `Battle_Royal_3D/Builds/Linux/STORMDIVE/`. Les exécutables, les captures de diagnostic et les journaux de tests sont générés localement et exclus du dépôt.

## Archives pour GitHub Releases

Après les trois compilations Unity, lancez `pwsh -File ./Package-Builds.ps1` depuis la racine du dépôt avec PowerShell 7.3 ou ultérieur. Le script vérifie les fichiers puis produit les archives suivantes dans `Battle_Royal_3D/Builds/`.

| Plateforme | Archive | Lancement après extraction |
|---|---|---|
| Windows 64 bits | `STORMDIVE-Win64.zip` | `STORMDIVE.exe` |
| Linux x86-64 | `STORMDIVE-Linux-x86_64.tar.gz` | `STORMDIVE/STORMDIVE.x86_64` |
| Android ARM64 | `STORMDIVE-Android-arm64.zip` | Installer `STORMDIVE.apk` |

Joignez les trois archives et `SHA256SUMS.txt` à la release. Les dossiers de débogage Unity sont exclus.

## Manettes Xbox et PlayStation

Sur Windows, Linux et Android, utilisez une manette reconnue par Unity comme manette de jeu. Bougez un stick ou pressez un bouton pour activer les indications de la manette. Sur téléphone, touchez l’écran pour retrouver les commandes tactiles. Selon le pilote, une manette PlayStation peut être identifiée comme une manette générique et afficher les lettres Xbox.

| Action | Xbox | PlayStation |
|---|---|---|
| Naviguer dans les menus | Stick gauche ou croix directionnelle | Stick gauche ou croix directionnelle |
| Valider / revenir | A / B | Croix / Rond |
| Se déplacer / regarder | Stick gauche / droit | Stick gauche / droit |
| Sprinter / s’accroupir ou glisser en sprint | Clic du stick gauche / B | L3 / Rond |
| Sauter, ouvrir ou replier le planeur | A | Croix |
| Viser / tirer ou utiliser | LT / RT | L2 / R2 |
| Interagir à proximité, sinon recharger | X | Carré |
| Changer d’objet ou de pièce de construction | LB / RB | L1 / R1 |
| Mode construction | Clic du stick droit | R3 |
| Pivoter / poser / quitter la construction | X / RT / LT | Carré / R2 / L2 |
| Inventaire | Y | Triangle |
| Piolet / roue des emotes | Croix gauche / droite | Croix gauche / droite |
| Carte / pause | View / Menu | Share ou Create / Options |

En jeu, le haut de la croix directionnelle fait avancer et le bas fait reculer. Dans les réglages, ajustez les curseurs avec gauche et droite. Dans le salon, le stick droit fait pivoter le personnage. Utilisez le clavier du PC ou le clavier virtuel Android pour saisir du texte.

## Android

L’APK de test se trouve dans `Battle_Royal_3D/Builds/Android/STORMDIVE.apk`. Transférez-le sur un téléphone Android ARM64, ouvrez-le et installez-le. Le jeu fonctionne en paysage. Pour le recompiler, installez Android Build Support avec le SDK, le NDK et OpenJDK dans Unity Hub, activez Android dans les profils de compilation, puis choisissez **STORMDIVE → Compiler pour Android**.

Déplacez le joystick gauche jusqu’au bord pour sprinter. Glissez à droite pour regarder ou directement sur le bouton de tir pour corriger votre visée. Touchez **Sauter** pour quitter le transport, puis **Planeur** pour déployer l’aile. Touchez la mini-carte pour l’agrandir et une case en bas pour changer d’objet. **II** ouvre la pause. La fréquence cible est réglable entre 30 et 60 images/s.

## Jouer sous Linux sans Unity

Depuis le dossier contenant l’archive Linux, exécutez les commandes suivantes.

```bash
tar -xzf STORMDIVE-Linux-x86_64.tar.gz
cd STORMDIVE
./STORMDIVE.x86_64
```

Gardez l’exécutable, `UnityPlayer.so` et le dossier `STORMDIVE_Data` ensemble. Si votre outil d’extraction a supprimé la permission d’exécution, lancez `chmod +x STORMDIVE.x86_64` avant de démarrer le jeu.

[Guide du jeu et du réseau local](Battle_Royal_3D/README.md) · [Crédits](Battle_Royal_3D/CREDITS.md)
