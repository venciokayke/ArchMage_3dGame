# Dificuldade e minibosses — CP33

**CP35 atualiza o Mage sem reduzir vida: comum10dano/1,8s;guardião13dano/1,8s com explosivo carregado e nova8. Reaplicar comando7 para atualizar apenas as migrações pendentes. [Guia atual](MageBalance.md).**

O usuário aprovou a dinâmica Warrior → Rogue → Mage e pediu combates mais longos, principalmente contra Mage, e melee mais responsivo. Quantidades, metas15/30/50 e limites/intervalos de spawn permanecem. Não foram adicionados inimigos ou habilidades.

## Aplicar

Com Unity2022.3.62f3, saia de Play/Prefab Mode e salve a única cena aberta. Execute **Tools → Underdog → Progression → 7 - Balance Enemies and Minibosses** e confirme o backup. CP32/ferramenta6 já deve estar configurado nas três cenas.

O Editor principal estava aberto sem Pipeline durante o desenvolvimento. Scripts foram atualizados; **dados dos prefabs/Controllers na raiz precisam desse comando7**. Não copie cenas da verificação e não regenere mapas.

O comando resolve os seis prefabs reais pelas referências das cenas atuais, altera somente vida/dano/cadência/movimento básicos e velocidades dos estados Attack. Não salva cenas. Backup dos prefabs,Controllers e `.meta` em `UserSettings/UnderdogBackups/EnemyDifficulty_*`; restauração dos arquivos em falha. Rejeita arquivos originais KayKit,Controllers compartilhados entre os seis alvos e assets com alterações não salvas.

Marcador `versaoDificuldade`:1 nos normais e2 nos guardiões no CP33;CP35 sobe somente Mage normal para2 e guardião para3. Versões capturadas antes de editar pais evitam que herança esconda migração. Repetir preserva ajustes após migração,sem multiplicar atributos. HP de Mage já migrado no CP33 permanece ao atualizar apenas seus ataques.

## Minibosses

| Guardião | HP CP32 → CP33 | Dano básico | Intervalo básico | Speed do estado Attack |
|---|---:|---:|---:|---:|
| Warrior |350 → **750**|16|0,9s|1,95|
| Rogue |240 → **650**|14|0,75s|2,1|
| Mage |375 → **1800**|13|1,8s|1,4|

Velocidades de deslocamento preservadas3,1/6,2/3,8. Warrior continua mais resistente; Rogue tem menos HP para compensar mobilidade,ataques rápidos e dupla investida. Mage recebe4,8× a vida anterior para sustentar sua dinâmica de reposicionamento/nova por mais tempo. São valores iniciais de balanceamento, sujeitos ao teste humano.

Especiais Warrior/Rogue preservados. No CP35,Mage alterna explosivo carregado (20dano/2m/vel8/preparo1,3/recuperação1/CD8) e nova8projéteis/10dano/preparo1s/CD8. Avisos mantidos e Mage para durante carga/recuperação do explosivo. Não há disparo instantâneo.

## Inimigos comuns

| Arquétipo | Dano básico | Intervalo básico | Speed do estado Attack |
|---|---:|---:|---:|
| Warrior |12|0,95s|1,8|
| Rogue |9|0,75s|2|
| Mage |10|1,8s|1,3|

Vida,velocidade,especiais e quantidade dos comuns permanecem. A dificuldade aumenta por resposta/cadência/pressão e dano moderado, sem aumentar o número de inimigos.

## Correção melee

Antes, `EnemyAI` exigia chegar a uma posição reservada no NavMesh para entrar em Atacando. Também restringia `moverAoAtacar` a ranged e congelava melee enquanto aguardava Animation Event/animação. Alvo circulando podia impedir chegada ao slot ou deixar o inimigo parado durante a tentativa.

Agora, alcance e linha de visão permitem entrar em Atacando; o golpe não depende de concluir a rota. `moverAoAtacar` vale para melee e ranged, permitindo acompanhar o jogador durante o ataque básico. Slots,separação,obstáculos e NavMesh existentes continuam. Especiais mantêm sua preparação/movimento próprios.

**Dano continua sincronizado por Animation Event**, uma vez por ataque aceito, com verificação de alcance/parede no impacto. Não virou dano instantâneo ou contínuo por contato. Cooldown,esquiva para fora do alcance,interrupção por morte e pausa permanecem. Somente Attack foi acelerado; Hit,Death,locomoção e clipes originais não foram regravados. Fallback sem evento tem atraso limitado0,18s; não determina o impacto dos prefabs que usam eventos.

## Configurar e testar

No prefab: Vida.vidaMaxima e EnemyAI.dano/intervaloAtaque/moverAoAtacar. Para ritmo visual, ajustar Speed do estado Attack no Controller correspondente. Alterações após a primeira migração permanecem ao repetir a ferramenta. Não editar o marcador para reaplicar indiscriminadamente sobre atributos personalizados.

Testar com Mago/Guerreiro: circular perto dos melee,aproximar/sair do alcance,atacar durante movimento,usar dash,pause e morrer. Conferir eventos únicos,ausência de dano através de parede e avisos dos especiais. Enfrentar Warrior/Rogue para comparar resistência versus agilidade; avaliar duração e oportunidades de ataque do Mage1800HP. Confirmar chaves/portas,buffs sem timer,vitória e reinício.

PASS nativo2022.3.62f3: compilação/Edit Mode,preset/GUIDs/idempotência/preservação de cenas e quantidades;Play com alvo circulando,4prefabs melee reais/eventos únicos durante movimento,25agentes,especiais/chaves e campanha das duas classes (190normais+6guardiões/12buffs sem timer). Antes da correção,a regressão produziu0ataques do Warrior contra o alvo circulando. Relatórios em DESENVOLVIMENTO.md e `Docs/LevelDesign/EnemyDifficultyChecks.md`. Execuções em cópia independente,com mortes/inputs guiados e relógio controlado, não equivalem a teste humano de dificuldade ou desempenho.

Arquivos: EnemyAI.cs,FinalEncounterSetup.cs; novos EnemyDifficultySetup.cs/.meta e EnemyDifficultyChecks.cs/.meta; EnemyNavigationChecks.cs; este guia,StageGuardians.md,GDD_Notes,DESENVOLVIMENTO e relatórios. Prefabs/Controllers da raiz são migrados pelo comando7 com GUIDs preservados. Mapas,câmera,jogadores,HUD,buffs,coração10%/25HP e progressão mantidos. Sem push/merge.
