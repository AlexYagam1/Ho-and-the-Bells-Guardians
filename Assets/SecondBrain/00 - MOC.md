# MOC do projeto

Índice principal do second brain de **Ho and the Bells Guardians**. As notas descrevem o estado confirmado do repositório e apontam lacunas sem presumir funcionalidades.

## Visão geral

- [[01 - Visão geral do projeto]] — identidade do projeto e estado atual.
- [[04 - Base técnica]] — versão do Unity, renderização, pacotes e organização.
- [[05 - Skills de desenvolvimento]] — skills de agente disponíveis e compatibilidade.

## Conteúdo do jogo

- [[14 - Ilha base e portais]] — ilha do Blender, casas atualizadas com faces corrigidas, vila no topo com rampa livre, quatro NPCs e portal na cavidade da árvore com seis relíquias/destinos.
- [[13 - Void, vidas e mira]] — queda por ilha, retorno seguro com piscar translúcido e movimento em terceira pessoa, sete vidas com corações contornados, Continuar e ponto de mira.
- [[10 - Menu inicial]] — cenário diurno, título Ho & Grão, seleção de modo e entrada no mapa de testes.
- [[11 - Menu de pausa]] — Esc, retomada, retorno ao spawn e ao menu inicial.
- [[12 - Personalidade e diálogos dos gatos]] — nomes editáveis, interação por proximidade, câmera de ombro e instruções salvas.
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
