"""Optional Blender panel: run this text once to expose model and palette selectors."""
import bpy

PALETTES = [('01_Ardosia', 'Cinza azul-ardósia', ''), ('02_Petroleo', 'Cinza azul profundo', ''),
            ('03_Laranja', 'Laranja', ''), ('04_Branco', 'Branco', ''), ('05_Alien', 'Verde alien', '')]
MODELS = [('G.Calda Fina', 'Cauda fina', ''), ('G.Calda Grossa', 'Cauda grossa', ''),
          ('G.Calda Grossa-Gordo', 'Gordinho', ''), ('G.Calda Reta', 'Cauda reta', '')]
SLUGS = {'G.Calda Fina': 'CaudaFina', 'G.Calda Grossa': 'CaudaGrossa',
         'G.Calda Grossa-Gordo': 'Gordo', 'G.Calda Reta': 'CaudaReta',
         'Bolsa': 'Mochila', 'Bolsa.001': 'MochilaGordo', 'AlçaBolsa': 'Alca',
         'AlçaBolsa.001': 'AlcaGordo', 'Agulha': 'Agulha', 'Circle': 'AgulhaReserva'}


def update_appearance(scene, context):
    for obj in scene.objects:
        slug = SLUGS.get(obj.name)
        if obj.type != 'MESH' or not slug:
            continue
        mat = bpy.data.materials.get(f'Cat_{slug}_{scene.protacat_palette}')
        if mat:
            obj.data.materials[0] = mat
            obj['Paleta'] = scene.protacat_palette
    wanted = {scene.protacat_model}
    if bpy.data.objects.get('Agulha'):
        wanted.add('Agulha')
    else:
        suffix = '.001' if scene.protacat_model == 'G.Calda Grossa-Gordo' else ''
        wanted.update({'Bolsa' + suffix, 'AlçaBolsa' + suffix})
    for obj in scene.objects:
        if obj.type == 'MESH' and obj.name in SLUGS:
            obj.hide_render = obj.name not in wanted
            obj.hide_set(obj.name not in wanted)
    scene['Paleta'] = scene.protacat_palette


class PROTACAT_PT_appearance(bpy.types.Panel):
    bl_label = 'ProtaCats — aparência'
    bl_idname = 'PROTACAT_PT_appearance'
    bl_space_type = 'VIEW_3D'
    bl_region_type = 'UI'
    bl_category = 'ProtaCats'

    def draw(self, context):
        self.layout.prop(context.scene, 'protacat_model', text='Modelo')
        self.layout.prop(context.scene, 'protacat_palette', text='Paleta')
        self.layout.label(text='Materiais compartilhados; rig preservado.')


def register():
    previous = getattr(bpy.types, 'PROTACAT_PT_appearance', None)
    if previous:
        bpy.utils.unregister_class(previous)
    bpy.types.Scene.protacat_palette = bpy.props.EnumProperty(
        name='Paleta', items=PALETTES, default='01_Ardosia', update=update_appearance)
    bpy.types.Scene.protacat_model = bpy.props.EnumProperty(
        name='Modelo', items=MODELS, default='G.Calda Fina', update=update_appearance)
    bpy.utils.register_class(PROTACAT_PT_appearance)


if __name__ == '__main__':
    register()
