# Guardiões por fase — CP32

Atualização CP41:prefabs do jogo centralizados em `Assets/Prefabs`;Controllers/materiais/dados continuam em Generated. Caminhos antigos abreviados e relatórios históricos devem ser consultados com o [catálogo atual](Prefabs/README.md).


**Balanceamento atualizado no [CP33](EnemyDifficulty.md): Warrior750HP,Rogue650HP,Mage1800HP e melee sem parada obrigatória. Aplicar comando7 após a configuração6. Valores abaixo registram o CP32.**

Unity2022.3.62f3. CP31 removeu a espera após confirmar melhoria. CP32 substitui os encontros CP30 por **Warrior → Rogue → Mage**, mantendo metas15/30/50 e coração10%/25HP. O terceiro mapa passa a ter vitória após a morte real do Mage; o antigo modo de preparação/teste não é o fluxo atual.

## Aplicar no Editor principal

CP32 foi aplicado pelo usuário: as três cenas reais confirmam versaoGuardiao1 e o Pátio possui vitória após Mage. **Não é necessário repetir6 agora; para o novo balanceamento, use comando7 do CP33.** O roteiro abaixo serve a outro checkout/reparação. O Editor principal continua sem Pipeline; preserve suas alterações antes de executar ferramentas.

1. Saia de Play, salve suas edições manuais e feche Prefab Mode. Deixe uma única cena salva aberta.
2. Execute **Tools → Underdog → Progression → 6 - Upgrade Warrior Rogue Mage Guardians**.
3. Confirme o backup das três cenas. O comando configura os encontros existentes, sem gerar mapas, pisos, paredes, portas ou NavMesh.
4. Entre em Play pelo menu principal ou pelas cenas atuais. Não execute geradores de dungeon/arena.

Backups: `UserSettings/UnderdogBackups/StageGuardians_*`. Falha restaura os arquivos das três cenas; o comando reabre a cena anterior. Execuções repetidas reconhecem `versaoGuardiao=1` e preservam ajustes de Inspector. Novos prefabs/Controllers não sobrescrevem variantes antigas nem assets KayKit.

## Balanceamento inicial

| Fase | Guardião | HP | Velocidade | Dano básico | Intervalo básico |
|---|---|---:|---:|---:|---:|
| UnderdogSurvival —15 | Sentinela / Warrior |350|3,1|14|1,15s|
| DungeonGuarnicao —30 | Lâmina / Rogue |240|6,2|13|0,85s|
| PatioRuinas —50 | Arquimago / Mage |375|3,8|16|1,25s|

Ataques básicos com animação25% mais rápida que o Controller original, preservando seu único Animation Event. Hit/Death/locomoção permanecem; ritmo visual da caminhada acompanha deslocamento pelo parâmetro existente. Rogue troca resistência por velocidade e reposicionamento; Mage mantém pernas e ataque superior independentes. São valores iniciais, não balanceamento humano aprovado.

### Warrior — impacto circular

Mantém ataques normais e ganha impacto360°: raio3m,25dano,preparo0,85s,cooldown6s,empurrão8. Aviso circular no piso; jogador atrás do inimigo também pode ser atingido dentro da área. Parede/linha de visão continuam protegendo. Usa o efeito circular melee já existente do Guerreiro jogável, sem alterar esse prefab.

### Rogue — investida dupla

Mantém flanqueamento/ataques normais. Duas investidas, cada uma com aviso0,6s,execução0,25s a15m/s,18dano,cooldown5s e recuperação0,4s. Alcance de ativação3–8m. Segunda investida só acontece se há distância mínima1,2m,alcance máximo e visão livre; recebe aviso próprio. Direção acompanha preparação e fica travada durante cada dash. Cada investida pode atingir o jogador no máximo uma vez; desviar da primeira não garante desviar da segunda.

Deslocamento continua sendo aplicado pelo CharacterController, limitado ao NavMesh. Parede pode abortar avanço; morte/desativação/empurrão cancelam sequência e avisos. Coordenação existente entre Rogues preservada.

### Mage — nova radial

Mantém recuo/movimento lateral/tiro básico e camada superior existente. Nova de12projéteis em360°,12dano cada,preparo0,85s,cooldown6s e velocidade13m/s. Indicador circular na preparação; nova substitui o leque apenas neste guardião. Inimigos Mage normais continuam com três projéteis em leque.

