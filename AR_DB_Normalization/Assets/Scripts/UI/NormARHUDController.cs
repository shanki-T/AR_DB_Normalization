using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NormAR.AR;
using NormAR.Core;
using NormAR.Data;
using NormAR.Quiz;

namespace NormAR.UI
{
    /// <summary>
    /// Coordinates HUD panels: launch safety warning, AR status, subtitles,
    /// highlighted SQL snippet panel, module navigation, and Pre/Post Quiz UI.
    /// </summary>
    public class NormARHUDController : MonoBehaviour
    {
        [Header("Core Managers")]
        [SerializeField] private ARPlanePlacement planePlacement;
        [SerializeField] private ARModelInteraction modelInteraction;
        [SerializeField] private StepThroughEngine stepEngine;
        [SerializeField] private QuizManager quizManager;

        [Header("HUD Text Elements (min 16sp)")]
        [SerializeField] private TMP_Text statusBannerText;
        [SerializeField] private TMP_Text moduleTitleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text sqlCodeText;
        [SerializeField] private TMP_Text stepCounterText;

        [Header("Panels")]
        [SerializeField] private GameObject safetyWarningPanel;
        [SerializeField] private GameObject quizPanel;
        [SerializeField] private GameObject arHudPanel;

        [Header("Quiz UI")]
        [SerializeField] private TMP_Text quizHeaderText;
        [SerializeField] private TMP_Text quizQuestionText;
        [SerializeField] private TMP_Text quizFeedbackText;
        [SerializeField] private Button[] optionButtons;
        [SerializeField] private TMP_Text[] optionLabels;
        [SerializeField] private Button nextQuestionButton;

        private bool _subtitlesEnabled = true;

        private void OnEnable()
        {
            if (planePlacement != null) planePlacement.OnStatusChanged += UpdateStatus;
            if (modelInteraction != null) modelInteraction.OnObjectInspected += UpdateStatus;
            if (stepEngine != null) stepEngine.OnStepChanged += HandleStepChanged;
            if (quizManager != null)
            {
                quizManager.OnQuestionLoaded += HandleQuestionLoaded;
                quizManager.OnAnswerEvaluated += HandleAnswerEvaluated;
                quizManager.OnQuizCompleted += HandleQuizCompleted;
            }
        }

        private void OnDisable()
        {
            if (planePlacement != null) planePlacement.OnStatusChanged -= UpdateStatus;
            if (modelInteraction != null) modelInteraction.OnObjectInspected -= UpdateStatus;
            if (stepEngine != null) stepEngine.OnStepChanged -= HandleStepChanged;
            if (quizManager != null)
            {
                quizManager.OnQuestionLoaded -= HandleQuestionLoaded;
                quizManager.OnAnswerEvaluated -= HandleAnswerEvaluated;
                quizManager.OnQuizCompleted -= HandleQuizCompleted;
            }
        }

        private void Start()
        {
            if (safetyWarningPanel != null) safetyWarningPanel.SetActive(true);
            if (quizPanel != null) quizPanel.SetActive(false);
            if (stepEngine != null) stepEngine.LoadModule(0);
        }

        public void DismissSafetyWarning()
        {
            if (safetyWarningPanel != null) safetyWarningPanel.SetActive(false);
            if (arHudPanel != null) arHudPanel.SetActive(true);
        }

        public void ToggleSubtitles()
        {
            _subtitlesEnabled = !_subtitlesEnabled;
            if (subtitleText != null) subtitleText.gameObject.SetActive(_subtitlesEnabled);
        }

        public void OnNextStepClicked() => stepEngine?.NextStep();
        public void OnPrevStepClicked() => stepEngine?.PreviousStep();
        public void OnResetPlacementClicked() => planePlacement?.ResetPlacement();
        public void SelectModule(int idx) => stepEngine?.LoadModule(idx);

        public void StartPreQuiz() => OpenQuiz(QuizPhase.PreQuiz);
        public void StartPostQuiz() => OpenQuiz(QuizPhase.PostQuiz);
        public void StartInSceneChallenge()
        {
            if (stepEngine == null) return;
            var mods = stepEngine.GetModules();
            string modId = mods.Count > stepEngine.CurrentModuleIndex ? mods[stepEngine.CurrentModuleIndex].moduleId : null;
            OpenQuiz(QuizPhase.InSceneChallenge, modId);
        }

