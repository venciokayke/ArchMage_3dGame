# Elites, chaves e preparação final — CP30

Atualização CP41:prefabs do jogo centralizados em `Assets/Prefabs`;Controllers/materiais/dados continuam em Generated. Caminhos antigos abreviados e relatórios históricos devem ser consultados com o [catálogo atual](Prefabs/README.md).


**Histórico CP30. A configuração atual CP32 usa Warrior/Rogue/Mage e vitória após Mage. Consulte [Guardiões por fase](StageGuardians.md); o modo de preparação final descrito abaixo foi substituído.**

Referência CP29 `b609608`, Unity2022.3.62f3. Usuário confirmou **15/30/50**, preservando balanceamento CP28, e reduziu coração de20% para **10%**. Cura25HP, regeneração, efeitos e prefabs CP29 permanecem.

## Fluxo

| Cena atual | Objetivo normal | Conclusão |
|---|---:|---|
| UnderdogSurvival | 15 | Sentinela → chave da fase → E na porta → DungeonGuarnicao |
| DungeonGuarnicao | 30 | Guardião → chave da fase → E na porta → PatioRuinas |
| PatioRuinas | 50 | Aviso → evento de preparação da batalha final; nenhum elite/chave/vitória automática |

As melhorias permanecem10 /10–20 /15–30–45 (seis no percurso). Concluir a meta interrompe somente spawns normais. Nenhum inimigo normal é apagado para começar/terminar o encontro. Normais presentes continuam ativos; não precisam morrer para obter a chave após derrotar o elite.

`FinalEncounter`, no mesmo objeto do `WaveManager`, escuta `aoConcluirObjetivo`. Não há segundo gerenciador de ondas, vida, inventário ou persistência. A liberação antiga automática de chave é desativada. `Iniciado` impede repetir o objetivo. Só morte confirmada do elite termina o desafio; remoção de GameObject sem morte não concede chave nem estatística.

## Elites configuráveis

Variants do **Warrior inimigo existente**, com mesmo rig/Animator/ataques/Hit/Death/NavMesh/CharacterController; não usar o Warrior jogador personalizado como inimigo.

| Valor inicial | EliteTutorial | EliteGuarnicao |
|---|---:|---:|
| HP | 350 (2× normal) | 438 (~2,5× normal) |
| Dano básico | 12 | 13 |
| Velocidade | 2,2 | 2,8 |
| Escala relativa | 1,10 | 1,18 |
| Intervalo básico | 1,7s | 1,4s |
| Dano golpe pesado | 20 | 32,5 |
| Preparação pesado | 1,2s | 1s |
| Cooldown pesado | 8s | 5,5s |
| Alcance pesado | 2,8m | 3,1m |

Prefabs `Assets/Prefabs/Enemies/Elites/EliteTutorial.prefab` e `EliteGuarnicao.prefab`. Editar Vida/EnemyAI/EnemySpecialAttack no Inspector. Tutorial deliberadamente mais acessível; guarnição aumenta pressão/alcance/frequência, sem novo boss ou IA. Escala/cápsula/agente ajustados moderadamente. Material/partículas douradas próprias identificam elite; HUD mostra nome e HP real.

## Spawn e recuperação

Campos em FinalEncounter: prefab/nome, pontos preferidos, aviso, `tempoAviso`2s, `distanciaSegura`6m, `distanciaMaxima`24m, `intervaloTentativa`1s, `recuperarApos`8s.

A preparação usa os pontos reais e o NavMesh já salvo, sem rebake:4 pontos amplos no tutorial,78 na masmorra atual. Pontos preferidos têm folga de borda de pelo menos1,8m e caminho conectado. Runtime valida novamente NavMesh/caminho/cápsula/distância, incluindo player, obstáculos e outros inimigos. O aviso dourado aparece antes; a posição é revalidada depois, então correr até o indicador pode adiar/reposicionar o aparecimento.

Sem ponto válido: mantém jogador livre, tenta novamente e exibe orientação. Após8s, permite alternativas locais no NavMesh (anéis6/9/12m, mínimo3m do jogador), sempre com colisão/caminho válidos; não força spawn dentro de sólido. Console registra diagnóstico periodicamente. Pause oferece reinício/menu em caso de navegação/prefab ausente. Remoção indevida do elite recupera o mesmo encontro com uma substituição, sem conceder chave; exceção de recuperação é diagnosticada. Objetivos repetidos não criam clones. Elite desativado sem morrer reativa a mesma instância.

## Chave e porta existentes

`LevelExit` conserva a única chave/modelo/luz já existente na fase. Não cria chave a cada morte e não introduz inventário. Ao confirmar morte especial, `FinalEncounter` libera exploração e chama `TentarLiberar`; a posição procura piso livre/conectado perto da morte, do jogador e do início. Se ainda inválida, mantém recompensa pendente e tenta novamente com diagnóstico. Estado não depende do RNG do coração.

O elite também pode soltar **coração10%/25HP** pelo caminho normal do WaveManager. Chave é garantida mesmo com chance de coração0%, e as duas recompensas podem coexistir com chance100%. Registro de morte única e `Concluido`/`Liberada` impedem duplicação.

