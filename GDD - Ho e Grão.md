# Ho & Grão e os Guardiões dos Guizos

## Game Design Document — versão resumida

**Versão:** 1.0  
**Data:** 04/12/2026  
**Finalidade:** documentação de design não comercial, em Markdown para importação no Notion.  
**Base:** modelo de GDD fornecido e estado documentado do projeto. Valores de balanceamento podem mudar durante os testes.

## 1. Projeto e visão geral

### High Concept

Uma aventura em primeira pessoa na qual dois irmãos gatos combinam agulhas, lã e habilidades felinas para explorar ilhas flutuantes, enfrentar os Obscurus e encontrar um novelo dourado lendário.

### Game Overview

Ho quer tricotar um cachecol especial para Lia. Ao descobrir que um antepassado deixou um novelo dourado escondido em um templo, ele parte com o irmão Grão em busca das joias que abrem os portais até esse lugar. Outros gatos podem integrar a equipe e ajudar na aventura.

O jogador alterna entre personagens com funções complementares, resolve mecanismos, atravessa plataformas e enfrenta inimigos. A vila funciona como ponto de descanso, preparação e encontro entre os capítulos. A jornada termina num confronto que exige observar o cenário e usar suas ferramentas, em vez de apenas atacar.

### Identidade do projeto

| Item | Definição |
|---|---|
| Título completo | Ho & Grão e os Guardiões dos Guizos |
| Nome curto | Ho & Grão |
| Gênero | Aventura de ação em primeira pessoa, com puzzles e plataforma 3D |
| Estrutura | Campanha linear com retorno à vila e exploração local |
| Modo | Um jogador, com companheiros controlados pelo jogo |
| Plataforma de referência | PC, com teclado e mouse |
| Duração pretendida | 30–45 minutos; estimativa de design ainda sujeita a uma partida humana completa |
| Proposta | Aventura afetiva, acessível e não comercial |

Não são definidos requisitos mínimos de hardware sem medições numa versão distribuível. O público pretendido é formado por pessoas que gostam de gatos, exploração, desafios curtos e histórias de amizade; não se trata de uma classificação indicativa oficial.

### Singularidade e pilares

- **Ser um gato:** enxergar o próprio corpo em primeira pessoa, escalar superfícies e explorar um mundo construído na escala dos personagens.
- **Dois irmãos, ferramentas complementares:** alternar entre tricoteiros e utilitários para combater e atravessar obstáculos.
- **Tricô como linguagem do mundo:** lã, agulhas, guizos, contratos e mecanismos conectam a estética às ações do jogador.
- **Heroísmo pelo vínculo:** a aventura começa com um presente e termina com uma conquista compartilhada, incluindo a redenção do antagonista.

## 2. História e personagens

### Premissa e tom

Em uma sociedade de gatos antropomórficos, Ho e Grão vivem juntos numa vila entre ilhas flutuantes. Apaixonado por Lia, Ho decide procurar o melhor fio possível para fazer um cachecol. Uma antiga lenda conta que um antepassado guardou um novelo dourado num templo cujo acesso depende dos três guizos dos guardiões.

Os irmãos descobrem que os Obscurus, gatos dominados pela raiva e afastados do descanso e da convivência, ameaçam o caminho. O gigante conhecido como O Desfiador reuniu os três guizos. Na campanha atual, ele substitui os três confrontos separados sugeridos pela lenda: há um único chefe, vencido em três acertos de bomba. Sua derrota o liberta da influência Obscurus. De volta à vila, ele revela seu nome, Baltazar, e volta a criar coisas que aproximam os outros.

O tom mistura aventura, humor leve e afeto. O encerramento valoriza o retorno dos irmãos e a participação dos amigos, além da obtenção do objeto lendário.

### Elenco principal

| Personagem | Papel |
|---|---|
| Ho | Irmão utilitário, de pelagem azul profundo. Quer fazer um cachecol para Lia e usa a lã para ajudar o grupo. |
| Grão | Irmão tricoteiro, cinza-ardósia. Acompanha Ho e abre caminho com sua agulha. |
| Lia | Moradora da vila ligada à motivação de Ho e ao desfecho da história. |
| Mestre Linho | Gato idoso que ensina as ações do jogo por meio de um tutorial prático. |
| Seu Bento | Morador que apresenta a lenda e entrega o rubi após a preparação dos irmãos. |
| Tobias | Mercador de contratos de companheiros, identificado por um indicador azul. |
| Amora e Íris | Moradoras que ajudam a dar vida à vila e às conversas. |
| O Desfiador / Baltazar | Antigo artesão dos guizos, antagonista durante a luta e morador amigável após o final. |

