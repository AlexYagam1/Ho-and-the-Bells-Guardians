"""Build editable textured copies; run with Blender --background --disable-autoexec."""
import bpy
import hashlib
import json
import math
import sys
from pathlib import Path
from mathutils import Vector
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from cat_texture_paint import SIZE, PALETTES, surface_samples, cat_layers, accessory_layers, paint, png

ROOT = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
SOURCE = Path(sys.argv[sys.argv.index('--') + 2]).resolve()
HERO = '--hero' in sys.argv
NAMES = {'G.Calda Fina': 'CaudaFina', 'G.Calda Grossa': 'CaudaGrossa',
         'G.Calda Grossa-Gordo': 'Gordo', 'G.Calda Reta': 'CaudaReta',
         'Bolsa': 'Mochila', 'Bolsa.001': 'MochilaGordo', 'AlçaBolsa': 'Alca',
         'AlçaBolsa.001': 'AlcaGordo', 'Agulha': 'Agulha', 'Circle': 'AgulhaReserva'}
for folder in ('Texturas', 'UVs', 'Previas'):
    (ROOT / folder).mkdir(parents=True, exist_ok=True)


def signature(obj):
    mesh = obj.data
    payload = ([tuple(v.co) for v in mesh.vertices], [list(p.vertices) for p in mesh.polygons],
               [[(g.group, g.weight) for g in v.groups] for v in mesh.vertices])
    return hashlib.sha256(repr(payload).encode()).hexdigest()


