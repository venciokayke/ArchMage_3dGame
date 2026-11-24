# Underdog 3D — checkpoints de desenvolvimento

## Como retomar

Leia este arquivo antes de implementar, comecando pelo ultimo checkpoint (CP13). Consulte git status e git log; preserve trabalho local e nao refaca checkpoints concluidos. Nao execute Prepare Survival Game para atualizar sistemas isolados: ele recria a partida. Para o polimento atual use Polish Interface and Warrior conforme Docs/VisualPolish.md; camera, arena, composicao das cinco ondas e HUD existente devem permanecer preservados.

## CP0 — baseline e analise (2026-11-15)

Estado inicial: branch mage, HEAD d966bbb. A sobrevivencia aprovada ainda estava em arquivos locais modificados/novos: runtime, assets gerados em Assets/Generated/UnderdogSurvival, cena UnderdogSurvival, pacotes, Build Settings e relatorios anteriores. Sera criado um commit local de baseline com esses arquivos antes dos commits de IA; nenhum descarte ou push.

Analise concluida:
- EnemyAI decide perseguir/atacar por distancia e reenvia o destino do jogador a cada 0.2 s. Ranged apenas usa um ponto atras de si para recuar.
- Todos os agentes partilham destino e prioridade padrao; nao ha reserva de posicoes, separacao local ou identidade de flanco. Isso favorece filas e congestionamento.
- Agent usa updatePosition=false e updateRotation=false; CharacterController.Move aplica desiredVelocity e gravidade; agent.nextPosition e sincronizado ao fim do frame. Preservar essa divisao.
- ArenaNavigation apenas carrega/remove NavMeshData; WaveManager controla as cinco ondas e spawns. Nenhum dos dois precisa mudar.
- Prefabs gerados: Melee (100 HP/2.5), Fast (60 HP/4), Ranged (75 HP/2.6), avoidance HighQuality. Os novos valores solicitados serao aplicados por comando seguro de Editor aos prefabs referenciados pelo manager, sem regravar cena ou ondas.

Proximas etapas:
1. CP1: destinos validos distribuidos, separacao local e atualizacoes escalonadas; preservar ataques/animacoes e validar compilacao.
2. CP2: flanqueamento e ranged com histerese/linha de tiro; comando seguro de presets e compilacao.
3. CP3: testes automatizados de navegacao/grupos/combate, regressao das ondas inalteradas, instrucoes e commit final.

Testes pendentes: perseguicao individual, melee em grupo, flanco, ranged em paredes/cobertura, grupo misto, dash do jogador e 15–25 agentes. Compilar nao significa validar gameplay ou visual.

## CP1 — runtime de posicionamento (em validacao)

Baseline confirmado: 4011aaf (sobrevivencia aprovada e CP0 ja registrados; nao houve necessidade de duplicar o commit).
Arquivos em trabalho: EnemyAI.cs e EnemyNavigationChecks.cs (+ meta).
Implementado: destinos reservados em aneis, separacao local no mesmo grupo/alvo, prioridades de avoidance distintas, decisoes escalonadas com intervalo minimo, limite de caminhos por decisao, parametros do Animator em cache e velocidade medida do CharacterController. Ataques continuam por seus eventos/timers existentes e pausam a navegacao sem cancelar animacoes. Rogue usa waypoint lateral antes de entrar no anel; Mage usa faixa ideal, histerese e procura posicoes com LOS no NavMesh.
Compilacao passou contra Unity 2022.3.62f3. Avisos anteriores: NavigationStatic e ItemEffect.
Falta antes de concluir CP1: suite real de Play Mode (individual, grupos melee, flanco, ranged/bordas/cobertura, grupo misto 25, dash e morte). Ajustar somente falhas observadas. Nenhum arquivo de ondas, arena, camera ou HUD foi alterado.
Depois: CP2 presets seguros para os prefabs existentes e ajuste somente da taxa da locomocao nos Controllers gerados; CP3 regressao/relatorios/instrucoes.
Validacao parcial CP1: individuo, oito melee, flanco, faixa ranged e recuo na borda passaram no runner Unity. Cenário com parede/LOS falhou; diagnostico de posicao/rota adicionado, investigacao pendente. Corrigida tambem inicializacao nativa de NavMeshPath para Start (Unity nao permite no inicializador de MonoBehaviour). Grupo 25 ainda nao executado ate superar LOS. Nao marcar CP1 como concluido antes da suite completa.

### CP1 concluido — navegacao e comportamentos

Validacao final em Unity 2022.3.62f3, projeto isolado, runner PlayMode com passo simulado de 1/60 s: PASS. A falha parcial de deslocamento vinha da fixture a 5000 unidades com passos diminutos no batch headless; corrigida a fixture para 200 unidades e o passo do runner, sem mudar a taxa do jogo. Parede/LOS tambem passou. Corrigida a tolerancia final de chegada melee para nao estacionar fora do alcance de ataque.

Testes executados: guerreiro individual; alcance final e pausa durante golpe; evento duplicado sem dano extra; cooldown; alvo escapando do alcance; cancelamento por morte; oito melee com destinos distintos; flanco lateral e aproximacao final; ranged aproximando/recuando; recuo junto da borda; contorno de cobertura para obter LOS; 25 agentes mistos sem sobreposicao persistente e dentro do NavMesh; alvo deslocado como dash; morte liberando reservas e colliders. Grupo misto: 1000 decisoes e 265 caminhos em 14 s simulados (nao e benchmark de CPU).

Arquivos do checkpoint: Assets/Scripts/Enemy/EnemyAI.cs, Assets/Tests/Editor/EnemyNavigationChecks.cs (+ meta), Docs/Validation/EnemyAI-PlayMode.xml e este documento. Compilacao Roslyn contra assemblies da Unity passou; avisos anteriores permanecem. Cena, ondas, prefabs, animacoes, vida/dano, camera e HUD nao foram regravados.

Falta: CP2 comando de Editor para aplicar HP/velocidades/perfis nos tres prefabs referenciados pelo WaveManager e ajustar apenas locomocao; CP3 regressao, instrucoes e relatorios. Testes visuais na arena aprovada, Hit/Death com os modelos reais e sensacao de combate continuam pendentes; a suite usa atores sinteticos para isolar navegacao e dano/eventos.

## CP2 concluido — configuracao segura dos prefabs

CP1 registrado no commit local e4de539. Novos arquivos: Assets/Editor/EnemyAISetup.cs e Assets/Tests/Editor/EnemyAISetupChecks.cs (ambos com meta), Docs/Validation/EnemyAI-Presets-EditMode.xml. Modificado Assets/Editor/SurvivalGameSetup.cs somente nos valores iniciais dos inimigos e na taxa de locomocao para futuras geracoes.

Tools > Underdog > Update Enemy AI Presets resolve os tres prefabs reais do WaveManager da cena ativa; valida papeis/componentes/Controllers antes de escrever e pede confirmacao com os caminhos exatos. Cria backups dos prefabs e Controllers copiados em Assets/Generated/EnemyAI_<data>. Aplica Warrior 175 HP/2.5, Rogue 60 HP/5.5, Mage 75 HP/2.6 e distancias 6/7.5/9; configura separacao e decisoes. Somente o estado Locomotion passa a usar LocomotionRate. Clips, eventos, velocidades dos ataques, Hit/Death, dano, cooldown e referencias do manager continuam existentes. Em falha durante gravacao, restaura prefabs mantendo seus .meta/GUIDs. Nao altera cenas nem assets KayKit.

Validacao: compilacao de todos os scripts contra Unity 2022.3.62f3 PASS; runner EditMode PASS em prefabs sinteticos (perfis, backups, GUIDs mantidos, Controllers originais preservados, ataque/evento/Hit/Death preservados, rejeicao de prefab duplicado). Relatorio XML anexado. Nao aplicado ainda aos prefabs da partida real: executar o menu na cena UnderdogSurvival, fora do Play Mode. Nao executar Prepare Survival Game para aplicar somente IA.

Falta CP3: regressao de sobrevivencia/combate, verificacao dos hashes de arquivos protegidos, documentacao de parametros e testes de arena. Validacao visual e balanceamento dos modelos reais ainda precisam de Play Mode interativo.

## CP3 concluido — regressao e entrega (2026-11-15)

CP2 registrado no commit local 30e7d51. Arquivos desta etapa: Docs/EnemyAI.md (instrucao, parametros e roteiro manual), relatorios XML em Docs/Validation, EnemyAISetup.cs/EnemyAISetupChecks.cs (recusa de alteracoes nao salvas no prefab/Controller/Prefab Mode) e EnemyAI.cs (restaurada acentuacao original de comentarios/rotulos). Nao houve outra mudanca de gameplay nesta etapa.

Validacoes finais executadas:
- Compilacao de todos os scripts runtime/Editor contra assemblies Unity 2022.3.62f3: PASS; somente os dois avisos preexistentes.
- Runner Unity EditMode em projeto isolado: 3/3 PASS. Presets via AssetDatabase/PrefabUtility, preservacao de backup/GUID/Controller/eventos/Hit/Death, slots duplicados e assets com alteracoes nao salvas rejeitados; regressao de vida e PlayerCombatSelfCheck existente.
- Runner Unity PlayMode em projeto isolado: 2/2 PASS. Suite nova de navegacao com colisores/agentes reais e suite SurvivalChecks existente (projeteis 60/10 FPS, dano unico, area, cinco ondas vazias/vitoria/derrota). Grupo de 25: 1000 decisoes, 259 caminhos em 14 s simulados no ultimo run; nao e medicao de CPU/GPU.
- Comparacao SHA256 de 3700 arquivos protegidos: zero diferencas. Diff contra baseline 4011aaf tambem sem alteracao em cenas, assets gerados/originais, ondas, jogador, combate/vida, camera, HUD, pacotes ou ProjectSettings.
- git diff --check: PASS. Nenhum push ou merge realizado.

Para aplicar: abrir UnderdogSurvival fora do Play Mode, salvar trabalho pendente nos assets, Tools > Underdog > Update Enemy AI Presets e conferir/confirmar os tres caminhos exibidos. O menu faz os backups e aplica os perfis; a partida/cena real nao foi regravada por esta sessao. NAO executar Prepare Survival Game para esta atualizacao. Nao precisa rebake do NavMesh existente.

