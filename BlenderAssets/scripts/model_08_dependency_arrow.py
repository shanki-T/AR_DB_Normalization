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
    mat_arrow = get_or_create_material("Mat_DependencyOrange", PALETTE["orange_warn"], roughness=0.35)

    # Arrow shaft along +X
    create_box(
        "M08_Dep_Shaft",
        (0.11, 0.012, 0.012),
        (-0.015, 0.0, 0.015),
        mat_arrow,
        bevel_width=0.001,
    )

    # Arrow head cone pointing +X
    bpy.ops.mesh.primitive_cone_add(
        vertices=12,
        radius1=0.018,
        depth=0.032,
        location=(0.055, 0.0, 0.015),
        rotation=(0.0, 1.5708, 0.0),
    )
    head = bpy.context.active_object
    head.name = "M08_Dep_Head"
    head.data.materials.append(mat_arrow)

    return save_and_export("M08_DependencyArrow", blend_dir, glb_dir)


if __name__ == "__main__":
    base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    build_model(os.path.join(base, "blend"), os.path.join(base, "export_glb"))
