# Void, vidas e mira

## Comportamento implementado — 01/12/2026

Cada integrante da party começa a sessão com sete corações próprios, preservados entre cenas. Void retira um coração do controlado; aterrissagens altas não causam dano. Ataques inimigos também retiram um coração. Ao zerar, o gato fica indisponível por 30 segundos e o controle passa a outro disponível; derrota coletiva abre Continuar. Cura reservada, áreas seguras e composição estão em [[18 - Combate e party]]. Os quatro gatos da vila continuam invulneráveis e com recuperação de parkour independente; ver [[08 - Gatos NPCs]] e [[09 - Pulos e parkour elevado]].

Na `SampleScene`, `Void and Life System` reúne a ilha de teste, câmera e HUD. `Test Island Void` tem limite inicial Y = -5, lista de colliders de apoio e `Safe Island Spawn`. Novas ilhas precisam de um `VoidIsland`, seus próprios apoios, spawn seguro e altura de void. O jogador troca de ilha ao apoiar-se em um collider pertencente a ela; mantém a referência durante saltos e quedas.

## Retorno seguro e câmera

`PlayerSafeGround` guarda até 64 poses, amostradas a cada 0,15 s e espaçadas em pelo menos 0,25 m. Cada pose exige cápsula livre, chão estático caminhável e oito apoios ao redor, além do raio da cápsula com margem de 0,45 m. A altura dos apoios pode variar até 0,18 m. Isso rejeita beiradas, apoios estreitos e lugares bloqueados.

Ao sair do chão, registra a origem da queda. O retorno escolhe a pose segura da mesma ilha mais próxima dessa origem, validada novamente no momento do uso. Sem histórico válido, usa o spawn seguro da ilha, também validado. Se até o spawn ficar inválido, abre Continuar sem teleportar para dentro da geometria.

`PlayerVoidRecovery` coordena dano, bloqueio de comandos e transições; `VoidCameraRig` cuida do enquadramento substituível da queda. O gato cai por 0,8 s enquanto a câmera sobe 3 m, a tela escurece em 0,45 s, o motor aplica `ResetToPose` e a câmera muda sob o preto. O fade de volta dura 0,45 s. O gato fica visível em terceira pessoa e alterna aparência normal/cinza a cada 0,15 s por 2 s. Ao terminar, há blend de 0,35 s para primeira pessoa, como nos diálogos. Ver [[06 - Player e câmera]] e [[12 - Personalidade e diálogos dos gatos]].

Desde 02/12/2026, após o fade de volta, o piscar permite movimentação, corrida, salto e rotação pelo mouse em terceira pessoa enquanto ainda houver vidas. A câmera acompanha o gato e o Animator recebe velocidade e estado aéreo do motor. A permissão continua durante o blend para primeira pessoa, evitando uma parada ao terminar o piscar. `AdventurePlayerInput.RecoveryAllowsMovement` libera os comandos mantendo `RecoveryActive`, a invulnerabilidade e os bloqueios de diálogo e portal. A mira continua escondida durante a recuperação.

O bloqueio de recuperação é independente do bloqueio de pausa: retomar a pausa preserva a permissão da fase atual. Queda e fades continuam bloqueados; o piscar com vidas permite movimento. A última vida mantém o motor suspenso até Continuar. Pausa congela os tempos e a movimentação. Voltar à base pela pausa cancela os efeitos, retorna ao spawn inicial e preserva as vidas atuais. Ver [[11 - Menu de pausa]].

## Vida e HUD

`CatHealth` oferece sete vidas máximas, `TakeDamage(DamageCause)`, eventos `Damaged`, `LivesChanged`, `Depleted`, restauração completa e proteção de recuperação. As causas são `Void` e `Common`. Não há fonte de dano comum no mapa; a API permite integrar uma futuramente.

`PlayerDamageHud` recebe eventos de dano; no void, a apresentação espera o retorno. Corações aparecem em baixo à esquerda, o ocupado mais à direita se divide em duas metades que giram e caem em fade por 0,7 s. Os restantes ficam por 2 s e desaparecem em 0,4 s. Danos comuns aceitos em sequência entram em fila e disparam vermelho de tela inteira, com opacidade máxima 0,65 por 0,35 s. A recuperação do void rejeita danos repetidos.

uGUI: corações desenhados por `HeartGraphic`, fades por `CanvasGroup`, Canvas de referência 1920×1080 e safe area dinâmica. Aparência e tempos são editáveis nos componentes.

### Contorno e transparência — 02/12/2026

Os corações têm contorno preto de 2 unidades na referência do Canvas, editável em `HeartGraphic`. O contorno acompanha a silhueta externa, sem riscar a junção central do coração inteiro, e desaparece junto com as metades durante o fade.

Nos pulsos cinza, o gato e a mochila usam opacidade de 80%, editável em `VoidCameraRig.blinkOpacity`. O efeito usa cópias temporárias dos materiais URP/Lit com alpha blending; reduzir só o alpha dos materiais opacos não produz transparência. Entre pulsos, no cancelamento e ao retornar à primeira pessoa, restaura os materiais e blocos de propriedades originais. As cópias são reutilizadas e destruídas com o rig; os materiais compartilhados com os NPCs permanecem intactos.

