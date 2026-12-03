# Ilha base e portais

Vento, pássaros, folhas junto à árvore e ressonância na entrada do portal compõem o ambiente sonoro, com fontes 3D para os elementos locais. Ver [[17 - Sons e ambientação]].

Em 02/12/2026, a base recebeu 40 pedras e 180 matinhos entre vila e árvore, NPCs texturizados, skybox com ilhas ao horizonte e portais com redemoinho/partículas. As viagens e os destinos foram preservados. Ver [[16 - Apresentação, cabine e configurações]].

## Origem e escala — 02/12/2026

Origem: `C:\Users\alexa\OneDrive\Documentos\1-Projetos Blender\Projetos-Blender\Gatos\Mapa.blend`, lido com Blender 5.1.2. O arquivo não tem bibliotecas vinculadas. `Tools/World/export_base_island.py` exporta somente `Ilha Inicial`, `Arvore Gigante(Ilha Inicial)` e `Casa_01` a `Casa_06`, sem salvar o Blender original. A outra ilha, equipamentos e o gato de referência não entram como objetos de gameplay.

O gato de referência tem altura mundial avaliada de 5,21856 unidades. O exportador aplica fator uniforme 0,27531956 para igualar sua altura aos bounds de 1,43677 m dos gatos atuais do Unity. A ilha resulta em aproximadamente 149,6 × 211,7 m, com espessura/elevação total de 38,44 m. Os FBX já têm essa escala; não aplicar novamente o fator nos GameObjects. Manifesto de origem e cores em `Assets/Art/World/BaseIsland/source-manifest.json`.

`BaseIslandImport` remapeia as cores Principled para materiais URP/Lit reutilizáveis. A ilha e a árvore têm MeshColliders estáticos; as casas usam envelopes de colisão simples e fundações de pedra. Não há interiores funcionais das casas nesta versão.

## Cena jogável

`Assets/Scenes/BaseIsland.unity` é uma cena própria, habilitada no build junto de `MainMenu` e `SampleScene`. Mantém jogador, primeira pessoa, diálogos, estamina, HUD, pausa e recuperação de void. Ver [[02 - Cena atual]], [[06 - Player e câmera]] e [[13 - Void, vidas e mira]].

- Vila com seis casas autoradas, três em cada lado elevado da colina. Praça e passeio dos NPCs próximos de X=0, Z=-80. A faixa central X=-8 a 8, Z=-82 a -20 fica livre de casas e fundações para acesso à rampa.
- Grande Árvore na ponta oposta, em X=0, Z=82, assentada na altura do chão da cavidade. Rotação de 180° em Y volta a abertura autorada para a aproximação da vila.
- Quatro NPCs usando os prefabs, personalidades e animações existentes; passeio por 12 pontos na praça, com NavMesh próprio persistido. Os NPCs do mapa de testes continuam disponíveis. Ver [[08 - Gatos NPCs]] e [[12 - Personalidade e diálogos dos gatos]].
- Void da base em Y=-32, abaixo do fundo da ilha, com spawn e apoios próprios. Os destinos de retorno ficam sobre chão validado.

## Interação com o portal

A `SampleScene` recebe uma moldura provisória próxima do spawn, em (8, 0, -6). A base usa o vão da árvore. Aproximar-se em chão firme exibe **E · Entrar no portal**.

E bloqueia movimentação, visão e conversa; revela o gato em terceira pessoa e o conduz até o interior do portal em 1,3 s. A câmera então enquadra lateralmente uma relíquia flutuante ao lado da árvore/portal. O menu aparece com nome, situação do destino, setas, **Viajar** e **Voltar**. Setas do teclado também mudam a seleção, Enter confirma e Esc cancela. Cancelar devolve o gato à posição anterior em primeira pessoa. O enquadramento de entrada respeita obstruções.

O carrossel dá a volta entre seis entradas:

