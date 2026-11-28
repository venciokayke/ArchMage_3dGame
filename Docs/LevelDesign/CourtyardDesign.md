# Pátio das Ruínas — planejamento anterior à montagem

Terceiro mapa da partida: tutorial UnderdogSurvival → DungeonGuarnicao manual → Pátio das Ruínas. Mais aberto, sem repetir a masmorra compartimentada. Planta determinística em CourtyardPlan.json; exportação para CourtyardPlan.svg via AssetDatabase, antes de gerar a cena.

Área de piso: X -30…30, Z -26…26, envelope 60 × 52m. Seis setores unidos, não seis salas fechadas. Piso Y=0. Não existem corredores estreitos: conexões de 20–28m ao pátio, passagem secundária de 8m entre ruínas e depósito. Rota P1→P2→P5 e rotas laterais P2→P3→P6→P5 e P2→P4. BFS da grade de 2m deve alcançar todas as células antes da montagem; depois, NavMesh e testes físicos.

| Setor | Dimensões | Composição e modelos |
|---|---|---|
| P1 Entrada aberta | 20 × 12m | Chegada em (0,-21), arco wall_doorway_sides, dois pillar_decorated recuados nas laterais. Luz quente de orientação. |
| P2 Pátio central | 32 × 28m | Grande clareira de combate. Piso floor_tile_large com faixa central floor_tile_big_grate; quatro pillar nas extremidades, centro sem props. |
| P3 Ala da guarnição | 14 × 28m | table_long_decorated_C e chest_gold junto ao limite oeste; uso lógico como antiga guarnição, mantendo circulação interior ampla. |
| P4 Terraço arcano | 14 × 28m | Faixa de floor_dirt_large nas bordas, dois pillar_decorated e column no limite leste. Luz fria, nenhum obstáculo no eixo de combate. |
| P5 Santuário em ruínas | 24 × 12m | Dois rubble_half reduzidos nas bordas, dois pilares laterais, piso quebrado A/B no perímetro. Luz dourada; sem chefe ou saída para quarta fase. |
| P6 Antigo depósito | 14 × 8m | chest_gold e column nas margens; conexão alternativa ampla entre ala oeste e santuário. |

17 props/estruturas explícitos no JSON; arco e tochas calculados deterministicamente nas margens. Não usar sorteio. Pisos de 4m/2m conforme encaixe e bounds reais. Paredes somente no perímetro da união, sem paredes entre setores. Acabamentos de canto com wall_corner_small. Módulos de parede de 4m e 2m, altura 4m, com ocultação gradual; não baixar colliders ou mudar câmera.

Spawns candidatos na grade 4m, pelo menos 2m dentro do piso; excluir colisão e exigir caminho completo desde entrada. DungeonSpawnDirector escolhe vizinhança conectada do jogador, preservando distância segura e limites de detecção dos inimigos. Cinco ondas/composição/buffs existentes sem alteração. Vitória ao concluir a quinta onda neste último mapa.

Iluminação: directional suave com sombras, ambiente frio legível, pontos quentes no perímetro e acento frio na ala arcana. Limitar luzes locais sem sombras; nenhum teto opaco. Materiais URP derivados da textura original, sem modificar KayKit. Câmera/classe/WaveManager da cópia segura da arena são reutilizados.

Navegação nativa existente (ArenaNavigation/DungeonGenerator.BakeNavigation), raio 0,45m, altura 2m, voxel 0,1m. Não instalar pacote, não substituir IA. Testar conexões amplas, caminho alternativo, pilares, spawns de borda, mira/dash/projéteis, recuo dos Mages e investida dos Rogues.

Limitação de autoria: planejamento estabelece composição e medidas; compilação e BFS não comprovam beleza ou diversão. Capturas e validação humana em Game continuam necessárias. A cena manual DungeonGuarnicao não é reconstruída por este gerador.
