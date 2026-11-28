# Underdog 3D — notas para o GDD

Registro de trabalho, não é o GDD final. Atualizar os estados com evidências nos checkpoints de DESENVOLVIMENTO.md. Atualização: 25/11/2026. **Ciclo CP27,balanceamento CP28,cura CP29,elites CP30,retorno sem timer CP31 e guardiões Warrior/Rogue/Mage CP32; descrições anteriores de ondas/preparação final são histórico.**

## Implementado antes desta etapa

- Roguelite de sobrevivência 3D, Unity 2022.3.62f3, URP, Cinemachine; fantasia medieval low poly com KayKit. Identidade dark fantasy, azul/roxo para magia, dourado na interface.
- Duas classes: Mago à distância e Guerreiro corpo a corpo, três ataques por classe, mira independente pelo mouse, WASD, dash no Shift, corrida com Ctrl/fôlego. Animações sincronizadas por eventos; proteção contra dano/disparo duplicado.
- Skeleton Warrior, Rogue e Mage; ataques básicos e especiais, inclusive investida com aviso de trajetória. Não confundir esses comportamentos com a expansão completa de IA coletiva anteriormente proposta.
- Cinco ondas por encontro: 4 básicos; 4 básicos/2 rápidos; 4 básicos/2 rápidos/2 distantes; 4 básicos/4 rápidos/2 distantes; 5 básicos/4 rápidos/3 distantes. Total: 40 inimigos. Composição aprovada, não alterar nesta etapa.
- Quatro escolhas de buffs por encontro, entre ondas 1–4. Aviso de conclusão, bloqueio inicial e soltura de entradas, escolha destacada e confirmação explícita; contagem de 3s para retomar. Limites de acúmulo preservados.
- Menu 3D, seleção de classe, HUD, pausa, configurações, derrota/vitória e reinício existentes. Câmera de gameplay aprovada: preservar rotação, lente, seguimento e mira.
- UnderdogSurvival: arena modular original, aproximadamente 40 × 40m. DungeonGuarnicao: masmorra de sete ambientes principais e corredores, planta inicial aproximadamente 70 × 68m. Usuário ampliou passagens e retirou obstáculos; a cena salva manualmente é a referência atual, não regenerar a planta antiga sobre ela.
- Catálogo real: 211 modelos, KayKit Dungeon Pack 1.1 FREE. Nome comercial citado anteriormente como Dungeon Remastered não corresponde à pasta efetivamente encontrada. Caminhos, GUIDs e bounds: [KayKitCatalog.csv](LevelDesign/KayKitCatalog.csv).

## Decisões aprovadas nesta etapa

- Ordem confirmada pelo usuário: **UnderdogSurvival (tutorial) → DungeonGuarnicao (edição manual atual) → novo mapa aberto**.
- Tutorial integrado à arena existente: ensinar controles e combate; ao concluir o encontro, recolher chave e usar porta. Sem novo mapa de tutorial ou substituição do combate existente.
- Chave e porta são objetivos após limpar as ondas. Concluir uma fase intermediária deve liberar exploração, não encerrar a partida. Vitória final somente no último mapa.
- Preservar classe e atributos/buffs da mesma partida entre mapas. Reiniciar/voltar ao menu começa uma partida limpa. Não implementar inventário para transportar uma chave de fase.
- Novo mapa: **Pátio das Ruínas**, envelope de piso 60 × 52m, área construída2320m². Espaço central 32 × 28m, alas abertas e conexões largas; obstáculos agrupados nas margens. Menos compartimentação que DungeonGuarnicao.
- Desaparecimento e reaparecimento da arquitetura em transição gradual de cerca de 0,3s. Somente visual: paredes continuam sólidas e o NavMesh não muda.

## Implementado nesta etapa — CP21–24

- Ocultação gradual em DungeonVisibility, com restauração de materiais e colisão preservada; disponível sem reconstruir a dungeon. Parâmetro duracaoFade na câmera, padrão0,3s, tempo não escalonado.
- Pátio gerado por APIs Unity conforme planta, sem alterar a origem: seis setores abertos,259 módulos de piso,59 segmentos de parede,9 cantos,17 props/estruturas explícitos,1 arco e12 tochas;115 spawns aprovados. Caminhos entre setores e554 posições navegáveis com spawn local verificados. Contagens em CourtyardBuildReport.md.
- Tutorial e saídas implementados em scripts/ferramenta: dicas contextuais de controles, chave ao concluir quinta onda intermediária, coleta por proximidade e E na porta. Porta existente da dungeon reaproveitada. Vitória somente no terceiro mapa.
- Histórico CP24: mesma composição de cinco ondas e quatro novas escolhas por mapa,12 escolhas. Essa regra foi substituída na revisão CP25/26 abaixo. Estado Explorando continua permitindo percorrer o mapa limpo até a saída, inclusive pausar.
- Classe, vida atual/máxima e buffs transportados em memória para o próximo mapa. Recalcular sobre base limpa evita multiplicar atributos por frame/por carregamento. Sem cura automática de vida; cooldowns/fôlego são inicializados na nova cena. Chave local da fase, sem inventário.
- Reinício pelo menu da partida retorna ao tutorial mantendo classe e limpando atributos; abertura direta para depuração usa como origem a primeira cena aberta. Voltar ao menu limpa a partida e permite trocar classe.
- Ferramenta Prepare Tutorial and Map Progression faz backups, integração idempotente e Build Settings. Passagens preparadas foram identificadas nas cenas salvas pelo usuário em24/11; essas alterações locais são preservadas. Não copiar cenas da verificação sobre a dungeon manual aberta. Nova revisão de ondas/corações/magias ainda requer Gameplay/Prepare Waves and Combat Upgrades.
- Snapshot documental da dungeon manual aprovado: piso70×68m,346 colliders de piso ativos,141 pontos de spawn existentes; [planta atual aproximada](LevelDesign/DungeonManualSnapshot.svg). Não é entrada para regeneração nem substituto do NavMesh.

