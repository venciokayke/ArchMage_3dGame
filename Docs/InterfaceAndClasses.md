# Interface, menu e classes — Unity 2022.3.62f3

## Aplicação

1. Fora do Play Mode, abra e salve a arena atual `UnderdogSurvival`. Salve alterações pendentes de assets.
2. Execute **Tools > Underdog > Prepare Game Interface and Classes**. A confirmação informa a arena e `Assets/Scenes/MainMenu.unity`; autoriza também substituir um MainMenu anterior e atualizar Build Settings.
3. O comando cria uma pasta única `Assets/Generated/GameInterface_<data>`: backups da arena/menu/Build Settings, GameDefinition, snapshots dos dois jogadores, Controller/máscara/clips do Guerreiro, materiais, efeito de impacto e Controllers de preview. Não regrava prefabs existentes nem assets KayKit.
4. Abra `MainMenu` e inicie Play. Clique Jogar, escolha Mago/Guerreiro e confirme. A cena da arena vem de GameDefinition; não há caminho de gameplay fixado no runtime.

O preparo preserva os objetos da arena, NavMesh, câmera e composição das cinco ondas. Desabilita a apresentação antiga de SurvivalHUD, preservando seus componentes/objetos, e adiciona GameFlow/GameInterface. Em erro de preparação, restaura arena/menu existentes pelos backups, mantém os GUIDs originais e repõe Build Settings. Não inclui pastas temporárias ou backups nos commits.

Reexecutar o menu cria outro backup e reutiliza os componentes da arena, sem criar outro WaveManager. O MainMenu é reconstruído somente após a confirmação. Os assets gerados anteriores permanecem disponíveis para recuperação. Para voltar manualmente, pare Play, restaure o conteúdo dos arquivos de backup sobre os originais mantendo os `.meta` originais e restaure Build Settings pelo JSON de backup. Não substitua GUIDs pelos dos backups.

As verificações automatizadas usam `ValidationArena/ValidationMenu` em pastas geradas separadas; elas **não aplicam a configuração na arena original**. Não use essas cenas de validação como entrega. A aplicação na cena principal continua sendo pelo comando acima.

## Sistemas e parâmetros

**GameDefinition**: referências de Mago/Guerreiro, cena da arena, cena do menu e créditos configuráveis. O runtime mantém somente a escolha da classe em estado estático; não usa DontDestroyOnLoad ou cópias persistentes de jogadores/gerenciadores. Reiniciar mantém a classe e recarrega a cena; voltar ao menu limpa a seleção. GameFlow substitui o jogador antes de WaveManager.Awake e atualiza Follow/LookAt das câmeras existentes, sem alterar ângulo, lente ou Body/Aim.

**PlayerCombat + PlayerMelee**: o Mago conserva o caminho de magia atual. PlayerMelee acrescenta detecção física ao mesmo ciclo de aceitação/cooldown/Animation Event/cancelamento. Os sistemas existentes continuam consultando PlayerCombat para atributos, sem segundo sistema de vida/status. LancarMagia permanece o único evento de execução. Nenhum golpe se executa imediatamente ao clicar.

| Guerreiro | Padrões |
| --- | --- |
| Vida / resistência | 150 HP / 10% de redução de dano |
| Movimento / Stamina | Cópia da configuração atual do Mago; WASD, Control, Shift preservados |
| Primário | 30 de dano; cooldown 0,4 s; combo de três golpes; cone 110°; alcance 2,4 |
| Circular (RMB) | 45 de dano; cooldown 4 s; raio 2,8; empurrão 7 |
| Pesado (Q) | 80 de dano; cooldown 6 s; alcance 3,5; cone 90°; empurrão 14 |
| Combo | Reset após 1,1 s sem ataques aceitos |

Dano/cooldown/empurrão ficam nos campos existentes de PlayerCombat; cone, alcance, estados do combo, reset, rastro e impacto ficam em PlayerMelee. Vida máxima fica em PlayerHp/Vida; resistência em Vida. A deduplicação é por Vida, inclui múltiplos alvos e respeita paredes. A navegação/knockback existente é reutilizada. Ataques permanecem na camada superior; movimentação direcional, corrida, esquiva, Hit e Death vêm do Controller atual copiado.

**Buffs**: valores, tipos serializados e limites anteriores permanecem. Para o Guerreiro, a apresentação passa a Poder de Ataque, Recarga Rápida e Golpe Circular Aprimorado; não muda enum nem dados antigos. Os atributos são recalculados sobre as mesmas bases capturadas uma vez. Não há atributos compartilhados entre partidas/classes.

**GamePause**: Escape pausa durante combate ou escolha de buff. Usa tempo escalado para congelar animações, navegação, efeitos, cooldowns e ondas, além de bloquear updates/eventos de combate. A escolha de buff continua sendo um estado próprio do WaveManager. Retomar preserva pendências e bloqueia entrada no frame do clique/retorno. Reiniciar/trocar cena restauram timeScale=1.

**GameInterface**: uGUI com CanvasScaler 1280×720, ScaleWithScreenSize e anchors proporcionais. HUD apresenta HP, Stamina, três habilidades/teclas/cooldowns, ícones por classe, onda, restantes e buffs acumulados. Resultado mostra onda, eliminações e duração escalada, com reiniciar/menu. BuffSelectionUI preserva sua lógica e recebe cartas escuras/douradas, ícones, acúmulos e entrada/hover discretos. Assets de ícones são gerados em memória, sem dependência externa.

