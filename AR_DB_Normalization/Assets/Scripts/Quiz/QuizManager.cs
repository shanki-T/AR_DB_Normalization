using System;
using System.Collections.Generic;
using UnityEngine;
using NormAR.Data;

namespace NormAR.Quiz
{
    /// <summary>
    /// Manages Pre-Quiz, In-Scene Challenges, and Post-Quiz with instant feedback
    /// and anonymous local score storage (PlayerPrefs) for learning-gain calculation.
    /// </summary>
    public class QuizManager : MonoBehaviour
    {
        private const string PreScoreKey = "NormAR_PreQuizScore";
        private const string PostScoreKey = "NormAR_PostQuizScore";

        [SerializeField] private QuizData quizBankSO;

        private readonly List<QuizQuestionItem> _activeQuestions = new List<QuizQuestionItem>();
        private int _currentIndex;
        private int _correctCount;
        private QuizPhase _activePhase;
        private bool _answeredCurrent;

        public System.Action<QuizQuestionItem, int, int> OnQuestionLoaded;
        public System.Action<bool, string> OnAnswerEvaluated;
        public System.Action<QuizPhase, int, int, float> OnQuizCompleted;

        private void Awake()
        {
            LoadBankIfEmpty();
        }

        public void StartQuiz(QuizPhase phase, string moduleFilter = null)
        {
            LoadBankIfEmpty();

            _activePhase = phase;
            _activeQuestions.Clear();
            _currentIndex = 0;
            _correctCount = 0;
            _answeredCurrent = false;

            if (quizBankSO == null || quizBankSO.questions == null)
            {
                OnQuizCompleted?.Invoke(_activePhase, 0, 0, 0f);
                return;
            }

            string phaseStr = phase.ToString();
            foreach (var q in quizBankSO.questions)
            {
                if (q.phase != phaseStr) continue;
                if (!string.IsNullOrEmpty(moduleFilter) && q.moduleId != moduleFilter) continue;
                _activeQuestions.Add(q);
            }

            if (_activeQuestions.Count > 0)
            {
                OnQuestionLoaded?.Invoke(_activeQuestions[0], 0, _activeQuestions.Count);
            }
            else
            {
                OnQuizCompleted?.Invoke(_activePhase, 0, 0, 0f);
            }
        }

        public void SubmitAnswer(int selectedIndex)
        {
            if (_answeredCurrent || _currentIndex >= _activeQuestions.Count) return;

            _answeredCurrent = true;
            QuizQuestionItem q = _activeQuestions[_currentIndex];
            bool isCorrect = selectedIndex == q.correctIndex;
            if (isCorrect) _correctCount++;

            string feedback = isCorrect
                ? $"Correct! {q.explanation}"
                : $"Not quite. {q.explanation}";

            OnAnswerEvaluated?.Invoke(isCorrect, feedback);
        }

        public void NextQuestion()
        {
            _answeredCurrent = false;
            _currentIndex++;
            if (_currentIndex < _activeQuestions.Count)
            {
                OnQuestionLoaded?.Invoke(_activeQuestions[_currentIndex], _currentIndex, _activeQuestions.Count);
                return;
            }

            float pct = _activeQuestions.Count > 0
                ? (_correctCount / (float)_activeQuestions.Count) * 100f
                : 0f;

            SaveScoreLocally(_activePhase, pct);
            OnQuizCompleted?.Invoke(_activePhase, _correctCount, _activeQuestions.Count, pct);
        }

        public static (float prePct, float postPct, float gainPct) GetStoredLearningGain()
        {
            float pre = PlayerPrefs.GetFloat(PreScoreKey, -1f);
            float post = PlayerPrefs.GetFloat(PostScoreKey, -1f);
            float gain = (pre >= 0f && post >= 0f) ? (post - pre) : 0f;
            return (pre, post, gain);
        }

        private static void SaveScoreLocally(QuizPhase phase, float pct)
        {
            if (phase == QuizPhase.PreQuiz) PlayerPrefs.SetFloat(PreScoreKey, pct);
            else if (phase == QuizPhase.PostQuiz) PlayerPrefs.SetFloat(PostScoreKey, pct);
            PlayerPrefs.Save();
        }

        private void LoadBankIfEmpty()
        {
            if (quizBankSO != null && quizBankSO.questions.Count > 0) return;

            TextAsset jsonAsset = Resources.Load<TextAsset>("QuizBank");
            if (jsonAsset == null) return;

            QuizBankJson parsed = JsonUtility.FromJson<QuizBankJson>(jsonAsset.text);
            quizBankSO = ScriptableObject.CreateInstance<QuizData>();
            if (parsed != null && parsed.questions != null)
            {
                quizBankSO.questions = parsed.questions;
            }
        }
    }
}
