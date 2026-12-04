# Build Windows

Em 04/12/2026 foi gerada a build `Builds/Windows/Ho e Grao.exe`, com Unity 6000.6.5f1, StandaloneWindows64 e backend Mono2x. Build normal, sem Development, depuração ou execução automática do player. Preservadas as configurações existentes.

Seis cenas habilitadas incluídas, na ordem atual: MainMenu, SampleScene, BaseIsland, IslandOne, IslandTwo e Temple. A compilação foi feita no Editor aberto via Pipeline, sem alterações de gameplay.

## Resultado confirmado

- BuildResult: Succeeded; zero erros e um aviso.
- Tamanho informado pelo BuildReport: 401.600.850 bytes; duração: 308.011 ms (aproximadamente 5 min 8 s).
- Existência de executável, pasta Data e UnityPlayer.dll conferida no disco. Nenhuma execução do jogo ou teste foi realizada, conforme pedido do usuário.
- O aviso informa 36 malhas com pré-bake de colisão desativado na importação. O Unity ainda executou o pré-bake automático nesta build; alerta de compatibilidade para versões futuras, não falha desta compilação. Não foram alterados importadores nesta tarefa.
- Resumo do relatório em `Builds/Windows-build-report.json`. A pasta BackUpThisFolder_ButDontShipItWithYourGame é backup de depuração e não precisa ser distribuída. Os demais dados e bibliotecas devem acompanhar o executável.

Não foi feita validação de execução, desempenho ou campanha nesta build. Relações: [[00 - MOC]], [[04 - Base técnica]], [[21 - Campanha e livro]], [[29 - GDD resumido]].
