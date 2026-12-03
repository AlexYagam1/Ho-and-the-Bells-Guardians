import bpy, json, sys
from pathlib import Path

source=Path(sys.argv[sys.argv.index('--')+1])
reports=[]
for file in [source/'ProtaCat_ComAgulha.blend',source/'ProtaCats_Texturizados/ProtaCat_ComAgulha_Texturizado.blend',source/'ProtaCats_Texturizados/ProtaCat_ComMochila_Texturizado.blend']:
    bpy.ops.wm.open_mainfile(filepath=str(file))
    rigs=[o for o in bpy.data.objects if o.type=='ARMATURE']
    reports.append({'file':str(file),'rigs':[{'name':r.name,'bones':[b.name for b in r.data.bones]} for r in rigs],
        'actions':[{'name':a.name,'range':list(a.frame_range),'slots':[s.identifier for s in a.slots]} for a in bpy.data.actions],
        'needle':[{'name':o.name,'parent':o.parent.name if o.parent else None,'parentBone':o.parent_bone,'groups':[g.name for g in o.vertex_groups],'modifiers':[{'type':m.type,'rig':m.object.name if m.type=='ARMATURE' and m.object else None} for m in o.modifiers]} for o in bpy.data.objects if o.name=='Agulha']})
Path('Temp/PresentationValidation/needle-source.json').write_text(json.dumps(reports,indent=2),encoding='utf-8')
print(json.dumps(reports))