Pendentes exclusivamente no Editor interativo: validar sensacao/animacoes dos modelos reais, Mage junto de paredes/colunas reais, dash real do jogador no grupo, tres magias, cinco ondas completas com combate, derrota/reinicio e Profiler com 15-25 agentes. Roteiro e todos os parametros em Docs/EnemyAI.md. Nao declarar esses testes manuais concluidos com base na compilacao ou nas fixtures sinteticas. Mudanca de HP/velocidade pode exigir ajuste fino posterior sem alterar a composicao das ondas.

Estado de retomada: runtime, ferramenta segura e suites concluidos; nao refazer CP1/CP2. Proxima sessao deve aplicar/validar na arena e corrigir apenas problemas observados. O arquivo nao rastreado Assets/Generated/UnderdogSurvival/EditorBuildSettings.backup.txt.meta apareceu no import do Editor; foi preservado e ficou fora dos commits de IA. Commits locais de implementacao: e4de539 e 30e7d51; o commit deste checkpoint sucede ambos.

## CP4 concluido — protecao de feedback; hipotese de pausa nao confirmada (2026-11-15)

Usuario relatou que Iniciar/Enter nao respondiam e confirmou que o botao Pause da Unity estava azul. Com o Editor pausado, os frames de gameplay e callbacks de inicio nao avancam. Nao foi identificado defeito novo no binding do botao ou na progressao das ondas. O log do Editor tambem registra NullReferenceException em CombatFeedback.Restore/OnDisable apos recompilacoes; essa excecao pode acionar Error Pause. Nao foi possivel inspecionar ou alterar o estado vivo do Editor por Pipeline (indisponivel nesta Unity 2022.3).

Causa da excecao reproduzida: durante recarga de scripts, Renderer[] pode ser restaurado sem o cache nativo MaterialPropertyBlock[]; Restore verificava apenas renderers, mas acessava originais[i]. Agora recusa cache nulo/incompleto e entradas nulas, mantendo a restauracao normal quando o cache existe. Mudanca restrita a CombatFeedback.cs; nenhum ajuste em WaveManager, HUD, input, IA ou configuracao de ondas.

Arquivos: Assets/Scripts/Combat/CombatFeedback.cs; Assets/Tests/Editor/CombatFeedbackSelfCheck.cs (+ meta); Docs/Validation/StartResume-EditMode.xml; este checkpoint. Menu de verificacao: Tools > Underdog > Check Combat Feedback (Edit Mode).

Validacoes: regressao nova falhou antes da correcao com a mesma NullReferenceException da linha 48 (XML anterior guardado em Temp/StartResumeCheck/feedback-before.xml); apos correcao, runner Unity 2022.3 EditMode 4/4 PASS, incluindo vida, PlayerCombat e presets de IA existentes. Testa cache ausente, vazio, entradas nulas, Renderer removido e restauracao normal de propriedades. Compilacao de todos os scripts passou, com os dois avisos anteriores. Nao equivale a teste interativo de inicio da partida.

Alteracoes locais encontradas e preservadas: Melee/Fast/Ranged.prefab, UnderdogSurvival.unity (ajuste de fonte), nova pasta EnemyAI_20261115_143647 e seus metas. Nao inclui-las no commit desta correcao. Checkpoint anterior d667a11 permanece como baseline de IA.

Aplicacao/teste manual pendente: parar Play, aguardar compilacao, limpar erros antigos do Console, entrar novamente em Play e garantir que Pause nao esteja azul. Testar Iniciar, repetir com Enter e observar o comeco da primeira onda. Error Pause pode continuar habilitado; nao ocultar erros novos. Na proxima sessao, consultar este checkpoint e confirmar o teste no Editor antes de investigar outros sistemas.

## CP5 concluido — inicio validado com a cena real (2026-11-15)

Correcao do diagnostico: o usuario esclareceu que o botao reagia mas o painel continuava na tela; a conclusao anterior que atribuiu o bloqueio ao Pause foi insuficiente. CP4 comprovou/corrigiu somente a excecao independente do feedback, nao a causa desse relato de inicio. Nao assumir que testes sinteticos de ondas vazias validam o clique na cena real.

Foi preparada uma copia isolada da UnderdogSurvival atual com 129 assets/settings e dependencias reais (22.4 MiB), mantendo GUIDs, modelos, Controllers, configuracoes e pacotes locais, em Temp/StartSceneVerification. Teste Unity 2022.3.62f3 PlayMode carregou a cena, entregou evento de clique ao Button real, verificou mudanca Inicio -> Jogando, painel fechado, PlayerMovement/PlayerCombat habilitados e primeiro inimigo da primeira onda. PASS antes e depois de incorporar a checagem repetivel. XML final em Docs/Validation/ActualSceneStart-PlayMode.xml.

Na tentativa seguinte do proprio usuario, a captura temporaria no Editor registrou: playing=True, paused=False, frame=57, time=0.9488879, scale=1, NavMesh=490 vertices, WaveManager ativo em Jogando, painel inicial False, HP=100, movimento/combate ativos e um listener runtime no botao. O usuario confirmou: "agora desapareceu". Primeira onda agendada para time=4.698767 (intervalo inicial existente de 4 s). Portanto o inicio foi confirmado na sessao atual; nao foi identificado defeito reproduzivel adicional que justificasse alterar WaveManager, HUD, input ou ondas. Causa pontual do comportamento anterior permanece sem comprovacao; nao declarar uma nova correcao de gameplay.

Novo arquivo Assets/Tests/Editor/MatchStartChecks.cs (+ meta): Tools > Underdog > Check Match Start (Play Mode). Executar com a partida ainda na tela inicial e Play sem pausa. A checagem aciona o evento do botao existente e observa painel, comandos e primeiro spawn, sem alterar configuracao/quantidades. Nao simula o dispositivo fisico de mouse nem joga as cinco ondas completas. A captura temporaria StartGameProbe foi removida; nenhum monitor automatico foi deixado no projeto.

Validacao: compilacao PASS com os dois avisos preexistentes; teste da cena real 1/1 PASS; hashes dos quatro arquivos locais de cena/prefabs continuam iguais ao inicio da investigacao. Mudancas locais de fontes, presets e backups do usuario preservadas e fora do commit desta etapa. Nao houve push/merge nem alteracao de arquivos runtime de gameplay neste checkpoint.

Retomada: CP1-CP3 de IA e protecao de feedback CP4 continuam existentes. Se o inicio voltar a falhar, executar Check Match Start na tela inicial e capturar o primeiro erro/estado real antes de modificar sistemas. Pendente: confirmacao humana do primeiro spawn e jogabilidade completa apos o painel fechar; o primeiro spawn foi comprovado automaticamente na copia real.

## CP6 concluido — movimentacao, Stamina e religacao do inicio (2026-11-15)

Baseline local: 057513e. Preservadas as mudancas do usuario em UnderdogSurvival, tres prefabs de inimigos e pasta de presets. Analise: entrada Horizontal/Vertical correta no InputManager; CharacterController ativo, velocidade 5, root motion desligado. Na copia real, deslocamento direto de 2.5 unidades passou sem bloqueio por piso/Animator. Captura do Editor mostrou Inicio, HP100, movimento/combate desabilitados; nao capturou teclas WASD pressionadas. Portanto nao afirmar validacao de dispositivo fisico.

Falha reproduzida no HUD: apagar o listener runtime e reativar o componente deixava a partida em Inicio, pois a ligacao existia apenas em Start. Antes da correcao: 2/3 testes passavam, teste de religacao falhava (XML em Temp/PlayerMovementCheckpoint/hud-reload-before.xml). SurvivalHUD agora liga em OnEnable e remove somente seus callbacks em OnDisable. Sem mudanca de layout, spawns, ondas ou regras de jogo. MatchStartChecks passou a verificar essa religacao.

PlayerMovement ampliado preservando campos serializados e mecanicas: referencias iniciadas em Awake, aceleracao 40/frenagem55, Control com velocidade1.4x, Stamina100/consumo18/regeneracao25/atraso0.75/recuperacao minima20. Sem consumo parado ou bloqueado. Esgotado anda normalmente. Dash Shift sem custo, impulso12x0.2/cooldown1 e retorno curto com desaceleracao120; gravidade/colisao permanecem no CharacterController. Direcao de movimento independente da rotacao pelo mouse. Animator recebe deslocamento real; LocomotionRate opcional preparado para CP7. Morte impede atualizacao de movimento.

Arquivos do checkpoint: PlayerMovement.cs; SurvivalHUD.cs; MatchStartChecks.cs; PlayerMovementChecks.cs (+ meta); Docs/Validation/PlayerMovement-PlayMode.xml; este documento. Compilacao PASS (avisos anteriores apenas). Unity PlayMode na copia real: 3/3 PASS — inicio/spawn, religacao do botao, deslocamento real, Sprint durante evento LancarMagia e durante Hit; fixture testa aceleracao/frenagem, diagonal, consumo/atraso/regeneracao, esgotamento/recuperacao20, dash com/sem Stamina, cooldown, retorno andar/correr, parede em dt0.3, bloqueio sem consumo, Hit/morte. Entradas injetadas para repetir casos; nao simula teclado/mouse fisicos.

Pendentes CP7: ferramenta segura para ritmo do Animator existente, documentacao final e validacao de integridade. Testes manuais pendentes: dispositivo fisico em Game com foco, game feel, dash contra grupos/props reais, tres magias durante corrida e partida completa. Nao reimplementar CP1-CP6; WaveManager, camera, vida/dano e inimigos permanecem existentes.

## CP7 concluido — Animator, documentacao e entrega (2026-11-15)

CP6 registrado no commit local 478e44d. Novos arquivos: Assets/Editor/PlayerMovementSetup.cs (+ meta), Docs/PlayerMovement.md e Docs/Validation/PlayerMovement-Animator-EditMode.xml. Alterado SurvivalGameSetup.cs somente para configurar LocomotionRate no Animator do jogador de futuras geracoes. Nenhuma mudanca no gerador de ondas ou na camera.

