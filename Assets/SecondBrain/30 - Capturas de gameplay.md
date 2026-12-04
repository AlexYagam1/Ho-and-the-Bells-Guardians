# Capturas de gameplay com Radeon

Em 04/12/2026 foram produzidos 12 GIFs de até 2 segundos e 12 clipes MP4 em `Capturas do jogo/Gameplay pura`, com dez originais Radeon e índice visual. A gravação foi iniciada/encerrada com Ctrl + Shift + E pela UI Windows.

Primeira pessoa mantida para caminhada, segundo salto, golpes, barris, trilho, âncora e visão dos companheiros. Estilingue e cutscenes preservam suas câmeras próprias. Não foi criada câmera de captura. O recorte remove o Editor e mantém o conteúdo da Game View; exportação em 960 × 538, GIFs a 20 fps e MP4 a 30 fps sem áudio. Originais mantêm áudio e molduras.

O roteiro efêmero `Tools/Capture/PureGameplayCapture.cs` executa os sistemas existentes e posiciona atores entre tomadas no perfil `Temp/GameplayCapture/Profile`. Não é instalado nas cenas nem altera o gameplay persistente. Não se trata de uma partida contínua por controle manual. As tomadas antigas feitas com câmera de demonstração ficaram fora da seleção final.

Conferência: duração dos GIFs medida pelos quadros via Pillow; máximo de 2 segundos. Quadros de todas as tomadas e índice visual inspecionados. Nove saves reais comparados com baseline SHA-256, sem alterações. Editor fora do Play Mode, perfil temporário desconectado e auto-tick desligado ao encerrar. Nenhuma cena foi salva durante a captura. Exportador reproduzível: `Tools/Capture/ExportGameplayGifs.py`; cortes em `manifesto.json`.

Relações: [[00 - MOC]], [[19 - Estilingue]], [[23 - Acabamento visual e Quadro]], [[25 - Impactos e subida vertical]], [[26 - Coliseu e batalha dos três guizos]], [[29 - GDD resumido]].