Os companheiros adicionais são Brasa, Órion, Nimbo, Maré, Faísca, Neve, Cosmo e Lótus. Suas pelagens, formatos e equipamentos fixos ajudam a reconhecer cada integrante.

### Arcos narrativos

1. **O presente:** a vida na vila, o desejo de Ho e a descoberta da lenda.
2. **O fio da aventura:** tutorial, formação da equipe e recebimento do rubi.
3. **As joias do caminho:** mecanismos, safira, ruínas e esmeralda revelam a ameaça Obscurus.
4. **Os três guizos:** os irmãos enfrentam O Desfiador no coliseu e libertam o gigante.
5. **O cachecol perfeito:** o novelo é encontrado, Baltazar retorna à convivência e a vila celebra.

## 3. Jogabilidade, objetivos e recompensas

### Core loop

**Preparar a equipe na vila → atravessar um portal → explorar e resolver puzzles → combater → conquistar uma joia → retornar à vila e abrir o próximo caminho.**

Durante a exploração, o ciclo imediato é observar o obstáculo, escolher o gato adequado, executar a ação e receber uma resposta clara de progresso.

| Objetivo | Desafio | Recompensa |
|---|---|---|
| Chegar ao templo | Encontrar joias e dominar as ferramentas dos irmãos | Novas áreas e avanço da história |
| Abrir passagens | Ler mecanismos e combinar puxadas, golpes e travessia | Escadas, âncoras e acesso a plataformas |
| Sobreviver aos encontros | Esquivar, manter distância e proteger a equipe | Continuidade da exploração |
| Ampliar as opções da equipe | Encontrar moedas e comprar contratos | Novos companheiros disponíveis no Quadro |
| Recuperar os guizos | Atrair o chefe ao alcance das bombas | Libertação de Baltazar e acesso ao novelo |

### Câmera, personagem e controles

A exploração e o combate usam primeira pessoa, com corpo, braços e mãos visíveis. Câmeras externas apresentam diálogos, cutscenes, o livro, o Quadro, o estilingue e a recuperação de quedas. Cenas narrativas têm enquadramentos próprios, personagens voltados uns para os outros e pequenos pulos ao falar.

| Controle | Ação |
|---|---|
| WASD / mouse | Mover / olhar |
| Shift esquerdo | Correr |
| Espaço | Saltar; no ar, executar o segundo impulso |
| W contra parede válida | Iniciar escalada; WASD movimenta na superfície |
| Ctrl esquerdo / Espaço durante escalada | Soltar / saltar para fora, conforme estamina |
| Clique esquerdo | Atacar; avançar falas durante diálogo |
| Botão direito segurado e solto | Carregar e usar lã com utilitário |
| Botão direito na corda do estilingue | Iniciar o uso com tricoteiro |
| Clique esquerdo na seleção do estilingue | Confirmar destino válido |
| E | Interagir com o alvo sob a mira; avançar diálogo |
| 1–4 | Assumir o integrante do respectivo espaço da equipe |
| Esc | Pausar ou voltar; cancelar a seleção do estilingue antes do voo |
| E segurado por um segundo | Pular cutscene |

O segundo impulso aéreo combina elevação e deslocamento controlável; não há um botão separado de dash para o jogador no esquema atual. Interfaces têm prioridade sobre ataques e interações.

## 4. Mecânicas e regras

### Tipos e combate básico

| Tipo | Ferramenta | Dano básico | Alcance | Função distintiva |
|---|---|---:|---:|---|
| Tricoteiro | Agulha | 1 | 2,8 m | Maior alcance de golpe e uso do estilingue |
| Utilitário | Bolsa e lã | 1,5 | 1,6 m | Puxar inimigos, mecanismos e alavancas; usar âncoras |

Cada clique produz um ataque, sem combo ou repetição automática. O dano ocorre uma vez, próximo de 45% da animação, respeitando direção, alcance e paredes. Não há dano amigo. O golpe do tricoteiro produz um arco visual da direita para a esquerda, sem acrescentar dano nem alcance.