Tools > Underdog > Update Player Locomotion identifica o Controller referenciado pelo PlayerMovement ativo, exige Edit Mode e assets salvos, recusa assets originais KayKit, pede confirmacao com caminho concreto, cria backup e parametriza somente Locomotion. Mantem GUID, Blend Tree, demais estados e clips/eventos; restaura o arquivo de backup em falha de gravacao. A cena nao e salva nem sobrescrita. Aplicacao automatica feita somente no Controller da copia de validacao, nao no asset da partida do usuario.

Clips reais reutilizados: Idle_A, Running_A, Walking_Backwards, Running_Strafe_Left/Right, Dodge_Forward/Backward/Left/Right (assets PlayerIdle/Forward/Backward/Left/Right, PlayerDash0-3 ja existentes). Sprint usa o ritmo da locomocao atual, sem inventar clip ou reconfigurar camadas Upper Body/Feedback.

Validacao final: compilacao de runtime/Editor PASS (avisos anteriores); Unity EditMode 1/1 PASS no Controller real copiado (backup/GUID/clips/eventos e Dash/ataques/Hit/Death preservados); Unity PlayMode 3/3 PASS na copia real com o Controller ajustado e as fixtures de fisica/Stamina. Teste Sprint com Mage real verificou LocomotionRate=1.4, evento de magia concluido em movimento e movimento durante Hit. Casos de dash cheio/vazio/diagonal/cooldown/retorno e colisao foram incluidos. Relatorios XML anexados. Nao equivale a teste de teclado/mouse fisicos ou aprovacao visual do game feel.

Como aplicar: parar Play, aguardar compilacao completa, abrir UnderdogSurvival, executar Update Player Locomotion, confirmar backup e iniciar nova sessao de Play. Valores novos de PlayerMovement inicializam automaticamente; conferir Inspector conforme Docs/PlayerMovement.md. Nao executar Prepare Survival Game. Menus Check Player Movement e Check Match Start permitem repetir verificacoes de runtime/inicio. Nenhum logger automatico foi mantido (PlayerInputProbe removido).

Pendentes manuais: WASD/mira fisicos com janela Game em foco; validar se o relato de falta de controle persiste apos a religacao do inicio; corrida em todas as direcoes, recuperacao20, resposta/frenagem, tres habilidades, colisao/dash em grupos e props reais, cinco ondas completas/morte/reinicio. Se reaparecer bloqueio, registrar estado Inicio/Jogando/Derrota e componentes habilitados antes de atribuir uma causa. Camera, ondas, inimigos, dano/vida e layout HUD foram preservados; so o ciclo de ligacao dos botoes do HUD mudou. Alteracoes locais de cena/prefabs/presets do usuario ficam fora dos commits desta etapa. Nenhum push/merge.

## CP8 concluido — expansao de combate e buffs em runtime (2026-11-15)

Usuario confirmou funcionamento da etapa anterior. O novo prompt dizia que IA coletiva/Stamina nao existiam; a inspecao dos arquivos confirmou ambas implementadas. Foram preservadas, sem buffs de Stamina e sem modificar o dash do jogador. Baseline: 4f65714. Assets locais modificados pelo usuario (cena, tres inimigos, Player.controller e pastas de presets/backups) permanecem fora dos commits. Durante esta etapa tambem apareceram exclusoes locais de ArenaTeste_backup e SampleScene 1 (+ metas); nao restaurar nem incluir no commit de codigo.

Implementado:
- CombatDisplacement calcula impulso amortecido sem Update/Move proprio; EnemyAI e PlayerMovement continuam donos do CharacterController. Inimigos limitam o passo ao NavMesh, sincronizam nextPosition e retomam IA apos empurrao.
- EnemySpecialAttack: Warrior pesado 25/alcance2.8/preparo0.9/cooldown6/empurrao; Rogue aviso0.65/dash0.25/vel13/dano15/cooldown5/recuperacao0.4/range3-8, direcao travada, aviso vermelho, dano unico, coordenação de inicio e cancelamento por morte/empurrao; Mage leque de tres projeteis/preparo0.65/cooldown7 em movimento. Especiais entram nas ondas3/4/5 respectivamente; spawn/order/counts intactos. Parametros configuraveis por componente.
- Mage pode navegar/recuar/disparar com rotacao separada. Runtime preparado para camada Upper Body; alternativa temporaria de corpo inteiro ate configurar os Controllers no CP9.
- PlayerCombat: explosao50, impulso radial12 por0.3s, deduplicacao/LOS existentes preservados, feedback de particulas reforcado. Migra somente dano padrao antigo35 em runtime; valores personalizados preservados. Projectile foi inspecionado e reutilizado sem troca de sistema.
- PlayerBuffs: seis definicoes serializaveis, tres ofertas unicas aleatorias, aplicacao unica, acumulos calculados sobre bases capturadas uma vez, limites no Inspector e resistencia em Vida. Vitalidade usa PlayerHp existente. BuffSelectionUI acrescenta somente painel de escolha e aviso da melhoria aplicada (botoes/1-3), sem redesenhar HUD.
- WaveManager acrescenta EscolhendoBuff apos ondas1-4, suspende comandos/spawns ate selecao valida, rejeita repeticao, cancela ao morrer e vence apos5. Composicao e regras de spawn continuam existentes.

Validacao: compilacao de runtime/Editor PASS (dois avisos anteriores). Runner Unity2022.3 PlayMode em copia isolada: 2/2 PASS, suites CombatExpansionChecks e BuffChecks. Cobertura: pesado/empurrao; aviso/direcao fixa/esquiva/dano unico/morte do Rogue; Mage preparando em movimento e tres tiros em leque; empurrao contra parede/NavMesh e retomada; explosao50 em dois alvos com colliders duplicados e impulso radial; seis buffs/acumulos/limites/resistencia/vitalidade; 40 spawns, quatro escolhas, nenhum spawn sem selecao, indices invalidos/duplo clique, morte durante escolha e quinta onda/vitoria. A primeira falha de Vitalidade era fixture com aceitaDano=false antes de Iniciar; corrigido somente o teste para simular dano valido.

Arquivos: CombatDisplacement.cs, EnemySpecialAttack.cs, EnemyAI.cs, PlayerMovement.cs (apenas impulso adicional), PlayerCombat.cs, Vida.cs, WaveManager.cs, PlayerBuffs.cs, BuffSelectionUI.cs, CombatExpansionChecks.cs e BuffChecks.cs (+ novos metas), Docs/Validation/CombatExpansion-Runtime.xml e este checkpoint.

Falta CP9: validar ferramenta segura CombatExpansionSetup, Controllers/mask/animacoes reais e assets de aviso/rajada na copia, teste de reinicio/restauracao de atributos, regressao anterior, instrucoes e verificacao de integridade. Nenhum asset de cena/prefab/Animator do usuario foi configurado automaticamente. Play Mode automatizado nao significa aprovacao visual ou teste humano de balanceamento.

## CP9 concluido — configuracao segura, animacoes reais e regressao (2026-11-15)

CP8 registrado no commit local 26b039f. Retomada consultou checkpoint, status, relatórios e hashes; nao refez runtime concluido nem incorporou arquivos locais do usuario. Novo guia completo: Docs/CombatExpansion.md.

Implementado e integrado:
- CombatExpansionSetup.cs (+ meta): Tools > Underdog > Prepare Combat Expansion identifica cena/3 prefabs reais no WaveManager, valida Unity2022.3/Edit Mode/arquivos salvos, apresenta confirmacao com os caminhos, cria backups antes de escrever e configura via APIs do Editor. Copia Controllers, preserva GUIDs/fileIDs/componentes existentes, cria material URP vermelho transparente e prefab roxo da rajada; salva a cena atual com PlayerBuffs e explosao50. Rollback restaura cena/prefabs em falha; originais KayKit e Controllers anteriores permanecem intactos. Cada execucao cria pasta propria e reutiliza componentes/camadas sem duplicacao.
- Mage: mascara baseada no spine do rig real, Attack/Special na Upper Body, pernas em Blend Tree com Idle_A/Running_A e Walking_Backwards/Running_Strafe_Left/Right. Rogue: Dodge_Forward ajustado a duracao da investida. Warrior/Rogue reutilizam Melee_1H_Attack_Chop e Mage Ranged_Magic_Shoot para preparo com SpecialRate; copias dos especiais removem eventos basicos, preservando evento unico nos ataques normais. Clips descobertos via AssetDatabase.
- Ajustes confirmados na integracao: apos impulso/investida limpa caminho antigo e agenda nova decisao (teste de retomada real incluido); aviso pesado usa cone coerente com o alcance; atraso/variacao dos especiais configuraveis; recalculo de buffs nao piora cooldown/resistencia personalizados anteriores; clique da escolha nao dispara magia no mesmo frame em que PlayerCombat e reativado.
- CombatExpansionSetupChecks.cs (+ meta) oferece verificacao repetivel dos assets preparados. SurvivalChecks atualizado para dano50, quatro escolhas obrigatorias e dano fatal de teste suficiente apos buffs; SurvivalGameSetup atualiza somente dano inicial50 para futuras geracoes.

Validacoes concluidas no Native Test Runner Unity2022.3.62f3 em Temp/StartSceneVerification (copia isolada da cena e assets reais, sem Pipeline):
- PlayMode 8/8 PASS: CombatCoreTests (especiais/empurrao/buffs/cinco ondas), CombatSceneTests (Mage real movendo pernas e disparando por Animation Event; Rogue real com aviso/Dodge; reinicio real sem buffs/atributos residuais) e regressao existente de grupos25/movimentacao/sobrevivencia. Relatorio Docs/Validation/CombatExpansion-PlayMode.xml.
- EditMode 3/3 PASS: CombatAssetTests (backups, GUID/fileID, Controllers originais e preservacao de camera/HUD/ondas/dash; mascara/animacoes/eventos/materiais) e PlayerCombat/CombatFeedback anteriores. Relatorio Docs/Validation/CombatExpansion-EditMode.xml.
- Falhas intermediarias de regressao eram expectativas/fixtures antigas: Vitalidade com aceitaDano=false, comparacao float exata, dano100 insuficiente apos buffs e cena de teste carregada sem buildIndex. Corrigidos somente os testes correspondentes; reinicio real via WaveManager.Reiniciar foi comprovado com Build Settings da copia, sem mudar os do projeto principal.
- Hashes SHA256 dos cinco assets locais protegidos iguais ao inicio (cena, Melee/Fast/Ranged e Player.controller). Sem alteracao em SampleScene, KayKit, pacotes, ProjectSettings, camera, ArenaNavigation, SurvivalHUD ou Projectile. Compilacao runtime/Editor passou; somente avisos preexistentes NavigationStatic e ItemEffect. git diff --check aprovado.