## Plantas e dimensões

| Mapa | Referência | Dimensões | Estado |
|---|---|---|---|
| Tutorial UnderdogSurvival | Assets/Scenes/UnderdogSurvival.unity | ~40 × 40m | Arena/porta existentes; aplicar revisão de ondas/corações |
| DungeonGuarnicao | [planta manual atual](LevelDesign/DungeonManualSnapshot.svg), [medidas](LevelDesign/DungeonManualSnapshot.md), [JSON inicial](LevelDesign/DungeonPlan.json) | 70 × 68m de envelope atual | Cena manual/saída preservadas; aplicar somente balanceamento |
| Pátio das Ruínas | [planta](LevelDesign/CourtyardPlan.svg), [dados](LevelDesign/CourtyardPlan.json), [decisões](LevelDesign/CourtyardDesign.md) | 60 × 52m, centro 32 × 28m | Gerado após planejamento, cena PatioRuinas.unity |

## Histórico de ritmo e combate — CP25/26 (substituído pelo CP27)

Esta revisão substitui as regras CP24 de cinco ondas iguais por mapa e jogador imóvel durante countdown.

- Implementado em scripts/ferramenta CP25: tutorial1 onda de4 Warrior; dungeon5 ondas (5/6/8/11/13 inimigos); Pátio5 ondas (10/13/16/18/21).125 inimigos por partida. Quantidades/composição editáveis no Inspector após migração.
- Tutorial ensina escolher/confirmar uma melhoria ao final de sua onda antes de liberar chave. Nove escolhas por partida (1 tutorial+4 dungeon+4 Pátio).
- Confirmar libera comandos imediatamente, mantendo bloqueio do clique antigo até soltura. Countdown3s controla apenas chegada de inimigos. Sem nova trava no final do countdown; pausa manual suspende o relógio.
- Aplicação nas cenas do Editor principal via Gameplay/Prepare Waves and Combat Upgrades, com backup e migração idempotente. Mapas/câmeras permanecem.
- Implementados/integrados em scripts e prefabs derivados CP26: corações com20% de chance e cura20HP; coleta automática1,25m, duração45s, não consumir cheio/não reviver/não atravessar parede, sem collider para preservar navegação. Forma low poly gerada localmente, sem coração no catálogo importado.
- Primário do Mago com raio0,3m e núcleo/rastro ampliados para facilitar mira/leitura. Cadência Explosiva exclusiva do Mago, max1: dois normais e um explosivo,1,8× dano (45 base), área2,4m. Âmbar diferencia o terceiro do primário azul; sinal no HUD antes de disparar. Sincronização por Animation Event mantida.
- Ciclo conta somente disparos emitidos, sem avançar por cancelamento/cooldown/evento duplicado. Área não aplica dano extra ao alvo direto ou através de paredes. Buff pode atravessar fases; ciclo recomeça em cada mapa, e reinício/menu limpam o desbloqueio. Outros ataques e buffs preservados.
- Parâmetros e implementação: [GameplayBalance.md](GameplayBalance.md). Aplicação no Editor principal pendente via ferramenta segura; prefabs novos disponíveis em Assets/Generated/GameplayBalance.
- Validação CP26 em cópia: Animation Events reais/ciclo6 tiros,duplicação/cancelamento,AoE/parede/collider múltiplo/aliado,cura/pausa/morte/chance0–100%,arrays antigos e exclusão do Guerreiro. Partida completa automatizada com ambas as classes:250 eliminações/18 escolhas,1+5+5 ondas,movimento físico durante countdown,portas/buffs/vida/reinício/vitória. Captura dos assets inspecionada. Não equivale a teste humano de dificuldade/legibilidade/FPS ou build.
- Reconstruções futuras dos mapas gerados agora recebem perfil explícito: Pátio5/78 e dungeon5/43, sem herdar a onda única do tutorial. Reconstrução do Pátio testada somente na cópia; dungeon manual nunca regenerada.

## Revisão vigente — combate contínuo por eliminações, CP27 (24/11/2026)

**Implementado em scripts/configurações, validado na cópia isolada; aplicação nas cenas do Editor principal depende da ferramenta segura.** As dimensões, plantas, modelos, luzes e câmera dos três mapas permanecem os anteriores. Não há nova construção de cenário.

