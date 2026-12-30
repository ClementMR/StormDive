# STORMDIVE — Mise à jour V2 du battle royale 3D

Travaille directement sur mon jeu Unity existant. Le nouveau nom officiel du jeu est **STORMDIVE**. La V2 doit me permettre de rejoindre facilement mes amis sur le réseau local, de comprendre chaque élimination et de prendre de nouvelles décisions en combat. Je veux aussi une identité graphique reconnaissable dès le menu principal.

Commence par examiner le projet réel, les consignes du dépôt, les scènes, les prefabs, les scripts, les packages et les modifications locales. Lance la version actuelle si possible. Identifie comment sont gérés les dégâts, la mort, les bots et la fin de partie. Le premier cahier des charges décrit une intention, vérifie ce qui existe vraiment. Fais un plan court puis implémente la V2, teste-la et corrige les problèmes rencontrés.

Garde le travail existant, ma branche Git, la version de Unity et le pipeline de rendu. Préserve le solo hors ligne, les contrôles AZERTY et les fonctionnalités qui marchent. Blender et Blockbench sont installés sur mon PC Windows. Utilise-les si accessibles pour créer les objets et les animations. Ne m’oblige pas à relier moi-même les composants dans l’inspecteur.

## 1. Donner une identité à STORMDIVE

Remplace « Sillage » dans tout ce que voit le joueur, notamment le titre de la fenêtre, les menus, l’écran de chargement, l’icône, le nom de l’exécutable et la documentation. Affiche la version séparément du logo. Conserve les identifiants internes utiles, les GUID et les références sérialisées. Vérifie l’emplacement des sauvegardes et des préférences avant de modifier le nom du produit. Si nécessaire, migre les données au premier lancement sans effacer les originales. Vérifie qu’un ancien profil retrouve ses réglages.

Construis l’identité visuelle autour d’un V qui évoque une voile en piqué et une ligne de vent. Dans le menu, cadre le pilote sur un promontoire, l’île et le front de brume au loin. Anime doucement la voile et les nuages. Garde des zones calmes derrière les textes et donne la priorité aux boutons **Jouer en solo** et **Réseau local**. Prévois Réglages et Quitter.

## 2. Faire comprendre chaque élimination

Aujourd’hui, lorsque je meurs, je ne sais pas qui m’a tué. Corrige d’abord l’attribution des dégâts à la source. Une élimination doit produire un seul événement fiable qui alimente le classement, le fil d’éliminations, les statistiques, le dépôt du butin et l’écran de mort.

### Séquence souhaitée

1. **À l’impact fatal**, coupe les commandes de combat de la victime. Joue une animation courte où le pilote tombe à genoux puis sa voile se désagrège en rubans de lumière. Atténue le son localement. Le butin devient disponible sans attendre la fin de l’animation.
2. **Pendant environ une seconde**, oriente doucement la caméra de la victime vers la provenance du coup fatal. Respecte les murs. Si l’adversaire est caché, indique la direction de l’impact sans révéler sa position en direct. Prévois une option pour réduire le mouvement et un bouton pour passer la séquence.
3. **Affiche immédiatement un résumé lisible.** Exemple fictif pour une partie à douze participants.

> **ÉLIMINÉ PAR NÉBULA**  
> Carabine de précision · 46 m · Tir à la tête  
> **4ᵉ sur 12** · 3 éliminations · 5 min 18 s  
> Dégâts échangés avec Nébula sur les 10 dernières secondes  
> 84 infligés · 126 reçus

Affiche les vraies données. Identifie les bots par un badge discret. Pour une grenade, conserve le lanceur même si le projectile rebondit ou si le lanceur est déjà éliminé. Pour une chute, la brume, la mer ou sa propre grenade, indique la cause exacte. N’attribue jamais automatiquement la mort au dernier adversaire rencontré. Définis la règle pour une chute directement provoquée par une impulsion et teste-la. Masque les informations sans objet.

Ajoute un fil d’éliminations discret, une confirmation pour l’attaquant et un son distinct pour le bouclier brisé. En solo, propose Rejouer et Menu. En LAN, propose Observer et Attendre la prochaine manche. Le mode spectateur suit un survivant, change de cible s’il meurt et ne permet aucune interaction. La caméra de mort est une mise en scène locale. Ne la présente pas comme un replay enregistré.

