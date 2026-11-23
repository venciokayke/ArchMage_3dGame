# Arquivos da etapa CP21–24

## Scripts existentes modificados

- Assets/Scripts/Game/DungeonVisibility.cs — fade reversível com materiais temporários URP.
- Assets/Scripts/Game/GameFlow.cs — passagem entre cenas e preservação/limpeza de atributos da partida.
- Assets/Scripts/Game/WaveManager.cs — Explorar/chave após encontros intermediários, mantendo ondas.
- Assets/Scripts/Game/PlayerBuffs.cs — exportar/restaurar acúmulos sobre a base limpa.
- Assets/Scripts/Game/GameInterface.cs — dicas/objetivos e pausa na exploração, estilo existente.
- Assets/Scripts/Combat/Vida.cs — restaurar vida atual na passagem sem dano/cura/eventos artificiais.
- Assets/Editor/DungeonGenerator.cs — reutilização do mesmo construtor/bake para outra planta, sem reconstruir a dungeon manual; verificação de portais ignora o próprio jogador.
- Assets/Tests/Editor/DungeonChecks.cs — aguardar fade antes de exigir ocultação completa.
- Assets/Tests/Editor/DungeonPlayChecks.cs — reconhecer conclusão intermediária Explorar.

## Scripts criados, com metas

- Assets/Scripts/Game/LevelExit.cs — tutorial, chave e interação E da porta.
- Assets/Editor/CourtyardLayout.cs — validação/exportação da planta e catálogo real.
- Assets/Editor/MapProgressionSetup.cs — gerar pátio e preparar cenas existentes com backup/confirmação.
- Assets/Tests/Editor/DungeonFadeChecks.cs — alpha, reversão, originais, collider e restauração.
- Assets/Tests/Editor/MapProgressionChecks.cs — integração/idempotência/navegação/preservação e exportações documentais.
- Assets/Tests/Editor/MapProgressionPlayChecks.cs — partidas reais entre três cenas, ambas as classes e reinício.

## Cena e assets

- Assets/Scenes/PatioRuinas.unity/meta — nova cena gerada pelas APIs Unity, jogador/câmera/ondas/interface reaproveitados.
- Assets/Generated/PatioRuinas_v1 1 (+meta) — DungeonStone.mat, DungeonNavigation.asset e DungeonGameDefinition.asset, com metas.
- Assets/Scenes/DungeonGuarnicao.unity — somente edição manual do usuário preservada no CP23, sem regeneração.
- Assets/Generated/DungeonManualNavigation 2 (+meta) — NavMesh manual efetivamente referenciado, preservado no CP23.

A ferramenta **ao ser aplicada no Editor principal** adiciona configuração a UnderdogSurvival/DungeonGuarnicao, atualiza Build Settings e cria Assets/Generated/MapProgression (material/novo NavMesh do tutorial). Esses arquivos não foram substituídos pela cópia de testes. MainMenu e câmera do menu não foram modificados. Backups temporários e NavMesh manuais antigos não foram adicionados aos commits.

## Documentação e imagens

- DESENVOLVIMENTO.md, Docs/GDD_Notes.md.
- Docs/LevelDesign/CourtyardPlan.json/svg, CourtyardDesign.md, CourtyardAssets.md, CourtyardBuildReport.md.
- Docs/LevelDesign/DungeonManualSnapshot.svg/md.
- Docs/LevelDesign/MapProgression.md, este arquivo, ProgressionChecks.md, ProgressionPlayChecks.md.
- Docs/LevelDesign/Captures/CourtyardOverview.png, CourtyardEntry.png, CourtyardCenter.png, CourtyardRuins.png.
