# CP39 — verificacoes de audio

PASS Edit Mode2022.3.62f3: catalogo/40eventos/4cenas/boss,reimportacao streaming/mono,sem ZIP/Heavy duplicado,idempotencia e cenas/prefabs/Warrior/build protegidos. Mixer=conectado. Nao valida audicao ou desempenho de build.

PASS Play guiado: bootstrap menu/cena direta,manager/listener unicos,loop sem reinicio por estado irrelevante,pool24/25solicitacoes/prioridade/variacao,handles cancelados,pausa/recompensa/UI,5sliders/volumes persistidos/mute0,transicao de cena e propriedade do listener proxima ao jogador. DSP audivel/Profiler/build e escuta humana nao verificados.

Repeticao final exigiu `-underdog-require-mixer`: fallback nao aceito. PASS Edit/Play com Mixer conectado,GetFloat dos cinco parametros correspondendo ao valor linear convertido em dB,Listener em1 para evitar atenuacao dupla,duas fontes de musica/Ambience e vozes SFX/UI nos respectivos grupos. Logs `cp39-routed-AudioChecks.Edit.log` e `cp39-routed-AudioChecks.Run.log` em UserSettings/ControlVerification/UserSettings/UnderdogBackups.

Setup aplicado tambem no Editor principal: catalogo salvo com backup,cinco grupos/parametros validos,cenas/prefabs/Warrior/BuildSettings/Mixer preservados byte a byte. Evidencia local: UserSettings/UnderdogBackups/CP39AudioSetupResult.txt. Ponte temporaria removida.

Regressoes anteriores PASS na copia isolada: CombatExpansionChecks (Animation Event/Avancar repetidos nao duplicam sons de espada/tiro/impacto);MapProgressionPlayChecks nas duas classes/tres mapas (190normais+6guardioes,12escolhas+4bonus,coracoes/chaves/portas/HP/buffs/persistencia/reinicio/vitoria e contexto musical mapa/boss/retorno/fim);HealingChecks,GameplayChecks.RunBuffs e EnemyNavigationChecks (25agentes/1000decisoes/268caminhos em14s simulados). Essas suites completas foram executadas antes da conexao final do Mixer;testes de roteamento finais acima sao separados.

Build e limites de medicao:consultar AudioBuild.md. Nenhuma declaracao de qualidade auditiva,sincronizacao visual,FPS ou DSP a partir desses resultados.
