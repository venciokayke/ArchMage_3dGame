# Ritmo das fases, corações e Cadência Explosiva — CP25/26

Atualização CP41:prefabs do jogo centralizados em `Assets/Prefabs`;Controllers/materiais/dados continuam em Generated. Caminhos antigos abreviados e relatórios históricos devem ser consultados com o [catálogo atual](Prefabs/README.md).


Atualização solicitada em24/11/2026. Substitui a regra CP24 de cinco ondas iguais nos três mapas. Não reconstrói mapas, não altera câmera, IA ou ataques especiais dos inimigos.

## Aplicar no Editor

Unity2022.3.62f3, fora de Play, uma única cena aberta e salva. Aguarde a compilação e execute:

**Tools → Underdog → Gameplay → Prepare Waves and Combat Upgrades**

Confirme o backup. A ferramenta configura as três cenas existentes, aponta os prefabs derivados e acrescenta a definição do buff ao catálogo visível no Inspector. Backups em UserSettings/UnderdogBackups/Gameplay_*, sem inclusão nos commits. Se as passagens ainda não estiverem preparadas, execute antes Progression/3 - Prepare Tutorial and Map Progression.

As novas ondas são aplicadas uma vez (`versaoOndas=1`), preservando balanceamentos posteriores. Prefabs/materiais gerados são reutilizados, sem recriar a cada execução. A ferramenta conecta o coração e os dois projéteis gerados; referências desses recursos são reconectadas se você executar o comando após substituí-las manualmente. Demais valores personalizados são preservados. Não é necessário gerar/reconstruir mapas.

Se reconstruir o Pátio no futuro, o gerador atribui explicitamente o perfil Pátio5/78, mesmo copiando o tutorial de uma onda. A geração antiga da dungeon também recebe o perfil específico, mas não deve ser usada para aplicar esta revisão sobre sua dungeon editada manualmente.

## Ondas atuais

| Mapa | Onda | Warrior / Rogue / Mage | Total |
|---|---|---|---|
| Tutorial | 1 | 4 / 0 / 0 | 4 |
| DungeonGuarnicao | 1 | 4 / 1 / 0 | 5 |
| DungeonGuarnicao | 2 | 4 / 2 / 0 | 6 |
| DungeonGuarnicao | 3 | 4 / 2 / 2 | 8 |
| DungeonGuarnicao | 4 | 5 / 3 / 3 | 11 |
| DungeonGuarnicao | 5 | 6 / 4 / 3 | 13 |
| PatioRuinas | 1 | 5 / 3 / 2 | 10 |
| PatioRuinas | 2 | 6 / 4 / 3 | 13 |
| PatioRuinas | 3 | 7 / 5 / 4 | 16 |
| PatioRuinas | 4 | 8 / 6 / 4 | 18 |
| PatioRuinas | 5 | 9 / 7 / 5 | 21 |

Total125 inimigos por partida,1+5+5 ondas. O tutorial oferece uma melhoria após a única onda e então libera chave/porta, sem contagem para onda inexistente. Dungeon e Pátio mantêm quatro escolhas intermediárias cada; total9 escolhas. Vitória ao concluir o Pátio.

Ao confirmar uma melhoria, o jogador retoma movimento, mira, dash e combate. Os três segundos adiam apenas os spawns. A proteção de soltura continua impedindo que o clique antigo da interface vire um ataque. Pausa manual suspende relógio e gameplay. Não há novo bloqueio ao terminar a contagem. Aviso reduzido no topo, preservando o estilo da interface.

## Corações

- Inimigos das ondas têm20% de chance de soltar um coração ao morrer. Chance no WaveManager; não se repete para o mesmo evento normal de morte do sistema Vida.
- Cura20 HP ao aproximar-se a1,25m, sem ultrapassar máximo; não consome com vida cheia e não revive morto.
- Posição amostrada no NavMesh; visual flutua e acompanha a câmera. Sem collider/Rigidbody para não atrapalhar movimento, projéteis ou navegação.
- Paredes impedem coleta. Pausa manual e seleção de buff suspendem coleta/expiração. Tempo de vida45s de gameplay ativo.
- Cura, alcance e duração configuráveis em Assets/Prefabs/Pickups/HealthHeart.prefab. Chance configurável por mapa em WaveManager.chanceCoracao. Corações não recolhidos ficam na cena anterior; não persistem entre mapas.
- Malha de coração própria, pequena e low poly, porque o catálogo KayKit importado não contém coração. Não utiliza recurso externo nem modifica modelos KayKit.

