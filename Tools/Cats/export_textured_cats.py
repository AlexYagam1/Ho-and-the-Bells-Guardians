"""Export revision-two UVs and both equipment sets without saving Blender sources."""
import bpy
import json
import sys
from pathlib import Path

source = Path(sys.argv[sys.argv.index('--') + 1])
dest = Path(sys.argv[sys.argv.index('--') + 2])
dest.mkdir(parents=True, exist_ok=True)
reports = []
for equipment, name in [('Mochila', 'ProtaCat'), ('Agulha', 'ProtaCatNeedle')]:
    bpy.ops.wm.open_mainfile(filepath=str(source / f'ProtaCat_Com{equipment}_Texturizado.blend'))
    if bpy.context.object and bpy.context.object.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    rig = bpy.data.objects['base.001']
    if equipment == 'Mochila':
        with bpy.data.libraries.load(str(source / 'ProtaCat_ComAgulha_Texturizado.blend')) as (_, incoming):
            incoming.objects = ['Agulha']
        needle = incoming.objects[0]
        bpy.context.scene.collection.objects.link(needle)
        world = needle.matrix_world.copy()
        needle.parent = rig
        needle.matrix_world = world
        for modifier in needle.modifiers:
            if modifier.type == 'ARMATURE': modifier.object = rig
    for collection in bpy.data.collections:
        collection.hide_viewport = collection.hide_select = False
    def reveal(layer):
        layer.exclude = layer.hide_viewport = False
        for child in layer.children: reveal(child)
    reveal(bpy.context.view_layer.layer_collection)
    for obj in bpy.data.objects:
        wanted = obj == rig or (obj.type == 'MESH' and (obj.name.startswith(('G.Calda', 'Bolsa', 'AlçaBolsa')) or obj.name == 'Agulha'))
        obj.hide_set(False)
        obj.hide_viewport = obj.hide_select = False
        obj.select_set(wanted)
        if not wanted or obj.type != 'MESH': continue
        for modifier in list(obj.modifiers):
            if modifier.type == 'ARMATURE' and modifier.object is None: obj.modifiers.remove(modifier)
        # FBX UV channel order, rather than Blender's active flag, determines Unity UV0.
        for uv in list(obj.data.uv_layers):
            if uv.name != 'UVMap': obj.data.uv_layers.remove(uv)
        assert len(obj.data.uv_layers) == 1
        obj.data.materials.clear()
    bpy.context.view_layer.objects.active = rig
    rig.animation_data_create()
    for track in list(rig.animation_data.nla_tracks): rig.animation_data.nla_tracks.remove(track)
    rig.animation_data.action = None
    action_names=['01_Idle','02_Walk','03_Run','04.0_Jump','04.1_FallJump','05.0_DoubleJump','05.1_FallDoubleJump']
    for action in [bpy.data.actions[n] for n in action_names]:
        track = rig.animation_data.nla_tracks.new()
        track.name = action.name
        strip = track.strips.new(action.name, int(action.frame_range[0]), action)
        strip.action_slot = action.slots[0]
    rig.data.pose_position = 'POSE'
    bpy.ops.export_scene.fbx(filepath=str(dest / f'{name}.fbx'), use_selection=True,
        object_types={'ARMATURE', 'MESH'}, axis_forward='-Z', axis_up='Y', global_scale=1,
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', add_leaf_bones=False,
        bake_anim=True, bake_anim_use_nla_strips=True, bake_anim_use_all_actions=False,
        bake_anim_simplify_factor=0, mesh_smooth_type='FACE')
    reports.append({'equipment': equipment, 'file': f'{name}.fbx', 'bones': len(rig.data.bones),
                    'actions': action_names, 'uv0': 'UVMap'})
(dest / 'textured-source-manifest.json').write_text(json.dumps(reports, indent=2), encoding='utf-8')
# Reapply the current authored needle rig/actions after the legacy texture export.
# Run this exporter with --factory-startup --disable-autoexec to avoid Blender add-on autosaves.
import runpy
latest=source.parent/'ProtaCat_ComAgulha.blend'
if latest.exists():
    sys.argv=[__file__,'--',str(source.parent),str(dest)]
    runpy.run_path(str(Path(__file__).with_name('export_needle_animation.py')),run_name='__main__')
