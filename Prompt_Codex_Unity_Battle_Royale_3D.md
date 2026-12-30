# SILLAGE — Crée un battle royale 3D dans Unity

Tu es responsable du développement, du game design, de la modélisation 3D et des tests de ce projet. Travaille directement dans le dossier ouvert. Crée les fichiers, assemble les scènes, lance le jeu, observe le résultat et corrige les problèmes. Réponds-moi en français. Si je change une consigne en cours de route, adapte les étapes suivantes et conserve les fonctionnalités qui restent compatibles. Après un court plan, passe immédiatement à l’implémentation et enchaîne les étapes sans attendre mon accord pour les choix courants.

## 1. Expérience attendue

Je veux un jeu de tir à la troisième personne sur PC, en vraie 3D. Je veux retrouver ce qui me plaît dans Fortnite, en particulier le choix du lieu d’atterrissage, la recherche d’équipement, la rapidité des combats et la possibilité de construire une protection en plein duel. Invente ton propre univers, tes personnages, tes bâtiments, tes armes, tes sons et ton interface. Ne reprends aucun élément extrait du jeu de référence.

Le titre provisoire est **Sillage**. Sur une île méditerranéenne balayée par les vents, des pilotes de voiles mécaniques se disputent le dernier refuge avant l’arrivée d’un front de brume électrique. La mécanique distinctive est le **courant ascendant**. En traversant une colonne d’air visible, je peux redéployer ma voile, changer de hauteur et contourner une défense. Le bruit de la turbine signale ma manœuvre aux adversaires et je dois atterrir pour tirer.

Imagine la première minute. Depuis les airs, je distingue un phare, des hangars et des toits en terre cuite. Je choisis un toit, je plonge, ma voile s’ouvre. J’aperçois une caisse dans la cour. Je récupère une arme, un adversaire ouvre le feu, je pose un mur puis une rampe pour atteindre le toit voisin. C’est cette séquence que tu dois rendre fluide, lisible et amusante.

## 2. Environnement de travail

