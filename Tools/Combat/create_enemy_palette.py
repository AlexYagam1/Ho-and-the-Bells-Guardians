"""Paint the enemy family in the same surface/UV space as the existing cartoon cats."""
import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path('Tools/Cats').resolve()))
import cat_texture_paint as paint

paint.SIZE=1024
root=Path(sys.argv[sys.argv.index('--')+1])
output=Path('Assets/Art/Combat/Textures');output.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(root/'ProtaCats_Texturizados/ProtaCat_ComMochila_Texturizado.blend'))
palette=dict(coat='#252C38',shade='#141B25',light='#3C4554',accent='#FA3C4E',belly='#3D4654',muzzle='#788391',scarf='#682C40',dark='#0C111B',ear='#A43B4F')
manifest=[]
for objname,slug,variant in [('G.Calda Fina','CaudaFina','fina'),('G.Calda Grossa','CaudaGrossa','grossa'),('G.Calda Grossa-Gordo','Gordo','gordo'),('G.Calda Reta','CaudaReta','reta')]:
    obj=bpy.data.objects[objname];obj.data.uv_layers.active=obj.data.uv_layers['UVMap']
    position,occupied,stats,whiskers=paint.surface_samples(obj)
    points=position[occupied];layers=paint.cat_layers(points,variant,whiskers[occupied])
    x,y,z=points.T;front=paint.soft(y+.48,.1);ax=abs(x)
    layers.extend([(paint.ellipse(ax,z,.58,4.02,.18,.095)*front,'accent',1),
        (paint.ellipse(ax,z,.58,4.02,.024,.073)*front,'dark',1),
        (paint.line(ax,z,(.37,4.13),(.81,4.27),.045)*front,'dark',1)])
    pixels=paint.paint(obj,position,occupied,palette,layers)
    paint.png(output/f'{slug}_Enemy_BaseColor.png',pixels)
    manifest.append({'body':objname,'texture':slug+'_Enemy_BaseColor.png',**stats})
output.joinpath('enemy-palette-manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print('ENEMY_PALETTE='+json.dumps(manifest))