Validado no Unity 6000.6.5f1: compilação sem erros/warnings, inspeção visual em 1920×1080 (`Screenshots/void-outline-transparency.png`), alpha 0,8 nos três renderers ativos e restauração dos materiais originais. Vinte alternâncias mantiveram apenas três cópias temporárias de material. O cancelamento encerrou a recuperação e liberou o bloqueio de input.

## Continuar e mira

Desde 02/12/2026, Voltar à base carrega a cena real `BaseIsland`, com sete vidas após derrota. Os portais também restauram sete vidas, enquanto o retorno pela pausa preserva a quantidade atual. A base tem void próprio em Y=-32. Ver [[14 - Ilha base e portais]].

Ao perder a última vida, termina a apresentação do dano e abre `Continue Menu Canvas`: Reiniciar fase, Voltar à base ou Menu principal. O menu pausa gameplay e áudio, libera cursor e seleciona o primeiro botão. Reiniciar recarrega a fase atual; voltar à base usa `BaseIsland`. Ambos começam uma nova tentativa com sete vidas. O destino da base é configurável. O menu principal usa `MainMenu`. Ver [[02 - Cena atual]] e [[10 - Menu inicial]].

`PlayerCrosshair` desenha um ponto central de diâmetro 5 na referência 1920×1080, branco por padrão. Só aparece com controle em primeira pessoa; desaparece em diálogos, pausa, recuperação e Continuar. A cor é escolhida nas configurações e persistida por `GamePreferences`; `SetAppearance` continua disponível para visibilidade e tamanho. Não há persistência de vidas. Ver [[16 - Apresentação, cabine e configurações]].

```mermaid
flowchart TD
    J[Gameplay em primeira pessoa] --> V[Abaixo do void da ilha]
    V --> D[Perde uma vida e bloqueia comandos]
    D --> C[Câmera sobe observando a queda]
    C --> F[Fade preto e retorno seguro]
    F --> B[Fade de volta, gato cinza piscando e coração partido]
    B --> L{Ainda tem vidas?}
    L -->|Sim| Z[Zoom para primeira pessoa]
    Z --> J
    L -->|Não| M[Continuar]
    M --> R[Reiniciar fase / base com sete vidas]
    M --> P[Menu principal]
    R --> J
```

## Validação

- Compilação no Unity 6000.6.5f1 sem erros ou warnings novos.
- Suíte de integração com 32 verificações: perda única por queda, invulnerabilidade dos quatro NPCs, rejeição de poses bloqueadas/sem apoio, aterrissagem alta sem dano, fila de dano comum, fades, pausa, retorno próximo da borda, fallback com histórico vazio, sete perdas, Continuar e os três destinos passaram.
- As suítes existentes de movimento/input e escalada/estamina passaram, incluindo passos de 30/60/120 Hz. Conversa iniciou com modelo visível e retornou normalmente à primeira pessoa.
- Inspeção da Game View em 1920×1080 e 2560×1080: gato cinza, coração partido, HUD ancorado, mira central de diâmetro 5, flash vermelho de tela inteira e menu Continuar. Capturas em `Screenshots/void-*.png`; são imagens de revisão, não assets de gameplay.
- Teste adicional confirmou histórico vazio com retorno ao spawn seguro. Avaliação prolongada em hardware-alvo permanece pendente.
- Revisão de descarregamento: a câmera e o visual podem ser destruídos antes do jogador. A limpeza verifica referências e marca o rig como encerrado antes de restaurar os objetos restantes.
- Após a correção de limpeza, as 32 verificações foram repetidas, incluindo os três destinos e a saída de Play Mode, sem novas entradas de erro no Console. `Tools/Validate-UnityAssets.ps1 -ChangedOnly` verificou 23 assets sem problemas de metas, GUIDs ou referências de scripts.
- `Assets/Editor/PlayerVoidValidation.cs` contém validação exclusiva do Editor; não acrescenta fontes de dano ao mapa.

## Validação do movimento durante o piscar — 02/12/2026

Compilação sem erros ou avisos; 37 verificações de `PlayerVoidValidation` passaram a partir da `SampleScene`, incluindo deslocamento real da cápsula em terceira pessoa, pausa durante o piscar, retorno à primeira pessoa e motor bloqueado na derrota. A validação de input passou com teclado/mouse virtuais: movimento e visão aceitos no piscar, comandos bloqueados antes dele e pela pausa. A suíte usa pontos de queda da zona de testes; iniciá-la na base não valida a proximidade desses pontos. O verificador estático da skill sinalizou quatro referências do perfil de Volume; o Unity carregou todos os componentes desse perfil e resolveu seus scripts nos pacotes URP/Core, sem componentes ausentes.

Checagem do projeto: 60 assets novos/alterados e 176 GUIDs, sem problemas de metas ou referências; Console sem novas entradas de erro.

## Relações

- [[00 - MOC]]
- [[06 - Player e câmera]]
- [[08 - Gatos NPCs]]
- [[11 - Menu de pausa]]
- [[12 - Personalidade e diálogos dos gatos]]
