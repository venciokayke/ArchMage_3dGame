# Combate contínuo por eliminações — CP27 / balanceamento CP28

Unity **2022.3.62f3**, URP/Cinemachine existentes. Esta revisão substitui as ondas CP25/26 nas três cenas preparadas; não reconstrói mapas, câmera, personagens, prefabs nem animações.

## Aplicar no Editor

1. Saia de Play, salve suas edições e deixe somente uma cena salva aberta.
2. Execute **Tools → Underdog → Gameplay → Prepare Continuous Survival** e confirme a preparação com backup.
3. O comando conecta os assets de `Assets/Generated/ContinuousSurvival/` aos `WaveManager` existentes. Backups das cenas e `.meta` ficam em `UserSettings/UnderdogBackups/Continuous_*`, fora dos commits.
4. Abra `MainMenu` para o percurso completo, ou qualquer um dos três mapas diretamente para depuração. Não precisa regenerar o cenário ou refazer o NavMesh.

As passagens anteriores devem estar configuradas. Se a ferramenta apontar ausência delas, use primeiro **Tools → Underdog → Progression → 3 - Prepare Tutorial and Map Progression**, conforme o guia anterior, e depois prepare o combate contínuo. A ferramenta valida as três cenas antes de salvar a primeira, preserva configurações já conectadas e é idempotente. Não copia cenas da verificação isolada sobre suas edições manuais.

## Configurações independentes

| Cena / configuração | Meta | Iniciais | Limite início / meio / final | Intervalo inicial → mínimo | Buffs |
|---|---:|---:|---|---|---|
| UnderdogSurvival / Tutorial | 15 | 2 | 2 / 3 / 4 | 2,4 → 1,2 s | 10 |
| DungeonGuarnicao / Guarnicao | 30 | 3 | 4 / 7 / 10 | 1,8 → 0,65 s | 10, 20 |
| PatioRuinas / Patio | 50 | 4 | 6 / 12 / 20 | 1,4 → 0,4 s | 15, 30, 45 |

No Inspector dos `SurvivalEncounter`: nome, meta, quantidade/atraso inicial, limites, intervalos, frações de início dos estágios (0,33 / 0,67), pesos Warrior/Rogue/Mage por estágio, eliminações para liberar os especiais e marcos de buff. Marcos devem ser crescentes, únicos, positivos e menores que a meta; intervalos e pesos inválidos impedem iniciar com erro claro. Cada asset controla somente seu mapa.

Pesos X/Y/Z (Warrior/Rogue/Mage): tutorial `(1,0,0) → (6,1,0) → (5,2,0)`; guarnição `(7,2,0) → (5,3,0) → (4,3,0)`; pátio `(5,3,2) → (4,3,3) → (3,4,4)`. Skeleton Mages surgem somente no terceiro mapa. Havendo alternativas no estágio, o sorteio evita três spawns seguidos do mesmo tipo. Não altera HP, dano, velocidades, IA ou habilidades individuais.

Especiais existentes liberados por eliminações, na ordem Warrior/Rogue/Mage: tutorial `-1/-1/-1` (desativados), guarnição `15/20/-1`, pátio `10/18/28`. O bloqueio original do prefab é respeitado. A configuração antiga por onda é adaptada somente nas instâncias normais registradas. `OndaAtual` continua como estágio + 1 para compatibilidade; não representa ondas no modo contínuo.

O grupo inicial chega gradualmente, sem instanciar um lote inteiro no mesmo frame. Depois o spawner repõe vagas por intervalo, mesmo com outros inimigos vivos, até o limite físico configurado e o saldo da meta (`eliminados + normais vivos`). No final, esse saldo pode limitar a quantidade ativa. Falhas de posição esperam 0,4 s e tentam novamente; não há compensação com rajadas de instanciação.

O `DungeonSpawnDirector` mantém a seleção de vizinhança acessível (distância e caminho). O spawner dá preferência a posições fora da tela **após** validar NavMesh, caminho completo, distância segura e cápsula real do prefab; se necessário usa alternativas visíveis válidas. Nenhuma posição insegura é forçada. Os caps são tetos, não uma obrigação de preencher corredores estreitos. Distância segura continua no `WaveManager`; raio/caminho local continuam no diretor existente.

