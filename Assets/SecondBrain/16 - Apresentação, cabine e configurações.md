# Apresentação, cabine e configurações

## Integração — 02/12/2026

Implementado no Unity **6000.6.5f1**, URP **17.6.0**, sem atualizar os pacotes. `PresentationSetup.Install`, no menu **Ho & Grão/Instalar apresentação e cabine**, prepara materiais, prefabs e as três cenas. Backups iniciais das cenas e dos prefabs dos NPCs ficam em `Temp/PresentationValidation/Backup`.

## Aparências e cabine

- A exportação atual é `Tools/Combat/export_combat_assets.py`: lê os Blender autorados atuais, copia apenas o UVMap corrigido das cópias texturizadas e exporta nove clipes, incluindo Hit e Die. O UV corrigido continua no canal UV0, com rig Generic e root motion desativado. O exportador de texturas antigo termina chamando essa etapa por compatibilidade.
- `Assets/Art/Cats/ProtaCat.fbx` mantém os quatro corpos, mochilas e alças no rig de 23 ossos. Sua malha de agulha antiga não é usada. `ProtaCatNeedle.fbx` usa o rig próprio de 26 ossos, corpos e agulha de `Gatos/ProtaCat_ComAgulha.blend`, incluindo `Agulha_Base`, `Agulha_Grip.R` e `Agulha_Grip.L`. Os materiais finais são URP/Lit foscos, Base Color branco e PNG em sRGB com mipmaps.
- Cinco assets `CatPalette` em `Assets/Settings/CatPalettes` relacionam materiais dos quatro corpos, duas mochilas/alças e agulha. `CatAppearance` seleciona o corpo e o equipamento e compartilha os materiais; não instancia um rig por paleta. `CatEquipmentAnimation` troca a hierarquia e o Avatar conforme o equipamento, preservando o componente Animator referenciado por navegação/diálogo/cabine e sua fase atual. Apenas o rig selecionado fica instanciado após a troca.
- `Tools/Cats/export_needle_animation.py` encaminha ao exportador de combate, preservando Hit e Die em futuras exportações. `CatNeedleLocomotion.overrideController` substitui os nove clipes com as animações do rig de agulha. A integração atual de ataque, morte, corpo e party está em [[18 - Combate e party]].
- `CatPersonality.Palette` aparece como **Paleta do gato** no Inspector. Padrões dos NPCs: cauda fina azul-ardósia, cauda grossa laranja, gordinho azul profundo e cauda reta branco. O visual compartilhado do jogador usa azul-ardósia. Nomes, falas e IDs permanecem preservados.
- A `SampleScene` tem **Cat Showcase Booth**, centrada em (32, 0, 2), com piso de 26 × 24 m e acesso pela abertura lateral leste em Z=-3. O trecho de parede em Z=-8 continua disponível para as regressões originais de movimento.
- Um único gato percorre um circuito contínuo com Idle, caminhada, corrida, salto simples, queda, salto duplo e queda após o segundo impulso. `ShowcaseCircuit` usa CharacterController, gravidade e alturas do asset `AirImpulse`; os pousos são reconhecidos por colisão.
- **E**, a menos de 3 m do console, abre a observação e bloqueia o jogador. Botões alternam quatro formatos, cinco cores e mochila/agulha, sem reiniciar o movimento. Outro botão alterna câmera próxima e visão geral. **Esc** ou **Voltar** retorna à primeira pessoa. A escolha da cabine dura naquela sessão.
- `ShowcaseActive` em `AdventurePlayerInput` bloqueia movimento e captura de cursor durante a observação. A câmera da cabine fica desativada ao fechar, evitando empate de prioridade com a primeira pessoa. O demonstrador não recebe personalidade, diálogo ou passeio aleatório.

## Ambientação e portal

