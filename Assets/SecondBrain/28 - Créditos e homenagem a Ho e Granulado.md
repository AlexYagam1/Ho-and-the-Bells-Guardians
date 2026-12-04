# 28 — Créditos: homenagem a Ho e Granulado

## Acesso e conteúdo

O livro do menu inicial possui cinco opções: Nova aventura, Continuar, Configurações, Créditos e Sair. Créditos abre uma homenagem em tela inteira, preta, com fonte branca. O acesso independe de campanha iniciada ou finalizada.

O depoimento fica no TextAsset `Assets/Art/Tribute/Depoimento.txt`. O texto pessoal foi preservado, incluindo “desenvolvido feito”, “me acom-... Eu os acompanhei crescendo.” e “calda volumosa”. A única substituição de palavras autorizada foi “fugidas noturnas” por “fugas”. Os colchetes externos eram delimitadores e não são exibidos. Parágrafos têm espaçamento de leitura.

## Fotografias e letreiro

As seis fotografias fornecidas pelo usuário foram copiadas sem edição. SHA-256, dimensões e ordem estão em `Assets/Art/Tribute/manifest.json`; nenhuma imagem depende da pasta temporária no jogo. Importação como sprites, sem compressão de textura ou mipmaps; proporção preservada e sem recorte.

O letreiro dura aproximadamente 90 s, com máscara central e gradientes pretos nas bordas de entrada/saída. O aparecimento gradual ocorre pela subida do texto, sem digitação. Fotos laterais alternam a cada 18 s: dois segundos de fade-in, 14 s visíveis e dois de fade-out.

1. Granulado_01 — esquerda, legenda Granulado.
2. Granulado_02 — direita, legenda Granulado.
3. Ho_01 — esquerda, legenda Ho.
4. Ho_02 — direita, legenda Ho.
5. Ho_03 — esquerda, legenda Ho.

Após a última linha sair, a sexta fotografia aparece centralizada: dois segundos de entrada, seis segundos em exibição com zoom de 100% a 106%, dois segundos de saída. A mensagem “em agradecimento pelos meus dois pequenos, obrigado por jogar...” entra em dois segundos, permanece seis e desaparece em dois. Transições do/para o livro duram 0,75 s. Duração total prevista sem pausas: aproximadamente 111,5 s.

## Áudio e controles

A melodia original `MelodiaDosPequenos.wav` foi sintetizada para a homenagem, sem voz, percussão, samples ou material baixado. Fonte reproduzível em `Tools/Tribute/create_music.py`: timbre suave semelhante a piano, 64 BPM, 30 s em loop, pequenas reflexões e fades musicais. Medidas do arquivo estão em `music-source.json` (pico aproximadamente -1,94 dBFS, RMS -13,81 dBFS antes do mixer).

A música usa o grupo Ambience e respeita o volume Ambiente existente. Sons do menu que estavam tocando são pausados e retomados ao sair; sons que já estavam parados não são iniciados.

- Espaço: pausa/retoma texto, imagens e melodia.
- Esc, botão Voltar ou botão de voltar do controle: encerra a homenagem com fade.
- Enter/submit pode acionar Voltar; Espaço não dispara o botão enquanto pausa a apresentação.
- Reabrir reinicia o tempo e todas as imagens. Sair enquanto pausado também restaura o menu.

O controlador usa tempo não escalado, independente do TimeScale da exploração. Durante a homenagem, o Canvas do livro fica oculto e não recebe cliques; seu foco é restaurado ao retornar. Nenhum progresso ou save é criado por assistir aos créditos.

## Implementação e conferência

`TributeCreditsDefinition` reúne textos, imagens, áudio e tempos editáveis; asset `Assets/Art/Tribute/Homenagem.asset`. `TributeCreditsController` gerencia os estados de abertura, letreiro, foto conjunta, agradecimento, pausa e retorno. O gerador `TributeCreditsSetup.Install` importa os assets e liga a definição ao livro inicial; `CampaignSetup.Book` mantém essa ligação em futuras regenerações.

A UI reutiliza uGUI e os componentes existentes. Referências locais consultadas: UICanvas, UIBasicLayout, script-CanvasScaler e script-RectMask2D do pacote uGUI 2.6.0. Unity 6000.6.5f1 e pacotes preservados.

44 verificações focadas aprovadas, incluindo a sequência completa em tempo real. Roteiro em `Tools/Tribute/ValidateTribute.cs`, resultados em `Temp/TributeValidation`, imagens em `Screenshots/Tribute`. Não repetir combate ou campanha.

## Relações

- [[00 - MOC]]
- [[10 - Menu inicial]]
- [[17 - Sons e ambientação]]
- [[21 - Campanha e livro]]


## Resultados observados

- Menu inicial com cinco opções e Créditos entre Configurações/Sair; homenagem acessível em perfil vazio, sem iniciar campanha.
- Sequência completa assistida, percorrendo as cinco fotos na ordem e com os nomes corretos, seguida da fotografia conjunta, zoom e agradecimento exato. Retorno automático ao livro e foco no botão Créditos.
- Pausa manteve posição do letreiro e da melodia; retomada, volume Ambiente zero, saída antecipada, reabertura e saída enquanto pausado conferidos.
- Layout e imagens inspecionados em 1920×1080 (16:9) e 1280×960 (4:3), sem fotos sobre o texto. Nomes ficam próximos ao limite visível da fotografia, inclusive quando sua proporção deixa espaço livre no quadro.
- Cópias das seis fotografias comparadas por hash com os originais; bytes preservados. Depoimento exibido igual ao TextAsset, incluindo a única troca autorizada.
- Créditos não geraram save/progresso no perfil temporário; combate e campanha não foram repetidos.

O roteiro considera conteúdo mais curto que o recorte em 4:3 e restaura a resolução anterior, removendo apenas as resoluções temporárias criadas na conferência. A execução final passou.

O verificador global de metadados continua apontando somente as quatro referências antigas do DefaultVolumeProfile, já descritas em [[26 - Coliseu e batalha dos três guizos]], sem novos problemas de GUID nos assets da homenagem.


### Finalização

Nove arquivos de save reais comparados por SHA-256 antes/depois: nenhum alterado. Perfil temporário removido da SessionState, auto-tick desligado e Editor fora do Play, na MainMenu. Console sem erros de compilação/execução na conferência final. O ajuste final de distância das legendas foi inspecionado em `Screenshots/Tribute/caption-final.png`.

As fotografias permanecem byte a byte iguais aos anexos. Não houve alteração de pacotes, montagem de novas fases nem execução de suítes de combate/campanha.
