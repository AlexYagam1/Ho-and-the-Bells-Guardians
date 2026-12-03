# Menu de pausa

Em 02/12/2026, **Configurações** passou a abrir o painel de conforto da câmera e cor da mira. Voltar/Esc nesse painel preserva a pausa. Ver [[16 - Apresentação, cabine e configurações]].

## Ilha base real — 02/12/2026

Voltar à base agora carrega `BaseIsland` ao sair de outra cena, preservando vidas. Na própria base, retorna ao spawn local. A pausa não abre durante a sequência/carrossel do portal; Esc cancela essa interação pelo próprio portal. Ver [[14 - Ilha base e portais]].

## Integração com recuperação de void — 01/12/2026

Pausa congela a recuperação e retomar preserva seu bloqueio de comandos. Voltar à base cancela câmera, piscar e fades, preservando vidas. O menu Continuar ao zerar vidas tem prioridade sobre a pausa. Ver [[13 - Void, vidas e mira]].

## Uso confirmado

Na `SampleScene`, **Esc** abre e fecha a pausa. O overlay escurece o cenário e apresenta:

- **Continuar**: retoma o jogo, também acessível por Esc.
- **Configurações**: abre conforto da câmera, linhas de velocidade e cor da mira, preservando a pausa.
- **Voltar para base**: retorna ao spawn inicial do jogador e retoma o jogo.
- **Menu inicial**: carrega `Assets/Scenes/MainMenu.unity`.

Durante uma [[12 - Personalidade e diálogos dos gatos|conversa com NPC]], Esc preserva frase e câmera. Continuar devolve ao diálogo com movimento ainda bloqueado. Base/Menu cancela sem concluir o bloco obrigatório atual; o botão Pular do diálogo, por outro lado, conclui o bloco e encerra.

O ponto da base é capturado da posição/rotação do jogador em Awake, antes de assentar no chão. Na cena atual, é (0, 0.05, -7), voltado para +Z. O retorno não recarrega o mapa nem reinicia os NPCs; restaura estamina, salto aéreo, orientação e pitch da câmera, zerando queda, impulso, deslize, escalada e subida de quina.

```mermaid
flowchart TD
    Jogo -->|Esc| Pausa
    Pausa -->|Esc / Continuar| Jogo
    Pausa -->|Voltar para base| Spawn
    Spawn --> Jogo
    Pausa -->|Menu inicial| MainMenu
```

## Integração

- `Pause Menu Canvas` contém o controlador ativo e o `Pause Overlay` inicialmente desativado. uGUI com escala Expand de referência 1600 × 1000 e sortingOrder 100, acima do HUD de estamina.
- `Gameplay EventSystem` usa `InputSystemUIInputModule`. Continuar recebe foco ao abrir; navegação ignora Configurações. Mouse e submit funcionam com tempo congelado.
- `PauseMenuController` roda depois de `AdventurePlayerInput` e antes da câmera/motor. O Esc primeiro limpa o input; o controlador decide pausar/retomar, evitando conflitos com a liberação de cursor existente.
- Pausa define `Time.timeScale = 0` e `AudioListener.pause = true`, bloqueia input e libera o cursor. Restaurar devolve os valores anteriores, inclusive se o menu for desativado enquanto pausado.
- Pausa preserva o estado de salto/escalada para retomada; não desativa o motor. Seu Update ignora simulação com timeScale zero, protegendo também o primeiro frame da pausa.
- Troca de cena bloqueia cliques repetidos e mantém o input do jogador bloqueado enquanto carrega. Se MainMenu não estiver no build, mostra mensagem e mantém a pausa aberta.
- `AdventurePlayerMotor.ResetToPose` e `AdventurePlayerLook.ResetLook` implementam o retorno sem resíduo de movimento. A cápsula é temporariamente desabilitada apenas durante o teleporte.
- **Ho & Grão/Adicionar menu de pausa à cena**, em `PauseMenuSetup`, instala a interface numa cena com jogador; recusa duplicação e salva a cena. Novos mapas precisam dessa instalação.

## Validação

- Unity 6000.6.5f1: `Tools/Menu/ValidatePause.cs` passou em Play Mode com teclado/mouse virtuais: Esc abre/fecha, clique não recaptura input durante pausa, foco e navegação, restauração de timeScale anterior (0.75) e áudio, retorno ao spawn com estamina/câmera/estados reiniciados e liberação da pausa ao desativar o componente.
- Tempo de jogo e posição do jogador permaneceram congelados entre comandos enquanto o loop de frames continuou ativo.
- Overlay inspecionado na Game View em 1920 × 1080. Botão Menu inicial carregou MainMenu com timeScale 1, áudio liberado, cursor livre e sem controlador de pausa remanescente.
- Reentrar no modo teste criou exatamente um menu de pausa e um EventSystem, sem scripts ausentes. `Tools/Validate-UnityAssets.ps1 -ChangedOnly` passou em 29 assets; Console sem erros ou avisos de gameplay.
- Configurações reais, pausa automática por perda de foco e botão de pausa dedicado no gamepad continuam pendentes.

## Relações

- [[00 - MOC]]
- [[02 - Cena atual]]
- [[03 - Input e controles]]
- [[06 - Player e câmera]]
- [[10 - Menu inicial]]
