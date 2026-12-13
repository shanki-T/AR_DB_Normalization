import os
from common_utils import clear_scene, create_table_grid, save_and_export


def build_model(blend_dir: str, glb_dir: str):
    clear_scene()
    # Left table: Students (StudID PK, Name)
    create_table_grid(
        prefix="M03_Students",
        title="Students (2NF)",
        headers=["StudID*", "Name"],
        rows_count=3,
        origin=(-0.15, 0.0, 0.0),
        col_w=0.078,
        row_h=0.044,
        highlight_cells={(0, 0): "gold_pk", (1, 0): "gold_pk", (2, 0): "gold_pk"},
    )

    # Right table: Enrollments (StudID FK, CourseID PK, Grade)
    create_table_grid(
        prefix="M03_Enrollments",
        title="Enrollments (2NF)",
        headers=["StudID", "CourseID*", "Grade"],
        rows_count=3,
        origin=(0.15, 0.0, 0.0),
        col_w=0.078,
        row_h=0.044,
        highlight_cells={
            (0, 0): "sky_blue", (1, 0): "sky_blue", (2, 0): "sky_blue",
            (0, 1): "gold_pk", (1, 1): "gold_pk", (2, 1): "gold_pk",
        },
    )
    return save_and_export("M03_2NF_Split", blend_dir, glb_dir)


if __name__ == "__main__":
    base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    build_model(os.path.join(base, "blend"), os.path.join(base, "export_glb"))
