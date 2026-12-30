# STORMDIVE

**Lancez `Builds/Windows/STORMDIVE/STORMDIVE.exe` puis choisissez Jouer en solo ou Réseau local.** Sur un autre PC Windows 64 bits, extrayez entièrement [STORMDIVE-Win64.zip](Builds/STORMDIVE-Win64.zip) et ouvrez `STORMDIVE.exe` dans le dossier extrait. Gardez les fichiers et sous-dossiers de la version Windows ensemble. Vous pouvez jouer sans installer Unity.

Le premier chargement assemble l’île du Levant et calcule les chemins des bots. En solo, vous affrontez par défaut onze pilotes. Choisissez un toit, trouvez une arme et rejoignez le dernier refuge avant que la brume se referme.

## Jouer à plusieurs sur le réseau local

Utilisez la même version du jeu sur les deux PC, reliés au même réseau Wi-Fi ou Ethernet. L’hôte joue sur le premier PC et simule la partie. Le jeu fonctionne sans compte ni serveur externe.

| Étape | PC de l’hôte | PC invité |
| --- | --- | --- |
| 1 | Ouvrez **Réseau local → Héberger**. Indiquez un pseudo, un nom de salon et un port TCP, par défaut `39770`. | Ouvrez **Réseau local → Rejoindre** et indiquez votre pseudo. |
| 2 | Choisissez le mode, les règles puis **Créer le salon**. Le bouton **Copier** récupère l’adresse et le port. | Cliquez sur **Actualiser**, puis sur le salon trouvé. Vous pouvez aussi coller l’adresse complète dans **IP de l’hôte**, par exemple `192.168.1.24:39770`. |
| 3 | Attendez que les autres pilotes soient prêts. L’hôte est prêt automatiquement. | Cliquez sur **Rejoindre** puis sur **Je suis prêt**. |
| 4 | Cliquez sur **Lancer**. Le compte à rebours dure trois secondes. | Restez dans le salon. Une déconnexion ou l’annulation du statut prêt interrompt le départ. |

En **Battle royale**, choisissez de 2 à 8 places humaines, hôte compris, et de 0 à 10 bots. Le jeu réduit leur nombre pour rester à 12 pilotes au maximum. Trois niveaux de difficulté et une option de construction sont proposés. Deux humains au moins doivent être présents.

Pour un **Duel express**, cliquez sur le sélecteur **Battle royale** dans l’écran d’hébergement. Deux pilotes commencent à Port Safran, sans bots, avec le même équipement, 50 points de bouclier et trois grenades différentes. Le refuge initial a un rayon de 43 m. Les côtés alternent et le premier à trois manches gagnées remporte la série. L’hôte lance la **Manche suivante** depuis le bilan.

**Pendant une manche LAN, le temps continue** quand vous ouvrez la carte, le sac, les réglages ou le menu avec Échap. Après une élimination, choisissez **Observer** puis **Pilote suivant**, ou **Attendre la prochaine manche**. L’observation passe à un autre survivant si la cible meurt. L’hôte éliminé continue de simuler la partie. Au bilan final, **Retour au salon** ramène tout le groupe. Les invités se déclarent à nouveau prêts pour une revanche, sans ressaisir l’adresse.

### Si la connexion échoue

- Si le salon reste invisible, demandez à l’hôte son IPv4 et son port. La recherche automatique utilise UDP `39769`. La connexion directe utilise le port TCP choisi, compris entre 1024 et 65535.
- Si l’adresse affichée commence par `127.`, elle désigne le PC lui-même. Sur le PC hôte, `ipconfig` affiche l’adresse IPv4 de la carte Wi-Fi ou Ethernet utilisée. Vérifiez aussi l’interface choisie si plusieurs réseaux sont actifs.
- Les adresses acceptées sont les IPv4 locales en `10.*`, `172.16.*` à `172.31.*`, `192.168.*`, `169.254.*` et la boucle locale `127.*`. La V2 vise un réseau local de confiance. Les réseaux invités peuvent isoler les appareils. Le jeu ne change pas le pare-feu.
- Si le port est occupé, choisissez-en un autre sur l’hôte et communiquez sa nouvelle valeur. Si le départ a déjà commencé, attendez le retour au salon. Un joueur déconnecté pendant la manche est éliminé. Fermer le salon ou quitter le jeu sur le PC hôte met fin à la session pour tous.

## Première partie en solo

