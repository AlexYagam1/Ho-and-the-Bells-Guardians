# Cena atual

## Configuração

- Em 02/12/2026, a zona de testes recebeu uma cabine lateral com um gato em circuito e seletor das 40 aparências. As duas cenas jogáveis têm os gatos texturizados, portais com efeitos, skybox e configurações de conforto/mira. Ver [[16 - Apresentação, cabine e configurações]].
- `Assets/Scenes/BaseIsland.unity` acrescenta a ilha base importada do Blender, vila elevada com seis casas, quatro NPCs e Grande Árvore. Os portais de Base e SampleScene dão acesso ao carrossel de seis destinos; apenas Base e Teste estão liberados. Ver [[14 - Ilha base e portais]].
- `Void and Life System` acrescenta limite de void Y=-5, retorno seguro, câmera de recuperação, HUD de sete vidas, menu Continuar e mira. Ver [[13 - Void, vidas e mira]].
- `Assets/Scenes/MainMenu.unity` é a primeira cena habilitada no build; `Assets/Scenes/SampleScene.unity` é a segunda e contém o mapa de testes.
- O fluxo inicial é menu → Jogar → Modo teste → SampleScene. Modo normal permanece desativado; a ilha base é acessível pelo portal do modo teste. Ver [[10 - Menu inicial]] e [[14 - Ilha base e portais]].
- `Pause Menu Canvas` e `Gameplay EventSystem` acrescentam pausa por Esc, retomada, retorno ao spawn e ao menu inicial. Ver [[11 - Menu de pausa]].
- Os objetos principais são `Main Camera`, `Directional Light`, `Global Volume`, `MCP Test Cube`, `Adventure Player` e `Adventure Test Area`.
- Um cubo de teste chamado `MCP Test Cube` foi inserido via Unity CLI e salvo em `SampleScene.unity`; ele valida a conexão do Pipeline e não representa conteúdo de gameplay confirmado.
- `Adventure Player` é a única instância jogável na cena. Instancia `Assets/Prefabs/Player/AdventurePlayer.prefab` em (0, 0.05, -7), olhando para +Z. Ver a validação de spawn e câmera em [[06 - Player e câmera]].
- A área de teste tem chão de 24 x 24 m, paredes, cinco degraus de 0.25 m, rampa de 15 graus, patamar e teto baixo para testar salto e colisão. O cubo original foi preservado.
- A câmera principal usa CinemachineBrain em LateUpdate e pós-processamento URP/SMAA High. O Global Volume referencia `Assets/Settings/AdventureVibrantProfile.asset`; o perfil original foi preservado.
- Luz direcional quente, sombras suaves e iluminação ambiente Trilight dão suporte ao visual vibrante. Os materiais da demonstração são URP/Lit, não shaders toon.
- Abra a cena e entre em Play Mode; clique na Game View para capturar o cursor. Ver controles e validação em [[06 - Player e câmera]].
- `Traversal Test Area` acrescenta `Climbable Wall` azul em (8, 2.25, -3), bloco de quina dourado em (3, 0.5, -3), parede fora do limite angular, borda estreita e borda com teto bloqueado. O player escala faces sólidas estáticas quase verticais sem exigir o marcador `ClimbableSurface`; os demais objetos demonstram restrições geométricas de acesso. Ver [[07 - Escalada e estamina]].

## Distritos de teste

Na Game View, capture o cursor, siga para o norte do pátio inicial (+Z) e passe pela abertura central de 4 m no muro. A partir da entrada, as quatro placas organizam os percursos da esquerda para a direita.

| Distrito | Percurso |
|---|---|
| Escalada | Parede vertical com patamar e peça com frente a 80°, patamar e rampa de 20° atrás. Pule mantendo W voltado à face íngreme ou suba direto com W. Caminhe pela rampa pelo lado norte. |
| Parkour | Subida de borda em um bloco de 0,9 m, seguida por dois saltos curtos sobre chão de recuperação. |
| Escadas | Seis espelhos de 0,25 m e patamar para subir e descer andando. |
| Pulo duplo | Pistas niveladas com vãos de 2 m e 3,5 m. Use Espaço no vão curto e pressione Espaço novamente no ar no longo. A rampa de entrada dá acesso ao início de cada pista. |

As duas peças de escalada são editáveis no ProBuilder. Cada peça usa um único MeshCollider estático. Para reproduções e resultados em Play Mode, veja [[07 - Escalada e estamina]].

Ao norte, entre Z=48 e Z=84, `Elevated Cat Parkour` tem dois circuitos com partida a 6 m: pulo simples em X=-7, vão de 2,4 m e chegada a 3,5 m; pulo duplo em X=7, vão de 5,5 m e chegada a 3,2 m. As chegadas abaixo da partida prolongam as animações de queda. Rampas dão acesso e retorno, e há piso de recuperação sob os vãos. Os gatos os visitam durante o passeio. Ver [[09 - Pulos e parkour elevado]].

## Relações

- O projeto e seu estado: [[01 - Visão geral do projeto]].
- Ações de input disponíveis, sem lógica de jogo associada confirmada: [[03 - Input e controles]].
- Configurações de renderização: [[04 - Base técnica]].
- Índice: [[00 - MOC]].
- `Cat NPC Demo` adiciona quatro gatos com mochilas, passeio autônomo e visitas às duas escadas. Configuração, testes e limitações em [[08 - Gatos NPCs]].

## Próximas informações a registrar

Quando cenas de jogo forem criadas, documente sua finalidade, objetos principais, dependências entre cenas e como testá-las. Atualize também a lista de cenas habilitadas no build quando ela mudar.
