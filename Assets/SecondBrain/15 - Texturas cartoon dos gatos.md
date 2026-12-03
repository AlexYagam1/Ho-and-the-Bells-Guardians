# Texturas cartoon dos gatos

## Entrega — 02/12/2026

Os arquivos externos `ProtaCat_ComMochila.blend` e `ProtaCat_ComAgulha.blend`, na pasta `C:\Users\alexa\OneDrive\Documentos\1-Projetos Blender\Projetos-Blender\Gatos`, receberam **cópias** texturizadas em `ProtaCats_Texturizados`. Os originais foram preservados e seus hashes SHA-256 conferidos após a entrega.

- `ProtaCat_ComMochila_Texturizado.blend` e `ProtaCat_ComAgulha_Texturizado.blend`: quatro formatos em cada arquivo, com rig, geometria, pesos e ações preservados.
- Cinco aparências para todos os formatos: cinza azul-ardósia, cinza azul profundo, laranja, branco quente e verde alien. Mochila, alças e agulha têm materiais coordenados. A chave interna `02_Petroleo` foi preservada, mas sua cor atual é azul, sem o tom esverdeado da primeira entrega.
- Expressão fixa com olhos fechados felizes, sorriso, focinho e bigodes gráficos, adaptada à referência fornecida pelo usuário. Não foram criadas expressões faciais animadas.
- 50 PNGs RGB de 2048 × 2048, Base Color em sRGB, incluindo acessórios e o objeto de reserva já presente no arquivo com mochila. As imagens também estão empacotadas nos `.blend`, com caminhos externos relativos a `Texturas`.
- `Paletas.png`, `Modelos_*.png`, `Vistas_*.png`, `Animacoes.png` e `Conferencia_UV.png` mostram os resultados. O manifesto contém os arquivos e hashes; `LEIA-ME.txt` descreve o uso.

## Revisão visual 2 — 02/12/2026

A pedido do usuário, os dois cinzas passaram a ter matiz mais azulada, com bases `#465B79` e `#2E4166`, sem as linhas dos braços. Laranja, branco e verde mantêm suas listras dos braços e do corpo.

Todas as paletas perderam as listras/pintas do topo da cabeça, a pintura interna das orelhas, a faixa pintada no pescoço e o emblema da barriga. Permanecem rosto, barriga e listras do corpo. Os bigodes são pintados inteiros com uma única cor por paleta, identificando seus componentes geométricos desconectados, em vez de colorir apenas suas pontas por posição. A forma do rosto e os equipamentos foram mantidos.

A revisão foi entregue na mesma pasta `ProtaCats_Texturizados`, com o manifesto marcado como revisão 2. A entrega anterior foi copiada integralmente para `Gatos/ProtaCats_Texturizados_Revisao01` antes da atualização. As verificações de reabertura, 40 combinações de modelo/paleta e 168 amostras de animação passaram novamente, com erro de posição igual a zero. Os 185 arquivos do manifesto foram conferidos por hash após a cópia.

## UVs e autoria

As fontes já tinham camadas UV, mas foram encontradas faces com área UV zero nos dois lados. O UV da agulha estava concentrado em um ponto. Não havia modificador Mirror ativo; sua responsabilidade histórica pelos problemas permanece **hipótese**.

A camada anterior foi preservada como `UVMap_Original`. A nova `UVMap`, ativa para renderização, usa ilhas independentes produzidas por Smart UV Project. As duas versões de equipamento compartilham exatamente os UVs e texturas de cada formato de gato. A rasterização em repouso interpola a posição da superfície por triângulo, desenha as regiões de cor e os traços do rosto, e expande a cor em 12 pixels nas bordas das ilhas. O material final usa apenas PNG no Base Color, sem depender do procedimento de pintura.

Os scripts reproduzíveis estão em `Tools/Cats/build_cat_textures.py`, `cat_texture_paint.py`, `cat_palette_panel.py`, `validate_cat_textures.py`, `build_texture_sheets.ps1` e `package_cat_textures.py`. A entrega inclui cópias em `Fontes`.

O texto `Trocar_Aparencia.py`, incluído em cada `.blend`, registra um painel opcional em **N > ProtaCats** quando executado manualmente no Text Editor. Seleciona modelo e paleta sem duplicar rigs, alternando também mochila/alça do gordinho. Não executa automaticamente ao abrir o arquivo. A troca manual do material do slot 0 continua disponível.

```mermaid
flowchart LR
    ORIG[Blender original preservado] --> UV[UVMap corrigida e UV original guardada]
    UV --> PINTURA[Pintura em repouso rasterizada no UV]
    PINTURA --> PNG[Cinco paletas PNG]
    PNG --> COPIAS[Cópias Blender e painel opcional]
    COPIAS --> QA[Reabertura, UVs e comparação de animações]
    QA --> ENTREGA[ProtaCats_Texturizados]
```

## Validação e limites

- Blender 5.1.2: arquivos reabertos; 45 imagens empacotadas na versão com mochila e 25 na versão com agulha; caminhos relativos e resolução conferidos.
- Zero triângulos UV colapsados e zero pixels sobrepostos no raster de 2048 × 2048 em todas as malhas processadas. Essa verificação é na resolução de entrega, não uma prova analítica de interseção subpixel.
- Geometria, ossos, pesos e nomes/intervalos das sete ações comparados com as fontes. Foram verificadas 84 amostras por arquivo: sete ações × três frames × quatro formatos, com erro máximo de posição dos vértices igual a zero.
- As 20 combinações de modelo/paleta por arquivo passaram no seletor. Pranchas dos quatro formatos, cinco cores, vistas, poses e padrão quadriculado foram inspecionadas visualmente.
- Os 185 arquivos listados no manifesto tiveram os hashes conferidos na pasta externa final, além do manifesto. Relatórios em `validacao_Mochila.json`, `validacao_Agulha.json` e `validacao_final.json`.
- A iluminação e o contorno externo das prévias são do Workbench. O contorno não está gravado nas texturas e não é um shader Unity.
- **Integração posterior concluída em 02/12/2026:** os novos assets estão no Unity, com paleta no Inspector de `CatPersonality`, NPCs/jogador atualizados e cabine de demonstração. Ver [[16 - Apresentação, cabine e configurações]]. O Unity permanece em 6000.6.5f1.

## Relações e referências

- [[00 - MOC]] — índice do projeto.
- [[08 - Gatos NPCs]] — modelos atualmente usados no Unity, ainda com a exportação anterior.
- [[12 - Personalidade e diálogos dos gatos]] — local escolhido para a futura seleção de aparência.
- [UV Operators — Blender 5.1](https://docs.blender.org/manual/en/5.1/modeling/meshes/editing/uv.html) — referência da operação de UV utilizada.
