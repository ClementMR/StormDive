# STORMDIVE — Atelier des pilotes

Les sources de ce dossier sont modifiables dans Blender 4.2 et Blockbench. Une unité Blender ou Unity représente un mètre. Unity lit les maillages préparés dans `Assets/Sillage/Resources/Pilot/`. Les fichiers de travail restent hors de `Assets`.

| Fichier Blender | Contenu | Générateur | Maillages chargés par le jeu |
| --- | --- | --- | --- |
| `Pilote.blend` | Pilote Safran, planeur Alizé, armes, piolet et accessoires | `Tools/Pilot.py` | `Atelier.bytes` |
| `Variantes.blend` | Casques, protections et ailes des trois autres collections | `Tools/Looks.py` | `Tenue1.bytes` à `Tenue3.bytes` |
| `Grenades.blend` | Fragmentation, fumigène et impulsion | `Tools/Grenades.py` | `Grenades.bytes` |

## Inspecter les modèles

Dans `Pilote.blend`, les articulations sont des origines d’objets reliées en chaînes sous `Hips`. La rotation d’une cuisse, d’un bras ou du buste entraîne ses enfants. Le fichier d’échange `Pilote.fbx` conserve cette hiérarchie en pose de référence.

Les images de studio sont des rendus Blender. `Atelier.png` présente les pièces, `Prise.png` montre les mains sur le fusil et `Voile.png` montre les poignées de l’aile en vol.

Les variantes associent les tenues Abysses, Braise et Boréale aux planeurs Manta, Fulgur et Aurore dans cet ordre. Le casier permet de combiner librement la tenue et le planeur. Dans `Grenades.blend`, `Prop9` est la coque corail segmentée, `Prop10` le fumigène cylindrique et `Prop11` la sphère d’impulsion à ailettes.

## Modifier les sources Blockbench

Le format libre de Blockbench utilise ici 16 unités par mètre. À chaque export principal, le script relit les dimensions et la position des cubes non tournés et la couleur choisie sur leur face supérieure. Blender ajoute les chanfreins. Gardez les cubes exportables et conservez l’ordre du nuancier.

| Source | Objet |
| --- | --- |
| `Prop3.bbmodel` | Soins |
| `Prop6.bbmodel` | Caisse |
| `Prop7.bbmodel` | Munitions |
| `Prop8.bbmodel` | Bois |

## Régénérer une collection

**Enregistrez une copie de vos retouches Blender avant de régénérer.** Chaque script reconstruit sa collection à partir du code et réécrit le fichier `.blend` correspondant ainsi que ses maillages de jeu. Pour conserver une modification lors des exportations suivantes, reportez-la dans le générateur concerné ou dans le fichier Blockbench pris en charge.

Depuis la racine du projet Unity, avec Blender dans le PATH, exécutez seulement les commandes des collections modifiées.

```powershell
blender -b --factory-startup --python-exit-code 1 --python Tools/Pilot.py -- preview fbx
blender -b --factory-startup --python-exit-code 1 --python Tools/Looks.py
blender -b --factory-startup --python-exit-code 1 --python Tools/Grenades.py
```

Pour `Pilot.py`, retirez `-- preview fbx` si vous souhaitez garder les rendus et le fichier FBX actuels. L’option supplémentaire `bb` réinitialise les quatre modèles Blockbench à partir du script et écrase leurs modifications.

## Intégration dans Unity

`PilotVisual.cs` lit les positions et les normales dans le repère Unity, avec Y vers le haut et Z vers l’avant. Les UV pointent vers le centre des échantillons de la palette. Le corps utilise une seule peau à pondérations rigides. `Looks.cs` attache les accessoires aux os et conserve les points de prise pendant le déploiement des planeurs. Les objets de butin sont centrés sur leur base et dépourvus de colliders.

Les animations se calculent en temps réel dans `PilotVisual.cs` et `PilotVisual.Motion.cs`. La marche et la course suivent le déplacement local. La visée et le tir suivent l’inclinaison de la caméra. Le rechargement déplace la main d’appui vers le chargeur. Les coudes et les genoux utilisent une résolution géométrique à deux segments. Les pieds du joueur lisent le sol et les constructions par rayons.

Pour régler le comportement des grenades, modifiez `Assets/Sillage/Data/Butin.asset`. Les modèles, la trajectoire, les effets de fumée et les sons sont reliés par `Grenades.cs`. Voir aussi les [commandes et réglages du jeu](../../README.md).