### Lã, mecanismos e travessia

- **Grab de inimigos:** segurar o botão direito aumenta o alcance disponível de 2 até 25 m em dois segundos. Soltar com alvo válido puxa o inimigo até perto do gato, respeitando colisões. O movimento não causa dano. A mira e a área tracejada comunicam alcance.
- **Puzzles de trilho:** utilitários puxam o prendedor pelo lado correto. Ambos os tipos podem avançar a peça com golpes por trás. A peça fica limitada ao trilho e trava ao concluir. Dois mecanismos podem liberar uma passagem.
- **Âncoras brilhantes:** o utilitário precisa estar no chão, dentro do círculo amarelo de ativação. A lã o transporta verticalmente, depois sobre a borda e até o destino seguro. Esse transporte não usa a parábola do estilingue.
- **Estilingue:** o tricoteiro tensiona a corda com a ponta da agulha. Em terceira pessoa, o jogador escolhe um destino num setor frontal de 60°, entre 8 e 40 m. O arco tracejado mostra o voo previsto; obstáculos e chegadas inseguras impedem lançar.
- **Escalada:** permite explorar superfícies válidas, com consumo de estamina. O cenário orienta onde essa habilidade oferece caminhos e onde bordas e alturas limitam a passagem.

Durante transportes, a troca de personagem e as ações incompatíveis ficam bloqueadas até a conclusão. Quedas usam a recuperação segura existente.

### Equipe, vida e economia

Ho e Grão são integrantes obrigatórios. A equipe tem de dois a quatro gatos e pode ser ordenada no Quadro da vila, arrastando cartazes entre os espaços. Os dois espaços opcionais permitem variar os companheiros. A troca de controle acontece na posição física do integrante escolhido.

Cada gato possui sete corações. Ao perder todos, fica indisponível por 30 segundos e o controle passa para outro disponível. Depois retorna com um coração, acrescido da cura reservada durante a ausência, até o limite de sete. Corações coletados curam os disponíveis e reservam cura para os indisponíveis. Áreas seguras recuperam a equipe; a pausa interrompe os temporizadores. Se todos ficarem indisponíveis, abre-se o fluxo de derrota e continuação.

Companheiros seguem o jogador, atacam inimigos próximos e tentam evitar áreas perigosas. Não usam automaticamente as habilidades especiais de lã.

Barris comuns têm três pontos de resistência. Golpes normais retiram um; críticos têm 20% de chance e retiram dois. Eles quebram em dois ou três golpes, com balanço, lascas e som. A recompensa é coração em 25% dos casos, uma moeda em 50% e nenhum item em 25%. Barris quebrados permanecem assim durante a sessão.

Tobias vende contratos permanentes por moedas. Eles liberam companheiros para escolha no Quadro, sem inseri-los automaticamente na equipe. Ho, Grão, Brasa e Órion começam disponíveis.

## 5. Fases, tutorial e progressão

| Área | Conteúdo e função | Progressão |
|---|---|---|
| Vila e parte baixa da ilha base | Tutorial, moradores, livro, Quadro e mercador | Receber o rubi e abrir a Ilha dos Mecanismos |
| Ilha dos Mecanismos | Dois trilhos, escadas emergentes, seis inimigos e viagem de estilingue à ilha extra | Obter a safira e liberar as Ruínas |
| Ruínas dos Fios | Dois mecanismos na área baixa, plataformas elevadas, âncoras verticais e encontros mistos | Obter a esmeralda e liberar o templo |
| Templo / coliseu | Chefe, alavancas, gaiola de bombas e três guizos | Encontrar o novelo e iniciar o encerramento |
| Vila após o final | Celebração, Baltazar amigável e exploração das áreas abertas | Encerrar a história sem repetir automaticamente o final |

### Tutorial jogável

Mestre Linho ensina na parte baixa da ilha, por diálogo e exercícios práticos: olhar e andar, correr, saltar, usar o segundo impulso, escalar, trocar entre os irmãos, atacar o boneco, puxar o trilho, usar uma âncora, usar o estilingue e conhecer o livro.

O avanço depende da ação bem-sucedida, não apenas de apertar o botão. Ao concluir uma tarefa perto do mentor, a confirmação e a explicação seguinte começam automaticamente quando o jogador estiver em condição segura. E permite repetir a lição. O progresso do tutorial pode ser retomado de um save.

