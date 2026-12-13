import os
import bpy
from common_utils import (
    PALETTE,
    clear_scene,
    create_box,
    get_or_create_material,
    save_and_export,
)


def build_model(blend_dir: str, glb_dir: str):
    clear_scene()
    mat_gold = get_or_create_material(
        "Mat_GoldPK", PALETTE["gold_pk"], metallic=0.8, roughness=0.25
    )

    # Key bow (torus)
    bpy.ops.mesh.primitive_torus_add(
        major_radius=0.025,
        minor_radius=0.006,
        major_segments=16,
        minor_segments=8,
        location=(0.0, 0.0, 0.075),
        rotation=(1.5708, 0.0, 0.0),
    )
    bow = bpy.context.active_object
    bow.name = "M05_PK_Bow"
    bow.data.materials.append(mat_gold)

    # Key shaft
    create_box(
        "M05_PK_Shaft",
        (0.01, 0.008, 0.055),
        (0.0, 0.0, 0.028),
        mat_gold,
        bevel_width=0.001,
    )

    # Key teeth
    create_box(
        "M05_PK_Tooth1",
        (0.014, 0.007, 0.008),
        (0.01, 0.0, 0.008),
        mat_gold,
        bevel_width=0.0008,
    )
    create_box(
        "M05_PK_Tooth2",
        (0.01, 0.007, 0.008),
        (0.008, 0.0, 0.021),
        mat_gold,
        bevel_width=0.0008,
    )

    return save_and_export("M05_PrimaryKey", blend_dir, glb_dir)


if __name__ == "__main__":
    base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    build_model(os.path.join(base, "blend"), os.path.join(base, "export_glb"))
