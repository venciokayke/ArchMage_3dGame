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
- A mesma composição de cinco ondas e quatro novas escolhas de buffs por mapa.12 escolhas numa partida completa, com limites de acúmulo globais existentes. Estado Explorando permite percorrer o mapa limpo até a saída, inclusive pausar.
- Classe, vida atual/máxima e buffs transportados em memória para o próximo mapa. Recalcular sobre base limpa evita multiplicar atributos por frame/por carregamento. Sem cura automática de vida; cooldowns/fôlego são inicializados na nova cena. Chave local da fase, sem inventário.
- Reinício pelo menu da partida retorna ao tutorial mantendo classe e limpando atributos; abertura direta para depuração usa como origem a primeira cena aberta. Voltar ao menu limpa a partida e permite trocar classe.
- Ferramenta Prepare Tutorial and Map Progression faz backups, integração idempotente e Build Settings. **Aplicação nas duas cenas do Editor principal pendente pelo usuário**: não copiar cenas preparadas na verificação sobre a dungeon manual aberta. A nova cena PatioRuinas já está no projeto.
- Snapshot documental da dungeon manual aprovado: piso70×68m,346 colliders de piso ativos,141 pontos de spawn existentes; [planta atual aproximada](LevelDesign/DungeonManualSnapshot.svg). Não é entrada para regeneração nem substituto do NavMesh.

## Plantas e dimensões

| Mapa | Referência | Dimensões | Estado |
|---|---|---|---|
| Tutorial UnderdogSurvival | Assets/Scenes/UnderdogSurvival.unity | ~40 × 40m | Arena existente; aplicar ferramenta para tutorial/porta |
| DungeonGuarnicao | [planta manual atual](LevelDesign/DungeonManualSnapshot.svg), [medidas](LevelDesign/DungeonManualSnapshot.md), [JSON inicial](LevelDesign/DungeonPlan.json) | 70 × 68m de envelope atual | Implementada/editada pelo usuário; aplicar somente ligação de saída |
| Pátio das Ruínas | [planta](LevelDesign/CourtyardPlan.svg), [dados](LevelDesign/CourtyardPlan.json), [decisões](LevelDesign/CourtyardDesign.md) | 60 × 52m, centro 32 × 28m | Gerado após planejamento, cena PatioRuinas.unity |

## Planejado, sem considerar concluído

### Revisão de ritmo e combate — CP25/26 (24/11/2026)

Esta revisão substitui as regras CP24 de cinco ondas iguais por mapa e jogador imóvel durante countdown.

- Implementado em scripts/ferramenta CP25: tutorial1 onda de4 Warrior; dungeon5 ondas (5/6/8/11/13 inimigos); Pátio5 ondas (10/13/16/18/21).125 inimigos por partida. Quantidades/composição editáveis no Inspector após migração.
- Tutorial ensina escolher/confirmar uma melhoria ao final de sua onda antes de liberar chave. Nove escolhas por partida (1 tutorial+4 dungeon+4 Pátio).
- Confirmar libera comandos imediatamente, mantendo bloqueio do clique antigo até soltura. Countdown3s controla apenas chegada de inimigos. Sem nova trava no final do countdown; pausa manual suspende o relógio.
- Aplicação nas cenas do Editor principal via Gameplay/Prepare Waves and Combat Upgrades, com backup e migração idempotente. Mapas/câmeras permanecem.
- Planejado para CP26: corações aleatórios de cura e buff do Mago com dois tiros normais seguidos de um explosivo. Não considerar entregue antes de integração e testes.

- Validação humana do percurso completo entre três cenas, das duas classes, leitura dos objetivos, ritmo do tutorial e composição visual do novo mapa.
- GDD final somente ao término do desenvolvimento; estas notas são insumos, não especificação de funcionalidades já entregues.

## Descartado ou explicitamente fora desta etapa

- Descartada rota que pula DungeonGuarnicao; usuário escolheu preservá-la entre tutorial e pátio.
- Não regenerar a masmorra manual a partir de sua planta inicial; não colocar decoração aleatória no centro para preencher espaço.
- Não adicionar chefe, inventário, árvore de habilidades, novos inimigos, novas habilidades ou dependências externas para esta integração.
- Não alterar câmera aprovada, composição/ordem das cinco ondas nem assets originais KayKit.

## Evidências e limitações

Checkpoints CP15–20 documentam geração inicial e correções de interface/colisões. Usuário confirmou funcionamento após reparos; CP23 preserva sua cena e o NavMesh referenciado. CP21 valida fade em Edit Mode. CP22 documenta a planta antes da geração. CP24 integra a etapa seguinte: compilação2022.3.62f3, Edit Mode e Play Mode automatizado na cópia isolada;240 eliminações/24 escolhas/duas vitórias finais, persistência e reinício. Capturas do Pátio inspecionadas; não equivalem a teste humano do combate, FPS, input físico ou Player compilado. [Aplicação e testes manuais](LevelDesign/MapProgression.md); relatórios ProgressionChecks.md/ProgressionPlayChecks.md.
