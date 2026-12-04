# Combate e party

## Integração verificada no Editor — 02/12/2026

Unity 6000.6.5f1. `Tools/Combat/export_combat_assets.py` lê os Blender atuais de mochila e agulha, copia os UVs corrigidos das versões texturizadas e exporta nove ações, incluindo **Hit e Die**, sem salvar os originais. Os rigs continuam separados (23 e 26 ossos). `--cats-only` atualiza os gatos sem reexportar o barril; o manifesto dessa operação é `Assets/Art/Combat/cats-source-manifest.json`. `PartySceneSetup.Install`, no menu **Ho & Grão/Instalar combate e party**, gera os assets e prepara as três cenas. As cópias anteriores das cenas ficam em `Temp/CombatValidation/Backup`.

## Ataques e lã

- Clique esquerdo inicia um ataque único. Bolsa: dano 1,5 e alcance 1,6 m; agulha: dano 1 e alcance 2,8 m. `CombatSettings.asset` permite editar os valores. Hit não tem loop nem root motion, e o impacto ocorre em 45% do clip.
- `CatFighter` resolve no máximo um alvo por ataque, com bloqueio por paredes e proteção entre membros da mesma facção. Um clique durante o ataque não reinicia o golpe. `AttackTrailGraphic` desenha um arco breve na tela; os efeitos sonoros usam o grupo Gameplay/SFX.
- Bolsa: segurar o botão direito carrega o alcance de 2 a **25 m em dois segundos**, mesmo sem alvo. Um perímetro tracejado acompanha o chão e cresce com a carga: amarelo sem alvo, laranja quando o inimigo visado está fora do alcance carregado, ciano quando está pronto. A mira mostra o alcance disponível/máximo. A soltura exige inimigo visível sob a mira e dentro do alcance; perder o alvo impede disparar, preservando a carga enquanto o botão continuar segurado. A lã puxa até 1,5 m à frente, com colisões, sem dano e recuperação de um segundo. O limite de duração da puxada acompanha a distância inicial, permitindo completar o percurso de 25 m.
- O foco reduz progressivamente o FOV a 75% do original, com distorção/vinheta moderadas. **Distorção de mira** nas configurações desliga somente a distorção, preservando o zoom. Os efeitos são cancelados quando o controle é bloqueado.

## Personagens, controle e vida

| ID | Nome | Formato | Pelagem | Equipamento |
|---|---|---|---|---|
| nimbo | Nimbo | Fina | Azul-ardósia | Bolsa |
| mare | Maré | Fina | Azul-petróleo | Agulha |
| brasa | Brasa | Grossa | Laranja | Bolsa |
| faisca | Faísca | Grossa | Laranja | Agulha |
| cosmo | Cosmo | Gordinho | Verde | Bolsa |
| orion | Órion | Gordinho | Azul-petróleo | Agulha |
| neve | Neve | Reta | Branco | Bolsa |
| lotus | Lótus | Reta | Branco | Agulha |

- A equipe inicial é Nimbo, Maré, Brasa e Órion. O recrutamento aceita de dois a quatro IDs únicos e permite ordenar os slots. Definições e retratos ficam em `Assets/Settings/PartyCharacters` e `Assets/Art/Combat`.
- Teclas 1–4 assumem o gato na posição física do companheiro, com fade de 0,15 s em cada sentido. O anterior passa a seguidor na posição antiga. O `MotionSnapshot` transfere o estado aéreo; escalada, subida de borda e ações de combate/transições bloqueiam a troca manual.
- `PartySession` é a fonte da vida individual. Cada gato possui sete corações; o CatHealth do jogador funciona como fachada do controlado. Indisponibilidade dura 30 segundos de tempo de jogo. O retorno concede um coração e as curas reservadas, até sete.
- Cada coração coletado cura um ponto dos disponíveis e reserva um ponto para cada indisponível, sem antecipar o timer. Entrar na área segura cura todos e encerra timers imediatamente.
- A derrota do controlado tenta uma troca automática. Quando todos estão indisponíveis, usa a tela Continuar existente; continuar recupera os integrantes selecionados. Void e derrota comum passam pelo mesmo coordenador de troca, evitando uma segunda sequência de derrota.
- A composição/ordem e moedas usam `party-profile.json`, com gravação temporária e backup, separados do progresso dos diálogos. Vida, timers, reservas e barris quebrados são mantidos na sessão entre cenas. Voltar ao menu encerra a sessão; moedas e composição permanecem.

## Companheiros, recrutamento e arena