Estado de entrega: runtime, configurador seguro, suites e documentacao concluidos. Nao refazer CP8/CP9. Os assets da partida principal NAO foram configurados automaticamente; executar fora de Play: salvar trabalho pendente > Prepare Combat Expansion > conferir/confirmar caminhos > Check Combat Expansion Setup (Edit Mode) > nova sessao Play. O configurador salva a cena atual apos backup e confirmacao; nao regera a arena nem requer rebake do NavMesh. Todos os valores de especiais, empurrao e catalogo/limites de buffs estao no Inspector. Detalhes e arquivos no guia.

Pendente exclusivamente na Unity interativa: aplicar na cena principal; avaliar animacoes/visibilidade/transparencia/efeitos e UI em Game, teclado/mouse fisicos, colisao nos props reais, balanceamento das quatro escolhas/especiais, cinco ondas jogadas por uma pessoa, derrota/reinicio e Profiler com 15-25. Testes automatizados usam fixtures e copia real, nao comprovam sensacao visual ou desempenho de hardware. Alteracoes/exclusoes locais do usuario continuam fora dos commits. Nenhum push/merge.

## CP10 concluido — nucleo corpo a corpo e protecao de pausa (2026-11-21)

Baseline limpo a0c6f38; CP8/CP9 e integracao de assets ja commitados pelo usuario. Sprint/Stamina existentes confirmados e preservados. Analise: PlayerCombat centraliza mira/cooldowns/eventos; buffs, HUD, PlayerHp e WaveManager dependem dele. Evitada duplicacao: PlayerMelee opcional acrescenta dano fisico usando os mesmos atributos e Animation Event LancarMagia. Mago segue pelo caminho anterior.

Implementado: combo configuravel/reset, golpe em cone, circular multialvo, pesado, deduplicacao por Vida/LOS/empurrao existente; rastro opcional; morte/cancelamento. GamePause preserva ataques pendentes, bloqueia input ao retornar e pausa o tempo; protecoes nos Updates de movimento/combate/inimigos/projeteis/ondas/buffs e no evento inimigo. Nenhuma alteracao em cenas/prefabs/Controllers/KayKit, atributos do Mago ou composicao de ondas.

Arquivos: PlayerMelee.cs, GamePause.cs, PlayerMeleeChecks.cs (+ metas); PlayerCombat.cs, PlayerMovement.cs, EnemyAI.cs, Projectile.cs, WaveManager.cs, BuffSelectionUI.cs. Compilacao Roslyn PASS (avisos anteriores); Unity2022.3 batch -executeMethod PlayerMeleeChecks.Run PASS e retorno0: cone, deduplicacao/multialvo, circular, parede, morte e pausa/retorno. Log completo em Temp/InterfaceClasses/melee.log; resumo permanente em Docs/Validation/InterfaceClasses-CP10.txt. Esse teste e Edit Mode sintetico, NAO validacao de animacao/controle fisico nem suite Play Mode.

Ainda falta: gerar prefab Knight/espada/Controller/eventos/VFX; menu3D/selecao; HUD/buffs/pausa/configuracoes; integracao entre cenas e testes reais. GameDefinition/GameFlow/MenuCameraMotion estao em trabalho e ainda nao entram no commit CP10. Nao usar estes scripts soltos para declarar a etapa inteira concluida. Proximo checkpoint: concluir fluxo/UI/configurador e validar na copia antes de aplicar ao projeto. Atualizar esta lista ao concluir. Sem push/merge, sem backups nos commits.

## CP11 concluido — menu, classes, HUD e fluxo integrado (2026-11-21)

CP10: commit 95e0ec5. Base integrada sem recriar status, PlayerMovement, magias do Mago, IA ou ondas. GameDefinition separa referencias de classe/cenas/creditos; GameFlow escolhe o prefab antes de WaveManager.Awake, atualiza Follow/LookAt e descarta o jogador anterior. Nenhum DontDestroyOnLoad ou segundo WaveManager. Reinicio mantem classe; menu permite troca limpa.

Implementado: GameInterface uGUI (menu, selecao, configuracoes, HUD HP/Stamina/habilidades/icones/cooldowns/onda/restantes/buffs, pausa e resultado com tempo/eliminacoes); MenuCameraMotion com limites/suavidade; cartas de buffs com icone/acumulos/entrada/hover; nomes dos buffs adequados ao Guerreiro sem mudar tipos/limites. GamePause pausa gameplay preservando pendencias e bloqueia clique no retorno; corrigidos nomes ResetStatics para nao colidir com callback Reset da Unity. AudioListener/PlayerPrefs controlam volume geral, fullscreen, resolucoes e qualidade. Nao existem AudioSources nos scripts/cenas inspecionados; sliders separados de musica/SFX nao foram criados sem fonte/roteamento real (pendencia declarada).

GameInterfaceSetup: Tools > Underdog > Prepare Game Interface and Classes, com confirmacao dos destinos, backups antes de modificar arena/menu/Build Settings, restauracao em falha e pastas unicas. Cria MainMenu com modelos Idle, piso/paredes/tochas KayKit resolvidos por AssetDatabase, luz azul/dourada/particulas e parallax; snapshots dos jogadores, Knight150HP/10%resistencia, espada sword_1handed fbx(unity) no handslot direito, Controller/mask/clips/VFX/rastro dourado. Copia materiais e efeitos; preserva originais. Reutiliza componentes na arena e desabilita apenas apresentacao antiga do HUD, sem remover objetos. Nenhum mapa/chave/porta novo.

Clips reais confirmados pela Unity: combo Melee_1H_Attack_Chop, Melee_1H_Attack_Slice_Diagonal, Melee_1H_Attack_Slice_Horizontal; circular Horizontal; pesado Melee_1H_Attack_Jump_Chop. Locomocao/dash/Hit/Death preservados do Controller copiado. Especiais usam um LancarMagia por clip; dano/knockback/cooldowns/buffs usam componentes anteriores.

Validacao executada:
- Compilacao Roslyn e compilacao nativa Unity2022.3.62f3 PASS; dois avisos antigos NavigationStatic/ItemEffect.
- Native Edit Mode GameInterfaceChecks PASS: configuracao em copia da arena, snapshots de camera/ondas/referencias iguais, atributos150/10%, espada/rastro, eventos unicos e nucleo melee. Build Settings restaurados.
- Native Play Mode InterfacePlayChecks PASS: botoes reais via UnityEvent, selecao Guerreiro, um jogador, dano30/45/80 por eventos reais do Animator, pausa/timeScale e bloqueio de solicitacao, reinicio sem atributos/buffs residuais, selecao Mago100HP, derrota e retorno ao menu. Fixture controla spawns para isolar os eventos; nao e uma partida humana completa.
- Regressao em Play PASS: BuffChecks (40 spawns/quatro escolhas/cinco ondas/vitoria/morte), SurvivalChecks (Mago/projeteis60 e10FPS/LOS/dano unico/vitoria/derrota), CombatExpansionChecks, EnemyNavigationChecks (inclui25) e PlayerMovementChecks (incluiStamina/dash). Sem erros de gameplay/compilacao no run final. Aviso de probes/graficos Null esperado no batch -nographics; nao valida render.
- Falhas intermediarias resolvidas: variantes fbx/fbx(unity) da espada e falso nulo de componente nativo Unity ao copiar CharacterController. Erros de callback static Reset removidos. Nao foram mascarados os erros com Error Pause desabilitado.

Arquivos: novos GameDefinition, GameFlow, GameInterface, MenuCameraMotion, GameIcons, UICardMotion, GameInterfaceSetup, GameInterfaceChecks, InterfacePlayChecks (+ metas); alterados GamePause, PlayerMelee (impacto), PlayerBuffs, BuffSelectionUI, WaveManager (eliminacoes). Guia Docs/InterfaceAndClasses.md; resumos Docs/Validation/InterfaceClasses-CP10.txt e InterfaceClasses-CP11.txt. Logs completos temporarios em Temp/InterfaceClasses. Pastas Assets/Generated/GameInterface_<data> desta sessao sao fixtures/backups e NAO entram nos commits.

Aplicacao manual: fora de Play abrir/salvar UnderdogSurvival > Prepare Game Interface and Classes > conferir e confirmar caminhos > abrir MainMenu > Play. A cena original, os prefabs existentes, KayKit e Build Settings permanecem inalterados no workspace ao final dos testes; apenas copias foram configuradas. Nao executar Prepare Survival Game para esta etapa.

Pendentes: aplicar na partida principal; avaliar layout em1280x720/1920x1080, materiais/luzes/particulas/tochas/parallax, rig/espada/rastro/animacoes e game feel; teclado/mouse fisicos, qualidade/resolucao/fullscreen/persistencia real entre sessoes, duas partidas humanas de cinco ondas, pausas em dash/buff e Profiler. Falta roteamento/fontes para volumes separados de musica/SFX. Nao declarar esses itens aprovados pelo batch. Proxima sessao deve consultar CP11 e o guia; nao reimplementar CP10/CP11. Sem push/merge e sem backups nos commits.

## CP12 concluido — polimento visual e giro defensivo (2026-11-21)

Baseline 8b2b47d. Alteracoes locais do usuario preservadas e fora do commit: UnderdogSurvival.unity, EditorBuildSettings, MainMenu nao rastreado, presets GameInterface_20261121_230407 e demais fixtures anteriores, WebP original da logo. Restore point em Temp/restore/VisualPolish; SHA256 de MainMenu, arena e Build Settings iguais ao inicio ao finalizar.

