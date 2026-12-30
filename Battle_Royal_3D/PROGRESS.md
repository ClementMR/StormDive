# STORMDIVE 2.0 — journal de vérification

[Lancer la version Windows](Builds/Windows/STORMDIVE/STORMDIVE.exe) · [Archive Windows 64 bits](Builds/STORMDIVE-Win64.zip) · [Guide du jeu et du LAN](README.md) · [Crédits](CREDITS.md)

## Point de départ

Le projet existant utilise Unity 6000.3.11f1, URP et une scène principale. La version précédente a été lancée avant les modifications. Les [captures antérieures](Checks/AvantV2/), les [5 tests EditMode](Checks/CasierEdit.xml) et les [10 tests PlayMode](Checks/SalonPlayFinal.xml) permettent de comparer les versions. Le dossier de travail ne contient pas de dépôt Git. Les identifiants de script, la scène et les GUID existants restent en place. L’ancien exécutable reste dans son dossier.

Le combat et l’IA utilisaient les mêmes objets de jeu locaux. La partie solo s’arrêtait à la mort du pilote humain. Chaque victime possède maintenant un événement unique qui garde la cause, l’arme, le tireur ou lanceur éventuel, la direction et les dégâts échangés. L’hôte conserve la simulation des bots, les objets, la physique des grenades et le classement après sa propre élimination. Le client transmet ses commandes et reçoit les états de la manche avec leurs identifiants.

## Profil Windows

Le premier lancement a signalé sept préférences importées. La comparaison en lecture seule des deux profils Windows a retrouvé les mêmes valeurs pour les sept clés. Sensibilité 0,17108734, volume 0,77530342, AZERTY, qualité élevée, tenue Abysses, planeur Manta et emote Pas du Levant. L’ancien profil n’a pas été modifié. Pour un profil vierge, le client de diagnostic ignore les préférences et vérifie les valeurs initiales. Aucun nouveau compte Windows n’a été créé.

## Réseau local

Le choix des sockets .NET permet de conserver la compilation hors ligne, avec les paquets déjà installés. Le jeu filtre les adresses IPv4 locales et utilise TCP pour les commandes et la simulation, UDP pour découvrir les salons. Ce mode est destiné à un réseau privé de confiance. Aucun réglage du pare-feu n’a été modifié.

Les scénarios de [TestLan.ps1](Tools/TestLan.ps1) utilisent deux processus du même exécutable Windows sans rendu. Le client se connecte à l’hôte par TCP sur 127.0.0.1. Le diagnostic utilise un terrain de test au-dessus de l’île pour stabiliser les distances et la trajectoire des grenades. Les commandes du client empruntent le protocole de jeu. Les trois duels utilisent de vrais tirs. Dans les manches suivantes, des dégâts scénarisés tuent d’abord l’hôte puis le bot afin de contrôler le spectateur et le classement.

| Vérification réseau | Résultat dans les journaux de [l’hôte](Checks/LAN-host.log) et du [client](Checks/LAN-client.log) |
| --- | --- |
| Manches 1 à 3 | Décompte, côtés alternés, tirs distants, consommation de munitions et victoires du client. Score final de 0 à 3 vu par les deux processus. |
| Manche 4 | L’hôte traite son ramassage pendant la même image de simulation que la demande du client. Les deux processus vérifient le retrait du même lot et 107 unités de bois chez l’hôte contre 30 chez le client. |
| Manche 5 | Le client envoie deux demandes de lancer consécutives. Une seule grenade d’impulsion est consommée. Les deux processus mesurent une élévation de 5,76 m du pilote. |
| Manche 6 | Une fumigène est consommée. L’hôte et le client détectent le nuage sur la ligne de vue. |
| Manche 7 | Deux choix successifs sur une même caisse ne donnent qu’une récompense. L’hôte et le client montent dans le même courant. |
| Manches 4 à 7 | L’hôte éliminé observe le client survivant. Les deux processus constatent le même vainqueur, les mêmes places et un événement par victime. Chaque relance vérifie qu’il reste une caméra, un gestionnaire d’interface et un écouteur audio, sans effet de la manche précédente. |
| Retour au salon | Départ du client, recherche UDP en boucle locale, reconnexion et fermeture explicite du salon. Le client vérifie le texte reçu et son retour au menu réseau. |

Les premiers essais ont conduit à synchroniser les demandes de ramassage dans la même image et à terminer l’écriture TCP avant la fermeture du salon. La vérification finale exige le message de fermeture volontaire de l’hôte. Un simple arrêt du flux ne suffit plus.

## Vérifications Unity

- [11 tests EditMode](Checks/StormEdit.xml) pour l’inventaire, les commandes, les cercles de brume, les IPv4 locales, les accents et les trames TCP scindées, regroupées ou invalides.
- [16 tests PlayMode](Checks/StormPlayFinal.xml) pour le solo, le vol, le casier, les constructions, les soins, les échanges de dégâts, les chutes, les grenades posthumes, les écrans de fumée et les caisses. Les tests comparent notamment la visibilité d’un bot avant et après le nuage, la trajectoire contre un obstacle mince et l’exposition aux fragments de part et d’autre d’un mur.
- Un test PlayMode réserve huit places avec un hôte Unity et sept connexions TCP simulées. Il vérifie la limite de douze pilotes avec quatre bots, le refus d’une version incompatible et d’un salon complet, un port occupé, l’annulation du décompte, une arrivée tardive et le départ d’un invité en cours de manche.

## Distribution Windows