- Os demais integrantes seguem a 2–4 m, atacam inimigos próximos e usam navegação própria do agente 0. Os dados de navegação antigos dos gatos da vila permanecem separados. Travessias aéreas validam o volume da cápsula; após quatro segundos sem progresso ou separação acima de 25 m, tentam reaparecer em chão navegável e desobstruído próximo.
- A zona de testes tem uma ala oeste: praça de recrutamento em (−34, 0, −7), arena em (−36, 0, 25), passarelas e placas. A abertura no muro oeste preserva o trecho utilizado pelas regressões em Z=−8. A vila da ilha base tem outro ponto de recrutamento.
- E, mirando no console e dentro da área segura, abre a câmera ampla e a fileira de oito gatos voltados à câmera. O menu permite selecionar slots, trocar integrantes, reordenar e remover até o mínimo de dois. Esc retorna sem pausar o jogo.
- O HUD mostra quatro cartões **horizontais de proporção 3×4**, lado a lado no canto superior direito. Cada cartão contém somente a foto, o nome abaixo e `vida: x/7` abaixo do nome. O controlado recebe destaque; indisponíveis ficam vermelhos com timer sobre a foto. Slots vazios ficam apagados e o saldo de moedas aparece abaixo da fileira. As teclas 1–4 continuam funcionando na ordem dos retratos.
- Três gatos sombrios com olhos vermelhos ocupam a arena: seis pontos de vida, ataques de um coração com intervalo mínimo de 1,2 s e reaparecimento após 15 s. A movimentação normal fica limitada à arena. Quando puxados para fora pela lã, retornam sem iniciar perseguição/ataques fora dela. A área segura bloqueia agressão.

## Barris e apresentação

- `Barril` vem do `Mapa.blend`, na escala 0,27531956 já usada pela ilha. Há seis no teste e dezoito na ilha base. Os três golpes são contados por ataque distinto, independentemente do valor de dano.
- Chance de recompensa: 25% coração, 50% moeda e 25% vazio. Cada moeda vale uma unidade. Os itens provisórios giram, flutuam e brilham; a coleta por proximidade é única e expiram após 60 s. Não há loja.
- `FirstPersonBody` usa oito malhas derivadas sem cabeça/orelhas/bigodes, com fechamento do corte do pescoço por `HeadlessMeshCap`. Mantém torso, membros e equipamento visíveis na primeira pessoa; o modelo completo produz a sombra e aparece nas câmeras externas. O Animator do controlado permanece ativo para animar o corpo mesmo junto à câmera. O ponto de visão avança 0,22 m no eixo local Z, dentro do raio da cápsula, para enquadrar o corpo ao olhar para baixo.
- `AimQuery` centraliza a seleção de interações no centro da câmera. Gatos e portais usam superfícies-alvo específicas e verificam obstáculos/distância. E inicia as interações; E ou clique esquerdo avançam o diálogo. Cliques em botões não avançam o texto duas vezes nem atacam.

## Animações de morte — 02/12/2026

- `07_Die` dos dois Blender é exportado como `Die`: mochila com 32 quadros (clip de 1,2917 s), agulha com 24 quadros (0,9583 s), ambos a 24 FPS. O estado Die não tem loop, root motion ou saída automática para Idle. O override da agulha usa o clip do seu próprio rig.
- `CatDeathAssets.Install`, no menu **Ho & Grão/Atualizar animações de morte**, atualiza importadores, controladores e malhas derivadas sem reinstalar as cenas.
- `CatDeathPresentation.Play` cria uma cópia visual completa e independente no local da derrota: cabeça, corpo, equipamento e sombras, sem colisões, IA ou scripts que sobrescrevam Die. O disparo é único por ator/integrante; a animação respeita a pausa, mantém a pose final por 0,3 s e desaparece em 0,2 s. As partículas existentes dos inimigos começam nessa etapa final.
- Ao zerar a vida, o controlado deixa essa cópia e transfere o controle com o fade existente, sem esperar Die terminar. O corpo vivo em primeira pessoa fica oculto até a troca/recuperação. Companheiros também deixam a cópia ao sair da formação. O modelo vivo dos inimigos fica oculto enquanto a cópia anima.
- Indisponibilidade continua em 30 s e reaparecimento inimigo em 15 s, contados desde a derrota. O inimigo volta ao estado Idle. Recuperar um integrante na área segura remove sua cópia restante; troca de cena e encerramento da sessão também a eliminam. Quedas que deixam corações e a invulnerabilidade dos moradores permanecem com suas regras anteriores.

## Verificações

### Mortes dos dois equipamentos

`Tools/Combat/ValidateCatDeaths.cs`: **21 verificações focadas passaram no Play Mode**. Incluem avanço real de Die nos dois rigs, execução única sem root motion, derrota de companheiro, troca do controlado antes do fim da morte, corpo do novo controlado visível, timers de indisponibilidade, desaparecimento após o clip e retorno dos inimigos após 15 s. O Console terminou sem erros ou avisos ativos. Não foram repetidas as suítes extensas de modelos; saves reais foram conferidos por hash antes/depois.

### Ajustes de agulha, grab e HUD — 02/12/2026

