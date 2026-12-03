"""Export only Estilingue; do not save Mapa.blend."""
import bpy,json,sys
from pathlib import Path
from mathutils import Matrix

output=Path(sys.argv[sys.argv.index('--')+1]);output.mkdir(parents=True,exist_ok=True)
scale=.27531956
collection=bpy.data.collections['Estilingue'];deps=bpy.context.evaluated_depsgraph_get()
for obj in list(bpy.context.selected_objects):obj.select_set(False)
assets=[]
for original in collection.all_objects:
    if original.type!='MESH':continue
    mesh=bpy.data.meshes.new_from_object(original.evaluated_get(deps),depsgraph=deps)
    for vertex in mesh.vertices:vertex.co=(original.matrix_world@vertex.co)*scale
    obj=bpy.data.objects.new(original.name+'_Export',mesh);bpy.context.scene.collection.objects.link(obj)
    obj.matrix_world=Matrix.Identity(4);obj.select_set(True)
    assets.append({'name':original.name,'vertices':len(mesh.vertices),'materials':[m.name for m in mesh.materials if m]})
    bpy.context.view_layer.objects.active=obj
bpy.ops.export_scene.fbx(filepath=str(output/'Slingshot.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
    bake_anim=False,mesh_smooth_type='FACE')
materials=[]
for name in {m.name for original in collection.all_objects for m in original.data.materials if m}:
    material=bpy.data.materials[name];node=next((n for n in material.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None) if material.node_tree else None
    materials.append({'name':name,'color':list(node.inputs['Base Color'].default_value if node else material.diffuse_color)})
(output/'slingshot-source.json').write_text(json.dumps({'source':bpy.data.filepath,'collection':'Estilingue','scale':scale,'assets':assets,'materials':materials},indent=2,ensure_ascii=False),encoding='utf-8')
print('SLINGSHOT_EXPORT='+json.dumps(assets,ensure_ascii=False))
