# Project Charter — NormAR (Database Normalization AR App)

| Field | Details |
| :--- | :--- |
| **Project Title** | NormAR: Augmented Reality Educational App for Database Normalization |
| **Topic** | Databases and SQL — Normalization (UNF → 1NF → 2NF → 3NF) & SQL JOINs |
| **Target Platform** | Android (ARCore via Unity 6 LTS + AR Foundation 6.5) |
| **Target Learners** | Undergraduate Computing / Software Engineering students taking a Database Systems module |

## 1. Problem Statement
Undergraduate students frequently struggle to connect abstract normalization rules (atomicity, partial dependencies, transitive dependencies) with concrete relational table decomposition and SQL `JOIN` queries. Static 2D slides fail to show how attributes physically split into separate tables and reconnect via Primary/Foreign Keys.

## 2. Suitability Test (Section 2.2)
- **Hard to teach with 2D alone:** Spatial 3D decomposition of tables and floating functional-dependency / FK links make structural splitting immediately visible.
- **10–15 minute session:** Five focused modules (UNF, 1NF, 2NF, 3NF, Challenge Lab) fit cleanly within a 10–15 minute guided session.
- **Measurable learning:** Evaluated via a 10-question Pre-Quiz, in-scene challenges, and an equivalent 10-question Post-Quiz.

## 3. Measurable Objectives
1. Design and build **5 interactive AR modules** aligned to Bloom's *Understand, Apply, Analyse* levels.
2. Produce **9 mobile-optimised 3D models** (< 30k hero / < 5k prop triangles) using Blender Python (`bpy`).
3. Implement a **Step-Through Engine** linking 3D schema transformations with highlighted SQL statements.
4. Achieve **≥ 20% average learning gain** (Post-Quiz vs. Pre-Quiz) and **SUS ≥ 68** with **8+ UG testers**.
5. Meet all Section 5 release standards (≥ 30 FPS, ≤ 200 MB, zero crashes in 30-min test, accessible UI).
