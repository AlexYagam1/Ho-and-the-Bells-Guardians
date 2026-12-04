"""Original low-poly coliseum family, authored with Blender; metres, no source assets modified."""
import bpy, math, bmesh, json, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def mat(name,color):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(*color,1);return m
stone=mat('ArenaStone',(.34,.39,.38));trim=mat('ArenaTrim',(.56,.51,.39));sand=mat('ArenaSand',(.55,.43,.27));earth=mat('IslandEarth',(.27,.13,.075));grass=mat('IslandGrass',(.26,.43,.27));iron=mat('CageIron',(.13,.19,.22));wood=mat('BarrelWood',(.36,.16,.07));gold=mat('WarningGold',(.92,.58,.08))
def U(p):return Vector((p[0],-p[2],p[1]))
def finish(obj,name,material):
 obj.name=name;obj.data.materials.append(material);return obj

def box(name,p,size,material):
 bpy.ops.mesh.primitive_cube_add(size=1,location=U(p));o=bpy.context.object;o.scale=(size[0],size[2],size[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);return finish(o,name,material)
def cyl(name,p,r,depth,material,n=16):
 bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=depth,location=U(p));return finish(bpy.context.object,name,material)
def beam(name,a,b,width,material):
 a,b=U(a),U(b);d=b-a;bpy.ops.mesh.primitive_cylinder_add(vertices=8,radius=width,depth=d.length,location=(a+b)/2);o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return finish(o,name,material)
def sector(name,r1,r2,lo,hi,a,b,material):
 pts=[]
 for y in (lo,hi):
  for r,t in ((r1,a),(r2,a),(r2,b),(r1,b)):pts.append(U((r*math.sin(t),y,r*math.cos(t))))
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(pts,[],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]);mesh.update();o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.data.materials.append(material);return o

def export(name):
 objs=list(bpy.context.scene.objects)
 for o in objs:
  if o.type=='MESH':
   bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(o.data);bm.free()
 source=Path('Tools/Boss/Source');source.mkdir(parents=True,exist_ok=True)
 bpy.context.preferences.filepaths.save_version=0
 bpy.ops.wm.save_as_mainfile(filepath=str(source/(name+'.blend')))
 # A stable zero pivot and few material meshes keep scene import and batching predictable.
 for material in {o.active_material for o in objs if o.type=='MESH'}:
  bpy.ops.object.select_all(action='DESELECT');group=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.active_material==material]
  for o in group:o.select_set(True)
  bpy.context.view_layer.objects.active=group[0];
  if len(group)>1:bpy.ops.object.join()
 root=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(root)
 for o in list(bpy.context.scene.objects):
  if o!=root:o.parent=root
 bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE')
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)

# Island, fully closed underside; floor and walls have real thickness.
cyl('Ilha · grama', (0,-.65,0),34,1,grass,48)
bpy.ops.mesh.primitive_cone_add(vertices=48,radius1=12,radius2=34,depth=12,location=U((0,-7,0)));finish(bpy.context.object,'Ilha · terra facetada',earth)
cyl('Piso circular · areia',(0,-.5,0),25,1,sand,96)
for i in range(48):
 a=i*2*math.pi/48;b=(i+1)*2*math.pi/48;t=(a+b)/2
 gate=abs(math.sin(t)*25)<4.6
 if not gate:
  sector('Muralha %02d'%i,24.5,26.2,0,9,a,b,stone)
  sector('Cornija saliente %02d'%i,23.4,26.6,8.4,9.2,a,b,trim)
  for row in range(3):sector('Arquibancada %02d %d'%(i,row),26.2+row*1.6,27.8+row*1.6,.1+row*.85,1+row*.85,a,b,trim if row%2 else stone)
  # Recessed arch silhouette: pilasters and segmented curved lintel on the interior face.
  if i%3==1:
   tangent=Vector((math.cos(t),0,-math.sin(t)));c=Vector((24.35*math.sin(t),0,24.35*math.cos(t)))
   for s in (-1,1):
    p=c+tangent*s*.8+Vector((0,2.7,0));o=box('Pilastre du guizo',p,(.24,3.8,.35),trim);o.rotation_euler.z=-t
   for j in range(8):
    q=(j+.5)*math.pi/8;p=c+tangent*(math.cos(q)*.8)+Vector((0,4.55+math.sin(q)*.8,0));o=box('Arco de pedra',p,(.37,.3,.4),trim)
