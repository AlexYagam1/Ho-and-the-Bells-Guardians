# Impactos, subida vertical e tipos dos gatos

Implementação de 04/12/2026 em Unity 6000.6.5f1. Relacionados: [[23 - Acabamento visual e Quadro]], [[24 - Mercador e contratos]], [[19 - Estilingue]], [[22 - Tutorial guiado e colisões]], [[18 - Combate e party]] e [[21 - Campanha e livro]].

## Tipos e vila

PartyCharacter.TypeLabel/TypeName centralizam Tricoteiro e Utilitário; IDs, booleano de equipamento, nomes de malhas, rigs e animações foram preservados. Cartazes, contratos e instruções usam os novos tipos. Agulha/bolsa continuam sendo os nomes dos objetos.

Livro e Quadro agora olham para a entrada da vila (+Z como lado do leitor). A câmera do Quadro, pontos do tutorial e retomada de save junto ao livro acompanham a orientação. O palco de celebração fica lateralmente em (8, terreno, -72), afastado mais de dez metros do livro; câmera mais ampla comporta o gigante sem o Quadro na frente. Barreiras de área segura e marcadores de joia não obstruem as cutscenes.

## Barris e golpes

Barris têm três pontos de resistência. Cada golpe válido tira um; com 20% de chance, é crítico e tira dois. Assim, podem quebrar no segundo ou terceiro golpe, nunca no primeiro. A crítica é exclusiva dos barris e não altera o dano dos personagens contra inimigos. IDs repetidos de ataque continuam ignorados; loot mantém 25% coração, 50% moeda e 25% nada, com estado quebrado por sessão.

A malha balança cerca de oito graus, comprime e retorna em 0,2 s; crítico tem reação maior, som e mais lascas. O collider permanece parado. CatCombatJuice desenha o arco visual à frente dos tricoteiros perto do impacto de Hit, sem collider, dano extra ou alteração de alcance.

## Estilingue e transporte vertical

O estilingue usa Jump ao subir e FallDoubleJump ao descer/cair. FlightYarnTrail emite um rastro claro nas costas durante o voo, interrompido no pouso/abort, com dissipação curta. O socket é relativo ao controlador e acompanha trocas de rig/aparência.

Todas as âncoras dos utilitários exigem jogador no chão e dentro de um círculo amarelo de raio 1 m. O grab de inimigos continua com 25 m. YarnAnchorFlight usa AnchorLiftPlan e estados Ascending, Entering, Descending e Falling: sobe verticalmente a 8 m/s até 1,2 m acima do destino, entra a 6 m/s e desce com gravidade. A prévia representa esse caminho, sem parábola. A cápsula valida percurso e chegada antes do lançamento. Colisões inesperadas iniciam queda controlada; morte e void abortam. Caminhada/ataques/troca ficam bloqueados até pousar ou abortar. Landed é preservado para o tutorial.

As âncoras do tutorial e do Templo têm círculos assentados diante das superfícies. Os geradores evitam colocar barris sobre as áreas de ativação.

## Ruínas

Os dois mecanismos ficam na área baixa, com fundação sob todo o trilho e o encaixe final. Concluí-los acende/libera a primeira âncora, com voz e partículas; não existe mais escada/ponte ou estilingue alternativo nessa cena. A primeira plataforma está a 13 m e a final a 20 m, com paredes contínuas e bordas salientes. Inimigos, joia, apoios, navegação e estilingues das outras fases foram preservados/reassentados conforme o novo percurso.

## Narrativa e transição

A primeira esmeralda dispara O último fio (18 s): joia girando, iluminação, partículas, reação de Ho e Grão e indicação do templo. É um evento narrativo único; pular mantém recompensa/registro. Saves que já possuem a esmeralda não recebem apresentação retroativa. HUD e aviso de coleta ficam ocultos durante a sequência.

Depois da sequência de vitória do templo, SceneCurtain escurece em 0,6 s, persiste entre cenas e só revela em 0,6 s após a câmera da celebração estar pronta. O pulo, pausa, resultado único e exploração após o encerramento permanecem.

## Conferência focada

Artefatos locais: Temp/ImpactValidation e Screenshots/Impact.

- 31 verificações de tipos/orientação, dano normal e crítico, collider estável, arco de ataque, círculo, teto bloqueado, troca bloqueada, subida vertical, pousos e liberação das Ruínas.
- 12 verificações de estilingue: rigs Ho/Grão com FallDoubleJump, preparo/voo/pouso reais, estado de descida, emissão e encerramento do rastro e devolução do controle.
- 14 verificações de narrativa: coleta única, partículas/HUD, pausa/pulo, derrota pelo receptor do chefe, fade progressivo, preto entre cenas, palco afastado, final registrado e restauração de controle.
- Quatro âncoras do Templo com círculo apoiado, chegada segura e caminho validado.
- Inspeção das imagens da esmeralda e do encerramento: o Quadro não bloqueia os personagens.

Foram usados perfis temporários e verificações relacionadas às mudanças; a suíte extensa de campanha/modelos e a duração completa de uma partida humana não foram repetidas.

As sequências também foram executadas integralmente, sem pulo: esmeralda (~18 s) e encerramento (~60,7 s incluindo revelação). Resultados em emerald-watched.txt e ending-watched.txt.

Finalização: navegação e oclusão das quatro cenas atualizadas; nove saves reais comparados por hash, nenhum alterado. Perfil de teste removido da SessionState e Editor fora do Play Mode na BaseIsland.

## Direção do golpe e remoção do efeito 2D

O arco dos tricoteiros agora percorre da direita para a esquerda, acompanhando Hit. As cinco instâncias do antigo AttackTrailGraphic foram removidas das cenas jogáveis, assim como a instância no prefab AdventurePlayer; o gerador deixou de criá-las. A classe legada permanece inerte apenas para compatibilidade com referências antigas. A indicação de mira/carga da lã no mesmo Canvas foi preservada. Conferido: compilação e ausência de referências do efeito antigo nas cenas/prefabs.


## Atualização do Desfiador

A luta anterior do templo foi substituída pelo [[26 - Coliseu e batalha dos três guizos|coliseu dos três guizos]]: dano exclusivo por bombas, sem puxada do chefe e sem argola. A nova arena substitui também as quatro âncoras antigas do templo. Dano de área da party agora aceita dois corações como um único impacto, com resolução coletiva antes da troca de controle.
