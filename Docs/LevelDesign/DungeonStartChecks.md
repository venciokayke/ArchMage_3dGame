# CP17 — controles e HUD na abertura direta

Unity2022.3.62f3, verificacao nativa em copia isolada `Temp/ControlVerification`, sem controlar o Editor principal do usuario.

## Causa confirmada

`DungeonGenerator.ArchiveSource` preservava objetos com Canvas, mas `GameInterface` cria seu Canvas somente em `Start`. Ao gerar a dungeon fora de Play, a raiz da interface nao tinha Canvas e era arquivada em `SourceArena_Disabled`. A interface inativa nao criava o HUD nem executava `Update`, que inicia a partida automaticamente na abertura direta. O `WaveManager` permanecia em Inicio, com PlayerMovement/PlayerCombat desabilitados.

O teste CP16 chamava `waves.Iniciar()` manualmente e assim mascarava essa falha de bootstrap. Essa chamada foi removida. Agora o teste exige interface/Canvas/estadoJogando/movimento/mira liberados naturalmente antes de reposicionar o personagem ou simular entradas.

## Resultados reais

- Compilacao nativa: PASS, sem erros C#.
- Baseline da cena antiga: FAIL esperado com `GameInterface foi arquivada/desativada; HUD e inicio automatico ausentes`. A falha ocorreu antes de ativacao manual de controles.
- `DungeonGenerator.RepairInterfaceBatch`: PASS. Backup antes de retirar somente a UI do grupo arquivado, usando Undo/EditorSceneManager.
- Segunda execucao do reparo: PASS sem alterar hash da cena (idempotente).
- `DungeonChecks.Run`: PASS, incluindo UI/fluxo ativos,571 posicoes com spawns locais,141 pontos,portais/colisoes e ocultacao.
- `DungeonPlayChecks.Run`: PASS na cena reparada. Abertura direta com Mago sem chamar Iniciar no teste; HUD e comandos ativos. Troca para Guerreiro pelo GameFlow; HUD/comandos ativos. Movimento/dash e colisao por entradas simuladas; projetil rapido; grupo15 misto;5 ondas,40 eliminados,4 melhorias e vitoria por classe. Total80 spawns,8 melhorias,2 vitorias. TimeScale3 e dano de teste para encerrar as ondas.
- Usuario executou **Repair Dungeon Interface** no Editor principal e confirmou que funcionou. A cena salva por ele foi preservada; nao houve transferencia da copia isolada sobre suas alteracoes.

## Integridade da cena salva pelo usuario

Comparacao de blocos serializados, somente leitura, antes das novas edicoes manuais de level design: UI foi removida dos filhos de SourceArena_Disabled, passou a raiz da cena e entrou em SceneRoots. O salvamento do Editor acrescentou26 componentes de metadata URP UniversalAdditionalLightData e atualizou a posicao calculada de seguimento das duas cameras. Angulo/lente/Body/mapa foram preservados pelo reparo. O checkpoint CP17 inclui somente os tres hunks de hierarquia da UI; metadata e edicoes posteriores do mapa ficam separados, preservados nos arquivos de trabalho. O grupo da arena antiga continua desativado.

MainMenu, UnderdogSurvival, pacotes, versao Unity e Build Settings do projeto principal sem diff. Nenhuma regravacao de Animator ou prefab foi necessaria.

Limites: nao simulamos teclado/mouse fisicos no Editor do usuario; a confirmacao manual e dele. A suite isolada ainda registra avisos de Controllers existentes Warrior/Rogue/Mage sobre parametro LocomotionRate ausente. Esses assets nao foram alterados nesta correcao; revisar animacoes separadamente. Nao interpretar PASS da suite como Console totalmente sem avisos ou validacao de balanceamento/desempenho.
