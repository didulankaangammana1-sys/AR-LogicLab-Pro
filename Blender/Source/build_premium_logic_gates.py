"""Create the AR LogicLab Pro gate family in Blender and export Unity-ready FBX files."""

import bpy
import bmesh
import json
import math
from pathlib import Path
from mathutils import Vector


SOURCE_DIR = Path(bpy.data.filepath).resolve().parent
if not bpy.data.filepath:
    raise RuntimeError("Save the existing Blender source file before generating gate assets.")
REPO_ROOT = SOURCE_DIR.parents[1]
EXPORT_DIR = REPO_ROOT / "Blender" / "Exports"
PREVIEW_DIR = REPO_ROOT / "Screenshots"
PREVIEW_PATH = PREVIEW_DIR / "LogicGates_Premium_Preview.png"
BLEND_PATH = SOURCE_DIR / "LogicGates_Premium.blend"

SOURCE_DIR.mkdir(parents=True, exist_ok=True)
EXPORT_DIR.mkdir(parents=True, exist_ok=True)
PREVIEW_DIR.mkdir(parents=True, exist_ok=True)


def material(name, color, metallic=0.0, roughness=0.35, emission=None, strength=0.0):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1.0)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    emission_input = shader.inputs.get("Emission Color") or shader.inputs.get("Emission")
    if emission_input:
        emission_input.default_value = (*(emission or (0.0, 0.0, 0.0)), 1.0)
    if shader.inputs.get("Emission Strength"):
        shader.inputs["Emission Strength"].default_value = strength
    return mat


MAT_FRAME = material("LL_DeepFrame", (0.012, 0.032, 0.058), 0.78, 0.28)
MAT_BODY = material("LL_NavyTitanium", (0.045, 0.115, 0.19), 0.68, 0.31)
MAT_CYAN = material("LL_CyanSignal", (0.012, 0.56, 0.78), 0.36, 0.24, (0.0, 0.30, 0.55), 1.8)
MAT_OUTPUT = material("LL_OutputBlue", (0.21, 0.78, 0.98), 0.42, 0.22, (0.12, 0.48, 0.85), 1.5)
MAT_GLYPH = material("LL_EngravedGlyph", (0.72, 0.91, 0.98), 0.24, 0.34, (0.10, 0.30, 0.42), 0.25)
MAT_SOCKET = material("LL_RecessedSocket", (0.004, 0.012, 0.022), 0.32, 0.22)
MAT_STAGE = material("LL_StudioStage", (0.009, 0.020, 0.037), 0.50, 0.38)


def link_object(obj, collection, parent=None):
    for old in tuple(obj.users_collection):
        old.objects.unlink(obj)
    collection.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    return obj


def mesh_object(name, verts, faces, collection, mat, parent=None, location=(0.0, 0.0, 0.0), smooth=False):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    obj.location = location
    if parent is not None:
        obj.parent = parent
    obj.data.materials.append(mat)
    for polygon in mesh.polygons:
        polygon.use_smooth = smooth
    return obj


def extruded_polygon(name, points, depth, collection, mat, parent=None, location=(0.0, 0.0, 0.0), bevel=0.0):
    count = len(points)
    verts = [(x, y, -depth * 0.5) for x, y in points] + [(x, y, depth * 0.5) for x, y in points]
    faces = [tuple(range(count)), tuple(reversed(range(count, count * 2)))]
    for i in range(count):
        nxt = (i + 1) % count
        faces.append((i, nxt, nxt + count, i + count))
    obj = mesh_object(name, verts, faces, collection, mat, parent, location, smooth=False)
    if bevel > 0:
        bevel_mod = obj.modifiers.new("Precision radiused edges", "BEVEL")
        bevel_mod.width = bevel
        bevel_mod.segments = 3
        bevel_mod.limit_method = "ANGLE"
        bevel_mod.harden_normals = True
        normal_mod = obj.modifiers.new("Machined face normals", "WEIGHTED_NORMAL")
        normal_mod.keep_sharp = True
        normal_mod.weight = 35
    return obj


