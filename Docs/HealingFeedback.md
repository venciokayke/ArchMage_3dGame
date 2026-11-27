# Drops e feedback de cura — CP29

Atualização CP41:prefabs do jogo centralizados em `Assets/Prefabs`;Controllers/materiais/dados continuam em Generated. Caminhos antigos abreviados e relatórios históricos devem ser consultados com o [catálogo atual](Prefabs/README.md).


O sistema de vida continua sendo `Vida`. O drop já era um pickup, mas `WaveManager.coracaoPrefab` estava vazio nas três cenas salvas. O coração existente tinha20HP, escala0,65 e nenhuma apresentação de coleta. Não havia cura automática ao matar para remover.

## Aplicação no Editor principal

1. Saia de Play, salve a cena atual e feche o Prefab Mode. Deixe uma única cena salva aberta.
2. Execute **Tools → Underdog → Gameplay → Prepare Healing Feedback and Prefabs** e confirme o backup.
3. Entre novamente em Play. Não reconstrua mapas nem repita ferramentas antigas de geração/interface/progressão.

O comando cria backups em `UserSettings/UnderdogBackups/Healing_*`, melhora o prefab existente via PrefabUtility e conecta somente referências vazias nas três cenas. Preserva pickup personalizado já atribuído, chances, metas15/30/50, buff10/10–20/15–30–45, câmera, mapas e prefabs dos inimigos. Execução repetida não duplica objetos ou redefine ajustes após a migração visual.

**Já aplicado no projeto principal em25/11/2026**, com Editor fechado e backup em `UserSettings/UnderdogBackups/Healing_20261125_002830_247`. Basta abrir a cena e entrar em Play. O roteiro acima serve para outro checkout/reparação; não é necessário repetir agora. Não foram copiadas cenas da verificação sobre suas modificações manuais. A migração usa `versaoVisual` para preservar futuras alterações no Inspector.

## Comportamento e parâmetros

- Chance atual **10%**, por solicitação do usuário no CP30 (era20% no CP29); editar `WaveManager.chanceCoracao`. Zero desliga,1 garante; uma morte registrada gera no máximo um item. Elites usam o mesmo sorteio de coração, independente de sua chave garantida.
- Cura padrão **25HP** no prefab `Assets/Prefabs/Pickups/HealthHeart.prefab`. `cura`, `alcance` (1,25m), `duracao` (45s de gameplay), `rotacao` (35°/s), `flutuacao` (0,12m), efeito e som opcionais configuráveis em HealthPickup. Sem tecla de coleta.
- Posição amostrada no NavMesh, mantendo ligação direta com a origem e procurando alternativa local; esfera de segurança rejeita paredes/props sólidos. Se não há posição segura, não força item dentro de um obstáculo. Centro visual0,8m sobre piso, escala0,9, emissão vermelha/rosada, flutuação, rotação e partículas discretas.
- Sem Collider/Rigidbody/Projectile; hierarquia do pickup usa Ignore Raycast. Não bloqueia movimento/dash/inimigos, não intercepta mira/projéteis e não disputa navegação.
- Coleta valida jogador atual da partida, distância, altura, linha livre, HP e estado. Vida cheia conserva item; morte/pausa/escolha/countdown não coletam. `Consumido` impede reutilização antes da destruição efetiva do GameObject.
- Cura via `Vida.Curar` uma vez. `Vida.aoCurar` informa apenas a diferença efetiva, inclusive em regen/corações/buffs; não cura novamente. Máximo aumentado por Vitalidade respeitado. Restauração de save/mapa não simula coleta.
- Texto verde mostra25HP ou a cura parcial real (ex.:10HP), sobe na direção vertical da tela e desaparece em~1s. Valor fracionário arredondado para leitura, quantias menores que0,1 indicadas como `<0,1 HP`. O valor efetivo exato fica em `HealingFeedback.Recuperado`.
- Efeito verde acompanha o jogador por~1s. Partículas criadas uma vez por coleta, sem efeito/texto a cada tick de regeneração. Efeitos e pickups expiram e desaparecem com a cena. Pausa suspende seus relógios de gameplay.
- HUD recebe eventos de dano/cura; mantém HP/barra reais por frame e destaca cura em verde por0,4s. Anima somente cor, sem atrasar ou inventar valores de HP. Regeneração contínua pode manter a cor de cura ativa.
- Não há AudioClip importado no inventário atual. Campo `somColeta` aceita futuramente um efeito curto, com `volume` configurável; sem dependência externa/áudio sintetizado.

## Assets e prefabs

