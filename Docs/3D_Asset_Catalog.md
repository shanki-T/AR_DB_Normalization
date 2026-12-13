# 3D Asset Catalog — AR Database Normalization

All models follow the assignment's mobile optimisation rules:
- **Hero models:** max 30,000 triangles (ours are ~100–3,000 triangles for ultra-smooth 60 FPS on mid-range Android)
- **Small props:** max 5,000 triangles
- **Materials:** Colour-blind-safe (Okabe-Ito inspired) PBR materials, shared across models to minimise draw calls
- **Pivot:** Bottom-center `(0, 0, 0)` for desk/plane placement, or center for floating indicators
- **Scale:** Real-world AR desk scale (1 Blender unit = 1 meter; tables ~0.35 m–0.50 m wide)

## Models List (9 Models — Exceeds 8+ Minimum)

| # | Asset Name | Category | Role in App | Target Tris |
| :--- | :--- | :--- | :--- | :--- |
| 1 | `M01_UNF_Table` | Hero | Unnormalized table slab with multi-value/repeating cell blocks & red anomaly highlights | < 3,000 |
| 2 | `M02_1NF_Table` | Hero | Atomic 1NF table grid with separated single-value row blocks | < 3,000 |
| 3 | `M03_2NF_Split` | Hero | Two separated table slabs (e.g., `Students` & `Enrollments`) showing partial dependency removal | < 3,500 |
| 4 | `M04_3NF_Schema` | Hero | Three normalized table slabs (`Orders`, `Customers`, `Cities`) in a 3D relational layout | < 4,000 |
| 5 | `M05_PrimaryKey` | Prop | Stylized 3D Golden Key badge used to mark Primary Key (PK) columns | < 2,000 |
| 6 | `M06_ForeignKeyLink` | Prop | Curved 3D connector pipe with directional collar linking FK to PK across tables | < 2,000 |
| 7 | `M07_AnomalyWarning` | Prop | 3D Exclamation/Alert prism floating over redundant data cells (Update/Insert/Delete anomaly) | < 1,500 |
| 8 | `M08_DependencyArrow` | Prop | Sleek 3D functional-dependency arrow (`A → B`) for partial/transitive dependency visuals | < 1,000 |
| 9 | `M09_SQLQueryCursor` | Prop | 3D magnifying-frame / scanner bracket that glides over rows during SQL `JOIN` / `SELECT` step-through | < 1,500 |
