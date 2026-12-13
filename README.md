# AR Database Normalization — Minimal Android AR Project

A minimal, assignment-compliant **Android AR Educational Application** teaching **Database Normalization (UNF → 1NF → 2NF → 3NF)** to undergraduate computing students, built for **Unity (LTS) + AR Foundation (ARCore)** and **Blender**.

---

## 1. Assignment Alignment (Topic #6: Databases and SQL)

| Requirement | Minimal Implementation in This Project |
| :--- | :--- |
| **Target Platform** | Android (ARCore via Unity AR Foundation) |
| **5+ Learning Scenes** | 1. **UNF & Anomalies** (Redundancy, Update/Insert/Delete anomalies)<br>2. **1NF** (Atomic values, removing repeating groups)<br>3. **2NF** (Removing partial dependencies on composite keys)<br>4. **3NF** (Removing transitive dependencies)<br>5. **Challenge Lab** (Interactive normalization + SQL JOIN verification) |
| **8+ 3D Models** | 9 mobile-optimised 3D models generated via Blender Python (`blender_scripts/`) |
| **3+ Interactions** | Tap-to-inspect/label, Drag-to-split table/assign columns, Rotate/Scale AR board, Step-through slider/buttons |
| **Step-Through Engine** | Advances 3D table-splitting/key-linking animation alongside highlighted SQL (`CREATE TABLE` / `FOREIGN KEY` / `JOIN`) |
| **Assessment** | 20+ question bank (Pre-quiz, In-scene challenges, Post-quiz) stored locally in JSON / `PlayerPrefs` |
| **Accessibility & Safety** | ≥16 sp text, ≥48 dp touch targets, colour-blind-safe palette (Okabe-Ito), subtitles for narration, launch safety warning |

---

## 2. Project Structure

```text
AR-DB-Normalization/
├── README.md
├── Docs/
│   └── 3D_Asset_Catalog.md          # Model specs, triangle budgets, naming convention
├── BlenderAssets/
│   ├── scripts/                     # Modular bpy Python scripts
│   │   ├── common_utils.py          # Shared materials, bevels, text/grid helpers, export
│   │   ├── generate_all.py          # Master script to build & export all 9 models
│   │   ├── model_01_unf_table.py
│   │   ├── model_02_1nf_table.py
│   │   ├── model_03_2nf_split.py
│   │   ├── model_04_3nf_schema.py
│   │   ├── model_05_primary_key.py
│   │   ├── model_06_foreign_key_link.py
│   │   ├── model_07_anomaly_warning.py
│   │   ├── model_08_dependency_arrow.py
│   │   └── model_09_sql_query_cursor.py
│   ├── blend/                       # Generated .blend source files
│   └── export_glb/                  # Exported .glb models ready for Unity
└── UnityProject/                    # Placeholder for Unity LTS + AR Foundation project
    ├── Assets/
    │   ├── Models/                  # Copy export_glb/*.glb here
    │   ├── Scripts/
    │   │   ├── AR/                  # ARPlanePlacement, ARInteractionController
    │   │   ├── Core/                # StepThroughEngine, SceneLoader
    │   │   ├── Data/                # LessonData (ScriptableObject), QuizQuestion
    │   │   └── Quiz/                # QuizManager, LocalScoreStorage
    │   └── Prefabs/
    └── ProjectSettings/
```

---

## 3. Generating the 3D Models

All 3D models are procedurally generated and exported using **Blender 5.2.2 LTS**:

```bash
blender --background --python BlenderAssets/scripts/generate_all.py
```

Outputs are saved to:
- `BlenderAssets/blend/*.blend` (source files required for Deliverable #5)
- `BlenderAssets/export_glb/*.glb` (ready to drag into Unity `Assets/Models/`)