- J’ai Unity, Blender et Blockbench installés sur mon PC Windows. Vérifie lesquels sont réellement accessibles depuis ton environnement. Détecte les versions et les chemins disponibles. Évite les chemins propres à mon compte dans le projet.
- Inspecte les consignes du dépôt, l’état Git, `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, les scènes, les ressources et le système d’entrées. Conserve mon travail, ma branche et les modifications locales. Ne fais aucune publication ni opération Git destructive.
- Pour un projet existant, utilise sa version de Unity, son pipeline de rendu et ses conventions. Pour un dossier vide, crée un projet Unity 3D en C# avec une version LTS installée et privilégie Universal 3D (URP). Cible Windows x86-64, clavier et souris. Assure la compatibilité des dépendances avec la version détectée.
- Si l’éditeur est déjà ouvert sur ce projet, évite de lancer une seconde instance sur le même dossier. N’efface aucun verrou. Si une dépendance est inaccessible, cherche une solution locale compatible et poursuis les tâches indépendantes.
- Si Unity est inaccessible, fournis les scripts, les sources et un outil d’éditeur qui assemble le jeu au premier lancement sur mon PC. Documente l’action exacte à effectuer et les vérifications restantes. Ne prétends jamais avoir compilé, joué ou mesuré les performances sans l’avoir fait.

## 3. Construis dans cet ordre

1. **Duel jouable.** Petite zone avec relief et couvertures, personnage visible, caméra, déplacement, une arme, un bot qui riposte, dégâts, victoire, défaite et bouton Rejouer. Lance et vérifie ce premier duel.
2. **Partie complète.** Passe à 1 joueur et 11 bots, avec déploiement aérien, carte, butin, inventaire, soins, zone mobile, éliminations et classement. Vise des manches de 5 à 8 minutes si le joueur survit.
3. **Construction et mobilité.** Ajoute récolte, mur, sol, rampe, destruction, courants ascendants et réactions des bots aux obstacles.
4. **Finitions.** Améliore les modèles, animations, décors, effets, sons, menus et performances. Teste le résultat et produis une version Windows si possible.

Garde une version jouable à chaque étape et poursuis jusqu’à la fin de la V1. En cas de limite réelle, réduis d’abord les variantes purement décoratives. Si tu dois interrompre le travail, laisse dans `PROGRESS.md` le dernier état vérifié, les problèmes reproductibles et la prochaine action concrète.

## 4. Déplacements, caméra et commandes

La caméra se place légèrement au-dessus de l’épaule droite. Rapproche-la progressivement en visant. Gère les collisions avec les murs, plafonds et pentes, puis rétablis la distance sans à-coup. Garde le réticule dégagé. Le personnage doit pouvoir courir, sauter, s’accroupir et glisser brièvement en sprint. Donne du poids aux réceptions et garde les commandes réactives.

| Action | Commande initiale sur clavier AZERTY |
| --- | --- |
| Déplacement et caméra | ZQSD et souris |
| Sprint, saut, accroupissement ou glissade | Maj, Espace, Ctrl |
| Tir, visée, rechargement | Clic gauche, clic droit, R |
| Ramasser, ouvrir ou échanger | E |
| Choisir un emplacement | Molette ou les cinq premières touches de la rangée numérique |
| Équiper l’outil de récolte | F |
| Sélectionner mur, sol ou rampe | A, X, C |
| Poser, pivoter ou quitter la construction | Clic gauche, R, clic droit |
| Carte et pause | M et Échap |

Prévois un préréglage QWERTY sans conflit de touches et un réglage de sensibilité. Utilise des actions configurables. Vérifie les touches physiques sur clavier français, notamment la rangée numérique sans Maj. Affiche les touches du profil actif. Sépare les entrées de combat, de construction et des menus pour éviter qu’un clic d’interface déclenche un tir.

## 5. Règles de la partie

- **Départ.** Une plateforme aérienne traverse l’île. Je choisis quand sauter. Déclenche le saut en fin de parcours si nécessaire. Permets de diriger la chute, déploie la voile à une hauteur sûre au-dessus du terrain et répartis les bots entre plusieurs lieux.
- **Combat.** Chaque pilote commence avec 100 PV et un bouclier vide qui peut atteindre 100 points. Propose un fusil automatique, un fusil à pompe et une carabine de précision. Donne à chacun un recul, une cadence, une dispersion, une portée, un son et une silhouette propres. Gère les chargeurs, réserves, tirs à la tête, interruptions de rechargement et changements d’arme.
- **Précision.** Détermine le point visé depuis la caméra puis vérifie le trajet depuis le canon. Un obstacle devant l’arme bloque le tir même si la caméra voit la cible. Ajoute impacts, indication de touche et direction des dégâts subis.
- **Équipement.** Cinq emplacements pour armes et consommables, munitions et matériaux à part. Ajoute des caisses, du butin au sol, des soins et des recharges de bouclier. Affiche l’objet et la quantité avant de ramasser. Si l’inventaire est plein, propose un échange explicite. À l’élimination, dépose le butin une seule fois.
- **Brume.** Prévois quatre phases annoncées de rétrécissement avec temps de préparation, compte à rebours, frontière visible et dégâts croissants à l’extérieur. Choisis les cercles suivants à l’intérieur des précédents et vérifie que la fin se trouve sur du terrain accessible. Prévois une fermeture finale pour éviter les parties bloquées.
- **Fin.** Pas de réapparition pendant la manche. Affiche la victoire au dernier survivant et le classement dès la défaite du joueur. Gère les éliminations simultanées. Affiche aussi les éliminations et le temps de survie. Rejouer doit réinitialiser tous les objets, événements, chronomètres et compteurs.

## 6. Construction et intelligence artificielle

Donne au joueur de quoi placer trois pièces dès l’atterrissage. L’outil de récolte récupère ensuite des matériaux sur des éléments identifiables du décor. Commence par une seule ressource. Propose un aperçu translucide aimanté à une grille, une rotation par pas de 90° et un indicateur clair de validité.

Vérifie la portée, le coût, le support et les collisions avant de valider la pose. Interdis les pièces dans un personnage, les doublons, les structures sans appui et la pose à travers un mur. Déduis le coût une seule fois après validation. Les rampes doivent être praticables. Chaque pièce a des points de vie. Si un support est détruit, conserve ce qui reste relié au terrain et fais disparaître les parties suspendues.

Les bots doivent se combattre entre eux, chercher du butin, rejoindre la zone, utiliser leurs soins, viser avec un délai de réaction et se mettre à couvert. Ils perdent une cible cachée après un court délai. Prends en compte les constructions récentes dans leurs déplacements. En cas de chemin bloqué, fais-leur choisir un détour ou détruire l’obstacle. Vérifie ces comportements en partie. Rends la difficulté et le nombre de bots modifiables. Utilise la navigation Unity si elle est disponible. Vérifie que le maillage de navigation couvre les passages prévus et que les obstacles dynamiques sont pris en compte.

## 7. Carte et direction artistique

Conçois une île compacte d’environ 450 mètres de côté. Utilise trois lieux faciles à reconnaître en vol et au sol.

- **Le Phare des Dunes** domine des falaises calcaires. Un chemin intérieur et un sentier côtier donnent deux accès au sommet.
- **Les Salines** offrent des duels à moyenne distance entre bassins peu profonds, digues, passerelles et hangars.
- **Port Safran** favorise les combats rapprochés dans des maisons traversables, patios ombragés et ruelles avec accès aux toits.

Relie ces lieux par des chemins, des bosquets, des murets et des turbines. Alterne zones exposées et abris. Évite les grandes étendues vides, les objets flottants, les portes trop étroites et les colliders qui dépassent. Assure un accès rapide à une arme dans chaque secteur. Prévois un comportement clair si un joueur tombe à la mer.

Vise un rendu stylisé ensoleillé, avec une mer turquoise, des roches claires, des pins courbés par le vent et des voiles safran. Utilise des silhouettes nettes, des matériaux cohérents, des ombres lisibles et une légère brume au loin. Les personnages doivent se détacher du décor, y compris à l’ombre. Soigne autant la vue à hauteur du joueur que la vue aérienne.

## 8. Production 3D et intégration dans Unity

- Utilise Blender pour créer un pilote original articulé, sa voile, les bâtiments modulaires et les éléments de décor complexes. Si possible, utilise des scripts Python exécutables en arrière-plan. Anime au minimum l’attente, la course, le saut, la visée, le tir, le rechargement et le vol. Vérifie la position des mains, des pieds et de l’arme.
- Utilise Blockbench lorsque son style convient aux caisses, outils, armes et petits accessoires. Assure une cohérence de proportions et de palette. Si l’application est inaccessible, poursuis avec Blender ou crée les maillages dans Unity.
- Conserve les sources modifiables et scripts de création dans `ArtSource/` ou `Tools/`, hors de `Assets/`. Exporte dans un format pris en charge par le projet, par exemple FBX. Vérifie unités, axes, pivots, normales, UV, matériaux, animations et colliders. Vise une unité Unity pour un mètre.
- Les primitives conviennent aux premiers tests. Pour la livraison, remplace les personnages capsules et les bâtiments en cubes nus par des modèles soignés. Utilise uniquement des ressources originales ou autorisées et note les licences externes dans `CREDITS.md`.
- Crée et relie les scènes, prefabs, matériaux, actions d’entrée, références d’interface, couches physiques et données de navigation. Configure les scènes incluses dans le build. Je dois pouvoir lancer une partie sans assembler les objets dans l’inspecteur.
- Si tu automatises l’assemblage, ajoute `Sillage > Préparer le jeu` et `Sillage > Vérifier le projet` dans l’éditeur. Une deuxième exécution ne doit ni dupliquer les objets ni écraser mes retouches manuelles.

## 9. Interface, son et évolutivité

Crée un menu en français avec vue animée de l’île, Jouer, Réglages et Quitter. En partie, affiche réticule, santé, bouclier, inventaire, munitions, matériaux, survivants, éliminations, mini-carte et prochaine zone. Rends les informations lisibles à 1280 × 720 et 1920 × 1080 sans masquer la cible. La pause arrête la simulation en solo et libère la souris. Sauvegarde le volume, la sensibilité et les paramètres graphiques.

Ajoute des bruitages spatialisés pour les pas, tirs, caisses, constructions, turbines et alertes de brume. Fais entendre la direction des menaces. Garde chaque bouton affiché fonctionnel.

Écris du C# lisible. Sépare les décisions des bots, les commandes du joueur et les règles communes de déplacement, combat, inventaire et construction. Utilise des ScriptableObjects pour les caractéristiques des armes, le butin et les paramètres de manche. Je veux pouvoir ajouter une arme, modifier la durée des phases ou désactiver la construction depuis l’inspecteur. Garde le mode en ligne, les équipes, les véhicules et la progression pour une version ultérieure.

## 10. Vérifications et livraison

Exécute les vérifications disponibles à chaque étape. Consulte la console et les journaux, corrige les erreurs puis relance les tests. Automatise les cas adaptés avec Unity Test Framework en Edit Mode et Play Mode. Utilise une graine fixe et une option de test accéléré pour reproduire une manche. Préserve les réglages normaux de la version jouable.

- [ ] Le projet s’ouvre et compile sans erreur. Aucune référence essentielle ne manque. Les matériaux s’affichent correctement.
- [ ] Le joueur peut atterrir, ouvrir une caisse, ramasser une arme, tirer, recharger, se soigner et changer d’arme.
- [ ] Un tir à bout portant contre un mur ne touche pas l’adversaire derrière lui. La caméra reste utilisable dans une maison.
- [ ] Une pose invalide ne coûte rien. On peut enchaîner mur, rampe et sol, monter dessus puis les détruire.
- [ ] Les bots se combattent, réagissent à un mur nouvellement posé et rejoignent la zone. La brume finit par départager les survivants.
- [ ] Une victoire et une défaite sont vérifiées. Trois relances consécutives ne créent aucun doublon de joueur, caméra, interface ou gestionnaire.
- [ ] Si le rendu est disponible, examine des captures en vol, dans une rue, en pleine construction et au dernier cercle. Corrige les défauts visibles puis compare les nouvelles captures.
- [ ] Vise 60 images par seconde en 1080p sur un PC portable équipé d’une RTX 4050. Mesure sur le matériel disponible, précise la configuration et distingue les mesures obtenues de l’objectif.

Livre le projet Unity complet avec ses fichiers `.meta`, les sources 3D disponibles, les tests et un `README.md` en français. Indique la version Unity, la scène à ouvrir, les commandes et les réglages à modifier. Si le module Windows est présent, génère un build dans `Builds/Windows/` avec tous les fichiers nécessaires et teste son démarrage si l’environnement le permet.

Termine par un bilan bref qui distingue ce que je peux jouer, ce que tu as réellement vérifié et les limites restantes. Donne-moi en premier le chemin le plus court pour lancer la partie. Commence maintenant.
