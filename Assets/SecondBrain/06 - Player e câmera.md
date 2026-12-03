# Player e câmera

## Estado confirmado — 14/11/2026

Base jogável desktop de primeira pessoa em `Assets/Prefabs/Player/AdventurePlayer.prefab`, integrada à [[02 - Cena atual]]. Input direto pelo novo Input System, sem chamadas ao input legado. Ver [[03 - Input e controles]] e [[04 - Base técnica]].

## Arquitetura e parâmetros

- `MovementSound` emite efeitos somente nos impulsos aceitos; salto duplo inclui o sopro de dash. `MovementAudio` reproduz efeitos 2D no jogador. Ver [[17 - Sons e ambientação]].
- `PlayerCameraMotion` acrescenta balanço suave a um filho do Eye Target, neutraliza em câmeras especiais/menus e reseta ao teleportar. As opções de conforto e cor da mira estão no menu inicial e na pausa. Ver [[16 - Apresentação, cabine e configurações]].
- `AdventurePlayerInput` lê dispositivos em Update (ordem -200), normaliza diagonais e gerencia cursor/foco. `HasControl`, `Move`, `Look`, `Sprint`, `JumpPressed` e `DropPressed` expõem intenção; `SetControlEnabled(bool)` permite bloqueio externo.
- `AdventurePlayerLook` (ordem -150) aplica yaw na raiz e pitch no `Eye Target`. Sensibilidade 0.12 grau/pixel, pitch limitado a ±80 graus. Delta do mouse não é multiplicado por deltaTime.
- `AdventurePlayerMotor` (ordem -100) usa `CharacterController.Move`, caminhada 4 m/s, corrida 6.5 m/s, salto de 1.2 m, gravidade 20 m/s² e velocidade vertical limitada a 50 m/s. O segundo acionamento no ar dá ganho vertical de 0,35 m e movimento aéreo de até 8 m/s, controlado continuamente pelo input e pela orientação atual; não é dash frontal fixo. Soltar WASD interrompe o movimento horizontal no ar. O deslize no pouso aceita mudança de direção e conserva a última direção ao soltar. O asset compartilhado e os testes estão em [[09 - Pulos e parkour elevado]]. `Simulate` preserva os parâmetros de intenção; `SetControlEnabled(bool)` bloqueia input e interrompe travessia/impulso. Estados e regras em [[07 - Escalada e estamina]].
- CharacterController ajustado pelo autor: altura 1.42 m, raio 0.3 m, centro Y 0.9, stepOffset 0.3, slopeLimit 45 graus e skinWidth 0.03. Sem Rigidbody.
- `Eye Target` em Y 1.32 e `Body Target` em Y 0.9. O segundo é um ponto de extensão; não há terceira pessoa jogável.
- `First Person Cinemachine` usa CinemachineCamera, HardLockToTarget e RotateWithFollowTarget, sem damping, mais ruído rotacional de cansaço controlado pela estamina. Brain na câmera de saída atualiza em LateUpdate; FOV 70, near clip 0.05 e far clip 300.
- Prefab não inclui a câmera de saída: requer uma câmera com CinemachineBrain na cena. Na primeira pessoa não há corpo ou mãos visíveis. As cenas acrescentam um visual provisório compartilhado pela conversa, recuperação do void e entrada no portal, cada uma com sua câmera; ver [[12 - Personalidade e diálogos dos gatos]], [[13 - Void, vidas e mira]] e [[14 - Ilha base e portais]].

## Visual

`Assets/Settings/AdventureVibrantProfile.asset`: Neutral, saturação +15, contraste +10 e exposição 0. Bloom, motion blur, profundidade de campo, aberração cromática, granulação e vinheta explicitamente desligados. Câmera com pós-processamento ativo, máscara Default e SMAA High; HDR ativo. Perfil original preservado.

Direção artística definida pelo autor: cartoon vibrante, inspirado em BOTW, sem bloom. O perfil e os materiais da demonstração são uma base; cel shading, contornos e arte final não foram implementados.

A aura de estamina é um overlay uGUI independente do perfil URP: a reserva atual determina cobertura e cor, com uma faixa mínima no rodapé quando vazia. Ela permanece visível durante a recuperação e dissipa ao completar a capacidade. Ver [[07 - Escalada e estamina]].

## Ferramentas e reprodução

