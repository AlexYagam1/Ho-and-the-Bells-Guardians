# MOC do projeto

Índice principal do second brain de **Ho and the Bells Guardians**. As notas descrevem o estado confirmado do repositório e apontam lacunas sem presumir funcionalidades.

## Visão geral

- [[31 - Build Windows]] — executável Windows x64 em Builds/Windows; compilação concluída sem executar jogo ou testes.

- [[01 - Visão geral do projeto]] — identidade do projeto e estado atual.
- [[04 - Base técnica]] — versão do Unity, renderização, pacotes e organização.
- [[05 - Skills de desenvolvimento]] — skills de agente disponíveis e compatibilidade.

## Conteúdo do jogo

- [[30 - Capturas de gameplay]] — gravações Radeon, 12 GIFs curtos e clipes pela câmera normal do jogo, com índice e originais separados.

- [[29 - GDD resumido]] — GDD não comercial em Markdown para Notion e High Concept no modelo Word UNICAP, com referências visuais em aberto.

- [[28 - Créditos e homenagem a Ho e Granulado]] — depoimento em letreiro, seis fotos, melodia original e acesso pelo livro do menu inicial.

- [[27 - Baltazar e encenação no piso da arena]] — marcas de encenação independentes da gaiola, nome do gigante redimido e morador permanente após os créditos.

- [[26 - Coliseu e batalha dos três guizos]] — arena circular, alavancas de lã, gaiola de bombas, agulhada marcada, invocações e supergrito; vitória por três explosões.

- [[25 - Impactos e subida vertical]] — tricoteiros/utilitários, críticos e arco da direita para a esquerda sem rastro 2D, círculos amarelos, Ruínas com acesso único e novas transições narrativas.

- [[24 - Mercador e contratos]] — correção do arraste, Tobias com contratos permanentes, gatos bloqueados e 40 barris nas fases.

- [[23 - Acabamento visual e Quadro]] — edição por cartazes, apresentações das ilhas, cutscenes encenadas, estilingue com Linho e geometria corrigida.

- [[22 - Tutorial guiado e colisões]] — Mestre Linho na parte baixa, reconhecimento por eventos, retomada por estação e colisões reais das dez casas.

- [[21 - Campanha e livro]] — campanha linear, Ho e Grão, tutorial, livro com tinta nas páginas, casas adicionais apoiadas no platô, save/checkpoints, ruínas, âncoras, inimigo range e Desfiador com três etapas; 60 verificações focadas aprovadas.

- [[20 - Fase 1 e joias]] — mecanismos de trilho, escadas emergentes, seis inimigos, estilingues livres e progressão persistente por rubi/safira.

- [[19 - Estilingue]] — interação exclusiva da agulha, corda deformável, seleção de destino em setor de 60° e voo de até 40 m; 29 verificações focadas e inspeção visual concluídas.
- [[18 - Combate e party]] — ataques, mortes próprias de mochila/agulha na equipe e inimigos, grab de 25 m com alcance tracejado, retratos horizontais, recrutamento, arena, barris e corpo em primeira pessoa; ajustes conferidos no Editor.
- [[17 - Sons e ambientação]] — saltos, salto duplo/dash com variações, vento, pássaros, folhas e portal, mixer, pausa e volumes independentes de Ambiente/Gameplay nas configurações.
- [[16 - Apresentação, cabine e configurações]] — gatos texturizados no Unity, rigs próprios de mochila e agulha, cabine com circuito e seletor, ambientação, portais, skybox, culling, conforto e mira; Hit integrado ao combate.
- [[15 - Texturas cartoon dos gatos]] — fontes Blender com UVs corrigidos, cinco paletas com cinzas azulados e pintura simplificada, bigodes uniformes e prévias.
- [[14 - Ilha base e portais]] — ilha do Blender, casas atualizadas com faces corrigidas, vila no topo com rampa livre, quatro NPCs e portal na cavidade da árvore com seis relíquias/destinos.
- [[13 - Void, vidas e mira]] — queda por ilha, retorno seguro com piscar translúcido e movimento em terceira pessoa, sete vidas com corações contornados, Continuar e ponto de mira.
- [[10 - Menu inicial]] — cenário diurno, título Ho & Grão, seleção de modo e entrada no mapa de testes.
- [[11 - Menu de pausa]] — Esc, retomada, retorno ao spawn e ao menu inicial.
- [[12 - Personalidade e diálogos dos gatos]] — nomes editáveis, interação pela mira com alcance/obstáculos, câmera de ombro e instruções salvas.
- [[02 - Cena atual]] — SampleScene e acesso aos distritos de escalada, parkour, escadas e pulo duplo.
- [[03 - Input e controles]] — mapas, ações e bindings configurados.
- [[06 - Player e câmera]] — ponto de spawn, câmera em primeira pessoa e validação.
- [[07 - Escalada e estamina]] — agarre com W durante saltos, transição para patamares e testes em peças de faces mistas.
- [[08 - Gatos NPCs]] — quatro modelos animados com mochilas, passeio autônomo e visitas às escadas.
- [[09 - Pulos e parkour elevado]] — controle aéreo livre do jogador, dash frontal dos NPCs e circuitos com vãos ampliados e quedas longas.