Projéteis reutilizam colisão contínua, raio, duração, impacto e filtro de dono/aliados existentes. A morte do dono interrompe seus projéteis pelas regras atuais. Não são criadas novas magias para o jogador nesta etapa.

## Progressão e proteção de entradas

- Warrior/Rogue morrem → única chave existente, independente de coração → coleta/proximidade → E na porta correspondente. Normais restantes não condicionam a chave.
- Mage morre → `FinalizarPartida()` existente → vitória/resultado/reiniciar/menu. Não gera chave extra nem exige apertar um comando de teste para vencer.
- Objetivo para spawner normal antes do guardião. Morte especial conta separadamente do objetivo; percurso normal95+3guardiões=98 eliminações gerais, seis melhorias. Persistência após mapas1/2 continua16/47.
- Confirmar melhoria retoma sem timer. Leitura0,75s,soltura de entradas,selecionar/trocar/confirmar e bloqueio do clique de retorno permanecem. Marcos acumulados não descongelam combate entre escolhas.
- Spawn CP30 preservado: aviso2s,distância segura6m,NavMesh/caminho/cápsula livres,revalidação,retry/fallback/diagnóstico. Pontos conectados atuais:4/78/88. Não há teleporte forçado dentro de obstáculo.

## Arquivos e configuração

`Assets/Prefabs/Enemies/Guardians/`: WarriorGuardian,RogueGuardian,MageGuardian e seus metas. Controllers continuam em `Assets/Generated/FinalEncounters/StageGuardians/`. Fontes reais: `Assets/Prefabs/Enemies/Common/Melee.prefab`, `Fast.prefab`, `Ranged.prefab`. Mesmos modelos/rigs/clipes existentes; nenhum FBX ou clipe KayKit alterado. Aviso dourado/material CP30 e efeitos/projéteis existentes reutilizados.

No prefab: Vida.vidaMaxima,EnemyAI.velocidade/dano/intervaloAtaque e EnemySpecialAttack.pesado/investida/rajada. Novos campos: pesado.circular,investida.repeticoes,rajada.quantidade/circular,efeitoImpacto. Defaults mantêm comportamento normal; somente os variants dos guardiões recebem especiais novos. Controllers próprios controlam ritmo de Attack, sem acelerar Death ou Hit.

Na cena: FinalEncounter.prefab/nome/pontos/tempoAviso/distâncias/retry e `vitoriaAoDerrotar` somente no Pátio. `prepararBatalhaFinal=false` e saída de teste desativada nas três cenas. Valores da vida, cooldowns e buffs do jogador não são alterados.

Scripts alterados: EnemySpecialAttack,FinalEncounter,FinalEncounterSetup. Fixtures: CombatExpansionChecks,FinalEncounterChecks,MapProgressionPlayChecks,GameplayChecks. CP31 já alterou WaveManager,BuffChecks,ContinuousSurvivalChecks. Guias,DESENVOLVIMENTO e GDD_Notes atualizados. Cenas/Build Settings/Warrior personalizados continuam fora dos commits de scripts/assets.

## Verificações

PASS nativo2022.3.62f3 na cópia independente: compilação/Edit Mode,geometria/câmera/NavMesh/metas/cura/prefabs normais preservados,variants/rig/clipes/eventos/ritmo próprios e idempotência. Play: especiais normais e novos,circular atrás/parede,dupla investida com avisos/direção fixa/esquiva/dano único/parede/NavMesh/morte,nova12/360°/movimento/pausa; buffs legados e contínuos sem timer; chaves0/100% de coração,normal sobrevivente,fallback/remoção indevida,reinício e vitória real após Mage. Campanha real SceneManager com ambas classes:190normais+6guardiões/12melhorias,HP/buffs/classes persistentes e duas vitórias.

Relatórios em `Docs/LevelDesign/FinalEncounterChecks.md`, `GuardianCombatChecks.md`, `StageGuardianSetup.md`, `ProgressionPlayChecks.md`. Fixtures conduzem mortes/inputs e aceleram relógio; não representam dificuldade humana, input físico, FPS ou build.

Pendente no Editor: aplicar comando6 nas cenas da raiz, testar combate com ambas classes,clareza dos avisos/efeitos,cadência/alcance/HP dos três guardiões,morte/interrupções e colisões em paredes reais. Avaliar leitura720p/1080p,desempenho/Profiler e build. Preservar modificações manuais ao salvar; não copiar cenas da verificação isolada.
