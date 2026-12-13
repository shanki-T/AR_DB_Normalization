import os
import sys

# Ensure scripts directory is on sys.path when invoked via blender --background --python
SCRIPTS_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPTS_DIR not in sys.path:
    sys.path.insert(0, SCRIPTS_DIR)

import model_01_unf_table
import model_02_1nf_table
import model_03_2nf_split
import model_04_3nf_schema
import model_05_primary_key
import model_06_foreign_key_link
import model_07_anomaly_warning
import model_08_dependency_arrow
import model_09_sql_query_cursor


def main():
    base_dir = os.path.dirname(SCRIPTS_DIR)
    blend_dir = os.path.join(base_dir, "blend")
    glb_dir = os.path.join(base_dir, "export_glb")

    builders = [
        ("M01_UNF_Table", model_01_unf_table.build_model),
        ("M02_1NF_Table", model_02_1nf_table.build_model),
        ("M03_2NF_Split", model_03_2nf_split.build_model),
        ("M04_3NF_Schema", model_04_3nf_schema.build_model),
        ("M05_PrimaryKey", model_05_primary_key.build_model),
        ("M06_ForeignKeyLink", model_06_foreign_key_link.build_model),
        ("M07_AnomalyWarning", model_07_anomaly_warning.build_model),
        ("M08_DependencyArrow", model_08_dependency_arrow.build_model),
        ("M09_SQLQueryCursor", model_09_sql_query_cursor.build_model),
    ]

    print("=== Generating 9 Mobile-Optimised AR 3D Models ===")
    total_tris = 0
    for name, fn in builders:
        tris = fn(blend_dir, glb_dir)
        total_tris += tris
    print(f"=== Done! Total triangles across all 9 models: {total_tris} ===")


if __name__ == "__main__":
    main()