Implementado:
- GameInterface: logo real, navegacao lateral menor/translucida, bordas douradas em tiras, hover; pause/configuracoes compactos no mesmo estilo. Placas HP/Stamina e onda/inimigos; tres cartoes com icones, cooldown radial/numerico, destaque pronto, flash ao sofrer dano e DEFESA ATIVA. Consultas/logica de HUD e callbacks de menu anteriores preservados.
- Logo fornecida estava em Underdog3D_Logo.png.webp (DefaultImporter). Criada copia PNG2172x724 com os mesmos pixels/alpha; importacao Sprite e referencia GameDefinition.logo. Original preservado. Pillow foi usado so como conversor temporario em Temp/LogoCodec, sem dependencia de jogo/pacote novo.
- PlayerMelee: giro visual360 no pivo do rig, separado da mira/CharacterController; clip horizontal existente copiado/sincronizado e evento LancarMagia unico. Arco fisico fino/tapered MeleeSweepEffect substitui a explosao principal do circular, com rastro. Dano45/raio/cooldown4 anteriores mantidos; deduplicacao e LOS preservadas. Novo ataque bloqueado durante0.65s do giro, movimento/dash mantidos.
- Defesa durante circular:50% adicional por0.85s via Vida.Proteger/CancelarProtecao, com tempo escalado, expiracao/cancelamento/morte/reinicio. Combina com resistencia sem sobrescreve-la. Preset default150HP/10% passa175HP/20% (somente quando HP nos dois componentes ainda padrao); customizacoes preservadas. Nenhum comando/habilidade/custo de Stamina novo. Mago/ondas/buffs/inimigos/camera de gameplay inalterados.
- VisualPolishSetup: Tools > Underdog > Polish Interface and Warrior, com confirmacao dos caminhos e backups/rollback das cenas. Copia GameDefinition/Guerreiro/Controller/clips/efeito. Menu frontal ortografico com parede, personagens Idle a direita, piso aberto desativado, parallax menor e luz frontal suave; reutiliza Portrait Fill e nao multiplica escala da parede em repeticao. Build Settings e assets KayKit nao modificados. Nao reaplicar Prepare Game Interface and Classes para esta atualizacao.

Validacoes concluidas:
- Compilacao Roslyn + compilacao nativa Unity2022.3.62f3 PASS; avisos antigos NavigationStatic/ItemEffect.
- Edit Mode na copia: aplicacao do polimento duas vezes, camera/ondas/referencias iguais, logoSprite, pivo/efeito, preset175/20%, eventos unicos; VisualPolishChecks prova100 ->40 com defesa,80 sem defesa, expiracao/cancelamento/buffs/morte.
- Play Mode nativo: menu/selecao, combo30/circular45/pesado80 por Animation Events reais, defesa reduzindo50 ->20 durante giro, pause/Continuar, restart175HP sem protecao residual, Mago100HP, derrota/menu. Regressao BuffChecks (40 spawns/quatro escolhas/cinco ondas), SurvivalChecks (inclui projeteis60/10FPS), CombatExpansionChecks, EnemyNavigationChecks (25 agentes), PlayerMovementChecks PASS.
- Capturas com dispositivo grafico e RenderTexture revistas: menu1280x720/1920x1080, configuracoes, HUD, giro/defesa e pause. Corrigidos pelos resultados visuais: Outline em quad transparente preenchia centro com dourado (trocado por tiras de borda); personagens escuros (luz frontal no menu); arco grosso parecia magico (afinado e afunilado). Imagens/relatorio em Docs/Validation/VisualPolish. Nao sao testes de mouse/teclado fisicos ou monitor real.
- Primeiro runner parou ao escrever relatorio porque Unity limpou a Temp interna no startup; fixture agora cria a pasta. Capturas passaram a ValidationCaptures fora da Temp interna para sobreviver ao encerramento. Nao houve falha de gameplay nos runs finais. Editor principal aberto nao foi comandado; tudo validado em Temp/PolishVerification.

Arquivos: GameInterface.cs, GameDefinition.cs, PlayerMelee.cs, PlayerCombat.cs, Vida.cs; novos MeleeSweepEffect.cs, VisualPolishSetup.cs, VisualPolishChecks.cs (+ metas); GameInterfaceChecks.cs e InterfacePlayChecks.cs; PNG/metadados de branding; Docs/VisualPolish.md, relatorio/capturas e este checkpoint. Backups, fixtures e fontes/presets locais fora dos commits. Sem push/merge.

Retomada: nao refazer CP10-CP12. Aplicar manualmente na arena principal fora de Play: salvar > Polish Interface and Warrior > confirmar caminhos > abrir MainMenu > nova sessao Play. Guia em Docs/VisualPolish.md. Pendente: controle fisico, feel/balanceamento do tanque/giro, pausas/dash/grupos reais, duas partidas humanas de cinco ondas, layout em monitores/resolucoes reais e Profiler. Aparencia capturada foi revista, mas nao declarar esses testes humanos concluidos. Nao usar o runner batch que encerra o Editor na sessao interativa.

## CP13 concluido — selecao e confirmacao segura de buffs (2026-11-22)

Baseline3ebd00e. Causa reproduzida no fluxo: clique da carta passava direto para PlayerBuffs.Escolher, aplicava o efeito e reabilitava combate; faltavam leitura, soltura e confirmacao. Preservadas alteracoes locais do usuario em cenas, Build Settings, presets e WebP original. Restore point/hashes em Temp/restore/BuffConfirmation.

Implementado:
- WaveManager acrescenta OndaConcluida e PreparandoOnda ao fim do enum (indices antigos preservados). Apos ondas1-4 desabilita comandos, mostra Onda concluida por1s, oferece cartas, aguarda confirmacao e faz contagem3s antes da proxima onda. Numero/composicao/spawns e vitoria apos5 preservados. intervaloOndas continua so na espera inicial; nao soma4s apos a nova contagem. Morte encerra tambem os estados novos.
- ReleaseInputGate exige0.75s de leitura e um frame neutro apos soltar inputs antigos; o MouseUp de clique anterior nao escolhe. Inclui mouse,1-3/keypad e teclas de submit/ataque. Gate tambem protege confirmacao e retorno ao combate.
- PlayerBuffs.Escolher agora apenas seleciona, sem alterar atributos/acumulos. Confirmar valida escolha/gates/vida/limites e aplica uma vez. Pode trocar a opcao antes de confirmar; efeitos/calculos/catalogo/limites anteriores intactos. BuffSelectionUI usa o estilo CP12, destaca selecao e cria Confirmar melhoria acima do HUD. Sem foco automatico na primeira carta; confirmacao indisponivel ate escolha e soltura validas.
- Avisos/leitura/contagem usam Time.unscaledTime/DeltaTime. UI funciona com timeScale0; pause manual continua bloqueando escolhas e suspendendo a contagem, sem criar outro dono de timeScale. HUD usa o restante real da contagem e Escape funciona nos novos estados.
- GamePause.BloqueiaCombate aguarda soltura ao voltar; PlayerCombat preserva atualizacao de mira. Movimento nao fica preso a botao do mouse mantido; nenhuma alteracao em PlayerMovement. Combate desabilitado durante todo o intervalo cancela eventos/rajadas pendentes pelo OnDisable existente.

Arquivos: WaveManager.cs, PlayerBuffs.cs, BuffSelectionUI.cs, GamePause.cs, PlayerCombat.cs (guard especifico) e GameInterface.cs (pause/contador); novo ReleaseInputGate.cs (+ meta). Testes BuffChecks.cs/SurvivalChecks.cs atualizados para selecionar+confirmar e os novos estados, GameInterfaceChecks.cs integra novo BuffInputChecks.cs (+ meta). Guia Docs/BuffConfirmation.md, relatorio Docs/Validation/BuffConfirmation-Checks.txt e este checkpoint. Nenhuma cena/prefab/Controller/asset original/Build Settings regravado; hashes iguais ao inicio.

Validacao:
- Compilacao Roslyn/nativa Unity2022.3.62f3 PASS (avisos antigos NavigationStatic/ItemEffect).
- Edit Mode: gate com inputs mantidos por200frames, tempo minimo0.75, soltura no mesmo frame rejeitada, nova entrada e rearmamento PASS.
- Play Mode na copia isolada Temp/PolishVerification: ataques repetidos depois do ultimo inimigo sem pendencia, spam de callbacks antes da liberacao sem selecao/aplicacao, aviso~1s, cartas/troca sem efeito, somente ultima opcao confirmada aplicada uma vez, double-confirm ignorado, countdown>=3s sem spawns/combate com timeScale0, pause manual suspendendo contador, retorno aguardando soltura, morte no aviso e selecao PASS. Quarenta spawns, quatro melhorias e quinta onda/vitoria mantidos.
- Regressao: seis buffs/limites, sobrevivencia/projeteis60/10FPS, menu/classes/eventos reais/derrota/reinicio, especiais, navegacao25agentes e Stamina PASS. Cliques/sinais simulados em fixtures e componentes reais, NAO mouse/teclado fisicos. Nao alegar teste humano concluido. Editor principal nao comandado; log temporario buff-confirmation.log na copia.

Aplicacao: parar Play, aguardar compilacao e iniciar nova sessao. Botao e referencias criados em runtime; nao executar geradores ou regravar cenas. Inspector opcional: WaveManager.avisoOndaConcluida1 / contagemDepoisBuff3 e PlayerBuffs.atrasoInteracao0.75.

Retomada: CP13 integrado; nao refazer CP10-CP13. Pendente apenas repetir fisicamente spam na ultima morte com Mago/Guerreiro, segurar/soltar botoes e1-3, conferir destaque/troca/confirmacao/pause/morte e ausencia de ataque no retorno. Sem push/merge; fixtures/backups e alteracoes locais do usuario fora do commit.

## CP14 — publicacao de cenas e assets configurados (2026-11-22)

Usuario autorizou enviar todo o desenvolvimento para origin/mage e depois integrar na main. Incluidos MainMenu, arena configurada, Build Settings, fonte WebP da logo e assets de producao das pastas GameInterface_20261121_230407/VisualPolish_20261122_000402, com metas. Referencias transitivas das cenas conferidas:147 assets, nenhum GUID ausente. Backups Before/fixtures de testes continuam locais, conforme restricao anterior; nenhum arquivo local foi descartado.

