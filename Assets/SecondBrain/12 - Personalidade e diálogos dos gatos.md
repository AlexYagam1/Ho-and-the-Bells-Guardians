# Personalidade e diálogos dos gatos

O visual do jogador também é compartilhado com a recuperação de void e a entrada no portal. `PortalActive` impede começar conversas durante a sequência e o carrossel. Ver [[13 - Void, vidas e mira]] e [[14 - Ilha base e portais]].

## Autoria no Inspector

**Aparência integrada:** `CatPersonality` inclui **Paleta do gato**, com cinco assets de paleta; `CatAppearance` aplica a mudança aos NPCs. Os IDs e textos foram preservados. A cabine também permite alternar formato, cor e equipamento para inspeção. Ver [[15 - Texturas cartoon dos gatos]] e [[16 - Apresentação, cabine e configurações]].

Selecione um NPC em `Cat NPC Demo`. O componente **Cat Dialogue Actor** mostra a referência da personalidade e, abaixo, o editor **Personalidade — nome e falas**. Também é possível abrir os quatro assets em `Assets/Settings/CatPersonalities`.

- **Nome do gato**: nome mostrado na tag e, durante a conversa, num painel no canto superior esquerdo da tela.
- **Instruções obrigatórias**: blocos com ID permanente, disponibilidade inicial e frases em ordem.
- **Frases aleatórias**: frases usadas depois de concluir as instruções disponíveis. Não há repetição imediata quando existem alternativas.
- Preserve `catId` e IDs dos blocos ao editar nomes/textos, pois identificam o progresso salvo. Use um asset próprio com identidade diferente para um NPC novo; não compartilhe a identidade entre personagens distintos.
- Os quatro nomes são provisórios descritivos dos modelos; todas as frases são demonstrações editáveis, não fatos da história. `introduction` começa liberado; `next-instruction` é um exemplo bloqueado de instrução futura.

`CatPersonality` é um ScriptableObject que armazena a autoria; `CatDialogueActor` contém apenas estado de execução e vínculo com o NPC. `CatNpcAssets.CreatePrefab` preserva os assets de personalidade ao regenerar a demonstração. Para uma cena nova com player e os gatos, use **Ho & Grão/Instalar diálogos dos gatos**, fora do Play Mode. O comando recusa instalar outro coordenador na mesma cena.

## Controles e fluxo

- Aproxime-se de um gato a até **3,5 m**: **E — conversar com [nome]** identifica o NPC disponível mais próximo, com linha de visão livre. Não há distância mínima nem exigência de mirar na cabeça. O jogador precisa estar no chão, e o NPC não pode estar numa travessia aérea. O alcance é editável em **Cat Dialogue / Cat Dialogue Controller / Distância máxima de interação**.
- **E** inicia e avança as frases obrigatórias; após a última, outro E conclui o bloco e fecha a conversa. Cada conversa usa um bloco. Sem blocos pendentes, mostra uma frase aleatória; E fecha.
- **Pular diálogo**, clicável à direita da ponta em V do balão, conclui o bloco obrigatório atual e fecha a conversa. Para frases aleatórias, apenas fecha.
- **Esc** abre a pausa preservando frase, câmera e conversa. Continuar volta à mesma frase, sem liberar os controles de movimento.
- **Voltar para base** ou **Menu inicial** pela pausa cancela a conversa sem concluir o bloco atual. Na próxima interação, esse bloco recomeça pela primeira frase. Conclusões anteriores permanecem salvas.
- Jogador e NPC ficam parados e se viram um para o outro. Os demais gatos continuam passeando; pausa por Esc congela o mundo. O NPC retoma seu destino anterior, compensando seus temporizadores pelo tempo de conversa.

```mermaid
flowchart TD
    Perto[NPC disponível mais próximo até 3,5 m] -->|E| Pendente{Instrução pendente?}
    Pendente -->|Sim| Ordem[Frases em ordem]
    Pendente -->|Não| Sorteio[Uma frase aleatória]
    Ordem -->|E após a última / Pular| Salvar[Concluir bloco e salvar]
    Sorteio -->|E / Pular| Fim[Primeira pessoa]
    Salvar --> Fim
    Ordem -->|Esc| Pausa
    Pausa -->|Continuar| Ordem
    Pausa -->|Base / Menu| Cancelar[Cancelar sem concluir]
```

## Tags, balão e câmera

- Tags seguem um ponto a 1,5 m acima da raiz do NPC, viradas para a câmera por projeção em Canvas de overlay. `headOffset` é editável no ator.
- Fundo `#272727`, alfa 240/255; texto branco. Opacidade da tag chega a zero a 10 m e ao máximo a 3 m, com interpolação suave por distância. Paredes ocultam tags e impedem iniciar interação.
- A tag do interlocutor some durante o diálogo. O balão contém somente a frase, com ponta triangular descendente, botão de pulo à direita da ponta e indicação de E abaixo. O balão acompanha a posição projetada da cabeça e respeita margens da tela.
- O nome do interlocutor aparece num painel separado no canto superior esquerdo, com texto branco e fundo cinza escuro, respeitando a safe area. Esse painel desaparece quando a conversa termina.
- `Cat Dialogue Canvas` usa escala Expand 1920 × 1080, sortingOrder 50, abaixo do menu de pausa (100).
- `Conversation Cinemachine` é uma câmera virtual passiva de prioridade 100, FOV 55°, near clip 0,05 m. `DialogueCameraRig` posiciona a câmera atrás e à direita do jogador, a partir do offset (1,3; 2,1; -2,4), mirando o par com proteção por SphereCast de raio 0,18 m. Offset, máscara e duração de transição são editáveis.
- O blend de conversa usa 0,35 s e restaura a configuração anterior do Brain ao terminar. O modelo do player permanece visível até concluir o blend de retorno.
- `Dialogue Only Player Cat`, filho do jogador, usa provisoriamente G.Calda Fina e Idle, sem navegação de NPC. Fica inativo na primeira pessoa. Não foram adicionadas mãos ou terceira pessoa fora da conversa.

