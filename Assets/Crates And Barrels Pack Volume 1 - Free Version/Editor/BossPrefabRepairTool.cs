using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BossPrefabRepairTool
{
    private const string BossModelPath = "Assets/Models/Weather_Report_Boss.fbx";
    private const string BossPrefabPath = "Assets/Models/BossCharacter.prefab";

    [MenuItem("Tools/Boss/Create And Assign Boss Prefab")]
    private static void CreateAndAssignBossPrefab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Exit Play Mode before repairing the boss prefab.");
            return;
        }

        GameManager manager = Object.FindFirstObjectByType<GameManager>();
        if (manager == null)
        {
            Debug.LogError("Open the scene containing GameManager before running the boss prefab repair.");
            return;
        }

        GameObject modelRoot = AssetDatabase.LoadAssetAtPath<GameObject>(BossModelPath);
        if (modelRoot == null)
        {
            modelRoot = AssetDatabase.LoadAllAssetsAtPath(BossModelPath)
                .OfType<GameObject>()
                .FirstOrDefault(candidate => candidate.transform.parent == null);
        }

        if (modelRoot == null)
        {
            string importedAssets = string.Join(", ", AssetDatabase.LoadAllAssetsAtPath(BossModelPath)
                .Select(asset => asset.GetType().Name + ":" + asset.name));
            Debug.LogError("No GameObject root was imported from " + BossModelPath + ". Imported assets: " + importedAssets);
            return;
        }

        GameObject temporaryInstance = PrefabUtility.InstantiatePrefab(modelRoot) as GameObject;
        if (temporaryInstance == null)
            temporaryInstance = Object.Instantiate(modelRoot);

        if (temporaryInstance == null)
        {
            Debug.LogError("Unity could not instantiate the boss model root " + modelRoot.name + ".");
            return;
        }

        temporaryInstance.name = "Boss Character";
        if (temporaryInstance.GetComponent<BossController>() == null)
            temporaryInstance.AddComponent<BossController>();

        GameObject bossPrefab = PrefabUtility.SaveAsPrefabAsset(temporaryInstance, BossPrefabPath, out bool saved);
        Object.DestroyImmediate(temporaryInstance);
        if (!saved || bossPrefab == null)
        {
            Debug.LogError("Unity could not save the boss prefab at " + BossPrefabPath + ".");
            return;
        }

        Undo.RecordObject(manager, "Assign Boss Prefab");
        SerializedObject serializedManager = new SerializedObject(manager);
        SerializedProperty bossPrefabProperty = serializedManager.FindProperty("bossPrefab");
        if (bossPrefabProperty == null)
        {
            Debug.LogError("GameManager has no serialized bossPrefab field.");
            return;
        }

        bossPrefabProperty.objectReferenceValue = bossPrefab;
        serializedManager.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        AssetDatabase.SaveAssets();
        Selection.activeObject = bossPrefab;
        Debug.Log("Created BossCharacter.prefab with BossController and assigned it to GameManager. Save the active scene to keep the assignment.", bossPrefab);
    }
}