1. **Sautez avec Espace** depuis la plateforme. Dirigez-vous vers le Phare des Dunes, les Salines ou Port Safran. Réappuyez sur Espace pour ouvrir le planeur. Il s’ouvre automatiquement à proximité du sol pendant le largage. Vous pouvez le replier à plus de 24 m du sol, hors poussée d’une turbine.
2. **Ramassez avec E**. Une caisse ordinaire libère une arme, des munitions, un soin ou une recharge de bouclier, du bois et parfois des grenades. Ramassez chaque objet séparément. Si les cinq cases sont occupées, choisissez celle à remplacer et confirmez avec **Échanger**.
3. **Protégez-vous**. Vous commencez avec 30 unités de bois, soit trois pièces. Posez un mur devant vous, puis une rampe sans avancer. Montez et ajoutez un sol au bord supérieur. Un aperçu rouge indique une pose refusée, sans coût. Récoltez du bois au piolet sur les pins et les caisses en bois.
4. **Suivez le cercle blanc**. La limite violette avance en quatre phases puis se referme. La brume retire des PV à travers le bouclier. Les courants turquoise près des turbines ouvrent votre voile et vous font regagner de l’altitude. Le bruit signale votre passage. Atterrissez avant de tirer.

## Commandes

| Action | AZERTY | QWERTY |
| --- | --- | --- |
| Avancer, gauche, reculer, droite | Z Q S D | W A S D |
| Regarder, viser, tirer | Souris, clic droit, clic gauche | Idem |
| Sprinter, sauter ou se larguer | Maj gauche, Espace | Idem |
| Ouvrir ou replier le planeur en vol | Espace | Idem |
| S’accroupir ou glisser en sprint | Ctrl gauche | Idem |
| Ramasser, ouvrir, échanger | E | Idem |
| Recharger | R | Idem |
| Changer d’emplacement | Molette ou 1 à 5 sans Maj | Idem |
| Inspecter et organiser le sac | Tab | Idem |
| Utiliser un soin ou une recharge | Sélectionner puis clic gauche | Idem |
| Préparer, lancer ou annuler une grenade | Maintenir le clic gauche, relâcher ou faire un clic droit | Idem |
| Équiper le piolet et frapper | F puis clic gauche | Idem |
| Mur, sol, rampe | A, X, C | Q, X, C |
| Poser, tourner de 90°, sortir | Clic gauche, R, clic droit | Idem |
| Emote favorite ou interruption | B | Idem |
| Roue des emotes au sol | G puis clic | Idem |
| Carte, menu | M, Échap | Idem |

Les profils utilisent les positions physiques du clavier. Sur un AZERTY français classique, les cinq premières touches de la rangée numérique correspondent à `& é " ' (`. En solo, le menu, la carte, le sac et la roue des emotes suspendent la manche.

### Sac, armes et grenades

Avec **Tab**, sélectionnez une case pour examiner son contenu. Cliquez sur **Déplacer** puis sur la destination pour permuter deux objets. Chaque arme conserve son chargeur. **Déposer au sol** laisse l’objet à proximité. **Équiper** referme le sac. Le bois et la réserve de cartouches sont partagés hors des cinq cases.

La molette saute les cases vides. Si vous tirez à vide, le pilote recharge ou cherche une arme encore chargée lorsque la réserve est épuisée. Relâchez la gâchette et cliquez de nouveau pour tirer.

Pour lancer une grenade, équipez-la au sol et maintenez le clic gauche. La courbe indique la trajectoire prévue et une sphère marque le premier rebond. Relâchez pour lancer, ou faites un clic droit pour annuler et garder la grenade.

| Grenade | Pile maximale | Délai | Effet avec les réglages initiaux |
| --- | --- | --- | --- |
| Fragmentation | 3 | 2,1 s | Un signal accélère avant l’explosion. Les dégâts diminuent avec la distance jusqu’à 7 m. Les murs protègent et les constructions peuvent céder. |
| Fumigène | 2 | 1,3 s | Le nuage de 5,4 m de rayon masque la vue des pilotes et des bots pendant 10 s. Les balles le traversent. |
| Impulsion | 3 | 0,46 s | La poussée agit jusqu’à 6,5 m, y compris sur le lanceur. La réception peut blesser. |

### Caisse à turbine

Repérez les caisses entourées d’anneaux or et turquoise, surmontées d’une double flèche. Il peut y en avoir jusqu’à trois en plein air par manche classique. Appuyez sur **E** et choisissez **deux fumigènes** ou **deux recharges de bouclier**. Si les cinq cases sont occupées, le panneau indique l’éventuel remplacement. **Échap** laisse la caisse fermée.

