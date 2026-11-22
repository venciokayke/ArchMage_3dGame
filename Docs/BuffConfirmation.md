# Confirmação de buffs — CP13

Causa: `BuffSelectionUI` enviava o clique diretamente a `WaveManager.EscolherBuff`, que aplicava o efeito e reabilitava os comandos no mesmo fluxo. Não havia janela de leitura, exigência de soltura ou etapa de confirmação. Cliques usados para atacar podiam coincidir com a carta recém-apresentada.

## Fluxo corrigido

1. Ao terminar uma onda intermediária, comandos são desabilitados e aparece **Onda concluída!** por 1 s.
2. As três opções existentes aparecem. Durante os primeiros 0,75 s não aceitam seleção.
3. Depois do tempo mínimo, é preciso soltar mouse/teclas anteriores e passar um frame neutro. O MouseUp de um clique antigo não é uma seleção nova.
4. Clique ou 1/2/3 apenas seleciona e destaca a carta. É possível trocar a escolha. Nenhum atributo muda nessa etapa.
5. **Confirmar melhoria** só habilita com seleção válida e após a soltura dos inputs de seleção. O clique da carta não serve também como confirmação. Apenas a confirmação aplica o efeito, uma única vez.
6. A melhoria aplicada é indicada e começa a contagem **3, 2, 1**. Não há spawns ou comandos de combate durante a contagem.
7. A próxima onda começa; o combate exige a soltura dos inputs remanescentes antes de aceitar novo ataque. Movimento não fica esperando um botão do mouse segurado.

Valores configuráveis: WaveManager `avisoOndaConcluida = 1`, `contagemDepoisBuff = 3`; PlayerBuffs `atrasoInteracao = 0.75`. `intervaloOndas` continua controlando a espera inicial da partida; entre ondas usa-se a nova contagem de 3 s, sem somar outros 4 s.

Avisos, janela de leitura e contagem usam tempo não escalonado. A escolha funciona com `timeScale = 0` sem depender do relógio do combate. O pause manual existente continua bloqueando escolhas e suspendendo a progressão/contagem; não foi criado outro dono de `timeScale`.

As cinco ondas, composição, ofertas aleatórias, efeitos, limites e reset dos buffs foram preservados. Após a quinta onda segue a vitória, sem outra seleção. Morte cancela transição/escolha/contagem. O layout usa o botão e a paleta do CP12; confirmar fica acima dos cartões do HUD para evitar sobreposição.

## Aplicação

Somente scripts: pare Play, aguarde a compilação e entre novamente. O botão é criado automaticamente pela UI existente. Não execute geradores nem regrave cenas/prefabs para aplicar esta correção.

API: `EscolherBuff(indice)` / `PlayerBuffs.Escolher(indice)` agora **selecionam**. `ConfirmarBuff()` / `PlayerBuffs.Confirmar()` **aplicam**. Os callers e fixtures do repositório foram atualizados. Estados intermediários foram acrescentados ao enum sem mudar os valores anteriores.

## Verificação

- Compilação runtime/Editor e verificações nativas em Unity 2022.3.62f3, na cópia isolada `Temp/PolishVerification`.
- `BuffInputChecks`: sinais mantidos por 200 frames, atraso de 0,75 s, release no mesmo frame rejeitado, nova entrada e retorno ao combate.
- `BuffChecks`: ataques repetidos após o último inimigo sem ataque pendente, spam de callbacks das cartas/botão, aviso de ~1 s, bloqueio inicial, seleção/troca sem aplicar, confirmação única da última opção, 3 s sem escala, pause manual, morte no aviso/seleção, 40 spawns/quatro melhorias/cinco ondas.
- Regressões de sobrevivência, combate, especiais, navegação, Stamina, menu, classes e reinício. Resumo em [BuffConfirmation-Checks.txt](Validation/BuffConfirmation-Checks.txt).

São cliques e sinais simulados com componentes/frames reais, não automação física do mouse/teclado na sessão do usuário. Teste manual pendente: clicar repetidamente em inimigo na última morte, manter LMB/RMB/1/2/3 pressionados, soltar e selecionar; conferir destaque/troca/confirmação, pause, morte e ausência de magia ao retornar. Repetir com Mago e Guerreiro.

Arquivos: WaveManager, PlayerBuffs, BuffSelectionUI, ReleaseInputGate (+ meta), GamePause, PlayerCombat (guard de combate), GameInterface (pause/contador dos estados novos), BuffChecks, SurvivalChecks, GameInterfaceChecks e BuffInputChecks (+ meta). Nenhuma cena, prefab, asset original ou Build Settings foi alterado. Sem push/merge.