## Integração e progresso salvo

- `CatDialogueController.UnlockInstruction(string catId, string blockId)` libera e salva uma instrução existente; retorna false para IDs desconhecidos. A futura história deve chamar esse método. O bloco passa a ter prioridade na próxima conversa.
- `DialogueCompleted(catId, blockId, skipped)` é emitido ao concluir ou pular um bloco. Nenhum sistema de missões foi criado.
- `DialogueProgress` guarda blocos liberados/concluídos em `Application.persistentDataPath/cat-dialogue.json`, versão 1, com `.tmp`, flush e substituição atômica, além de `.bak`. Ao detectar primário corrompido/formato incompatível, tenta o backup. Falha de escrita mantém o estado em memória e registra aviso.
- Somente o bloco inteiro é confirmado. Não são persistidos frase atual, câmera, sorteio ou conversa parcial. Não há save global de posição/mapa.
- `AdventurePlayerInput.DialogueActive` e `SetDialogueActive(bool)` bloqueiam captura de cursor, movimento e visão durante o diálogo. O motor não simula enquanto esse bloqueio estiver ativo; a retomada da pausa respeita esse bloqueio.
- As saídas Base/Menu de `PauseMenuController` chamam `Abort()` antes de teleporte/troca de cena. Bloqueios e câmera são liberados na desativação do coordenador.

## Validação e limites

- Testes isolam o progresso em arquivos de `Temp/DialogueValidation`, sem concluir os diálogos do save real.
- `Tools/Menu/ValidateDialogueProgress.cs`: escrita/leitura em nova instância, liberação/conclusão de instrução, primário corrompido, recuperação por backup e versão incompatível.
- `Tools/Menu/ValidateCatDialogue.cs`: ordem obrigatória, reinício após cancelamento pela base, pausa/retomada sem vazar controle, conclusão persistida, aleatório sem repetição imediata, nova instrução prioritária e botão Pular.
- `Tools/Menu/ValidateCatInteractionInput.cs`: tag próxima/intermediária/distante, parede ocultando tag e bloqueando alvo, seleção e interação por E virtual, balão substituindo tag.
- `Tools/Menu/ValidateDialogueRangeAndLayout.cs`: seleção contínua a 0,3 / 0,6 / 1 / 2 / 3,45 m, rejeição a 3,6 / 5 m, interação sem mira na cabeça, nome ancorado no canto superior esquerdo e botão de pulo ao lado da ponta. Passou após a correção do alcance; o roteiro completo de diálogo também passou novamente.
- No Unity 6000.6.5f1, os três roteiros passaram. O diálogo foi inspecionado em 1920 × 1080 e 960 × 720; a ponta do balão gera três vértices e o NPC fica voltado para o jogador. Capturas temporárias ficam em `Temp/DialogueValidation`.
- Retorno ao menu pela pausa foi validado com instrução em andamento: o bloco permaneceu não lido, a cena MainMenu abriu e tempo/áudio foram restaurados.
- Regressões: 66 verificações de movimento, input por dispositivos virtuais, `ValidateMenu.cs` e `ValidatePause.cs` passaram. A checagem de GUIDs/metas passou em 43 assets alterados. Nenhum build distribuível foi gerado; as verificações foram feitas no Editor.
- Vozes, escolhas ramificadas, missões reais e gamepad de interação continuam pendentes. Corpo e mãos em primeira pessoa estão implementados em [[18 - Combate e party]].

## Relações

- [[00 - MOC]]
- [[03 - Input e controles]]
- [[06 - Player e câmera]]
- [[08 - Gatos NPCs]]
- [[11 - Menu de pausa]]

## Integração da campanha

Veja [[21 - Campanha e livro]] para o fluxo atual de Ho/Grão, livro, tutorial, save de campanha, âncoras, range e chefe. A nota registra a integração posterior e os resultados verificados; detalhes anteriores desta página podem descrever o modo de testes.

## Atualização do tutorial e da vila
Ver [[22 - Tutorial guiado e colisões]] para o mentor na parte baixa, retomada, nomes e colisões reais das casas. A descrição anterior do treino atrás da colina foi substituída.


## Baltazar e marcas de encenação

Ver [[27 - Baltazar e encenação no piso da arena]]: o Templo usa posições de atores autoradas no piso; o gigante redimido revela seu nome na vila e fica disponível para conversar após os créditos. A identidade do ator é independente do nome mostrado na legenda.