def cubic(p0, p1, p2, p3, steps=20):
    points = []
    for i in range(steps + 1):
        t = i / steps
        u = 1.0 - t
        points.append((
            u * u * u * p0[0] + 3 * u * u * t * p1[0] + 3 * u * t * t * p2[0] + t * t * t * p3[0],
            u * u * u * p0[1] + 3 * u * u * t * p1[1] + 3 * u * t * t * p2[1] + t * t * t * p3[1],
        ))
    return points


def body_outline(shape):
    if shape == "and":
        pts = [(-0.36, 0.30), (0.10, 0.30)]
        for i in range(1, 25):
            angle = math.radians(90.0 - 180.0 * i / 24.0)
            pts.append((0.10 + 0.30 * math.cos(angle), 0.30 * math.sin(angle)))
        pts.append((-0.36, -0.30))
        return pts
    if shape == "or":
        pts = cubic((-0.36, 0.30), (-0.08, 0.29), (0.24, 0.14), (0.49, 0.0), 24)
        pts += cubic((0.49, 0.0), (0.24, -0.14), (-0.08, -0.29), (-0.36, -0.30), 24)[1:]
        pts += cubic((-0.36, -0.30), (-0.24, -0.23), (-0.24, 0.23), (-0.36, 0.30), 20)[1:-1]
        return pts
    if shape == "not":
        return [(-0.34, -0.28), (-0.34, 0.28), (0.38, 0.0)]
    raise ValueError("Unknown gate shape: " + shape)


def scaled(points, factor):
    return [(x * factor, y * factor) for x, y in points]


def tube_mesh(name, points, radius, collection, mat, parent=None, sides=6):
    verts = []
    for i, point in enumerate(points):
        prev = Vector(points[max(0, i - 1)])
        nxt = Vector(points[min(len(points) - 1, i + 1)])
        tangent = (nxt - prev).normalized()
        side = Vector((-tangent.y, tangent.x, 0.0)).normalized()
        center = Vector(point)
        for j in range(sides):
            angle = math.tau * j / sides
            offset = side * (radius * math.cos(angle)) + Vector((0.0, 0.0, radius * math.sin(angle)))
            verts.append(tuple(center + offset))
    faces = []
    for i in range(len(points) - 1):
        for j in range(sides):
            a = i * sides + j
            b = i * sides + (j + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(reversed(range(sides))))
    faces.append(tuple((len(points) - 1) * sides + j for j in range(sides)))
    obj = mesh_object(name, verts, faces, collection, mat, parent, smooth=True)
    return obj


def torus_mesh(name, center, major_radius, minor_radius, collection, mat, parent=None, major_steps=16, minor_steps=6):
    verts = []
    faces = []
    cx, cy, cz = center
    for i in range(major_steps):
        theta = math.tau * i / major_steps
        for j in range(minor_steps):
            phi = math.tau * j / minor_steps
            radial = major_radius + minor_radius * math.cos(phi)
            verts.append((cx + radial * math.cos(theta), cy + radial * math.sin(theta), cz + minor_radius * math.sin(phi)))
    for i in range(major_steps):
        for j in range(minor_steps):
            a = i * minor_steps + j
            b = i * minor_steps + (j + 1) % minor_steps
            c = ((i + 1) % major_steps) * minor_steps + (j + 1) % minor_steps
            d = ((i + 1) % major_steps) * minor_steps + j
            faces.append((a, b, c, d))
    return mesh_object(name, verts, faces, collection, mat, parent, smooth=True)


def cylinder_z(name, center, radius, depth, collection, mat, parent=None, sides=20):
    cx, cy, cz = center
    verts = []
    for z in (cz - depth * 0.5, cz + depth * 0.5):
        for i in range(sides):
            angle = math.tau * i / sides
            verts.append((cx + radius * math.cos(angle), cy + radius * math.sin(angle), z))
    faces = [tuple(range(sides)), tuple(reversed(range(sides, sides * 2)))]
    for i in range(sides):
        nxt = (i + 1) % sides
        faces.append((i, nxt, nxt + sides, i + sides))
    return mesh_object(name, verts, faces, collection, mat, parent, smooth=False)


