from pathlib import Path
import json
import math

import bpy
from mathutils import Vector


ROOT_DIR = Path(__file__).resolve().parents[2]
SOURCE_DIR = ROOT_DIR / "Blender" / "Source"
EXPORT_DIR = ROOT_DIR / "Blender" / "Exports"
SCREENSHOT_DIR = ROOT_DIR / "Screenshots"
BLEND_PATH = SOURCE_DIR / "LogicLab_Components.blend"
PREVIEW_PATH = SCREENSHOT_DIR / "Phase4_Components_Preview.png"
MANIFEST_PATH = SOURCE_DIR / "LogicLab_Components_Manifest.json"


def material(name, hex_color, metallic, roughness, emission=None, strength=0.0):
    color = tuple(int(hex_color[i:i + 2], 16) / 255.0 for i in (1, 3, 5)) + (1.0,)
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = color
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = color
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    if emission:
        glow = tuple(int(emission[i:i + 2], 16) / 255.0 for i in (1, 3, 5)) + (1.0,)
        shader.inputs["Emission Color"].default_value = glow
        shader.inputs["Emission Strength"].default_value = strength
    return mat


def put_in_collection(obj, collection, parent=None):
    for old in tuple(obj.users_collection):
        old.objects.unlink(obj)
    collection.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    return obj


def apply_bevel(obj, width, segments=1):
    if not width:
        return
    bevel = obj.modifiers.new("Machined edge", "BEVEL")
    bevel.width = width
    bevel.segments = segments
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    obj.select_set(False)
    for poly in obj.data.polygons:
        poly.use_smooth = False


def box(name, dimensions, location, collection, mat, parent, bevel=0.015):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.location = location
    if mat:
        obj.data.materials.append(mat)
    apply_bevel(obj, bevel)
    return put_in_collection(obj, collection, parent)


def cylinder(name, location, radius, depth, collection, mat, parent, vertices=16, bevel=0.002):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=(0, 0, 0))
    obj = bpy.context.object
    obj.name = name
    obj.location = location
    if mat:
        obj.data.materials.append(mat)
    apply_bevel(obj, bevel, 2)
    return put_in_collection(obj, collection, parent)


def sphere(name, location, scale, collection, mat, parent, segments=16, rings=8):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1.0, location=(0, 0, 0))
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    obj.location = location
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if mat:
        obj.data.materials.append(mat)
    for poly in obj.data.polygons:
        poly.use_smooth = True
    return put_in_collection(obj, collection, parent)


