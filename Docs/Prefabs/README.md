# Prefabs e jogadores — CP41

## Fonte de configuração

Os jogadores de gameplay são `Assets/Prefabs/Players/Mage.prefab` e `Assets/Prefabs/Players/Warrior.prefab`. GameDefinition referencia esses assets e GameFlow instancia o selecionado em todas as fases, inclusive quando uma cena é aberta diretamente. O objeto antigo na cena fornece posição/rotação de spawn;é desativado e removido durante a inicialização. WaveManager recebe o novo jogador antes de seu Awake. Follow/LookAt da Cinemachine são redirecionados sem mudar ângulo,lente ou parâmetros da câmera.

Edite os atributos nesses prefabs,fora de Play Mode. Alterar o personagem antigo da cena não configura o jogador instanciado. Reinicie Play após editar,pois PlayerBuffs captura os atributos-base no início da partida. Empurrão do Mago preservado em1/duração0,18;Impacto continua exclusivo do Guerreiro.

## Organização

| Pasta em Assets/Prefabs | Conteúdo |
|---|---|
| Players | Mago e Guerreiro personalizados |
| Enemies/Common | Melee,Fast,Ranged existentes |
| Enemies/Guardians | WarriorGuardian,RogueGuardian,MageGuardian |
| Enemies/Elites | Variantes anteriores de elites preservadas |
| Spells | Projéteis das classes/inimigos,variantes de sobrevivência |
| Effects | Efeitos de magia,combate,cura,encontros e variantes |
| Pickups | HealthHeart |
| Cameras | Camera_Principal |
| Archive/Generated | Destino de backups criados pelos geradores;cópias antigas sem referência removidas no CP42 |

Prefabs já organizados em Enemies/Spells continuam em suas pastas. Pacotes originais em Assets/Assets_Externos são preservados,conforme escolha do usuário. Materiais,texturas,meshes,animações,Controllers,NavMesh e demais dados continuam nos diretórios atuais;**não apagar Assets/Generated**,que ainda contém dependências. Nenhum asset original KayKit/PolyG é alterado.

## Aplicar com segurança

Executar `Tools > Underdog > Prefabs > Organize and Connect Player Prefabs` fora de Play/Prefab Mode,com cenas e assets salvos. A ferramenta:

1. Localiza os prefabs personalizados pelos GUIDs existentes e cataloga os prefabs reais com AssetDatabase.
2. Cria backup de prefabs/metas e GameDefinitions em UserSettings/UnderdogBackups/Prefabs_*.
3. Completa o Mage antigo,que tinha apenas movimentação/combate:adiciona Vida/PlayerHp/feedback ausentes,reutiliza Animator e referências de efeitos das três habilidades da cena funcional. Preserva ajustes numéricos e referências locais do cajado/ponto de disparo.
4. Move por AssetDatabase.MoveAsset,sem colisões de destinos,duplicação de GUIDs ou exclusão de cópias anteriores.
5. Conecta as definições usadas pelo menu/três cenas aos jogadores canônicos. Não salva cenas nem Build Settings.
6. Confere GUIDs e conteúdo dos demais prefabs,Warrior e pacotes externos. Em falha,reverte movimentos e restaura os assets de configuração modificados.

Repetir é seguro:com a migração concluída,nenhum prefab é movido/regravado. `Catalog.md` lista caminhos/GUIDs reais. Backups novos ficam fora de Assets/Git. No CP42,backups históricos sem referência foram removidos;versões rastreadas continuam recuperáveis pelo histórico Git.

PrefabAssets centraliza os caminhos usados pelos Editor Scripts/testes:Load/Contents resolvem os caminhos antigos;Save/Copy encaminham novos prefabs às pastas organizadas. Arquivos que não são prefabs mantêm seus caminhos. Nenhuma busca por nome/caminho foi adicionada ao runtime.

## Validação e limites

Na cópia isolada,Unity2022.3.62f3:

- PrefabOrganizationChecks.Edit PASS:56movimentos,GUIDs/conteúdo protegidos,segunda execução com0movimentos e prefabs idênticos,Mage com empurrão1 e Animator compatível.
- PrefabOrganizationChecks.Run PASS:três habilidades de cada prefab,por Animation Events reais,dano correto/único e configuração de empurrão do projétil respeitada.
- MapProgressionPlayChecks.Run PASS:duas classes/três mapas,190normais+6guardiões,12escolhas,4bônus,chaves/portas/HP/buffs/reinício/vitória. Novos asserts exigem clone do prefab selecionado,um único jogador ativo e empurrão do Mage igual ao prefab.
- AudioChecks.Run PASS após a mudança de jogadores/pastas:roteamento,volumes,pool,prioridades,pausa/UI/listener e cenas diretas preservados.

Logs:UserSettings/ControlVerification/UserSettings/UnderdogBackups/cp41-final-*. Nenhum build novo ou avaliação humana do visual/câmera/movimento/áudio foi realizado nesta etapa. Conferir em Play:seleção das classes,ângulo da câmera,cajado,animações,movimento/dash,efeitos,HP,cartas e persistência entre mapas. O teste automatizado de habilidades não substitui jogar com mouse/teclado.

Aplicação no Editor principal concluída pelo usuário e conferida por hash:92GUIDs presentes,91prefabs inalterados,Mage completado e35arquivos protegidos iguais. Backup em UserSettings/UnderdogBackups/Prefabs_20261127_204601_965. Não é necessário executar novamente. Cura e navegação também passaram após a mudança dos caminhos (25agentes/1000decisões/281caminhos em14s simulados).

Atualização CP42:20prefabs de backup/variantes sem referência foram excluídos junto de outros assets antigos. Catálogo atual com72prefabs (38do jogo,34externos). Os backups temporários e a cópia UserSettings/ControlVerification foram removidos após a validação;os caminhos de logs/backup acima são registros históricos. Consultar Docs/Maintenance/CP42Validation.md para os resultados preservados. Para novos testes batch,recriar uma cópia isolada;os jogadores canônicos e suas referências permanecem os mesmos.