Nao houve alteracao de gameplay nesta preparacao. Compilacao e suites permanecem registradas no CP13; verificacao atual e estatica de referencias, nao nova sessao Play Mode. Integracao com origin/main sera feita em worktree isolada, com merge normal/sem force; conferir igualdade da arvore resultante antes do envio. Resultado do envio deve ser confirmado pelos hashes de origin/mage e origin/main. Proxima sessao: usar codigo/artefatos commitados, sem refazer CP10-CP13; validacoes manuais do CP13 continuam pendentes.

## CP15 - planejamento da Masmorra da Guarnicao (2026-11-22)

Etapa preliminar concluida antes de gerar qualquer cena. AssetDatabase/PrefabUtility/PreviewScene na Unity2022.3.62f3 mediram211 modelos reais em KayKit_Dungeon_Pack_1.1_FREE/Assets/fbx(unity); catalogo CSV/JSON/Markdown em Docs/LevelDesign. Nao ha pacote identificado como Remastered nem ossos/caveiras/livros independentes no catalogo; adaptacao documentada com shelves, escombros e motivo de caveira existente.

DungeonPlan.json e fonte unica de7 salas,15 retangulos de corredores6m,58 props/estruturas e9 portais. DungeonLayout validou658 celulas conectadas e143 candidatos de spawn; DungeonPlan.svg exportado pela Unity antes da construcao. Area70x68m, curvas/bifurcacoes/retornos; DungeonDesign.md define dimensoes, modulos por sala, iluminacao, acabamento, navegacao/spawns locais e seguranca. Compilacao nativa da etapa PASS; geometria de cena ainda nao gerada/testada. Originais preservados; sem push/merge.

Arquivos: novos Assets/Editor/DungeonAssetCatalog.cs, DungeonLayout.cs (+metas), Docs/LevelDesign/{KayKitCatalog.md,csv,json,DungeonPlan.json,svg,DungeonDesign.md}. Proxima etapa: construir copia segura de UnderdogSurvival usando somente esta planta, bake nativo existente, validar rotas/portais/camera/spawns, capturar e revisar visualmente. Testes humanos de combate e desempenho continuam pendentes. Scripts runtime e gerador em andamento nao pertencem a este checkpoint de planejamento.

## CP16 concluido - masmorra modular jogavel e validacao integrada (2026-11-22)

Planejamento CP15 preservado como baseline. Revisoes documentadas no JSON/SVG ANTES de reconstruir: pilares centrais intermediarios de Z1 para Z3 para liberar portal oeste; ritual estendido para Z4..22 (14x18) para conexao6m; estandartes montados e padrao central de grades. Planta final70x68,7 salas,15 retangulos de conexao,666 celulas2m e58 props/estruturas autorados. Sem sorteio. Catalogo211 modelos do pacote real KayKit_Dungeon_Pack_1.1_FREE; nao presumir Remastered.

Cena pronta Assets/Scenes/DungeonGuarnicao.unity, copiada via EditorSceneManager da arena. Fonte/menu/Build Settings/pacotes/versao inalterados, hashes no DungeonBuildReport. Camera original preservada (rotacao/lens/body), Mago/Guerreiro/Animator/referencias/ondas/buffs reutilizados. Conteudo da arena anterior recuperavel e inativo em SourceArena_Disabled. Assets derivados finais: Assets/Generated/DungeonGuarnicao_v1 5/{DungeonStone.mat,DungeonNavigation.asset,DungeonGameDefinition.asset}, com metas. Modelos FBX mantem conexoes PrefabUtility; materiais KayKit originais nao alterados.

Construcao:327 pisos sem sobreposicao,173 segmentos de parede,22 cantos,31 colunas/pilares,7 arcos abertos,2 portas terminais,26 tochas; organizacao Dungeon/Floors,Walls,Corridors,Architecture,Props,Lighting,SpawnPoints,Interactables com salas. Uma directional com sombras, luzes locais sem sombras, poeira sutil no ritual. NavMesh nativo/ArenaNavigation existente:Humanoid0,raio0.45,altura2,degrau0.3,voxel0.1,colliders,obstaculos NotWalkable.141 spawns aprovados. DungeonSpawnDirector seleciona pontos locais conectados e preferencialmente fora da tela, respeitando deteccao/distancia segura/caminho; regras e quantidade das5 ondas intactas. DungeonVisibility oculta somente renderers entre camera/jogador ou muito proximos, restaura ao sair/desativar, sem desligar colliders; usa jogador atual das duas classes. Sem alteracoes nos scripts existentes de gameplay.

Robustez confirmada durante desenvolvimento: criacao de NavMeshPath movida do inicializador MonoBehaviour para metodo no main thread; isolamento da copia em OpenSceneMode.Single para origem nao poluir CapsuleCast/Overlap; testes individuais de portais alem de PathComplete global, para rotas alternativas nao mascararem abertura bloqueada. Falhas dos rascunhos corrigidas e testadas; rascunhos e metas preservados em UserSettings/UnderdogBackups/Drafts, fora de Assets/commits. Substituicao exige confirmacao e backup duravel; batch somente com flag explicita. Gerador nao modifica destino de Jogar nem Build Settings.

Validacoes executadas com Unity2022.3.62f3:
- Compilacao nativa PASS; aviso antigo NavigationStatic em TestArenaGenerator permanece. Pipeline indisponivel/sem pacote: CLI unity run em batch para Editor e executavel nativo para suite Play sem encerramento antecipado.
- Edit Mode PASS: planta/flood fill e caso negativo,571 posicoes caminhaveis com spawns seguros/conectados,141 marcadores,7 passagens diretas NavMesh/capsula,20 paredes por raycast, ocultacao/restauracao inclusive esfera inicialmente encostada na parede com collider preservado. Zero scripts ausentes; cinco ondas e camera comparadas com fonte.
- Play Mode nativo PASS: Mago e Guerreiro via GameFlow real; movimento e dash por inputs simulados contra parede, projetil80m/s com passo0.1s,grupo15 inimigos mistos se movimentando,5 ondas/40 eliminados/4 buffs/vitoria POR CLASSE (80 spawns,8 melhorias,2 vitorias). TimeScale3 e dano de teste para encerrar ondas: nao equivalem a balanceamento ou comandos humanos. Build Settings temporario restaurado e Git sem diff.
- Oito capturas reais de renderizacao exportadas/revisadas, sem salvar as poses usadas para fotografar. Relatorios e inventario completos em Docs/LevelDesign;169 assets transitivos verificados por GUID, nenhum ausente. Nenhum push/merge nesta etapa.

Aplicacao: abrir DungeonGuarnicao e Play/Iniciar. Ferramentas Tools > Underdog > Dungeon:1 catalogo,2 planta,3 gerar,4 verificar. Para testar selecao de classe manual com menu, seguir README (GameDefinition derivado na referencia temporaria do MenuFlow, sem salvar MainMenu). Porta final e arquitetura, sem chave/chefe/teleporte; integracao definitiva de progressao/menu pendente por escopo. Arquivos exatos em Docs/LevelDesign/Files.md.

Proxima sessao: NAO refazer CP15/16. Avaliar fisicamente rotas/camera/mira/dash e ataques das duas classes, especiais/knockback em portas,25 inimigos, iluminacao e Profiler/FPS. Suites automatizadas e capturas nao comprovam esses testes humanos. Confirmar composicao visual no Game antes de integrar a nova fase ao menu/progressao.

## CP17 concluido - interface arquivada bloqueava abertura direta (2026-11-23)

Usuario confirmou abertura direta de DungeonGuarnicao, sem HUD ou botao. Causa exata: DungeonGenerator.ArchiveSource preservava Canvas, mas nao GameInterface. O Canvas so nasce em GameInterface.Start, entao a raiz GameInterface foi colocada sob SourceArena_Disabled (RectTransform2114420460, pai1447103554). Interface inativa nao executava Update/inicio automatico; WaveManager.Awake mantinha movimento/combate desabilitados. Orientacao anterior sobre clicar Iniciar estava incorreta para esta versao, que inicia automaticamente ao entrar em Play.

Aplicados nos scripts: preservar GameInterface no arquivamento, validar sua hierarquia ativa, ferramenta Editor Repair Dungeon Interface com backup/Undo/idempotencia para corrigir somente parent da UI. DungeonChecks valida UI ativa; DungeonPlayChecks remove chamada artificial waves.Iniciar e exige HUD/comandos/estadoJogando naturais antes de qualquer reposicionamento. A chamada artificial anterior mascarava a falha. Gameplay e menu principal nao alterados.

Validacao CONCLUIDA em copia isolada Temp/ControlVerification (Editor principal nao comandado): compilacao nativa PASS; baseline negativo FAIL esperado por interface arquivada; RepairInterfaceBatch PASS; segunda execucao nao alterou hash; DungeonChecks.Run PASS (UI ativa,571 posicoes,141 spawns,portais/colisoes/ocultacao); DungeonPlayChecks.Run PASS sem Iniciar artificial, HUD/comandos ativos, movimento/dash/projetil/grupo15 e5 ondas/40 eliminados/4 melhorias/vitoria por classe (80 spawns,8 melhorias,2 vitorias). Relogio acelerado e entradas/dano simulados; nao equivale a teste fisico ou balanceamento.

Usuario executou Repair Dungeon Interface no Editor principal e confirmou funcionamento. Cena salva por ele preservada, sem copiar a cena da verificacao sobre ela. Auditoria do reparo antes de novas edicoes do mapa: hierarquia da UI,26 componentes URP de metadata adicionados pelo salvamento e posicoes de seguimento atualizadas pelas cameras; angulo/lente/Body/mapa preservados. SourceArena_Disabled continua inativo. MainMenu, arena original, versao, pacotes, prefabs/Animator e Build Settings principais sem alteracao. CP17 inclui somente tres hunks da UI na cena; alteracoes manuais posteriores do usuario no level design e metadata ficam intactas no working tree para analise de colisao/NavMesh seguinte, sem misturar com este checkpoint.

