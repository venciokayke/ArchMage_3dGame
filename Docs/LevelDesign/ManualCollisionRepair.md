# Colisao e navegacao apos edicoes manuais — CP18

Diagnostico real do snapshot salvo que foi inspecionado:10 BoxColliders nao acompanhavam mais o visual,27 FBXs de piso duplicados nao tinham collider proprio e4 caixas ficaram sem renderer. Exemplo: parede do salao com visual em Z16.44 e collider ainda em Z10.50. Alguns pisos novos tinham um collider num ancestral da Hierarchy, mas essa caixa cobria somente o piso original, nao os filhos duplicados. O NavMesh continuava sendo o da planta anterior.

O movimento normal do jogador usa CharacterController, portanto o bloqueio dele indica collider fisico; nao basta refazer o NavMesh. Os inimigos precisam tambem do bake atualizado. Os numeros acima pertencem ao snapshot testado; o usuario continuou editando o mapa depois dele.

## Aplicar na versao atual

1. Termine as edicoes, saia do Play, salve a cena e mantenha somente DungeonGuarnicao aberta.
2. Aguarde a compilacao. Se o comando ainda nao aparecer, use **Assets > Refresh**.
3. Execute **Tools > Underdog > Dungeon > Sync Colliders and Rebuild Navigation**.
4. Entre em Play e atravesse os trechos ampliados; teste os inimigos e projeteis.

O comando usa a cena atualmente aberta. Nao carrega a planta JSON nem reconstrui salas. Cria backup da cena/meta em `UserSettings/UnderdogBackups/Collision_*` antes de modificar e salva o resultado. Nao altera posicoes, rotacoes ou escalas dos modelos. Cria os dados de navegacao em uma pasta nova `Assets/Generated/DungeonManualNavigation*`, preservando o asset anterior. A operacao tem grupo Undo.

Sincroniza as caixas dos modulos de Walls/Floors/Corridors com o FBX correspondente, sem agregar varios pisos duplicados numa caixa gigante. FBXs extras recebem seu proprio collider; caixas de parede/piso sem visual sao desativadas, sem excluir GameObjects. Pisos KayKit usam plano nominal +0.05 e espessura0.15, respeitando escala/altura. Arcos novos usam MeshCollider para preservar o vao. Paredes novas entram na ocultacao de camera; modulos existentes mantem suas referencias de colisao/ocultacao.

CP19: a limpeza de caixas orfas tambem cobre Props e Architecture. Somente nomes de modulos reais do catalogo KayKit e sem MeshRenderer, inclusive inativos, sao tratados como removidos. Volumes customizados sem visual ficam preservados; props existentes nao sao reposicionados nem tem suas caixas recalculadas por esta extensao. No snapshot mais recente foram encontrados6 colliders de pilares/colunas removidos:2 em R4,2 em R8,1 em R7 e1 nos corredores. O teste nativo desativou os seis e reconstruiu o NavMesh, sem mover os modelos restantes. Resultado em RemovedPropsChecks.md.

CP20: props/arquitetura com visual deslocado mais de0.1m do centro da caixa tambem sao sincronizados, sem mover o modelo. Caso confirmado em R8:bau dourado movido paraZ33.42 mas caixa emZ28. O ajuste considera corpo e tampa juntos. Props alinhados mantem suas caixas existentes. Repetir o mesmo comando apos salvar a ultima cena. A porta terminal da R8 continua fechada e solida por projeto, sem transicao implementada. Ver R8Checks.md.

Reutiliza o bake nativo do DungeonGenerator, com bounds calculados dos colliders atuais, em vez de volume fixo da arena antiga. Configuracao Humanoid/raio0.45/altura2/degrau0.3/voxel0.1 preservada. WaveManager, quantidades, inimigos, magias e camera nao mudam.

## Cuidados

- Para mover/duplicar um modulo ja gerado, prefira selecionar seu objeto pai que contem o BoxCollider. Mover apenas o FBX nao arrasta a caixa do pai.
- Salve e refaca a sincronizacao/bake apos novas alteracoes. Nao execute Generate Planned Dungeon para atualizar navegacao: esse gerador usa a planta antiga e substituiria as edicoes manuais mediante confirmacao.
- Pisos devem ficar em Floors ou Corridors e paredes em Walls. Objetos fora de Dungeon ou modelos descompactados/customizados nao sao assumidos como modulos FBX KayKit. Caixas customizadas com renderer nao sao apagadas.
- O ajuste de caixas usa bounds. Rotacoes livres nao cardinais de modelos compridos e pisos inclinados precisam de revisao de collider; esta ferramenta foi validada para a masmorra plana com modulos trasladados e pisos horizontais.
- Se um corredor ficar realmente desconectado por frestas ou geometria, o bake nao inventa pisos nem move paredes para fecha-lo. Conferir com Physics Debugger e testar a rota real.

## Validacao executada

Compilacao nativa Unity2022.3.62f3 e DungeonCollisionChecks na copia isolada:PASS. Dez caixas corrigidas,27 pisos com apoio,4 orfaos desativados. Nenhum modelo movido/rotacionado/escalado. Local antigo da parede livre e nova posicao solida; CharacterController real atravessa a linha antiga e um Move8m para na nova parede. Piso novo sustenta raycast e possui NavMesh com caminho completo desde a entrada. Segunda execucao sem duplicar colliders.

O Editor principal e as novas edicoes do usuario nao foram sobrescritos. Aplicacao na ultima cena e teste humano ficam pelo comando acima, porque o usuario esta editando ativamente e nao ha controle remoto do Editor2022.3 via Pipeline. Resultado resumido em ManualCollisionChecks.md. O teste nao comprova balanceamento ou todas as rotas das edicoes feitas depois do snapshot.