def extruded_polygon(name, points, depth, location, collection, mat, parent, bevel=0.008):
    count = len(points)
    vertices = [(x, y, 0.0) for x, y in points] + [(x, y, depth) for x, y in points]
    faces = [tuple(reversed(range(count))), tuple(range(count, count * 2))]
    for index in range(count):
        nxt = (index + 1) % count
        faces.append((index, nxt, nxt + count, index + count))
    mesh = bpy.data.meshes.new(name + " Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(mat)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    collection.objects.link(obj)
    if parent:
        obj.parent = parent
    apply_bevel(obj, bevel, 2)
    return obj


def tube(name, points, radius, collection, mat, parent, sides=8):
    pts = [Vector(p) for p in points]
    vertices, faces = [], []
    for index, point in enumerate(pts):
        tangent = (pts[min(index + 1, len(pts) - 1)] - pts[max(index - 1, 0)]).normalized()
        reference = Vector((0, 0, 1)) if abs(tangent.z) < 0.86 else Vector((0, 1, 0))
        axis_x = tangent.cross(reference).normalized()
        axis_y = tangent.cross(axis_x).normalized()
        for side in range(sides):
            angle = 2.0 * math.pi * side / sides
            vertex = point + radius * (math.cos(angle) * axis_x + math.sin(angle) * axis_y)
            vertices.append(tuple(vertex))
    for ring in range(len(pts) - 1):
        for side in range(sides):
            a = ring * sides + side
            b = ring * sides + (side + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(reversed(range(sides))))
    faces.append(tuple((len(pts) - 1) * sides + side for side in range(sides)))
    mesh = bpy.data.meshes.new(name + " Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(mat)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    if parent:
        obj.parent = parent
    for poly in mesh.polygons:
        poly.use_smooth = True
    return obj


def board_trace(name, points, radius, collection, mat, parent):
    """Build each orthogonal board trace segment as its own clean prism.

    Sweeping one ring mesh through a right-angle path twists its corner faces;
    Unity's FBX importer rejects those self-intersecting polygons. Separate
    overlapping rectangular prisms keep each segment manifold and lightweight.
    """
    for index in range(len(points) - 1):
        start = Vector(points[index])
        end = Vector(points[index + 1])
        delta = end - start
        if abs(delta.x) >= abs(delta.y):
            dimensions = (abs(delta.x) + radius * 2.0, radius * 2.0, radius * 2.0)
        else:
            dimensions = (radius * 2.0, abs(delta.y) + radius * 2.0, radius * 2.0)
        box(f"{name} segment {index + 1}", dimensions, tuple((start + end) * 0.5),
            collection, mat, parent, bevel=0.0)


def torus(name, center, major, minor, collection, mat, parent, major_steps=16, minor_steps=5):
    vertices, faces = [], []
    for i in range(major_steps):
        u = 2.0 * math.pi * i / major_steps
        for j in range(minor_steps):
            v = 2.0 * math.pi * j / minor_steps
            vertices.append((center[0] + (major + minor * math.cos(v)) * math.cos(u),
                             center[1] + (major + minor * math.cos(v)) * math.sin(u),
                             center[2] + minor * math.sin(v)))
    for i in range(major_steps):
        for j in range(minor_steps):
            a = i * minor_steps + j
            b = i * minor_steps + (j + 1) % minor_steps
            c = ((i + 1) % major_steps) * minor_steps + (j + 1) % minor_steps
            d = ((i + 1) % major_steps) * minor_steps + j
            faces.append((a, b, c, d))
    mesh = bpy.data.meshes.new(name + " Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(mat)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    if parent:
        obj.parent = parent
    for poly in mesh.polygons:
        poly.use_smooth = True
    return obj


def cylinder_between(name, start, end, radius_a, radius_b, collection, mat, parent, sides=12):
    a, b = Vector(start), Vector(end)
    axis = (b - a).normalized()
    ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((0, 1, 0))
    u = axis.cross(ref).normalized()
    v = axis.cross(u).normalized()
    verts, faces = [], []
    for point, radius in ((a, radius_a), (b, radius_b)):
        for i in range(sides):
            angle = 2 * math.pi * i / sides
            verts.append(tuple(point + radius * (math.cos(angle) * u + math.sin(angle) * v)))
    faces.extend([tuple(reversed(range(sides))), tuple(range(sides, sides * 2))])
    for i in range(sides):
        nxt = (i + 1) % sides
        faces.append((i, nxt, nxt + sides, i + sides))
    mesh = bpy.data.meshes.new(name + " Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(mat)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    if parent:
        obj.parent = parent
    return obj


def text_mesh(name, content, location, size, collection, mat, parent, align="CENTER"):
    curve = bpy.data.curves.new(name + " Text", "FONT")
    curve.body = content
    curve.size = size
    curve.align_x = align
    curve.align_y = "CENTER"
    curve.resolution_u = 2
    curve.render_resolution_u = 2
    curve.extrude = 0.001
    obj = bpy.data.objects.new(name, curve)
    collection.objects.link(obj)
    obj.location = location
    obj.data.materials.append(mat)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.object
    obj.name = name
    obj.select_set(False)
    if parent:
        obj.parent = parent
    return obj


def locator(name, location, collection, parent, size=0.04):
    obj = bpy.data.objects.new(name, None)
    collection.objects.link(obj)
    obj.parent = parent
    obj.location = location
    obj.empty_display_type = "SPHERE"
    obj.empty_display_size = size
    return obj


def cubic(p0, p1, p2, p3, steps=16):
    result = []
    for index in range(steps + 1):
        t = index / steps
        s = 1.0 - t
        result.append((s**3*p0[0] + 3*s*s*t*p1[0] + 3*s*t*t*p2[0] + t**3*p3[0],
                       s**3*p0[1] + 3*s*s*t*p1[1] + 3*s*t*t*p2[1] + t**3*p3[1]))
    return result


def and_outline(width=0.7, height=0.6):
    radius = height / 2
    points = [(-width / 2, -radius), (0, -radius)]
    for step in range(13):
        angle = -math.pi / 2 + math.pi * step / 12
        points.append((radius * math.cos(angle), radius * math.sin(angle)))
    points.append((-width / 2, radius))
    return points


def or_outline(width=0.72, height=0.62):
    sx, sy = width / 1.04, height / 0.84
    parts = [
        cubic((-0.52, 0.42), (0.02, 0.38), (0.36, 0.12), (0.52, 0.0), 10),
        cubic((0.52, 0.0), (0.36, -0.12), (0.02, -0.38), (-0.52, -0.42), 10),
        cubic((-0.52, -0.42), (-0.36, -0.24), (-0.36, 0.24), (-0.52, 0.42), 8),
    ]
    points = [point for part in parts for point in part[:-1]]
    return [(x * sx, y * sy) for x, y in points]


def port_detail(collection, root, name, position, rim_mat, hole_mat, outer_radius=0.052):
    x, y, z = position
    cylinder(name + " recessed well", (x, y, z - 0.004), outer_radius * 0.72, 0.018,
             collection, hole_mat, root, 12, 0)
    torus(name + " illuminated rim", (x, y, z + 0.004), outer_radius * 0.78, 0.008,
          collection, rim_mat, root, 12, 4)
    cylinder(name + " contact", (x, y, z + 0.006), outer_radius * 0.22, 0.012,
             collection, rim_mat, root, 8, 0)
    locator(name, position, collection, root)


def new_asset(name):
    collection = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
    root = bpy.data.objects.new(name, None)
    collection.objects.link(root)
    root.empty_display_type = "CUBE"
    root.empty_display_size = 0.075
    return collection, root


def make_board(m):
    c, r = new_asset("Circuit Board")
    outline = [(-1.38, -0.83), (-1.22, -0.96), (1.22, -0.96), (1.38, -0.83),
               (1.38, 0.83), (1.22, 0.96), (-1.22, 0.96), (-1.38, 0.83)]
    extruded_polygon("CircuitBoard machined chassis", outline, 0.12, (0, 0, -0.06), c, m["frame"], r, 0.018)
    inner = [(-1.29, -0.76), (-1.15, -0.86), (1.15, -0.86), (1.29, -0.76),
             (1.29, 0.76), (1.15, 0.86), (-1.15, 0.86), (-1.29, 0.76)]
    extruded_polygon("CircuitBoard navy inlay", inner, 0.012, (0, 0, 0.061), c, m["body"], r, 0.012)
    tube("CircuitBoard cyan perimeter", [(x, y, 0.079) for x, y in outline + [outline[0]]], 0.009, c, m["cyan"], r, 8)
    for x in (-1.17, 1.17):
        for y in (-0.76, 0.76):
            cylinder("CircuitBoard fastener", (x, y, 0.082), 0.045, 0.018, c, m["frame"], r, 16, 0.003)
            torus("CircuitBoard fastener rim", (x, y, 0.093), 0.026, 0.003, c, m["glyph"], r, 16, 5)
    anchors = []
    anchor_positions = []
    for x in (-0.94, -0.32, 0.32, 0.94):
        anchor_positions.extend([(x, 0.70, 0.089), (x, -0.70, 0.089)])
    for y in (-0.22, 0.22):
        anchor_positions.extend([(-1.16, y, 0.089), (1.16, y, 0.089)])
    for index, position in enumerate(anchor_positions, 1):
        name = f"SOCKET_{index:02d}"
        port_detail(c, r, name, position, m["cyan"], m["socket"], 0.046)
        anchors.append(name)
    for index, (x, y, _) in enumerate(anchor_positions, 1):
        target_x = 0.0 if abs(x) > 1 else x
        target_y = 0.0 if abs(y) > 0.5 else y * 0.55
        board_trace(f"CircuitBoard trace {index:02d}",
                    [(x, y, 0.081), (target_x, y, 0.081), (target_x, target_y, 0.081)],
                    0.0045, c, m["cyan"], r)
    text_mesh("CircuitBoard title", "LOGICLAB  /  12-PORT SIGNAL BUS", (0, -0.83, 0.079), 0.048, c, m["glyph"], r)
    return c, r, {"name": "CircuitBoard", "inputs": [], "outputs": [], "socketAnchors": anchors}


def make_switch(m):
    c, r = new_asset("InputSwitch")
    box("InputSwitch titanium housing", (0.42, 0.34, 0.12), (0, 0, 0.065), c, m["frame"], r, 0.035)
    box("InputSwitch navy top panel", (0.37, 0.29, 0.025), (0, 0, 0.137), c, m["body"], r, 0.025)
    cylinder("InputSwitch pivot", (0, 0.03, 0.17), 0.075, 0.055, c, m["frame"], r, 12, 0.003)
    cylinder_between("InputSwitch toggle stem", (-0.005, 0.03, 0.19), (0.075, 0.05, 0.40), 0.035, 0.028, c, m["glyph"], r, 14)
    sphere("InputSwitch cyan toggle cap", (0.075, 0.05, 0.40), (0.060, 0.060, 0.045), c, m["cyan"], r, 16, 8)
    torus("InputSwitch status ring", (0, -0.085, 0.158), 0.037, 0.006, c, m["cyan"], r, 14, 4)
    text_mesh("InputSwitch label", "INPUT  A", (0, -0.12, 0.158), 0.050, c, m["glyph"], r)
    port_detail(c, r, "PORT_OUT_A", (0.27, 0, 0.142), m["output"], m["socket"], 0.047)
    return c, r, {"name": "InputSwitch", "inputs": [], "outputs": ["PORT_OUT_A"]}


def make_led(m):
    c, r = new_asset("OutputLED")
    box("OutputLED titanium base", (0.30, 0.30, 0.09), (0, 0, 0.047), c, m["frame"], r, 0.035)
    cylinder("OutputLED machined bezel", (0, 0, 0.12), 0.108, 0.045, c, m["body"], r, 16, 0.003)
    torus("OutputLED cyan bezel ring", (0, 0, 0.145), 0.083, 0.009, c, m["cyan"], r, 16, 5)
    sphere("OutputLED emissive lens", (0, 0, 0.166), (0.071, 0.071, 0.048), c, m["output"], r, 16, 8)
    text_mesh("OutputLED label", "OUTPUT", (0, -0.108, 0.096), 0.036, c, m["glyph"], r)
    port_detail(c, r, "PORT_IN_LED", (-0.21, 0, 0.052), m["cyan"], m["socket"], 0.043)
    return c, r, {"name": "OutputLED", "inputs": ["PORT_IN_LED"], "outputs": []}


def make_socket(m):
    c, r = new_asset("ConnectionSocket")
    box("ConnectionSocket housing", (0.44, 0.34, 0.12), (0, 0, 0.06), c, m["frame"], r, 0.03)
    box("ConnectionSocket face plate", (0.39, 0.29, 0.025), (0, 0, 0.132), c, m["body"], r, 0.022)
    cylinder("ConnectionSocket recessed well", (0, 0, 0.149), 0.095, 0.022, c, m["socket"], r, 12, 0)
    torus("ConnectionSocket machined lip", (0, 0, 0.164), 0.092, 0.010, c, m["glyph"], r, 16, 5)
    torus("ConnectionSocket signal ring", (0, 0, 0.17), 0.067, 0.008, c, m["cyan"], r, 16, 5)
    text_mesh("ConnectionSocket label", "LINK", (0, -0.108, 0.151), 0.040, c, m["glyph"], r)
    port_detail(c, r, "PORT_IN", (-0.27, 0, 0.07), m["cyan"], m["socket"], 0.043)
    port_detail(c, r, "PORT_OUT", (0.27, 0, 0.07), m["output"], m["socket"], 0.043)
    return c, r, {"name": "ConnectionSocket", "inputs": ["PORT_IN"], "outputs": ["PORT_OUT"]}


def make_gate_panel(name, shape, x, y, width, height, c, r, m, label):
    outline = and_outline(width, height) if shape == "and" else or_outline(width, height)
    extruded_polygon(name + " symbol body", outline, 0.065, (x, y, 0.155), c, m["body"], r, 0.006)
    perimeter = outline + [outline[0]]
    tube(name + " cyan symbol rim", [(px + x, py + y, 0.222) for px, py in perimeter], 0.004, c, m["cyan"], r, 6)
    text_mesh(name + " glyph label", label, (x, y, 0.225), 0.052, c, m["glyph"], r)


def make_half_adder(m):
    c, r = new_asset("HalfAdder")
    box("HalfAdder titanium chassis", (1.76, 0.86, 0.13), (0, 0, 0.07), c, m["frame"], r, 0.045)
    box("HalfAdder navy face", (1.68, 0.78, 0.024), (0, 0, 0.148), c, m["body"], r, 0.033)
    tube("HalfAdder cyan perimeter", [(-0.81,-0.34,0.167),(0.81,-0.34,0.167),(0.81,0.34,0.167),(-0.81,0.34,0.167),(-0.81,-0.34,0.167)], 0.005, c, m["cyan"], r, 6)
    for y, label in ((0.16, "A"), (-0.16, "B")):
        port_detail(c, r, "PORT_IN_" + label, (-0.93, y, 0.16), m["cyan"], m["socket"], 0.044)
        text_mesh("HalfAdder input " + label + " label", label, (-1.18, y, 0.225), 0.038, c, m["glyph"], r)
        branch_y = 0.29 if label == "A" else -0.29
        tube("HalfAdder input " + label + " to XOR", [(-0.88, y, 0.225), (-0.50, y, 0.225)], 0.008, c, m["cyan"], r, 6)
        tube("HalfAdder input " + label + " to AND",
             [(-0.88, y, 0.178), (-0.66, y, 0.178), (-0.66, branch_y, 0.178),
              (0.15, branch_y, 0.178), (0.15, y, 0.178)], 0.006, c, m["cyan"], r, 6)
    make_gate_panel("HalfAdder XOR", "or", -0.18, 0.0, 0.60, 0.48, c, r, m, "XOR")
    make_gate_panel("HalfAdder AND", "and", 0.48, 0.0, 0.60, 0.48, c, r, m, "AND")
    extra = cubic((-0.53, -0.18), (-0.45, -0.11), (-0.45, 0.11), (-0.53, 0.18), 10)
    tube("HalfAdder XOR exclusive arc", [(x, y, 0.23) for x, y in extra], 0.008, c, m["output"], r, 6)
    for y, output, start_x in ((0.16, "SUM", 0.12), (-0.16, "CARRY", 0.78)):
        if output == "SUM":
            path = [(start_x, y, 0.225), (0.15, 0.31, 0.225), (0.90, 0.31, 0.225), (0.90, y, 0.225)]
        else:
            path = [(start_x, y, 0.225), (0.90, y, 0.225)]
        tube("HalfAdder output " + output, path, 0.010, c, m["output"], r, 6)
        port_detail(c, r, "PORT_OUT_" + output, (0.96, y, 0.16), m["output"], m["socket"], 0.044)
        text_mesh("HalfAdder " + output + " label", output, (1.20, y, 0.225), 0.032, c, m["glyph"], r)
    return c, r, {"name": "HalfAdder", "inputs": ["PORT_IN_A", "PORT_IN_B"],
                  "outputs": ["PORT_OUT_SUM", "PORT_OUT_CARRY"]}


def export_asset(root, name):
    output = EXPORT_DIR / (name + ".fbx")
    old_location = root.location.copy()
    try:
        root.location = (0.0, 0.0, 0.0)
        exported = [root, *root.children_recursive]
        bpy.ops.object.select_all(action="DESELECT")
        for obj in exported:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = root
        bpy.ops.export_scene.fbx(filepath=str(output), use_selection=True,
                                 object_types={"EMPTY", "MESH", "OTHER"}, use_mesh_modifiers=True,
                                 global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                                 axis_forward="-Z", axis_up="Y", add_leaf_bones=False, bake_anim=False,
                                 path_mode="AUTO")
    finally:
        for obj in bpy.context.selected_objects:
            obj.select_set(False)
        root.location = old_location
    return output


def setup_preview(roots, m):
    c = bpy.data.collections.new("Studio preview only")
    bpy.context.scene.collection.children.link(c)
    box("Preview tabletop", (3.1, 2.2, 0.09), (0, 0, -0.115), c, m["stage"], None, 0.05)
    world = bpy.context.scene.world
    if world is None:
        world = bpy.data.worlds.new("LogicLab Studio")
        bpy.context.scene.world = world
    world.color = (0.006, 0.014, 0.026)
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.006, 0.014, 0.026, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.28
    for name, pos, energy, size in (("Key softbox", (-2.8,-2.2,4.5), 430, 3.4),
                                    ("Cool fill", (2.6,-0.1,3.4), 290, 3.0),
                                    ("Cyan rim", (0.0,2.7,3.0), 220, 2.8)):
        data = bpy.data.lights.new(name, "AREA")
        data.energy, data.shape, data.size = energy, "DISK", size
        light = bpy.data.objects.new(name, data)
        c.objects.link(light)
        light.location = pos
        light.rotation_euler = (Vector((0,0,0.02)) - light.location).to_track_quat("-Z", "Y").to_euler()
    camera_data = bpy.data.cameras.new("Phase4 Components Camera")
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = 4.15
    camera = bpy.data.objects.new("Phase4 Components Camera", camera_data)
    c.objects.link(camera)
    camera.location = (2.7, -3.5, 4.4)
    camera.rotation_euler = (Vector((0,0,0.0)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    scene = bpy.context.scene
    scene.camera = camera
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 1600, 1000
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = str(PREVIEW_PATH)
    scene.view_settings.view_transform = "AgX"
    scene.render.film_transparent = False


def main():
    if not hasattr(bpy.ops.export_scene, "fbx"):
        raise RuntimeError("Blender FBX exporter is unavailable.")
    SOURCE_DIR.mkdir(parents=True, exist_ok=True)
    EXPORT_DIR.mkdir(parents=True, exist_ok=True)
    SCREENSHOT_DIR.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    m = {
        "frame": material("LL_DeepFrame", "#071827", 0.78, 0.27),
        "body": material("LL_NavyTitanium", "#163A5A", 0.68, 0.30),
        "cyan": material("LL_CyanSignal", "#12D9FF", 0.36, 0.25, "#00BCEB", 0.9),
        "output": material("LL_OutputBlue", "#72EEFF", 0.42, 0.22, "#1CAEFF", 1.0),
        "glyph": material("LL_EngravedGlyph", "#C4E5F2", 0.24, 0.30, "#4CB3D5", 0.3),
        "socket": material("LL_RecessedSocket", "#030B13", 0.32, 0.4),
        "stage": material("LL_StudioStage", "#0A1420", 0.5, 0.38),
    }
    assets = [make_board(m), make_switch(m), make_led(m), make_socket(m), make_half_adder(m)]
    manifest = {"units": "meters", "frontAxis": "+Z", "unityAxisForward": "-Z", "unityAxisUp": "Y",
                "fbxScale": 1.0, "textured": False, "assets": []}
    for collection, root, info in assets:
        output = export_asset(root, info["name"])
        mesh_objects = [obj for obj in collection.objects if obj.type == "MESH"]
        triangles = sum(sum(max(0, len(poly.vertices) - 2) for poly in obj.data.polygons) for obj in mesh_objects)
        info["meshObjects"] = len(mesh_objects)
        info["triangles"] = triangles
        info["fbx"] = output.relative_to(ROOT_DIR).as_posix()
        manifest["assets"].append(info)
    roots = {root.name: root for _, root, _ in assets}
    roots["InputSwitch"].location = (-0.72, -0.49, 0.12)
    roots["OutputLED"].location = (0.0, -0.49, 0.12)
    roots["ConnectionSocket"].location = (0.72, -0.49, 0.12)
    roots["HalfAdder"].location = (0.0, 0.30, 0.12)
    setup_preview(roots, m)
    with MANIFEST_PATH.open("w", encoding="utf-8") as handle:
        json.dump(manifest, handle, indent=2)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))
    bpy.ops.render.render(write_still=True)
    print("PHASE4_COMPONENT_MANIFEST=" + json.dumps(manifest, ensure_ascii=False))


if __name__ == "__main__":
    main()
