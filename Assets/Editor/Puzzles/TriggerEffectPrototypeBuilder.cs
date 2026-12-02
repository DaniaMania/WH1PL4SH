using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;

namespace WH1PL4SH.Puzzles.Editor
{
    // Authoring only: creates real, editable ProBuilder geometry in the Unity editor.
    // Runtime scripts never spawn these objects or search for them by name.
    public static class TriggerEffectPrototypeBuilder
    {
        public const string Root = "Assets/Prototypes/TriggerEffects";
        public const string ScenePath = Root + "/TriggerEffectPrototype.unity";
        private static int meshIndex;
        private static Material light, medium, dark;

        [MenuItem("Tools/WH1PL4SH/Open Trigger Effect Prototype")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Tools/WH1PL4SH/Build Trigger Effect Prototype")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            // Running this command twice must not overwrite a hand-edited prototype.
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                Debug.Log("Prototype already exists; opened it without rebuilding.");
                return;
            }

            foreach (string folder in new[] { Root, Root + "/Settings", Root + "/Materials", Root + "/Meshes", Root + "/Prefabs" })
                Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            // Copying the scene preserves all player/camera/HUD references together.
            // Only the copy is stripped down and saved below.
            if (!AssetDatabase.CopyAsset("Assets/Scenes/Design Pro.unity", ScenePath))
                throw new InvalidOperationException("Could not copy the source player scene.");
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "Geometry" || root.name == "Main Level Stuff" || root.name == "Cube" || root.name.StartsWith("----"))
                {
                    foreach (ProBuilderMesh pb in root.GetComponentsInChildren<ProBuilderMesh>(true))
                        pb.preserveMeshAssetOnDestroy = true;
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            meshIndex = 0;
            light = MakeMaterial("Light gray", 0.63f);
            medium = MakeMaterial("Mid gray", 0.34f);
            dark = MakeMaterial("Charcoal", 0.09f);
            PressurePlateSettings plateSettings = MakeSettings<PressurePlateSettings>("Pressure plate - 1 second release");
            DoorSettings doorSettings = MakeSettings<DoorSettings>("Sliding door");
            CrusherSettings crusherSettings = MakeSettings<CrusherSettings>("Crusher cycle");

            Transform room = new GameObject("PROBUILDER - Test room").transform;
            Box("Floor", room, new Vector3(0, -0.25f, 4), new Vector3(26, 0.5f, 24), light);
            Box("Back wall", room, new Vector3(0, 2, 16), new Vector3(26, 4, 0.5f), medium);
            Box("Left boundary", room, new Vector3(-13, 0.5f, 4), new Vector3(0.5f, 1, 24), medium);
            Box("Right boundary", room, new Vector3(13, 0.5f, 4), new Vector3(0.5f, 1, 24), medium);
            for (int z = -6; z <= 14; z += 2)
                Box("Floor seam", room, new Vector3(0, 0.003f, z), new Vector3(25, 0.005f, 0.025f), medium, false);

            Transform doorRoot = new GameObject("Door station").transform;
            Box("Left rail", doorRoot, new Vector3(-1.95f, 3.6f, 0), new Vector3(0.45f, 7.2f, 0.8f), dark);
            Box("Right rail", doorRoot, new Vector3(1.95f, 3.6f, 0), new Vector3(0.45f, 7.2f, 0.8f), dark);
            Box("Lintel", doorRoot, new Vector3(0, 7.25f, 0), new Vector3(4.35f, 0.3f, 0.8f), dark);
            ProBuilderMesh panel = Box("Sliding panel", doorRoot, new Vector3(0, 1.8f, 0), new Vector3(3.4f, 3.6f, 0.45f), medium);
            AddBody(panel);
            DoorEffect door = panel.gameObject.AddComponent<DoorEffect>();
            SetReference(door, "settings", doorSettings);
            Box("Panel stripe", panel.transform, new Vector3(0, 0, -0.24f), new Vector3(3.1f, 0.12f, 0.02f), light, false);
            Label("DOOR", doorRoot, new Vector3(0, 7.8f, -0.5f), 0.65f);
            SavePrefab(doorRoot, "SlidingDoor");
            doorRoot.position = new Vector3(-5, 0, 8);
            PrefabUtility.RecordPrefabInstancePropertyModifications(doorRoot);

            Transform crusherRoot = new GameObject("Crusher station").transform;
            Box("Left support", crusherRoot, new Vector3(-2, 2.8f, 0), new Vector3(0.45f, 5.6f, 3.4f), dark);
            Box("Right support", crusherRoot, new Vector3(2, 2.8f, 0), new Vector3(0.45f, 5.6f, 3.4f), dark);
            Box("Top support", crusherRoot, new Vector3(0, 5.7f, 0), new Vector3(4.5f, 0.35f, 3.4f), dark);
            Box("Impact pad", crusherRoot, new Vector3(0, 0.08f, 0), new Vector3(3.7f, 0.16f, 3.4f), medium);
            ProBuilderMesh head = Box("Crusher head", crusherRoot, new Vector3(0, 3.6f, 0), new Vector3(3.3f, 0.8f, 3.1f), medium);
            AddBody(head);
            CrusherEffect crusher = head.gameObject.AddComponent<CrusherEffect>();
            SetReference(crusher, "settings", crusherSettings);
            Box("Piston", head.transform, new Vector3(0, 1.2f, 0), new Vector3(0.55f, 2, 0.55f), light, false);
            for (int i = -1; i <= 1; i++)
                Box("Warning stripe", head.transform, new Vector3(i, 0, -1.57f), new Vector3(0.3f, 0.65f, 0.025f), dark, false);
            Label("CRUSHER", crusherRoot, new Vector3(0, 6.3f, -1.7f), 0.65f);
            SavePrefab(crusherRoot, "Crusher");
            crusherRoot.position = new Vector3(5, 0, 8);
            PrefabUtility.RecordPrefabInstancePropertyModifications(crusherRoot);

            PressurePlateTrigger doorPlate = BuildPlate(plateSettings);
            SavePrefab(doorPlate.transform, "PressurePlate");
            doorPlate.name = "Pressure plate - Door";
            doorPlate.transform.position = new Vector3(-5, 0, 3);
            PrefabUtility.RecordPrefabInstancePropertyModifications(doorPlate.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(doorPlate.transform);
            Link(doorPlate, door);
            // Prefab reference exists only during editor authoring, never in a runtime field.
            GameObject plateAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/PressurePlate.prefab");
            PressurePlateTrigger crusherPlate = ((GameObject)PrefabUtility.InstantiatePrefab(plateAsset, scene)).GetComponent<PressurePlateTrigger>();
            crusherPlate.name = "Pressure plate - Crusher";
            crusherPlate.transform.position = new Vector3(5, 0, 3);
            PrefabUtility.RecordPrefabInstancePropertyModifications(crusherPlate.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(crusherPlate.transform);
            Link(crusherPlate, crusher);

            Label("STEP ON / OPEN\nSTEP OFF / CLOSE AFTER 1s", room, new Vector3(-5, 1.4f, 5.8f), 0.3f);
            Label("STEP ON / ONE SLAM\nOFF 1s, THEN ON / RETRIGGER", room, new Vector3(5, 1.4f, 5.8f), 0.3f);
            Label("TRIGGER / EFFECT LAB", room, new Vector3(0, 4.8f, 15.6f), 0.7f);

            PlayerController player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            Vector3 spawn = new Vector3(0, 1.2f, -5);
            player.transform.position = spawn;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == "PlayerSpawn") root.transform.position = spawn;

            Camera.main.transform.position = spawn + Vector3.up;
            // All scene geometry is ProBuilder; labels are ordinary TMP scene text.
            // Save only this prototype's assets; other open assets belong to the user.
            foreach (string guid in AssetDatabase.FindAssets("", new[] { Root }))
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeObject = doorPlate;
            SceneView.lastActiveSceneView?.LookAt(new Vector3(0, 2, 6), Quaternion.Euler(30, 0, 0), 22);
            Debug.Log("Built TriggerEffectPrototype with the copied player, 3 reusable prefabs, and editable ProBuilder geometry.");
        }

        public static void BuildBatch()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        private static PressurePlateTrigger BuildPlate(PressurePlateSettings settings)
        {
            Transform root = new GameObject("Pressure plate").transform;
            Box("Base", root, new Vector3(0, 0.08f, 0), new Vector3(2.5f, 0.16f, 2.5f), dark);
            ProBuilderMesh top = Box("Depressing surface", root, new Vector3(0, 0.18f, 0), new Vector3(2.2f, 0.12f, 2.2f), medium, false);
            BoxCollider sensor = root.gameObject.AddComponent<BoxCollider>();
            sensor.isTrigger = true;
            sensor.center = new Vector3(0, 0.65f, 0);
            sensor.size = new Vector3(2.2f, 1.2f, 2.2f);
            PressurePlateTrigger plate = root.gameObject.AddComponent<PressurePlateTrigger>();
            SetReference(plate, "settings", settings);
            SetReference(plate, "plateVisual", top.transform);
            return plate;
        }

        private static ProBuilderMesh Box(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool collider = true)
        {
            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            mesh.name = name;
            mesh.transform.SetParent(parent, false);
            mesh.transform.localPosition = position;
            mesh.ToMesh();
            mesh.Refresh();
            mesh.GetComponent<MeshRenderer>().sharedMaterial = material;
            MeshCollider generatedCollider = mesh.GetComponent<MeshCollider>();
            if (generatedCollider != null) UnityEngine.Object.DestroyImmediate(generatedCollider);
            if (collider) mesh.gameObject.AddComponent<BoxCollider>().size = size;
            Mesh unityMesh = mesh.GetComponent<MeshFilter>().sharedMesh;
            unityMesh.name = name;
            AssetDatabase.CreateAsset(unityMesh, Root + "/Meshes/" + (++meshIndex).ToString("D2") + ".asset");
            mesh.preserveMeshAssetOnDestroy = true;
            return mesh;
        }

        private static void AddBody(ProBuilderMesh mesh)
        {
            Rigidbody body = mesh.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        private static Material MakeMaterial(string name, float gray)
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name;
            material.SetColor("_BaseColor", new Color(gray, gray, gray));
            material.SetFloat("_Smoothness", 0.1f);
            AssetDatabase.CreateAsset(material, Root + "/Materials/" + name + ".mat");
            return material;
        }

        private static T MakeSettings<T>(string name) where T : ScriptableObject
        {
            T settings = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(settings, Root + "/Settings/" + name + ".asset");
            return settings;
        }

        private static void Label(string text, Transform parent, Vector3 position, float size)
        {
            TextMeshPro label = new GameObject(text.Replace('\n', ' ')).AddComponent<TextMeshPro>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            label.text = text;
            label.fontSize = size * 10;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.rectTransform.sizeDelta = new Vector2(7, 2);
        }

        private static void SavePrefab(Transform root, string name)
        {
            PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, Root + "/Prefabs/" + name + ".prefab", InteractionMode.AutomatedAction);
        }

        private static void SetReference(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Link(PressurePlateTrigger plate, TriggerEffect effect)
        {
            SerializedObject serialized = new SerializedObject(plate);
            SerializedProperty effects = serialized.FindProperty("effects");
            effects.arraySize = 1;
            effects.GetArrayElementAtIndex(0).objectReferenceValue = effect;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(plate);
        }
    }
}