- Substituídas as ondas fixas por geração gradual com limite simultâneo, intervalo decrescente e três estágios de composição. Identidade de Warrior/Rogue/Mage e seus ataques preservada; pressão vem de variedade/frequência/ocupação, sem inflar HP/dano.
- Tutorial UnderdogSurvival: meta15, poucos Warriors inicialmente, Rogues introduzidos com moderação; caps2/3/4, intervalo2,4→1,2s, melhoria em10, especiais desativados nesta fase.
- DungeonGuarnicao manual: meta40, caps4/7/10, intervalo1,8→0,65s, melhorias10/20/30. Mistura gradual dos três tipos; especiais Warrior/Rogue/Mage em15/20/28 eliminações.
- Pátio das Ruínas: meta60, caps6/12/20, intervalo1,4→0,4s, melhorias15/30/45. Três arquétipos desde o início; especiais em10/18/28.
- Estágios em0,33/0,67 da meta. Pesos configuráveis, sem três spawns iguais consecutivos quando há alternativas. O limite ativo também considera saldo da meta, evitando gerar mais inimigos normais que o objetivo restante. Últimas eliminações podem reduzir a população.
- Uma partida pelas três fases oferece115 eliminações normais e7 escolhas de melhoria (1+3+3), em vez de125/9 do CP25/26. Mortes reais registradas uma vez, independentes da limpeza de objetos. Encontros especiais separados do objetivo normal; total geral acumulado para estatísticas.
- Buffs não exigem esvaziar o mapa. Pausa do combate começa após concluir a ação que cruzou o marco; mortes múltiplas enfileiram recompensas em ordem. Aviso1s, leitura mínima0,75s, soltura de entradas, seleção e confirmação preservados.
- Conforme a nova especificação, mundo permanece congelado durante escolha **e countdown3s**, substituindo a liberação imediata CP25 somente neste modo. Cartas/relógio de interface usam tempo não escalonado. Vários marcos pendentes não descongelam o combate entre cartas; somente a última confirmação inicia o retorno. Pause manual suspende a contagem; cliques antigos não atacam ao retornar.
- HUD conserva a composição visual e troca ondas por nome de fase, eliminações/meta, ativos e distância até próximo buff. Vida/fôlego/habilidades/buffs existentes mantidos. Corações, Cadência Explosiva, atributos e limites CP26 preservados.
- Objetivo completo interrompe geração e emite evento uma vez, sem carregar cena nem vencer automaticamente. Nas duas primeiras fases, adaptador do LevelExit conserva a chave/porta existentes e a travessia com E. Classe, vida e acúmulos persistem; contador local reinicia em cada mapa. Nova partida/reinício/menu zeram atributos e estatísticas.
- **Pátio ainda aguarda futura integração do encontro final.** Não há boss/elite/novo sistema de chaves nesta etapa. Comando explícito de teste permite verificar vitória/reinício após a meta; não considerar o encerramento de produção concluído.
- Dados e fluxo: [ContinuousSurvival.md](ContinuousSurvival.md). Ferramenta: Tools → Underdog → Gameplay → Prepare Continuous Survival, com confirmação/backup/idempotência. Assets `Assets/Generated/ContinuousSurvival/{Tutorial,Guarnicao,Patio}.asset` editáveis. Modo antigo preservado sem configuração para compatibilidade.
- Evidências: Edit Mode preserva poses/câmeras/NavMesh/menu/build e valida configurações/soltura/mira/melee; Play Mode guiado valida25 ativos, reposição com outros vivos, morte única/limpeza/especiais, três marcos cruzados na mesma ação, pausa de tempo/IA/dano/projétil e retorno. Percurso das duas classes:230 eliminações/14 confirmações, chaves/portas/persistência/reinício. Vitória final acionada explicitamente pela fixture. Combate por Animation Events/colisões/cura e fixtures legadas de buffs passaram. Não é avaliação humana de dificuldade, controle físico, FPS ou build.

## Balanceamento vigente — CP28 (24/11/2026)

- Revisão após teste humano: segunda fase excessivamente difícil. Skeleton Mages reservados exclusivamente ao terceiro mapa, sem alterar a IA ou seus ataques. Tutorial continua meta15; guarnição reduz40→30 e pátio60→50. Caps/intervalos e parâmetros de Warrior/Rogue mantidos.
- Guarnição usa pesos `(7,2,0)/(5,3,0)/(4,3,0)` e especialMage desativado; escolha em10/20. Removido marco30 por coincidir com conclusão. Pátio mantém escolhas15/30/45 e mistura dos três tipos. Percurso normal95 eliminações e6 escolhas, substituindo115/7 do CP27.
- Implementada regeneração compartilhada pelas duas classes:5s sem dano real, depois3HP/s até máximo atual. Novo hit reinicia espera; hit ignorado por invulnerabilidade não reinicia. Sem cura em pausa/recompensa/countdown/gameplay desativado/morte; não revive. Valores editáveis em PlayerHp. Corações/Vitalidade preservados.
- Configurações existentes atualizadas via APIs Unity com GUIDs preservados; cenas manuais, câmera e prefabs não alterados. Parâmetros iniciais precisam de avaliação humana; não são balanceamento final. Regras de objetivo/evento/chaves/porta do CP27 permanecem, inclusive Pátio aguardando integração final agora na meta50.
- Evidências CP28: compilação/Edit Mode PASS, configurações válidas e layout/câmera/NavMesh preservados; PlayerRecoveryChecks Play Mode com prefabs reais das duas classes PASS (espera, cura parcial, novo hit, invulnerabilidade, pausa/recompensas, teto e morte); percurso real automatizado190 mortes/12 escolhas, sem Mage nos mapas1/2, persistência e reinício PASS. Registros em DESENVOLVIMENTO.md e relatórios. Não equivale a avaliação humana de dificuldade, percepção de cura, FPS ou build.

## Drops e feedback de cura — CP29 (25/11/2026)

