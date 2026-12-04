# Sons e ambientação

## Conteúdo confirmado — 02/12/2026

O projeto Unity 6000.6.5f1 tem 16 WAVs originais, sintetizados de forma determinística por `Tools/Audio/create_game_sounds.py`, sem gravações ou samples externos. A seed é 6132026. Os arquivos estão em `Assets/Audio`, a 48 kHz, PCM de 16 bits na origem:

- Três saltos curtos e arredondados, três saltos duplos de dois tons e três sopros de dash.
- Quatro frases curtas de pássaros, vento estéreo de 24 segundos, folhas de 12 segundos e ressonância grave de portal de oito segundos.
- Os três ambientes são periódicos para loop. Os efeitos têm ataque/release para reduzir estalos. `sound-manifest.json` registra duração, pico e RMS; o maior pico nos arquivos de origem é −3,35 dBFS. Isso não é uma medição de loudness integrado do jogo.

## Integração e eventos

`MovementSounds.asset` relaciona as três famílias de efeitos e o grupo SFX do mixer. `MovementAudio` assina eventos de `AdventurePlayerMotor`, `CatNpcAirTraversal` ou `ShowcaseCircuit`, sem consultar continuamente a fase da animação.

- Um salto aceito no chão ou salto para fora da parede emite `Jump`.
- O segundo impulso aéreo emite `DoubleJump` e `Dash`. O dash é o impulso aéreo já existente; não foi criado um novo comando de movimento.
- Um terceiro salto rejeitado, uma queda livre ou a repetição do mesmo clip não disparam efeitos.
- Cada ator usa quatro AudioSources reaproveitadas, sem criar vozes em runtime. Variações não se repetem imediatamente e têm pitch de 0,96–1,04 e pequena variação de ganho.
- Jogador: áudio 2D. NPCs e cabine: áudio 3D, rolloff linear de 2 a 28 m, sem Doppler. Acima de 28 m da câmera, o evento não ocupa uma voz. O pool ignora um evento se todas as vozes estiverem ocupadas.

Os quatro prefabs de gatos, o prefab do jogador e as instâncias de SampleScene/BaseIsland recebem a configuração. A troca de rig entre mochila e agulha ocorre dentro do Visual; as fontes de movimento ficam na raiz do ator e sobrevivem à troca.

## Ambiente e mixagem

`Island Soundscape` existe uma vez em SampleScene, BaseIsland e MainMenu. `IslandAmbience` inicia as camadas com fade de dois segundos e offsets de reprodução diferentes:

- Vento 2D contínuo; mais baixo no menu inicial.
- Folhas 3D junto à GreatTree na base; referência ambiente em (−6, 3, 8) nas outras cenas. Alcance de 10 a 75 m.
- Portal 3D junto à entrada, de 2 a 18 m; desativado no menu, que não tem portal.
- Pássaros ocasionais a cada 7–17 segundos, em direções variadas próximas da câmera. No menu o intervalo é 12–22 segundos e o volume é menor. O primeiro canto começa depois de 4–9 segundos.

O `IslandAudio.mixer` tem Master (−3 dB), SFX (−4 dB) e Ambience (−9 dB). Todas as fontes passam por esses grupos. As configurações do menu inicial e da pausa oferecem **Ambiente** e **Gameplay**, de 0% a 100%, com porcentagem visível e efeito imediato. Ambiente controla vento, pássaros, folhas e portal; Gameplay controla saltos, dash e futuros SFX roteados ao grupo SFX.

`AudioVolumeSettings`, junto a cada Island Soundscape, aplica os parâmetros expostos `AmbienceVolume` e `GameplayVolume` após Start e quando `GamePreferences.Changed` dispara. O volume usa curva perceptiva (ganho proporcional ao quadrado do slider): 100% mantém o mix anterior, e 0% leva o grupo a −80 dB. O ducking de diálogo continua separado e não sobrescreve a escolha do usuário.

