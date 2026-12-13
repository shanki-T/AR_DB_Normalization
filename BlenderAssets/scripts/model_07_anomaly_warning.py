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
    mat_warn = get_or_create_material(
        "Mat_VermilionWarn",
        PALETTE["vermilion"],
        roughness=0.35,
        emission=PALETTE["vermilion"],
        emission_strength=0.3,
    )
    mat_txt = get_or_create_material("Mat_WhiteExclaim", PALETTE["white_text"], roughness=0.3)

    # Warning diamond / octahedron frame
    bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.036, depth=0.042, location=(0.0, 0.0, 0.062))
    top_cone = bpy.context.active_object
    top_cone.name = "M07_Warn_Top"
    top_cone.data.materials.append(mat_warn)

    bpy.ops.mesh.primitive_cone_add(
        vertices=4, radius1=0.036, depth=0.042, location=(0.0, 0.0, 0.02), rotation=(3.1416, 0.0, 0.0)
    )
    bot_cone = bpy.context.active_object
    bot_cone.name = "M07_Warn_Bot"
    bot_cone.data.materials.append(mat_warn)

    # Exclamation bar & dot protruding front/back
    create_box("M07_Warn_Bar", (0.008, 0.045, 0.024), (0.0, 0.0, 0.048), mat_txt, bevel_width=0.0008)
    create_box("M07_Warn_Dot", (0.008, 0.045, 0.008), (0.0, 0.0, 0.026), mat_txt, bevel_width=0.0008)

    return save_and_export("M07_AnomalyWarning", blend_dir, glb_dir)


if __name__ == "__main__":
    base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    build_model(os.path.join(base, "blend"), os.path.join(base, "export_glb"))
