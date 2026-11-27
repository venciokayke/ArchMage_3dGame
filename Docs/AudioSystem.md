# Underdog 3D — sistema de áudio CP39

## Aplicação e preservação

O áudio usa um catálogo em `Assets/Audio/Data/Resources/UnderdogAudio.asset`. `UnderdogAudio` é criado uma vez antes de carregar a primeira cena e persiste por `DontDestroyOnLoad`,incluindo entrada direta numa cena pelo Editor. Hooks de gameplay ficam nos pontos existentes de execução; nenhuma cena,prefab,Animator ou clipe KayKit precisa ser regravado. Não regenerar mapas. Recompilar e reentrar em Play após os novos assets serem importados.

`Tools > Underdog > Audio > Setup Audio System` valida clips/importers/referências e conecta um Mixer válido já existente. Repetições preservam dados personalizados do catálogo. Ao conectar um Mixer,faz backup do catálogo/meta em UserSettings/UnderdogBackups/Audio_*. Não salva cenas nem substitui Warrior personalizado. `Validate Audio References` confere o catálogo.

## AudioMixer

Unity2022.3 não fornece API pública para criar a estrutura de grupos do Mixer. O skill [audio-setup-mixers](C:/Users/klgam/.agents/skills/audio-setup-mixers/SKILL.md) estabelece: “Do not reach for reflection to create groups, and do not hand-edit a `.mixer` file”. Não houve criação por reflexão/YAML. A criação manual no Editor foi combinada com o usuário.

1. Em Assets/Audio/Mixers,criar um AudioMixer pelo menu Assets > Create > Audio Mixer.
2. Master já existe. Criar filhos Music,SFX,Ambience,UI sob Master.
3. No volume de cada grupo,botão direito > Expose to script. Em Exposed Parameters,renomear para MasterVolume,MusicVolume,SFXVolume,AmbienceVolume,UIVolume.
4. Salvar o asset e executar Setup Audio System. O catálogo conecta por grupos/parametros reais,usando APIs públicas;não depende do nome do arquivo do Mixer.

Estado entregue:UnderdogAudioMixer criado pelo usuário em Assets/Audio/Mixers,cinco grupos/parâmetros conferidos e catálogo conectado pelo Setup no próprio Editor principal. Não é necessário regravar cenas ou prefabs. Se desejar repetir,executar Setup Audio System fora de Play;ele preserva o catálogo e só conecta referências necessárias,com backup.

Sem esse conjunto válido,funciona um fallback de volumes nas AudioSources e Master em AudioListener.volume. Com Mixer pronto,o Listener fica em1 e o Mixer recebe os volumes em dB,sem atenuação duplicada. Zero também silencia as fontes por mute. Conferir a mensagem do Setup e as referências do catálogo ao trocar o Mixer.

## Arquitetura e volumes

- `GameAudioCatalog`: referências serializadas de40eventos,4perfis de cena,trilha dos guardiões,limites e transição1,8s. Não busca clips por nome nem lê arquivos por reprodução.
- `UnderdogAudio`: duas fontes musicais,uma de ambientação,pool fixo24fontes de efeitos e um Listener. As fontes da cena são preservadas no asset;Listeners da cena são desativados apenas no Play,o Listener persistente acompanha o jogador+1m e orientação da câmera. No menu,acompanha a câmera. Ângulos/câmera/Cinemachine não alterados.
- `ActorAudio`: inscrito uma vez nos eventos reais de dano/morte de PlayerHp/EnemyAI. Passos somente do jogador,por0,9m de deslocamento horizontal efetivo,no chão e sem dash/pausa/morte/bloqueio;frequência acompanha movimento/corrida/sprint. Não foram criados Animation Events de passos nem alterados os de combate.
- Pool/cooldowns por evento e limite simultâneo,prioridade de avisos/dano do jogador/recompensas sobre impactos comuns. Varia pitch0,95–1,05 e ganho discreto;evita repetir a variante anterior. Não randomiza música. Soma estimada de ganhos conserva margem0,9 e reduz efeitos comuns quando há aviso prioritário;isso não equivale a medição do DSP/build.
- Efeitos posicionais: rolloff linear,min3m,max26m,sem Doppler. A maioria dos combates/inimigos/impactos é3D. UI/música/ambiente geral/dano próprio/cura são2D. A confirmação da abertura de porta é um efeito2D de transição,emitido só após Avancar aceitar a troca;já bloqueio/desbloqueio são3D na porta. A implementação atual de LevelExit troca de cena imediatamente,sem um intervalo de animação que pudesse sustentar um creak3D na cena anterior.

Valores iniciais:Master100%,Music35%,SFX75%,Ambience25%,UI60%,mais ganhos conservadores por evento. Cinco sliders no painel existente;opções de tela/resolução/qualidade preservadas. Master reutiliza a chave PlayerPrefs Underdog.Volume;categorias usam Underdog.Audio.Music/SFX/Ambience/UI. Conversão20log10(linear),zero=-80dB+mute. Preferências persistem em mapas/menu/reinício/execuções.

## Trilhas e loops

| Contexto | Música | Ambientação |
|---|---|---|
| MainMenu | FantasyOrchestralTheme.mp3 | — |
| UnderdogSurvival | whispers_in_the_fog.ogg | dark_cavern_ambient_001.ogg,ganho0,35 |
| DungeonGuarnicao | heavy_dungeon_bpm160.ogg | dark_cavern_ambient_002.ogg,ganho0,7 |
| PatioRuinas | determined_pursuit_loop.wav | dark_cavern_ambient_002.ogg,ganho0,18 |
| Guardião de qualquer mapa | the_final_battle.ogg | ambiente do mapa |

