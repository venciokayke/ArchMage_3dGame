# Underdog 3D — créditos de áudio (CP39)

Fontes fornecidas em `AudioSource/`. Apenas a seleção registrada em `Assets/Audio/Data/AudioManifest.json` é importada; ZIPs, previews dos pacotes e Heavy Dungeon MP3 não entram em Assets. O manifesto preserva pacote/caminho original, tamanho e SHA256 de cada arquivo importado. Originais não foram editados; configurações de importação/ganhos são aplicados pela Unity.

## Pacotes de efeitos

| Origem | Autor da fonte | Licença/evidência |
|---|---|---|
| kenney_impact-sounds.zip | Kenney | CC0, License.txt incluído no ZIP; cópia em Assets/Audio/Data/Licenses/kenney_impact-sounds-License.txt |
| kenney_interface-sounds.zip | Kenney | CC0, License.txt incluído; cópia em Assets/Audio/Data/Licenses/kenney_interface-sounds-License.txt |
| kenney_rpg-audio.zip | Kenney Vleugels (Kenney.nl) | CC0, License.txt incluído; cópia em Assets/Audio/Data/Licenses/kenney_rpg-audio-License.txt |
| 80-CC0-RPG-SFX.zip | rubberduck | O ZIP não inclui licença; autoria/CC0 confirmadas na [página original 80 CC0 RPG SFX](https://opengameart.org/node/86018). Não inferidas apenas pelo nome do ZIP. |

## Trilhas e ambientação

| Arquivo original | Autor indicado na fonte | Licença e página de origem |
|---|---|---|
| FantasyOrchestralTheme.mp3 | Joth | [CC0 — Fantasy Orchestral Theme](https://opengameart.org/content/fantasy-orchestral-theme) |
| whispers_in_the_fog.ogg | Ruhinre | [CC0 — Whispers in the Fog](https://opengameart.org/content/whispers-in-the-fog) |
| heavy_dungeon_bpm160.ogg | MintoDog | [CC0 — Heavy Dungeon](https://opengameart.org/content/heavy-dungeon) |
| determined_pursuit_loop.wav | Emma_MA | [CC0 — Determined Pursuit](https://opengameart.org/node/70268) |
| the_final_battle.ogg | skrjablin | [CC0 — The Final Battle](https://opengameart.org/content/the-final-battle) |
| dark_cavern_ambient_001.ogg, dark_cavern_ambient_002.ogg | Paul Wortmann | [CC0 — Dark Cavern Ambient](https://opengameart.org/content/dark-cavern-ambient) |

Verificação em27/11/2026: nomes/tamanhos das fontes coincidem com os arquivos fornecidos; tags locais de Heavy Dungeon/Final Battle/ambientes também foram examinadas. Tags não substituem licença: a autoria/CC0 acima provém das páginas originais e dos textos Kenney. As páginas de origem indicam CC0 para todas as seleções; não foi atribuído autor a partir de suposição. Não foram baixados áudios adicionais. O manifesto calcula hashes locais; não houve comparação binária com um novo download de cada fonte.

Manter estas evidências com a distribuição. Se um arquivo for substituído por remix/versão de outra origem, sua licença precisa ser conferida novamente; por exemplo,o remix de Determined Pursuit não é o arquivo original utilizado aqui. Atribuição a esses autores é preservada voluntariamente,mesmo quando CC0 não exige crédito.

## Arquivos selecionados

A lista exata por pacote está abaixo; `AudioManifest.json` é o vínculo entre cada nome e o caminho importado. Efeitos Kenney são candidatos não exclusivos de uma classe; o catálogo determina os eventos,volume,pitch e espacialização. Não foram usadas vozes de monstros/roars para representar esqueletos.


### AudioSource loose file

- Assets/Audio/Music/FantasyOrchestralTheme.mp3
- Assets/Audio/Music/whispers_in_the_fog.ogg
- Assets/Audio/Music/heavy_dungeon_bpm160.ogg
- Assets/Audio/Music/determined_pursuit_loop.wav
- Assets/Audio/Music/the_final_battle.ogg
- Assets/Audio/Ambience/dark_cavern_ambient_001.ogg
- Assets/Audio/Ambience/dark_cavern_ambient_002.ogg

### 80-CC0-RPG-SFX.zip

- Assets/Audio/SFX/Player/Warrior/blade_01.ogg
- Assets/Audio/SFX/Player/Warrior/blade_02.ogg
- Assets/Audio/SFX/Player/Warrior/blade_03.ogg
- Assets/Audio/SFX/Player/Mage/spell_01.ogg
- Assets/Audio/SFX/Player/Mage/spell_02.ogg
- Assets/Audio/SFX/Player/Mage/spell_fire_01.ogg
- Assets/Audio/SFX/Player/Mage/spell_fire_03.ogg
- Assets/Audio/SFX/Player/Mage/spell_fire_05.ogg
- Assets/Audio/SFX/Enemies/chain_01.ogg
- Assets/Audio/SFX/Enemies/chain_02.ogg
- Assets/Audio/SFX/Enemies/stones_01.ogg
- Assets/Audio/SFX/Enemies/stones_02.ogg
- Assets/Audio/SFX/Pickups/item_gem_01.ogg
- Assets/Audio/SFX/Pickups/item_gem_02.ogg

### kenney_impact-sounds.zip

- Assets/Audio/SFX/Player/Movement/footstep_concrete_000.ogg
- Assets/Audio/SFX/Player/Movement/footstep_concrete_001.ogg
- Assets/Audio/SFX/Player/Movement/footstep_concrete_002.ogg
- Assets/Audio/SFX/Player/Movement/footstep_concrete_003.ogg
- Assets/Audio/SFX/Player/Movement/footstep_concrete_004.ogg
- Assets/Audio/SFX/Combat/impactMetal_light_000.ogg
- Assets/Audio/SFX/Combat/impactMetal_light_001.ogg
- Assets/Audio/SFX/Combat/impactMetal_medium_000.ogg
- Assets/Audio/SFX/Combat/impactMetal_medium_001.ogg
- Assets/Audio/SFX/Combat/impactMetal_heavy_000.ogg
- Assets/Audio/SFX/Combat/impactGlass_medium_000.ogg
- Assets/Audio/SFX/Combat/impactGlass_medium_001.ogg
- Assets/Audio/SFX/Combat/impactGeneric_light_000.ogg
- Assets/Audio/SFX/Combat/impactGeneric_light_001.ogg

### kenney_interface-sounds.zip

- Assets/Audio/SFX/UI/confirmation_001.ogg
- Assets/Audio/SFX/UI/confirmation_002.ogg
- Assets/Audio/SFX/UI/select_001.ogg
- Assets/Audio/SFX/UI/select_002.ogg
- Assets/Audio/SFX/UI/select_003.ogg
- Assets/Audio/SFX/UI/open_001.ogg
- Assets/Audio/SFX/UI/click_001.ogg
- Assets/Audio/SFX/UI/click_002.ogg
- Assets/Audio/SFX/UI/back_001.ogg
- Assets/Audio/SFX/UI/error_001.ogg
- Assets/Audio/SFX/UI/close_001.ogg

### kenney_rpg-audio.zip

- Assets/Audio/SFX/Player/Movement/cloth1.ogg
- Assets/Audio/SFX/Player/Movement/cloth2.ogg
- Assets/Audio/SFX/Environment/metalClick.ogg
- Assets/Audio/SFX/Environment/metalLatch.ogg
- Assets/Audio/SFX/Environment/doorOpen_1.ogg
- Assets/Audio/SFX/Environment/doorOpen_2.ogg
- Assets/Audio/SFX/Environment/creak1.ogg
- Assets/Audio/SFX/Combat/chop.ogg
- Assets/Audio/SFX/Combat/knifeSlice.ogg
- Assets/Audio/SFX/Combat/knifeSlice2.ogg