- Corrigida referência vazia do coração nas três cenas reais por APIs Unity, com backup; não era cura automática por morte. Chance existente20% preservada/configurável, sem drop garantido na produção.
- HeartMesh/HealthHeart existentes reutilizados: coração vermelho/rosado emissivo maior, flutuação/rotação e partículas. Cura25HP, alcance1,25m,45s ativos, coleta automática, conserva cheio, respeita máximo/buffs/morte/pausa/parede. Posição validada em NavMesh e volume livre; não forçar recompensa dentro de sólido. Sem collider para não interceptar tiros/mira/dash.
- Feedback exclusivamente por coleta: texto verde com HP efetivamente recuperado, subida em coordenadas da câmera/fade~1s, anel de partículas verdes curto no personagem. HUD pulsa verde em eventos de cura mantendo números/barra reais, sem interpolar HP. Regeneração/buffs disparam somente feedback do HUD, sem criar texto/partículas por tick. Guarda de consumo antes de emitir evento impede reentrada/coleta duplicada.
- Vida.aoCurar estende o sistema existente; não cria segunda vida ou aplica cura novamente. Sem áudio importado; som curto opcional configurável, sem recurso externo.
- Prefabs reais de inimigos já existentes reutilizados: Generated/UnderdogSurvival/Melee,Fast,Ranged. Novos materiais URP e prefab HealingCollect em Generated/HealingFeedback; HealthHeart mantém GUID. Warrior.prefab criado pelo usuário preservado. Menu Create Prefab from Selected Actor oferece salvar/conectar atores com validação de referências de cena e backup, sem converter cenário/NavMesh indiscriminadamente.
- Implementado/configurado no projeto principal. Metas15/30/50, IA, classes, buffs, câmera, mapas e menus preservados. Modificações locais de cenas mantidas fora do commit de scripts/assets para não incluir trabalho anterior do usuário; ferramenta permite reproduzir configuração.
- Evidências: Edit Mode/idempotência/preservação/roundtrip prefab PASS, Play guiado nas duas classes PASS (25/parcial10,evento,HUD,texto,cheio,pausa,parede,morte,expiração); regressões de combate, regeneração e percurso190 eliminações/12 escolhas PASS. Avaliação humana de clareza na arena/720p/1080p/FPS pendente. Não é GDD final. [Guia](HealingFeedback.md).

## Elites, chaves e preparação final — CP30 (25/11/2026)

- Implementado/configurado nas três cenas atuais, preservando alterações manuais, dimensões, planta existente, câmera e NavMesh. Não gerado novo mapa. Metas **15/30/50** confirmadas pelo usuário; proposta genérica40/60 descartada para preservar balanceamento aprovado. Guarnição continua sem Mages normais. Marcos de buff10 /10–20 /15–30–45 preservados.
- Ao completar a meta, spawner normal para e FinalEncounter anuncia uma presença poderosa. Normais vivos permanecem e não precisam ser eliminados para obter a chave após o desafio. Morte especial não avança meta normal; conta no total geral da partida.
- Tutorial: Sentinela da Entrada, variant do Skeleton Warrior existente,350HP,12dano,velocidade2,2,escala1,10; golpe pesado20/preparo1,2s/cooldown8s. Mais acessível que o elite intermediário. Guarnição: Guardião da Guarnição,438HP,13dano,velocidade2,8,escala1,18; pesado32,5/preparo1s/cooldown5,5s. Modelos, rig, Animator e comportamento existentes reaproveitados; aura dourada e HP/nome no HUD distinguem importância. Não são novos bosses. Valores configuráveis.
- Aviso visual2s, posição NavMesh conectada/cápsula livre e distância segura6m;4 pontos preferidos amplos no tutorial e78 na dungeon. Revalidação após aviso, tentativa1s, alternativas locais após8s (mínimo3m), diagnóstico e reinício/menu em ausência de posição. Nenhum spawn forçado em obstáculo; remoção sem morte recupera encontro sem recompensa.
- Morte real do elite garante exatamente a chave existente da própria fase, independente do RNG de coração. Posição acessível validada perto da morte/jogador/início; retry em impedimento. Coleta por proximidade, porta/E e SceneManager existentes preservados. Não havia animação de abertura no baseline dos portais; nenhuma animação fictícia documentada como entregue. Transição só ao recolher chave e chegar à porta.
- Coração passa de20% (histórico CP29) para **10%**, incluindo elites; cura25HP e feedback visual CP29 preservados. Chave nunca depende dessa chance, e ambas recompensas podem coexistir. Warrior personalizado e demais prefabs existentes intactos.
- Fluxo atual: UnderdogSurvival15 → elite → chave/porta → DungeonGuarnicao30 → elite → chave/porta → PatioRuinas50 → evento específico de preparação final. Pátio não gera elite comum/chave/vitória automática. Boss permanece **planejado, não implementado**; Esc/reinício/menu e encerramento explícito de teste são caminho seguro, sem representar vitória definitiva.
- Classe, HP/máximo, buffs/modificadores e estatísticas persistem pelo GameFlow existente. Cada fase limpa só progresso local/chave. Nova partida/reinício limpa atributos e encontros. Percurso normal95+2elites=97 mortes efetivas,6buffs. Não adicionar manager persistente duplicado.
- Aplicação nativa2022.3.62f3 com backup em UserSettings/UnderdogBackups/FinalEncounters_20261125_133428_471; comparação das cenas mostrou somente componente/referências/chance10% e flag da chave, sem alteração de geometria/câmera/NavMesh. Cenas/Build Settings locais continuam fora do commit para preservar trabalho anterior do usuário. Ferramenta idempotente5 - Prepare Final Encounters permite reproduzir configuração com confirmação.
- Evidências: compilação/Edit Mode PASS; Play guiado cobre objetivo/pausa/aviso/fallback/remoção indevida,normal sobrevivente,chave única independente de chance0/100%,obstáculo/coleta/reset e evento final único. Percurso real SceneManager nas duas classes PASS:190normais+4elites/12melhorias,persistência/chaves/portas/reinício/menu. Avaliação humana de dificuldade, visuais, morte durante encontro, desempenho e build pendente. [Guia e parâmetros](FinalEncounters.md).