# Four load-bearing columns, full overhead beams and central canopy, no floating cage.
for i in range(4):
 a=(45+i*90)*math.pi/180;x,z=25*math.sin(a),25*math.cos(a)
 cyl('Pilar estrutural', (x,7,z),.9,14,stone,12);cyl('Capitel',(x,13.8,z),1.4,.6,trim,12)
 beam('Viga superior',(x,14,z),(-x,14,-z),.34,iron)
cyl('Coroa suspensa',(0,14,0),4.2,.45,iron,16)
for x in (-2.15,2.15):
 for z in (-2.15,2.15):
  for j in range(5):beam('Corrente',(x,13+j*.2,z),(x,13.2+j*.2,z),.055,iron)
export('Coliseum')
# Cage origin at hatch height, roof + bars leave barrel readable.
for y in (.12,2.9):
 for z in (-2.2,2.2):box('Travessa da gaiola',(0,y,z),(4.6,.18,.18),iron)
 for x in (-2.2,2.2):box('Travessa lateral',(x,y,0),(.18,.18,4.6),iron)
for x in (-2.2,2.2):
 for z in (-2.2,-1.1,0,1.1,2.2):beam('Grade da gaiola',(x,.15,z),(x,2.9,z),.065,iron)
for z in (-2.2,2.2):
 for x in (-1.1,0,1.1):beam('Grade frontal',(x,.15,z),(x,2.9,z),.065,iron)
box('Teto da gaiola',(0,3.05,0),(4.8,.2,4.8),iron);export('Cage')
box('Escotilha',(0,0,0),(4.4,.18,4.4),wood)
for x in (-1.5,1.5):box('Ferragem da escotilha',(x,-.13,0),(.12,.14,4.4),iron)
export('Hatch')
# Lever pedestal and handle exported separately for animated pivot.
cyl('Base da alavanca',(0,.18,0),1,.36,trim);cyl('Pilar da alavanca',(0,2,0),.58,3.8,stone,12);cyl('Topo da alavanca',(0,4,0),.85,.25,trim)
box('Engrenagem da alavanca',(0,1.3,-.64),(.7,.7,.25),iron);export('LeverBase')
beam('Haste',(0,0,0),(0,.65,-.1),.075,iron)
beam('Prendedor',(0,.65,-.1),(0,.85,-.1),.16,gold);export('LeverHandle')
# Fantasy barrel with bulging staves, warning diamonds and iron hoops.
verts=[];faces=[];n=16
for y,r in ((0,.95),(.2,1.12),(1.1,1.3),(2,1.12),(2.2,.95)):
 for i in range(n):a=i*2*math.pi/n;verts.append(U((math.sin(a)*r,y,math.cos(a)*r)))
for row in range(4):
 for i in range(n):j=(i+1)%n;faces.append((row*n+i,row*n+j,(row+1)*n+j,(row+1)*n+i))
faces += [tuple(reversed(range(n))),tuple(range(4*n,5*n))]
m=bpy.data.meshes.new('Barris gigantes');m.from_pydata(verts,[],faces);o=bpy.data.objects.new('Barril explosivo · madeira',m);bpy.context.collection.objects.link(o);o.data.materials.append(wood)
for y in (.24,1.1,1.96):cyl('Aro de ferro',(0,y,0),1.33 if y==1.1 else 1.16,.16,iron)
for i in range(4):
 a=i*math.pi/2;p=(math.sin(a)*1.3,1.1,math.cos(a)*1.3);o=box('Guizo de aviso',p,(.5,.5,.06),gold);o.rotation_euler=(0,math.pi/4,-a)
beam('Pavio de lã luminosa',(0,2.2,0),(.3,2.6,0),.08,gold);export('BombBarrel')
(out/'manifest.json').write_text(json.dumps({'author':'Original Blender procedural artwork for Ho & Grão','units':'metres','arenaDiameter':48,'islandDiameter':68,'assets':['Coliseum','Cage','Hatch','LeverBase','LeverHandle','BombBarrel'],'palette':'weathered warm stone, dark teal iron, earthy wood, amber runes','source':'Tools/Boss/create_coliseum.py','license':'project-original'},indent=2),encoding='utf8')