## Mortes, recompensas e pausa

- `RegistrarInimigo(ai, encontroEspecial: false)` registra `Vida.aoMorrer`, com guarda por instância e confirmação de `EstaMorto`. Dano não letal, registro duplicado e destruição/limpeza não avançam o objetivo. `NormaisVivos`, `EspeciaisVivos`, `Eliminados`, `EliminadosEspeciais` e `EliminadosTotais` são distintos.
- Mortes especiais registradas com `true` contam somente nas estatísticas especiais, sem avançar a meta normal nem oferecer buffs normais. A simples habilidade especial de um Skeleton comum **não** o transforma em encontro especial.
- Marcos ultrapassados por uma única ação são enfileirados e processados em ordem. A pausa começa no processamento seguinte, permitindo concluir as mortes da mesma explosão sem perder alvos ou recompensas.
- Aviso de melhoria ~1 s, proteção de leitura de 0,75 s, soltura das entradas, seleção destacada e confirmação explícita reutilizam o sistema existente. Clique/1–3 selecionam; somente Confirmar aplica. Efeitos, catálogo e limites inalterados.
- Combate e spawns ficam congelados durante aviso e escolha. **CP31 remove a contagem após confirmar:** última confirmação libera imediatamente pausa e movimento, preservando o bloqueio de combate até soltar as entradas. Inimigos e projéteis permanecem presentes; dano, deslocamentos, cooldowns e tempo de gameplay ficam suspensos somente durante a recompensa. Interface usa tempo não escalonado; pause manual continua independente.
- Se há vários marcos pendentes, as cartas seguem sem descongelar o mundo entre elas. A última confirmação retoma sem timer; nenhuma recompensa é perdida ou duplicada.
- Morte encerra/cancela o fluxo. Reinício e troca de cena limpam a pausa de recompensa. Vida, classe e acúmulos persistem entre mapas pelas rotinas existentes; cada mapa começa com seu contador zerado. Estatística geral soma eliminações dos mapas anteriores. Nova partida/reinício/menu limpam progresso e buffs.

Sem `encontro`, o `WaveManager` mantém o caminho legado de ondas, usado por fixtures antigas. Não remover os campos serializados antigos ou referências dos consumidores.

## Objetivo e transições

`aoConcluirObjetivo` dispara uma vez, interrompe os spawns e coloca o manager em `ObjetivoConcluido`. Não carrega cenas nem declara vitória automaticamente.

No CP30, `FinalEncounter` escuta esse evento nas cenas atuais. Nas primeiras duas fases, desativa `LevelExit.liberarAoConcluirObjetivo`, anuncia e gera um elite especial. Somente a morte real desse elite libera **a chave/porta já existentes**, independentemente do sorteio do coração e de normais restantes. O jogador recolhe a chave e usa E. Metas15/30/50 preservadas; [configuração e testes de elites](FinalEncounters.md).

**Pátio: encerramento definitivo ainda não implementado.** Ao atingir50, `FinalEncounter` anuncia e dispara `aoPrepararBatalhaFinal` uma vez. Não gera elite/chave/vitória. Esc oferece reiniciar/menu; **Tools → Underdog → Gameplay → Finish Objective Test (Play Mode)** retorna explicitamente ao menu após a preparação. Não representa vitória nem boss implementado. O caminho legado sem FinalEncounter continua disponível para fixtures antigas.

Futura batalha final pode assinar `FinalEncounter.aoPrepararBatalhaFinal`, registrar seus atores com `RegistrarInimigo(ai,true)` e chamar `FinalizarPartida()` após resolver o desafio real. A operação recusa jogador morto/objetivo pendente/especiais vivos. O evento não é repetido. Elites não avançam a meta normal, mas entram nas estatísticas gerais e podem soltar coração10%/25HP.

## Validação e testes manuais

Relatórios automatizados: [combate contínuo](LevelDesign/ContinuousChecks.md), [integração entre cenas](LevelDesign/ProgressionPlayChecks.md), [mapas/NavMesh](LevelDesign/ProgressionChecks.md). Execuções nativas em cópia isolada, sem dirigir o Editor principal. Mortes, escolhas e alguns inputs são conduzidos pelas fixtures; não equivalem a jogar humanamente.

