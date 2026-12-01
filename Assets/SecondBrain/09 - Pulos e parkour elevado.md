# Pulos e parkour elevado

## Configuração compartilhada

`Assets/Settings/AirImpulse.asset` é um `AirImpulseSettings`, usado pelo jogador e pelos quatro gatos. Valores configurados:

| Parâmetro | Valor |
|---|---|
| Gravidade | 20 m/s² |
| Altura do primeiro pulo | 1,2 m |
| Ganho vertical do segundo impulso | 0,35 m |
| Velocidade frontal após segundo impulso — gato | 6,5 m/s |
| Velocidade aérea controlada por input após segundo impulso — jogador | 8 m/s |
| Velocidade inicial do deslizamento no pouso | 4 m/s |
| Duração do deslizamento | 0,35 s |

O segundo impulso redefine a velocidade vertical e substitui a velocidade horizontal normal, sem somar sprint. Nos NPCs, ele fixa a direção frontal. No jogador, segue WASD e a orientação atuais a cada passo; soltar o input interrompe o movimento horizontal no ar, sem dash automático. O deslizamento desacelera linearmente e, em piso plano sem obstáculo, percorre 0,7 m quando há direção. O jogador pode guiá-lo com input; ao soltar, conserva a última direção. Um impulso puramente vertical não inventa deslizamento frontal. Paredes podem interrompê-lo. Não há terceiro impulso aéreo; a disponibilidade volta ao pousar ou ao completar uma subida de borda válida.

O jogador continua em primeira pessoa, sem corpo animado. Espaço no chão inicia o pulo; um novo acionamento no ar executa o impulso. Durante impulso e deslizamento não inicia escalada nem mantle. Perder o controle ou desativar o motor limpa o impulso; a gravidade continua atuando.

## Animações dos gatos

O FBX é reexportado do `ProtaCat.blend` sem salvar alterações no original. Os sete clipes estão a 24 FPS:

| Clip de origem | Frames autorados | Estado no Animator | Loop |
|---|---|---|---|
| 01_Idle | 1–48 | Idle | Sim |
| 02_Walk | 1–48 | Walk | Sim |
| 03_Run | 1–48 | Run | Sim |
| 04.0_Jump | 1–16 | Jump | Não |
| 04.1_FallJump | 1–24 | FallJump | Sim |
| 05.0_DoubleJump | 1–16 | DoubleJump | Não |
| 05.1_FallDoubleJump | 1–18 | FallDoubleJump | Sim |

As fases aéreas acompanham a velocidade vertical e o segundo impulso, sem esperar o fim de um clip para mudar a física. A fase de deslizamento segura a pose final de `FallDoubleJump` e depois retorna a Idle/locomoção. Root motion permanece desligado. O GUID de `CatLocomotion.controller` foi preservado.

## Travessia e reserva

- `CatNpcWander` conduz até a decolagem com NavMeshAgent. Após três destinos comuns, alterna escada, pulo simples, outra escada e pulo duplo, com início da sequência distribuído entre os gatos.
- `CatParkourRoute` guarda decolagem, chegada, collider de pouso, tipo de pulo e reserva de um visitante por circuito.
- `CatNpcAirTraversal` desliga o agente, liga o CharacterController e integra gravidade e deslocamento com colisões. O segundo impulso dos NPCs acontece aproximadamente 0,32 s após a decolagem.
- O apoio visual por raycast de locomoção fica suspenso no ar. Ao pousar e concluir o deslizamento, a cápsula desliga e o agente retoma o controle, com sincronização limitada a 0,3 m da posição efetivamente atingida.
- Chegar ao chão errado ou bater durante o salto não conta como sucesso. O NPC retorna à navegação no piso alcançado; se não houver recuperação local em 8 s, volta explicitamente ao checkpoint de decolagem com falha registrada. Cancelar/desativar uma travessia também registra falha, restaura o agente e libera a reserva.

```mermaid
flowchart TD
    PASSEIO[Passeio no NavMesh] --> RESERVA[Reservar circuito]
    RESERVA --> APROX[Aproximar da decolagem]
    APROX --> AR[CharacterController: pulo e gravidade]
    AR --> DUPLO[Impulso opcional para frente]
    AR --> POUSO[Pouso com colisão]
    DUPLO --> POUSO
    POUSO --> SLIDE[Deslize após pulo duplo]
    SLIDE --> NAV[Retomar NavMesh e liberar reserva]
    POUSO --> NAV
    NAV --> PASSEIO
```