Le choix déclenche une turbine audible et visible qui déploie le planeur des pilotes à proximité. Pendant six secondes, tout pilote dans un rayon de 3,8 m peut profiter du courant, adversaires compris. En réseau, la manche continue pendant votre choix. Le premier choix valide reçu par l’hôte remporte le butin.

### Comprendre une élimination

Le bilan indique le rang, le temps de survie, les éliminations, les dégâts et, le cas échéant, la distance du tir réussi le plus lointain. Face à un adversaire, il montre aussi les dégâts échangés avec lui pendant les dix dernières secondes. Un badge identifie les bots. En LAN, le cumul des éliminations et des dégâts suit les revanches du salon.

La caméra d’élimination s’oriente brièvement vers la provenance de l’impact. Il s’agit d’une mise en scène locale. **Passer** l’interrompt et **Réglages → Mouvements réduits** permet de la désactiver. Le butin tombe dès l’élimination. En solo, choisissez **Rejouer** ou **Menu**.

- Une grenade à fragmentation reste attribuée à son lanceur après un rebond ou son élimination.
- Une chute retire 10 PV par mètre au-delà de 6 m, sans absorber de bouclier. Une impulsion ne donne le crédit de l’élimination à son auteur que si la première réception est fatale dans les six secondes. Ouvrir le planeur ou prendre un courant ascendant rompt ce lien. Une autre impulsion remplace la précédente.
- La brume, la mer, une chute ordinaire et une grenade lancée contre soi ont leur propre cause. Un tir antérieur ne suffit pas à attribuer l’élimination à un adversaire.

## Casier, réglages et ancien profil

Dans le **Salon**, glissez sur le pilote pour le faire pivoter et cliquez sur **0°** pour rétablir l’angle. Les vignettes d’équipement ouvrent le **Casier**. Sélectionnez une variante pour la voir en 3D, puis **Équiper** pour conserver le choix. Une coche identifie l’option enregistrée. Dans **Arsenal**, comparez les armes et faites tourner les modèles.

| Catégorie | Choix disponibles |
| --- | --- |
| Tenues | Safran, Abysses, Braise, Boréale |
| Planeurs | Alizé, Manta, Fulgur, Aurore |
| Emotes | Salut, Pas du Levant, Capitaine, Ovation |

Les **Réglages** couvrent volume, sensibilité, clavier, qualité graphique, mouvements réduits et taille de l’interface en jeu de 85 à 120 %. Choisissez **Enregistrer**.

Au premier lancement de la V2 sous Windows, `ProfileMigration.cs` lit l’ancien profil `HKEY_CURRENT_USER\Software\DefaultCompany\Sillage` et copie les préférences manquantes vers `HKEY_CURRENT_USER\Software\DefaultCompany\STORMDIVE`. Cela concerne le volume, la sensibilité, le clavier, la qualité et les trois choix du casier. Les valeurs d’origine et les réglages déjà présents restent intacts. Le marqueur `stormdive.profile.v2` évite de répéter l’import. Cette migration concerne l’exécutable Windows. Les préférences de l’éditeur sont distinctes.

## Ouvrir et modifier le projet Unity

Ouvrez ce dossier dans **Unity 6000.3.11f1**, puis `Assets/Scenes/Sillage.unity` et appuyez sur Play. La scène, le dossier `Assets/Sillage` et l’espace de noms C# conservent leurs identifiants historiques pour préserver les références. Les menus techniques de l’éditeur sont **STORMDIVE → Préparer le jeu**, **Vérifier le projet** et **Compiler pour Windows**. Fermez le jeu avant de reconstruire la version x64 Mono.

- `Assets/Sillage/Data/Manche.asset` règle les bots, la difficulté, la construction, la graine et les durées des phases. Par défaut, la fermeture complète arrive après 6 min 28 s. Une manche peut se terminer plus tôt.
- Les fiches `Alize.asset`, `Ressac.asset` et `Mistral.asset` définissent chargeur, cadence, recul, dispersion, dégâts, portée et famille visuelle et sonore. Pour ajouter une arme, dupliquez une fiche, ajoutez-la à la fin de **Weapons** dans **Manche**, puis ajoutez son indice à **Guns** dans **Butin**. Répéter un indice augmente sa fréquence.
- `Butin.asset` contient les soins, les quantités et les réglages des trois grenades. Les champs `limit`, `chance`, `speed`, `fuse`, `radius`, `power` et `duration` règlent la pile, la fréquence, la vitesse initiale, le délai, le rayon, la puissance et la durée de l’effet. La trajectoire dépend aussi de l’angle et des rebonds.
- `Assets/Sillage/Commandes.inputactions` regroupe Pilotage, Combat, Atelier et Menu. Les couches 8 et 9 sont réservées aux pilotes et aux constructions. La navigation utilise les colliders de l’île et les obstacles dynamiques.
- L’interface et la simulation se trouvent dans `Assets/Sillage/Runtime`. Le projet utilise URP 17.3.0, Input System 1.19.0, AI Navigation 2.0.11 et Test Framework 1.6.0.

