# Estilingue

## Implementação — 03/12/2026

Unity 6000.6.5f1, Cinemachine 6.6 e AI Navigation 2.0.15. Fonte: coleção `Estilingue` de `Mapa.blend`, com malhas `Barras` e `Linha`. `Tools/World/export_slingshot.py` exporta somente essa coleção, sem salvar o Blender, usando a escala 0,27531956 da ilha. Materiais de madeira e lã preservam as cores autoradas. Assets em `Assets/Art/World/Slingshot`; instalação pelo menu **Ho & Grão/Instalar estilingues**.

## Controles e estados

- Qualquer integrante equipado com agulha pode usar. Mirar no centro da corda a até 2,5 m e clicar com o botão direito inicia a preparação. Mochilas não iniciam a interação.
- O jogador se aproxima e recua para tensionar a corda. O centro acompanha um vértice real da ponta da agulha via `NeedleTipAnchor`, respeitando o skinning e trocas de rig. Os extremos da corda permanecem fixos; ao soltar/cancelar, a malha volta suavemente à forma original.
- A câmera passa para terceira pessoa e enquadra o gato e o setor. O mouse fica livre para escolher um destino. Clique esquerdo lança se o destino e o percurso forem válidos. Esc ou outro clique direito cancelam antes do voo; o Esc é consumido sem abrir a pausa nesse caso.
- Durante o voo, o cursor é recapturado e Esc pausa normalmente. WASD, saltos, dash, escalada, ataques e troca de integrantes ficam bloqueados. O voo usa Jump/FallJump do rig de agulha e termina em retorno suave à primeira pessoa.
- Estados explícitos: Idle, Preparing, Selecting, Flying, Falling e Returning. `AdventurePlayerInput.SlingshotActive` coordena os bloqueios com motor, party, câmera, combate e menus. Derrota e transição de cena chamam Abort antes de seus respectivos fluxos. Não há invulnerabilidade adicional.
- Companheiros aguardam em chão firme; travessias já iniciadas podem terminar. Eles retomam a formação após o pouso e usam o teleporte seguro existente quando necessário. Não são lançados automaticamente.

## Destino, prévia e física

`Assets/Settings/SlingshotSettings.asset`: alcance de **8 a 40 m**, abertura de **60°**, círculo de destino com **raio de 1 m**, preparação de 0,7 s e retorno de câmera de 0,35 s.

O setor tem perímetro amarelo tracejado seguindo o terreno. Destino e arco tracejados ficam cianos quando válidos e vermelhos quando inválidos. A validação exige piso estático caminhável registrado na ilha, apoio ao redor da cápsula, espaço livre e trajeto sem obstáculos; ignora triggers, a corda e companheiros. O clique revalida tudo.

`SlingshotTrajectory` calcula a mesma parábola para desenho e movimento. Usa a gravidade do motor e ápice acima do maior extremo por `máximo(4 m, distância horizontal × 0,2)`. O voo usa CharacterController em passos de até 0,015 s, com stepOffset temporariamente zerado para não alterar o arco. O valor original é restaurado ao encerrar. Obstáculo inesperado interrompe o arco e mantém queda com gravidade e colisões até pouso ou recuperação de void.

## Cenas

- **SampleScene:** estilingue em X=68, Z=10, voltado para +Z. Campo de 44×52 m centrado em X=68, Z=30, conectado à cabine por passagem de 4 m. A navegação de agente 0 foi expandida e refeita como um volume contínuo, preservando a navegação própria dos moradores.
- **BaseIsland:** estilingue em X=−12, Z=−25, assentado no terreno e voltado para +Z. As âncoras de aproximação e lançamento descontam a altura real dos pés da cápsula.
- Novos pisos e estrutura pertencem ao VoidIsland. A corda deformável fica fora dos oclusores estáticos. Bake de oclusão das duas cenas concluído com resultado Passed.

## Conferência

Conferência focada concluída: 29 verificações de `Tools/World/ValidateSlingshot.cs` passaram, incluindo fixação da corda, limites, obstáculos, cancelamento, pausa, pouso, companheiros, derrota e transição. Um voo nativo de 20 m chegou a 0,005 m do destino calculado. Seleção inspecionada em 1920×1080 e 1280×960, com capturas em Screenshots/Slingshot. Console final sem erros ou avisos ativos. Os quatro saves reais permaneceram idênticos por SHA256. Não foram repetidas as suítes extensas de modelos.

## Relações

- [[00 - MOC]]
- [[03 - Input e controles]]
- [[06 - Player e câmera]]
- [[13 - Void, vidas e mira]]
- [[14 - Ilha base e portais]]
- [[18 - Combate e party]]

## Integração da fase 1

Veja [[20 - Fase 1 e joias]] para a implementação e os resultados focados. A fase usa pedras autoradas, receptores neutros de puzzle, rubi/safira e dois estilingues disponíveis independentemente das derrotas. O jogador permanece vulnerável durante a seleção do estilingue.

## Integração da campanha

Veja [[21 - Campanha e livro]] para o fluxo atual de Ho/Grão, livro, tutorial, save de campanha, âncoras, range e chefe. A nota registra a integração posterior e os resultados verificados; detalhes anteriores desta página podem descrever o modo de testes.

## Acabamento e edição de equipe atualizados
Ver [[23 - Acabamento visual e Quadro]]. A edição saiu do livro e agora acontece somente no Quadro da vila. A lição adicional de estilingue preserva os índices antigos do tutorial; apresentações e geometria também foram revisadas.

## Impactos e travessia atualizados
Ver [[25 - Impactos e subida vertical]]. Os tipos exibidos agora são tricoteiro/utilitário. Barris admitem críticos; as âncoras passaram a exigir círculo amarelo e transporte vertical; Ruínas e sequências narrativas foram revisadas.
