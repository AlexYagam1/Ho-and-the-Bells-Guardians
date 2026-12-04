# 27 — Baltazar e encenação no piso da arena

## Encenação

A apresentação do Desfiador e a redenção no Templo passam a usar três `NarrativeActorMark` autorados, separados do palco móvel: Ho em (-2; 0,02; -4), Grão em (2; 0,02; -4) e o gigante em (0; 0,02; 3). A conversa fica voltada ao centro da arena. Não há busca de piso por cima do teto ou dependência da presença da gaiola; o fallback do Templo também usa a altura do ponto de encenação.

`NarrativeStaging` conserva e restaura posição e rotação do palco, poses locais, ativação dos atores e aparência temporária do gigante. A redenção usa a paleta amigável e guarda a agulha. Os olhares e pequenos pulos continuam vinculados ao ator correto.

Os geradores `CampaignPolishSetup`, `BossColiseumSetup` e `BaltazarSetup` mantêm a configuração ao regenerar as cenas. Não foi alterada a geometria da arena nem a mecânica de combate.

## Identidade

Durante a luta, ele continua sendo O Desfiador. Na volta à vila revela ser Baltazar, antigo artesão dos guizos, que esqueceu sua função de reunir os gatos ao se isolar na obsessão por protegê-los.

O encerramento mantém aproximadamente 60 segundos e nove falas. Ho pergunta seu nome; Baltazar conta sua relação com os guizos e oferece ajuda com o cachecol. Permanecem as falas de Ho e Lia sobre o presente e a história, a brincadeira de Grão sobre o sofá e o agradecimento final.

`NarrativeSequence.Line.actorId` é opcional: quando vazio usa `speaker`, preservando as sequências anteriores. As falas de Baltazar apontam para o ator técnico `Desfiador`, enquanto a legenda usa o nome editável da personalidade central `Assets/Art/Campaign/Baltazar.asset`. IDs de campanha, vitória, encerramento e demais personagens foram preservados.

## Morador após os créditos

Baltazar fica na lateral da praça, próximo à oficina, em X=-8/Z=-86, apoiado no terreno. Mantém porte gigante, colisão correspondente, aparência amigável e repouso animado. Não percorre escadas nem rotas da vila. Não possui combate, contratos, recrutamento ou recompensas.

O controlador `BaltazarResident` ativa o morador somente quando `CampaignStore.Data.finished` está verdadeiro. Durante o primeiro encerramento, aparece apenas o ator da cutscene. Um save concluído anterior à adição do personagem já o disponibiliza, sem novo evento obrigatório e sem repetir o final.

Mirar e pressionar E inicia o diálogo existente. E/clique esquerdo avançam; o botão de pular continua disponível. A primeira conversa tem três falas e usa o ID `dialogue:baltazar:welcome`. Conversas posteriores usam frases sobre reparar os guizos, reconstruir laços e aprender com os irmãos. O registro faz parte do progresso narrativo existente, sem nova versão de save.

A lista do controlador de diálogos inclui moradores inicialmente inativos. A câmera de conversa considera a altura de Baltazar, preservando o enquadramento anterior para gatos comuns.

## Conferência

42 verificações focadas aprovadas: 38 de encenação/pós-jogo/conversa e quatro de etiqueta, texto e avanço do diálogo. Artefatos locais em `Temp/BaltazarValidation`, imagens em `Screenshots/Baltazar` e roteiro reproduzível em `Tools/Baltazar/ValidateBaltazar.cs`. Usar somente perfil temporário; não repetir a suíte de combate.

## Relações

- [[00 - MOC]]
- [[12 - Personalidade e diálogos dos gatos]]
- [[21 - Campanha e livro]]
- [[23 - Acabamento visual e Quadro]]
- [[26 - Coliseu e batalha dos três guizos]]


### Resultados observados

- Apresentação (~32 s de jogo) e redenção (~16 s de jogo) assistidas integralmente e também puladas; personagens permaneceram no piso, poses/rotações e controle restaurados.
- Encerramento de aproximadamente 60 s assistido integralmente; nome Baltazar e pulinho associados ao ator técnico Desfiador, sem residente duplicado na cena.
- Morador ativado após créditos, estacionário e navegável; mira o reconhece, primeira conversa de três falas e falas posteriores disponíveis, sem moedas/recompensas.
- Save versão 1 concluído sem eventos de Baltazar carregou um único morador acessível e não repetiu o final. Não houve migração destrutiva de IDs.
- Inspeção de imagens confirmou os personagens no piso e a aparência amigável na vila. A reativação do modelo inicialmente reapresentava a agulha; a ocultação agora acompanha o evento de atualização visual durante a redenção e a residência.

O roteiro usa espera de até 90 s para o encerramento de 60 s após a viagem e um perfil de pós-jogo com tutorial concluído. A suíte de combate não foi repetida.


### Finalização

A etiqueta de nome e o controlador de conversa registram também atores inicialmente inativos. Conferidos: etiqueta Baltazar após ativação, balão legível, nome do falante, avanço e pulo. Imagens em `Screenshots/Baltazar/arena.png`, `redemption.png`, `ending.png` e `dialogue.png`.

Nove arquivos de save reais comparados por SHA-256 antes/depois, nenhum alterado. Perfil temporário removido da SessionState; Editor fora do Play, na BaseIsland, com auto-tick desligado. As alterações são de encenação, diálogo e NPC dinâmico; não houve nova geometria estática nem rebake das navegações/oclusão.

A verificação global de metadados continua apontando somente as quatro referências preexistentes do `DefaultVolumeProfile.asset`, já registradas em [[26 - Coliseu e batalha dos três guizos]]. Nenhum novo GUID ausente/duplicado foi encontrado.