## 3. Pouvoir jouer entre amis sur le même réseau

Je veux qu’un joueur héberge une partie depuis son PC et que les autres la rejoignent depuis leur propre PC sur le même réseau Wi-Fi ou Ethernet. Aucun compte externe, service cloud ou serveur dédié requis. Commence par rendre un duel à deux fiable, puis vise 2 à 8 joueurs humains avec des bots facultatifs pour compléter jusqu’à 12 participants.

### Parcours du joueur

- **Héberger** ouvre un salon avec pseudo, nom du salon, capacité, bots, difficulté et construction activée ou désactivée. Affiche l’adresse IP locale et le port avec un bouton Copier. L’hôte joue aussi.
- **Rejoindre** propose la saisie directe de l’IP et du port. Une fois ce chemin validé, ajoute la détection des salons sur le réseau local et une action Actualiser. La connexion manuelle doit rester accessible.
- **Salon** affiche joueurs, hôte, places libres, latence, statut Prêt et paramètres choisis. L’hôte lance le compte à rebours. Évite les doubles démarrages et annule le décompte si les conditions de départ ne sont plus réunies.
- **Pendant la manche**, Échap ouvre les options locales sans arrêter la simulation. La mort de l’hôte ne coupe jamais la partie. Une arrivée tardive donne un message indiquant qu’une manche est en cours.
- **Après la manche**, affiche le même vainqueur et le même classement à tous. Permets de revenir ensemble au salon et de lancer une revanche sans ressaisir l’adresse.
- **Déconnexion** traite proprement le départ d’un client. Si l’hôte ferme la session, préviens les autres puis ramène-les au menu. Affiche des erreurs compréhensibles pour une IP incorrecte, un délai dépassé, un port occupé, un salon complet ou une version incompatible. Ne modifie pas automatiquement le pare-feu.

### Règles techniques

Inspecte d’abord la solution réseau déjà présente. Si aucune n’existe, privilégie Netcode for GameObjects avec Unity Transport dans des versions compatibles avec le projet, ou justifie brièvement un autre choix. Utilise une seule solution réseau.

L’hôte arbitre la partie. Les clients envoient leurs actions. L’hôte valide les tirs, dégâts, munitions, ramassages, inventaires, soins, constructions, explosions, éliminations et résultats. Il simule les bots et pilote la zone. Synchronise les apparitions, animations, objets au sol, caisses, structures, chronomètres et changements de phase. Utilise des identifiants stables pour les participants et les objets.

Garde les commandes locales réactives et lisse les déplacements distants. Un seul personnage local reçoit les entrées, la caméra, l’interface et l’écoute audio. Vérifie en particulier le cas de l’hôte qui joue et arbitre en même temps. Une action ne doit jamais être traitée deux fois. Réutilise les règles du solo pour éviter deux versions divergentes du jeu.

## 4. Ajouter trois grenades avec des usages différents

| Objet | Décision proposée au joueur | Comportement attendu |
| --- | --- | --- |
| Grenade à fragmentation | Déloger un adversaire retranché | Rebond, délai audible, dégâts dégressifs, prise en compte des murs et dégâts aux constructions |
| Fumigène | Traverser une rue ou se soigner à couvert | Nuage temporaire qui bloque aussi la vision des bots. Les balles le traversent |
| Grenade d’impulsion | Bondir sur un toit, repousser un adversaire ou échapper à la brume | Poussée sans dégâts directs, interactions avec le relief et attribution correcte des chutes provoquées |

Intègre-les au butin, aux caisses, aux cinq emplacements de l’inventaire et au dépôt après élimination. Crée des modèles 3D, silhouettes, icônes et sons distincts. Rends la taille des piles, la rareté, la portée, la durée et les effets réglables dans l’inspecteur.

En maintenant le clic gauche, montre la trajectoire prévue et le premier rebond. Relâcher lance l’objet, clic droit annule sans consommer. Vérifie que le projectile part du bon côté du mur et ne traverse pas les portes fermées. L’hôte valide la consommation et résout l’effet une seule fois. La fumée doit masquer la même zone pour tous, même avec les effets graphiques au minimum.

## 5. Refaire réellement l’interface et la typographie

