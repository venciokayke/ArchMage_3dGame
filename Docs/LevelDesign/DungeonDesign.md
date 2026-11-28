# Masmorra da Guarnição — plano obrigatório v1

Direção: masmorra medieval low poly, pedra fria, guarnição abandonada, arquivo e cripta. Luz quente marca as rotas; azul/violeta identifica a câmara ritual. Paleta de iluminação: pedra cinza-azulada #677B91, sombra #202839, âmbar #FFB46B, pergaminho #D9C69B, ritual #8A89FF, saída #FFD78B. Preservar a textura original KayKit e as cores dos personagens.

## Fontes e geometria

Levantamento executado com AssetDatabase, instanciação em PreviewScene e Renderer.bounds, Unity **2022.3.62f3**: **211 modelos**. Ver `KayKitCatalog.md`, CSV e JSON para caminhos, GUIDs, centros e dimensões reais. A pasta efetivamente disponível é `Assets/Assets_Externos/KayKit_Dungeon_Pack_1.1_FREE/Assets/fbx(unity)`, não um pacote identificado como Remastered.

`DungeonPlan.json` é a fonte única: salas, retângulos de conexão, decoração, portais e spawn do jogador. O gerador não sorteia topologia nem decoração. `DungeonPlan.svg` é uma vista dessa mesma fonte, exportada **antes** de gerar a cena. Coordenadas X/Z; norte = +Z; piso em Y=0. A grade é de 2m, compatível com pisos pequenos e paredes half de 2m. Ocupação total aproximada: **70 × 68m**, X=-36…34 e Z=-30…38, sem contar espessura exterior das paredes. A extensão resulta das salas e conexões, não de uma grande arena vazia.

## Salas e módulos por função

| ID | Ambiente | Limites X / Z | Dimensão | Composição e módulos |
|---|---|---|---|---|
| R1 | Entrada | -12…0 / -30…-20 | 12×10m | Pedra organizada, `pillar_decorated`, portal terminal `wall_doorway`, duas tochas, `crates_stacked` e `barrel_small_stack` nas margens. Jogador (-6,0.08,-26). |
| R2 | Corredor da guarnição e galerias | Retângulos C01…C15 no JSON | 6m de largura | Curva real entre R1 e R3, bifurcação para R4/R5, retorno pelas rotas norte e leste; `wall_half`, `wall`, `wall_cracked`, `wall_corner_small`, `column`, tochas em intervalos definidos. |
| R3 | Antiga guarnição | -36…-20 / -10…4 | 16×14m | Quatro pilares, mesa de guardas `table_long_decorated_A`, cadeira, `sword_shield`, barril e caixas. Móveis laterais, centro livre. |
| R4 | Salão central | -10…10 / -8…10 | 20×18m | Seis pilares simétricos (X=±7), corredor central livre; estandartes azuis, baú e mesa pequena nas laterais. Piso de pedra com borda quebrada sutil e quatro módulos de grade no centro. Quatro eixos de circulação. |
| R5 | Depósito/arquivo | 20…34 / -16…-4 | 14×12m | `shelves` com objetos do pacote, `table_long_decorated_C`, caixas, barril decorado e baú; rotas pelo oeste/sul e retorno ao ritual pelo norte. Luz âmbar mais baixa. |
| R6 | Câmara ritual | 20…34 / 4…22 | 14×18m | Quatro pilares, `table_small_decorated_A`, `candle_triple`, estandarte azul; luz fria central, poeira sutil; mesa central compacta com circulação de ambos os lados. Sem mecânica de ritual. |
| R7 | Galeria em ruínas | -34…-18 / 18…30 | 16×12m | `rubble_half` reduzido em duas margens, mesa quebrada, escudo quebrado, pilar. Piso quebrado A/B e motivos de caveira existentes, sem ossos/caveiras externas. Conecta guarnição, salão central e final. |
| R8 | Salão final | -4…16 / 24…38 | 20×14m | Seis pilares, estandartes dourados, `chest_gold`, entrada monumental e `wall_doorway` no limite norte com luz de saída. Porta é cenário terminal preparado para etapa futura; não teletransporta e não há chefe/chave nova. |

58 elementos de decoração/estrutura têm coordenadas e escalas explícitas no JSON (inclui pilares). Arcos: sete passagens abertas, duas portas terminais; suportes dos arcos são colisão de malha, não caixas que fecham o vão. As contagens finais de piso, perímetro, acabamentos, luzes e spawns são exportadas em `DungeonBuildReport.md` após o bake.

Revisão de clearance após medição física: os dois pilares da fileira intermediária do salão central foram deslocados de Z=1 para Z=3, mantendo X=±7 e a simetria lateral. O bound real de `pillar_decorated` tem largura maior que `pillar`; a fileira anterior alcançava o fim da passagem oeste com a cápsula do jogador. A correção está no JSON/SVG antes da reconstrução, sem sorteio ou mudança de topologia.

Revisão de conexão: a câmara ritual foi estendida ao sul de Z=8 para Z=4 (agora14×18m). A primeira planta tinha apenas2m de interseção com o corredor oeste e o arco não cabia integralmente. A interseção agora tem6m, mantendo a rede de conexões. São666 células na planta revisada. O bake passa a testar também cada portal individualmente, pois a existência de rotas alternativas poderia mascarar uma abertura inadequada.

Revisão visual das capturas: estandartes montados nas faces internas dos pilares em Y=1.1m, em vez de apoiados no chão; escudo da guarnição montado junto ao pilar. Centro do salão com quatro módulos `floor_tile_big_grate` de4m, em lugar do remendo de terra. Ritual usa a mesa decorada A e uma luz fria central. Todas as coordenadas estão no JSON antes de reconstruir; não se usa decoração aleatória.

