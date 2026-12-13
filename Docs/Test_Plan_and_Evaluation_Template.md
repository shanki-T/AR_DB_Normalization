# Test Plan & Evaluation Template (Deliverable #8)

## 1. Functional Test Cases (40+ Cases — Summary Matrix)

| ID | Category | Test Case | Expected Result | Status |
| :--- | :--- | :--- | :--- | :--- |
| FT-01..05 | Launch & Safety | Cold start, safety modal, camera permission prompt, subtitle toggle | Loads ≤ 5s, warning shown, subtitles toggle cleanly | `[ ]` |
| FT-06..12 | AR Tracking | Plane detection, tap-to-place, reset placement, low-light prompt, tracking loss recovery | Table anchors stably; helpful message on tracking loss | `[ ]` |
| FT-13..18 | 3D Interaction | 1-finger Y-rotate, 2-finger pinch scale (0.4x–2.0x), tap-to-inspect column/key | Smooth 30+ FPS; status banner shows inspected part | `[ ]` |
| FT-19..28 | Step-Through | Step forward/back across all 5 modules, SQL line highlight sync, 3D model swap | Exact sync between 3D model, prop, SQL highlight, subtitle | `[ ]` |
| FT-29..36 | Quiz & Storage | Pre-Quiz (10), In-Scene (4), Post-Quiz (10), instant feedback, local gain calculation | Scores saved in `PlayerPrefs`; gain % computed accurately | `[ ]` |
| FT-37..42 | Performance | 30-min stability run, thermal check, battery < 15%/15m, APK size ≤ 200MB | Zero crashes; meets all Section 5 benchmarks | `[ ]` |

## 2. User Study Protocol (8+ UG Testers — Appendix B & C)
1. Obtain written informed consent; assign anonymous participant IDs (`P01`–`P08+`).
2. Administer **10-question Pre-Quiz** in-app; record score.
3. Allow **10–15 minutes** of unassisted app use; note observed usability issues.
4. Administer **10-question Post-Quiz** in-app; record score and compute `Gain = Post - Pre`.
5. Administer **SUS (10 items, 1–5)** + 3 open questions (*Liked most? Confusing? How to improve?*).
