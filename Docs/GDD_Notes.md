# Underdog 3D — notas para o GDD

Registro de trabalho, não é o GDD final. Atualizar os estados com evidências nos checkpoints de DESENVOLVIMENTO.md. Data: 23/11/2026.

## Implementado antes desta etapa

- Roguelite de sobrevivência 3D, Unity 2022.3.62f3, URP, Cinemachine; fantasia medieval low poly com KayKit. Identidade dark fantasy, azul/roxo para magia, dourado na interface.
- Duas classes: Mago à distância e Guerreiro corpo a corpo, três ataques por classe, mira independente pelo mouse, WASD, dash no Shift, corrida com Ctrl/fôlego. Animações sincronizadas por eventos; proteção contra dano/disparo duplicado.
- Skeleton Warrior, Rogue e Mage; ataques básicos e especiais, inclusive investida com aviso de trajetória. Não confundir esses comportamentos com a expansão completa de IA coletiva anteriormente proposta.
- Cinco ondas por encontro: 4 básicos; 4 básicos/2 rápidos; 4 básicos/2 rápidos/2 distantes; 4 básicos/4 rápidos/2 distantes; 5 básicos/4 rápidos/3 distantes. Total: 40 inimigos. Composição aprovada, não alterar nesta etapa.
- Quatro escolhas de buffs por encontro, entre ondas 1–4. Aviso de conclusão, bloqueio inicial e soltura de entradas, escolha destacada e confirmação explícita; contagem de 3s para retomar. Limites de acúmulo preservados.
- Menu 3D, seleção de classe, HUD, pausa, configurações, derrota/vitória e reinício existentes. Câmera de gameplay aprovada: preservar rotação, lente, seguimento e mira.
- UnderdogSurvival: arena modular original, aproximadamente 40 × 40m. DungeonGuarnicao: masmorra de sete ambientes principais e corredores, planta inicial aproximadamente 70 × 68m. Usuário ampliou passagens e retirou obstáculos; a cena salva manualmente é a referência atual, não regenerar a planta antiga sobre ela.
- Catálogo real: 211 modelos, KayKit Dungeon Pack 1.1 FREE. Nome comercial citado anteriormente como Dungeon Remastered não corresponde à pasta efetivamente encontrada. Caminhos, GUIDs e bounds: [KayKitCatalog.csv](LevelDesign/KayKitCatalog.csv).

## Decisões aprovadas nesta etapa — implementação em andamento

- Ordem confirmada pelo usuário: **UnderdogSurvival (tutorial) → DungeonGuarnicao (edição manual atual) → novo mapa aberto**.
- Tutorial integrado à arena existente: ensinar controles e combate; ao concluir o encontro, recolher chave e usar porta. Sem novo mapa de tutorial ou substituição do combate existente.
- Chave e porta são objetivos após limpar as ondas. Concluir uma fase intermediária deve liberar exploração, não encerrar a partida. Vitória final somente no último mapa.
- Preservar classe e atributos/buffs da mesma partida entre mapas. Reiniciar/voltar ao menu começa uma partida limpa. Não implementar inventário para transportar uma chave de fase.
- Novo mapa: **Pátio das Ruínas**, aproximadamente 60 × 52m de piso. Espaço central 32 × 28m, alas abertas e conexões largas; obstáculos agrupados nas margens. Menos compartimentação que DungeonGuarnicao.
- Desaparecimento e reaparecimento da arquitetura em transição gradual de cerca de 0,3s. Somente visual: paredes continuam sólidas e o NavMesh não muda.

## Plantas e dimensões

| Mapa | Referência | Dimensões | Estado |
|---|---|---|---|
| Tutorial UnderdogSurvival | Assets/Scenes/UnderdogSurvival.unity | ~40 × 40m | Arena existente; tutorial/porta em implementação |
| DungeonGuarnicao | [planta inicial](LevelDesign/DungeonPlan.svg), [JSON inicial](LevelDesign/DungeonPlan.json), cena manual atual | ~70 × 68m originalmente; ampliações manuais posteriores | Implementada e editada pelo usuário; preservar |
| Pátio das Ruínas | [planta](LevelDesign/CourtyardPlan.svg), [dados](LevelDesign/CourtyardPlan.json), [decisões](LevelDesign/CourtyardDesign.md) | 60 × 52m, centro 32 × 28m | Planejado antes de gerar |

## Planejado, sem considerar concluído

- Validação humana do percurso completo entre três cenas, das duas classes, leitura dos objetivos, ritmo do tutorial e composição visual do novo mapa.
- GDD final somente ao término do desenvolvimento; estas notas são insumos, não especificação de funcionalidades já entregues.

## Descartado ou explicitamente fora desta etapa

- Descartada rota que pula DungeonGuarnicao; usuário escolheu preservá-la entre tutorial e pátio.
- Não regenerar a masmorra manual a partir de sua planta inicial; não colocar decoração aleatória no centro para preencher espaço.
- Não adicionar chefe, inventário, árvore de habilidades, novos inimigos, novas habilidades ou dependências externas para esta integração.
- Não alterar câmera aprovada, composição/ordem das cinco ondas nem assets originais KayKit.

## Evidências e limitações

Checkpoints CP15–20 documentam geração inicial e correções de interface/colisões. Usuário confirmou funcionamento após reparos. Compilação e verificações automatizadas não comprovam qualidade visual, desempenho ou balanceamento em Play Mode humano. Atualizar esta seção após concluir os novos checkpoints.