def unwrap(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.hide_set(False)
    obj.hide_viewport = False
    obj.hide_select = False
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    if obj.data.uv_layers:
        obj.data.uv_layers.active.name = 'UVMap_Original'
    uv = obj.data.uv_layers.new(name='UVMap')
    obj.data.uv_layers.active = uv
    uv.active_render = True
    # Independent islands eliminate mirror overlaps without changing any vertex or skin weight.
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.018,
                             correct_aspect=True, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')


def uv_layout(obj, slug):
    uv = obj.data.uv_layers.active.data
    lines = []
    layout = np.full((SIZE, SIZE, 3), 246, dtype=np.uint8)
    for p in obj.data.polygons:
        pts = [uv[i].uv for i in p.loop_indices]
        coords = ' '.join(f'{p.x * SIZE:.2f},{(1 - p.y) * SIZE:.2f}' for p in pts)
        lines.append(f'<polygon points="{coords}" fill="none" stroke="#233c52" stroke-width="1"/>')
        for a, b in zip(pts, pts[1:] + pts[:1]):
            start = np.array([a.x * (SIZE - 1), (1 - a.y) * (SIZE - 1)])
            end = np.array([b.x * (SIZE - 1), (1 - b.y) * (SIZE - 1)])
            n = max(2, int(abs(end - start).max()) + 1)
            samples = np.rint(np.linspace(start, end, n)).astype(int).clip(0, SIZE - 1)
            layout[samples[:, 1], samples[:, 0]] = (35, 60, 82)
    (ROOT / 'UVs' / f'{slug}.svg').write_text(
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {SIZE} {SIZE}">' + ''.join(lines) + '</svg>', encoding='utf-8')
    png(ROOT / 'UVs' / f'{slug}.png', layout)


def material(name, image_path):
    mat = bpy.data.materials.get(name)
    if mat: return mat
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.use_fake_user = True
    tex = mat.node_tree.nodes.new('ShaderNodeTexImage')
    tex.name = 'Textura cartoon — sRGB'
    tex.image = bpy.data.images.load(str(image_path), check_existing=True)
    tex.image.colorspace_settings.name = 'sRGB'
    mat.node_tree.nodes.active = tex
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Roughness'].default_value = .95
    bsdf.inputs['Specular IOR Level'].default_value = .18
    mat.node_tree.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    return mat


def set_palette(palette):
    for obj in bpy.data.objects:
        if obj.type == 'MESH' and obj.name in NAMES:
            obj.data.materials[0] = bpy.data.materials[f'Cat_{NAMES[obj.name]}_{palette}']
            obj['Paleta'] = palette
    bpy.context.scene['Paleta'] = palette


def visible(cat, equipment):
    wanted = {cat, 'Agulha'} if equipment == 'Agulha' else {cat, 'Bolsa', 'AlçaBolsa'}
    if 'Gordo' in cat and equipment != 'Agulha':
        wanted = {cat, 'Bolsa.001', 'AlçaBolsa.001'}
    for obj in bpy.data.objects:
        if obj.type == 'MESH':
            obj.hide_render = obj.name not in wanted
            obj.hide_set(obj.name not in wanted)


def camera_setup():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.studio_light = 'paint.sl'
    scene.display.shading.show_specular_highlight = False
    scene.display.shading.studiolight_rotate_z = .25
    scene.display.shading.color_type = 'TEXTURE'
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = False
    scene.display.shading.show_object_outline = True
    scene.display.shading.object_outline_color = (.035, .055, .08)
    scene.display.shading.background_type = 'WORLD'
    scene.world.color = (.82, .86, .89)
    scene.render.resolution_x = 840
    scene.render.resolution_y = 840
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    cam.name = 'Preview_Camera'
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 6.35
    scene.camera = cam
    return cam


def render(cam, name, direction=(0, -1, .06)):
    target = Vector((0, .35, 2.65))
    cam.location = target + Vector(direction).normalized() * 15
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.render.filepath = str(ROOT / 'Previas' / (name + '.png'))
    bpy.ops.render.render(write_still=True)


def process(filename, equipment):
    path = SOURCE / filename
    source_hash = hashlib.sha256(path.read_bytes()).hexdigest()
    bpy.ops.wm.open_mainfile(filepath=str(path))
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    for col in bpy.data.collections:
        col.hide_viewport = False
        col.hide_select = False
        col.hide_render = False
    for obj in bpy.data.objects:
        if obj.type == 'ARMATURE': obj.data.pose_position = 'REST'
    meshes = [o for o in bpy.data.objects if o.type == 'MESH' and o.name in NAMES]
    actions = [(a.name, list(a.frame_range)) for a in bpy.data.actions]
    reports = []
    for obj in meshes:
        slug = NAMES[obj.name]
        before = signature(obj)
        if HERO and slug != 'CaudaFina': continue
        # Matching source topology reuses exactly the same UV coordinates and textures.
        cache = ROOT / 'UVs' / f'{slug}.json'
        if cache.exists():
            if obj.data.uv_layers: obj.data.uv_layers.active.name = 'UVMap_Original'
            uv = obj.data.uv_layers.new(name='UVMap')
            obj.data.uv_layers.active = uv
            uv.active_render = True
            coords = json.loads(cache.read_text())
            assert len(coords) == len(uv.data), (slug, 'UV topology mismatch')
            for loop, co in zip(uv.data, coords): loop.uv = co
        else:
            unwrap(obj)
            cache.write_text(json.dumps([list(v.uv) for v in obj.data.uv_layers.active.data]))
        uv_layout(obj, slug)
        position, occupied, stats, whiskers = surface_samples(obj)
        samples = position[occupied]
        layers = cat_layers(samples, 'gordo' if slug == 'Gordo' else slug, whiskers[occupied]) if obj.name.startswith('G.') else accessory_layers(samples, obj)
        if obj.name.startswith('G.'): assert stats['whisker_vertices'] == 40, (obj.name, 'Whiskers not identified')
        keys = ['01_Ardosia'] if HERO else list(PALETTES)
        for palette in keys:
            image_path = ROOT / 'Texturas' / f'{slug}_{palette}_BaseColor.png'
            if not image_path.exists() or (equipment == 'Mochila' and obj.name.startswith('G.')):
                png(image_path, paint(obj, position, occupied, PALETTES[palette], layers))
            mat = material(f'Cat_{slug}_{palette}', image_path)
            if not obj.data.materials: obj.data.materials.append(mat)
        obj.data.materials.clear()
        obj.data.materials.append(bpy.data.materials[f'Cat_{slug}_01_Ardosia'])
        for face in obj.data.polygons: face.material_index = 0
        assert signature(obj) == before, (obj.name, 'geometry/weights changed')
        reports.append({'name': obj.name, 'slug': slug, 'vertices': len(obj.data.vertices),
                        'faces': len(obj.data.polygons), 'geometry_weights_preserved': True, **stats})
        print('PAINTED=' + json.dumps(reports[-1]), flush=True)
    cam = camera_setup()
    visible('G.Calda Fina', equipment)
    if HERO:
        render(cam, 'Hero_Ardosia_Front')
        render(cam, 'Hero_Ardosia_ThreeQuarter', (1, -1.8, .22))
        return
    for palette in PALETTES:
        set_palette(palette)
        for cat, slug in list(NAMES.items())[:4]:
            visible(cat, equipment)
            render(cam, f'{equipment}_{slug}_{palette}_Front')
        visible('G.Calda Fina', equipment)
        render(cam, f'{equipment}_{palette}_Side', (1, -.1, .10))
        render(cam, f'{equipment}_{palette}_Back', (-.6, 1.5, .16))
    set_palette('01_Ardosia')
    visible('G.Calda Fina', equipment)
    render(cam, f'{equipment}_Hero_ThreeQuarter', (.8, -1.8, .16))
    bpy.context.scene['Paletas disponíveis'] = ' | '.join(PALETTES)
    bpy.context.scene['Instruções'] = 'LEIA-ME.txt: materiais e troca de paleta sem duplicar rigs.'
    for image in bpy.data.images:
        if image.source == 'FILE':
            image.pack()
            image.filepath = '//Texturas/' + Path(image.filepath).name
    bpy.ops.object.select_all(action='DESELECT')
    cat = bpy.data.objects['G.Calda Fina']
    cat.select_set(True)
    bpy.context.view_layer.objects.active = cat
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                area.spaces.active.shading.color_type = 'TEXTURE'
                area.spaces.active.region_3d.view_perspective = 'CAMERA'
    panel = Path(__file__).with_name('cat_palette_panel.py')
    text = bpy.data.texts.new('Trocar_Aparencia.py')
    text.write(panel.read_text(encoding='utf-8'))
    text.use_module = False
    for obj in bpy.data.objects:
        if obj.type == 'ARMATURE': obj.data.pose_position = 'POSE'
    bpy.context.scene.frame_set(1)
    dest = ROOT / filename.replace('.blend', '_Texturizado.blend')
    bpy.ops.wm.save_as_mainfile(filepath=str(dest), relative_remap=False)
    assert hashlib.sha256(path.read_bytes()).hexdigest() == source_hash
    (ROOT / f'validacao_{equipment}.json').write_text(json.dumps(
        {'source': str(path), 'source_sha256': source_hash, 'original_unchanged': True,
         'blender': bpy.app.version_string, 'actions': actions, 'meshes': reports}, indent=2), encoding='utf-8')


process('ProtaCat_ComMochila.blend', 'Mochila')
if not HERO: process('ProtaCat_ComAgulha.blend', 'Agulha')