- `BaseIsland` tem **40 pedras e 180 matinhos**, distribuídos com seed fixa entre vila e árvore. Três prefabs de cada família ficam em `Assets/Art/Presentation`, com meshes de dois níveis de detalhe e materiais compartilhados.
- A colocação consulta o collider da ilha, rejeita inclinações acima de 35°, reserva uma faixa central com folga para uma passagem mínima de oito metros e mantém distância do portal e da árvore. Os matinhos formam grupos perto das pedras e das laterais do caminho. Matinhos não têm collider; pedras usam SphereCollider simples. As rotas de passeio da vila continuam no NavMesh existente.
- Os dois portais usam `HoGrao/PortalSwirl`: textura espiral RGBA, rotação por tempo de jogo, máscara circular e transparência dos dois lados. Na base é preservada a malha `PortalCavitySurface`, já moldada aos painéis da cavidade; o teste usa um quad. A superfície não adiciona colisão. Cada portal tem emissão contínua leve, partículas com fade e limite de 96 partículas, alinhadas aos bounds da superfície.
- `FloatingIslandsSky.png` é uma panorâmica diurna procedural de 4096 × 2048 importada como cubemap. Mostra oito ilhas e nuvens no horizonte; não cria destinos jogáveis. Base, teste e menu usam o mesmo material. A imagem antiga do menu foi preservada no projeto e desativada na cena para revelar o céu.

## Conforto e configurações

- `PlayerCameraMotion` modifica somente um filho **Locomotion Offset** do Eye Target, seguido pela câmera de primeira pessoa. O mouse continua controlando yaw/pitch. Amplitudes verticais máximas são 1,5 cm andando e 2,5 cm correndo, com deslocamento lateral menor e suavização independente da taxa de frames.
- Usa velocidade horizontal efetiva e apoio no chão: Shift parado não ativa corrida, e saltos, escalada e deslize não geram balanço de caminhada. Pausa, cabine, diálogo, portal e recuperação neutralizam o efeito. `ResetToPose` também chama `ResetMotion`.
- `SprintLinesGraphic` desenha 24 traços junto às bordas, com centro livre e fade, somente durante corrida efetiva em primeira pessoa. Após o ajuste solicitado, a espessura é de 10 unidades do Canvas (antes 3) e o comprimento varia entre 12% e 22% do raio até a borda (antes 6,5%–13,5%). Não exige um passe de pós-processamento nem instancia partículas a cada frame.
- **Configurações**, no menu inicial e na pausa, oferece balanço ligado/desligado, intensidade, linhas de velocidade, volumes independentes de Ambiente e Gameplay, seletor HSV, campo hexadecimal, prévia da mira e restauração dos padrões. Padrões: balanço suave e linhas ligados, mira branca e volumes em 100%. Ver [[17 - Sons e ambientação]].
- A área HSV aceita mouse/arrasto e setas/direcional; Tab ou RB passa para o controle de matiz. Esc/B fecha as configurações; quando abertas pela pausa, o jogo continua pausado até **Continuar**. O layout usa uGUI, escala de referência 1920 × 1080 e safe area.
- `GamePreferences` aplica mudanças por evento e persiste as opções em PlayerPrefs com prefixo `HoGrao.Presentation.v1.`. Não compartilha campos com o progresso dos diálogos. A mira preserva diâmetro 5 e suas regras de ocultação.

## Renderização e verificações