Revois le menu, le salon, le HUD, l’inventaire, la carte, les réglages, les messages d’erreur et les écrans de fin. Commence par une capture de l’existant si possible. Travaille la hiérarchie, les alignements, les espacements et la cohérence des composants.

- **Typographie.** Essaie Barlow Condensed ExtraBold pour les titres courts et Inter Medium ou SemiBold pour les textes et statistiques. Vérifie les droits de redistribution et fournis les licences. Si ces familles sont indisponibles, choisis des équivalents autorisés. Utilise TextMeshPro si adapté à l’interface en place. Vérifie les accents français, chiffres, symboles et pseudos longs. Garde les compteurs stables quand les chiffres changent.
- **Palette.** Bleu nuit #0B1929, blanc cassé #F5F7FA, safran #FFB32C pour l’action principale, turquoise #42DFCF pour le bouclier et corail #FF626D pour le danger. Prévois aussi des formes et des libellés pour distinguer les états.
- **En partie.** Vie et bouclier en bas à gauche, inventaire et munitions en bas à droite, boussole en haut, mini-carte et zone en haut à droite. Dégage le centre, réserve-le au réticule et aux interactions urgentes. Donne un retour immédiat au survol, au clic et à la sélection d’un objet.
- **Finitions.** Crée un jeu d’icônes cohérent, des transitions courtes et un réglage de taille du HUD. Évite les grands panneaux opaques, le flou excessif et les animations qui retardent les actions. Vérifie le contraste dans la brume, face au ciel et à l’intérieur des bâtiments.

## 6. Concepts supplémentaires après les priorités

1. **Duel express.** Deux amis, aucun bot, équipement identique, quartier restreint et victoire en trois manches gagnées. Alterne les positions de départ. Réutilise le salon LAN et le bouton Revanche.
2. **Caisse à turbine.** Une caisse rare propose un choix entre deux objets. Son ouverture active une turbine bruyante qui révèle le lieu aux alentours et crée brièvement un courant ascendant utilisable par tout le monde. Le joueur doit décider s’il prend le risque de l’ouvrir et comment il repart.
3. **Bilan de manche.** Affiche les dégâts infligés, les éliminations, le temps de survie et le meilleur tir de la partie du joueur. Conserve les statistiques du salon pendant les revanches.

Ajoute ces concepts uniquement après avoir stabilisé les éliminations, le LAN, les grenades et l’interface. Les petites motos tout-terrain sont réservées à une future V3. Note simplement l’idée dans la feuille de route. Aucun développement de véhicule ni bouton inactif pour cette version.

## 7. Prouver que la mise à jour fonctionne

Procède par versions jouables. Vérifie le solo avant et après l’intégration réseau. Teste avec deux processus indépendants, puis sur deux PC du même réseau si tu y as réellement accès. Distingue clairement un essai sur une machine d’un essai entre deux machines.

- [ ] Un joueur, un bot, la brume, une chute et une grenade produisent chacun le bon résumé de mort. L’élimination et le butin ne sont jamais doublés.
- [ ] Deux joueurs tentent de prendre le même objet simultanément. Un seul le reçoit et les deux voient le même résultat.
- [ ] L’hôte meurt en premier dans une partie à trois participants ou plus. Les survivants continuent, le spectateur fonctionne et tous obtiennent le même classement.
- [ ] Une fumigène cache un joueur aux bots. Un mur bloque les dégâts de fragmentation selon les règles prévues. L’impulsion produit le même déplacement sur les deux écrans.
- [ ] Teste un départ de client, la fermeture du salon et trois revanches sans caméra, interface, projectile ou gestionnaire réseau en double.
- [ ] Contrôle le menu, le salon, le HUD et l’écran de mort en 1280 × 720 et 1920 × 1080. Compare les captures avant et après. Corrige les défauts observés.
- [ ] Teste un ancien profil et un profil neuf. Vérifie que le projet compile, que le solo fonctionne hors ligne et que les ressources incluses dans le build Windows sont complètes.

Livre les changements dans le projet, les tests et un build Windows si l’environnement le permet. Ajoute au README une procédure courte pour héberger sur un PC et rejoindre depuis un autre. Termine en indiquant ce qui fonctionne, ce qui a réellement été testé et ce qui reste à vérifier. Si un outil est inaccessible, poursuis le travail indépendant et documente précisément la limite. Passe maintenant à l’implémentation.