def make_text(name, content, location, size, collection, mat, parent):
    data = bpy.data.curves.new(name + "_Text", "FONT")
    data.body = content
    data.size = size
    data.align_x = "CENTER"
    data.align_y = "CENTER"
    data.extrude = 0.0012
    data.bevel_depth = 0.0007
    data.bevel_resolution = 1
    obj = bpy.data.objects.new(name, data)
    collection.objects.link(obj)
    obj.location = location
    obj.parent = parent
    obj.data.materials.append(mat)
    return obj


def create_port(name, x, y, z, is_output, collection, parent):
    signal = MAT_OUTPUT if is_output else MAT_CYAN
    cylinder_z(name + " recessed well", (x, y, z - 0.003), 0.055, 0.018, collection, MAT_SOCKET, parent, 18)
    torus_mesh(name + " illuminated socket rim", (x, y, z + 0.008), 0.054, 0.010, collection, signal, parent, 18, 6)
    torus_mesh(name + " outer machined lip", (x, y, z + 0.002), 0.070, 0.004, collection, MAT_FRAME, parent, 18, 5)
    locator = bpy.data.objects.new(name, None)
    collection.objects.link(locator)
    locator.parent = parent
    locator.location = (x, y, z)
    locator.empty_display_type = "SPHERE"
    locator.empty_display_size = 0.04
    return locator


def make_gate(spec, position):
    gate_name = spec["name"]
    shape = spec["shape"]
    inputs = spec["inputs"]
    invert = spec["invert"]
    xor = spec["xor"]
    collection = bpy.data.collections.new("Gate " + gate_name)
    bpy.context.scene.collection.children.link(collection)
    root = bpy.data.objects.new("Gate_" + gate_name, None)
    collection.objects.link(root)
    root.empty_display_type = "CUBE"
    root.empty_display_size = 0.07

    points = body_outline(shape)
    extruded_polygon(gate_name + " titanium housing", scaled(points, 1.075), 0.185, collection, MAT_FRAME, root, (0.0, 0.0, -0.018), 0.022)
    extruded_polygon(gate_name + " logic symbol body", points, 0.145, collection, MAT_BODY, root, (0.0, 0.0, 0.0), 0.020)
    front_z = 0.076
    perimeter = points + [points[0]]
    tube_mesh(gate_name + " cyan perimeter inlay", [(x, y, front_z) for x, y in perimeter], 0.0045, collection, MAT_CYAN, root, 6)

    if xor:
        extra = cubic((-0.55, -0.21), (-0.42, -0.13), (-0.42, 0.13), (-0.55, 0.21), 18)
        tube_mesh(gate_name + " exclusive input arc", [(x, y, front_z + 0.008) for x, y in extra], 0.011, collection, MAT_OUTPUT, root, 8)

    input_y = [0.155, -0.155] if inputs == 2 else [0.0]
    port_x = -0.75 if inputs == 2 else -0.70
    wire_end_x = -0.385 if shape != "not" else -0.32
    for index, y in enumerate(input_y):
        label = "A" if index == 0 else "B"
        tube_mesh(gate_name + " input lead " + label,
                  [(port_x + 0.060, y, front_z + 0.010), (wire_end_x, y, front_z + 0.010)],
                  0.012, collection, MAT_CYAN, root, 8)
        create_port("PORT_IN_" + label, port_x, y, front_z + 0.004, False, collection, root)
        make_text(gate_name + " input label " + label, label,
                  (port_x + 0.045, y + (0.060 if y >= 0 else -0.060), front_z + 0.018), 0.052, collection, MAT_GLYPH, root)

    max_x = max(x for x, _ in points)
    bubble_x = max_x + 0.095
    if invert:
        cylinder_z(gate_name + " inversion bubble core", (bubble_x, 0.0, front_z + 0.004), 0.052, 0.020, collection, MAT_SOCKET, root, 20)
        torus_mesh(gate_name + " inversion bubble", (bubble_x, 0.0, front_z + 0.016), 0.047, 0.008, collection, MAT_GLYPH, root, 20, 7)
        output_start = bubble_x + 0.056
    else:
        output_start = max_x - 0.008
    output_x = 0.84
    tube_mesh(gate_name + " output lead Y",
              [(output_start, 0.0, front_z + 0.010), (output_x - 0.064, 0.0, front_z + 0.010)],
              0.014, collection, MAT_OUTPUT, root, 8)
    create_port("PORT_OUT_Y", output_x, 0.0, front_z + 0.004, True, collection, root)
    make_text(gate_name + " output label Y", "Y", (output_x + 0.015, 0.105, front_z + 0.020), 0.055, collection, MAT_GLYPH, root)

    center_x = -0.025 if shape != "not" else -0.06
    make_text(gate_name + " engraved gate name", gate_name, (center_x, -0.025, front_z + 0.014), 0.115, collection, MAT_GLYPH, root)

    root.location = position
    mesh_count = sum(1 for obj in collection.objects if obj.type == "MESH")
    triangle_count = sum(sum(max(0, len(poly.vertices) - 2) for poly in obj.data.polygons)
                         for obj in collection.objects if obj.type == "MESH")
    return root, collection, {"name": gate_name, "inputs": inputs, "inversionBubble": invert,
                              "shape": shape, "meshObjects": mesh_count, "triangles": triangle_count}