- Frustum culling nativo permanece ativo. `PresentationOcclusionBake` calcula dados de oclusão para SampleScene e BaseIsland com obstáculos opacos estáticos, excluindo grama e elementos dinâmicos dos portais. Os dados estão referenciados nas duas cenas.
- Os gatos usam `CullUpdateTransforms`, `updateWhenOffscreen=false` e bounds conservadores para suas animações. Navegação e lógica continuam independentes da visibilidade.
- Grama e pedras usam LOD com crossfade; na base, as camadas AmbientGrass e AmbientRocks têm distâncias de descarte de 65 m e 130 m. `CameraRenderDistances` reaplica essas distâncias ao habilitar a câmera, pois `Camera.layerCullDistances` não é serializado na cena.
- `PresentationValidation`: **135 verificações**, incluindo as 40 combinações de aparência, seleção da cabine, configurações, cor hexadecimal, restauração e as sete fases com pousos simples/duplos. Resultado em `Temp/PresentationValidation/runtime.json`.
- Regressões: **66** de movimento, **18** de travessia/feedback, **30** de portal e **37** de vida/void passaram. O teste específico de void exige SampleScene; o retorno de void na ilha base faz parte da suíte dos portais.
- `IslandPortalValidation` usa progresso isolado na conversa de teste. Um save gravado pela versão anterior desse roteiro foi restaurado pelo backup antes de continuar; o estado do jogador foi preservado.
- Configurações inspecionadas em 1920 × 1080, 960 × 720 e 2560 × 1080. Interação da área HSV com o slider de matiz também foi verificada. Capturas e relatórios ficam em `Temp/PresentationValidation`.
- `Tools/Cats/ValidateCameraMotion.cs` passou em dez verificações: balanço limitado em 30/60/120 Hz, consistência entre taxas, corrida efetiva, Shift parado, salto, bloqueios, desligamento independente e reset após teleporte. A camada de linhas também foi inspecionada por uma prévia controlada; não substitui teste prolongado de conforto com jogadores.
- Medição no Editor, 1920 × 1080, 120 frames por estado e cena congelada: oclusão desligada/ligada apresentou medianas de **378/374 draw calls**, **5,49/5,57 ms de CPU** e **2,30/2,31 ms de GPU**. Zero malhas atualizadas fora da tela nas duas amostras. O ganho nesta visão aberta é pequeno; esses números não são benchmark de build distribuído.
- O verificador de assets passou inicialmente em 122 assets novos/alterados e 339 GUIDs, sem problemas de metas ou referências. Não foi produzido um build distribuível.
- A auditoria final `Tools/Cats/AuditPresentation.cs` passou em **42 verificações** nas três cenas, incluindo reabertura, dados de oclusão vinculados, descarte por distância persistente, referências de UI e ausência de scripts perdidos. Resultado em `Temp/PresentationValidation/final-audit.json`.
- Correção da agulha: `Tools/Cats/ValidateNeedleAnimation.cs` passou em **126 verificações** em Play Mode. Foram comparadas 84 amostras de skinning da arma (quatro formatos × sete estados × três momentos) com o modelo importado independente: erro máximo de 0,0000153 m. Foram verificados os três ossos da agulha, exclusão de Hit e troca de volta para mochila preservando o Animator e a fase.
- Após essa correção, as **135 verificações de apresentação** passaram novamente, incluindo as 40 combinações e uma volta completa com a agulha equipada, sete fases e pousos por colisão. `NeedleCatAssets.Install` configura os quatro prefabs, o prefab do jogador e as aparências das cenas de teste/base, sem reconstruir a ambientação.
- O verificador genérico da skill continua apontando os quatro GUIDs antigos de `DefaultVolumeProfile.asset`, já registrados em [[04 - Base técnica]]. Esse perfil não foi alterado nesta tarefa; não foram observados erros correspondentes no Console durante as verificações das cenas.

```mermaid
flowchart LR
    FONTES[Blender revisão 2] --> FBX[UV0, rig e sete clipes]
    FBX --> APAR[CatPalette e CatAppearance]
    APAR --> NPC[NPCs e visual do jogador]
    APAR --> CAB[Cabine e seletor]
    PREF[GamePreferences] --> CAMERA[Balanço e linhas de corrida]
    PREF --> MIRA[Cor da mira]
    UI[Configurações] --> PREF
```

## Relações

- [[00 - MOC]]
- [[02 - Cena atual]]
- [[06 - Player e câmera]]
- [[08 - Gatos NPCs]]
- [[12 - Personalidade e diálogos dos gatos]]
- [[14 - Ilha base e portais]]
- [[15 - Texturas cartoon dos gatos]]

## Integração da fase 1

Veja [[20 - Fase 1 e joias]] para a implementação e os resultados focados. A fase usa pedras autoradas, receptores neutros de puzzle, rubi/safira e dois estilingues disponíveis independentemente das derrotas. O jogador permanece vulnerável durante a seleção do estilingue.
