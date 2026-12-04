# Mercador, contratos e arraste de cartazes

Implementado em 04/12/2026. Relacionados: [[23 - Acabamento visual e Quadro]], [[18 - Combate e party]], [[21 - Campanha e livro]] e [[17 - Sons e ambientação]]. Unity 6000.6.5f1, sem mudança de pacotes.

## Correção do Quadro

O arraste deixou de clonar um PartyPoster inteiro. RecruitmentMenu mantém uma única representação visual, sem handlers ou raycasts. Ela é removida antes de processar o drop, ao soltar fora, ao fechar, ao perder foco e na destruição. A reconstrução desativa os cartazes antigos antes de destruí-los no fim do frame. Assim, o drop que recria/destrói o objeto de origem não depende mais de receber OnEndDrag nesse objeto para limpar a imagem.

Gatos bloqueados aparecem dessaturados e com indicação de contrato; não podem ser arrastados nem inseridos pela validação da equipe. Ho e Grão continuam obrigatórios.

## Mercador e desbloqueios

Tobias (`cat-2`, personalidade e nome editáveis preservados) passou a ficar em frente à House02 da vila. O indicador azul flutua sobre ele e a banca mostra CONTRATOS · E. Mirar no gato ou expositor e usar E abre a loja em câmera frontal com cursor livre. Voltar/Esc fecham sem pausar o jogo. A loja usa pergaminho espacial, retratos, preços e saldo; sons respeitam Gameplay.

Disponíveis desde o início: Ho, Grão, Brasa e Órion. Os contratos são permanentes e liberam o gato para escolha no Quadro, sem adicioná-lo automaticamente à equipe:

| Gato | Moedas |
|---|---:|
| Nimbo | 3 |
| Maré | 3 |
| Faísca | 4 |
| Neve | 4 |
| Cosmo | 5 |
| Lótus | 6 |

Os valores ficam nos PartyCharacter.contractPrice. RecruitmentContracts valida saldo e desbloqueio; PartySession.TrySpendCoins aplica o débito. A compra grava o autosave existente com o evento `recruit-contract:<id>` e saldo no mesmo estado. Compra repetida é rejeitada sem cobrar. Se a gravação falhar, desfaz o evento e devolve as moedas.

A migração `recruit-contracts-v1` preserva os integrantes já selecionados em saves anteriores, concedendo os contratos correspondentes em memória. IDs, composição, ordem, moedas e demais eventos permanecem compatíveis; não foi necessário trocar a versão do formato. Nova aventura aplica os bloqueios padrão.

## Barris nas fases

VillageEconomySetup distribui 16 barris em IslandOne, 16 em IslandTwo e oito nas bordas de Temple. Mantidos os barris anteriores da vila e campo de testes. Os 40 novos têm IDs exclusivos por cena, assentamento em superfície plana e separação de áreas seguras, portais, joias, puzzles e estilingues; o centro do combate do templo permanece livre.

Reutilizam BreakableBarrel e os prefabs existentes: terceiro golpe válido quebra, IDs de ataque repetidos não contam, 25% coração / 50% moeda / 25% sem item. O estado quebrado continua pertencendo à sessão. Geradores da campanha reaplicam a economia e os novos barris. Navegação e oclusão das cenas afetadas atualizadas.

## Conferência focada

- 24 verificações do Quadro/contratos: ciclo de drop com destruição da origem e espera de frames, dez cartazes únicos sem cópia órfã, rejeição de irmão/reserva e bloqueado, cancelamento, preços, saldo insuficiente, compra repetida, save/leitura, migração e abertura/fechamento da loja.
- Falha de gravação provocada em perfil temporário: moedas devolvidas e gato mantido bloqueado.
- Barril conferido com ataque repetido e três IDs distintos: quebra exatamente no terceiro golpe.
- 40 barris conferidos nas três cenas: quantidades, IDs exclusivos, referências de loot e exclusão de áreas seguras.
- Loja inspecionada visualmente em 4:3; legenda, preços, retratos e Voltar cabem no expositor.

Artefatos locais: Temp/EconomyValidation e Screenshots/Economy. Testes usaram perfil temporário; suites extensas de modelos/campanha não foram repetidas.

Comparação final: nove saves reais com os mesmos hashes. Perfil temporário retirado da SessionState; Editor fora do Play Mode na ilha base, sem erros ativos de compilação.

## Impactos e travessia atualizados
Ver [[25 - Impactos e subida vertical]]. Os tipos exibidos agora são tricoteiro/utilitário. Barris admitem críticos; as âncoras passaram a exigir círculo amarelo e transporte vertical; Ruínas e sequências narrativas foram revisadas.