def make_stage_and_lighting(roots):
    stage = bpy.data.collections.new("Studio preview only")
    bpy.context.scene.collection.children.link(stage)
    extruded_polygon("Preview stage (not exported)",
                     [(-4.45, -2.05), (4.45, -2.05), (4.45, 2.05), (-4.45, 2.05)],
                     0.10, stage, MAT_STAGE, None, (0.0, 0.0, -0.145), 0.045)

    world = bpy.data.worlds.get("World") or bpy.data.worlds.new("LogicLab Studio")
    bpy.context.scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.008, 0.018, 0.032, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.35

    for name, location, power, size in (
        ("Key softbox", (-3.5, 1.2, 5.5), 950.0, 4.5),
        ("Cool fill", (3.8, -0.5, 4.2), 700.0, 3.5),
        ("Cyan rim", (0.0, 3.4, 3.5), 500.0, 3.0),
    ):
        light_data = bpy.data.lights.new(name, "AREA")
        light_data.energy = power
        light_data.shape = "DISK"
        light_data.size = size
        light = bpy.data.objects.new(name, light_data)
        stage.objects.link(light)
        light.location = location
        direction = Vector((0.0, 0.0, 0.05)) - light.location
        light.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

    camera_data = bpy.data.cameras.new("LogicGate Showcase Camera")
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = 9.3
    camera = bpy.data.objects.new("LogicGate Showcase Camera", camera_data)
    stage.objects.link(camera)
    camera.location = (0.0, -1.7, 9.5)
    direction = Vector((0.0, 0.0, 0.04)) - camera.location
    camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = camera

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1600
    scene.render.resolution_y = 900
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = str(PREVIEW_PATH)
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "AgX"
    scene.camera.data.lens = 55
    scene.camera.data.dof.use_dof = False


def export_gate(root, collection, gate_name):
    old_location = root.location.copy()
    canonical_ports = ("PORT_IN_A", "PORT_IN_B", "PORT_OUT_Y")
    all_port_locators = [
        obj for obj in bpy.data.objects
        if obj.type == "EMPTY"
        and any(obj.name == port or obj.name.startswith(port + ".") for port in canonical_ports)
    ]
    original_names = [(obj, obj.name) for obj in all_port_locators]
    output = EXPORT_DIR / ("Gate_" + gate_name + ".fbx")
    try:
        for index, (obj, _) in enumerate(original_names):
            obj.name = "__LL_PORT_HOLD_" + str(index)

        exported = [root, *root.children_recursive]
        for obj in exported:
            if obj.type != "EMPTY":
                continue
            original_name = next((name for candidate, name in original_names if candidate == obj), None)
            if original_name is None:
                continue
            canonical = next(
                (port for port in canonical_ports
                 if original_name == port or original_name.startswith(port + ".")),
                None,
            )
            if canonical is not None:
                obj.name = canonical

        root.location = (0.0, 0.0, 0.0)
        bpy.ops.object.select_all(action="DESELECT")
        for obj in exported:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = root
        bpy.ops.export_scene.fbx(
            filepath=str(output),
            use_selection=True,
            object_types={"EMPTY", "MESH", "OTHER"},
            use_mesh_modifiers=True,
            global_scale=1.0,
            apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z",
            axis_up="Y",
            add_leaf_bones=False,
            bake_anim=False,
            path_mode="AUTO",
        )
    finally:
        for index, (obj, _) in enumerate(original_names):
            obj.name = "__LL_PORT_RESTORE_" + str(index)
        for obj, original_name in original_names:
            obj.name = original_name
        root.location = old_location
    return output