## Retorno imediato após melhoria — CP31 (25/11/2026)

- Implementado: removida contagem de3s após confirmar melhoria. Última confirmação retoma mundo/movimento imediatamente, mantendo leitura0,75s,soltura de entradas,seleção e confirmação explícitas; clique da interface não vira ataque.
- Marcos acumulados processados sem retomar combate entre escolhas. Pause manual independente. Metas15/30/50,efeitos/limites de buffs,coração10%/25HP preservados.
- Compilação e Play Mode automatizado ContinuousSurvivalChecks PASS, incluindo25 ativos/reposição e fila de3recompensas. Validação humana pendente. Planejado na sequência CP32: guardiões Warrior/Rogue/Mage com especiais próprios; não considerar implementado antes do próximo checkpoint.

## Guardiões Warrior/Rogue/Mage — CP32 (25/11/2026)

- Implementado e validado na cópia independente: guardião Warrior no tutorial15,Rogue na Guarnição30 e Mage no Pátio50. Warrior350HP/3,1vel/14dano/1,15s,Rogue240HP/6,2vel/13dano/0,85s,Mage375HP/3,8vel/16dano/1,25s. Velocidade/cadência são identidade dos variants; não mudam inimigos normais. Controllers próprios com ataques25% mais rápidos e mesmo único evento,clipes/rigs/Hit/Death preservados.
- Novos especiais exclusivos dos guardiões: impacto circular360° do Warrior (3m/25dano/preparo0,85s/CD6s/empurrão8),investida dupla do Rogue (aviso0,6s por avanço/0,25s a15m/s/18dano/CD5s/recuperação0,4s) e nova radial do Mage (12projéteis/360°/12dano/preparo0,85s/CD6s/13m/s). Ambos avanços têm direção travada e cada um pode acertar uma vez; parede/NavMesh e morte interrompem corretamente. Mage mantém mobilidade/camada superior. Valores configuráveis e sujeitos a avaliação humana.
- Morte real dos primeiros dois garante chave existente, independente de coração10%/25HP; portas/E e persistência permanecem. Morte real do Mage agora conclui a partida pela vitória existente. **Substitui preparação/teste CP30**; não há chave adicional no terceiro mapa nem vitória por comando de teste. Percurso95normais+3guardiões=98 mortes gerais e6buffs. Mage final reutiliza modelo/habilidades e não introduz sistema complexo de boss.
- Retorno sem timer CP31 preservado com leitura0,75s,seleção/confirmação/soltura de entradas e fila de marcos segura. Nenhum ajuste de mapa/dimensões/câmera/NavMesh,classe,HUD,drop/buffs ou assets originais KayKit. Novos assets em Generated/FinalEncounters/StageGuardians e ferramenta segura6 - Upgrade Warrior Rogue Mage Guardians,com confirmação/backups/rollback/idempotência.
- Compilação/Edit Mode PASS; Play Mode dos especiais normais/novos,colisões/cancelamento/pausa e buffs legados PASS. Campanha SceneManager nas duas classes PASS:190normais+6guardiões,12melhorias sem timer,persistência/chaves/portas e duas vitórias após Mage. Não equivale a dificuldade humana,FPS ou build.
- **Pendente no projeto principal:** sair de Play,salvar edição manual e executar comando6 para configurar as cenas. Editor principal estava aberto sem Pipeline; cenas em memória não foram sobrescritas. Novos assets gerados por APIs Unity na cópia foram copiados com GUIDs para importação; tool preserva arquivos existentes. Não copiar cenas da verificação. [Guia e parâmetros atuais](StageGuardians.md).

## Dificuldade e resposta melee — CP33 (26/11/2026)

- Usuário aprovou dinâmica Warrior/Rogue/Mage e solicitou minibosses mais duradouros,principalmente Mage,e melee mais ágil. Metas15/30/50,quantidades/caps/intervalos de spawn,especiais,mapas e progressão preservados.
- Preset implementado/validado na cópia: Warrior750HP/16dano/0,9s,Rogue650HP/14dano/0,75s,Mage1800HP/18dano/1,05s. Deslocamento3,1/6,2/3,8 preservado. Rogue menos resistente para compensar mobilidade/dupla investida;Mage4,8× HP CP32 para lutas mais longas com a dinâmica aprovada. Valores precisam de avaliação humana,não são balanceamento final.
- Comuns mantêm HP/velocidades/quantidades e passam a dano12/9/13,intervalos0,95/0,75/1,5. Somente ataques básicos acelerados nos Controllers;clipes/eventos/Hit/Death/locomoção/especiais inalterados. Impactos reais em~0,18–0,21s após início do estado,sem dano instantâneo/contato ou duplicações.
- Corrigido melee que aguardava chegada ao slot e congelava durante animação:alcance/visão permitem ataque sem terminar rota;moverAoAtacar também vale para corpo a corpo. Mantém slots/separação/NavMesh/colisões/cooldown e avisos próprios dos especiais. Regressão reproduziu0ataques contra alvo circulando antes da correção;passou depois,com4prefabs/Animation Events reais durante movimento.
- Ferramenta segura7 - Balance Enemies and Minibosses aplica dados aos6prefabs/Controllers atuais com backups/rollback/GUIDs preservados e repetição idempotente. Não salva cenas. Marcas1normais/2guardiões evitam pular variants por herança. CP32 confirmado aplicado nas3cenas;CP33 requer executar7 no Editor principal aberto sem Pipeline. Não copiar cenas da verificação nem regenerar mapas. [Guia atual](EnemyDifficulty.md).
- Compilação/Edit Mode,preservação/idempotência,navegação25agentes,especiais/chaves/vitória e campanha das duas classes PASS:190normais+6guardiões/12buffs sem timer. Não é teste humano de dificuldade/duração,FPS ou build. Coração10%/25HP,regeneração,jogadores,buffs/câmera/arena/HUD mantidos. Notas para GDD,não documento final.

