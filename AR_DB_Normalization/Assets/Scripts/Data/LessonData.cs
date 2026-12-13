using System;
using System.Collections.Generic;
using UnityEngine;

namespace NormAR.Data
{
    [Serializable]
    public class LessonStepData
    {
        public string stepTitle;
        [TextArea(2, 4)] public string subtitleText;
        [TextArea(3, 6)] public string sqlSnippet;
        public int highlightedSqlLine;
        public string activeModelName;
        public string helperPropName;
        public Vector3 helperPropLocalOffset;
    }

    [Serializable]
    public class LessonModuleJson
    {
        public string moduleId;
        public string moduleTitle;
        public string bloomLevel;
        public string learningObjective;
        public List<LessonStepData> steps = new List<LessonStepData>();
    }

    [Serializable]
    public class LessonCatalogJson
    {
        public List<LessonModuleJson> modules = new List<LessonModuleJson>();
    }

    /// <summary>
    /// ScriptableObject representing one AR learning module (UNF, 1NF, 2NF, 3NF, Challenge).
    /// Allows content updates without editing C# code.
    /// </summary>
    [CreateAssetMenu(fileName = "LessonModule", menuName = "NormAR/Lesson Module")]
    public class LessonData : ScriptableObject
    {
        public string moduleId;
        public string moduleTitle;
        public string bloomLevel;
        [TextArea(2, 3)] public string learningObjective;
        public List<LessonStepData> steps = new List<LessonStepData>();
    }
}
