import os
from common_utils import clear_scene, create_table_grid, save_and_export


def build_model(blend_dir: str, glb_dir: str):
    clear_scene()
    headers = ["StudID*", "CourseID*", "Name", "Course"]
    # Composite PK columns highlighted in gold_pk / sky_blue
    highlights = {
        (0, 0): "gold_pk",
        (1, 0): "gold_pk",
        (2, 0): "gold_pk",
        (3, 0): "gold_pk",
        (0, 1): "sky_blue",
        (1, 1): "sky_blue",
        (2, 1): "sky_blue",
        (3, 1): "sky_blue",
    }
    create_table_grid(
        prefix="M02_1NF",
        title="1NF: Atomic Rows",
        headers=headers,
        rows_count=4,
        origin=(0.0, 0.0, 0.0),
        col_w=0.075,
        row_h=0.042,
        highlight_cells=highlights,
    )
    return save_and_export("M02_1NF_Table", blend_dir, glb_dir)


if __name__ == "__main__":
    base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    build_model(os.path.join(base, "blend"), os.path.join(base, "export_glb"))