- `Assets/Editor/AdventurePlayerSetup.cs`: constrói e salva prefab, área e perfil pelo Editor. Menu `Tools/Ho and the Bells/Create Adventure Player Demo`. Recusa executar se a demonstração já existir, evitando duplicação.
- `Assets/Editor/AdventurePlayerValidation.cs`: validação no Editor em Play Mode. `Run()` instancia uma cópia temporária, usa a geometria da demonstração e a remove ao terminar.
- `RunInput()` usa dispositivos virtuais e restaura os dispositivos anteriores no finally. Exige Play Mode com Game View em foco e estado de foco do Input System atualizado. Para execução por CLI, focar Game View e chamar `InputSystem.Update()` antes do teste na mesma avaliação.
- `Tools/Validate-UnityAssets.ps1`: alternativa local de checagem de GUIDs, metas e referências de scripts, pois o comando Python da skill não está disponível no PATH. Não substitui a validação de cena no Editor.

## Validação realizada

- Em 17/11/2026, uma cópia de teste do player salva na SampleScene tinha o motor desativado e uma câmera Cinemachine ativa. A cópia foi removida da cena salva. A instância `Adventure Player` mantém o spawn em (0, 0.05, -7), voltado para +Z. Em Play Mode, o controlador assentou no chão e a câmera principal seguiu a `First Person Cinemachine` do player correto. Veja [[02 - Cena atual]].

- Compilação dos scripts sem erros; corrigida a chamada de busca obsoleta identificada durante os testes.
- Testes com passos de simulação de 1/30, 1/60 e 1/120 segundo: caminhada, corrida, diagonal normalizada, pulo duplo, rejeição de terceiro salto, aterrissagem e sensibilidade por deslocamento do mouse passaram. São testes de timestep, não benchmark de FPS renderizado. Cenários novos de escalada e aura em [[07 - Escalada e estamina]].
- Paredes, teto baixo, degraus, rampa, queda do patamar e limites de pitch passaram.
- Teclado/mouse virtuais: WASD, sprint, salto por borda (sem repetição ao segurar), Escape, recaptura sem salto de visão, perda de foco, bloqueio externo e ausência de dispositivos passaram. Os dispositivos foram restaurados ao terminar.
- Play Mode avançando confirmado por frameCount e playerLoopTicking. Câmera alinhada ao Eye Target com erro de posição/rotação zero na amostra; um Camera e um AudioListener.
- Captura em `Screenshots/adventure-player.png` inspecionada: área visível, cores vibrantes e sem bloom. O Console não apresentou erros de gameplay.
- Cena reaberta do disco: prefab conectado, alvos atribuídos e nenhum MonoBehaviour ausente.
- Na entrega inicial, `Tools/Validate-UnityAssets.ps1 -ChangedOnly` verificou 13 assets novos/alterados sem problemas de metas, GUIDs duplicados ou referências de script. A validação da expansão de escalada está em [[07 - Escalada e estamina]].
- A checagem completa de arquivos encontrou quatro GUIDs de scripts não resolvidos no `DefaultVolumeProfile.asset` antigo: `60f3b30c03e6ba64d9a27dc9dba8f28d`, `0fd9ee276a1023e439cf7a9c393195fa`, `5a00a63fdd6bd2a45ab1f2d869305ffd` e `74955a4b0b4243bc87231e8b59ed9140`. Todos já constam no HEAD anterior à tarefa. O asset original foi preservado; essa dívida preexistente permanece pendente. A cena e o novo perfil não têm essas referências.
- Avaliação subjetiva prolongada de conforto e desempenho em hardware-alvo permanece pendente; não foi medido jitter sob carga ou FPS sustentado de 120.

## Pausa e retorno à base

O [[11 - Menu de pausa]] captura a posição/rotação inicial do jogador em Awake e permite retornar a esse spawn sem recarregar o mapa. `AdventurePlayerMotor.ResetToPose` reposiciona a cápsula, zera velocidades/estados de travessia, restaura estamina e chama `AdventurePlayerLook.ResetLook` para nivelar a visão. O motor não simula quando `Time.timeScale` é zero, inclusive no frame de abertura da pausa.

## Pendente

Terceira pessoa jogável livre, puzzles, inventário, gamepad, remapeamento e shader toon continuam pendentes. Corpo, braços, mãos, equipamento e combate em primeira pessoa estão implementados em [[18 - Combate e party]], com malhas derivadas sem cabeça e sombra completa. A conversa e a recuperação de void usam câmeras externas com o modelo completo; ver [[12 - Personalidade e diálogos dos gatos]] e [[13 - Void, vidas e mira]].

## Relações

- [[00 - MOC]]
- [[01 - Visão geral do projeto]]
- [[02 - Cena atual]]
- [[03 - Input e controles]]
- [[04 - Base técnica]]
- [[07 - Escalada e estamina]]
