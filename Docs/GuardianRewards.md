# Recompensas dos guardiões — CP37

Os dois primeiros guardiões concedem uma melhoria automática ao jogador vivo e deixam exatamente um coração garantido. Não abrem cartas, não alteram Time.timeScale e não bloqueiam os comandos. A chave continua garantida e independente da recuperação de vida.

| Guardião | Coração | Melhoria automática |
|---|---:|---|
| Warrior, tutorial UnderdogSurvival | 50 HP | Mago: Cadência Explosiva existente; Guerreiro: Lâmina Longa |
| Rogue, DungeonGuarnicao | 100 HP | Guerreiro: Impacto; Mago: primeira outra melhoria válida do catálogo (normalmente Poder Arcano) |
| Mage, PatioRuinas | Sem recompensa adicional desta etapa | Vitória existente preservada |

Se a melhoria já atingiu seu limite, o jogador recebe a primeira outra opção válida do catálogo. Isso preserva limites e exclusividade por classe. Com os defaults há opções suficientes durante toda a campanha; se um catálogo personalizado esgotar todos os limites, um diagnóstico avisa que não existe melhoria disponível, sem bloquear a chave ou a partida.

O aviso no alto da tela mostra “Guardião derrotado — melhoria recebida!”, nome e descrição do efeito durante 4 segundos não escalonados. O HUD existente também lista o buff adquirido. O Canvas é reativado mesmo se a última seleção o tiver ocultado; texto não captura cliques. Seleções normais conservam suas cartas, confirmação, proteção contra clique acidental e retorno imediato ao combate.

## Buffs durante o combate

- Lâmina Longa: +20% de alcance do combo, giro e golpe pesado, só para Guerreiro. Até 3 acúmulos; teto global padrão +60%. Aumenta a detecção/raio efetivo e os efeitos que já usam esse raio; não modifica modelos/ossos KayKit.
- Impacto (exclusivo do Guerreiro desde CP40): +20% de força de knockback, até 3 acúmulos. Aplica ao combo e habilidades que já empurram. No circular soma o bônus do buff de habilidade secundária ao de Impacto, respeitando o teto compartilhado padrão +60%. Não reduz cooldown de empurrão nem remove a proteção dos especiais telegrafados CP36. Não aparece nas cartas nem nas novas recompensas automáticas do Mago;empurrão base configurado manualmente não foi alterado.
- Resistência: reaproveitada, -10% de dano recebido por acúmulo, com os limites anteriores. Sem segundo sistema de mitigação.
- Regeneração (CP38): +1 HP/s à regeneração existente de ambas as classes, até 3 acúmulos e bônus máximo padrão +3 HP/s. Com a base atual3HP/s,atinge6HP/s. Preserva atraso atual5s após dano;novo hit reinicia o atraso,pausa/seleção/morte suspendem a cura e vida máxima continua sendo o limite. Aparece nas cartas/HUD com ícone próprio,persiste entre mapas e é removida no reinício. Configurável em PlayerBuffs.catalogo e bonusRegeneracaoMaximo;PlayerHp continua dono da cura,sem outra rotina de regeneração.

Os novos buffs entram no sorteio existente, respeitando a classe; não são uma escolha garantida nas três cartas. Marcos atuais preservados: tutorial 10; Guarnição 10/20; Pátio 15/30/45. Não foram alteradas metas 15/30/50, distribuição/cadência de inimigos, arena, câmera ou combate dos guardiões.

Valores são recalculados sobre a base capturada por partida, sem multiplicação por frame. Os tipos novos foram acrescentados ao final do enum para preservar índices serializados. Persistem pelo GameFlow atual entre cenas; reiniciar/menu elimina os acúmulos. Na campanha completa são 6 escolhas e 2 bônus automáticos por classe.

## Corações e configuração

Inimigos comuns continuam com chance de 10% e cura de 25 HP. O encontro suprime apenas o sorteio do guardião recompensado; não há um coração aleatório adicional. Reutiliza o prefab existente, alterando cura somente na instância, com o mesmo visual, coleta por proximidade, cura efetiva/limite máximo, texto verde, partículas e HUD. Vida cheia não consome; jogador morto não coleta.

O coração usa posição segura próxima da morte; se necessário tenta perto do jogador. Sem posição/prefab disponível, mantém uma tentativa pendente com diagnóstico e repete sem duplicar nem impedir a chave. Morte repetida/desativação do encontro não concede outro bônus/coração. Transição de cena encerra as tentativas da cena anterior.

Não há gerador ou migração a executar: aguarde compilar e reentre em Play. Parâmetros de cura em FinalEncounter.curaPrimeiroGuardiao/curaSegundoGuardiao; valores/acúmulos dos buffs em PlayerBuffs.catalogo e limites bonusAlcanceMaximo/bonusEmpurraoMaximo. Catálogos antigos recebem definições novas em runtime sem regravar cenas. Prefabs personalizados, mapas/câmera e assets originais permanecem intactos.

## Validação manual pendente

Jogar com ambas as classes: ler nome/efeito no aviso enquanto continua andando/atacando; conferir a lista de buffs e testar alcance/knockback. Derrotar os dois guardiões, conferir corações50/100, cura parcial/texto correto e preservação da chave. Testar parede/obstáculo, vida cheia, morte, pause, transição e reinício. Avaliar legibilidade do aviso em720p/1080p. Testes guiados nativos e limitações devem ser consultados no checkpoint CP37 em DESENVOLVIMENTO.md; não equivalem a avaliação visual humana/FPS/build.

Próxima etapa autorizada para planejamento: trilha e efeitos sonoros. Nenhum áudio, mixer, asset externo ou dependência foi adicionado neste checkpoint.