        public void OnNextQuestionClicked() => quizManager?.NextQuestion();

        public void CloseQuizPanel()
        {
            if (quizPanel != null) quizPanel.SetActive(false);
        }

        private void OpenQuiz(QuizPhase phase, string moduleFilter = null)
        {
            if (quizPanel != null) quizPanel.SetActive(true);
            if (quizFeedbackText != null) quizFeedbackText.text = "";
            quizManager?.StartQuiz(phase, moduleFilter);
        }

        private void UpdateStatus(string msg)
        {
            if (statusBannerText != null) statusBannerText.text = msg;
        }

        private void HandleStepChanged(LessonData mod, LessonStepData step, int stepIdx, int totalSteps)
        {
            if (moduleTitleText != null) moduleTitleText.text = $"{mod.moduleTitle} [{mod.bloomLevel}]";
            if (stepCounterText != null) stepCounterText.text = $"Step {stepIdx + 1}/{totalSteps}: {step.stepTitle}";
            if (subtitleText != null) subtitleText.text = step.subtitleText;
            if (sqlCodeText != null) sqlCodeText.text = FormatHighlightedSql(step.sqlSnippet, step.highlightedSqlLine);
        }

        private void HandleQuestionLoaded(QuizQuestionItem q, int idx, int total)
        {
            if (quizHeaderText != null) quizHeaderText.text = $"{q.phase} ({idx + 1}/{total}) • {q.bloomLevel}";
            if (quizQuestionText != null) quizQuestionText.text = q.questionText;
            if (quizFeedbackText != null) quizFeedbackText.text = "";

            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool hasOpt = q.options != null && i < q.options.Length;
                optionButtons[i].gameObject.SetActive(hasOpt);
                optionButtons[i].interactable = hasOpt;
                if (!hasOpt) continue;

                optionLabels[i].text = q.options[i];
                int captured = i;
                optionButtons[i].onClick.RemoveAllListeners();
                optionButtons[i].onClick.AddListener(() => quizManager.SubmitAnswer(captured));
            }

            if (nextQuestionButton != null) nextQuestionButton.gameObject.SetActive(false);
        }

        private void HandleAnswerEvaluated(bool isCorrect, string feedback)
        {
            if (quizFeedbackText != null)
            {
                quizFeedbackText.text = feedback;
                quizFeedbackText.color = isCorrect ? new Color(0f, 0.62f, 0.45f) : new Color(0.84f, 0.27f, 0.10f);
            }

            if (optionButtons != null)
            {
                foreach (var btn in optionButtons)
                {
                    if (btn != null) btn.interactable = false;
                }
            }

            if (nextQuestionButton != null) nextQuestionButton.gameObject.SetActive(true);
        }

        private void HandleQuizCompleted(QuizPhase phase, int correct, int total, float pct)
        {
            var (_, _, gain) = QuizManager.GetStoredLearningGain();
            if (quizQuestionText != null)
            {
                quizQuestionText.text = total > 0
                    ? $"{phase} Complete!\nScore: {correct}/{total} ({pct:F0}%)"
                    : $"No questions available for {phase}.";
                if (total > 0 && phase == QuizPhase.PostQuiz)
                {
                    quizQuestionText.text += $"\nMeasured Learning Gain: {gain:+0.0;-0.0;0}%";
                }
            }
            if (optionButtons != null)
            {
                foreach (var btn in optionButtons)
                {
                    if (btn != null) btn.gameObject.SetActive(false);
                }
            }
            if (nextQuestionButton != null) nextQuestionButton.gameObject.SetActive(false);
        }

        private static string FormatHighlightedSql(string sql, int highlightLine)
        {
            if (string.IsNullOrEmpty(sql)) return string.Empty;
            string[] lines = sql.Split('\n');
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i == highlightLine)
                    sb.AppendLine($"<mark=#F2C42644><b>> {lines[i]}</b></mark>");
                else
                    sb.AppendLine($"  {lines[i]}");
            }
            return sb.ToString();
        }
    }
}
