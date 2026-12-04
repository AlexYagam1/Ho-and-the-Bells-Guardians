# 26 — Coliseu e batalha dos três guizos

## Implementação

A cena `Assets/Scenes/Temple.unity` usa agora um coliseu circular de 48 m úteis numa ilha de aproximadamente 68 m. Os modelos originais foram criados em Blender: piso, ilha fechada, muralhas de 9 m, arquibancadas, arcos, colunas, vigas, correntes, gaiola, escotilha, alavancas e barril gigante. Fontes em `Tools/Boss/Source`; geração em `Tools/Boss/create_coliseum.py`; FBXs e manifesto em `Assets/Art/BossColiseum`. Não foram alterados Blender originais do usuário.

Quatro alavancas ficam a cerca de 20 m do centro. O portal e a área segura permanecem fora da arena. O portão fecha quando o jogador entra suficientemente para os companheiros acompanharem. Há navegação própria para o gigante (raio 1,3 m/altura 4,6 m) e para a party. Oito barris comuns continuam nas bordas e conservam recompensas/persistência anteriores.

## Alavancas e bombas

Somente utilitários usam a lã: carregar e soltar botão direito, mirando no prendedor, até 25 m e sem parede. O pilar inteiro não conta como alvo. As quatro alavancas compartilham uma gaiola; um acionamento bloqueia todos os outros imediatamente.

Ciclo: pronta → abrir escotilha (0,45 s) → queda central → fusível após tocar o piso (1,5 s) → explosão (raio 7 m) → reposição (12 s). O barril não possui collider de alvo, não pode ser deslocado e não explode por Hit. Pisca localmente e usa sons originais sintetizados, no grupo Gameplay. As alavancas indicam disponibilidade/recarga por cor.

Qualquer explosão que alcance a cápsula do chefe remove exatamente um guizo, em qualquer estado, e o interrompe por 2,5 s. Explosões repetidas pelo mesmo ID são rejeitadas. Causam seis pontos de dano nos Obscurus e nenhum dano na equipe. Hits comuns não danificam o chefe. A terceira bomba liberta o gigante e preserva vitória, três guizos, fade e encerramento existentes.

## Ataques e estados

`DesfiadorBoss` separa deslocamento NavMesh, preparação, ataque, recuperação, reação à bomba e libertação. Ciclo inicial: duas agulhadas → invocação → agulhada → supergrito.

- Agulha: faixa vermelha de 8 × 3 m, preparação de 1,5 s, direção travada no último segundo, um coração, recuperação de 1,5 s. Paredes bloqueiam. A animação Hit inicia antes do término da preparação para seu impacto coincidir com o dano.
- Invocação: deslocamento a uma posição periférica, pulo visual e esfera de lã escura. Repõe até três/quatro/cinco Obscurus conforme os guizos restantes, nunca mais de cinco vivos, até dois ranges. Sem respawn dos invocados.
- Supergrito: deslocamento ao centro; círculo fixo de 11 m e círculo crescente por cinco segundos. Causa dois corações uma vez por integrante da equipe dentro do raio horizontal, inclusive no ar/atrás de cobertura. Não atinge Obscurus. Recuperação de dois segundos.

A puxada antiga, onda baixa e argola de atordoamento deixaram a luta. A classe legada da argola permanece inerte por compatibilidade; não há instância no templo.

Companheiros priorizam invocados, interrompem ataques para fugir das áreas vermelhas e procuram uma saída navegável. Não recebem imunidade nem teleporte de esquiva. `PartyDamageBatch` resolve os membros atingidos antes de emitir notificações de derrota/troca; `CatHealth.TakeDamage` aceita quantidade inteira preservando chamadas antigas de um coração.

Pausa suspende FSM, fusível e recarga. Derrota coletiva desativa a gaiola, cancela invocados/projéteis e rejeita bombas tardias; Continuar recarrega o encontro. Morte individual mantém a recuperação existente. Guizos parciais não são salvos; vitória antiga continua válida. Nenhum formato de save foi alterado.

