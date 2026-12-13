import os
from common_utils import (
    PALETTE,
    clear_scene,
    create_box,
    create_table_grid,
    get_or_create_material,
    save_and_export,
)


def build_model(blend_dir: str, glb_dir: str):
    clear_scene()
    headers = ["StudID", "Name", "Courses (Multi)"]
    # Highlight repeating-group cells in vermilion
    highlights = {
        (0, 2): "vermilion",
        (1, 2): "vermilion",
        (2, 2): "orange_warn",
    }
    create_table_grid(
        prefix="M01_UNF",
        title="UNF: StudentCourses",
        headers=headers,
        rows_count=3,
        origin=(0.0, 0.0, 0.0),
        col_w=0.09,
        row_h=0.048,
        highlight_cells=highlights,
    )

    # Add stacked multi-value sub-blocks protruding from the Courses column
    mat_sub = get_or_create_material("Mat_SubVal", PALETTE["orange_warn"], roughness=0.35)
    for r in range(3):
        z_base = 0.045 + (2 - r) * 0.053
        for sub_i in range(2):
            create_box(
                f"M01_UNF_MultiBlock_r{r}_{sub_i}",
                (0.036, 0.012, 0.018),
                (0.075 + sub_i * 0.04, -0.013, z_base),
                mat_sub,
                bevel_width=0.001,
            )

    return save_and_export("M01_UNF_Table", blend_dir, glb_dir)


if __name__ == "__main__":
    base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    build_model(os.path.join(base, "blend"), os.path.join(base, "export_glb"))
