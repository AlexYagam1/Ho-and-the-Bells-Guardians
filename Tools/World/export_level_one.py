"""Export authored level pieces; create low-poly bonus island/gems without saving Mapa.blend."""
import bpy,json,sys,math,bmesh
from pathlib import Path
from mathutils import Vector

output=Path(sys.argv[sys.argv.index('--')+1]);output.mkdir(parents=True,exist_ok=True)
scale=.27531956;manifest={'source':bpy.data.filepath,'scale':scale,'assets':[],'materials':{}}
for collection in bpy.data.collections:collection.hide_viewport=False;collection.hide_select=False
def reveal(layer):
    layer.exclude=False;layer.hide_viewport=False
    for child in layer.children:reveal(child)
reveal(bpy.context.view_layer.layer_collection);bpy.context.view_layer.update()
for mat in bpy.data.materials:
    node=next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None) if mat.node_tree else None
    manifest['materials'][mat.name]=list(node.inputs['Base Color'].default_value if node else mat.diffuse_color)

def export(objects,name,global_scale=1):
    for obj in list(bpy.context.selected_objects):obj.select_set(False)
    for obj in objects:obj.hide_set(False);obj.hide_viewport=False;obj.hide_select=False;obj.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(output/(name+'.fbx')),use_selection=True,object_types={'MESH','ARMATURE'},
        axis_forward='-Z',axis_up='Y',global_scale=global_scale,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',
        bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE')

def static(source,name,pivot=False,low=False):
    original=bpy.data.objects[source];deps=bpy.context.evaluated_depsgraph_get()
    mesh=bpy.data.meshes.new_from_object(original.evaluated_get(deps),depsgraph=deps)
    for v in mesh.vertices:v.co=(original.matrix_world@v.co)*scale
    minimum=Vector([min(v.co[i] for v in mesh.vertices)for i in range(3)])
    maximum=Vector([max(v.co[i] for v in mesh.vertices)for i in range(3)])
    if pivot:
        offset=Vector(((minimum.x+maximum.x)/2,(minimum.y+maximum.y)/2,minimum.z))
        for v in mesh.vertices:v.co-=offset
    obj=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(obj)
    if low:
        dec=obj.modifiers.new('LOD reduction','DECIMATE');dec.ratio=.5
    export([obj],name)
    manifest['assets'].append({'name':name,'source':source,'materials':[m.name for m in mesh.materials if m],'size':list(maximum-minimum)})
    return obj

for i in range(1,4):
    static('Stone_'+str(i),'Stone'+str(i),True)
    static('Stone_'+str(i),'Stone'+str(i)+'Low',True,True)
static('Ilha 1','IslandOne');static('Escada_Ilha1','IslandStairs')
rig=bpy.data.objects['Puzzle pull'];machine=bpy.data.objects['Maquina de puxar']
base=machine.vertex_groups['Guia']
for v in machine.data.vertices:
    if not any(w.weight>0 for w in v.groups):base.add([v.index],1,'REPLACE')
rig.animation_data_clear();rig.data.pose_position='REST'
export([rig,machine],'PullPuzzle',scale)
manifest['assets'].append({'name':'PullPuzzle','source':'Puzzle pull','materials':[m.name for m in machine.data.materials if m],'travel':13.5*scale,'movingBone':'Vertical','fixedBone':'Guia'})

def mat(name,color):
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);manifest['materials'][name]=list(m.diffuse_color);return m
grass=mat('BonusGrass',(.25,.55,.27));dirt=mat('BonusEarth',(.40,.19,.085))
def island(name,rx,ry,height,center=(0,0,0),n=20):
    vertices=[]
    for level in range(3):
        for i in range(n):
            a=2*math.pi*i/n;r=1+.055*math.sin(i*2.7)
            factor=1 if level<2 else .55;z=0 if level==0 else -.8 if level==1 else -height*.65
            vertices.append((center[0]+math.cos(a)*rx*r*factor,center[1]+math.sin(a)*ry*r*factor,center[2]+z))
    vertices.append((center[0],center[1],center[2]-height));faces=[tuple(range(n))];indices=[0]
    for level in range(2):
        for i in range(n):faces.append((level*n+i,level*n+(i+1)%n,(level+1)*n+(i+1)%n,(level+1)*n+i));indices.append(1)
    for i in range(n):faces.append((2*n+i,2*n+(i+1)%n,3*n));indices.append(1)
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(vertices,[],faces);mesh.materials.append(grass);mesh.materials.append(dirt)
    for p,index in zip(mesh.polygons,indices):p.material_index=index
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
    obj=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(obj);return obj
bonus=island('BonusIsland',11,10,12)
# A grounded rock plinth, not a second floating island balanced on its tip.
n=12;verts=[]
for z,rx,ry in [(2,3.5,3),(-.2,4,3.5)]:
    verts.extend((-2+math.cos(i*2*math.pi/n)*rx,2+math.sin(i*2*math.pi/n)*ry,z)for i in range(n))
faces=[tuple(range(n)),tuple(reversed(range(n,2*n)))];faces.extend((i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n))
mesh=bpy.data.meshes.new('BonusPlateau');mesh.from_pydata(verts,[],faces);mesh.materials.append(grass);mesh.materials.append(dirt)
for p in mesh.polygons:p.material_index=0 if p.index==0 else 1
bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
plateau=bpy.data.objects.new('BonusPlateau',mesh);bpy.context.scene.collection.objects.link(plateau)
export([bonus,plateau],'BonusIsland')
manifest['assets'].append({'name':'BonusIsland','materials':['BonusGrass','BonusEarth'],'gemLocalUnity':[-2,2,-2]})
for name,sides,color,elongation in [('Ruby',8,(.9,.035,.12),1),('Sapphire',10,(.04,.25,.95),1),('Emerald',6,(.03,.82,.35),1.3)]:
    verts=[(0,0,.7*elongation)]
    for z,r in [(.32,.40),(.05,.34)]:
        verts.extend((math.cos(i*2*math.pi/sides)*r,math.sin(i*2*math.pi/sides)*r,z*elongation)for i in range(sides))
    verts.append((0,0,-.45*elongation));faces=[]
    for i in range(sides):
        j=(i+1)%sides;faces.extend([(0,1+i,1+j),(1+i,1+sides+i,1+sides+j,1+j),(1+sides+i,2*sides+1,1+sides+j)])
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces)
    for k in range(3):mesh.materials.append(mat('Gem'+name+str(k),tuple(min(1,c*(.78+k*.15))for c in color)))
    for p in mesh.polygons:p.material_index=p.index%3
    obj=bpy.data.objects.new('Gem'+name,mesh);bpy.context.scene.collection.objects.link(obj);export([obj],'Gem'+name)
    manifest['assets'].append({'name':'Gem'+name,'materials':[m.name for m in mesh.materials]})
(output/'level-one-source.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf-8')
print('LEVEL_ONE_EXPORT='+str(len(manifest['assets'])))
