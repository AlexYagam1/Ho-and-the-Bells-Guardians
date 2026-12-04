# Menu inicial

## Fluxo confirmado

`Assets/Scenes/MainMenu.unity` é a primeira cena em `EditorBuildSettings`; `SampleScene` permanece habilitada como mapa do modo teste. A cena do menu usa Canvas uGUI e não instancia o jogador nem os NPCs.

- Título central superior: **Ho & Grão**.
- Subtítulo: **e os guardiões dos guizos**.
- **Jogar** abre a seleção de modo; **Modo teste** carrega `Assets/Scenes/SampleScene.unity` de forma assíncrona.
- **Configurações** abre o painel de conforto da câmera, linhas de velocidade e cor da mira. **Créditos** e **Modo normal** permanecem desativados. O fundo agora usa a skybox com ilhas; a imagem anterior foi preservada no projeto. Ver [[16 - Apresentação, cabine e configurações]].
- **Voltar**, Esc e B do controle retornam da seleção ao menu principal.
- **Sair** fecha o aplicativo no player; no Editor, encerra o Play Mode.
- Durante o modo teste, Esc abre o [[11 - Menu de pausa]], de onde é possível carregar MainMenu novamente. A transição restaura o tempo e o áudio antes de abrir o menu inicial.
- Durante o carregamento, todos os botões são desativados e cliques repetidos são ignorados.

```mermaid
flowchart TD
    Inicio[MainMenu] --> Jogar[Jogar]
    Jogar --> Modos[Seleção de modo]
    Modos --> Teste[Modo teste]
    Teste --> Cena[SampleScene]
    Modos --> Voltar[Voltar / Esc / B]
    Voltar --> Inicio
    Inicio --> Sair[Sair]
```

## Edição e apresentação

- `Main Menu Canvas/Background Image - replace texture here`: componente **Raw Image**, campo **Texture**, permite substituir o fundo. O `Aspect Ratio Fitter` usa preenchimento com recorte; ajuste **Aspect Ratio** para a proporção da nova imagem.
- Fundo provisório: `Assets/Art/UI/MenuBackground.png`, paisagem diurna com céu azul, sol, nuvens claras, colinas e árvores verdes; gerado localmente pelo setup do Editor, mantendo o GUID da textura.
- Título, subtítulo, divisor e textos fora dos botões usam verde escuro para contraste com o fundo claro. A sobreposição do fundo é quente e tem apenas 3% de opacidade.
- Título, subtítulo, painéis, textos e botões estão serializados na cena e podem ser editados pela hierarquia.
- Canvas escala a partir de 1600 × 1000 com política Expand. O conteúdo aplica `Screen.safeArea`; o fundo cobre a tela.
- `MainMenuController` controla telas, foco, cursor livre, retorno, carregamento e saída.
- `Menu EventSystem` usa `InputSystemUIInputModule` e ações padrão. Há seleção inicial e navegação por direcional/teclado; controles desativados são ignorados.
- `Assets/Editor/MainMenuSetup.cs` contém o gerador inicial (menu **Ho & Grão/Criar menu inicial**); recusa sobrescrever uma cena existente.
- Com MainMenu aberta e fora do Play Mode, **Ho & Grão/Aplicar cenário diurno ao menu** regenera a imagem provisória e aplica a paleta diurna na cena existente, preservando os botões e suas ações. Essa operação substitui a imagem de fundo no caminho acima.

## Validação

- Validado em Play Mode no Unity **6000.6.5f1**: título/subtítulo, textura atribuída, cursor livre, estados desativados, submit em Jogar, clique em Voltar, foco por tela e navegação que pula itens indisponíveis.
- `Tools/Menu/ValidateMenu.cs` executa essas verificações pelo `unity command script eval --file Tools/Menu/ValidateMenu.cs` com a cena MainMenu em Play Mode.
- Acionar Modo teste carregou SampleScene com exatamente um `AdventurePlayerMotor`, removeu o menu e manteve o loop de frames ativo, sem erros no Console.
- O botão Sair foi acionado em Play Mode e encerrou a execução, restaurando MainMenu no Editor.
- O verificador de GUIDs encontrou quatro referências ausentes preexistentes em `Assets/Settings/DefaultVolumeProfile.asset` (linhas 78, 119, 264 e 833). Esse perfil não foi alterado nesta tarefa; nenhum erro foi apontado nos assets novos do menu.
- Tema diurno conferido na Game View em 1920 × 1080 (16:9, menu principal) e 960 × 720 (4:3, seleção de modo): textos e controles legíveis, fundo cobrindo a tela. O recorte lateral do cenário em 4:3 é esperado pela política de preenchimento.
- Após a troca visual, `ValidateMenu.cs` passou novamente e Modo teste carregou SampleScene com o jogador presente.
- Pendente: teste físico de gamepad e saída em executável compilado. Não foi produzido um build nesta tarefa.
- Mapas do modo normal, telas de opções/créditos e arte definitiva continuam pendentes.

## Relações

- [[00 - MOC]]
- [[02 - Cena atual]]
- [[03 - Input e controles]]
- [[04 - Base técnica]]

## Integração da campanha

Veja [[21 - Campanha e livro]] para o fluxo atual de Ho/Grão, livro, tutorial, save de campanha, âncoras, range e chefe. A nota registra a integração posterior e os resultados verificados; detalhes anteriores desta página podem descrever o modo de testes.


## Créditos de homenagem

O livro inicial inclui a opção Créditos. Ver [[28 - Créditos e homenagem a Ho e Granulado]] para depoimento, fotografias, melodia no grupo Ambiente, controles e tempos. A homenagem não altera o progresso da campanha.
