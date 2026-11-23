# Tutorial, masmorra e Pátio das Ruínas

Sequência aprovada: **UnderdogSurvival → DungeonGuarnicao → PatioRuinas**. A nova cena PatioRuinas já foi gerada pelas APIs Unity conforme CourtyardPlan.json/SVG. As duas cenas existentes do Editor principal precisam receber a integração com o comando abaixo; não foram sobrescritas por cenas da cópia de testes.

## Aplicar no Editor principal

1. Unity **2022.3.62f3**, fora de Play. Salve suas alterações e deixe uma única cena aberta. Aguarde terminar a compilação.
2. Execute **Tools → Underdog → Progression → 3 - Prepare Tutorial and Map Progression**.
3. Confira e aceite a confirmação. A ferramenta salva backups de UnderdogSurvival, DungeonGuarnicao e Build Settings em `UserSettings/UnderdogBackups/Progression_*`, fora dos commits.
4. Ela acrescenta a porta na borda norte da arena original, a chave/objetivos, liga a porta final já existente da dungeon ao pátio e inclui as três cenas nos Build Settings. Não altera MainMenu, câmera, prefabs ou composição das ondas. Não reconstrói a dungeon manual.
5. A ferramenta abre UnderdogSurvival ao terminar. **Entrar em Play inicia automaticamente**, sem botão Iniciar. Para selecionar classe, abra MainMenu e use Jogar.
6. Opcional: **4 - Check Prepared Maps** verifica referências, ligações, spawns e caminhos, restaurando a cena anteriormente aberta sem salvar alterações de teste.

Executar a preparação novamente não duplica saída/chave/porta/NavMesh. Se encontrar uma saída existente incompatível, a ferramenta interrompe para preservar sua configuração.

## Gerar ou reconstruir somente o mapa aberto

**1 - Export Open Map Plan** valida os módulos reais, BFS da planta e exporta SVG/catálogo. **2 - Generate Open Map** usa a planta e o gerador existente. Se PatioRuinas existir, pede confirmação e faz backup antes de substituir. Somente PatioRuinas é reconstruída. A origem UnderdogSurvival é copiada, preservando jogador/câmera/ondas/interface; o ambiente original fica desativado na cópia.

Não usar o antigo comando Generate Planned Dungeon para esta etapa: ele reconstrói DungeonGuarnicao a partir da planta inicial, que não contém as suas ampliações manuais. Sincronização de colisões após novas edições continua disponível no comando Dungeon/Sync Colliders and Rebuild Navigation, com suas proteções próprias.

## Tutorial e passagem

- Dicas contextuais: WASD/mouse, Shift, Ctrl com fôlego e ataques LMB/RMB/Q, pausa e escolha/confirmacão de buffs. Não bloqueiam o combate nem alteram as cinco ondas.
- Ao terminar a quinta onda de tutorial ou dungeon, não mostrar vitória: continuar movimentando e mirando para explorar. A chave real `key.fbx` surge junto à última eliminação, com posição alcançável no NavMesh, brilho dourado, rotação e flutuação.
- Aproximar-se recolhe a chave. Ir à porta iluminada e pressionar **E** carrega a próxima cena. Sem chave, morto, durante pausa ou fora de alcance, não entra. A chave pertence somente à fase e não exige inventário.
- Classe, vida atual/máxima e acúmulos/efeitos dos buffs passam à próxima fase. Os buffs são reconstruídos a partir da base, sem aplicar multiplicações novamente. Há quatro novas escolhas a cada encontro de cinco ondas, sujeitas aos mesmos limites globais por partida.
- Habilidades são inicializadas sem cooldown ao carregar uma fase. Fôlego também recomeça cheio. Não há cura automática de vida na passagem.
- Vitória somente após a quinta onda do Pátio. Reiniciar começa a partida limpa no tutorial, mantendo classe. Quando a cena é aberta diretamente para depuração, reiniciar começa nessa cena; após avançar, essa primeira cena aberta continua sendo a origem daquela partida de teste.

## Novo mapa

Envelope de piso60×52m, centro32×28m, seis setores abertos e duas rotas laterais. Fonte obrigatória: [planta SVG](CourtyardPlan.svg), [dados](CourtyardPlan.json), [decisões](CourtyardDesign.md), [modelos](CourtyardAssets.md), [contagens reais](CourtyardBuildReport.md).

115 spawns aprovados, NavMesh nativo Humanoid raio0,45/altura2/voxel0,1. DungeonSpawnDirector reutilizado: spawns próximos, conectados e fora do raio seguro, com preferência fora da câmera. Collider plano por piso, paredes/obstáculos sólidos, MeshColliders nos arcos para preservar seus vãos. Não instalar pacotes nem modificar KayKit.

## Ocultação suave

DungeonVisibility conserva o cast/overlap anterior e anima alpha por `duracaoFade` (padrão0,3s). Usa tempo não escalonado e materiais URP temporários; materiais originais, colliders e NavMesh permanecem intactos. Ao desativar/restaurar, libera materiais temporários. A variável está no componente da Main Camera dos mapas de dungeon/pátio. Não é necessário reconstruir cenas para aplicar essa melhoria.

## Testes manuais pendentes

- Tutorial com ambas as classes: dicas legíveis, corrida/dash/mira/ataques, buff sem seleção acidental; 5 ondas, coleta da chave, E e passagem.
- Dungeon manual: todas as ampliações/objetos removidos continuam corretos, porta R8 acessível e referência visual clara. Explorar R8 após concluir o encontro.
- Pátio: movimentação livre no centro e alas, dash/casts contra paredes/pilares, Mages recuando e Rogues investindo, 15–25 inimigos, sombras/leitura do combate e Profiler/FPS.
- Fade nos dois sentidos, encostado em paredes, vários blocos, pausa, morte e troca de cena. Conferir transparência/sombras também num Player compilado, pois Edit Mode não testa stripping de variantes.
- Confirmar vida e buffs antes/depois de portas, recusar porta sem chave, pause perto da saída, reinício e retorno ao menu sem atributos residuais. Final do Pátio deve mostrar vitória.

Relatórios automatizados separados: ProgressionChecks.md e ProgressionPlayChecks.md. Nenhum deles substitui avaliação visual e teste humano.
