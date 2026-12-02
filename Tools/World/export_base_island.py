"""Export authored map pieces without saving or changing Mapa.blend on disk."""
import bpy
import json
import os
import sys
from mathutils import Vector

output = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
only = sys.argv[sys.argv.index("--only") + 1] if "--only" in sys.argv else None
manifest_path = os.path.join(output, "source-manifest.json")
previous = None
if only and os.path.exists(manifest_path):
    with open(manifest_path, encoding="utf-8") as stream:
        previous = json.load(stream)
os.makedirs(output, exist_ok=True)
for collection in bpy.data.collections:
    collection.hide_viewport = False
for obj in bpy.context.scene.objects:
    obj.hide_set(False)
    obj.hide_viewport = False
bpy.context.view_layer.update()
depsgraph = bpy.context.evaluated_depsgraph_get()

def geometry(name):
    obj = bpy.data.objects[name]
    evaluated = obj.evaluated_get(depsgraph)
    mesh = bpy.data.meshes.new_from_object(evaluated, depsgraph=depsgraph)
    for vertex in mesh.vertices:
        vertex.co = obj.matrix_world @ vertex.co
    return mesh

reference = geometry("Gato para escala")
reference_height = max(v.co.z for v in reference.vertices) - min(v.co.z for v in reference.vertices)
scale = 1.43677223 / reference_height
if previous:
    scale = previous["scale"]
bpy.data.meshes.remove(reference)
manifest = {"source": bpy.data.filepath, "blender": bpy.app.version_string,
            "reference_height": reference_height, "target_cat_height": 1.43677223,
            "scale": scale, "assets": [], "materials": []}
if previous:
    manifest["assets"] = [a for a in previous["assets"] if a["name"] != only]
for material in bpy.data.materials:
    color = list(material.diffuse_color)
    if material.node_tree:
        principled = next((n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if principled:
            color = list(principled.inputs["Base Color"].default_value)
    manifest["materials"].append({"name": material.name, "color": color})

names = [("Ilha Inicial", "IslandGround"), ("Arvore Gigante(Ilha Inicial)", "GreatTree")]
names += [("Casa_0" + str(i), "House0" + str(i)) for i in range(1, 7)]
for source, exported in names:
    if only and exported != only:
        continue
    mesh = geometry(source)
    lower = Vector([min(v.co[i] for v in mesh.vertices) for i in range(3)])
    upper = Vector([max(v.co[i] for v in mesh.vertices) for i in range(3)])
    pivot = Vector(((lower.x + upper.x) / 2, (lower.y + upper.y) / 2, lower.z))
    if exported == "IslandGround":
        pivot.z = 0
    if exported == "GreatTree":
        base = [v.co for v in mesh.vertices if v.co.z < lower.z + 1]
        if base:
            pivot.x = (min(v.x for v in base) + max(v.x for v in base)) / 2
            pivot.y = (min(v.y for v in base) + max(v.y for v in base)) / 2
    if previous:
        old_piece = next((a for a in previous["assets"] if a["name"] == exported), None)
        if old_piece:
            pivot = Vector(old_piece["pivot"])
    for vertex in mesh.vertices:
        vertex.co = (vertex.co - pivot) * scale
    mesh.update()
    obj = bpy.data.objects.new(exported, mesh)
    bpy.context.scene.collection.objects.link(obj)
    for i, material in enumerate(mesh.materials):
        if material is None:
            mesh.materials[i] = bpy.data.materials.get("Casa02")
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=os.path.join(output, exported + ".fbx"), use_selection=True,
        object_types={"MESH"}, axis_forward="-Z", axis_up="Y", global_scale=1,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", bake_anim=False,
        mesh_smooth_type="FACE", use_mesh_modifiers=True)
    row = {"source": source, "name": exported, "pivot": list(pivot),
           "size": list((upper - lower) * scale), "vertices": len(mesh.vertices),
           "faces": len(mesh.polygons),
           "materials": [m.name if m else "Casa02" for m in mesh.materials]}
    if exported == "IslandGround":
        row["grass_centers"] = [list(p.center) for p in mesh.polygons
            if mesh.materials[p.material_index].name == "Grama" and p.normal.z > .65]
    manifest["assets"].append(row)
    bpy.data.objects.remove(obj, do_unlink=True)
with open(manifest_path, "w", encoding="utf-8") as stream:
    json.dump(manifest, stream, indent=2, ensure_ascii=False)
print("BASE_ISLAND_EXPORT=" + json.dumps({"scale": scale, "reference_height": reference_height,
      "assets": [{"name": a["name"], "size": a["size"]} for a in manifest["assets"]]}))
