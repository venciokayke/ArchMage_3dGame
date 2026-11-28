# Abrir e testar a Masmorra da Guarnição

## Cena pronta

Abra `Assets/Scenes/DungeonGuarnicao.unity` e entre em **Play**. A partida inicia automaticamente, o HUD aparece e movimento/mira ficam disponíveis; a primeira onda mantém o intervalo inicial existente. Não é necessário passar pelo menu principal nem clicar em Iniciar. Dê foco à janela Game para usar WASD. A cena reaproveita jogador, câmera, interface, inimigos, habilidades e cinco ondas da arena original. Ela é um mapa independente de teste; a seleção normal do menu continua apontando para a arena aprovada.

Correção CP17: o gerador antigo arquivava `GameInterface` em `SourceArena_Disabled`, porque procurava um Canvas que só é criado em runtime. Isso impedia HUD/início automático e mantinha comandos desativados. O gerador agora preserva o componente de interface e valida sua ativação. A cena entregue foi reparada sem reconstruir o mapa. Para reparar uma cópia local antiga, saia do Play, abra somente DungeonGuarnicao salva e execute **Tools → Underdog → Dungeon → Repair Dungeon Interface**; o comando cria backup antes de retirar apenas a interface do grupo arquivado. Não ative `SourceArena_Disabled` inteiro.

**Edições manuais posteriores:** para atualizar paredes, pisos e navegação sem reconstruir o mapa, salve a cena e use **Tools → Underdog → Dungeon → Sync Colliders and Rebuild Navigation**. Consulte `ManualCollisionRepair.md`. O gerador da planta continua representando o layout CP16; ele não incorpora automaticamente as suas alterações manuais.

Para testar a seleção das duas classes manualmente sem regravar o menu original:

1. Adicione `DungeonGuarnicao.unity` às cenas habilitadas em **File → Build Settings**. Não precisa mudar a primeira cena.
2. Abra `MainMenu`. No `MenuFlow` (`GameFlow`), troque temporariamente **Definicao** pelo novo `DungeonGameDefinition.asset` da pasta registrada em `DungeonBuildReport.md`.
3. **Não salve MainMenu**. Entre em Play, selecione Mago ou Guerreiro e inicie. Esse GameDefinition é uma cópia: o original permanece intacto.
4. Ao terminar, saia do Play e reabra MainMenu descartando apenas essa alteração de teste; remova a entrada de Build Settings caso não vá incluí-la no build. Para tornar o novo destino permanente, faça isso posteriormente como uma alteração deliberada de integração.

Não há chaves, chefe ou transição funcional entre fases nesta entrega. A porta norte integra o cenário e tem collider; é o ponto arquitetônico preparado para a próxima etapa.

## Reconstruir com segurança

Unity **2022.3.62f3**, URP existente; nenhum pacote novo necessário.

1. Abra somente `UnderdogSurvival`, salva e fora de Play Mode.
2. **Tools → Underdog → Dungeon → 1 - Export Asset Catalog** mede novamente os assets pelo AssetDatabase (somente se desejar atualizar o levantamento).
3. **2 - Validate and Export Floor Plan** valida o JSON e atualiza o SVG. Examine `DungeonPlan.svg`/`DungeonDesign.md` antes de reconstruir.
4. **3 - Generate Planned Dungeon** copia a origem e monta a planta. Se o destino já existir, exige confirmação; cria backup de cena e meta em `UserSettings/UnderdogBackups/` (ignorado pelo Git e durável entre sessões). Materiais e NavMesh ficam em uma pasta nova de `Assets/Generated/DungeonGuarnicao_v1*`, sem sobrescrever os anteriores.
5. **4 - Check Planned Dungeon (Edit Mode)** verifica a nova cena. Salve qualquer outra cena aberta antes desse comando.

O gerador exporta novamente o SVG antes da montagem. Não altera SampleScene, MainMenu, a arena de origem, prefabs KayKit ou Build Settings. Não salve a cópia `SourceArena_Disabled` sobre a arena antiga: ela é apenas o conteúdo original recuperável, desativado na nova cena.

Batch: `DungeonGenerator.GenerateBatch` recusa um destino existente, salvo uso explícito de `-underdog-confirm-replace`, que também exige backup. `DungeonChecks.Capture` gera capturas sem salvar a câmera alterada para fotografar as salas. `DungeonPlayChecks.Run` é exclusivo de batch e encerra o Editor ao terminar; usa classes/GameFlow reais, entradas simuladas e relógio acelerado. Seu backup de Build Settings fica em `UserSettings/UnderdogBackups/BuildSettingsBeforeDungeonPlay.asset`; em encerramento anormal, restaurar esse arquivo antes de continuar.

## Inspector e organização

- `Dungeon/ArenaNavigation`: dados assados novos. Não habilitar simultaneamente o componente antigo, arquivado/desativado. Não precisa adicionar NavMeshSurface ou bake manual.
- `Dungeon/DungeonSpawnDirector`: pontos aprovados, WaveManager e Camera já conectados. Intervalo0.8s, distância máxima14m, caminho máximo24m; o raio real também respeita a menor detecção dos três prefabs. O WaveManager mantém sua distância segura6m e a checagem de colisão.
- `Main Camera/DungeonVisibility`: módulos arquitetônicos já conectados. Intervalo0.06s, raio0.6m. Oculta renderers, nunca colliders; usa o jogador atual do WaveManager, incluindo a troca para Guerreiro.
- Hierarchy: `Dungeon/{Floors,Walls,Corridors,Architecture,Props,Lighting,SpawnPoints,Interactables}`, com subgrupos por sala. Não gerar outros jogadores/câmeras/gerenciadores.
- Luzes locais não têm sombras; somente a directional tem sombras suaves. A configuração URP do projeto continua limitando o número de luzes por objeto.

Para alterar o layout, editar primeiro `DungeonPlan.json`, atualizar `DungeonDesign.md`, exportar/revisar o SVG e só então regenerar. Não mover peças aleatoriamente para resolver um problema de encaixe: registrar a alteração na planta.

## O que verificar pessoalmente

- Percorrer entrada, guarnição, salão central, depósito, ritual, cripta e salão final; experimentar todos os retornos e curvas.
- Com ambas as classes: WASD, Sprint/Stamina, dash contra paredes/pilares, mira pelo mouse e três ataques perto dos arcos.
- Knockback, investida Rogue e projéteis rápidos perto de obstáculos e portas.
- Magos mantendo distância, grupos15–25 e perseguidores atravessando conexões; nenhum inimigo distante/inacessível impedindo o fim da onda.
- Cinco ondas, quatro escolhas de buffs, pause, derrota/reinício e vitória; parar em corredores para verificar que sempre surgem inimigos locais.
- Paredes desaparecendo somente quando obstruem a visão e reaparecendo depois, sem permitir atravessá-las.
- Legibilidade da luz fria/quente, estandartes, bordas e ausência de frestas no hardware alvo. Medir FPS com Profiler; as capturas e os testes de caminho não medem desempenho.

Resultados automatizados em `DungeonChecks.md` e `DungeonPlayChecks.md`; contagens e spawns em `DungeonBuildReport.md`. Capturas são referências de composição, não aprovação humana final.
