using System.Collections.Generic;
using UnityEngine;
using NormAR.Data;

namespace NormAR.Core
{
    /// <summary>
    /// Core state machine that advances 3D normalization models, helper props,
    /// highlighted SQL snippets, and subtitles in lockstep.
    /// </summary>
    public class StepThroughEngine : MonoBehaviour
    {
        [Header("Data Source")]
        [SerializeField] private List<LessonData> modules = new List<LessonData>();

        [Header("3D Stage Root")]
        [SerializeField] private Transform stageRoot;

        public int CurrentModuleIndex { get; private set; }
        public int CurrentStepIndex { get; private set; }

        public System.Action<LessonData, LessonStepData, int, int> OnStepChanged;

        private readonly Dictionary<string, GameObject> _spawnedModels = new Dictionary<string, GameObject>();
        private GameObject _activeHero;
        private GameObject _activeHelper;

        private void Awake()
        {
            LoadModulesFromJsonIfEmpty();
        }

        public void LoadModule(int moduleIndex)
        {
            if (modules == null || modules.Count == 0) return;
            CurrentModuleIndex = Mathf.Clamp(moduleIndex, 0, modules.Count - 1);
            CurrentStepIndex = 0;
            ApplyCurrentStep();
        }

        public void NextStep()
        {
            if (modules == null || modules.Count == 0) return;
            var mod = modules[CurrentModuleIndex];
            if (CurrentStepIndex < mod.steps.Count - 1)
            {
                CurrentStepIndex++;
            }
            else if (CurrentModuleIndex < modules.Count - 1)
            {
                CurrentModuleIndex++;
                CurrentStepIndex = 0;
            }
            ApplyCurrentStep();
        }

        public void PreviousStep()
        {
            if (modules == null || modules.Count == 0) return;
            if (CurrentStepIndex > 0)
            {
                CurrentStepIndex--;
            }
            else if (CurrentModuleIndex > 0)
            {
                CurrentModuleIndex--;
                CurrentStepIndex = Mathf.Max(0, modules[CurrentModuleIndex].steps.Count - 1);
            }
            ApplyCurrentStep();
        }

        public IReadOnlyList<LessonData> GetModules() => modules;

        public void ApplyCurrentStep()
        {
            if (modules == null || modules.Count == 0) return;
            LessonData mod = modules[CurrentModuleIndex];
            if (mod.steps == null || mod.steps.Count == 0) return;

            LessonStepData step = mod.steps[CurrentStepIndex];
            Update3DVisuals(step);
            OnStepChanged?.Invoke(mod, step, CurrentStepIndex, mod.steps.Count);
        }

        private void Update3DVisuals(LessonStepData step)
        {
            if (stageRoot == null) return;

            if (_activeHero != null) _activeHero.SetActive(false);
            if (_activeHelper != null) _activeHelper.SetActive(false);

            _activeHero = GetOrSpawnModel(step.activeModelName);
            if (_activeHero != null)
            {
                _activeHero.transform.localPosition = Vector3.zero;
                _activeHero.transform.localRotation = Quaternion.identity;
                _activeHero.SetActive(true);
            }

            if (!string.IsNullOrEmpty(step.helperPropName))
            {
                _activeHelper = GetOrSpawnModel(step.helperPropName);
                if (_activeHelper != null)
                {
                    _activeHelper.transform.localPosition = step.helperPropLocalOffset;
                    _activeHelper.transform.localRotation = Quaternion.identity;
                    _activeHelper.SetActive(true);
                }
            }
        }

        private GameObject GetOrSpawnModel(string modelName)
        {
            if (string.IsNullOrEmpty(modelName)) return null;
            if (_spawnedModels.TryGetValue(modelName, out GameObject cached)) return cached;

            Transform existing = stageRoot.Find(modelName);
            if (existing != null)
            {
                _spawnedModels[modelName] = existing.gameObject;
                return existing.gameObject;
            }

            GameObject prefab = Resources.Load<GameObject>($"Models/{modelName}");
            if (prefab == null)
            {
                Debug.LogWarning($"[NormAR] Missing model in Resources/Models/{modelName}");
                return null;
            }

            GameObject instance = Instantiate(prefab, stageRoot);
            instance.name = modelName;
            _spawnedModels[modelName] = instance;
            return instance;
        }

        private void LoadModulesFromJsonIfEmpty()
        {
            if (modules != null)
            {
                modules.RemoveAll(m => m == null);
                if (modules.Count > 0) return;
            }

            TextAsset jsonAsset = Resources.Load<TextAsset>("LessonModules");
            if (jsonAsset == null) return;

            LessonCatalogJson catalog = JsonUtility.FromJson<LessonCatalogJson>(jsonAsset.text);
            if (catalog == null || catalog.modules == null) return;

            modules = new List<LessonData>();
            foreach (var m in catalog.modules)
            {
                var so = ScriptableObject.CreateInstance<LessonData>();
                so.moduleId = m.moduleId;
                so.moduleTitle = m.moduleTitle;
                so.bloomLevel = m.bloomLevel;
                so.learningObjective = m.learningObjective;
                so.steps = m.steps;
                modules.Add(so);
            }
        }
    }
}