def measure_exported_fbx(filepath):
    """Measure the geometry Unity imports, including evaluated modifiers."""
    old_objects = set(bpy.data.objects)
    old_meshes = set(bpy.data.meshes)
    old_materials = set(bpy.data.materials)
    old_collections = set(bpy.data.collections)
    imported_objects = set()
    imported_collections = set()
    try:
        bpy.ops.import_scene.fbx(filepath=str(filepath))
        imported_objects = set(bpy.data.objects) - old_objects
        imported_collections = set(bpy.data.collections) - old_collections
        imported_meshes = [obj for obj in imported_objects if obj.type == "MESH"]
        triangles = sum(sum(max(0, len(poly.vertices) - 2) for poly in obj.data.polygons)
                        for obj in imported_meshes)
        return len(imported_meshes), triangles
    finally:
        for obj in imported_objects:
            bpy.data.objects.remove(obj, do_unlink=True)
        for collection in imported_collections:
            bpy.data.collections.remove(collection, do_unlink=True)
        for mesh in list(bpy.data.meshes):
            if mesh not in old_meshes and mesh.users == 0:
                bpy.data.meshes.remove(mesh)
        for material in list(bpy.data.materials):
            if material not in old_materials and material.users == 0:
                bpy.data.materials.remove(material)


def main():
    if not hasattr(bpy.ops.export_scene, "fbx"):
        raise RuntimeError("Blender FBX exporter is unavailable in this installation.")

    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for collection in list(bpy.data.collections):
        if collection.users == 0:
            bpy.data.collections.remove(collection)

    specs = [
        {"name": "AND", "shape": "and", "inputs": 2, "invert": False, "xor": False},
        {"name": "OR", "shape": "or", "inputs": 2, "invert": False, "xor": False},
        {"name": "NOT", "shape": "not", "inputs": 1, "invert": True, "xor": False},
        {"name": "NAND", "shape": "and", "inputs": 2, "invert": True, "xor": False},
        {"name": "NOR", "shape": "or", "inputs": 2, "invert": True, "xor": False},
        {"name": "XOR", "shape": "or", "inputs": 2, "invert": False, "xor": True},
        {"name": "XNOR", "shape": "or", "inputs": 2, "invert": True, "xor": True},
    ]
    positions = [(-3.15, 0.84, 0.035), (-1.05, 0.84, 0.035), (1.05, 0.84, 0.035),
                 (3.15, 0.84, 0.035), (-2.10, -0.84, 0.035), (0.0, -0.84, 0.035),
                 (2.10, -0.84, 0.035)]
    roots = []
    manifest = []
    for spec, position in zip(specs, positions):
        root, collection, info = make_gate(spec, position)
        roots.append((root, collection, spec["name"]))
        output = export_gate(root, collection, spec["name"])
        info["fbx"] = str(output.relative_to(REPO_ROOT)).replace("\\", "/")
        info["fbxMeshObjects"], info["fbxTriangles"] = measure_exported_fbx(output)
        manifest.append(info)

    make_stage_and_lighting([root for root, _, _ in roots])
    with (SOURCE_DIR / "LogicGates_Manifest.json").open("w", encoding="utf-8") as handle:
        json.dump({"units": "meters", "frontAxis": "+Z", "leftRightAxis": "X",
                   "inputs": "PORT_IN_A and PORT_IN_B (NOT uses PORT_IN_A only)",
                   "output": "PORT_OUT_Y", "textured": False, "gateAssets": manifest},
                  handle, indent=2)

    scene = bpy.context.scene
    scene.render.filepath = str(PREVIEW_PATH)
    bpy.ops.render.render(write_still=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH), compress=True)

    print("ARLOGICLAB_GATE_EXPORTS=" + json.dumps(manifest, separators=(",", ":")))


main()