Arquivos: DungeonGenerator.cs, DungeonGuarnicao.unity, DungeonChecks.cs, DungeonPlayChecks.cs, README.md, DungeonPlayChecks.md, novo DungeonStartChecks.md e este documento. Backups locais em UserSettings/UnderdogBackups fora do commit. Sem push/merge. Nao regenerar o mapa para aplicar esta correcao: abertura direta deve iniciar automaticamente e mostrar HUD. Para uma copia antiga, ferramenta Repair Dungeon Interface, com cena salva e fora de Play.

Retomada: CP17 integrado; nao refazer CP15-17. Avisos preexistentes de Animator sobre LocomotionRate ausente nos Controllers Warrior/Rogue/Mage foram observados na suite isolada e ficaram para revisao especifica de animacoes. Nao alterar esses assets por causa deste bug de UI. Relatorio detalhado Docs/LevelDesign/DungeonStartChecks.md; testes humanos adicionais de combate/desempenho do CP16 continuam pendentes, mas usuario confirmou reparo dos controles.

## CP18 - manutencao de colisao/NavMesh manual preparada e testada (2026-11-23)

Usuario afastou paredes e acrescentou pisos, relatou bloqueio de jogador E inimigos e continuou editando. Cena manual preservada integralmente no working tree; nao regenerar a planta CP16 e nao copiar snapshots sobre suas edicoes. Diagnostico via Unity/AssetDatabase na copia salva:10 caixas com visual deslocado (salao:Zvisual16.44,caixa10.50),27 FBXs de piso sem collider proprio e4 caixas orfas. Piso podia herdar collider de ancestral que nao cobria a nova posicao. NavMesh era anterior as edicoes. CharacterController do jogador nao usaNavMesh no andar normal: era necessario corrigir ambos.

Novo DungeonCollisionRepair.cs (+meta): Tools > Underdog > Dungeon > Sync Colliders and Rebuild Navigation. Exige cena atual salva/foraPlay, backup duravel, Undo, caixas ajustadas a um modelo de cada vez, suporte a novos pisos e desativacao de orfaos, sem reposicionar/apagar modelos. Novo NavMeshData em pasta unica, sem sobrescrever o anterior; referencias de ocultacao preservadas/estendidas para novas paredes. Reutilizado DungeonGenerator.BakeNavigation(root,folder) com bounds reais atuais em vez de volume fixo. Nenhuma alteracao de ondas/IA/player/combate/camera.

Novo DungeonCollisionChecks.cs (+meta), exclusivo batch/copia isolada:PASS nativo2022.3.62f3,10 caixas/27 pisos/4 orfaos,poses dos renderers iguais,antiga parede livre/nova solida,CharacterController real atravessa linha antiga e Move8m nao atravessa nova parede,piso sustenta fisica,NavMesh novo chega da entrada a area acrescentada,segunda execucao nao duplica colliders. Compilacao passou; nao houve teste humano nem nova partida completa neste snapshot de edicao. Relatorios Docs/LevelDesign/ManualCollisionRepair.md e ManualCollisionChecks.md.

Aplicacao na ultima versao do usuario PENDENTE: salvar suas novas edicoes e executar comando no Editor aberto. Por seguranca, nenhuma cena ou dadoNav da copia foi aplicado automaticamente sobre a cena enquanto ele edita. Commit CP18 inclui so ferramenta/testes/docs; edicoes manuais do mapa permanecem separadas e intactas. Proxima sessao: nao refazer CP17/18, confirmar resultado do comando no mapa atual, percorrer trechos ampliados com jogador/inimigos,checar frestas/rotacoes e somente entao checkpointar o layout manual/NavMesh correspondente. Script foi validado para modulos KayKit horizontais/trasladados; modelos descompactados,rotacao livre e rampas requerem revisao especifica. Sem push/merge.

## CP19 - objetos removidos e colliders orfaos de decoracao (2026-11-23)

Usuario pediu verificacao adicional dos objetos retirados do caminho. Comparacao da cena salva e inspecao via Unity na copia:6 BoxColliders ativos sem MeshRenderer em Architecture (2 pillar_decorated R4,2 R8,1 pillar R7,1 column Corridors). Modelos foram apagados mas caixas dos pais permaneceram. CP18 tratava so Walls/Floors/Corridors, por isso nao limpava esses seis. O NavMesh antigo tambem mantinha suas areas bloqueadas.

DungeonCollisionRepair agora inclui Props/Architecture APENAS na limpeza de orfaos conhecidos do catalogo real. Exige ausencia de MeshRenderer inclusive inativos e nome de modulo catalogado; volume customizado preservado. Props com modelos nao sao recalculados/movidos nesta extensao. Mesmo comando Sync Colliders and Rebuild Navigation, backup/Undo/novoNavMesh permanecem. Nenhuma restauracao dos objetos retirados ou regeneracao do mapa.

Novo DungeonRemovedPropsChecks.cs (+meta), batch na copia da cena salva mais recente, com assets locais de DungeonManualNavigation copiados para resolver suas referencias:PASS nativoUnity2022.3.62f3,6 orfaos reais desativados,fixture de pilar removido livre,volume customizado conservado,modelos restantes na mesma posicao,NavMesh reconstruido. Compilacao passou. Relatorio Docs/LevelDesign/RemovedPropsChecks.md; guia ManualCollisionRepair.md atualizado. Nao e teste humano do mapa atual.

Aplicacao no Editor do usuario PENDENTE: sair de Play,salvar ultimas edicoes e repetir Tools > Underdog > Dungeon > Sync Colliders and Rebuild Navigation com a ferramenta atualizada. Cena e NavMesh locais do usuario preservados, nao copiados da verificacao nem incluidos no commit da ferramenta. Proxima sessao: confirmar travessia das posicoes dos pilares removidos e perseguicao dos inimigos apos esse comando; nao refazer CP17-19. Sem push/merge.

## CP20 - collider deslocado do bau da R8 (2026-11-23)

Usuario relatou outro bloqueio na R8, perto da saida/laterais. Inspecao nativa da ultima cena salva:4 pilares restantes e paredes alinhados; bau chest_gold na lateral direita com visualZ33.42 e colliderZ28. Causa diferente de orfao:CP19 preservava caixas de Props com modelo existente, mesmo deslocado. Porta final fechada tem colisao intencional; nao implementar passagem como correcao de fantasma.

DungeonCollisionRepair agora sincroniza caixas de Props/Architecture somente quando centro visual agregado difere mais de0.1m da caixa. Props alinhados mantidos; sem mover modelos ou apagar objetos. Mesmo comando de sincronizacao/rebake,backup/Undo e preservacao das edicoes. Novo DungeonR8Checks.cs (+meta) considera corpo+tampa do bau. PASS nativo2022.3.62f3 em copia:reproduz distancia>4m,caixa passa a coincidir com visual,lugar antigo livre dessa caixa,novo lugar solido,pose/rotacao/escala iguais,NavMesh reconstruido. Relatorio Docs/LevelDesign/R8Checks.md; compilacao passou, nao teste humano.

Aplicacao na cena atual PENDENTE pelo usuario:salvar,sairPlay,repetir Sync Colliders and Rebuild Navigation. Edicoes do mapa preservadas fora do checkpoint; nenhuma cena da copia sobrescreveu a principal. Sem push/merge. Retomada:nao refazer CP17-20; confirmar area do antigo bau e distinguir esse caso de barreira intencional da porta final.

## CP21 — ocultação gradual e decisões de progressão (2026-11-23)

Usuário confirmou satisfação com mapa reparado. Próxima sequência APROVADA: UnderdogSurvival tutorial → DungeonGuarnicao manual atual → novo mapa aberto. Não regenerar a dungeon manual. Iniciado Docs/GDD_Notes.md com estados implementado/em andamento/planejado/descartado, identidade, mecânicas, dimensões e fontes das plantas; não é GDD final.

DungeonVisibility mantém spherecast/overlap existentes e agora interpola opacidade por 0,3s com tempo não escalonado, inclusive ao reaparecer/inverter. Cópias transparentes URP dos materiais somente para renderers ocultados; originais intactos/restaurados, colisão/NavMesh mantidos. OnDisable restaura materiais/visibilidade e libera cópias temporárias. Nenhuma cena alterada neste checkpoint. DungeonChecks adaptado para aguardar duração visual antes de exigir forceRenderingOff.

Validação: compilação nativa Unity2022.3.62f3 PASS em Temp/ControlVerification, DungeonFadeChecks.Run PASS (alpha intermediário, reversão, material original, collider preservado, restauração). Verificação Edit Mode com métodos reais; não é captura/renderização nem teste humano. Conferir fade/sombras/sorting em Game e Player compilado; transparência parcial pode ter sobreposição visual entre módulos.

Próximo: concluir planta determinística do Pátio das Ruínas, integrar chave/porta e persistência da partida, tutorial e gerador seguro, testes reais de progressão em cópia. Pendentes ações no Editor principal e avaliação visual. Cena manual/arquivos locais existentes preservados fora do commit; sem push/merge.

## CP22 — planta do mapa aberto concluída ANTES da cena (2026-11-23)

CourtyardPlan.json/SVG e CourtyardDesign.md: Pátio das Ruínas, 60×52m de envelope de piso, centro32×28m, seis setores abertos, conexões20–28m e retorno lateral8m, 17 props/estruturas com coordenadas explícitas, entrada/player e candidatos de spawn. Sem corredores estreitos/tetos ou props no centro. Referência obrigatória para geração; nenhuma alteração da dungeon manual. Modelos reais/caminhos/bounds em CourtyardAssets.md, resolvidos por GUID no AssetDatabase.

CourtyardLayout.Export PASS nativoUnity2022.3.62f3 na cópia:580 células conectadas por BFS,18 modelos reais confirmados e SVG/catálogo exportados antes da montagem. Compilação dos scripts em desenvolvimento também passou; não considerar sistemas de progressão concluídos só por compilar. Metas de beleza, movimentação/NavMesh físico, fade renderizado e combate continuam pendentes. Dimensões medem piso: paredes externas acrescentam espessura.

