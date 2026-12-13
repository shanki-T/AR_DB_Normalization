#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using NormAR.AR;
using NormAR.Core;
using NormAR.Data;
using NormAR.Quiz;
using NormAR.UI;

namespace NormAR.Editor
{
    /// <summary>
    /// Editor utility to sync FBX models into Assets/Resources/Models,
    /// generate LessonData / QuizData ScriptableObjects from JSON,
    /// wire the NormAR AR scene + HUD/Quiz UI, and build the Android APK.
    /// </summary>
    public static class NormARSceneSetup
    {
        private const string MainScenePath = "Assets/Scenes/SampleScene.unity";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string ApkOutputPath = "Builds/NormAR.apk";

        [MenuItem("NormAR/1. Sync Models & Generate ScriptableObjects")]
        public static List<LessonData> SyncAssetsAndData()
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
                    string dstPath = Path.Combine(dstDir, fileName).Replace("\\", "/");
                    if (!File.Exists(dstPath))
                    {
                        AssetDatabase.CopyAsset(fbx.Replace("\\", "/"), dstPath);
                    }
                }
            }

            AssetDatabase.Refresh();

            // Ensure mesh colliders are generated on all Resources/Models FBX assets for tap-to-inspect raycasting
            if (Directory.Exists(dstDir))
            {
                foreach (string fbx in Directory.GetFiles(dstDir, "*.fbx"))
                {
                    string assetPath = fbx.Replace("\\", "/");
                    if (AssetImporter.GetAtPath(assetPath) is ModelImporter importer && !importer.addCollider)
                    {
                        importer.addCollider = true;
                        importer.SaveAndReimport();
                    }
                }
            }

            var generatedModules = new List<LessonData>();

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
                        generatedModules.Add(so);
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
            Debug.Log($"[NormAR] Synced 3D models (colliders enabled) and generated {generatedModules.Count} LessonData assets + QuizBankSO.");
            return generatedModules;
        }

        [MenuItem("NormAR/2. Setup Scene UI & Managers")]
        public static void SetupScene()
        {
            SyncAssetsAndData();

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            // Load assets AFTER OpenScene(Single) so Unity does not unload them during scene switch
            var moduleIds = new[] { "M01_UNF", "M02_1NF", "M03_2NF", "M04_3NF", "M05_CHALLENGE" };
            var modules = new List<LessonData>();
            foreach (string id in moduleIds)
            {
                var mod = AssetDatabase.LoadAssetAtPath<LessonData>($"Assets/Data/Modules/{id}.asset");
                if (mod != null) modules.Add(mod);
            }
            var quizBankSO = AssetDatabase.LoadAssetAtPath<QuizData>("Assets/Data/QuizBankSO.asset");
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);

            // Disable stock AR template spawner/UI objects without deleting them
            string[] templateObjects = { "Object Spawner", "UI", "Coaching UI", "Greeting Prompt" };
            foreach (string objName in templateObjects)
            {
                GameObject go = FindRootObject(scene, objName);
                if (go != null) go.SetActive(false);
            }

            // Locate ARFoundation managers on XR Origin
            ARRaycastManager raycastManager = UnityEngine.Object.FindFirstObjectByType<ARRaycastManager>(FindObjectsInactive.Include);
            ARPlaneManager planeManager = UnityEngine.Object.FindFirstObjectByType<ARPlaneManager>(FindObjectsInactive.Include);

            // Clean up any existing or duplicate NormAR root objects (including inactive ones)
            DestroyAllRootObjectsByName(scene, "ARStageRoot");
            DestroyAllRootObjectsByName(scene, "NormARManager");
            DestroyAllRootObjectsByName(scene, "NormARManagers");
            DestroyAllRootObjectsByName(scene, "NormARCanvas");

            GameObject stageRoot = new GameObject("ARStageRoot");
            var modelInteraction = stageRoot.AddComponent<ARModelInteraction>();
            stageRoot.SetActive(false); // Activated when user taps a detected plane

            GameObject managersGo = new GameObject("NormARManagers");
            var planePlacement = managersGo.AddComponent<ARPlanePlacement>();
            var stepEngine = managersGo.AddComponent<StepThroughEngine>();
            var quizManager = managersGo.AddComponent<QuizManager>();
            var hudController = managersGo.AddComponent<NormARHUDController>();

            GameObject canvasGo = new GameObject("NormARCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.7f;

            // --- AR HUD Panel ---
            GameObject arHudPanel = CreatePanel("ARHudPanel", canvasGo.transform, new Color(0f, 0f, 0f, 0f));
            StretchFull(arHudPanel.GetComponent<RectTransform>());

            // Top bar (compact so center 3D view stays unobstructed)
            GameObject topBar = CreatePanel("TopBar", arHudPanel.transform, new Color(0.07f, 0.09f, 0.13f, 0.86f));
            RectTransform topRect = topBar.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0f, 1f);
            topRect.anchorMax = new Vector2(1f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.anchoredPosition = new Vector2(0f, -12f);
            topRect.sizeDelta = new Vector2(-32f, 145f);

            TMP_Text statusBannerText = CreateTMP("StatusBannerText", topBar.transform, font, 22f, new Color(0.42f, 0.88f, 1f), TextAlignmentOptions.TopLeft);
            SetRectOffsets(statusBannerText.rectTransform, new Vector2(0f, 0.64f), new Vector2(0.76f, 1f), 16f, 8f, 8f, 2f);
            statusBannerText.text = "Initializing ARCore...";

            TMP_Text moduleTitleText = CreateTMP("ModuleTitleText", topBar.transform, font, 25f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetRectOffsets(moduleTitleText.rectTransform, new Vector2(0f, 0.30f), new Vector2(0.76f, 0.65f), 16f, 8f, 2f, 2f);
            moduleTitleText.text = "1. Unnormalized Form (UNF)";

            TMP_Text stepCounterText = CreateTMP("StepCounterText", topBar.transform, font, 21f, new Color(0.85f, 0.89f, 0.95f), TextAlignmentOptions.BottomLeft);
            SetRectOffsets(stepCounterText.rectTransform, new Vector2(0f, 0f), new Vector2(0.76f, 0.31f), 16f, 8f, 2f, 8f);
            stepCounterText.text = "Step 1/2";

            Button resetBtn = CreateButton("ResetPlacementButton", topBar.transform, font, "Reset", 21f, new Color(0.22f, 0.30f, 0.42f, 1f));
            SetRectOffsets(resetBtn.GetComponent<RectTransform>(), new Vector2(0.78f, 0.52f), new Vector2(0.985f, 0.92f), 4f, 8f, 4f, 3f);
            UnityEventTools.AddPersistentListener(resetBtn.onClick, hudController.OnResetPlacementClicked);

            Button ccBtn = CreateButton("SubtitleToggleButton", topBar.transform, font, "CC", 21f, new Color(0.22f, 0.30f, 0.42f, 1f));
            SetRectOffsets(ccBtn.GetComponent<RectTransform>(), new Vector2(0.78f, 0.08f), new Vector2(0.985f, 0.48f), 4f, 8f, 3f, 4f);
            UnityEventTools.AddPersistentListener(ccBtn.onClick, hudController.ToggleSubtitles);

            // Bottom Card + Controls (compact height for both portrait and landscape)
            GameObject bottomCard = CreatePanel("BottomCard", arHudPanel.transform, new Color(0.07f, 0.09f, 0.13f, 0.88f));
            RectTransform bottomRect = bottomCard.GetComponent<RectTransform>();
            bottomRect.anchorMin = new Vector2(0f, 0f);
            bottomRect.anchorMax = new Vector2(1f, 0f);
            bottomRect.pivot = new Vector2(0.5f, 0f);
            bottomRect.anchoredPosition = new Vector2(0f, 12f);
            bottomRect.sizeDelta = new Vector2(-32f, 410f);

            TMP_Text subtitleText = CreateTMP("SubtitleText", bottomCard.transform, font, 22f, Color.white, TextAlignmentOptions.TopLeft);
            SetRectOffsets(subtitleText.rectTransform, new Vector2(0f, 0.74f), new Vector2(1f, 1f), 16f, 16f, 8f, 4f);
            subtitleText.enableAutoSizing = true;
            subtitleText.fontSizeMin = 14f;
            subtitleText.fontSizeMax = 22f;
            subtitleText.text = "Subtitle";

            GameObject sqlBox = CreatePanel("SqlBox", bottomCard.transform, new Color(0.04f, 0.05f, 0.08f, 0.95f));
            SetRectOffsets(sqlBox.GetComponent<RectTransform>(), new Vector2(0f, 0.34f), new Vector2(1f, 0.73f), 14f, 14f, 4f, 4f);

            TMP_Text sqlCodeText = CreateTMP("SqlCodeText", sqlBox.transform, font, 20f, new Color(0.86f, 0.96f, 0.86f), TextAlignmentOptions.TopLeft);
            StretchFull(sqlCodeText.rectTransform, 10f);
            sqlCodeText.richText = true;
            sqlCodeText.enableAutoSizing = true;
            sqlCodeText.fontSizeMin = 12f;
            sqlCodeText.fontSizeMax = 20f;
            sqlCodeText.overflowMode = TextOverflowModes.Truncate;
            sqlCodeText.text = "-- SQL";

            // Module Selector Row
            GameObject modRow = CreateHorizontalRow("ModuleRow", bottomCard.transform, 8f);
            SetRectOffsets(modRow.GetComponent<RectTransform>(), new Vector2(0f, 0.18f), new Vector2(1f, 0.32f), 14f, 14f, 2f, 2f);
            string[] modLabels = { "UNF", "1NF", "2NF", "3NF", "JOIN" };
            for (int i = 0; i < modLabels.Length; i++)
            {
                Button modBtn = CreateButton($"ModBtn_{modLabels[i]}", modRow.transform, font, modLabels[i], 21f, new Color(0.18f, 0.25f, 0.36f, 1f));
                UnityEventTools.AddIntPersistentListener(modBtn.onClick, hudController.SelectModule, i);
            }

            // Navigation & Quiz Row
            GameObject navRow = CreateHorizontalRow("NavRow", bottomCard.transform, 8f);
            SetRectOffsets(navRow.GetComponent<RectTransform>(), new Vector2(0f, 0.02f), new Vector2(1f, 0.16f), 14f, 14f, 2f, 6f);

            Button prevBtn = CreateButton("PrevStepButton", navRow.transform, font, "< Prev", 21f, new Color(0.20f, 0.28f, 0.38f, 1f));
            UnityEventTools.AddPersistentListener(prevBtn.onClick, hudController.OnPrevStepClicked);

            Button nextBtn = CreateButton("NextStepButton", navRow.transform, font, "Next >", 21f, new Color(0.13f, 0.52f, 0.72f, 1f));
            UnityEventTools.AddPersistentListener(nextBtn.onClick, hudController.OnNextStepClicked);

            Button preQuizBtn = CreateButton("PreQuizButton", navRow.transform, font, "Pre-Quiz", 20f, new Color(0.32f, 0.28f, 0.52f, 1f));
            UnityEventTools.AddPersistentListener(preQuizBtn.onClick, hudController.StartPreQuiz);

            Button challengeBtn = CreateButton("ChallengeButton", navRow.transform, font, "Challenge", 20f, new Color(0.68f, 0.42f, 0.12f, 1f));
            UnityEventTools.AddPersistentListener(challengeBtn.onClick, hudController.StartInSceneChallenge);

            Button postQuizBtn = CreateButton("PostQuizButton", navRow.transform, font, "Post-Quiz", 20f, new Color(0.14f, 0.54f, 0.38f, 1f));
            UnityEventTools.AddPersistentListener(postQuizBtn.onClick, hudController.StartPostQuiz);

            // --- Quiz Panel ---
            GameObject quizPanel = CreatePanel("QuizPanel", canvasGo.transform, new Color(0.05f, 0.07f, 0.10f, 0.94f));
            StretchFull(quizPanel.GetComponent<RectTransform>());

            GameObject quizCard = CreatePanel("QuizCard", quizPanel.transform, new Color(0.10f, 0.13f, 0.19f, 1f));
            SetRectOffsets(quizCard.GetComponent<RectTransform>(), new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.90f), 0f, 0f, 0f, 0f);

            TMP_Text quizHeaderText = CreateTMP("QuizHeaderText", quizCard.transform, font, 28f, new Color(0.45f, 0.88f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetRectOffsets(quizHeaderText.rectTransform, new Vector2(0f, 0.90f), new Vector2(0.82f, 1f), 28f, 10f, 16f, 6f);
            quizHeaderText.text = "Quiz";

            Button closeQuizBtn = CreateButton("CloseQuizButton", quizCard.transform, font, "Close", 24f, new Color(0.55f, 0.18f, 0.18f, 1f));
            SetRectOffsets(closeQuizBtn.GetComponent<RectTransform>(), new Vector2(0.82f, 0.91f), new Vector2(0.97f, 0.98f), 4f, 12f, 8f, 4f);
            UnityEventTools.AddPersistentListener(closeQuizBtn.onClick, hudController.CloseQuizPanel);

            TMP_Text quizQuestionText = CreateTMP("QuizQuestionText", quizCard.transform, font, 30f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            SetRectOffsets(quizQuestionText.rectTransform, new Vector2(0f, 0.70f), new Vector2(1f, 0.89f), 28f, 28f, 8f, 8f);
            quizQuestionText.text = "Question";

            var optionButtons = new Button[4];
            var optionLabels = new TMP_Text[4];
            for (int i = 0; i < 4; i++)
            {
                float top = 0.68f - i * 0.115f;
                float bottom = top - 0.10f;
                Button optBtn = CreateButton($"OptionButton_{i}", quizCard.transform, font, $"Option {i + 1}", 25f, new Color(0.18f, 0.24f, 0.34f, 1f));
                SetRectOffsets(optBtn.GetComponent<RectTransform>(), new Vector2(0f, bottom), new Vector2(1f, top), 28f, 28f, 4f, 4f);
                optionButtons[i] = optBtn;
                optionLabels[i] = optBtn.GetComponentInChildren<TMP_Text>();
                optionLabels[i].alignment = TextAlignmentOptions.MidlineLeft;
                optionLabels[i].margin = new Vector4(16f, 6f, 16f, 6f);
            }

            TMP_Text quizFeedbackText = CreateTMP("QuizFeedbackText", quizCard.transform, font, 26f, Color.white, TextAlignmentOptions.TopLeft);
            SetRectOffsets(quizFeedbackText.rectTransform, new Vector2(0f, 0.11f), new Vector2(1f, 0.22f), 28f, 28f, 8f, 8f);
            quizFeedbackText.text = "";

            Button nextQuestionButton = CreateButton("NextQuestionButton", quizCard.transform, font, "Next Question >", 28f, new Color(0.13f, 0.52f, 0.72f, 1f));
            SetRectOffsets(nextQuestionButton.GetComponent<RectTransform>(), new Vector2(0.20f, 0.02f), new Vector2(0.80f, 0.10f), 0f, 0f, 0f, 0f);
            UnityEventTools.AddPersistentListener(nextQuestionButton.onClick, hudController.OnNextQuestionClicked);
            nextQuestionButton.gameObject.SetActive(false);

            quizPanel.SetActive(false);

            // --- Safety Warning Panel ---
            GameObject safetyPanel = CreatePanel("SafetyWarningPanel", canvasGo.transform, new Color(0.03f, 0.04f, 0.07f, 0.95f));
            StretchFull(safetyPanel.GetComponent<RectTransform>());

            GameObject safetyCard = CreatePanel("SafetyCard", safetyPanel.transform, new Color(0.11f, 0.14f, 0.20f, 1f));
            SetRectOffsets(safetyCard.GetComponent<RectTransform>(), new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.72f), 0f, 0f, 0f, 0f);

            TMP_Text safetyTitle = CreateTMP("SafetyTitle", safetyCard.transform, font, 36f, new Color(1f, 0.82f, 0.25f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetRectOffsets(safetyTitle.rectTransform, new Vector2(0f, 0.74f), new Vector2(1f, 0.94f), 24f, 24f, 10f, 10f);
            safetyTitle.text = "NormAR Safety Notice";

            TMP_Text safetyBody = CreateTMP("SafetyBody", safetyCard.transform, font, 28f, Color.white, TextAlignmentOptions.Center);
            SetRectOffsets(safetyBody.rectTransform, new Vector2(0f, 0.26f), new Vector2(1f, 0.72f), 32f, 32f, 10f, 10f);
            safetyBody.text = "Stay aware of your physical surroundings while using AR.\n\nPoint your camera at a well-lit, textured desk, tap to place the 3D database table, and use Pre-Quiz / Step Controls to learn UNF -> 3NF.";

            Button dismissBtn = CreateButton("DismissSafetyButton", safetyCard.transform, font, "Start Learning", 30f, new Color(0.14f, 0.56f, 0.39f, 1f));
            SetRectOffsets(dismissBtn.GetComponent<RectTransform>(), new Vector2(0.18f, 0.06f), new Vector2(0.82f, 0.22f), 0f, 0f, 0f, 0f);
            UnityEventTools.AddPersistentListener(dismissBtn.onClick, hudController.DismissSafetyWarning);

            // Wire SerializedFields on ARPlanePlacement
            var planeSO = new SerializedObject(planePlacement);
            planeSO.FindProperty("raycastManager").objectReferenceValue = raycastManager;
            planeSO.FindProperty("planeManager").objectReferenceValue = planeManager;
            planeSO.FindProperty("arStageRoot").objectReferenceValue = stageRoot.transform;
            planeSO.ApplyModifiedPropertiesWithoutUndo();

            // Wire SerializedFields on StepThroughEngine
            var stepSO = new SerializedObject(stepEngine);
            stepSO.FindProperty("stageRoot").objectReferenceValue = stageRoot.transform;
            var modProp = stepSO.FindProperty("modules");
            modProp.arraySize = modules.Count;
            for (int i = 0; i < modules.Count; i++)
            {
                modProp.GetArrayElementAtIndex(i).objectReferenceValue = modules[i];
            }
            stepSO.ApplyModifiedPropertiesWithoutUndo();

            // Wire SerializedFields on QuizManager
            var quizSO = new SerializedObject(quizManager);
            quizSO.FindProperty("quizBankSO").objectReferenceValue = quizBankSO;
            quizSO.ApplyModifiedPropertiesWithoutUndo();

            // Wire SerializedFields on NormARHUDController
            var hudSO = new SerializedObject(hudController);
            hudSO.FindProperty("planePlacement").objectReferenceValue = planePlacement;
            hudSO.FindProperty("modelInteraction").objectReferenceValue = modelInteraction;
            hudSO.FindProperty("stepEngine").objectReferenceValue = stepEngine;
            hudSO.FindProperty("quizManager").objectReferenceValue = quizManager;
            hudSO.FindProperty("statusBannerText").objectReferenceValue = statusBannerText;
            hudSO.FindProperty("moduleTitleText").objectReferenceValue = moduleTitleText;
            hudSO.FindProperty("subtitleText").objectReferenceValue = subtitleText;
            hudSO.FindProperty("sqlCodeText").objectReferenceValue = sqlCodeText;
            hudSO.FindProperty("stepCounterText").objectReferenceValue = stepCounterText;
            hudSO.FindProperty("safetyWarningPanel").objectReferenceValue = safetyPanel;
            hudSO.FindProperty("quizPanel").objectReferenceValue = quizPanel;
            hudSO.FindProperty("arHudPanel").objectReferenceValue = arHudPanel;
            hudSO.FindProperty("quizHeaderText").objectReferenceValue = quizHeaderText;
            hudSO.FindProperty("quizQuestionText").objectReferenceValue = quizQuestionText;
            hudSO.FindProperty("quizFeedbackText").objectReferenceValue = quizFeedbackText;
            hudSO.FindProperty("nextQuestionButton").objectReferenceValue = nextQuestionButton;

            var btnArr = hudSO.FindProperty("optionButtons");
            var lblArr = hudSO.FindProperty("optionLabels");
            btnArr.arraySize = 4;
            lblArr.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                btnArr.GetArrayElementAtIndex(i).objectReferenceValue = optionButtons[i];
                lblArr.GetArrayElementAtIndex(i).objectReferenceValue = optionLabels[i];
            }
            hudSO.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            Debug.Log("[NormAR] Scene UI & managers wired and saved to SampleScene.unity.");
        }

        [MenuItem("NormAR/3. Build Android APK")]
        public static void BuildAndroidAPK()
        {
            SetupScene();

            // Configure Android PlayerSettings
            PlayerSettings.companyName = "NormAR";
            PlayerSettings.productName = "NormAR";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.normar.dbnormalization");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

            // Ensure SampleScene is enabled in EditorBuildSettings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            // Switch active build target to Android if needed
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            string buildDir = Path.GetDirectoryName(ApkOutputPath);
            if (!string.IsNullOrEmpty(buildDir) && !Directory.Exists(buildDir))
            {
                Directory.CreateDirectory(buildDir);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = ApkOutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[NormAR] APK build succeeded: {Path.GetFullPath(ApkOutputPath)} ({summary.totalSize} bytes)");
            }
            else
            {
                string err = $"[NormAR] APK build failed with result: {summary.result} (errors: {summary.totalErrors})";
                Debug.LogError(err);
                throw new Exception(err);
            }
        }

        private static GameObject FindRootObject(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;
            }
            return null;
        }

        private static void DestroyAllRootObjectsByName(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0.01f;
            return go;
        }

        private static GameObject CreateHorizontalRow(string name, Transform parent, float spacing)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return go;
        }

        private static TMP_Text CreateTMP(
            string name,
            Transform parent,
            TMP_FontAsset font,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            FontStyles style = FontStyles.Normal)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string label,
            float fontSize,
            Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            Image img = go.GetComponent<Image>();
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text txt = CreateTMP("Label", go.transform, font, fontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            StretchFull(txt.rectTransform, 6f);
            txt.text = label;

            return btn;
        }

        private static void StretchFull(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static void SetRectOffsets(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax,
            float left,
            float right,
            float top,
            float bottom)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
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