**Configurações**: volume geral real por AudioListener, janela/tela cheia, resoluções disponibilizadas por Screen.resolutions e níveis de QualitySettings. Preferências persistem em PlayerPrefs; resolução/qualidade reaplicadas no fluxo de entrada. Não há música/AudioSources configurados nos scripts/cenas inspecionados: não foram criados sliders independentes sem fonte sonora. A separação música/SFX requer adicionar fontes/roteamento de áudio e continua pendente; nenhum som externo foi adicionado.

## Assets reais

- Modelo `Knight` do KayKit Adventurers e `sword_1handed` da variante `fbx(unity)`, presa ao handslot direito descoberto na hierarquia. Mago e esqueleto/inimigos anteriores preservados.
- Combo: `Melee_1H_Attack_Chop`, `Melee_1H_Attack_Slice_Diagonal`, `Melee_1H_Attack_Slice_Horizontal`.
- Circular: `Melee_1H_Attack_Slice_Horizontal`. Pesado: `Melee_1H_Attack_Jump_Chop`, com preparo mais lento.
- Locomoção/Hit/Death/dash: clips já referenciados pelo Controller do jogador, copiado sem editar os originais. Máscara do Guerreiro é criada da hierarquia spine real.
- Rastro de espada com TrailRenderer/URP Unlit; impactos, circular e pesado usam cópia dourada do efeito existente. Preparação do pesado usa essa cópia; feedback Hit/Death existente preservado.
- Menu: piso, paredes e tochas encontrados via AssetDatabase, modelos dos dois jogadores em Idle, iluminação azul/dourada, partículas leves e MenuCameraMotion. Limites de posição/rotação e suavidade da câmera do menu são configuráveis. Não controla a câmera de gameplay.

## Verificação

- CP10: compilação e Native Unity Edit Mode `PlayerMeleeChecks.Run` aprovados (cone, área, deduplicação, paredes, morte, pausa).
- `GameInterfaceChecks.Run`: gera cópia de arena/menu e verifica preservação de câmera/ondas/referências, atributos do Knight, espada/rastro, eventos únicos e núcleo melee. Restaura Build Settings em finally; deixa os assets de validação fora dos commits.
- `InterfacePlayChecks.Run`: runner batch de Editor, entra em Play, aciona botões reais via UnityEvent, valida seleção do Guerreiro, um jogador, dano dos três ataques por eventos reais, pausa, reinício limpo, seleção do Mago, derrota e retorno ao menu. Depois executa verificações de regressão existentes. **Esse runner encerra o processo Editor e deve ser usado somente em uma instância batch dedicada, nunca na sessão interativa do usuário.**
- Nenhuma compilação ou execução headless comprova acabamento visual, teclado/mouse físicos, leitura dos efeitos, ergonomia ou balanceamento.

## Roteiro manual

1. Aplicar o gerador na arena principal e abrir MainMenu. Conferir modelos, espada, Idle, tochas, materiais, iluminação e parallax com mouse parado e em movimento.
2. Testar menu/seleção/voltar/créditos e confirmar as duas classes; verificar Follow/enquadramento idênticos na arena.
3. Testar WASD/mira/Control/Stamina/Shift, ataques em movimento, três golpes do combo, reset após espera, circular e pesado. Observar se a máscara separa corretamente tronco/pernas e ajustar arma/rastro no Inspector se necessário.
4. Conferir Hit/Death sem ataques tardios, multialvo, paredes/obstáculos e empurrões. Completar as cinco ondas com ambas as classes e selecionar quatro buffs; conferir acúmulos e limites.
5. Pausar no ataque, dash, cooldown, intervalo e escolha de buff; retomar sem salto de tempo ou magia causada pelo clique no menu. Testar configurações durante pausa e no menu.
6. Morrer/vencer, reiniciar com mesma classe, voltar ao menu e trocar de classe. Conferir vida, resistência, dano, buffs, cooldowns e eliminações restaurados.
7. Conferir 1280×720 e 1920×1080, fullscreen/janela/qualidade, persistência de PlayerPrefs após fechar e abrir o jogo e Profiler com grupos. A aparência final exige avaliação em uma janela Game com renderização.

## Arquivos

- Novos runtime: PlayerMelee, GamePause, GameDefinition, GameFlow, GameInterface, MenuCameraMotion, GameIcons, UICardMotion e seus `.meta`.
- Alterados: PlayerCombat, PlayerMovement (bloqueio de pausa), EnemyAI/Projectile (pausa), WaveManager (pausa/eliminações), PlayerBuffs (apresentação por classe), BuffSelectionUI (cartas/pausa).
- Editor/verificação: GameInterfaceSetup, PlayerMeleeChecks, GameInterfaceChecks, InterfacePlayChecks e `.meta`.
- Documentação: DESENVOLVIMENTO.md, este guia e resumos em Docs/Validation. Backups/assets temporários não entram nos commits.

Não foram criados mapas novos, corredores, transições de fase, chaves ou portas. Não houve push ou merge.
