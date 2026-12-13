# Content Design Document — NormAR

## 1. Pedagogical Alignment (Bloom's Taxonomy & Mayer's Principles)
- **Bloom's Levels:** *Understand* (UNF anomalies), *Apply* (1NF atomicity, 2NF split, SQL JOIN), *Analyse* (3NF transitive dependency removal, schema trade-offs).
- **Mayer's Principles:**
  - *Spatial Contiguity:* SQL snippets and column labels appear directly beside the 3D table.
  - *Segmenting:* Learners advance at their own pace via the Step-Through Engine.
  - *Modality & Accessibility:* Narration paired with high-contrast English subtitles and Okabe-Ito colour-blind-safe materials.

## 2. Five Learning Modules (Scenes)

| # | Module | Bloom's | Learning Objective | 3D Hero & Prop |
| :-: | :--- | :--- | :--- | :--- |
| 1 | **UNF & Anomalies** | Understand | Identify repeating groups and explain Update, Insert, and Delete anomalies. | `M01_UNF_Table` + `M07_AnomalyWarning` |
| 2 | **1NF (Atomicity)** | Apply | Flatten multi-value cells into atomic rows with a composite Primary Key. | `M02_1NF_Table` + `M05_PrimaryKey` |
| 3 | **2NF (Partial Dep.)** | Apply | Remove partial dependencies by splitting `Students` and `Enrollments`. | `M03_2NF_Split` + `M06_ForeignKeyLink` |
| 4 | **3NF (Transitive Dep.)** | Analyse | Eliminate `CustID → ZipCode → City` by extracting `Cities`. | `M04_3NF_Schema` + `M08_DependencyArrow` |
| 5 | **SQL Challenge Lab** | Analyse | Trace a multi-table `INNER JOIN` across normalized 3NF tables. | `M04_3NF_Schema` + `M09_SQLQueryCursor` |

## 3. Question Bank Summary (24 Questions)
Stored in `Assets/Resources/QuizBank.json` and `Assets/Data/QuizBankSO.asset`:
- **Pre-Quiz (`PRE_01`–`PRE_10`):** 10 questions covering UNF, 1NF, 2NF, 3NF, and SQL JOINs.
- **In-Scene Challenges (`IN_01`–`IN_04`):** 4 spatial/visual questions tied directly to the 3D models on the desk.
- **Post-Quiz (`POST_01`–`POST_10`):** 10 equivalent-difficulty questions for measuring learning gain.