Arquivos deste checkpoint: CourtyardLayout.cs/meta, CourtyardPlan.json/svg, CourtyardAssets.md, CourtyardDesign.md, este documento. Próximo checkpoint: montar conforme essa planta reutilizando DungeonGenerator, validar bake/passagens, concluir saída/chave/tutorial/transporte de buffs/vida e preparar os mapas existentes por ferramenta com backup. Sem push/merge.

## CP23 — edição manual aprovada da DungeonGuarnicao preservada (2026-11-23)

Usuário confirmou que o resultado ficou ótimo após sincronizações de paredes/props removidos/baú R8 e passou ao próximo mapa. Este checkpoint registra SUA cena salva atual e somente o NavMesh manual efetivamente referenciado (DungeonManualNavigation 2/DungeonNavigation.asset, GUID64420fbf7402b8c41a00f303e87c52aa) com metas. Versões manuais antigas e backups continuam locais, sem inclusão indiscriminada. Nenhum modelo movido por código, nenhuma regeneração da dungeon.

Validação nativa da ferramenta seguinte, na cópia, confirmou que adicionar progressão preserva todas as matrizes dos MeshRenderers existentes, rotação/lente da câmera e caminho do NavMesh manual. MainMenu permaneceu byte a byte; SampleScene não existe atualmente e não foi criada. Verificações de colisão CP18–20 e retorno positivo do usuário são evidências anteriores; este checkpoint não promete uma nova partida humana.

Próximo: finalizar testes Play Mode das três fases e registrar ferramentas/scripts/cena nova no CP24. Não refazer a edição manual pelo JSON inicial. Sem push/merge.

## CP24 — tutorial, progressão e mapa aberto integrados/validados na cópia (2026-11-23)

Implementado: LevelExit com dicas contextuais no tutorial, chave KayKit dourada/flutuante ao concluir a quinta onda, coleta por proximidade e E na porta. WaveManager ganha estado Explorando após encontros intermediários, preserva comandos/pausa/ondas/buffs; vitória somente no mapa final. GameFlow transporta classe, vida atual/máxima e acúmulos de buffs para próxima cena, reconstruídos sobre base limpa em PlayerBuffs. Vida.RestaurarVida evita dano/cura/eventos artificiais no carregamento. Reinício limpa partida mantendo classe e volta à origem da partida (tutorial pelo menu; cena inicial em abertura direta de depuração). Cooldowns e fôlego recomeçam na nova cena, sem cura de vida na passagem.

Pátio das Ruínas gerado conforme planta CP22, salvo Assets/Scenes/PatioRuinas.unity. Reutilizado DungeonGenerator por BuildPlanned (destino/planta/relatório parametrizados, mesma montagem/bake/validação), sem duplicar construtor de mapas. 580 células/2320m² de piso, envelope60×52m, centro32×28m, seis setores abertos,259 módulos de piso,59 segmentos/9 cantos,17 props/estruturas,1 arco,12 tochas,115 spawns,83 módulos de ocultação. Catálogo detalhado complementado com quatro variações de piso usadas pelo construtor comum:22 módulos reais documentados. Material/NavMesh/GameDefinition derivados em Assets/Generated/PatioRuinas_v1 1. Primeira geração detectou falso bloqueio de portal pelo próprio Mage no teste físico; validação agora exclui PlayerHp, sem excluir paredes/props. Nenhum objeto movido aleatoriamente para passar no teste.

Nova ferramenta Tools > Underdog > Progression:1 exporta planta,2 gera/reconstrói APENAS pátio (confirmação/backup se existe),3 Prepare Tutorial and Map Progression (confirmação/backup das cenas existentes e Build Settings, exige cena única salva/foraPlay),4 verifica mapas preparados. Preparação acrescenta porta na borda norte de UnderdogSurvival e novo NavMesh do tutorial; reaproveita porta final R8 existente da dungeon, sem alterar seu NavMesh/modelos/posições. MainMenu já aponta para UnderdogSurvival, portanto não precisa ser salvo/modificado. Nenhuma mudança de versão, câmera aprovada, prefabs, assets KayKit, IA, poderes ou composição das ondas.

Validação NATIVA Unity2022.3.62f3 em Temp/ControlVerification:
- Compilação PASS; advertência antiga NavigationStatic obsoleto permanece. Nenhuma afirmação de teste humano/Player compilado.
- PrepareAndCheck PASS: poses dos MeshRenderers/câmera/lente/NavMesh manual conservados; MainMenu byte a byte inalterado; SampleScene não existe e não foi criada. Duas execuções idempotentes, sem duplicações/salvamento extra de cenas.
- MapProgressionChecks.Run PASS: três interfaces/cenas/builds/referências,40 inimigos/cinco ondas por encontro,saídas corretas,6 setores conectados,554 posições navegáveis com spawns locais no pátio. DungeonFadeChecks PASS novamente.
- MapProgressionPlayChecks.Run PASS (processo UnityExit0): Mago e Guerreiro pelo menu, três mapas/cinco ondas cada,240 eliminações,24 escolhas/confirmacões,coleta/porta,bloqueio sem chave e durante pausa,persistência de HP/maxHP/buffs/dano/velocidade/cooldown/resistência,duas vitórias somente no último mapa,reinício no tutorial com classe mantida/vida cheia/zero buffs e retorno ao menu limpo. Frames/SceneManager reais, timeScale3 e mortes/movimento/escolhas conduzidos pela fixture; não são input físico nem balanceamento.
- Quatro capturas renderizadas do pátio inspecionadas (overview/entrada/centro/ruínas), sem salvar câmera. Não equivalem a partida humana ou medição FPS. Planta documental da dungeon MANUAL exportada por colliders atuais:70×68m,346 pisos,141 spawns, sem reconstituir JSON inicial.
- Auditoria estática na raiz:85 GUIDs externos da cena/assets novos resolvidos em Assets/PackageCache; SVGs novos parseados com XML; diff dos scripts/docs sem whitespace inválido. Cenas Unity geradas mantêm formatação normal da Unity. Build Settings/MainMenu/UnderdogSurvival da raiz e ProjectVersion não foram modificados nesta entrega.

APLICAÇÃO NO EDITOR PRINCIPAL PENDENTE pelo usuário: salvar cena única/sairPlay e executar Progression/3 - Prepare Tutorial and Map Progression, aceitando confirmação específica. Nova PatioRuinas já está no projeto; não copiar as cenas preparadas da verificação sobre as cenas abertas/manuais. Ferramenta cria Assets/Generated/MapProgression e atualiza Build Settings na aplicação. Guia completo Docs/LevelDesign/MapProgression.md; lista exata MapProgressionFiles.md; notas para GDD em Docs/GDD_Notes.md (sem GDD final). Backups em UserSettings/UnderdogBackups, não commitados. Relatórios ProgressionChecks.md/ProgressionPlayChecks.md e planta/capturas incluídos.

Próxima sessão: NÃO refazer CP15–24. Confirmar aplicação da ferramenta no Editor principal; testar manualmente controles/dicas/textos do tutorial,cinco ondas/chave/E,percurso físico até porta R8,segunda passagem e vitória no pátio com ambas classes. Validar fade nos dois sentidos/pausa/múltiplos blocos/shadows e Player compilado (stripping/ordenação de transparência),dash/knockback/projéteis nas bordas,grupos15–25,legibilidade/FPS/Profiler. Melhorias visuais futuras específicas devem partir das capturas/planta atuais. Sem push/merge.

## CP25 — ondas por mapa e movimento após confirmação (2026-11-24)

Mudança de design AUTORIZADA substitui a mesma composição nos três mapas: tutorial1 onda/4 Warrior; Dungeon5 ondas com totais5,6,8,11,13 (43 inimigos); Pátio5 ondas10,13,16,18,21 (78). Perfis configuráveis no WaveManager, sem alterar IA/HP/ataques especiais. Personalizado mantém configuração legada para fixtures/cenas externas. Tutorial oferece uma melhoria ao terminar sua única onda e então libera chave/saída, sem countdown para onda inexistente. Total de escolhas numa partida passa a9 (1+4+4).

ConfirmarBuff agora habilita movimento/combate imediatamente; ReleaseInputGate continua bloqueando o clique antigo até soltar. Countdown3s adia apenas spawns e usa relógio não escalonado, suspenso na pausa manual. Ao terminar, não bloqueia o jogador novamente. Aviso de countdown menor no topo, preservando estilo existente e sem overlay clicável no centro.

GameplayBalanceSetup: Tools > Underdog > Gameplay > Prepare Waves and Combat Upgrades. Confirmação/backup, só cenas salvas/Unity2022.3.62f3/foraPlay; migração de ondas uma vez, preserva customizações futuras. NÃO reconstruir mapas. Aplicação no Editor principal pendente; cenas/Build Settings/MapProgression do usuário encontrados modificados desde CP24 foram preservados, não incluídos indiscriminadamente no commit de scripts.

Validação na cópia isolada: compilação PASS, GameplayChecks.PrepareAndCheck PASS (1/5/5,125 inimigos por partida,554 posições com spawn local,câmeras/modelos/menu conservados,idempotência). Primeira tentativa da cópia detectou GUID antigo de LevelExit no ambiente de testes; sincronizados .cs.meta REAIS da raiz para a cópia, sem alterar metas da raiz. Nova execução PASS. GameplayChecks.RunBuffs/Play Mode real PASS: seis efeitos existentes/limites,40 spawns da fixture personalizada,spam/leitura/soltura/seleção/confirmação,countdown com componentes habilitados,pausa do relógio e morte durante escolha/aviso. TimeScale/inputs da fixture não são teste humano. MapProgressionPlayChecks adaptado para futura suíte1+5+5; percurso completo novo ainda pendente nesta fase.

Arquivos: WaveManager.cs,LevelExit.cs,BuffSelectionUI.cs,BuffChecks.cs,MapProgressionChecks.cs,MapProgressionPlayChecks.cs,novos GameplayBalanceSetup.cs e GameplayChecks.cs com metas,este documento e GDD_Notes. Próximo CP26: corações aleatórios20HP,tiro primário mais legível e buff exclusivo do Mago com dois normais/um explosivo; integrar ferramenta/prefabs e validar percurso completo. Sem push/merge.
