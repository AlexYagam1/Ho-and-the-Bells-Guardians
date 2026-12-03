"""Reopen deliveries, compare deformations with sources, and render animation evidence."""
import bpy
import hashlib
import json
import sys
from pathlib import Path
from mathutils import Vector
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from cat_texture_paint import png

ROOT = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
SOURCE = Path(sys.argv[sys.argv.index('--') + 2]).resolve()
PANEL = Path(__file__).with_name('cat_palette_panel.py')


def snapshot():
    meshes = {}
    for obj in bpy.data.objects:
        if obj.type != 'MESH': continue
        payload = ([tuple(v.co) for v in obj.data.vertices], [list(p.vertices) for p in obj.data.polygons],
                   [[(g.group, g.weight) for g in v.groups] for v in obj.data.vertices])
        meshes[obj.name] = hashlib.sha256(repr(payload).encode()).hexdigest()
    bones = {o.name: [(b.name, b.parent.name if b.parent else None, tuple(b.head_local), tuple(b.tail_local))
                     for b in o.data.bones] for o in bpy.data.objects if o.type == 'ARMATURE'}
    return {'meshes': meshes, 'bones': bones,
            'actions': [(a.name, list(a.frame_range)) for a in bpy.data.actions]}


def sample_actions(render=False, prefix=''):
    visibility = [(o, o.hide_get(), o.hide_viewport) for o in bpy.data.objects]
    for obj, _, _ in visibility:
        obj.hide_viewport = False
        obj.hide_set(False)
    rig = bpy.data.objects['base.001']
    rig.data.pose_position = 'POSE'
    rig.animation_data_create()
    for track in rig.animation_data.nla_tracks: track.mute = True
    samples = {}
    for action in bpy.data.actions:
        rig.animation_data.action = action
        if action.slots: rig.animation_data.action_slot = action.slots[0]
        for frame in sorted({int(action.frame_range[0]), int(sum(action.frame_range) / 2), int(action.frame_range[1])}):
            bpy.context.scene.frame_set(frame)
            bpy.context.view_layer.update()
            graph = bpy.context.evaluated_depsgraph_get()
            for obj in bpy.data.objects:
                if obj.type != 'MESH' or not obj.name.startswith('G.'): continue
                evaluated = obj.evaluated_get(graph)
                mesh = evaluated.to_mesh()
                samples[f'{action.name}/{frame}/{obj.name}'] = np.array(
                    [tuple(evaluated.matrix_world @ v.co) for v in mesh.vertices], dtype=np.float32)
                evaluated.to_mesh_clear()
            if render and frame == int(sum(action.frame_range) / 2):
                scene = bpy.context.scene
                scene.render.filepath = str(ROOT / 'Previas' / f'{prefix}_Anim_{action.name}.png')
                scene.render.resolution_x = scene.render.resolution_y = 640
                bpy.ops.render.render(write_still=True)
    for obj, hidden, disabled in visibility:
        obj.hide_set(hidden)
        obj.hide_viewport = disabled
    return samples