Atualização CP37: os guardiões Warrior do tutorial e Rogue da Guarnição agora deixam um único coração garantido de50/100HP,independente da chance10% dos comuns25HP e da chave. Reutiliza o mesmo prefab/feedback,alterando apenas a instância. Também concedem bônus automático por classe,com nome/efeito visíveis sem pausa. [Recompensas,parâmetros e testes](GuardianRewards.md).

Reutilizados: HeartMesh/HealthHeart já existentes em Generated/GameplayBalance e os inimigos variants `Assets/Prefabs/Enemies/Common/Melee.prefab`, `Fast.prefab`, `Ranged.prefab`. Novo prefab `Assets/Prefabs/Effects/Healing/HealingCollect.prefab` reúne texto world-space e partículas; materiais URP próprios na mesma pasta. Nenhum asset original KayKit modificado. Garrafas KayKit foram encontradas, mas o coração já existente dá leitura mais direta sem trocar o modelo.

O `Assets/Prefabs/Players/Warrior.prefab` do usuário é o Guerreiro jogável,preservado byte a byte. Desde CP41,as definições ativas usam esse prefab personalizado,conforme nova solicitação do usuário;Mago também usa seu prefab em Players. O relatório `Docs/LevelDesign/HealingPrefabs.md` é histórico;consultar Docs/Prefabs/Catalog.md para caminhos atuais.

Para outros atores, **Tools → Underdog → Gameplay → Create Prefab from Selected Actor**: selecione a raiz do jogador/inimigo na Hierarchy, salve a cena e escolha um novo arquivo. O comando rejeita referências externas de cena, scripts ausentes e destinos existentes; cria backup, salva/conecta usando a API Unity e conserva referências ao ator. Prefabs regulares/variants já existentes são reconhecidos. Um modelo importado com componentes de gameplay pode virar variant sem alterar o FBX original. Não converte cenários/NavMesh/HUD indiscriminadamente.

## Validação

PASS nativoUnity2022.3.62f3: compilação/Edit Mode, preservação de mapas/câmera/NavMesh/progressão/Warrior, idempotência e roundtrip salvar/conectar prefab com Animator/câmera/ponto de disparo válidos. Play Mode guiado nas duas classes: drop0/100%, posição protegida, coleta25/parcial10, evento/consumo únicos inclusive reentrada pelo evento de cura, HUD imediato/verde, texto, pausa, cheio, parede, expiração e morte. Regressões de magias/Animation Events/colisões, percurso190 mortes/12 escolhas e regeneração passaram na cópia persistente `UserSettings/ControlVerification`. Resultados em `Docs/LevelDesign/HealingChecks.md` e DESENVOLVIMENTO.md; não equivale a avaliação humana.

Após aplicar no Editor principal: teste uma morte com chance1 temporariamente e depois restaure0,1; confira drop sobre piso, aproximação, vida90/100→100 com `+10HP`, cheio conservando item, parede, pausa, buffs de máximo, duas classes, reinício e transição entre os três mapas. Avalie leitura do coração/texto em720p/1080p e desempenho real. [Integração CP30 de elites e chaves](FinalEncounters.md) preserva estes efeitos e a cura25HP.

[Preview renderizado dos prefabs](LevelDesign/Captures/HealingFeedback.png), com lente/ângulo da origem e aproximação para inspecionar assets. Não é captura de combate nem medição de FPS.

## Arquivos

Runtime: `Vida.cs`, `HealthPickup.cs`, `WaveManager.cs` (somente posicionamento do drop), `GameInterface.cs`; novo `HealingFeedback.cs/.meta`. Editor: novo `HealingSetup.cs/.meta`. Testes: novo `HealingChecks.cs/.meta`, `CombatUpgradePlayChecks.cs` adaptado ao valor configurável.

Assets: `Generated/GameplayBalance/HealthHeart.prefab` atualizado sem trocar GUID; `Generated/HealingFeedback/HealingCollect.prefab`, `HealGreen.mat`, `HeartGlow.mat`, `DropSparkle.mat`, pasta e metas. Documentos: este guia, DESENVOLVIMENTO, GDD_Notes, HealingChecks/HealingPrefabs/CombatUpgradeChecks e preview PNG.

As três cenas receberam a conexão pelo Editor, preservando o restante byte a byte salvo pelos campos novos de cura. Continuam fora do commit de scripts/assets junto com alterações locais prévias e Build Settings. `Assets/Prefabs/Players/Warrior.prefab` do usuário permanece intacto e não foi incluído automaticamente. Backups e cópias de verificação também não entram no commit.