`GamePreferences` salva `HoGrao.Presentation.v1.ambienceVolume` e `HoGrao.Presentation.v1.gameplayVolume` em PlayerPrefs ao fechar a tela. Ambos começam em 100% quando ainda não há preferência. Restaurar padrões também os devolve a 100%. `AudioSettingsSetup.Install` atualiza os controles e o vínculo ao mixer nas três cenas, sem reinstalar a ambientação.

Diálogo e seleção do portal reduzem as camadas ambientais gradualmente a 45% do nível normal, sem alterar o ganho do grupo. A pausa existente usa `AudioListener.pause`; as fontes respeitam essa opção e os agendamentos ambientais usam tempo de jogo. As fontes pertencem às cenas, sem DontDestroyOnLoad, e são encerradas ao sair.

## Ferramentas e validação

- **Ho & Grão/Instalar sons e ambientação** executa `GameAudioSetup.Install`. Reconfigura os imports, o mixer, os prefabs e as três cenas. Sons curtos usam PCM/DecompressOnLoad; loops ambientais usam Vorbis/Streaming. Apenas vento preserva estéreo.
- `Tools/Audio/ValidateGameAudio.cs`: **53 verificações** de cenas/importação e **13 em Play Mode** passaram. Cobrem referências, listener único, grupos, variações, pools, impulsos aceitos/rejeitados, pausa/retomada e descarte de gato distante. Relatórios em `Temp/AudioValidation`.
- `Tools/Audio/ValidateAudioSettings.cs`: **18 verificações de cenas e 14 em Play Mode** passaram para os controles de volume, cobrindo limites, referências, independência, mudo, resposta do mixer durante pausa, porcentagens, persistência, reabertura e restauração. As preferências originais foram restauradas após o teste.
- Menu inicial observado em Play Mode com vento/folhas em reprodução, portal inativo e canto de pássaro já disparado. A ilha base também foi carregada para conferir as três camadas e os cinco atores de movimento.
- Durante a alternância das cenas o GPU Resident Drawer registrou 20 erros de BatchDrawCommand/IDs de malhas. Os MeshFilters da SampleScene foram conferidos sem referências ausentes. O cache do drawer foi reconstruído pelo método `Reinitialize` da versão instalada, sem alterar assets de renderização; não surgiram novos erros após reconstrução/repaint. As mensagens anteriores continuam no histórico do Console. Recorrência em outras transições ainda não foi investigada; não houve erro de áudio correspondente.
- Uma prévia de oito segundos com vento, saltos e dash fica em `Screenshots/Audio/sounds-preview.wav`. É uma montagem de revisão, não um arquivo de gameplay.
- Ainda depende de escuta do usuário em seu equipamento para confirmar preferência de timbre e balanço; não foi feita calibração perceptiva em fones/caixas nem medição LUFS de uma sessão completa.
- Foram consultadas as referências Unity `unity-cli.md` e `playmode-verification-loop.md`, além da skill local `audio-design` e das APIs de áudio da versão 6000.6.

## Relações

- [[00 - MOC]]
- [[06 - Player e câmera]]
- [[08 - Gatos NPCs]]
- [[09 - Pulos e parkour elevado]]
- [[11 - Menu de pausa]]
- [[14 - Ilha base e portais]]
- [[16 - Apresentação, cabine e configurações]]

## Integração da campanha

Veja [[21 - Campanha e livro]] para o fluxo atual de Ho/Grão, livro, tutorial, save de campanha, âncoras, range e chefe. A nota registra a integração posterior e os resultados verificados; detalhes anteriores desta página podem descrever o modo de testes.


## Créditos de homenagem

O livro inicial inclui a opção Créditos. Ver [[28 - Créditos e homenagem a Ho e Granulado]] para depoimento, fotografias, melodia no grupo Ambiente, controles e tempos. A homenagem não altera o progresso da campanha.