La [compilation finale](Checks/StormWindowsFinal.log) utilise Windows 64 bits, Mono et la scène existante. Les ressources vérifiées comprennent le pilote, ses variantes, les grenades, les modules du décor, les shaders, le logo et les commandes. Le fichier `app.info` du lecteur indique STORMDIVE. L'exécutable a été lancé depuis son dossier de compilation.

Les 179 fichiers distribuables de l’archive ont été décompressés en mémoire pour comparer leurs empreintes SHA-256 à celles des fichiers du build. Le répertoire de symboles de développement est exclu. L’archive pèse 40 035 547 octets.

Empreinte SHA-256 de l’archive  
`B73E7C0954A23F60ABE69E0DA8DC99959E33A7349A39E443ABE6398DDB38163C`

Le [parcours autonome de la copie extraite du ZIP](Checks/ArchiveSolo.log) s’est terminé avec un survivant à 357,6 secondes de simulation. Le scénario de bilan suivant s’est achevé et le lecteur a renvoyé le code de sortie 0. Ce test en fenêtre masquée contrôle le chargement, la simulation et l’arrêt. Les images du tableau proviennent des deux parcours en fenêtre visible.

## Contrôle visuel Windows

| Écran | Avant la V2 | 1280 × 720 | 1920 × 1080 |
| --- | --- | --- | --- |
| Accueil | [Menu](Checks/AvantV2/Menu.png) | [Menu](Checks/V2-1280/Menu.png) | [Menu](Checks/V2-1920/Menu.png) |
| Salon de démonstration | — | [Salon](Checks/V2-1280/Salon.png) | [Salon](Checks/V2-1920/Salon.png) |
| HUD | [Rue](Checks/AvantV2/Rue.png) | [Rue](Checks/V2-1280/Rue.png) | [Rue](Checks/V2-1920/Rue.png) |
| Grenade | — | [Visée](Checks/V2-1280/Grenade.png) | [Visée](Checks/V2-1920/Grenade.png) |
| Caisse à turbine | — | [Choix](Checks/V2-1280/Turbine.png) | [Choix](Checks/V2-1920/Turbine.png) |
| Carte | [Carte](Checks/AvantV2/Carte.png) | [Carte](Checks/V2-1280/Carte.png) | [Carte](Checks/V2-1920/Carte.png) |
| Inventaire | [Sac](Checks/AvantV2/Inventaire.png) | [Sac](Checks/V2-1280/Inventaire.png) | [Sac](Checks/V2-1920/Inventaire.png) |
| Impact | — | [Séquence](Checks/V2-1280/Impact.png) | [Séquence](Checks/V2-1920/Impact.png) |
| Élimination scénarisée | — | [Bilan](Checks/V2-1280/Elimination.png) | [Bilan](Checks/V2-1920/Elimination.png) |
| Fin du parcours solo | [Fin](Checks/AvantV2/Fin.png) | [Classement](Checks/V2-1280/Fin.png) | [Classement](Checks/V2-1920/Fin.png) |

Les captures en fenêtre masquée étaient noires. Les captures retenues proviennent du jeu visible et de ses deux boutons de diagnostic. Le salon présenté utilise trois noms fictifs. La première manche accélère la simulation et déplace le joueur pour suivre le refuge. Une seconde manche scénarise un échange de tirs avec Iris pour faire apparaître la cause, le badge du bot et le bilan sur dix secondes. Les essais ont conduit à renforcer les contours de la légende de carte, le contraste de l’écran d’impact et à séparer la mesure de performance de la version affichée.

Les [journaux des deux parcours](Checks/ParcoursV2Final.txt) distinguent la manche accélérée avec onze bots et la séquence de bilan scénarisée. Les 19 chemins de navigation vérifiés sont complets à chaque passage. Sur ce PC équipé d’une RTX 4050 Laptop, le compteur à Port Safran a indiqué 144,0 images/s en 1080p et 144,1 en 720p. Les deux manches accélérées se sont terminées avec un survivant, après respectivement 358,1 et 361,4 secondes de jeu. Les 22 captures de chaque parcours ont été contrôlées pour leur taille et leur résolution.

## Points restant à vérifier

- Un seul PC était accessible. La découverte entre deux PC, les aléas du Wi-Fi, la latence réelle et une partie à huit joueurs sur des machines distinctes restent à essayer. Les essais à deux processus comparent les états du jeu. Ils ne mesurent pas la synchronisation visuelle de deux écrans physiques.
- Un [premier parcours interactif](Checks/ParcoursV2.txt) a signalé des allocations temporaires Unity `JobTempAlloc` à la fermeture. Lors des [essais visuels finaux](Checks/DiagnosticFermeture.txt), après le retour au menu et la commande Quitter, un plantage du lecteur est survenu après l’arrêt du système d’entrées. La pile native passe par `UIAutomationCore` et Unity. La cause exacte reste inconnue. La mesure d’images par seconde sur quatre secondes à Port Safran ne décrit pas une session entière.
- Le [nouvel essai de Quitter depuis l’accueil](Checks/RetourMenu.txt) après redémarrage n’a pas reproduit le plantage. L’avertissement `JobTempAlloc` persiste. Aucune modification du système Windows n’a été appliquée pour le contourner.
- La typographie utilise Bahnschrift et Segoe UI depuis Windows, sans distribution de fichiers de police. Les familles Barlow Condensed et Inter n’étaient pas disponibles sur ce PC.

## Feuille de route

Les petites motos tout-terrain restent une piste pour la V3.
