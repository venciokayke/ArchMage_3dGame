# CP42 — validação antes de publicar

Unity2022.3.62f3,copia isolada,sem regenerar mapas. Todas as7execucoes terminaram com exit0.

- CP42Maintenance.Apply: PASS,remocao93arquivos com dependencias preservadas.
- CP42Maintenance.Verify: PASS CP42 cleanup references: tres mapas,classes,inimigos,cura e scripts presentes.
- PrefabOrganizationChecks.Run: PASS Prefab Play: duas classes,3habilidades cada por Animation Events reais,dano unico,Mage1 e reinicio de instancias.
- MapProgressionPlayChecks.Run: PASS MapProgressionPlayChecks: duas classes,tres mapas,190 normais,6 guardioes,12 buffs sem timer,chaves,portas,persistencia,pausa,reinicio e vitoria real.
- AudioChecks.Edit: PASS Audio Edit: catalogo,importers,idempotencia,protecao,conversao dB; Mixer=True
- AudioChecks.Run: PASS Audio Play: pool,prioridade,pausa/UI,persistencia,5sliders,mute0,musica/listener/cena direta.
- AudioChecks.Build: PASS Audio Build: bytes=140358551,audioPacked=12032904,editorClipMemory=2862951

Build Windows64 reconstruido,5cenas habilitadas,0erros/11avisos. Cinco avisos de probes no modo nographics e seis de LocomotionRate ausente em Controllers existentes. Relatorio:CP42Build.md.

Testes de Play automatizados validam estado/dano/Animation Events,persistencia e campanha;nao equivalem a avaliacao humana de jogabilidade,som,visuais,FPS/DSP ou execucao do Player compilado.

Fonte segura dos ajustes manuais:CP42a53928a7;origin/main integrado em mage antes da validacao. Originais AudioSource mantidos fora do Git,sem ZIPs em Assets.