## Defesa ofensiva do Guerreiro — CP34 (27/11/2026)

- Implementado: impacto curto no combo básico para abrir espaço,sem adicionar escudo. Velocidade6/duração0,16s (~0,48m livre),intervalo próprio1,2s;multialvo dentro do cone,sem duplicar por colliders. Dano segue Animation Event e não fica bloqueado durante o intervalo do empurrão.
- Interrompe ataque básico atingido;especiais telegrafados ativos não são cancelados pelo primário. Giro/pesado mantêm seus empurrões e giro conserva mitigação50%/0,85s. Dano real/alvo vivo exigidos;parede/NavMesh/pausa/morte respeitados. Mago jogador inalterado.
- Compilação/Edit Mode e Play guiado PASS:deduplicação/intervalo,evento duplicado,cancelamento de básico,empurrão real/parede/NavMesh e especial protegido. Scripts compatíveis com prefabs existentes;configurações locais CP33 e Warrior do usuário preservados. Teste humano de defesa/sensação pendente.
- Planejado CP35: reduzir pressão de tiros do Mage inimigo e adicionar especial explosivo com carga visual. Pedido novo,não considerar implementado neste checkpoint.

## Mage inimigo e tiro explosivo — CP35 (27/11/2026)

- Pedido de equilibrar tiros contra Guerreiro,sem reduzir HP1800 nem remover dinâmica móvel. Preset:comum10dano/1,8s;guardião13dano/1,8s/velocidade de projétil10. Antes eram13/1,5 e18/1,05/vel13. Especiais do guardião alternam explosivo e nova;guardião começa pelo explosivo. Nova reduzida para8tiros/10dano/preparo1s/recuperação0,65/CD8.
- Novo explosivo:preparo1,3s com esfera/partículas âmbar crescendo junto ao disparo,mira trava últimos0,35s,um projétil20dano/vel8/raio2 e recuperação parada1s/CD8. Mage para na carga e recuperação para abrir janela de aproximação;tiros/nova comuns mantêm movimento. Especiais não concorrem com básicos. Sem novo botão do jogador.
- Projectile existente reaproveitado:colisão contínua,parede/aliados/dono,múltiplos colliders/dano direto+área sem duplicar. Pausa suspende;morte/desativação/interrupção forte limpam carga imediatamente. Primário Guerreiro CP34 respeita especial ativo;giro/pesado podem interromper.
- Assets URP leves em Generated/MageThreats:ChargedCast,EnemyExplosive variant,ExplosiveImpact e ExplosiveAmber,derivados de mesh/projétil/material reais. Nenhuma luz/asset externo/clipe KayKit novo. CP34 e HPs750/650/1800,metas15/30/50,quantidades,progressão/classes preservados.
- Compilação/Edit Mode/preservação/idempotência PASS;Play guiado carga/pausa/trava/tiro único/recuperação/alternância/cancelamento/morte/parede/dano único e regressão CP34 PASS. Campanha das duas classes190normais+6guardiões/12buffs PASS. Avaliação humana da dificuldade/visual,FPS/build pendente.
- Scripts/novos assets prontos;**aplicar comando7 novamente no Editor principal** para migrar apenas o Mage(versões normal2/guardião3) com backup. Não sobrescritas cenas/12assets CP33 em memória. [Guia de aplicação e testes](MageBalance.md). GDD final ainda não produzido.

## Interrupção e afastamento — CP36 (27/11/2026)

- Implementado: todo golpe básico válido do Guerreiro interrompe ataque básico inimigo,mesmo quando o impulso físico está no intervalo próprio1,2s. Também sai da animação de ataque e invalida seu evento tardio. Impacto padrão ampliado de6/0,16 para9/0,28 (~1,26m livre).
- IA só volta a perseguir/atacar após concluir impulso+recuperação0,12s (~0,4s no básico). Durante reação,não reproduz caminhada sobre o deslizamento. Colisões/gravidade/NavMesh preservados;impulsos sucessivos substituem velocidade,não se somam.
- Magias do Mago jogador passam a compartilhar o impacto leve:projétil primário,explosivo do buff e rajadaQ. Explosivos usam direção radial,com dano/impulso únicos por alvo. Explosão próxima mantém impulso forte anterior e ganha recuperação segura. Tiros inimigos não empurram o jogador por essa mudança.
- Preservada decisão de design CP34/35:impactos leves não cancelam especiais telegrafados ativos;giro,pesado e explosão forte continuam capazes de interromper. Sem mudanças em dano,quantidade de inimigos,HP dos guardiões,mapas,câmera,metas15/30/50,buffs ou coração10%/25HP.
- Scripts compatíveis com prefabs atuais/Warrior personalizado;sem gerar ou sobrescrever cenas. Planejado:validação humana de sensação e dificuldade com grupos/guardiões após reentrar em Play. Testes guiados não substituem essa avaliação;GDD final continua pendente. [Parâmetros e aplicação](MageBalance.md).

