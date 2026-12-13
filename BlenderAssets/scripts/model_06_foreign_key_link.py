import os
import bpy
from common_utils import (
    PALETTE,
    clear_scene,
    get_or_create_material,
    save_and_export,
)


def build_model(blend_dir: str, glb_dir: str):
    clear_scene()
    mat_fk = get_or_create_material("Mat_SkyBlueFK", PALETTE["sky_blue"], metallic=0.2, roughness=0.35)
    mat_pk = get_or_create_material("Mat_GoldCollar", PALETTE["gold_pk"], metallic=0.7, roughness=0.3)

    # Curved connector arch (Bezier curve converted to mesh)
    bpy.ops.curve.primitive_bezier_curve_add(location=(0.0, 0.0, 0.0))
    curve = bpy.context.active_object
    curve.name = "M06_FK_Arch"
    pts = curve.data.splines[0].bezier_points
    pts[0].co = (-0.12, 0.0, 0.0)
    pts[0].handle_right = (-0.06, 0.0, 0.08)
    pts[0].handle_left = (-0.15, 0.0, -0.02)
    pts[1].co = (0.12, 0.0, 0.0)
    pts[1].handle_left = (0.06, 0.0, 0.08)
    pts[1].handle_right = (0.15, 0.0, -0.02)

    curve.data.bevel_depth = 0.006
    curve.data.bevel_resolution = 3
    curve.data.resolution_u = 10
    bpy.ops.object.convert(target="MESH")
    curve.data.materials.append(mat_fk)

    # End node spheres/collars
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.012, location=(-0.12, 0.0, 0.0))
    s1 = bpy.context.active_object
    s1.name = "M06_FK_OriginNode"
    s1.data.materials.append(mat_fk)

    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.014, depth=0.026, location=(0.12, 0.0, 0.01), rotation=(3.1416, 0.0, 0.0))
    c1 = bpy.context.active_object
    c1.name = "M06_FK_TargetTip"
    c1.data.materials.append(mat_pk)

    return save_and_export("M06_ForeignKeyLink", blend_dir, glb_dir)


if __name__ == "__main__":
    base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    build_model(os.path.join(base, "blend"), os.path.join(base, "export_glb"))
