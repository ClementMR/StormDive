# STORMDIVE — Crédits et provenance

## Créations du projet

| Élément | Sources modifiables et intégration |
| --- | --- |
| Pilote, aile articulée, armes, outils et petits accessoires | `Tools/Pilot.py` et `ArtSource/Pilot/`, dont les quatre modèles Blockbench |
| Tenues, casques et planeurs du casier | `Tools/Looks.py`, `ArtSource/Pilot/Variantes.blend` et `Looks.cs` |
| Grenades et pictogrammes associés | `Tools/Grenades.py`, `ArtSource/Pilot/Grenades.blend` et `Grenades.cs` |
| Animation des pilotes | `PilotVisual.cs` et `PilotVisual.Motion.cs` |
| Bâtiments, barques, turbines et végétation | `Tools/Scenery.py` et `ArtSource/Scenery.blend` |
| Île, bassins, chemins, mer, promontoire, plateforme, brume et constructions | Scripts, maillages générés et shaders de `Assets/Sillage` |
| Emblème, lettrage et icône de l’application | Tracés originaux dans `Tools/StormdiveMark.ps1`, exportés en `Stormdive.png`, `DiveV.png` et `DiveType.png` |
| Interface et pictogrammes | Dessins par code dans `Interface.cs`, `Salon.cs`, `Badges.cs` et `Armory.cs` |

Les effets sonores originaux sont synthétisés dans `Effects.cs`, `Grenades.cs` et `Eliminations.cs`. Le projet ne contient aucune piste musicale ni extrait sonore issu d’un autre jeu.

## Typographie

Le lettrage du logo est dessiné par le projet. Sous Windows, le jeu charge **Bahnschrift** et **Segoe UI** ou **Arial** depuis le système.

Sous Linux et Android, les textes et les champs de saisie utilisent **DejaVu Sans** et **DejaVu Sans Bold** embarquées dans le jeu. Les fichiers proviennent du paquet Debian `fonts-dejavu-core`. La [licence et les mentions de copyright](Assets/Sillage/Resources/Fonts/DejaVu-LICENSE.txt) sont incluses dans les ressources du jeu et accompagnent également l’exécutable Linux.

## Logiciels et dépendances

- **Unity 6000.3.11f1** fournit le moteur, ses modules et le modèle de projet Universal 3D préexistant. La scène d’exemple et ses ressources ont été conservées.
- Les notices de **Universal RP**, **AI Navigation**, **Input System** et **Test Framework** mentionnent la [Unity Companion License](https://unity3d.com/legal/licenses/unity_companion_license). Les versions figurent dans `Packages/manifest.json` et `Packages/packages-lock.json`. Après résolution des packages, leurs licences et notices sont consultables dans les répertoires correspondants de `Library/PackageCache`. Les shaders du décor utilisent les bibliothèques HLSL et les passes d’ombres du pipeline URP.
- **Blender 4.2** sert à produire les modèles 3D. **Blockbench 5.1.3** est l’outil d’édition des petits modèles cubiques. Les exécutables de ces deux outils ne sont pas distribués avec le jeu.
- Le réseau local repose sur les sockets .NET et le code du projet. Aucun service de mise en relation externe n’est utilisé.

