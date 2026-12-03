"""Bake the authored nine actions and optionally the barrel without saving Blender sources."""
import bpy,json,sys
from pathlib import Path
from mathutils import Vector

root=Path(sys.argv[sys.argv.index('--')+1])
dest=Path(sys.argv[sys.argv.index('--')+2])
dest.mkdir(parents=True,exist_ok=True)
names=['01_Idle','02_Walk','03_Run','04.0_Jump','04.1_FallJump','05.0_DoubleJump','05.1_FallDoubleJump','Hit','Die']
report=[]
needle_only='--needle-only' in sys.argv
equipment_files=[('Agulha','ProtaCatNeedle')] if needle_only else [('Mochila','ProtaCat'),('Agulha','ProtaCatNeedle')]
for equipment,filename in equipment_files:
    bpy.ops.wm.open_mainfile(filepath=str(root/f'ProtaCat_Com{equipment}.blend'))
    rig=bpy.data.objects['base.001']
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH' and (o.name.startswith(('G.Calda','Bolsa','AlçaBolsa')) or o.name=='Agulha')]
    with bpy.data.libraries.load(str(root/'ProtaCats_Texturizados'/f'ProtaCat_Com{equipment}_Texturizado.blend')) as (_,incoming):
        incoming.objects=[o.name for o in meshes]
    for mesh,reference in zip(meshes,incoming.objects):
        assert reference and len(mesh.data.vertices)==len(reference.data.vertices),mesh.name
        for old in list(mesh.data.uv_layers):mesh.data.uv_layers.remove(old)
        source=reference.data.uv_layers['UVMap'];uv=mesh.data.uv_layers.new(name='UVMap')
        assert len(source.data)==len(uv.data),mesh.name
        # Face winding can change when correcting normals. Match UV corners by vertex,
        # rather than copying loop indices from the older textured revision.
        reference_faces={tuple(sorted(p.vertices)):p for p in reference.data.polygons}
        for polygon in mesh.data.polygons:
            reference_face=reference_faces[tuple(sorted(polygon.vertices))]
            corners={reference.data.loops[i].vertex_index:source.data[i].uv.copy() for i in reference_face.loop_indices}
            for i in polygon.loop_indices:uv.data[i].uv=corners[mesh.data.loops[i].vertex_index]
        mesh.data.materials.clear()
    for collection in bpy.data.collections:collection.hide_viewport=collection.hide_select=False
    def reveal(layer):
        layer.exclude=layer.hide_viewport=False
        for child in layer.children:reveal(child)
    reveal(bpy.context.view_layer.layer_collection)
    for obj in bpy.context.scene.objects:
        obj.hide_set(False);obj.hide_viewport=obj.hide_select=False;obj.select_set(obj==rig or obj in meshes)
    bpy.context.view_layer.objects.active=rig
    rig.animation_data_create();rig.animation_data.action=None
    for old in list(rig.animation_data.nla_tracks):rig.animation_data.nla_tracks.remove(old)
    for name in names:
        alias={'Hit':'06_Hit','Die':'07_Die'}.get(name)
        action=bpy.data.actions.get(name) or (bpy.data.actions.get(alias) if alias else None)
        assert action is not None,f'Missing animation {name}'
        action.name=name
        track=rig.animation_data.nla_tracks.new();track.name=name
        strip=track.strips.new(name,int(action.frame_range[0]),action);strip.action_slot=action.slots[0]
    rig.data.pose_position='POSE'
    bpy.ops.export_scene.fbx(filepath=str(dest/f'{filename}.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},
        axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=True,bake_anim_use_all_actions=False,
        bake_anim_simplify_factor=0,mesh_smooth_type='FACE')
    report.append({'file':filename+'.fbx','source':bpy.data.filepath,'bones':len(rig.data.bones),'actions':names,'uv0':'UVMap'})

if needle_only or '--cats-only' in sys.argv:
    manifest=dest.parent/'Combat'/('needle-source-manifest.json' if needle_only else 'cats-source-manifest.json')
    manifest.write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf-8')
    print('CATS_EXPORT='+json.dumps(report,ensure_ascii=False))
    sys.exit(0)

bpy.ops.wm.open_mainfile(filepath=str(root/'Mapa.blend'))
obj=bpy.data.objects['Barril'];deps=bpy.context.evaluated_depsgraph_get()
mesh=bpy.data.meshes.new_from_object(obj.evaluated_get(deps),depsgraph=deps)
for vertex in mesh.vertices:vertex.co=obj.matrix_world@vertex.co
minimum=Vector([min(v.co[i] for v in mesh.vertices) for i in range(3)])
maximum=Vector([max(v.co[i] for v in mesh.vertices) for i in range(3)])
pivot=Vector(((minimum.x+maximum.x)/2,(minimum.y+maximum.y)/2,minimum.z))
scale=.27531956
for vertex in mesh.vertices:vertex.co=(vertex.co-pivot)*scale
barrel=bpy.data.objects.new('Barril',mesh);bpy.context.scene.collection.objects.link(barrel)
for selected in list(bpy.context.selected_objects):selected.select_set(False)
barrel.select_set(True);bpy.context.view_layer.objects.active=barrel
barrel_dir=dest.parent/'Combat';barrel_dir.mkdir(parents=True,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(barrel_dir/'Barril.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
    global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,mesh_smooth_type='FACE')
report.append({'file':'../Combat/Barril.fbx','source':'Mapa.blend/Barril','scale':scale,'size':list((maximum-minimum)*scale),
    'vertices':len(mesh.vertices),'materials':[m.name for m in mesh.materials]})
(barrel_dir/'combat-source-manifest.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf-8')
print('COMBAT_EXPORT='+json.dumps(report,ensure_ascii=False))