def checker_views(namespace):
    grid_y, grid_x = np.indices((2048, 2048))
    alternating = (grid_x // 64 + grid_y // 64) % 2
    colors = np.array([[43, 126, 176], [244, 245, 234]], dtype=np.uint8)
    path = ROOT / 'UVs' / 'Checker.png'
    png(path, colors[alternating])
    image = bpy.data.images.load(str(path), check_existing=True)
    mat = bpy.data.materials.new('Conferencia UV')
    mat.use_nodes = True
    node = mat.node_tree.nodes.new('ShaderNodeTexImage')
    node.image = image
    mat.node_tree.nodes.active = node
    mat.node_tree.links.new(node.outputs['Color'], mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
    for obj in bpy.data.objects:
        if obj.type == 'ARMATURE': obj.data.pose_position = 'REST'
    scene = bpy.context.scene
    scene.display.shading.light = 'FLAT'
    center = Vector((0, .35, 2.65))
    slugs = ['CaudaFina', 'CaudaGrossa', 'Gordo', 'CaudaReta']
    for model, slug in zip(namespace['MODELS'], slugs):
        scene.protacat_model = model[0]
        namespace['update_appearance'](scene, bpy.context)
        for obj in bpy.data.objects:
            if obj.type == 'MESH' and obj.data.materials: obj.data.materials[0] = mat
        for view, direction in [('Front', (0, -1, .06)), ('Back', (0, 1, .06))]:
            cam = scene.camera
            cam.location = center + Vector(direction).normalized() * 15
            cam.rotation_euler = (center - cam.location).to_track_quat('-Z', 'Y').to_euler()
            scene.render.filepath = str(ROOT / 'Previas' / f'UV_{slug}_{view}.png')
            bpy.ops.render.render(write_still=True)


reports = []
for equipment in ('Mochila', 'Agulha'):
    filename = f'ProtaCat_Com{equipment}.blend'
    source = SOURCE / filename
    source_hash = hashlib.sha256(source.read_bytes()).hexdigest()
    bpy.ops.wm.open_mainfile(filepath=str(source))
    if bpy.context.object and bpy.context.object.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    original = snapshot()
    original_samples = sample_actions()
    dest = ROOT / filename.replace('.blend', '_Texturizado.blend')
    bpy.ops.wm.open_mainfile(filepath=str(dest))
    assert snapshot() == original, 'Source geometry, bones, weights or action ranges changed'
    # Embed the optional panel, but never mark it to execute when opening an untrusted blend.
    text = bpy.data.texts.get('Trocar_Aparencia.py') or bpy.data.texts.new('Trocar_Aparencia.py')
    text.clear()
    text.write(PANEL.read_text(encoding='utf-8'))
    text.use_module = False
    (ROOT / 'Trocar_Aparencia.py').write_text(PANEL.read_text(encoding='utf-8'), encoding='utf-8')
    for obj in bpy.data.objects:
        if obj.type == 'ARMATURE': obj.data.pose_position = 'POSE'
    bpy.context.scene.frame_set(1)
    bpy.context.scene.render.resolution_x = bpy.context.scene.render.resolution_y = 840
    for image in bpy.data.images:
        if image.source == 'FILE': image.filepath = '//Texturas/' + image.name
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(dest), relative_remap=False)
    bpy.ops.wm.open_mainfile(filepath=str(dest))
    images = [i for i in bpy.data.images if i.source == 'FILE']
    assert images and all(i.packed_file and i.filepath.replace('\\', '/').startswith('//Texturas/') for i in images)
    assert all(i.size[:] == (2048, 2048) for i in images)
    assert all(i.colorspace_settings.name == 'sRGB' for i in images)
    for obj in bpy.data.objects:
        if obj.type != 'MESH': continue
        assert obj.data.uv_layers.active.name == 'UVMap'
        assert obj.data.uv_layers.get('UVMap_Original')
    namespace = {'__name__': '__main__'}
    exec(compile(bpy.data.texts['Trocar_Aparencia.py'].as_string(), 'Trocar_Aparencia.py', 'exec'), namespace)
    for palette in namespace['PALETTES']:
        bpy.context.scene.protacat_palette = palette[0]
        for model in namespace['MODELS']:
            bpy.context.scene.protacat_model = model[0]
            namespace['update_appearance'](bpy.context.scene, bpy.context)
            assert not bpy.data.objects[model[0]].hide_render
            assert bpy.data.objects[model[0]].data.materials[0].name.endswith(palette[0])
    bpy.context.scene.protacat_palette = '01_Ardosia'
    bpy.context.scene.protacat_model = 'G.Calda Fina'
    # Turn the camera slightly to expose face, tail and equipment during every action sample.
    cam = bpy.context.scene.camera
    center = Vector((0, .35, 2.65))
    cam.location = center + Vector((.8, -1.8, .16)).normalized() * 15
    cam.rotation_euler = (center - cam.location).to_track_quat('-Z', 'Y').to_euler()
    samples = sample_actions(True, equipment)
    error = max(float(np.max(np.abs(samples[k] - original_samples[k]))) for k in samples)
    assert error < 1e-5, (equipment, 'Animation deformation changed', error)
    assert hashlib.sha256(source.read_bytes()).hexdigest() == source_hash
    reports.append({'equipment': equipment, 'reopened': True, 'packed_images': len(images),
                    'relative_paths': True, 'png_size': 2048, 'color_space': 'sRGB',
                    'geometry_bones_weights_actions_preserved': True,
                    'animation_mesh_samples': len(samples), 'maximum_vertex_error': error,
                    'palette_model_combinations_checked': 20, 'original_unchanged': True})
    if equipment == 'Mochila': checker_views(namespace)
    print('VALIDATED=' + json.dumps(reports[-1]), flush=True)
(ROOT / 'validacao_final.json').write_text(json.dumps(reports, indent=2), encoding='utf-8')