Início real do FinalEncounter solicita a música de guardião. Derrota dos dois primeiros retorna ao perfil da cena;vitória/derrota encerra música em fade e dá feedback curto. Música não controla a progressão nem reinicia por kill/buff. Snapshot de estado é reavaliado também pelo manager,sem procurar objetos a cada frame.

Medidas por GetData/Unity constam em AudioInventory.md:Whispers15,360s,Heavy96s,Determined108s,Fantasy191,687s,FinalBattle145,821s,ambientes119,998s. Whispers/Heavy/Determined são descritos pelos autores como loops;mantidos como loops nativos. Fantasy tem crescendo/final,e Final Battle admite pausa audível na própria fonte;essas faixas usam sobreposição de final/início pelas duas fontes para suavizar repetição. Isso não confirma um loop musical perfeito ou emenda de fase sem clique.

O autor de Dark Cavern distingue001(com fades) e002(loop contínuo). Tutorial usa001 discreto;Guarnição/Pátio usam002. RMS/picos e bordas foram medidos,mas a repetição de Whispers a cada15s e a qualidade das emendas ainda requerem escuta humana. Se cansativo,testar Fantasy em volume baixo no tutorial ou Whispers como camada ambiente,editando o catálogo;nenhuma troca automática do mapeamento aprovado foi feita.

## Mapeamento e sincronização

| Evento real | Áudio |
|---|---|
| Dash aceito,deslocamento no chão | cloth1/2;footstep_concrete_000–004 |
| PlayerMelee.Golpear (Animation Event existente) | blade01–03,knifeSlice2/chop;impactMetal somente quando dano aplicado,uma reprodução por golpe multialvo |
| PlayerCombat aceita/prepara | spell02 em loop cancelável,ligado ao dono |
| Emitir realmente cria Projectile | spell01/fire01;rajada usa fire03 |
| Projectile.Acertar único | impacto mágico/parede;explosivo usa fire05,uma vez por colisão |
| Explodir realmente executa | fire05;sem som por alvo |
| Vida recebe dano/morre | impacto físico próprio;stones/chain para esqueletos;sem som em hit ignorado |
| EnemySpecialAttack inicia cada preparo | metalLatch(Warrior),knifeSlice(Rogue),spell02(Mage);antes do dano,com tempos originais |
| Rogue executa dash;Warrior impacto pesado;Mage cria rajada | cloth2;impactMetal_heavy;fire03 |
| HealthPickup cura efetivamente | item_gem;preserva override somColeta/volume roteado,sem PlayClipAtPoint temporário |
| Chave coletada/porta desbloqueada/bloqueada/entrada aceita | metalClick/metalLatch/doorOpen1–2 |
| Melhoria disponível/abre/seleciona/confirma | item_gem/open/select/confirmation;gatilhos após validação existente,sem quebrar proteção de clique |
| Hover/clique/abre/volta/fecha/pause | select/click/open/back/close;hover apenas PointerEnter de botão interagível |
| Objetivo/vitória/derrota | gem/creak discretos+fade;sem fanfarra ou voz adicionada de outra origem |

Preparos têm handles por geração:parar uma voz antiga não para uma nova que reutilizou o slot. Cancelar ataque/morrer/desativar interrompe os sons ligados ao preparo. Na pausa/seleção,música continua reduzida (35% do ganho anterior),ambiente/preparos ativos pausam,efeitos transitórios de gameplay são descartados,UI continua. Ao retomar,loops ainda válidos continuam;ataques cancelados não geram sons atrasados. Crossfades/timers de áudio usam tempo não escalonado.

## Importação e extensão

56áudios selecionados,31,6MiB de fontes incluindo música WAV original;nenhuma nova conversão para WAV. Música/ambiente estéreo,Vorbisqualidade0,75,Streaming/background,sem preload;efeitos curtos Vorbis0,8/DecompressOnLoad/preload,mono para posicionais,UI preserva canais. Build Windows64 final reconstruído com Mixer conectado:140246455bytes totais;12032904bytes atribuídos ao áudio em PackedAssets;2862951bytes de AudioClips carregados no Editor antes do build. Zero erros,10avisos (4probes em -nographics,6parâmetro LocomotionRate ausente em Controllers existentes,preservados). Esses números não medem pico de streaming/DSP no Player;avaliação em dispositivo ainda pendente. Detalhes/limitações em AudioBuild.md.

Para trocar um som,editar clips/volume/pitch/categoria/prioridade/cooldown do evento no catálogo. Para novo evento,acrescentar enum/definição e chamar Play no ponto real de execução;para novo perfil,associar caminho real da cena e referências de clips. Não adicionar eventos de dano nem duplicar listeners. Preview Sounds fornece categoria/clips/volume/pitch e controles nativos do AudioClip Inspector;em Play,o botão de evento usa o manager. Prévia nativa não representa volumes/Mixer/3D finais.

## Validação

Consultar AudioChecks.md,AudioInventory.md e CP39 em DESENVOLVIMENTO.md para resultados executados. Testes automatizados verificam catálogo/importers/preservação,idempotência,conversão dB,pool/prioridades/cancelamento,pausa/UI/sliders/mute,listeners/contexto/campanha. Não confundir contadores/estado de AudioSource com som audível de hardware.

Ainda ouvir e ajustar no Editor/build:menu/três mapas/loops,crossfade1,8s,avisos dos três bosses,retorno/vitória,duas classes/combos/especiais/impactos,passos/dash,pickup cheio versus cura parcial,chave/porta,buffs/pause/settings/retomada/morte/reinício. Testar25agentes,ProfilerAudio/DSP/memória/clipping em build e fones/caixas,720p/1080p para os5sliders. Não foi declarado áudio agradável,balanceado ou sincronizado visualmente sem essa avaliação.