Chave guarda identificação da cena em `FaseDaChave`, é coletada por proximidade1,5m e desaparece. Porta correspondente exige essa chave, jogador vivo, sem pausa e alcance3m, usando **E**. Não carrega próximo mapa ao morrer o elite. `LevelExit.carregando` e `GameFlow.trocandoCena` impedem transição repetida. Não havia animação de abertura controlada por código no baseline (portais atuais têm0Animators); modelo/interação/luzes existentes foram mantidos, sem inventar clipe.

## Persistência e estatísticas

`GameFlow` continua transportando classe, HP atual/máximo via acúmulos, buffs e modificadores sobre bases limpas. Cada cena reinicia contador normal. Elites registrados como especiais não avançam objetivo normal; contam no total geral. Percurso normal95+2 elites=97 eliminações efetivas, seis melhorias. Estatística transportada16 após tutorial e47 após guarnição, se não houver mortes extras de normais externos.

Chave é local e não atravessa fase. Reinício/nova partida/menu limpam chaves, elite, contadores e buffs. Nenhum DontDestroyOnLoad/gerenciador/jogador extra adicionado. Warrior personalizado, Mago, combate, câmera, cura e mapas atuais preservados.

## Terceira fase / integração futura

`prepararBatalhaFinal` ativo em PatioRuinas; após aviso chama **`aoPrepararBatalhaFinal` uma vez**. Não instancia elite, chave ou boss, nem mostra vitória. HUD informa modo de teste e **Esc → Reiniciar/Voltar ao menu** permanece disponível. `Tools → Underdog → Gameplay → Finish Objective Test (Play Mode)` retorna explicitamente ao menu para testar encerramento seguro; não representa vitória.

Futuro boss pode assinar o evento, registrar seus atores com `WaveManager.RegistrarInimigo(ai,true)` e chamar `FinalizarPartida()` somente após seu desafio real. Configurar `permitirEncerrarTeste=false` ao integrar a batalha definitiva. O boss não foi desenvolvido aqui.

## Preparar com segurança

Salvar uma única cena, sair de Play/Prefab Mode e executar **Tools → Underdog → Progression → 5 - Prepare Final Encounters**. Confirmação explícita e backup das3cenas/metas em `UserSettings/UnderdogBackups/FinalEncounters_*`; validação prévia, restauração das cenas em falha. Não gera mapas/portas/NavMesh nem troca prefabs normais/Warrior. Valores personalizados de um FinalEncounter já preparado são preservados na execução repetida. Primeira configuração aplica10%; depois chance continua editável no WaveManager.

Não execute Generate Open Map/Dungeon para esta etapa. Não copie cenas da verificação isolada sobre mapas editados. Novos assets são criados por AssetDatabase/PrefabUtility, sem YAML manual ou alteração de KayKit. Estado da aplicação na raiz e testes finais: DESENVOLVIMENTO.md.

## Validação e entrega

Edit Mode: preservação de poses/câmeras/NavMesh/prefabs normais/Warrior/menu/build/curas/metas e idempotência; points/variants/especiais verificados. Play Mode guiado: objetivo, aviso/pausa, fallback de spawn, substituição após remoção indevida, normal sobrevivente, coração0/100% independente da chave, posição/coleta perto de obstáculo, reexecução do evento, reset e preparação final sem vitória. Percurso real SceneManager com ambas classes:190 normais+4 elites/12 escolhas, duas passagens por cada porta, HP/buffs/atributos e estatísticas persistentes, reinício/menu. Relatórios em Docs/LevelDesign/FinalEncounterChecks.md, FinalEncounterSetup.md e ProgressionPlayChecks.md.

Teste humano pendente: enfrentar os elites com ambas classes, avaliar telegráficos/HP/dano/velocidade, avisos e legibilidade do HUD, disputar posições de aviso, paredes/portais e inimigos restantes durante coleta; testar morte enquanto prepara/combate, pausa/reinício, desempenho e build. Testes guiados não comprovam dificuldade humana, input físico ou FPS.

Regressões CP29 repetidas após integração: HealingChecks.Run e CombatUpgradePlayChecks PASS, preservando cura25/parcial10,feedback/consumo únicos,HUD e ataques por Animation Events. Último FinalEncounterChecks.Run recompilado/repetido PASS, incluindo retirada do aviso de chave disponível após coleta. Configuração já aplicada nas cenas reais com backup FinalEncounters_20261125_133428_471; não precisa regenerar mapas nem repetir a ferramenta.

Arquivos principais: novos FinalEncounter.cs/.meta, FinalEncounterSetup.cs/.meta, FinalEncounterChecks.cs/.meta e Generated/FinalEncounters; modificados WaveManager (chance/drop especial), LevelExit (posição/identidade), GameInterface (avisos/HP), ContinuousSurvivalSetup (teste final) e MapProgressionPlayChecks. Documentação/GDD/checkpoint atualizados. Sem push/merge.
