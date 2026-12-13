#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using NormAR.Data;

namespace NormAR.Editor
{
    /// <summary>
    /// Editor utility to sync FBX models into Assets/Resources/Models and
    /// generate LessonData / QuizData ScriptableObjects from JSON.
    /// </summary>
    public static class NormARSceneSetup
    {
        [MenuItem("NormAR/Sync Models & Generate ScriptableObjects")]
        public static void SyncAssetsAndData()
        {
            EnsureFolder("Assets/Resources/Models");
            EnsureFolder("Assets/Data/Modules");

            // Copy FBX models from Assets/Models into Assets/Resources/Models for runtime Resources.Load
            string srcDir = "Assets/Models";
            string dstDir = "Assets/Resources/Models";
            if (Directory.Exists(srcDir))
            {
                foreach (string fbx in Directory.GetFiles(srcDir, "*.fbx"))
                {
                    string fileName = Path.GetFileName(fbx);
                    string dstPath = Path.Combine(dstDir, fileName);
                    if (!File.Exists(dstPath))
                    {
                        AssetDatabase.CopyAsset(fbx, dstPath);
                    }
                }
            }

            // Generate LessonData ScriptableObjects
            TextAsset lessonJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/LessonModules.json");
            if (lessonJson != null)
            {
                var catalog = JsonUtility.FromJson<LessonCatalogJson>(lessonJson.text);
                if (catalog != null && catalog.modules != null)
                {
                    foreach (var m in catalog.modules)
                    {
                        string assetPath = $"Assets/Data/Modules/{m.moduleId}.asset";
                        var so = AssetDatabase.LoadAssetAtPath<LessonData>(assetPath);
                        if (so == null)
                        {
                            so = ScriptableObject.CreateInstance<LessonData>();
                            AssetDatabase.CreateAsset(so, assetPath);
                        }
                        so.moduleId = m.moduleId;
                        so.moduleTitle = m.moduleTitle;
                        so.bloomLevel = m.bloomLevel;
                        so.learningObjective = m.learningObjective;
                        so.steps = m.steps;
                        EditorUtility.SetDirty(so);
                    }
                }
            }

            // Generate QuizData ScriptableObject
            TextAsset quizJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/QuizBank.json");
            if (quizJson != null)
            {
                var bank = JsonUtility.FromJson<QuizBankJson>(quizJson.text);
                if (bank != null && bank.questions != null)
                {
                    string assetPath = "Assets/Data/QuizBankSO.asset";
                    var so = AssetDatabase.LoadAssetAtPath<QuizData>(assetPath);
                    if (so == null)
                    {
                        so = ScriptableObject.CreateInstance<QuizData>();
                        AssetDatabase.CreateAsset(so, assetPath);
                    }
                    so.questions = bank.questions;
                    EditorUtility.SetDirty(so);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NormAR] Synced 3D models to Resources/Models and generated ScriptableObjects in Assets/Data.");
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
