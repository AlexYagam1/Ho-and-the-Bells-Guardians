# Acabamento visual, Quadro e apresentações

Implementado em 03/12/2026 em Unity 6000.6.5f1, sem atualizar pacotes. Relacionados: [[21 - Campanha e livro]], [[22 - Tutorial guiado e colisões]], [[19 - Estilingue]], [[18 - Combate e party]] e [[16 - Apresentação, cabine e configurações]].

## Cutscenes

NarrativeStaging fornece âncoras distintas para oficina, partida, safira, templo e celebração. A Timeline continua controlando o tempo; Cinemachine enquadra panorâmica, aproximação e travelling conforme a sequência. Interlocutores formam um semicírculo, olham para quem fala e dão um pulo visual de 0,16 m por fala. Os pés são assentados no terreno; colisões não acompanham o gesto. O Desfiador possui uma cópia visual para a encenação.

Moradores próximos têm passeio suspenso e representação temporariamente oculta; companheiros e corpo do jogador também ficam ocultos, inclusive após atualizações tardias do rig. Estados são restaurados ao encerrar. Nomeplates e estado de vida do chefe não poluem o enquadramento. O título fica no alto à esquerda, separado das falas inferiores; party e moedas ficam ocultas. O cachecol cúbico amarelo foi substituído por tecido, mesa e novelo; o dourado fica reservado ao encerramento.

Ilha dos Mecanismos e Ruínas têm panorâmicas de oito segundos na primeira visita; vila e templo integram essa apresentação à abertura e ao chefe. Segurar E pula e registra a apresentação. As chaves `vista:<scenePath>` usam a lista existente de eventos do save; revisitas não repetem a sequência. Pausa suspende o tempo e o encerramento devolve o controle.

## Tutorial e mira

Mestre Linho continua ensinando e Seu Bento continua entregando o rubi. A parede tem acabamento de alvenaria; as falas explicam a escalada de paredes em geral. Ao concluir uma tarefa, a próxima explicação começa automaticamente se o mentor estiver a até quatro metros, com jogador no chão e sem bloqueios ativos; E permite repetir.

A lição de estilingue antecede o livro: Grão usa botão direito na corda, escolhe destino com o cursor e lança com clique esquerdo. Esc ou botão direito cancelam antes do lançamento. Existe um patamar de pouso na parte baixa, acessível de volta a pé. `PlayerSlingshotController.Landed(SlingshotSite)` é emitido após pouso válido e retorno da câmera, sem emissão no cancelamento/abort. O evento persistente `tutorial-slingshot` registra essa lição sem renumerar os dez índices anteriores. Tutoriais concluídos continuam concluídos; índice nove pendente passa pelo estilingue antes do livro. O void usa o ponto do exercício pendente.

A mira possui contorno escuro e visibilidade explícita por CanvasGroup, evitando depender do sinal de culling que a reconstrução do Canvas pode substituir. Sua cor configurada permanece igual. Ela aparece com controle de exploração e fica oculta em interfaces e transições correspondentes.

## Quadro, livro e áreas seguras

`Quadro` foi exportado de Mapa.blend para PartyBoard.fbx sem salvar o original. A equipe é editada somente nele, na vila: mirar e pressionar E abre câmera frontal e libera o cursor. Quatro cartazes numerados em cima, reservas embaixo. Arrastar troca ordem ou substitui opcionais; devolver um opcional aos reservas o remove. Ho e Grão não saem da equipe, não há duplicatas e são aceitos dois a quatro gatos. Confirmar aplica; Voltar/Esc descartam. Os cartazes são uGUI em World Space. Moradores e companheiros próximos não obstruem a edição.

O livro mantém início/save/continuação e informa que a equipe é organizada no Quadro. Bancada, páginas, interação e câmera foram reduzidas conjuntamente para 55% da escala anterior. Áreas seguras usam contorno arredondado translúcido com degradê vertical, sem collider; a entrada produz pulso e vocalização no grupo Gameplay. O aviso permanente de recuperação e os consoles sólidos coloridos foram retirados da apresentação.

## Geometria e geração

As faces do BonusIsland são recalculadas para fora no exportador Blender. As Ruínas e o Templo reaproveitam essa malha corrigida. BonusPlateau passou a ser um maciço conectado ao chão, com o topo na altura anterior. Pedestais usam MeshCollider, substituindo o CapsuleCollider desproporcional do cilindro primitivo. Geradores de vila, tutorial, mecanismos e campanha aplicam o acabamento. Navegação e oclusão refeitas em BaseIsland, IslandOne, IslandTwo e Temple.

## Resultados verificados

Artefatos locais: Temp/PolishValidation e Screenshots/Polish.

- 17 verificações de equipe e estilingue: limites, irmãos obrigatórios, ordem, confirmação/cancelamento, preparo, arco válido, pouso real e compatibilidade do índice nove.
- 12 verificações de encenação: eventos de drag/drop, três interlocutores, ocultação de companheiros/HUD, posição do título, remoção do cubo, pausa, pulo e restauração de controle.
- 10 verificações de tutorial/apresentações: conversa seguinte automática, primeiras visitas, eventos persistidos, revisita sem repetição e apresentação do chefe.
- 14 verificações geométricas: dez malhas com laterais externas/volume positivo e barreiras das quatro cenas sem collider. Pedestais também inspecionados no mesmo roteiro.
- Inspeção visual do Quadro em 4:3 e 16:9, livro reduzido, abertura e laterais da ilha extra/Ruínas. Seis moradores próximos ficaram ocultos durante a edição do Quadro.
- Mira observada no Play Mode com foco, controle e alpha 1; Console sem erros de compilação ao concluir as correções.

Não foi repetida a suíte extensa de campanha/modelos nem medida novamente a duração de uma partida completa. Ritmo e gosto cinematográfico continuam sujeitos à avaliação humana.

Nove arquivos de saves reais foram comparados por hash antes/depois: nenhum alterado. Perfil de teste removido da SessionState; run-in-background e auto-tick restaurados. Editor encerrado fora do Play Mode na BaseIsland.

## Mercador e correção do arraste
Ver [[24 - Mercador e contratos]]: representação única de arraste, contratos permanentes para seis gatos, Tobias como mercador e barris nas três fases.

## Impactos e travessia atualizados
Ver [[25 - Impactos e subida vertical]]. Os tipos exibidos agora são tricoteiro/utilitário. Barris admitem críticos; as âncoras passaram a exigir círculo amarelo e transporte vertical; Ruínas e sequências narrativas foram revisadas.
