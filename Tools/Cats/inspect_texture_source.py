"""Render neutral source views and report geometry without saving the source."""
import bpy
import json
import sys
from pathlib import Path
from mathutils import Vector

out = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
out.mkdir(parents=True, exist_ok=True)
if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')
for c in bpy.data.collections:
    c.hide_render = False
for o in bpy.data.objects:
    o.hide_render = o.name != 'G.Calda Fina'
    if o.type == 'ARMATURE':
        o.data.pose_position = 'REST'
cat = bpy.data.objects['G.Calda Fina']
cat.hide_set(False)
points = [cat.matrix_world @ v.co for v in cat.data.vertices]
report = {'objects': [{ 'name': o.name, 'location': list(o.location),
    'bounds': [list(v) for v in o.bound_box] if o.type == 'MESH' else None,
    'modifiers': [(m.name, getattr(m, 'object', None).name if getattr(m, 'object', None) else None) for m in o.modifiers]
    } for o in bpy.data.objects],
    'head_vertices': [list(v.co) for v in cat.data.vertices if v.co.z > 3],
    'actions': [(a.name, list(a.frame_range)) for a in bpy.data.actions]}
(out / 'source.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
center = sum(points, Vector()) / len(points)
lo = Vector([min(v[i] for v in points) for i in range(3)])
hi = Vector([max(v[i] for v in points) for i in range(3)])
center = (lo + hi) / 2
mat = bpy.data.materials.new('InspectionClay')
mat.diffuse_color = (0.55, 0.62, 0.7, 1)
cat.data.materials.clear()
cat.data.materials.append(mat)
scene = bpy.context.scene
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.light = 'STUDIO'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.show_shadows = True
scene.display.shading.show_cavity = True
scene.world.color = (0.8, 0.8, 0.8)
scene.render.resolution_x = 700
scene.render.resolution_y = 700
scene.render.resolution_percentage = 100
bpy.ops.object.camera_add()
camera = bpy.context.object
scene.camera = camera
camera.data.type = 'ORTHO'
camera.data.ortho_scale = (hi.z - lo.z) * 1.25
for name, direction in [('minus_y', (0, -1, .12)), ('plus_y', (0, 1, .12)), ('side', (1, 0, .1))]:
    camera.location = center + Vector(direction) * 12
    camera.rotation_euler = (center - camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = str(out / (name + '.png'))
    bpy.ops.render.render(write_still=True)
print('INSPECTION=' + json.dumps({'min': list(lo), 'max': list(hi)}))