## Localização dos circuitos

Na `SampleScene`, continue ao norte dos distritos existentes. `Cat NPC Demo/Elevated Cat Parkour` ocupa o novo piso de recuperação entre Z=48 e Z=84.

- **Pulo simples, X=-7:** rampa de entrada entre Z=50 e Z=59, partida a 6 m, vão de 2,4 m e chegada a 3,5 m. A velocidade inicial é 3,4 m/s. O pico chega a aproximadamente 7,2 m, permitindo observar cerca de 3,7 m de descida até o pouso.
- **Pulo duplo, X=7:** partida a 6 m, vão de 5,5 m e chegada a 3,2 m. A velocidade inicial é 2,8 m/s; o segundo impulso frontal dos NPCs permite cruzar o vão. O pico chega a aproximadamente 7,54 m, com cerca de 4,34 m de descida até o pouso. Sem o segundo impulso, o gato não cruza esse vão.
- Ambas as chegadas têm plataformas largas e rampas de saída até o piso. Placas identificam os testes. Os circuitos antigos foram preservados.
- O menu `Tools > Ho and the Bells > Configure Cat NPCs` atualiza clips, prefabs, configuração do jogador, circuitos e bake de navegação. As malhas das rampas e os dados de navegação são assets persistidos.

## Validações desta atualização

- Sete clips importados, com duração correspondente aos intervalos autorados e loops corretos; entradas e saídas dos circuitos conectadas à navegação.
- Oito travessias dirigidas, quatro modelos × dois circuitos, concluídas sem falha, em `Time.timeScale=1`; as fases e clips ativos foram registrados. Nas plataformas ampliadas, a queda simples durou aproximadamente 0,60–0,61 s e a queda após impulso duplo 0,65–0,67 s, com descidas de aproximadamente 3,7 m e 4,34 m. O teste exige pelo menos 0,5 s na fase de queda e 3,5 m de descida.
- Oito visitas usando o agendamento e a aproximação reais de `CatNpcWander`, iniciadas na plataforma para tornar o teste curto: todas concluídas sem falha de caminho ou de travessia. O acesso desde o piso de recuperação foi verificado por cálculo de caminho.
- Teto, parede durante salto, parede no deslizamento e desativação no ar: resultados esperados confirmados, incluindo retomada de navegação e contagem de falha sem falso sucesso.
- Jogador: caminhada, corrida, salto simples, ganho vertical limitado, mudança de WASD e yaw durante o impulso, soltura do input, ausência de dash automático, diagonal normalizada, sprint sem soma, direção do deslize, rejeição de terceiro acionamento e cancelamento por controle passaram a 30/60/120 Hz; parede, teto, degraus e rampa também passaram.
- Regressão de escadas: os quatro modelos completaram subida e descida nas duas escadas, sem falha de caminho nas oito verificações, em velocidade normal.
- Regressão do jogador: movimento e pulo duplo a 30/60/120 Hz, custos/recuperação de estamina, salto da parede, esgotamento, mantle com bloqueios, agarre no ar, ambas as peças de escalada, aura e capacidade de estamina passaram. Os testes antigos foram atualizados para medir o novo impulso e manter a cobertura de escalada independente dele.
- Scripts de teste ficam em `Tools/Cats`; relatórios e imagens em `Temp/CatValidation`. A imagem é evidência visual, não substitui os contadores e estados de movimento.
- A checagem global de referências encontrou quatro referências de scripts ausentes em `Assets/Settings/DefaultVolumeProfile.asset`, anteriores a esta tarefa: o perfil e os arquivos de versões de pacotes estão idênticos ao HEAD original. Não foram alterados para corrigir este problema independente. Ver [[04 - Base técnica]].
- Estado final salvo: quatro NPCs com mochilas e duas rotas de parkour por instância, dois circuitos com navegação de entrada/saída, rampas e NavMesh persistidos, configuração compartilhada atribuída ao jogador e aos prefabs. Nenhum componente de script ausente nos gatos. Compilação e Console atuais sem erros ou avisos; Editor fora de Play Mode e atualização forçada desligada. Os testes desta atualização usaram velocidade normal.

## Relações

- [[08 - Gatos NPCs]] — modelos, mochilas e passeio.
- [[06 - Player e câmera]] e [[03 - Input e controles]] — jogador.
- [[07 - Escalada e estamina]] — interação com escalada e mantle.
- [[02 - Cena atual]] e [[00 - MOC]] — mapa e índice.