## Apresentação e regeneração

A introdução mostra o coliseu, a gaiola e uma alavanca antes do diálogo. Ho e Grão indicam a lã e a oportunidade de atrair o chefe ao centro. As marcações têm preenchimento translúcido com shader URP e contorno vermelho. Portões, escotilha e barril são excluídos da oclusão estática também nos geradores, evitando ocultações após movimento. Preferências de conforto e HUD existentes foram preservados.

Parâmetros editáveis: `Assets/Art/BossColiseum/Encounter.asset`. Geradores: `BossColiseumSetup` e `CampaignLevels.Temple`. Áudios originais: `Tools/Boss/create_audio.py`.

## Conferência focada

Artefatos locais: `Temp/BossValidation` e scripts reproduzíveis em `Tools/Boss`.

- Geometria: quatro alavancas, apoio real, aproximação navegável, uma gaiola, ausência da argola, oito barris comuns, área segura fora da arena e duas navegações.
- Execução: bloqueio de hits comuns; grito com dois corações e sem repetição; queda/fusível/recarga e pausa; bombas acertadas/erradas; dano nos Obscurus sem fogo amigo; invocações limitadas; FSM; terceira bomba; limpeza; save/fade/encerramento.
- Integração: parede bloqueando agulha e lã; limites da faixa; direção travada; tricoteiro sem carga; troca real para Ho; prendedor reconhecido por mira; escotilha acionada pelo fluxo real da lã; companheiro saindo da área; derrota coletiva sem troca dupla; bloqueio de vitória tardia; reinício com sete corações.

Perfis temporários foram usados via `Campaign.TestRoot`, sem usar saves reais. A suíte extensa de campanha/modelos e a duração de uma partida humana não foram repetidas. Ajuste de dificuldade e duração da luta com jogadores humanos permanece pendente.

## Relações

- [[00 - MOC]]
- [[18 - Combate e party]]
- [[21 - Campanha e livro]]
- [[25 - Impactos e subida vertical]]
## Resultado final da tarefa

81 verificações focadas aprovadas: 19 de geometria, 36 do ciclo/combate/progressão, 19 de integração/derrota, seis de apresentação e uma da paleta do barril. A introdução foi assistida integralmente em perfil temporário, incluindo conferência visual da gaiola e da alavanca. A inspeção encontrou e corrigiu o posicionamento de atores sobre o teto e a escala herdada dos selos da porta; essas correções estão também nos geradores.

Navegações do templo e do Desfiador atualizadas; oclusão do templo refeita e salva (201.511 bytes). Console do Editor sem erros de compilação/execução ao finalizar as verificações. Editor deixado fora do Play no Templo, auto-tick desligado e `Campaign.TestRoot` removido.

O verificador estático global de metadados identificou quatro referências preexistentes no `DefaultVolumeProfile.asset` (OutlineVolumeComponent, TestAnimationCurveVolumeComponent, OasisFogVolumeComponent e TestVolume). O arquivo está idêntico ao HEAD e não foi alterado nesta tarefa. Isso é uma pendência do perfil global, separada dos novos scripts/assets; não foi tratada como aprovação da verificação global. Não foram encontrados GUIDs duplicados nem metadados ausentes dos novos assets.

A dificuldade e o ritmo final continuam sujeitos a teste humano. As antigas ferramentas de conferência narrativa/campanha foram adaptadas para o receptor de três bombas; a suíte completa não foi repetida.

O efeito de piscar do barril multiplica as cores originais dos materiais, preservando madeira, ferro e runas quando em repouso. Prévia final: `Screenshots/BossColiseum/Coliseum.png`.


## Baltazar e marcas de encenação

Ver [[27 - Baltazar e encenação no piso da arena]]: o Templo usa posições de atores autoradas no piso; o gigante redimido revela seu nome na vila e fica disponível para conversar após os créditos. A identidade do ator é independente do nome mostrado na legenda.
