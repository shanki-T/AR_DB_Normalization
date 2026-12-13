using System;
using System.Collections.Generic;
using UnityEngine;

namespace NormAR.Data
{
    public enum QuizPhase
    {
        PreQuiz,
        InSceneChallenge,
        PostQuiz
    }

    [Serializable]
    public class QuizQuestionItem
    {
        public string id;
        public string phase; // "PreQuiz", "InSceneChallenge", "PostQuiz"
        public string moduleId;
        public string bloomLevel;
        [TextArea(2, 4)] public string questionText;
        public string[] options;
        public int correctIndex;
        [TextArea(2, 4)] public string explanation;
    }

    [Serializable]
    public class QuizBankJson
    {
        public List<QuizQuestionItem> questions = new List<QuizQuestionItem>();
    }

    /// <summary>
    /// ScriptableObject container for the 20+ UG-level Database Normalization question bank.
    /// </summary>
    [CreateAssetMenu(fileName = "QuizBankSO", menuName = "NormAR/Quiz Bank")]
    public class QuizData : ScriptableObject
    {
        public List<QuizQuestionItem> questions = new List<QuizQuestionItem>();
    }
}