### Fonctionnement du réseau

La V2 utilise les sockets .NET déjà disponibles dans le projet. Netcode for GameObjects et Unity Transport ne figurent pas dans le manifeste. Ce choix permet de garder les règles de la simulation solo et de construire hors ligne avec les dépendances présentes. `Wire.cs` et `LocalRoom.cs` gèrent le protocole local. La découverte utilise UDP et chaque invité dispose d’une connexion TCP ordonnée avec l’hôte.

`RemoteControls.cs` transmet les commandes. L’hôte arbitre les déplacements, les tirs, le butin, les consommations, les constructions, les grenades, les bots, la brume et le classement. `Replication.cs` transmet l’état du monde environ vingt fois par seconde en jeu et lisse les positions côté client. Les actions dépendent du délai réseau et de la capacité du PC hôte à simuler la manche. Il n’y a ni transfert de l’hébergement ni reprise en cours de manche.

### Sources et export

Une unité Unity vaut un mètre. Les originaux Blender et Blockbench sont dans `ArtSource` et les générateurs dans `Tools`. Consultez [l’atelier des pilotes](ArtSource/Pilot/README.md) pour les tenues, les planeurs et les grenades.

Avec Blender 4.2 accessible dans le PATH, exécutez ces commandes depuis la racine du projet pour contrôler puis exporter les retouches de `Scenery.blend`.

```powershell
blender -b ArtSource/Scenery.blend --python-exit-code 1 --python Tools/Scenery.py -- check
blender -b ArtSource/Scenery.blend --python-exit-code 1 --python Tools/Scenery.py -- export
```

La commande `blender -b --factory-startup --python Tools/Scenery.py` régénère les sources. Conservez une copie des retouches avant de l’utiliser.

## Diagnostics

Sur Windows, après compilation, lancez `.\Tools\TestLan.ps1` dans PowerShell depuis ce dossier. Le script démarre deux processus Windows sans rendu, uniquement sur la boucle locale. Il utilise par défaut le port 41781 en TCP et UDP, modifiable via `-Port`. Il vérifie sept manches et inscrit les résultats dans `Checks/LAN-host.log` et `Checks/LAN-client.log`. Le second processus utilise les valeurs d’un profil vierge sans changer les réglages enregistrés. La vérification utilise des placements et des actions scénarisés. Il faut deux ordinateurs pour vérifier la diffusion sur le Wi-Fi et les règles de pare-feu de chaque PC.

Dans le Test Runner de Unity, lancez EditMode puis PlayMode. Pour accélérer un essai solo, cochez **Fixed Seed** sur **Manche**, choisissez la graine 714 et réglez **Simulation Speed** entre 2 et 8. Rétablissez 1 et décochez **Fixed Seed** ensuite. La graine stabilise les tirages initiaux. La physique et les décisions au fil des images peuvent varier.

Dans le jeu Windows, depuis l’accueil, choisissez **Réglages → Test 720p** ou **Test 1080p**. Gardez la fenêtre visible. Échap interrompt le parcours. La moyenne sur quatre secondes à Port Safran s’affiche au retour. Le scénario déplace le pilote et accélère la simulation. La capture du salon utilise des participants fictifs sans connexion réseau. Un échange de tirs scénarisé sert à contrôler l’écran d’élimination.

Les captures sont classées dans `Checks/V2-1280` ou `Checks/V2-1920` selon la largeur effective. Si le projet n’est pas détecté, le dossier `Checks` se trouve sous `%USERPROFILE%\AppData\LocalLow\DefaultCompany\STORMDIVE`. Le chemin effectif apparaît dans le journal après `CAPTURES`. Le commutateur `-sd-check` permet aussi de lancer le parcours et de fermer le jeu automatiquement à la fin.

```powershell
.\Builds\Windows\STORMDIVE\STORMDIVE.exe -sd-check -screen-width 1280 -screen-height 720 -screen-fullscreen 0
```

Voir [le bilan des essais](PROGRESS.md) et [les crédits](CREDITS.md). Les petites motos tout-terrain restent une piste pour la V3.

