import os
import bpy
import bmesh
from mathutils import Vector

# Okabe-Ito inspired colour-blind-safe palette (RGBA)
PALETTE = {
    "navy_header": (0.07, 0.19, 0.36, 1.0),    # Deep blue for table headers
    "slate_base":  (0.14, 0.16, 0.20, 1.0),    # Dark base tray
    "cell_light":  (0.88, 0.91, 0.95, 1.0),    # Light neutral cell
    "cell_alt":    (0.78, 0.84, 0.91, 1.0),    # Alternate row cell
    "sky_blue":    (0.34, 0.71, 0.91, 1.0),    # Primary highlight / FK
    "orange_warn": (0.90, 0.55, 0.00, 1.0),    # Partial dependency / warning
    "vermilion":   (0.84, 0.27, 0.10, 1.0),    # Anomaly / redundant data
    "bluish_green":(0.00, 0.62, 0.45, 1.0),    # Normalized / valid
    "gold_pk":     (0.95, 0.77, 0.15, 1.0),    # Primary Key gold
    "white_text":  (0.98, 0.98, 0.98, 1.0),    # High-contrast label text
    "purple_scan": (0.65, 0.38, 0.75, 1.0),    # SQL cursor accent
}


def clear_scene():
    """Remove all objects, meshes, materials, and curves from the scene."""
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_or_create_material(
    name: str,
    rgba: tuple,
    metallic: float = 0.0,
    roughness: float = 0.45,
    emission: tuple = None,
    emission_strength: float = 0.0,
):
    """Create or retrieve a PBR material compatible with Blender 4/5 & glTF."""
    mat = bpy.data.materials.get(name)
    if mat is not None:
        return mat

    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = emission
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def add_bevel(obj, width: float = 0.002, segments: int = 1):
    """Add a subtle low-poly bevel modifier and apply it."""
    mod = obj.modifiers.new(name="Bevel", type="BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)


def create_box(
    name: str,
    size: tuple,
    location: tuple,
    material=None,
    bevel_width: float = 0.0015,
):
    """Create a box with exact (sx, sy, sz) dimensions at location."""
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel_width > 0:
        add_bevel(obj, width=bevel_width, segments=1)
    if material is not None:
        obj.data.materials.append(material)
    return obj


def create_text_3d(
    name: str,
    text: str,
    location: tuple,
    size: float = 0.016,
    depth: float = 0.002,
    material=None,
    rotation=(0.0, 0.0, 0.0),
):
    """Create 3D text and convert it to a clean low-poly mesh."""
    bpy.ops.object.text_add(location=location, rotation=rotation)
    txt_obj = bpy.context.active_object
    txt_obj.name = name
    txt_obj.data.body = text
    txt_obj.data.size = size
    txt_obj.data.extrude = depth
    txt_obj.data.align_x = "CENTER"
    txt_obj.data.align_y = "CENTER"
    txt_obj.data.resolution_u = 2  # Keep polygon count low for mobile

    bpy.context.view_layer.objects.active = txt_obj
    bpy.ops.object.convert(target="MESH")
    mesh_obj = bpy.context.active_object
    if material is not None:
        mesh_obj.data.materials.append(material)
    return mesh_obj


def create_table_grid(
    prefix: str,
    title: str,
    headers: list,
    rows_count: int,
    origin: tuple = (0.0, 0.0, 0.0),
    col_w: float = 0.08,
    row_h: float = 0.045,
    cell_d: float = 0.014,
    gap: float = 0.005,
    highlight_cells: dict = None,
):
    """
    Build a 3D database table slab standing upright or slightly tilted for AR desk viewing.
    highlight_cells: dict mapping (row_idx, col_idx) -> material_key in PALETTE
    """
    highlight_cells = highlight_cells or {}
    cols = len(headers)
    total_w = cols * col_w + (cols + 1) * gap
    total_h = (rows_count + 1) * row_h + (rows_count + 2) * gap

    mat_base = get_or_create_material("Mat_SlateBase", PALETTE["slate_base"], roughness=0.6)
    mat_hdr = get_or_create_material("Mat_NavyHeader", PALETTE["navy_header"], roughness=0.4)
    mat_cell = get_or_create_material("Mat_CellLight", PALETTE["cell_light"], roughness=0.5)
    mat_alt = get_or_create_material("Mat_CellAlt", PALETTE["cell_alt"], roughness=0.5)
    mat_txt = get_or_create_material("Mat_WhiteText", PALETTE["white_text"], roughness=0.3)

    ox, oy, oz = origin
    created = []

    # Base backing plate (pivot at bottom center oz)
    plate_z = oz + total_h / 2.0 + 0.005
    plate = create_box(
        f"{prefix}_BasePlate",
        (total_w + 0.012, cell_d, total_h + 0.014),
        (ox, oy, plate_z),
        mat_base,
        bevel_width=0.002,
    )
    created.append(plate)

    # Table title bar above header
    title_obj = create_text_3d(
        f"{prefix}_Title",
        title,
        (ox, oy - cell_d * 0.65, oz + total_h + 0.022),
        size=0.018,
        depth=0.002,
        material=mat_txt,
        rotation=(1.5708, 0.0, 0.0),
    )
    created.append(title_obj)

    start_x = ox - total_w / 2.0 + gap + col_w / 2.0
    top_z = oz + total_h - gap - row_h / 2.0 + 0.005

    # Header cells
    for c_idx, h_text in enumerate(headers):
        cx = start_x + c_idx * (col_w + gap)
        hdr_box = create_box(
            f"{prefix}_Hdr_{c_idx}",
            (col_w, cell_d * 1.15, row_h),
            (cx, oy - 0.002, top_z),
            mat_hdr,
            bevel_width=0.0015,
        )
        created.append(hdr_box)
        lbl = create_text_3d(
            f"{prefix}_HdrTxt_{c_idx}",
            h_text,
            (cx, oy - cell_d * 0.65, top_z),
            size=0.012,
            depth=0.0015,
            material=mat_txt,
            rotation=(1.5708, 0.0, 0.0),
        )
        created.append(lbl)

    # Data rows
    for r_idx in range(rows_count):
        rz = top_z - (r_idx + 1) * (row_h + gap)
        for c_idx in range(cols):
            cx = start_x + c_idx * (col_w + gap)
            key = (r_idx, c_idx)
            if key in highlight_cells:
                pal_key = highlight_cells[key]
                c_mat = get_or_create_material(f"Mat_{pal_key}", PALETTE[pal_key], roughness=0.4)
            else:
                c_mat = mat_cell if r_idx % 2 == 0 else mat_alt

            cell_box = create_box(
                f"{prefix}_Cell_r{r_idx}_c{c_idx}",
                (col_w, cell_d, row_h),
                (cx, oy - 0.001, rz),
                c_mat,
                bevel_width=0.001,
            )
            created.append(cell_box)

    return created


def count_scene_triangles() -> int:
    """Count total triangles across all mesh objects in the current scene."""
    total = 0
    depsgraph = bpy.context.evaluated_depsgraph_get()
    for obj in bpy.context.scene.objects:
        if obj.type == "MESH":
            eval_obj = obj.evaluated_get(depsgraph)
            mesh = eval_obj.to_mesh()
            mesh.calc_loop_triangles()
            total += len(mesh.loop_triangles)
            eval_obj.to_mesh_clear()
    return total


def save_and_export(model_name: str, blend_dir: str, glb_dir: str):
    """Save .blend source file and export mobile-ready .glb file."""
    os.makedirs(blend_dir, exist_ok=True)
    os.makedirs(glb_dir, exist_ok=True)

    tris = count_scene_triangles()
    blend_path = os.path.join(blend_dir, f"{model_name}.blend")
    glb_path = os.path.join(glb_dir, f"{model_name}.glb")

    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    bpy.ops.export_scene.gltf(
        filepath=glb_path,
        export_format="GLB",
        export_apply=True,
        export_materials="EXPORT",
    )

    # Also export FBX directly into Unity Assets/Models for native zero-plugin import
    unity_models_dir = os.path.normpath(
        os.path.join(os.path.dirname(os.path.dirname(blend_dir)), "AR_DB_Normalization", "Assets", "Models")
    )
    os.makedirs(unity_models_dir, exist_ok=True)
    fbx_path = os.path.join(unity_models_dir, f"{model_name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=False,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
    )
    print(f"[EXPORTED] {model_name}: {tris} triangles -> {glb_path} & {fbx_path}")
    return tris
