import os
from common_utils import (
    PALETTE,
    clear_scene,
    create_box,
    get_or_create_material,
    save_and_export,
)


def build_model(blend_dir: str, glb_dir: str):
    clear_scene()
    mat_scan = get_or_create_material(
        "Mat_SQLCursorPurple",
        PALETTE["purple_scan"],
        roughness=0.25,
        emission=PALETTE["purple_scan"],
        emission_strength=0.5,
    )

    # Rectangular scanner frame around a table row (width 0.28, height 0.052)
    w, h, t = 0.28, 0.052, 0.007
    create_box("M09_Cursor_Top", (w, t * 2, t), (0.0, 0.0, h / 2.0), mat_scan, bevel_width=0.0008)
    create_box("M09_Cursor_Bot", (w, t * 2, t), (0.0, 0.0, -h / 2.0), mat_scan, bevel_width=0.0008)
    create_box("M09_Cursor_Left", (t, t * 2, h + t), (-w / 2.0, 0.0, 0.0), mat_scan, bevel_width=0.0008)
    create_box("M09_Cursor_Right", (t, t * 2, h + t), (w / 2.0, 0.0, 0.0), mat_scan, bevel_width=0.0008)

    return save_and_export("M09_SQLQueryCursor", blend_dir, glb_dir)


if __name__ == "__main__":
    base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    build_model(os.path.join(base, "blend"), os.path.join(base, "export_glb"))
