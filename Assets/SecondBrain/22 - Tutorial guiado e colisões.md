# Tutorial guiado e colisões

Implementado em 03/12/2026 na BaseIsland. Substitui o treino antigo descrito em [[21 - Campanha e livro]]. Relacionados: [[14 - Ilha base e portais]], [[12 - Personalidade e diálogos dos gatos]], [[18 - Combate e party]] e [[13 - Void, vidas e mira]].

## Percurso e diálogo

Mestre Linho tem personalidade própria, nome editável e pelagem branca. O percurso fica na parte baixa, entre a chegada e a vila; a passagem central continua livre. O mentor caminha entre estações e aguarda quando o jogador se afasta. E, mirando nele, repete a explicação pelo diálogo existente. A prática mantém controle livre e as confirmações aparecem perto dele com vocalização. Foram removidos o treino atrás da colina e as instruções superiores; o livro permanece na vila.

A sequência preserva os índices salvos: olhar/andar, correr, saltar, pulo duplo/dash, escalar, trocar irmãos, acertar boneco, puxar trilho, aterrissar pela âncora, abrir livro. O mentor retoma a estação pendente; a recuperação de void usa o ponto seguro do exercício. O rubi permanece disponível após o livro.

PartyController.SwitchCompleted informa IDs anterior e atual somente após a transferência manual terminar, incluindo o fade. TutorialMentor aceita Ho/Grão apenas na etapa e estação corretas. Trocas bloqueadas e automáticas não contam. RailPuzzle.Pulled informa movimento efetivo; YarnAnchorFlight.Landed informa pouso válido. Pressionar ou lançar sem sucesso não conclui essas lições. O trilho de prática reinicia para evitar bloqueio por manipulação antecipada.

## Vila

Cat0, Cat1, Cat2 e Cat3 exibem Seu Bento, Amora, Tobias e Íris. IDs, recompensas e referências permanecem iguais. As seis casas originais e quatro adicionais usam MeshCollider estático não convexo nas malhas, sem caixas envolventes. Fundações reais permanecem. Geradores atualizados para preservar essa configuração. Navegação dos tipos de agente e oclusão da BaseIsland refeitas.

## Conferência focada

Resultados em Temp/GuidedTutorial (artefatos locais):
- 27 verificações do fluxo: retomada na troca, repetição, ações fora de etapa/estação, rejeição de troca automática/bloqueada, troca manual após fade, golpe, puxada real, pouso, livro e rubi disponível.
- 8 verificações iniciais: caminhada/olhar, corrida, salto, segundo salto, escalada, perda de um coração e retorno ao exercício após void sem avançar etapa.
- 12 verificações de casas: dez construções sem caixas, colisão em paredes/telhados, dez cantos vazios livres e fundações preservadas.
- Dez estações amostradas no NavMesh com caminhos completos entre elas.
- Nove arquivos de saves reais mantiveram os hashes; testes usaram perfil temporário.

Não foi repetida a suíte extensa da campanha ou dos modelos. A entrega completa do rubi já existente não foi reexecutada: nesta tarefa foi conferida sua disponibilidade após o livro. A duração do novo tutorial ainda depende de uma partida humana.

## Acabamento e edição de equipe atualizados
Ver [[23 - Acabamento visual e Quadro]]. A edição saiu do livro e agora acontece somente no Quadro da vila. A lição adicional de estilingue preserva os índices antigos do tutorial; apresentações e geometria também foram revisadas.

## Impactos e travessia atualizados
Ver [[25 - Impactos e subida vertical]]. Os tipos exibidos agora são tricoteiro/utilitário. Barris admitem críticos; as âncoras passaram a exigir círculo amarelo e transporte vertical; Ruínas e sequências narrativas foram revisadas.
