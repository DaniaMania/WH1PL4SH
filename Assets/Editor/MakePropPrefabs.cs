using System.IO;
using UnityEditor;
using UnityEngine;

public static class MakePropPrefabs
{
    [MenuItem("Assets/Make Prop Prefabs (Box Colliders)")]
    static void Make()
    {
        const string outDir = "Assets/Prefabs/Props";
        Directory.CreateDirectory(outDir);
        AssetDatabase.Refresh();

        foreach (var model in Selection.gameObjects)
        {
            string path = AssetDatabase.GetAssetPath(model);
            if (!path.ToLower().EndsWith(".fbx")) continue;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                if (!mf.GetComponent<Collider>())
                    mf.gameObject.AddComponent<BoxCollider>(); // auto-fits to mesh bounds

            PrefabUtility.SaveAsPrefabAsset(inst, $"{outDir}/{model.name}.prefab"); // saves as a variant
            Object.DestroyImmediate(inst);
        }
        AssetDatabase.SaveAssets();
    }
}