## Grafo

```mermaid
graph TD
    MOC[ MOC do projeto ] --> P[ Visão geral do projeto ]
    MOC --> TEC[ Base técnica ]
    MOC --> SKILLS[ Skills de desenvolvimento ]
    MOC --> CENA[ Cena atual ]
    MOC --> MENU[ Menu inicial ]
    MENU --> CENA
    MENU --> INPUT
    MOC --> PAUSA[ Menu de pausa ]
    PAUSA --> MENU
    PAUSA --> PLAYER
    PAUSA --> INPUT
    MOC --> DIALOGO[ Personalidade e diálogos dos gatos ]
    DIALOGO --> GATOS
    DIALOGO --> PLAYER
    DIALOGO --> PAUSA
    MOC --> INPUT[ Input e controles ]
    MOC --> PLAYER[ Player e câmera ]
    MOC --> VOID[ Void, vidas e mira ]
    MOC --> BASE[ Ilha base e portais ]
    BASE --> CENA
    BASE --> PLAYER
    BASE --> GATOS
    BASE --> VOID
    VOID --> PLAYER
    VOID --> PAUSA
    VOID --> GATOS
    MOC --> CLIMB[ Escalada e estamina ]
    MOC --> GATOS[ Gatos NPCs ]
    MOC --> TEXTURAS[ Texturas cartoon dos gatos ]
    MOC --> APRESENTACAO[ Apresentação e configurações ]
    APRESENTACAO --> TEXTURAS
    APRESENTACAO --> BASE
    APRESENTACAO --> PLAYER
    MOC --> AUDIO[ Sons e ambientação ]
    MOC --> COMBATE[ Combate e party ]
    COMBATE --> AUDIO
    COMBATE --> PLAYER
    COMBATE --> BASE
    AUDIO --> PLAYER
    AUDIO --> PULOS
    AUDIO --> BASE
    AUDIO --> PAUSA
    TEXTURAS --> GATOS
    TEXTURAS --> DIALOGO
    GATOS --> CENA
    GATOS --> TEC
    MOC --> PULOS[ Pulos e parkour elevado ]
    PULOS --> GATOS
    PULOS --> PLAYER
    PULOS --> CENA
    CLIMB --> PLAYER
    CLIMB --> INPUT
    CLIMB --> CENA
    PLAYER --> CENA
    PLAYER --> INPUT
    PLAYER --> TEC
    P --> CENA
    P --> TEC
    SKILLS --> TEC
    SKILLS --> INPUT
    CENA --> TEC
    CENA --> CLIMB
    INPUT --> TEC
    INPUT --> CENA
```

## Como manter

Consulte esta página como ponto de entrada. Ao acrescentar uma nota, ligue-a aqui e a pelo menos uma nota relacionada. Veja também as instruções em [[../../AGENTS|AGENTS.md]].