### Ritmo e dificuldade

A campanha alterna descanso na vila, exploração, puzzles, travessia e combate. As ações são ensinadas em contexto seguro antes de serem cobradas sob pressão. Não são especificados modos selecionáveis de dificuldade neste documento; o ajuste ocorre pelos parâmetros dos encontros e pelo acompanhamento de testes com jogadores.

Na Ilha dos Mecanismos, derrotar todos os inimigos não é requisito para usar os estilingues ou obter a safira. Nas Ruínas, os mecanismos liberam o primeiro brilho, que constitui o acesso planejado à parte elevada. Puzzles e inimigos comuns reiniciam ao revisitar a fase; joias e eventos importantes permanecem registrados.

## 6. Inimigos e chefe

### Obscurus

| Tipo | Comportamento | Valores de referência |
|---|---|---|
| Corpo a corpo | Patrulha, persegue, prepara golpe, ataca, recupera, retorna, reage à puxada e morre | Vida 6; dano de um coração; intervalo mínimo de 1,2 s |
| À distância | Busca linha de visão, mantém distância e recua; lança lã escura que colide com paredes | Vida 4; projétil a 10 m/s; dano de um coração; preparação de 0,8 s e intervalo de 2 s |

Os comportamentos são organizados em máquinas de estados. Os inimigos à distância continuam puxáveis pela lã.

### O Desfiador: batalha dos três guizos

A arena é um coliseu circular de aproximadamente 48 m de diâmetro útil, com quatro pilares de alavancas e uma gaiola suspensa no centro. O checkpoint protegido fica fora da luta.

| Ataque | Sinal e resposta esperada |
|---|---|
| Agulhada | Faixa vermelha de 8 × 3 m e preparação de 1,5 s. Sair da marcação evita o golpe de um coração. |
| Invocação | O gigante se desloca à periferia, pula e lança magia no chão. Repõe Obscurus até o limite de três, quatro ou cinco conforme os guizos perdidos; no máximo cinco vivos, sendo até dois à distância. |
| Supergrito | No centro, um círculo cresce até alcançar outro de 11 m durante cinco segundos. Permanecer dentro causa dois corações uma vez por integrante; saltar ou usar cobertura não evita o grito. |

O ciclo de referência é duas agulhadas, invocação, agulhada e supergrito. Companheiros tentam fugir das marcações e priorizam os invocados.

Utilitários puxam as alavancas com lã para abrir a escotilha. As quatro compartilham a mesma gaiola e recarga. O barril gigante cai no centro, pisca por 1,5 s após tocar o chão e explode num raio de 7 m. Outro fica disponível 12 s após a explosão.

Cada explosão que alcance o chefe remove um guizo e interrompe seu ataque, em qualquer estado da luta. Três bombas vencem; golpes comuns não retiram guizos. As bombas ferem Obscurus próximos, mas não a equipe. O supergrito oferece uma oportunidade clara para atrair o gigante ao centro, sem ser a única janela válida de dano.

## 7. Interfaces e experiência do jogador

- **Menu inicial:** livro com Nova aventura, Continuar, Configurações, Créditos e Sair.
- **Livro da vila:** câmera superior, salvamento manual e informações da jornada.
- **Quadro:** cartazes de integrantes e reservas, quatro espaços e comandos Confirmar e Voltar. Somente na vila é possível editar a equipe.
- **Mercador:** contratos, retratos, preços e saldo.
- **HUD:** mira, integrantes, vida, disponibilidade, personagem controlado e moedas.
- **Diálogos e cutscenes:** falas identificadas, título separado e opção de pular. O HUD de exploração fica oculto durante as sequências.
- **Sinais espaciais:** barreiras translúcidas nas áreas seguras, círculos de âncora, marcas de ataques e indicadores de mecanismos.
- **Pausa e derrota:** retomada, configurações e opções de retorno/continuação conforme o estado do jogo.

O projeto combina interfaces diegéticas e espaciais com o HUD convencional preservado por decisão de design. A mira precisa manter contraste e respeitar a cor escolhida pelo jogador. Configurações incluem volumes separados de Ambiente e Gameplay, movimento de câmera e distorção de mira.

## 8. Arte, animação e áudio

### Direção visual

