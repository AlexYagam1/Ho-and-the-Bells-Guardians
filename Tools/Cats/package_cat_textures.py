"""Prepare a clean delivery folder after Blender validation (Python standard library)."""
import hashlib
import json
import shutil
import sys
from pathlib import Path

work = Path(sys.argv[1]).resolve()
dest = Path(sys.argv[2]).resolve()
dest.mkdir(parents=True, exist_ok=True)
for folder in ('Texturas', 'UVs', 'Previas'):
    target = dest / folder
    target.mkdir(exist_ok=True)
    for path in (work / folder).iterdir():
        if path.is_file() and not path.name.startswith('Hero_Ardosia_'):
            shutil.copy2(path, target / path.name)
for path in work.iterdir():
    if path.suffix in ('.blend', '.png', '.json', '.py'):
        shutil.copy2(path, dest / path.name)
sources = dest / 'Fontes'
sources.mkdir(exist_ok=True)
for path in Path(__file__).parent.iterdir():
    if path.name in ('build_cat_textures.py', 'cat_texture_paint.py', 'cat_palette_panel.py',
                      'validate_cat_textures.py', 'build_texture_sheets.ps1', 'package_cat_textures.py'):
        shutil.copy2(path, sources / path.name)

readme = '''PROTACATS — TEXTURAS CARTOON
Entrega: 02/12/2026. Revisão 2. Blender 5.1.2.

ABRIR
- ProtaCat_ComMochila_Texturizado.blend
- ProtaCat_ComAgulha_Texturizado.blend
Os arquivos originais foram preservados. As cópias abrem com o gato de cauda fina
azul-ardósia visível. Os outros formatos continuam no mesmo arquivo, sem duplicar rigs.
O esqueleto fica em Pose Position para as animações continuarem funcionando.

TROCAR MODELO E PALETA NO BLENDER
1. Abra o workspace Scripting ou troque uma área para Text Editor.
2. No seletor de textos, escolha Trocar_Aparencia.py, já incluído no arquivo.
3. Clique em Run Script uma vez. O código somente registra o painel de aparência;
   ele não é executado automaticamente ao abrir o .blend.
4. Volte à vista 3D, pressione N e abra a aba ProtaCats.
5. Escolha o modelo e a paleta. A mochila/alça correta acompanha o gordinho.
6. Salve normalmente se quiser manter a escolha. Ao reabrir o Blender, execute
   o texto novamente apenas se precisar usar o painel.
Alternativa sem script: troque o material do slot 0 no seletor de materiais.
Os materiais são Cat_<ModeloOuAcessorio>_<Paleta>; combine os acessórios manualmente.
Para mostrar outro modelo sem o painel, use os ícones de visibilidade no Outliner.
O personagem possui apenas um slot ativo: não use Assign para distribuir paletas
em faces diferentes. A troca deve substituir o material inteiro do slot 0.

CINCO PALETAS DISPONÍVEIS EM TODOS OS QUATRO FORMATOS
01_Ardosia: cinza azul-ardósia, sem linhas nos braços, acessórios coral.
02_Petroleo: cinza azul profundo, sem linhas nos braços, acessórios dourados.
03_Laranja: pelagem laranja, listras castanhas e acessórios azul-turquesa.
04_Branco: branco quente, detalhes azulados e acessórios coral.
05_Alien: verde fantasia, detalhes verde-azulados e acessórios lilás.
Olhos fechados felizes, sorriso, focinho e bigodes adaptados à referência fornecida.
Sem riscos/pintas na testa, desenho interno nas orelhas, faixa pintada no pescoço
ou emblema na barriga. Apenas rosto, barriga e listras do corpo; listras dos braços
mantidas nos modelos laranja, branco e verde. Bigodes inteiros com uma cor uniforme
por paleta, identificados pela geometria, sem pontas de outra cor.
O desenho da expressão é fixo nesta etapa; não foram criadas expressões animadas.

ARQUIVOS
Texturas/: 50 PNGs RGB de 2048 x 2048, Base Color em sRGB, incluindo acessórios.
As texturas também estão empacotadas nos dois .blend. Os caminhos externos são
relativos à pasta Texturas, que deve acompanhar os .blend se for desempacotá-los.
UVs/: layouts PNG/SVG, coordenadas JSON de reprodução e padrão Checker.png.
UVMap é a camada corrigida e ativa. UVMap_Original preserva as coordenadas anteriores.
As duas versões de equipamento compartilham os mesmos UVs/texturas de cada formato.
Previas/: vistas frontal/lateral/traseira, poses de animação e conferência quadriculada.
Paletas.png, Modelos_*.png, Vistas_*.png, Animacoes.png e Conferencia_UV.png são pranchas.
validacao_*.json: resultados das verificações e hashes dos originais.
Fontes/: scripts de pintura, construção, validação e montagem das pranchas.
O objeto Circle, já presente na origem com mochila, permanece oculto e possui
materiais AgulhaReserva; não foi acrescentado como novo acessório do personagem.

VALIDAÇÃO
- Geometria, ossos, pesos e nomes/intervalos das sete animações preservados.
- 84 amostras de malha por arquivo (7 ações x 3 frames x 4 formatos): erro máximo zero.
- 20 combinações de modelo/paleta verificadas por arquivo.
- UVs sem triângulos colapsados e sem pixels sobrepostos no raster de 2048 x 2048.
- 12 pixels de expansão de cor nas bordas das ilhas para proteger a filtragem.
- Originais inalterados, confirmados por SHA-256; cópias reabertas e imagens conferidas.
- Pranchas e poses de animação inspecionadas visualmente no Blender.

DIREÇÃO E LIMITES
Texturas autoradas por pintura matemática no espaço de repouso da malha, rasterizada
no UV; as PNGs não dependem de shaders procedurais para funcionar. A referência
visual foi fornecida pelo usuário. Não foram usados assets externos de terceiros.
A iluminação das prévias é de estúdio no Workbench; o material de produção usa
Principled BSDF fosco com Base Color. O contorno externo das prévias é do Workbench,
não está gravado no PNG e não constitui um shader de contorno para Unity.
As camadas UV antigas foram guardadas; foi gerado um novo layout independente para
eliminar sobreposições, mantendo a topologia. A causa histórica exata dos problemas
UV não pôde ser confirmada; não havia Mirror ativo nos arquivos inspecionados.
A integração com Unity e o seletor de aparência no Inspector da personalidade foram
adiados por sua escolha. Nenhuma cena, prefab, material ou personalidade Unity foi alterada.
'''
(dest / 'LEIA-ME.txt').write_text(readme, encoding='utf-8')
checks = json.loads((dest / 'validacao_final.json').read_text())
assert len(checks) == 2 and all(r['maximum_vertex_error'] == 0 for r in checks)
texture_paths = sorted((dest / 'Texturas').glob('*.png'))
assert len(texture_paths) == 50
manifest = {
    'date': '2026-12-02', 'revision': 2, 'blender': '5.1.2', 'texture_size': [2048, 2048],
    'color_space': 'sRGB', 'format': 'PNG RGB', 'uv_layer': 'UVMap',
    'original_uv_layer': 'UVMap_Original', 'edge_dilation_pixels': 12,
    'palettes': ['01_Ardosia', '02_Petroleo', '03_Laranja', '04_Branco', '05_Alien'],
    'texture_count': len(texture_paths), 'unity_integration': 'deferred_by_user',
    'provenance': 'Original surface-space mathematical painting; user-provided visual reference; no third-party textures.',
    'validation': checks,
    'files': [{'path': str(p.relative_to(dest)).replace('\\', '/'),
               'sha256': hashlib.sha256(p.read_bytes()).hexdigest(), 'bytes': p.stat().st_size}
              for p in sorted(dest.rglob('*')) if p.is_file() and p.name != 'manifesto.json']}
(dest / 'manifesto.json').write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding='utf-8')
print(json.dumps({'delivery': str(dest), 'textures': len(texture_paths),
                  'files': len(manifest['files']) + 1,
                  'bytes': sum(p.stat().st_size for p in dest.rglob('*') if p.is_file())}))