## Mago

- Primário normal preserva dano25/cooldown0,5s e Animation Event. Raio de colisão inicial0,3m, ante0,15m. Prefab visual derivado com núcleo/rastro maiores e azul mais legível. Raio mínimo no PlayerCombat e dados do projétil no prefab.
- **Cadência Explosiva**, melhoria exclusiva do Mago, desbloqueável uma vez: normal → normal → explosivo, repetindo. O terceiro causa1,8× dano primário (45 antes de outros buffs), colisão0,45m e explosão de raio2,4m. Dano primário aumentado por Poder Arcano também aumenta esse tiro.
- O tiro explosivo tem cor âmbar e impacto em área derivados dos efeitos existentes. HUD indica “Explosivo pronto” antes do terceiro tiro.
- Apenas emissões reais pelo evento contam; cliques rejeitados, eventos duplicados e ataques cancelados não avançam o ciclo. Não modifica explosão de RMB, rajada Q ou ataques do Guerreiro.
- Dano direto e área compartilham deduplicação: cada alvo sofre dano uma vez por projétil, mesmo com vários colliders. Aliados/conjurador ignorados. Paredes bloqueiam dano em área. Projétil já sobreposto a sólido é consumido sem espalhar dano de dentro dele.
- Colisões usam o SphereCast contínuo existente, preservando detecção em deslocamentos grandes entre frames.
- Buff persiste entre mapas; ciclo de tiros recomeça no novo mapa. Reiniciar/voltar ao menu limpa o desbloqueio. IDs dos seis buffs antigos preservados e arrays antigos de seis entradas aceitos na restauração.
- Ajustar no PlayerBuffs.catalogo: ProjetilExplosivo.valor=0,8 (bônus de80%), valorSecundario=2,4m, maxAcumulos=1. Multiplicador efetivo limitado1–5× e raio0,5–6m. Dados dos outros buffs não são substituídos pela migração.

## Arquivos desta revisão

- Existentes: WaveManager.cs, LevelExit.cs, BuffSelectionUI.cs, PlayerCombat.cs, Projectile.cs, PlayerBuffs.cs, GameIcons.cs, GameInterface.cs.
- Editor: GameplayBalanceSetup.cs (CP25), novo GameplayAssets.cs, que deriva prefabs via APIs Unity e gera a malha/materiais do coração.
- Geradores existentes: DungeonGenerator.cs e MapProgressionSetup.cs atribuem perfil do destino ao copiar o tutorial; impedem herdar uma onda em mapas posteriores.
- Prefabs/assets novos em Assets/Generated/GameplayBalance: HealthHeart, HeartMesh, HeartRed, ArcanePrimary, ArcaneExplosive, ArcaneImpact e materiais derivados, com metas.
- Verificações: GameplayChecks.cs, CombatUpgradePlayChecks.cs, BuffChecks.cs, MapProgressionChecks.cs e MapProgressionPlayChecks.cs. Documentação em DESENVOLVIMENTO.md, Docs/GDD_Notes.md e relatórios citados abaixo.

## Validar manualmente

1. Tutorial com uma onda, escolha/confirmacão, chave e E na porta; testar Mago e Guerreiro.
2. Confirmar cartas durante cliques repetidos: andar imediatamente, disparar após soltar e clicar novamente, sem antecipar spawns ou travar ao acabar countdown.
3. Andar/correr/dash, mirar e usar RMB/Q durante countdown. Pausar/continuar nesse intervalo.
4. Corações de diferentes arquétipos; cura parcial, máximo, cheio, paredes, pausa e morte. Chance pode ser100% temporariamente no Inspector para facilitar a avaliação, restaurando20% depois.
5. Selecionar Cadência Explosiva: contar dois azuis/um âmbar, dano/área contra grupos, cancelamento e colisões. Guerreiro não deve receber essa carta.
6. Repassar pelas três fases, conferir buffs/vida preservados e reiniciar sem resíduos. Avaliar principalmente dificuldade do Pátio e se os corações sustentam excessivamente ou insuficientemente o jogador.
7. Conferir visuais/legibilidade/FPS em Game e em Player compilado. Não considerar animações ou desempenho aprovados por compilação.

Evidências automatizadas em LevelDesign/CombatUpgradeChecks.md e LevelDesign/ProgressionPlayChecks.md. Detalhes/limites e resultados finais no checkpoint CP26.
