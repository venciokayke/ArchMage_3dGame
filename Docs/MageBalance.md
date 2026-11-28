# Guerreiro e Mage inimigo — CP34/35

Atualização CP41:prefabs do jogo centralizados em `Assets/Prefabs`;Controllers/materiais/dados continuam em Generated. Caminhos antigos abreviados e relatórios históricos devem ser consultados com o [catálogo atual](Prefabs/README.md).


Unity2022.3.62f3/URP. CP34 adiciona defesa ofensiva ao Guerreiro jogável; CP35 reduz a pressão do Mage inimigo e acrescenta explosivo carregado. Mago jogador,HPs750/650/1800,metas15/30/50,quantidades,arena,câmera,buffs e portas preservados.

## Aplicar no Editor

O impacto do Guerreiro funciona somente com os scripts atualizados: saia e entre novamente em Play. No PlayerMelee,os defaults novos já atendem aos prefabs existentes/inclusive Warrior personalizado.

Para o Mage,saia de Play/Prefab Mode,salve sua única cena aberta e execute **Tools → Underdog → Progression → 7 - Balance Enemies and Minibosses** novamente. O comando identifica a atualização do Mage,cria backup dos prefabs/Controllers atuais e conecta os novos efeitos sem salvar/regenerar cenas. Editor principal estava aberto sem Pipeline; os prefabs existentes da raiz NÃO foram sobrescritos por batch/cópia. Não precisa repetir6.

Mage normal recebe versaoDificuldade2 e guardião3;demais versões CP33 permanecem. Versões capturadas antes de editar pais impedem herança do variant esconder migração. Repetir é idempotente e preserva alterações posteriores. Ao atualizar Mage já migrado no CP33,não redefine seu HP personalizado. Backups em `UserSettings/UnderdogBackups/EnemyDifficulty_*`.

## Guerreiro jogável

- CP36: combo primário passa a impulso9 por0,28s (~1,26m livre),intervalo próprio1,2s. Dano continua em todos os golpes;empurrão só quando disponível e houver dano real. Vários alvos no cone recebem uma vez por Vida.
- Todo golpe primário com dano cancela o básico atingido,mesmo durante o intervalo do impulso. Cancela também a animação de ataque e seus eventos tardios. Especiais ativos não são cancelados pelo primário. Giro/pesado continuam capazes de interromper e giro mantém mitigação50%/0,85s.
- Parede,pausa,morte,componentes desativados e eventos duplicados respeitados. Intervalo não é reiniciado por Cancelar para evitar spam. Campos: empurraoPrimario,duracaoEmpurraoPrimario,intervaloEmpurraoPrimario em PlayerMelee > Impacto defensivo do combo.

## Afastamento compartilhado — CP36

- EnemyAI interrompe navegação e ataques durante todo o impulso e mais recuperacaoEmpurrao (default0,12s),aproximadamente0,4s no impacto básico. Parâmetros de caminhada ficam zerados durante a reação;gravidade,CharacterController e limites do NavMesh continuam ativos. Depois,a IA recalcula a rota e retoma o comportamento existente.
- CombatDisplacement substitui a velocidade do impulso anterior,em vez de somar velocidades. Colidir com uma parede não libera a IA antes de acabar a ação;ela permanece na posição alcançável e retoma depois.
- PlayerCombat configura empurraoProjetil9/duracaoEmpurraoProjetil0,28 em cada projétil do Mago jogador,incluindo primário,tiro explosivo do buff e rajadaQ. Projectile aplica a mesma interrupção leve somente após dano real em inimigo vivo. Explosivos empurram radialmente;projéteis comuns seguem sua direção. Tiros inimigos não recebem esse empurrão. A explosão ao redor do jogador mantém seu impulso forte anterior e recebe a mesma recuperação segura.
- Sem migração de cenas/prefabs. Reentrar em Play após compilar. PlayerMelee.Awake atualiza apenas a antiga combinação padrão6/0,16 para9/0,28;valores personalizados são preservados. Campos novos usam os defaults. Ajustar no Inspector os campos de PlayerMelee,PlayerCombat e EnemyAI caso necessário. Não executar geradores de mapas nem substituir o Warrior personalizado.
- Testes automatizados devem cobrir cancelamento com impulso indisponível,eventos atrasados,retorno só após recuperação,impactos repetidos sem soma de velocidade,projétil real/dano único e parede/NavMesh. Avaliação humana pendente:combo perto dos grupos,magias primárias/Q/explosiva,parede/canto/obstáculo,pausa/morte durante afastamento e sensação contra guardiões. Distância real pode ser menor que1,26m devido a colisões e bordas.