| Destino | Disponível | Representação provisória |
|---|---|---|
| Ilha Base | Sim | Cubo verde-água |
| Zona de Testes | Sim | Cubo dourado |
| Ilha 1 | Não | Cubo preto |
| Ilha 2 | Não | Cubo preto |
| Ilha 3 | Não | Cubo preto |
| Ilha Final | Não | Três cubos pretos formando um triângulo |

O destino atual fica identificado e não aceita viagem. Destinos bloqueados não carregam cenas. `Assets/Settings/IslandDestinations.asset` concentra nomes, cenas, disponibilidade, cores e quantidade de cubos. A Ilha Final informa a necessidade dos três guizos; coleta dos guizos e desbloqueio das futuras ilhas ainda não foram implementados.

Ao viajar, há fade de 0,45 s, carregamento assíncrono da outra cena e chegada fora do portal, voltada para a ilha. As viagens preservam a vida do controlado e o estado da party. A interação exige mirar no portal e pressionar E novamente, impedindo viagens automáticas em ciclo. Ver [[18 - Combate e party]].

`IslandTravel` transmite a intenção de chegada e as vidas do controlado; `PartySession` conserva as vidas, reservas e timers de todos os integrantes entre cenas. Os objetos de gameplay são recriados no destino. `AdventurePlayerInput.PortalActive` mantém o bloqueio separado de pausa, conversa e recuperação; a pausa não toma o controle do carrossel. `SceneTransitionActive` protege o retorno à base durante carregamento para não perder uma vida adicional no mapa que está sendo descarregado.

## Integração dos menus

**Voltar à base** na pausa agora leva à ilha base real, preservando vidas; na própria base retorna ao spawn local. A opção equivalente do menu **Continuar** usa `BaseIsland` e começa com sete vidas. Reiniciar fase continua recarregando a cena atual. O modo teste do menu inicial continua abrindo a zona de testes. Ver [[10 - Menu inicial]] e [[11 - Menu de pausa]].

```mermaid
flowchart TD
    T[Zona de testes] --> E[E perto do portal]
    B[Ilha Base] --> E
    E --> C[Terceira pessoa e entrada no vão]
    C --> R[Câmera lateral e carrossel de relíquias]
    R -->|Voltar ou Esc| V[Retorna à primeira pessoa]
    R -->|Destino bloqueado| R
    R -->|Viajar para Base ou Teste| F[Fade e carregamento da cena]
    F --> A[Chegada segura com sete vidas]
    A --> T
    A --> B
```

## Validação

- Importação, materiais, dimensões e colisão do vão verificados no Editor Unity 6000.6.5f1.
- Viagem manual de Teste para Base confirmou restauração de seis para sete vidas e posição segura de chegada.
- Entrada no vão da árvore chegou ao ponto interno com a cápsula real, sem atravessar o tronco.
- Quatro agentes encontrados na base com `isOnNavMesh=True` e `PathComplete`.
- A chegada fica fora da região isolada pelas raízes, a 11 m da referência de entrada do portal (16,8 m do centro da árvore). NavMesh confirmou caminho completo desse ponto até a praça elevada, sem alterar o terreno autorado.
- As 30 verificações de `Assets/Editor/IslandPortalValidation.cs` passaram: carrossel, bloqueios, cancelamentos, ida e volta, vidas, chegada segura, conexão à vila, quatro NPCs, pausa, void e diálogo. Sem novas exceções no Console durante a suíte.
- Capturas em `Screenshots/portal-*.png`, `Screenshots/base-island-overview.png` e `Screenshots/base-village.png` revisam o menu, os cubos, o enquadramento e a montagem da ilha.
- Regressões de movimento (66 verificações), travessia/estamina (18 verificações), input e vidas/recuperação (32 verificações) passaram. A suíte de vidas foi atualizada para o destino da base real. Checagem de assets: 56 arquivos novos/alterados sem problemas de metas, GUIDs ou referências de scripts. Desempenho prolongado em hardware-alvo ainda não foi medido.

## Revisão da árvore e vila — 02/12/2026