Reimportado `ProtaCat_ComAgulha.blend` atualizado com as normais corrigidas pelo autor. O exportador aceita `--needle-only` e reconhece `06_Hit` como o clip `Hit` do jogo. A cópia de UVs agora combina as faces e seus vértices, preservando o mapeamento mesmo quando a correção de normais inverte a ordem dos cantos. As quatro malhas de corpo sem cabeça da agulha foram regeneradas. Os Blender originais não foram salvos pelo exportador.

Conferência restrita às mudanças: compilação, HUD horizontal e tracejado inspecionados no Play Mode; carga parcial com alcance 6,6 m rejeitou o alvo a 22 m; carga completa atingiu 25 m e permitiu puxá-lo de 22,00 m até 1,51 m, encerrando a puxada. Não foram repetidas as suítes de modelos ou as regressões extensas abaixo.

### Validação da integração original

Relatórios em `Temp/CombatValidation`. Passaram no Unity 6000.6.5f1:

- 24 verificações de estado/persistência da party e 16 de combate: dano fracionário, impacto único, alcance, obstáculos e três golpes por barril.
- 52 de integração: oito personagens/retratos, oito malhas em primeira pessoa, equipamentos, sombra completa, Hit sem loop e interações obstruídas/fora de alcance.
- Oito variações renderizadas por cinco frames cada no Play Mode, verificando equipamento, streams de vértices e pesos de skinning; nenhuma mensagem de erro de renderização.
- 16 de lã: carga insuficiente, carga máxima, alvo perdido, parede, colisões da puxada e retorno à arena.
- 20 de party no mundo: troca na posição física, transferência aérea, derrota automática, recuperação, cura reservada e recrutamento.
- 11 de travessias: salto e dash reais com CharacterController, animação/som e teleporte para chão seguro.
- 31 de assets/cenas: referências, navegação salva, recrutamento, quantidades de barris e ausência de MonoBehaviours perdidos.
- Regressões: 66 de movimento, 18 de travessias, 30 de portais, 37 de void, 135 de apresentação e 142 da agulha (oito clips, incluindo Hit; 96 poses, erro máximo de 0,000015259 m).
- 14 de volumes no Play Mode: Ambiente/Gameplay independentes, mute, persistência, padrões e roteamento SFX.

As validações de perfis usam arquivos temporários ou desativam a persistência. Os hashes dos saves reais de diálogo foram preservados, sem criar um perfil real da party durante os testes. Corpo, HUD e recrutamento foram inspecionados em capturas de 1920×1080 e 1280×960 em `Screenshots/Combat`. O recrutamento adapta o campo de visão à proporção da tela para preservar a largura da fileira; os oito gatos e os botões permanecem visíveis em 16:9 e 4:3. O bake de oclusão de SampleScene e BaseIsland terminou com resultado `Passed`; alvos de combate e recompensas móveis ficam fora dos oclusores estáticos. A conferência final do Console registrou zero erros e avisos ativos, preservando o histórico de diagnóstico. Não foi gerado build distribuível. O verificador genérico de metas apontou quatro GUIDs do perfil de Volume já documentados em [[13 - Void, vidas e mira]]; pertencem aos pacotes URP/Core, resolvidos pelo Unity.

## Relações

- [[00 - MOC]]
- [[02 - Cena atual]]
- [[03 - Input e controles]]
- [[06 - Player e câmera]]
- [[08 - Gatos NPCs]]
- [[13 - Void, vidas e mira]]
- [[14 - Ilha base e portais]]
- [[16 - Apresentação, cabine e configurações]]
- [[17 - Sons e ambientação]]

## Integração da fase 1

Veja [[20 - Fase 1 e joias]] para a implementação e os resultados focados. A fase usa pedras autoradas, receptores neutros de puzzle, rubi/safira e dois estilingues disponíveis independentemente das derrotas. O jogador permanece vulnerável durante a seleção do estilingue.

## Integração da campanha

Veja [[21 - Campanha e livro]] para o fluxo atual de Ho/Grão, livro, tutorial, save de campanha, âncoras, range e chefe. A nota registra a integração posterior e os resultados verificados; detalhes anteriores desta página podem descrever o modo de testes.

## Mercador e correção do arraste
Ver [[24 - Mercador e contratos]]: representação única de arraste, contratos permanentes para seis gatos, Tobias como mercador e barris nas três fases.

## Impactos e travessia atualizados
Ver [[25 - Impactos e subida vertical]]. Os tipos exibidos agora são tricoteiro/utilitário. Barris admitem críticos; as âncoras passaram a exigir círculo amarelo e transporte vertical; Ruínas e sequências narrativas foram revisadas.


## Atualização do Desfiador

A luta anterior do templo foi substituída pelo [[26 - Coliseu e batalha dos três guizos|coliseu dos três guizos]]: dano exclusivo por bombas, sem puxada do chefe e sem argola. A nova arena substitui também as quatro âncoras antigas do templo. Dano de área da party agora aceita dois corações como um único impacto, com resolução coletiva antes da troca de controle.
