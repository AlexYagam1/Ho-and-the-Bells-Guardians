# Fase 1 e joias

Relacionados: [[00 - MOC]], [[14 - Ilha base e portais]], [[18 - Combate e party]], [[19 - Estilingue]], [[16 - Apresentação, cabine e configurações]].

## Percurso e controles

`Assets/Scenes/IslandOne.unity` está incluída no Build Settings. O morador da vila associado a `Cat0` mantém seu nome editável e oferece uma conversa de entrega com um rubi flutuante. Concluir ou pular concede a joia uma única vez; interromper não concede. O rubi habilita o destino Fase 1 no portal em tempo de execução.

A ilha autorada contém dois mecanismos na área baixa. Mochila: mirar no prendedor e usar a lã pelo lado à frente do avanço; o movimento é projetado no trilho, a 3 m/s. Ambos os equipamentos: golpes por trás avançam 0,6 m; alinhamento de até 60 graus. O mesmo ataque não conta duas vezes. A peça móvel é o osso Vertical, enquanto Guia e a base permanecem fixos. Curso de 3,716814 m, calibrado pelo limite de 13,5 unidades da fonte, na escala 0,27531956.

Ao completar, cada mecanismo fica verde, emite som Gameplay e bloqueia novos movimentos. Ambos completos fazem as escadas emergirem em dois segundos. Há degraus adicionais caminháveis sobre a escada autorada; colisores são habilitados ao terminar e a navegação é atualizada em uma cópia de sessão. A escalada continua disponível.

Seis inimigos ocupam a parte elevada: seis pontos de vida, um coração por ataque, intervalo mínimo de 1,2 s. Não reaparecem durante a visita. Os dois estilingues estão disponíveis desde o início, sem consultar derrotas. A zona segura de recrutamento fica separada deles. Ataques continuam válidos durante preparação/seleção; dano não fatal não cancela; morte encerra a interação pelo fluxo existente da party.

Estilingues usam os controles de [[19 - Estilingue]]. Os pontos de lançamento ficam a aproximadamente 36,5 m um do outro, dentro dos 40 m; o intervalo entre as estruturas é cerca de 32 m. A ilha extra tem superfície de grama e laterais facetadas de terra, com safira sobre pedestal. Coleta por proximidade, giro, flutuação e brilho moderado. Ao revisitar após adquirir, permanece o pedestal identificado como concluído. Há portal de retorno à vila e recrutamento na chegada.

## Assets e persistência

`Tools/World/export_level_one.py` exporta Stone_1/2/3, Ilha 1, Escada_Ilha1 e Puzzle pull sem salvar o Blender original. Preserva armature/pesos móveis, acrescentando peso de Guia aos vértices estáticos na cópia de exportação. O manifesto `Assets/Art/World/LevelOne/level-one-source.json` registra fonte e materiais. Os três prefabs Rock0/1/2 preservam os GUIDs e transformações das instâncias, recebendo as malhas autoradas, LODs reduzidos e MeshColliders. Apoio no terreno reajustado na ilha base e no campo de testes.

Rubi, safira e esmeralda são modelos low poly próprios, com definições separadas. `GemProgress` salva apenas IDs em `gem-progress.json`, versão 1, com arquivo temporário, flush, substituição e backup. O salvamento é separado dos diálogos e da party. Apenas joias persistem entre visitas; puzzles, escadas e inimigos reiniciam. A safira registra o requisito da fase 2, cujo destino informa que está em construção, sem carregar cena inexistente. Esmeralda preparada para uso futuro.

Montagem reproduzível: menu **Ho & Grão/Montar fase 1 e joias** (`LevelOneSetup.Install`). Esse comando reconstrói a cena: não executar para preservar edições manuais posteriores. Oclusão: `PresentationOcclusionBake.Begin`, para SampleScene, BaseIsland e IslandOne. Pisos e ilha extra registrados no void e na navegação dos companheiros; escadas móveis excluídas dos oclusores estáticos.

## Conferência focada — 03/12/2026

Verificado no Unity 6000.6.5f1:

- Cena com dois puzzles, seis inimigos e dois estilingues.
- Nos dois mecanismos: avanço de 0,6 m, rejeição pela frente e de ID duplicado, lado correto para puxar, puxada até o limite e conclusão; escadas elevadas após ambos.
- Trajetórias válidas nas duas direções, com voos reais de ida e volta. Seleção mantida após perda de um coração e lançamento com inimigos ainda vivos. Receptor de dano da party aceitou golpe inimigo durante seleção, fora da área segura. Morte encerrou o uso e desassociou a corda.
- Conversa de entrega: interrupção não concedeu, conclusão normal concedeu, pular concedeu em outro perfil temporário. Safira concedida uma vez, segunda coleta rejeitada.
- Requisitos dos portais: fase 1 bloqueada sem rubi e disponível após obtê-lo; fase 2 reconheceu safira e permaneceu sem viagem para cena ausente.
- Recarregamento: dois puzzles zerados, escadas enterradas e seis inimigos vivos; safira mantida e coleta duplicada rejeitada.
- Perfil temporário: concessão idempotente, releitura e recuperação por backup após versão primária inválida.
- Inspeção visual de conjunto: `Screenshots/LevelOne/overview.png`. Bake concluído nas três cenas. Console final sem erros/avisos. Corrigida referência destruída de CinemachineBrain ao encerrar diálogo durante troca de cena.
- Os quatro arquivos reais de diálogo/party e backups conservaram SHA-256; nenhum gem-progress.json real foi criado. Não foram repetidas suítes extensas de modelos/movimento.

Ainda pendente de avaliação humana: ritmo/dificuldade do percurso completo, legibilidade dos mecanismos em jogo prolongado e equilíbrio dos grupos de inimigos. A conferência acima não substitui essa avaliação.

### Reimportação do modelo da ilha

Em 03/12/2026, IslandOne.fbx foi reexportado isoladamente do objeto Ilha 1 do Mapa.blend atualizado pelo autor e reimportado no Unity, após correção das direções das normais na fonte. Mantidos o mesmo caminho, GUID, escala e referências da cena; montagem da fase preservada. Blender original não foi salvo pelo processo. Não foram repetidas as suítes funcionais nesta reimportação.

### Reimportação dos puzzles

Em 03/12/2026, PullPuzzle.fbx foi reexportado isoladamente do conjunto Puzzle pull / Maquina de puxar do Mapa.blend atualizado pelo autor e reimportado após correção das normais na fonte. Preservados rig, pesos, escala, GUID e referências dos dois mecanismos da cena. Conferência restrita à importação e integridade das referências; sem repetir suítes funcionais e sem salvar o Blender original.

## Integração da campanha

Veja [[21 - Campanha e livro]] para o fluxo atual de Ho/Grão, livro, tutorial, save de campanha, âncoras, range e chefe. A nota registra a integração posterior e os resultados verificados; detalhes anteriores desta página podem descrever o modo de testes.
