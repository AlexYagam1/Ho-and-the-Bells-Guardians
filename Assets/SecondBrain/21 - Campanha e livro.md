# Campanha, livro e Guardiões dos Guizos

Relacionados: [[00 - MOC]], [[20 - Fase 1 e joias]], [[19 - Estilingue]], [[18 - Combate e party]], [[12 - Personalidade e diálogos dos gatos]], [[10 - Menu inicial]], [[17 - Sons e ambientação]], [[16 - Apresentação, cabine e configurações]].

## Campanha e narrativa

Implementação em Unity 6000.6.5f1, Cinemachine 6.6.0, Timeline 6.6.0, URP 17.6.0. O percurso é vila/tutorial → rubi → IslandOne/safira → IslandTwo/esmeralda → Temple/Desfiador → vila/encerramento. `SampleScene` permanece ferramenta de desenvolvimento e fica oculta no carrossel durante a campanha. Não foi removida do projeto.

Ho busca o novelo dourado para tricotar um cachecol para Lia. Grão o acompanha. O Desfiador, gigante Obscurus, reuniu os três guizos dos antigos guardiões; é o único chefe desta versão, com três etapas. Ao vencê-lo, ele é libertado, permanece vivo, os guizos abrem a porta e a campanha retorna à vila para o cachecol e créditos. O estado final permite revisitar as ilhas sem repetir o encerramento automaticamente.

Grão: agulha, modelo cauda fina, cinza-ardósia. Ho: bolsa, modelo cauda fina, paleta azul profundo própria derivada da azul-petróleo, sem mudar as outras pelagens. Ambos têm retratos novos. Os oito personagens anteriores continuam disponíveis; equipe com dois irmãos obrigatórios e até dois convidados, ordem editável.

`NarrativeSequence` define falas, duração e Timeline. Sequências: O presente (40 s), O fio da aventura (20 s), A safira e a ameaça (20 s), O Desfiador (30 s), O novelo dourado (16 s), O cachecol perfeito (60 s). Câmeras usam Cinemachine; Timeline fornece a sequência temporal e travelling, com enquadramento mantido pelo controlador. Gestos aproveitam Idle/Hit dos rigs. Texto em português e seis vocalizações sintetizadas originais. Segurar E por um segundo pula; conclusão e pulo registram o mesmo evento uma única vez. Pausa suspende o tempo da Timeline.

A duração de 30–45 minutos é **meta de design, ainda não medida em uma partida humana completa**. O percurso foi conferido por cenários automatizados, com deslocamentos e recompensas controlados por fixtures; esses tempos não representam uma primeira partida normal. Ritmo, dificuldade, variedade dos gestos e acabamento cinematográfico ainda precisam de avaliação humana.

## Livro, vila e tutorial

`CampaignBook` usa canvas WorldSpace sobre o livro do modelo Bancada, exportado isoladamente de Mapa.blend sem salvar o original. Menu inicial mostra Nova aventura, Continuar, Configurações e Sair nas páginas. Nova aventura exige confirmação quando existe progresso. Durante a campanha: mirar e pressionar E a até 2,5 m, com obstrução verificada, aproxima a câmera até a vista superior, libera cursor e bloqueia movimento/combate. Página esquerda salva ou abre edição; direita mostra objetivo, joias e guizos. Esc fecha.

Editar equipe abre a câmera ampla existente com dez gatos; voltar retorna primeiro ao livro. Somente o livro da vila permite confirmar edição durante a campanha. Zonas seguras externas continuam curando, mas não oferecem recrutamento. Quatro casas adicionais e Lia foram acrescentadas à vila; o nome de Lia está em personalidade editável, assim como os moradores anteriores.

Tutorial de dez eventos em ordem: olhar/andar, correr, salto, pulo duplo/dash, escalada, troca, golpe no boneco, puxar trilho, impulso por âncora, abrir livro. Uma ação fora da etapa atual não avança. O rubi de Cat0 só fica disponível ao terminar o tutorial. Concluir/pular sua conversa concede uma vez; interromper não concede. O tutorial usa painel, boneco e trilho de treino, sem exigir mortes de inimigos.

HUD e menus de pausa/configurações atuais foram preservados por decisão do usuário. Portanto a campanha **não pretende cumprir literalmente interfaces exclusivamente diegéticas/espaciais**; início/save são diegéticos, e sinais dos puzzles/combate estão no mundo.

## Âncoras, ruínas e combate

`YarnAnchor` é um receptor neutro, separado de vida. Com bolsa, mirar no ponto brilhante e segurar o botão direito carrega o alcance até 25 m em dois segundos. Soltar carga suficiente inicia `YarnAnchorFlight`, que impulsiona o jogador até um pouso autorado. Não puxa a parede. Mostra prévia tracejada espacial, cor por prontidão/validade e linha de lã. Reutiliza parábola, cápsula, gravidade e verificação de chão do estilingue. Impulso bloqueia troca/ataques até pouso, com recuperação de um segundo; chegada ocupada ou arco bloqueado rejeita. Colisão inesperada passa para queda; morte/void/transição encerram o movimento. Companheiros retomam por reposicionamento seguro.