## Recompensas automáticas e buffs de combate — CP37 (27/11/2026)

- Decisão aprovada pelo usuário: bônus automático por classe ao derrotar cada um dos dois primeiros bosses, com aviso explícito de nome/efeito,sem pausa/confirmação. Primeiro:Cadência Explosiva existente para Mago ou Lâmina Longa para Guerreiro;segundo:Impacto para ambas as classes. Se o preferido estiver no limite,usa outro buff válido do catálogo,sem ultrapassar limites.
- Implementado em scripts:Warrior tutorial deixa um coração garantido50HP;Rogue Guarnição deixa um100HP. Substitui somente o sorteio desses guardiões;comuns seguem10%/25HP. Drop/coleta/feedback existentes reaproveitados,quantidade efetivamente curada/vida máxima respeitadas. Posição segura/fallback/tentativa pendente não bloqueia chave independente;uma morte não gera recompensas duplicadas.
- Novos buffs sorteados nos marcos existentes:Lâmina Longa +20% de alcance melee(combo/giro/pesado),exclusiva Guerreiro;Impacto +20% de knockback,ambas as classes;3acúmulos/teto padrão60%. Resistência -10% existente reaproveitada. Bônus aditivos sobre atributos-base,persistem na campanha e somem no reinício. Catálogos/índices anteriores preservados.
- Aviso superior por4s não escalonados com nome/descrição;HUD existente lista bônus. Nenhuma nova tela/pause. Mantidos marcos10,tutorial;10/20,Guarnição;15/30/45,Pátio,metas15/30/50,vida/quantidades/comportamentos dos guardiões,câmera/mapas manuais/classes/chaves/menu e proteção CP36. Mage final mantém vitória,sem nova recompensa de progressão.
- Planejado/próxima etapa:trilha e efeitos sonoros,após checkpoint de recompensas. Não adicionados áudios/mixers/recursos externos agora. GDD final permanece pendente;[guia e testes manuais](GuardianRewards.md).

## Buff de regeneração — CP38 (27/11/2026)

- Implementado:Regeneração no catálogo de melhorias existente,para Mago/Guerreiro,+1HP/s por acúmulo,3acúmulos e bônus máximo padrão+3HP/s. Base atual3→máximo6HP/s. Nome/descrição/ícone nas cartas e lista do HUD existentes,sem tela ou pausa adicional.
- Reutiliza PlayerHp.regeneracaoPorSegundo;atraso após dano5s,pausa,vida máxima e morte preservados. Recalcula sobre a base por partida,sem multiplicação por frame;restaura acúmulos entre mapas e reinício remove o bônus. Tipo acrescentado no fim do enum,sem mudar IDs/catálogos anteriores.
- Metas/marcos,guardiões/recompensas/corações50/100,comuns10%/25HP,mapas/câmera/combate intactos. Próxima etapa continua trilha/efeitos sonoros,não implementados neste checkpoint. Avaliação humana de balanceamento pendente;GDD final não produzido.

## Identidade sonora — CP39 (27/11/2026)

- Implementado em scripts/catálogo:manager persistente sem dependência de cena inicial,menu/três mapas/guardiões com trilhas próprias,crossfade1,8s,ambientação discreta e56arquivos selecionados dos recursos fornecidos. Apenas Heavy Dungeon OGG;ZIPs/previews ficam fora de Assets. Autores e CC0 confirmados nos textos Kenney/páginas originais,registrados em AudioCredits.md.
- Identidade proposta:magias com energia/fogo/vidro;Guerreiro com lâmina/metal;esqueletos com pedra/correntes,sem vozes orgânicas incompatíveis. Avisos distintos antes dos especiais,baseados nos telegraphs reais. Não foi afirmada qualidade auditiva ou balanceamento humano.
- Execução sonora acompanha preparação/Animation Events/instanciação/colisão/dano/morte/coleta efetivos,sem alterar dano,cooldown/IA/tempos/Animation Events. Passos por distância real no piso seguem movimento/corrida/sprint,dash separado. Cura só após recuperação efetiva;buffs/chaves/portas/UI reutilizados.
- Pool24,limites/cooldowns/variantes/pitch discreto,avisos priorizados,margem de ganho estimada. Um Listener no jogador com orientação da câmera,sem alterar seu enquadramento;efeitos3D e UI/música2D. Pause/recompensa suspendem gameplay sonoro e reduzem música;UI e fades não escalonados continuam.
- Cinco volumes persistentes:Master100%,Music35%,SFX75%,Ambience25%,UI60%. Sliders existentes ampliados,sem remodelar HUD. Mixer UnderdogAudioMixer criado pelo usuário,5grupos/parâmetros conferidos e conectado ao catálogo pelo Setup no Editor principal,sem regravar cenas/prefabs. Fallback por fontes disponível quando não houver Mixer válido;estrutura não foi editada por YAML/reflexão.
- Loops:Whispers15,36s mantido por solicitação/descrição da fonte;avaliar repetição em escuta. Menu/FinalBattle usam sobreposição de emendas porque não presumimos finais perfeitos. Inventário de duração/picos/bordas e testes separados de avaliação auditiva/build em AudioInventory/AudioChecks/AudioSystem.
- Planejado/pendente:audição humana no Editor/build,Profiler de25agentes e leitura dos5sliders. Mapas/câmera/NavMesh/Warrior personalizado/metas15/30/50/cura/buffs/guardiões/persistência preservados. GDD final não produzido.
- Evidências CP39:Edit/Play automatizados com Mixer obrigatório PASS (cinco volumes em dB/roteamento real/sem Master duplicado),regressões de combate/cura/buffs/navegação e campanha das duas classes PASS. Build Windows64 reconstruído com Mixer:0erros/10avisos legados ou headless,aproximadamente133,7MiB totais/11,5MiB atribuídos ao áudio. Build não executado;compilação/estado das fontes não confirmam qualidade sonora nem desempenho em hardware.

