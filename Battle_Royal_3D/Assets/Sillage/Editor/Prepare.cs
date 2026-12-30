using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Sillage
{
    /// <summary>Prépare les ressources manquantes sans réécrire les assets déjà créés.</summary>
    public static class Prepare
    {
        public const string ScenePath = "Assets/Scenes/Sillage.unity";
        const string Root = "Assets/Sillage/";
        const string Data = Root + "Data/";
        const string ResourcesPath = Root + "Resources/";
        const string PrefabPath = Data + "Pilote.prefab";

        static void Require(bool ok, string detail)
        {
            if (!ok) throw new BuildFailedException("STORMDIVE — " + detail);
        }

        static T Existing<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Require(asset != null, "Fichier absent ou invalide dans " + path);
            return asset;
        }

        static T CreateOnce<T>(string path, Func<T> make) where T : UnityEngine.Object
        {
            if (File.Exists(path)) return Existing<T>(path);
            T asset = make();
            AssetDatabase.CreateAsset(asset, path);
            return Existing<T>(path);
        }

        static void Layers()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            void Assign(int index, string label)
            {
                var slot = layers.GetArrayElementAtIndex(index);
                Require(string.IsNullOrEmpty(slot.stringValue) || slot.stringValue == label,
                    $"La couche {index} est occupée par « {slot.stringValue} ». Couche attendue « {label} ».");
                if (slot.stringValue != label) slot.stringValue = label;
            }
            Assign(8, "Pilote");
            Assign(9, "Structure");
            if (tags.hasModifiedProperties) tags.ApplyModifiedPropertiesWithoutUndo();
        }

        static MatchRules CreateData()
        {
            var weapons = new Weapon[3];
            string[] names = { "Alize", "Ressac", "Mistral" };
            for (int i = 0; i < weapons.Length; i++)
            {
                int id = i;
                weapons[i] = CreateOnce(Data + names[i] + ".asset", () =>
                {
                    var weapon = ScriptableObject.CreateInstance<Weapon>();
                    weapon.Defaults(id);
                    return weapon;
                });
            }
            var loot = CreateOnce(Data + "Butin.asset", () => ScriptableObject.CreateInstance<LootTable>());
            return CreateOnce(Data + "Manche.asset", () =>
            {
                var rules = ScriptableObject.CreateInstance<MatchRules>();
                rules.weapons = weapons;
                rules.loot = loot;
                return rules;
            });
        }

        static void CreateScene(MatchRules rules, InputActionAsset controls)
        {
            // Une session batch démarre sur une scène sans chemin que Unity ne
            // peut pas conserver lors d'une création additive.
            if (Application.isBatchMode && string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            // Même lorsque la scène de l'utilisateur contient des changements
            // non enregistrés, elle reste ouverte pendant toute l'opération.
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                if (!File.Exists(PrefabPath))
                {
                    var prototype = new GameObject("Pilote") { layer = 8 };
                    prototype.AddComponent<Pilot>();
                    PrefabUtility.SaveAsPrefabAsset(prototype, PrefabPath);
                    UnityEngine.Object.DestroyImmediate(prototype);
                }
                var pilot = Existing<GameObject>(PrefabPath).GetComponent<Pilot>();
                Require(pilot, "Le prefab Pilote doit comporter le script Pilot.");
                if (File.Exists(ScenePath)) return;

                var lens = new GameObject("Caméra", typeof(AudioListener)).AddComponent<Camera>();
                lens.tag = "MainCamera";
                lens.nearClipPlane = .06f;
                lens.farClipPlane = 950;
                lens.fieldOfView = 65;
                lens.transform.SetPositionAndRotation(new Vector3(0, 68, -143), Quaternion.Euler(23, 0, 0));
                var cameraData = lens.GetUniversalAdditionalCameraData();
                cameraData.renderPostProcessing = true;
                cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

                var sun = new GameObject("Soleil").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(48, -36, 0);
                sun.color = new Color(1f, .941f, .84f);
                sun.intensity = 1.48f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = .78f;
                sun.shadowBias = .032f;
                sun.shadowNormalBias = .29f;
                RenderSettings.sun = sun;

                var game = new GameObject("Sillage").AddComponent<SillageGame>();
                game.rules = rules;
                game.controls = controls;
                game.lens = lens;
                game.prefab = pilot;
                Require(EditorSceneManager.SaveScene(scene, ScenePath), "Enregistrement de la scène impossible.");
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void Defaults()
        {
            PlayerSettings.productName = "STORMDIVE";
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        }

        [MenuItem("STORMDIVE/Préparer le jeu")]
        public static void Game()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Arrêtez la partie avant la préparation.");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder(Root + "Data")) AssetDatabase.CreateFolder("Assets/Sillage", "Data");
            if (!AssetDatabase.IsValidFolder(Root + "Resources")) AssetDatabase.CreateFolder("Assets/Sillage", "Resources");
            var controls = Existing<InputActionAsset>(Root + "Commandes.inputactions");
            Layers();
            var rules = CreateData();
            CreateOnce(ResourcesPath + "Opaque.mat", () => Palette.Solid(Color.white));
            CreateOnce(ResourcesPath + "Unlit.mat", () => new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            CreateOnce(ResourcesPath + "Vitre.mat", () => Palette.Glass(new Color(.35f, .88f, .96f, .47f)));

            bool first = !File.Exists(ScenePath);
            if (first || !File.Exists(PrefabPath)) CreateScene(rules, controls);
            if (first) Defaults();
            const string iconPath=Root+"Stormdive.png";
            if(File.Exists(iconPath)) {
                var icon=Existing<Texture2D>(iconPath);
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Any);
            }
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Count == 0 || scenes[0].path != ScenePath || !scenes[0].enabled)
            {
                scenes.RemoveAll(s => s.path == ScenePath);
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            AssetDatabase.SaveAssets();
            Check();
        }

        static void ValidateScene(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var games = roots.SelectMany(g => g.GetComponentsInChildren<SillageGame>(true)).ToArray();
            Require(games.Length == 1, "La scène doit contenir un gestionnaire SillageGame.");
            var game = games[0];
            Require(game.prefab && game.controls && game.lens && game.rules,
                "Références manquantes sur SillageGame. Vérifiez le pilote, les commandes, la caméra et les règles.");
            Require(game.lens.CompareTag("MainCamera") && game.lens.GetComponent<AudioListener>(),
                "La caméra principale ou son écouteur manque.");
            Require(roots.SelectMany(g => g.GetComponentsInChildren<Light>(true))
                    .Any(l => l.type == LightType.Directional && l.enabled), "Soleil absent.");
            var rules = game.rules;
            Require(rules.loot && rules.loot.guns != null && rules.loot.guns.Length > 0, "Butin incomplet.");
            Require(rules.weapons != null && rules.weapons.Length > 0 &&
                    rules.weapons.All(w => w && w.capacity > 0 && w.reload > 0 && w.interval > 0),
                "Catalogue d'armes incomplet.");
            Require(rules.phases != null && rules.phases.Length > 0 && rules.closure > 0 &&
                    rules.phases.All(s => s.wait >= 0 && s.duration > 0 && s.radius > 0 && s.damage > 0),
                "Phases de brume invalides.");
            foreach (string key in new[] { "Pilotage", "Combat", "Atelier", "Menu" })
            {
                var map = game.controls.FindActionMap(key, true);
                foreach (var action in map.actions)
                    Require(action.bindings.Count > 0, "Commande sans raccourci dans " + key + "/" + action.name);
            }
        }

        [MenuItem("STORMDIVE/Vérifier le projet")]
        public static void Check()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Arrêtez la partie avant la vérification.");
            var first = EditorBuildSettings.scenes.FirstOrDefault(s => s.enabled);
            Require(first != null && first.path == ScenePath, "Sillage.unity doit ouvrir le jeu.");
            Require(LayerMask.LayerToName(8) == "Pilote" && LayerMask.LayerToName(9) == "Structure",
                "Vérifiez les couches Pilote et Structure.");
            foreach (string mat in new[] { "Opaque", "Unlit", "Vitre" })
            {
                var material = Existing<Material>(ResourcesPath + mat + ".mat");
                Require(material.shader && material.shader.name.StartsWith("Universal Render Pipeline/"),
                    "Shader URP absent sur " + mat);
            }
            Existing<TextAsset>(ResourcesPath + "Pilot/Atelier.bytes");
            Existing<TextAsset>(ResourcesPath + "Pilot/Grenades.bytes");
            Existing<Texture2D>(ResourcesPath + "DiveV.png");
            Existing<Texture2D>(ResourcesPath + "DiveType.png");
            for(int i=1;i<=3;i++) Existing<TextAsset>(ResourcesPath + "Pilot/Tenue"+i+".bytes");
            Existing<TextAsset>(ResourcesPath + "Scenery/Modules.bytes");
            Existing<Shader>(ResourcesPath + "Scenery/Mistral.shader");
            Existing<Shader>(ResourcesPath + "Azur.shader");
            Existing<Shader>(ResourcesPath + "Front.shader");
            Existing<SceneAsset>(ScenePath);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool alreadyOpen = scene.IsValid() && scene.isLoaded;
            if (!alreadyOpen) scene = EditorSceneManager.OpenScene(ScenePath,
                Application.isBatchMode ? OpenSceneMode.Single : OpenSceneMode.Additive);
            try { ValidateScene(scene); }
            finally { if (!alreadyOpen && !Application.isBatchMode) EditorSceneManager.CloseScene(scene, true); }
            Debug.Log("STORMDIVE — scène, références, commandes, données, couches et matériaux vérifiés.");
        }

        [MenuItem("STORMDIVE/Compiler pour Windows")]
        public static void Windows() => Compile(BuildTarget.StandaloneWindows64, "Windows", ".exe");

        [MenuItem("STORMDIVE/Compiler pour Linux")]
        public static void Linux() => Compile(BuildTarget.StandaloneLinux64, "Linux", ".x86_64");

        [MenuItem("STORMDIVE/Petits écrans/Linux")]
        public static void CompactLinux() => Compile(BuildTarget.StandaloneLinux64, "LinuxCompact", ".x86_64", true);

        [MenuItem("STORMDIVE/Petits écrans/Windows")]
        public static void CompactWindows() => Compile(BuildTarget.StandaloneWindows64, "WindowsCompact", ".exe", true);

        [MenuItem("STORMDIVE/Compiler pour Android")]
        public static void Android()
        {
            Require(EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android,
                "Activez la plateforme Android dans les profils de compilation.");
            EditorUserBuildSettings.buildAppBundle=false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
            Compile(BuildTarget.Android,"Android",".apk");
        }

        static void Compile(BuildTarget target, string platform, string extension, bool compact=false)
        {
            Game();
            bool android=target==BuildTarget.Android;
            Require(BuildPipeline.IsBuildTargetSupported(android?BuildTargetGroup.Android:BuildTargetGroup.Standalone, target),
                $"Le module {platform} n'est pas installé.");
            string directory = android?"Builds/Android":$"Builds/{platform}/STORMDIVE";
            if(android || target==BuildTarget.StandaloneLinux64)
                foreach(string file in new[]{"DejaVuSans.ttf","DejaVuSans-Bold.ttf"}) {
                    string asset=ResourcesPath+"Fonts/"+file;
                    Existing<Font>(asset);
                    Require(AssetImporter.GetAtPath(asset) is TrueTypeFontImporter importer && importer.includeFontData,
                        "Police à incorporer au lecteur : "+file);
                }
            Directory.CreateDirectory(directory);
            string path = $"{directory}/STORMDIVE{extension}";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                target = target,
                extraScriptingDefines = compact ? new[]{"STORMDIVE_COMPACT"} : System.Array.Empty<string>(),
                locationPathName = path,
                options = BuildOptions.None
            });
            Require(report.summary.result == BuildResult.Succeeded, $"Échec de la compilation {platform}.");
            if(target==BuildTarget.StandaloneLinux64)
                File.Copy(ResourcesPath+"Fonts/DejaVu-LICENSE.txt",directory+"/DejaVu-LICENSE.txt",true);
            Debug.Log("STORMDIVE — " + path);
        }
    }
}