IslandTwo tem dois contrapesos, ponte emergente com 28 degraus e patamar contínuo, duas âncoras, dois estilingues, ruínas/colunas e cinco inimigos. A esmeralda libera o templo. Puzzles e inimigos reiniciam por visita; joias persistem. A primeira ilha mantém seis inimigos, agora dois range, com estilingues/safira sem bloqueio por derrotas.

`EnemyBrain` expõe FSM Patrol/Chase/Windup/Attack/Recover/Return/Pulled/Dead. Melee preserva HP 6, dano de um coração e intervalo mínimo 1,2 s. Range tem HP 4, distância preferida 6–10 m, preparação 0,8 s e recuperação 1,2 s; projétil não guiado de lã escura a 10 m/s, bloqueado por sólidos e sem fogo amigo. Continua puxável.

`DesfiadorBoss`: HP 36; agulha acima de 24, bolsa acima de 12, alternância abaixo disso. Estocada/varredura até 7 m, preparação 1,2 s, recuperação 2 s; bolsa puxa com linha de visão e cápsula; etapa final alterna a cada dois ataques e inclui onda baixa evitável por salto. Golpes causam um coração com a proteção existente contra repetição. Não é deslocável por grab. `BossYarnRing` aceita lã durante recuperação e causa atordoamento de três segundos, com intervalo de oito segundos. Sem invulnerabilidade por fase. A porta móvel e a navegação do templo usam cópia de sessão, preservando o asset de NavMesh.

## Save, apresentação e manutenção

`CampaignStore` é a fonte da campanha. Guarda versão 1, capítulo/cena e checkpoint seguro, eventos, tutorial, joias, guizos, equipe, moedas e final. Save manual e automático separados, com escrita temporária/flush/substituição/backup. Continuar escolhe o válido mais recente e recupera a equipe em ponto seguro; save junto ao livro retoma próximo dele após a chegada. Não serializa uma posição no meio de voo ou golpe. Nova aventura grava os dois slots após confirmação.

Perfis antigos v1 de party/joias são importados para a nova representação sem sobrescrever os arquivos originais. Continuar também reconhece esses perfis quando não existe save de campanha. Ho/Grão entram obrigatoriamente e até dois convidados anteriores são mantidos. Durante a campanha, joias e party atualizam esse estado, sem concorrência com seus gravadores antigos. Preferências de áudio/conforto continuam separadas. Os diálogos marcam eventos da campanha.

Apresentação: shader próprio WovenGlow, partículas em portais/novelo, brilho pulsante das âncoras, guizos/novelo animados, músicas procedurais originais Calm/Tension/Finale. Vozes/efeitos no bus Gameplay; música/cenário em Ambiente. O PC_RPAsset possui ScreenSpaceAmbientOcclusion ativo; perfil de pós-processamento carrega 19 componentes sem ausentes no Editor. O verificador textual identifica quatro GUIDs antigos desse perfil como ausentes, mas o carregamento nativo não apresenta componentes nulos; não foram substituídos componentes válidos com base apenas nessa heurística.

Montagem: CampaignAssets, CampaignSetup.Village, CampaignLevels.Ruins/Temple/MainMenu e Tools/Campaign/FinishCampaign.cs. Comandos de montagem reconstruem partes das cenas; não executá-los indiscriminadamente após edições manuais. Fontes e autoria em Assets/Art/Campaign/PROVENANCE.md. Oclusão inclui SampleScene, BaseIsland, IslandOne, IslandTwo, Temple e MainMenu; objetos móveis ficam fora dos oclusores estáticos.

## Conferência focada — 03/12/2026

- `Tools/Campaign/ValidateCampaign.cs`: **40 verificações aprovadas**, da equipe/tutorial às joias, ponte, três fases do chefe e encerramento. Inclui projétil real do range, edição via livro, golpe/puxada dos contrapesos e impulso real da âncora.
- `ValidateCampaignPersistence.cs`: **seis verificações aprovadas** de migração sem escrita no perfil anterior, moedas/joias/convidados, save recente, backup após versão inválida e ordem personalizada.
- `ValidateCampaignPresentation.cs`: **14 verificações aprovadas**, incluindo Continue com chegada concluída, pausa da Timeline, pulo e restauração de controle, carga insuficiente e disparo real da lã na âncora, pouso, rejeição de chegada ocupada, golpe real do chefe de um coração, cobertura e argola/recuperação.
- Duas âncoras das ruínas verificadas com pouso seguro e arco válido. Ponte final atravessada com o motor real e controles de caminhada: chegada em (0; 6,84; 36,56), sem exigir salto na junção.
- Clique no botão Continuar conferido com raycast real da interface WorldSpace. Inspeções visuais em Screenshots/Campaign. Foram usados perfis em Temp/CampaignValidation e fixtures próprias; nenhum teste usou o perfil real como destino de gravação.
- Falhas encontradas e corrigidas: máscara zerada da câmera antiga do menu, rotação narrativa sobrescrita, apoio estreito do treino, atualização de objetivo antes de terminar a chegada de Continue e junção alta da ponte.
- Pendente de avaliação humana: primeira partida de 30–45 minutos, equilíbrio do chefe e ritmo do tutorial/cutscenes. Os testes automatizados não medem esses itens subjetivos.

