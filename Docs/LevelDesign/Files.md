# Arquivos desta etapa

Novos scripts (todos acompanhados de `.meta`):

- `Assets/Editor/DungeonAssetCatalog.cs`: catálogo de modelos importados, GUIDs e bounds reais.
- `Assets/Editor/DungeonLayout.cs`: leitura da planta, validação de conectividade, candidatos a spawn e exportação SVG.
- `Assets/Editor/DungeonGenerator.cs`: cópia segura, montagem modular, material URP derivado, bake, ligação dos componentes e relatório.
- `Assets/Scripts/Game/DungeonSpawnDirector.cs`: restringe os pontos do WaveManager ao entorno conectado do jogador, sem alterar ondas.
- `Assets/Scripts/Game/DungeonVisibility.cs`: oculta/restaura renderers arquitetônicos obstrutivos, preservando colisões.
- `Assets/Tests/Editor/DungeonChecks.cs`: cobertura de navegação/spawn, portais, paredes, ocultação e capturas.
- `Assets/Tests/Editor/DungeonPlayChecks.cs`: integração de classes/colisões/grupo/ondas em batch Play Mode, com restauração de Build Settings.

Cena nova: `Assets/Scenes/DungeonGuarnicao.unity` e seu meta.

Assets derivados finais em `Assets/Generated/DungeonGuarnicao_v1 5/`: `DungeonStone.mat`, `DungeonNavigation.asset`, `DungeonGameDefinition.asset`, com seus metas e meta da pasta. Os modelos continuam referenciando os FBXs originais; não foram duplicados ou modificados. Rascunhos intermediários e backups não pertencem ao commit.

Documentação: `DESENVOLVIMENTO.md` atualizado; novos arquivos em `Docs/LevelDesign/`: catálogo MD/CSV/JSON, `DungeonPlan.json`, `DungeonPlan.svg`, `DungeonDesign.md`, `DungeonBuildReport.md`, `DungeonChecks.md`, `DungeonPlayChecks.md`, `README.md`, este inventário e oito capturas PNG (`Overview`, `R1`, `R3`, `R4`, `R5`, `R6`, `R7`, `R8`).

Nenhuma alteração nos scripts existentes de gameplay, no MainMenu, em UnderdogSurvival, nas classes, nos prefabs originais, nos pacotes ou na versão Unity. Os arquivos protegidos têm hashes registrados no relatório. O Build Settings usado temporariamente pela suite foi restaurado; o gerador não altera essa configuração.