No Editor principal, após aplicar:

1. Percorra os três mapas com ambas as classes; confira HUD de fase/meta/próximo buff e inimigos aparecendo com outros ainda vivos.
2. Mantenha ataques repetidos ao cruzar um marco. Confirme leitura/soltura, troca de carta e confirmação única; nada deve atacar/mover durante a escolha. Confirmar deve liberar movimento sem timer e não gerar ataque pelo clique da interface.
3. Pause/continue durante combate e cartas; reinicie/volte ao menu nesses estados e confirme relógio e atributos limpos.
4. Use ataques em área perto de um marco para conferir múltiplas mortes e progresso único. Teste cooldowns, dash, sprint, colisões, efeitos e cura nas duas classes.
5. Nas metas15/30, enfrente o elite, recolha a chave e avance; confira vida/buffs persistentes e contador da fase zerado. No Pátio confira preparação final e ausência de elite/chave/vitória automática em50.
6. Caminhe pelos corredores e bordas, observando spawns sem atravessar obstáculos ou gerar inimigos inacessíveis. Ajuste caps/intervalos conforme ritmo real.
7. Use Profiler e build com 15–25 inimigos no cenário apropriado. Fixture com 25 ativos valida capacidade/reposição, **não FPS, custo de renderização ou balanceamento**.

CP27/28 não adicionaram modelos, mapas ou elites; a integração de elites/efeitos CP30 está documentada separadamente em FinalEncounters.md. Boss continua pendente.

## Regeneração de vida — CP28

Mago e Guerreiro recuperam **3 HP/s após 5 s sem receber dano**, limitados pela vida máxima atual, incluindo Vitalidade. Valores em `PlayerHp.atrasoRegeneracao` e `regeneracaoPorSegundo`; taxa zero desliga. Usa o evento de dano real existente, inclusive dano recebido diretamente em Vida. Novo hit reinicia a espera; tentativas ignoradas por invulnerabilidade não reiniciam.

O relógio é de gameplay: pausa manual e escolha/countdown de buffs não avançam a espera nem curam. Gameplay sem `aceitaDano`, vitória/derrota e morte não regeneram; não revive. Corações e cura de buffs preservados. Não adiciona HUD ou efeitos.

Os dois assets existentes Guarnicao/Patio foram atualizados por AssetDatabase, preservando seus GUIDs. Nas cenas já conectadas ao combate contínuo, basta sair e entrar novamente em Play; **não regenerar mapas nem repetir ferramentas**. Em cópia antiga sem referências, aplicar a preparação acima. Buffs passam a ser seis por percurso: 1 + 2 + 3; o marco30 da guarnição foi removido porque coincide com a nova conclusão. Novas configurações criadas pela ferramenta recebem o mesmo balanceamento.

## Arquivos deste checkpoint

- Novos: `Assets/Scripts/Game/SurvivalEncounter.cs`, `Assets/Editor/ContinuousSurvivalSetup.cs`, `Assets/Tests/Editor/ContinuousSurvivalChecks.cs`, seus `.meta` e `Assets/Generated/ContinuousSurvival/` (Tutorial, Guarnicao e Patio, com GUIDs reais).
- Runtime: `WaveManager`, `DungeonSpawnDirector`, `GamePause`, `GameFlow`, `LevelExit`, `GameInterface`, `SurvivalHUD`, `HealthPickup`; guardas de pausa em `Vida`, `EnemyAI`, `Projectile`, `PlayerCombat`, `PlayerMelee`.
- Editor/testes existentes: `DungeonGenerator`, `MapProgressionChecks`, `MapProgressionPlayChecks`, `GameplayChecks`.
- Documentação: este guia, `DESENVOLVIMENTO.md`, `Docs/GDD_Notes.md` e relatórios ContinuousChecks/ProgressionChecks/ProgressionPlayChecks/CombatUpgradeChecks/RegenerationBalanceChecks em `Docs/LevelDesign/`.
- Cenas e Build Settings locais do usuário preservados e excluídos do commit desta implementação. Preparação do combate contínuo, cura e encontros CP30 já aplicada no projeto principal com backups; não regenerar mapas. Em outro checkout, usar as ferramentas de configuração documentadas.