## Conexões

R1 → C01/C02 → R3; C01 → R4; C05 → R5. R3 → R4 pelo corredor oeste; R3 → R7 pela galeria noroeste. R4 → R5, R6, R7 e R8. R5 → R6 pela passagem leste. R6 → R8 pela curva nordeste. R7 → R8 pela galeria norte. Há duas rotas de retorno principais: R3–R4–R7 e R4–R5–R6; uma terceira conexão leva R6–R8–R4. As portas terminais não bloqueiam nenhuma conexão interna.

Cada trecho está no JSON com origem e extensão; interseções de retângulos formam **união** de piso, sem paredes internas acidentais ou pisos sobrepostos. Não construir paredes separadamente por sala: extrair o perímetro da união. Arcos decorativos atravessam as conexões planejadas e preservam vão livre adequado. Não inserir tetos opacos sobre trajetos de gameplay.

## Regra de construção e acabamento

- Piso de 4×4m nos trechos onde cabe integralmente; complementos de 2×2m nos encaixes e faixas. Sem deformar os pisos. `floor_tile_small_broken_A/B` são planos; motivos altos ficam somente em margens. Textura original aplicada por material URP derivado, sem editar FBX/material KayKit.
- Piso contínuo Y=0, colliders planos de 0.15m; correção do topo nominal do FBX em -0.05m, não alinhamento pelo ponto mais alto de uma pedra decorativa.
- Paredes de 4m/2m de comprimento e 4m de altura, alinhadas pelo bound; variações cracked e pilares quebram trechos longos. Cantos de pedra completam vértices convexos; nenhum objeto espalhado aleatoriamente.
- Decoração em agrupamentos fixos por função. Manter no mínimo 4m úteis nas rotas principais de 6m, além de clareiras centrais. Sem pilhas no meio das portas.
- Uma directional com sombras suaves para dar volume; luzes locais sem sombras, alcance curto e influência limitada. Ambiente gradiente suave; leitura do combate prioritária. Não alterar pipeline, câmera ou exposição globais do jogo original.
- Ocultar temporariamente renderers dos módulos arquitetônicos entre câmera e personagem ou encostados na esfera de visibilidade; colliders e NavMesh permanecem sólidos. Restaurar ao sair do caminho visual/desativar; o componente também funciona com tempo pausado. Mira atual projeta mouse em plano horizontal e continua independente da geometria visual.

## Navegação e ondas

Reaproveitar **ArenaNavigation** e o bake nativo `NavMeshBuilder.BuildNavMeshData` já usado em SurvivalGameSetup. Sem instalar pacote ou substituir a IA. Humanoid type 0, raio 0.45m, altura 2m, degrau 0.3m, voxel 0.1m. Bake coleta colliders só de Dungeon; marca paredes/props/arquitetura como Not Walkable. Nenhuma ponte/off-mesh link é necessária neste layout plano.

Pontos candidatos ficam numa grade de 4m, com vizinhança cardinal completa de piso de 2m. Isso recua os candidatos das paredes e evita corredores estreitos; no bake, excluir sobreposição com props e validar caminho completo até a entrada. O SVG mostra os **candidatos**; relatório registra os efetivamente aprovados.

Como a masmorra é maior que a arena, um componente exclusivo da nova cena restringe os spawns do WaveManager a pontos locais conectados: distância segura existente (6m), raio de detecção dos prefabs e limite de comprimento de caminho. Primeiro tenta posições fora do campo de visão; se não houver, permite pontos seguros visíveis para não bloquear ondas. Atualizar em intervalo, não recalcular todos os caminhos a cada frame. Não alterar quantidade, composição, cooldown, buffs ou ordem das cinco ondas. Prefabs originais permanecem intactos.

## Segurança e validação

Copiar a cena UnderdogSurvival com EditorSceneManager; preservar jogador, referências, UI, WaveManager, GameFlow e câmera. Abrir a cópia em modo Single para que colliders da origem não interfiram nos testes físicos. Desativar geometria/Navigation anteriores **somente na cópia**; manter recuperáveis em SourceArena_Disabled. Gerar numa cena temporária, validar e só então salvar `Assets/Scenes/DungeonGuarnicao.unity`. Nunca sobrescrever destino automaticamente: Editor pede confirmação e cria backup durável em `UserSettings/UnderdogBackups`, fora dos commits. Batch exige o argumento explícito `-underdog-confirm-replace` para substituir. Materiais/NavMesh novos em uma pasta de geração própria; originais e MainMenu não são alterados. Sem alteração automática de Build Settings ou destino de Jogar.

Validações: flood fill das células antes da geração; todos os ambientes e candidatos aprovados com PathComplete depois do bake; nenhuma referência de script ausente; colisão física das paredes/props; câmera serializada idêntica à origem; cinco ondas idênticas à origem. Guardar assinatura do JSON e contagens no relatório. Repetir a geração com a mesma fonte mantém posições/layout; GUIDs de pastas novas não fazem parte da identidade geométrica.

Testes visuais/humanos obrigatórios: percorrer todas as rotas com Mago e Guerreiro, mira/dash em curvas, ocultação de paredes, visibilidade de inimigos/projéteis, investidas/knockback perto das portas, grupos mistos, cinco ondas e desempenho no hardware alvo. Compilação ou bake não equivalem a esses testes.

Referências técnicas consultadas: skills `art-direction.md`, `scene-lighting.md`, `navigation-system.md`; APIs oficiais [BuildNavMeshData 2022.3](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/AI.NavMeshBuilder.BuildNavMeshData.html) e [PrefabUtility.InstantiatePrefab 2022.3](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/PrefabUtility.InstantiatePrefab.html).