### Fechamento da integração

Bake de oclusão concluído nas seis cenas. Menu inicial e livro da vila inspecionados com enquadramento superior estável em 16:9 e 4:3; transição do livro ajustada para 0,35 s e placa de interação ocultada enquanto aberto. A câmera de edição dimensiona o FOV para os dez integrantes. Os cinco arquivos reais de save/progresso e backups mantiveram seus hashes SHA-256 ao final dos testes. A revisão automática rejeitou uma gravação de teste que não explicitava o perfil temporário no comando; a tentativa rejeitada não executou. O caminho ativo foi conferido e a gravação posterior usou explicitamente Temp/CampaignValidation/Profile.

Ao alternar cenas/materiais no Editor, o GPU Resident Drawer do PC_RPAsset apresentou BatchDrawCommand com IDs gráficos inválidos. O modo foi desativado (Disabled) para este projeto; SRP Batcher, instancing dos materiais, frustum culling, oclusão assada e SSAO foram mantidos. A última entrada/saída de Play foi conferida após esse ajuste.

## Correção visual do livro e das casas — 03/12/2026

CampaignBook passou a usar tinta marrom diretamente sobre o papel, sem painel opaco nem botões azulados. Conteúdo dividido entre as duas folhas, ampliado para a área útil e conformado às dobras da malha por BookInkSurface. Os botões mantêm áreas de interação e destaque por cor de tinta; a abertura usa fade sem deslocar o texto. Workbench ficou legível para a projeção geométrica no MeshCollider.

As quatro casas adicionais substituíam a rotação do FBX por uma rotação horizontal absoluta e duas estavam fora do platô. CampaignVillageRepair preserva a rotação de importação, aplica somente o giro horizontal, procura apoio no platô em nove pontos, evita sobreposição e a faixa da rampa e assenta cada casa numa fundação. Quando necessário, usa escala uniforme para caber nos espaços livres. As seis casas originais foram preservadas. Colisores separados, superfícies de void, navegação de todos os tipos de agente e oclusão de BaseIsland foram atualizados. CampaignSetup usa o mesmo posicionamento nas próximas montagens. Prévias em Screenshots/BookVillageRepair.

Conferência restrita à geometria/apoio, interface e importação; sem repetir as suítes extensas de campanha/modelos.

Conferência final desta correção: dez casas com orientação geométrica vertical, apoio confirmado, base acima do maior ponto de terreno e rampa livre; quatro botões do livro reconhecidos por raycast real da interface. Menu e vila inspecionados visualmente no Unity. Os saves reais mantiveram seus hashes.

## Atualização do tutorial e da vila
Ver [[22 - Tutorial guiado e colisões]] para o mentor na parte baixa, retomada, nomes e colisões reais das casas. A descrição anterior do treino atrás da colina foi substituída.

## Acabamento e edição de equipe atualizados
Ver [[23 - Acabamento visual e Quadro]]. A edição saiu do livro e agora acontece somente no Quadro da vila. A lição adicional de estilingue preserva os índices antigos do tutorial; apresentações e geometria também foram revisadas.


## Atualização do Desfiador

A luta anterior do templo foi substituída pelo [[26 - Coliseu e batalha dos três guizos|coliseu dos três guizos]]: dano exclusivo por bombas, sem puxada do chefe e sem argola. A nova arena substitui também as quatro âncoras antigas do templo. Dano de área da party agora aceita dois corações como um único impacto, com resolução coletiva antes da troca de controle.


## Baltazar e marcas de encenação

Ver [[27 - Baltazar e encenação no piso da arena]]: o Templo usa posições de atores autoradas no piso; o gigante redimido revela seu nome na vila e fica disponível para conversar após os créditos. A identidade do ator é independente do nome mostrado na legenda.


## Créditos de homenagem

O livro inicial inclui a opção Créditos. Ver [[28 - Créditos e homenagem a Ho e Granulado]] para depoimento, fotografias, melodia no grupo Ambiente, controles e tempos. A homenagem não altera o progresso da campanha.