- Reexportada somente `GreatTree` da versão atualizada do `Mapa.blend`: 428 vértices e 429 faces. A região inferior do tronco não tem arestas de borda abertas; ainda existem bordas nos ramos superiores, portanto não se afirma que a árvore inteira seja uma malha fechada. O Blender original permanece intacto.
- A opção `--only GreatTree` do exportador mantém o pivô e a escala do manifesto anterior. `BaseIslandImport.Import("GreatTree")` limita a reimportação à árvore. GUIDs da árvore e do NavMesh foram preservados.
- `BaseIslandRevision.Apply()` atualiza a cena existente, reposiciona as casas, ajusta portal/spawn, recalcula a navegação e reaproveita os quatro NPCs e os 12 pontos de passeio. Disponível em **Ho & Grão → Atualizar árvore e vila da base** com `BaseIsland` aberta fora do Play Mode.
- `VillagePlacement` verifica nove amostras do terreno por casa, incluindo margem, normal vertical mínima de 0,9, altura mínima de 8 m e variação máxima de 2 m. Reposiciona as fundações e envelopes de colisão; `ValidateLayout()` confirma suporte e rampa livre para as seis casas.
- A superfície azul `PortalCavitySurface.asset` tem 2,4 m de largura e 5,2 m de altura. Sua malha de 45 vértices segue as paredes internas por raycasts contra o MeshCollider da árvore, com afastamento de 7 cm. Não possui collider próprio. Os marcadores de entrada, interior e chegada seguem o chão; o gato usa a cavidade real durante a sequência existente.
- Capturas revisadas: `Screenshots/base-tree-cavity-corrected.png` e `Screenshots/base-village-hilltop-corrected.png`.
- Checagem de assets desta revisão: 59 assets novos/alterados e 176 GUIDs, sem problemas de metas ou referências.
- Após o ajuste final de altura do tronco, as 30 verificações de `IslandPortalValidation` passaram novamente, incluindo entrada com a cápsula real, cancelamento, viagens nos dois sentidos, navegação até a vila, pausa, void e diálogo.

## Atualização das casas — 02/12/2026

As seis casas `Casa_01` a `Casa_06` foram reexportadas da versão do `Mapa.blend` salva às 02:38, contendo a correção autorada da orientação das faces. Importação seletiva `--only House01` a `House06`, mantendo escala, pivôs, GUIDs e referências dos modelos. O arquivo Blender original não foi alterado. Os envelopes de colisão e as posições da vila foram preservados, pois as dimensões se mantiveram. `BaseIslandRevision.ValidateLayout()` confirmou as seis casas apoiadas no topo e fora da faixa da rampa; não foram encontrados materiais ausentes. Revisão visual em `Screenshots/base-houses-orientation-corrected.png`. Backup local anterior à reexportação em `Temp/restore/houses-orientation`.

## Relações

- [[00 - MOC]]
- [[02 - Cena atual]]
- [[06 - Player e câmera]]
- [[08 - Gatos NPCs]]
- [[11 - Menu de pausa]]
- [[12 - Personalidade e diálogos dos gatos]]
- [[13 - Void, vidas e mira]]

## Integração da fase 1

Veja [[20 - Fase 1 e joias]] para a implementação e os resultados focados. A fase usa pedras autoradas, receptores neutros de puzzle, rubi/safira e dois estilingues disponíveis independentemente das derrotas. O jogador permanece vulnerável durante a seleção do estilingue.

### Casas adicionais corrigidas

As quatro casas da campanha agora preservam a orientação do FBX e ficam apoiadas no platô com fundações, colisores e navegação atualizados. Veja [[21 - Campanha e livro]] para o procedimento e a correção do menu nas páginas do livro.

## Atualização do tutorial e da vila
Ver [[22 - Tutorial guiado e colisões]] para o mentor na parte baixa, retomada, nomes e colisões reais das casas. A descrição anterior do treino atrás da colina foi substituída.