## Menos tiros do Mage

| Valor | Mage comum | Guardião Mage |
|---|---:|---:|
| Dano básico |13→10|18→13|
| Intervalo básico |1,5→1,8s|1,05→1,8s|
| Velocidade do projétil |10 preservada|13→10|
| Vida |75 preservada|1800 preservada|

Ataques seguem Animation Event existente. Mobilidade básica/recuo/nova permanecem. Guardião alterna explosivo e nova,a partir do explosivo;não executa básicos simultaneamente ao especial. Nova passa de12 para8projéteis,10dano,preparo1s,recuperação0,65s,CD8s.

## Explosivo carregado do guardião

- Preparo1,3s com esfera/partículas âmbar crescendo no ponto de disparo. Mago fica parado na carga e por1s de recuperação após lançar,abrindo aproximação ao Guerreiro.
- Mira acompanha o alvo durante começo da carga e fica travada nos últimos0,35s. Ao disparar,um único projétil segue a direção travada:20dano,velocidade8,raio de contato0,35,explosão2m,vida4s,CD8s contado desde início do preparo.
- Nova e explosivo se alternam sob a mesma exclusão de ataques especiais. Cancelar uma carga não concede disparo e não avança ciclo. Caso não haja visão/alcance ao executar,não força projétil através de parede.
- Reutiliza Projectile existente:SphereCast contínuo,sem dano duplo por impacto+área/múltiplos colliders,filtra dono/aliados e paredes protegem. Pausa congela carga e tiros. Morte/desativação/interrupção forte limpam carga imediatamente. Giro/pesado podem interromper;combo primário exige respeitar o aviso do especial.

Configurar em EnemySpecialAttack > explosivo:habilitado,preparo,recuperacao,cooldown,velocidade,dano,raio,projetil,carga. Defaults do especial desligados nos outros inimigos. Dados do tiro básico em EnemyAI;ritmo do estado Attack no Controller. Não há novo botão/habilidade do jogador.

## Assets e arquivos

Prefabs ChargedCast e ExplosiveImpact em `Assets/Prefabs/Effects/Enemies/`;EnemyExplosive em `Assets/Prefabs/Spells/Enemies/`. Material ExplosiveAmber.mat permanece em `Assets/Generated/MageThreats/`,derivado do material URP existente EliteGold. Carga e impacto limitados40partículas por sistema;impacto32 por disparo;nenhuma luz dinâmica ou asset externo. Materiais/clipes originais KayKit não alterados. Carga instanciada uma vez por preparo,sem instanciações por frame.

CP34: PlayerMelee,PlayerMeleeChecks,CombatExpansionChecks. CP35: EnemySpecialAttack,EnemyDifficultySetup,FinalEncounterSetup,novo MageThreatAssets.cs/.meta,EnemyDifficultyChecks,FinalEncounterChecks e ampliação CombatExpansionChecks. Guias,DESENVOLVIMENTO,GDD_Notes e relatórios atualizados. Configurações locais de cenas/12assets CP33/Warrior preservadas fora dos commits.

## Verificação e testes manuais

PASS compilação/Edit Mode na cópia: novos dados/referências/efeitos,cadência/idempotência/GUIDs e preservação de cenas/quantidades/vida/rig/estados de animação não alterados. PASS Play guiado: básicos/especiais antigos,impacto Guerreiro multialvo/intervalo/evento único/parede/NavMesh,esfera de carga crescendo,pausa,mira travada,um explosivo20/8/2,recuperação,alternância com nova8,cancelamento/morte,área deduplicada e parede protegendo. Campanha nas duas classes PASS:190normais+6guardiões/12melhorias sem timer,persistência/chaves/portas/reinício/vitória.

Depois de aplicar7,testar manualmente Guerreiro aproximando do Mage,uso de combo/giro/pesado/dash,janela da recuperação,esquiva após trava de mira e abrigo atrás de paredes. Conferir visual da carga antes do disparo e desaparecimento ao interromper/morrer. Jogar também com Mago para conferir dificuldade e legibilidade. Não foram medidos dificuldade humana,FPS/Profiler,input físico ou build;Play guiado não equivale a avaliação visual.