## Restrição do buff Impacto — CP40

- Implementado:Impacto é exclusivo do Guerreiro nas novas cartas e recompensas automáticas. Mago usa a alternativa válida já prevista no catálogo para a recompensa do segundo guardião;normalmente Poder Arcano,se disponível. Não foram alterados efeitos/acúmulos do Guerreiro,as outras melhorias ou o combate.
- Preservado ajuste manual do usuário no prefab Mage:empurraoProjetil=1,duracaoEmpurraoProjetil=0,18. Nenhuma edição de prefab/cena/PlayerCombat/Projectile ou purga de buffs antigos nesta etapa. Esta decisão substitui a disponibilidade para ambas as classes documentada no CP37.

## Jogadores por prefab e organização — CP41

- Implementado:ambas as classes passam a ser instanciadas de GameDefinition.mago/guerreiro em todas as fases. Fonte editável única em Assets/Prefabs/Players/Mage.prefab e Warrior.prefab. O objeto antigo nas cenas fornece o spawn e é substituído em runtime;WaveManager e câmera recebem o jogador selecionado,sem alterar as cenas ou seu enquadramento.
- O prefab Mage personalizado era antigo,tinha apenas PlayerMovement/PlayerCombat e Animator anterior. Configuração completada com os componentes de vida/feedback e referências funcionais de animações/efeitos existentes,sem mudar os ajustes numéricos do usuário (empurrão1/duração0,18). Warrior personalizado preservado e agora explicitamente conectado às definições ativas.
- Organização implementada:56prefabs movidos por AssetDatabase,GUIDs preservados;92prefabs catalogados,58do jogo sob Assets/Prefabs,34originais externos mantidos nas pastas dos pacotes por escolha do usuário. Categorias Players,Enemies,Spells,Effects,Pickups,Cameras e Archive. Materiais,Controllers,NavMesh e demais assets permanecem nos diretórios originais. Não apagar Generated.
- Evidências:Edit Mode/idempotência,habilidades das duas classes por Animation Events reais,campanha dos3mapas e regressões de áudio/cura/navegação PASS na cópia isolada. Aplicação no Editor principal confirmada por hash:91prefabs intactos,Mage completado,35arquivos protegidos iguais. Avaliação visual humana e build novo pendentes. [Guia/catálogo](Prefabs/README.md).

## Consolidação e limpeza — CP42

- Implementado:ajustes manuais de mapas/Controllers/Build Settings e dependências atuais de navegação/material incluídos no Git. As três fases continuam com metas15/30/50,duas classes,guardiões,corações,buffs e transições existentes. Sem novas mecânicas ou mudanças no level design.
- Limpeza por dependências Unity:93assets antigos sem referência removidos (20prefabs),com metas/pastas vazias;32arquivos candidatos preservados porque ainda usados. Catálogo atual:72prefabs,38do jogo e34originais externos. Templates atuais e cenas auxiliares mantidos;Generated não foi eliminado indiscriminadamente. Originais de áudio mantidos localmente;backups temporários/cópia de verificação/RAR duplicado removidos.
- Validação:compilação/referências,6habilidades por Animation Events,campanha das duas classes,áudio e build Windows64 com5cenas habilitadas PASS;0erros/11avisos conhecidos. Não houve avaliação visual/auditiva humana,execução do Player compilado ou medição de desempenho. [Relatórios](Maintenance/CP42Validation.md). GDD definitivo ainda não produzido.

## Planejado, sem considerar concluído

- Validação humana do percurso completo entre três cenas, das duas classes, leitura dos objetivos, ritmo do tutorial e composição visual do novo mapa.
- GDD final somente ao término do desenvolvimento; estas notas são insumos, não especificação de funcionalidades já entregues.

## Descartado ou explicitamente fora desta etapa

- Descartada rota que pula DungeonGuarnicao; usuário escolheu preservá-la entre tutorial e pátio.
- Não regenerar a masmorra manual a partir de sua planta inicial; não colocar decoração aleatória no centro para preencher espaço.
- Restrições históricas CP24–30 não adicionaram chefe; CP32 foi autorizado a reutilizar Mage como guardião final e acrescentar especiais aos três guardiões. Inventário,árvore de habilidades,novos modelos/mapas e dependências externas continuam fora desta etapa.
- Não alterar câmera aprovada ou assets originais KayKit. A preservação de composição/ordem de ondas era restrição histórica CP24–26; usuário autorizou substituí-las por combate contínuo no CP27.

## Evidências e limitações

Checkpoints CP15–20 documentam geração inicial e correções de interface/colisões. Usuário confirmou funcionamento após reparos; CP23 preserva sua cena e o NavMesh referenciado. CP21 valida fade em Edit Mode. CP22 documenta a planta antes da geração. CP24 integra a etapa seguinte: compilação2022.3.62f3, Edit Mode e Play Mode automatizado na cópia isolada;240 eliminações/24 escolhas/duas vitórias finais, persistência e reinício. Capturas do Pátio inspecionadas; não equivalem a teste humano do combate, FPS, input físico ou Player compilado. [Aplicação e testes manuais](LevelDesign/MapProgression.md); relatórios ProgressionChecks.md/ProgressionPlayChecks.md.
