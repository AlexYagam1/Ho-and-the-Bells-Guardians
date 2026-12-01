# Input e controles

## Menu inicial

O [[10 - Menu inicial]] usa `InputSystemUIInputModule`: mouse, navegação por teclado/direcional e seleção por submit (Enter/A). Esc/B retorna da seleção de modo. O cursor fica livre no menu; entrar no modo teste carrega a cena com os controles de gameplay existentes.

## Asset configurado

`Assets/InputSystem_Actions.inputactions` contém dois mapas: `Player` e `UI`. O arquivo está associado como asset global de ações nas configurações de build do Editor.

### Mapa `Player`

Ações configuradas: `Move`, `Look`, `Attack`, `Interact`, `Crouch`, `Jump`, `Previous`, `Next` e `Sprint`.

Bindings observados incluem teclado e mouse, gamepad, joystick, touchscreen e controles XR. Exemplos: WASD/setas e stick esquerdo para movimento; mouse delta e stick direito para olhar; espaço e botão sul do gamepad para pular; Shift esquerdo e pressionar o stick esquerdo para sprint. `Interact` usa interação `Hold`.

Os nomes descrevem a configuração de entrada; não confirmam que essas ações já sejam consumidas por código ou que estejam implementadas no jogo.

### Mapa `UI`

Inclui `Navigate`, `Submit`, `Cancel`, `Point`, `Click`, `RightClick`, `MiddleClick`, `ScrollWheel`, `TrackedDevicePosition` e `TrackedDeviceOrientation`.

## Controles implementados do player

- **E**: conversar com o gato próximo sob a mira e avançar/encerrar suas falas. O mouse pode clicar em **Pular diálogo**. Esc pausa preservando a conversa. Regras e controles bloqueados em [[12 - Personalidade e diálogos dos gatos]].

- `AdventurePlayerInput` lê `Keyboard.current` e `Mouse.current` diretamente. O asset de ações acima continua preservado, mas não dirige o player atual.
- WASD: andar; Shift esquerdo: correr; Espaço: salto no chão e um impulso no ar, com pequena elevação e deslize breve no pouso; movimento do mouse: olhar. Durante o segundo impulso o jogador continua dirigindo com WASD e a orientação atual, sem somar sprint nem avançar automaticamente sem input. O deslize também aceita direção. O dash frontal fixo é exclusivo dos NPCs. Ver [[09 - Pulos e parkour elevado]].
- W contra uma face sólida estática quase vertical inicia escalada sem exigir `ClimbableSurface`. W/S sobe/desce e A/D move lateralmente; sem direção, fica agarrado consumindo estamina. Ctrl esquerdo solta; Espaço salta para fora se houver 15 pontos, ou apenas solta caso contrário. Segurar W ao alcançar uma borda válida inicia uma subida automática gratuita.
- Após soltar/saltar, é preciso liberar W e aguardar 0.25 s antes de reengatar. Ao esgotar, precisa tocar o chão. Encostar em paredes não recarrega o salto extra.
- Avançar perto de uma quina alcançável sobe automaticamente, desde que haja apoio e espaço para a cápsula. Isso funciona também em sólidos não marcados.
- Escape abre/fecha o [[11 - Menu de pausa]] na SampleScene: congela a simulação e libera o cursor. Continuar ou Esc retoma o controle. Fora de cenas com esse menu, o input ainda usa Escape apenas para liberar o cursor.
- Perda de foco ou ausência de teclado/mouse libera o cursor e limpa o input. O retorno do foco exige clique para recapturar quando não há pausa aberta. A pausa preserva o estado de movimento e bloqueia recaptura por clique; a aura é ocultada enquanto não há controle.
- `SetControlEnabled(false)` bloqueia comandos para futuros menus/puzzles; clicar não contorna esse bloqueio. `true` tenta recapturar se houver foco e dispositivos.
- Bloqueio simples de comandos mantém gravidade; o menu de pausa também define `Time.timeScale = 0`, congelando a simulação e o áudio até a retomada.
- Gamepad, remapeamento, agachamento e alternância manual de câmera ainda não estão implementados. A interação com gatos e sua câmera de diálogo estão em [[12 - Personalidade e diálogos dos gatos]].
- Implementação e parâmetros: [[06 - Player e câmera]].
- Regras de escalada, saltos e aura: [[07 - Escalada e estamina]].

## Relações

- Projeto e lacunas de implementação: [[01 - Visão geral do projeto]].
- Cena atualmente configurada: [[02 - Cena atual]].
- Pacote Input System: [[04 - Base técnica]].
- Índice: [[00 - MOC]].