Personagens cartoon, formas arredondadas e cenários low poly facetados compõem uma sociedade acolhedora de gatos. Ilhas flutuantes, casas, grama, pedras, livros, lã e madeira estabelecem a identidade visual. Obscurus usam aparência escura e olhos vermelhos; joias, guizos e pontos de interação se destacam por cor, brilho e movimento.

As animações próprias dos equipamentos acompanham caminhada, saltos, golpes, morte e conversas. Durante o voo do estilingue, a queda usa FallDoubleJump e um rastro claro nas costas. Barris reagem aos impactos; mecanismos, joias, portais e objetos narrativos também têm movimento ou efeitos.

Iluminação, fog, ambient occlusion, pós-processamento moderado, skybox de ilhas e oclusão ajudam a dar profundidade e manter coerência entre os ambientes.

### Direção sonora

O cenário usa vento, pássaros, folhas e sons de portal. Gameplay reúne saltos, golpes, lã, mecanismos, vocalizações felinas e sinais da batalha. Sons importantes devem comunicar ação, perigo e confirmação sem depender apenas de texto.

Os créditos possuem uma melodia instrumental original, suave, com timbre de piano. O documento não fixa uma quantidade total de músicas ou efeitos sem um inventário específico dos assets.

## 9. Base técnica e salvamento

O projeto usa Unity **6000.6.5f1**, C#, URP, uGUI, Cinemachine, Timeline e navegação por NavMesh. Os modelos são produzidos e preparados em Blender. Os sistemas principais incluem movimento, combate, party, diálogos, puzzles, travessia, campanha, chefe, interfaces e salvamento.

O save de campanha registra capítulo, checkpoints seguros, tutorial, eventos narrativos, joias, guizos, equipe, contratos, moedas e final. Há salvamento manual e automático, com gravação segura e backup. Continuar procura o estado válido mais recente. Preferências de áudio e conforto ficam separadas; vida e temporizadores são estados de sessão.

Cutscenes podem ser pausadas ou puladas sem perder suas consequências narrativas. Visitas iniciais às ilhas usam apresentações próprias e não devem se repetir depois de registradas. Eventos de recompensa e encerramento precisam acontecer uma única vez.

## 10. Encerramento e homenagem

A vitória liberta o gigante, abre o caminho ao novelo e conduz à celebração na vila. Baltazar revela sua identidade como artesão dos guizos e oferece ajuda com o cachecol. A história termina com a ideia de que o presente ganha valor pela experiência e pelos vínculos construídos durante a jornada.

Uma homenagem independente, acessível em Créditos no menu inicial, apresenta o depoimento pessoal sobre Ho e Granulado, fotografias originais, letreiro e piano. A sequência pode ser pausada ou encerrada sem alterar o progresso da campanha.

## 11. Balanceamento e conferência

São ajustáveis: dano e alcance, duração de carga, distâncias de travessia, resistência e críticos dos barris, recompensas, preços dos contratos, atributos dos inimigos e tempos da batalha do chefe.

A conferência prioriza:

1. Completar o percurso do tutorial ao encerramento, sem bloqueios de progressão.
2. Confirmar que troca, puxada, escalada, âncoras e estilingue têm resposta clara e destinos seguros.
3. Conferir salvamento, continuação, recompensas únicas e compatibilidade de perfis anteriores.
4. Avaliar legibilidade da mira, interfaces em 16:9 e 4:3, câmera e opções de conforto.
5. Testar sinais dos ataques, recarga das bombas, três guizos e comportamento da equipe no coliseu.
6. Verificar cutscenes assistidas e puladas, restauração de controles e ausência de obstruções nos enquadramentos.

As notas do projeto registram implementações e verificações focadas dos sistemas. Isso não equivale a certificar uma versão final distribuível. Permanecem sujeitos a avaliação humana a duração completa, o ritmo, a dificuldade e a clareza do aprendizado. Testes devem usar perfis temporários e preservar os saves reais.

## 12. Escopo desta versão

A campanha reúne uma vila, duas ilhas de aventura, um templo com um chefe e o encerramento. O mapa de testes é uma ferramenta de desenvolvimento, fora do percurso narrativo. O GDD não acrescenta multiplayer, três chefes separados, monetização, requisitos de hardware não medidos ou um cronograma de lançamento.

Este documento consolida o design atual. Detalhes técnicos e resultados de cada tarefa permanecem nas notas do SecondBrain; alterações futuras devem manter ambos coerentes.
