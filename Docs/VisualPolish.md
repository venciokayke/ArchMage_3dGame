# Polimento visual e Guerreiro — CP12

Unity 2022.3.62f3, URP e uGUI existentes. Não há novos mapas, mudança na câmera de gameplay ou alteração de ondas/buffs.

## Aplicar

1. Pare o Play Mode. Abra somente `UnderdogSurvival` e salve alterações pendentes. Feche MainMenu se estiver aberto aditivamente.
2. Execute **Tools > Underdog > Polish Interface and Warrior**.
3. Confira e confirme os dois caminhos de cena. O comando cria `Assets/Generated/VisualPolish_<data>`, com backups das cenas e cópias do GameDefinition, prefab/Controller/clip do Guerreiro. Preserva os anteriores e restaura as cenas se a configuração falhar. Não altera Build Settings.
4. Abra MainMenu e inicie uma nova sessão de Play. Não é necessário reconstruir a arena nem executar Prepare Survival Game / Prepare Game Interface and Classes para aplicar este polimento.

O visual runtime do HUD/botões usa os scripts atualizados. Logo, composição do menu, novo prefab do Guerreiro e clip/efeito do giro exigem o comando acima. A ferramenta salva as cenas após a confirmação e backups. Reexecutar usa pastas únicas e mantém apenas um fluxo/gerenciador; não multiplica o tamanho da parede a cada execução.

## Interface

- Logo original preservada: o arquivo fornecido era `Underdog3D_Logo.png.webp`, importado como arquivo genérico. Foi criada uma cópia PNG com os mesmos pixels/canal alpha e a mesma dimensão (2172×724). O comando configura o PNG como Sprite e o referencia no GameDefinition; não usa caminhos de disco no runtime.
- Menu com câmera frontal ortográfica própria, personagens em Idle à direita, parede ao fundo e piso aberto desativado. Câmera Cinemachine de gameplay não é alterada. Parallax do menu limitado a 0,10/0,045 unidade e 0,35°/0,6°.
- Logo e navegação à esquerda, botões menores e translúcidos com borda dourada e hover. Pause/configurações compartilham painel central compacto sobre um fundo parcialmente transparente. Funções, callbacks e persistência das configurações permanecem existentes.
- HUD com placa de vida/Stamina, bordas, flash discreto ao perder HP, cartões individuais de habilidades, ícones por classe, tempo restante e anel de cooldown. Cartão pronto ganha destaque; dados continuam vindo dos componentes atuais. Onda/inimigos ficam em placa superior e buffs mantêm sua apresentação existente.
- CanvasScaler permanece 1280×720 com anchors proporcionais; testar também em 1920×1080. A UI não muda taxas de cooldown, valores de vida ou regras de input.

## Guerreiro

- Preset padrão: 175 HP e 20% de resistência passiva, substituindo somente os valores antigos padrão 150/10%. Valores personalizados diferentes são preservados.
- Circular continua usando RMB, 45 de dano, raio e cooldown existentes (padrões 2,8 / 4 s). Executa um giro visual de 360° no pivô do rig, sem rotacionar o CharacterController, a direção de mira ou a câmera. O clip horizontal real existente é copiado e ajustado ao tempo do giro; mantém exatamente um Animation Event `LancarMagia`.
- O efeito principal do circular passa a ser um arco de corte leve em malha, com fade e rastro da espada. Não utiliza a explosão de partículas do Mago. Impactos e golpe pesado anteriores são preservados.
- A execução concede uma janela curta de defesa: 50% de mitigação adicional por 0,85 s. Com resistência passiva de 20%, um ataque de 100 causa 40 durante a janela e 80 fora dela. Buffs de resistência continuam combinando multiplicativamente com a defesa; o campo de resistência não é sobrescrito.
- HUD indica **DEFESA ATIVA**. A defesa expira pelo tempo de gameplay, permanece congelada durante pause e é cancelada por desativação/interrupção/morte. Reiniciar cria atributos e proteção novos. Não adiciona botão, parry, mana, custo de Stamina ou defesa permanente.
- Não aceita novo ataque durante os 0,65 s do giro, evitando sobreposição. Continua permitindo movimentação. Dano multialvo, deduplicação por Vida e bloqueio por paredes existentes são preservados.

Parâmetros no prefab copiado: PlayerMelee `pivoVisual`, `duracaoGiro`, `mitigacaoCircular`, `duracaoDefesa`; PlayerHp/Vida para HP/resistência; PlayerCombat.explosao para dano/raio/cooldown; MeleeSweepEffect para duração visual. Não atribuir o Transform do CharacterController ao pivô visual.

## Validação e roteiro

Verificação permanente: **Tools > Underdog > Check Warrior Defence (Edit Mode)** testa resistência, expiração, cancelamento, buffs e morte. O runner de interface também verifica logo/pivô/efeito, dano pelos eventos reais, defesa durante o giro, pause/reinício, troca para Mago e regressões anteriores.

Os testes de integração foram executados em `Temp/PolishVerification`, separados do Editor principal aberto. Edit Mode e Play Mode passaram, incluindo aplicação repetida do configurador e regressões anteriores. Relatório: [Checks.txt](Validation/VisualPolish/Checks.txt).

Capturas com dispositivo gráfico, câmera e uGUI em RenderTexture foram revistas: [menu 720p](Validation/VisualPolish/menu.png), [menu 1080p](Validation/VisualPolish/menu1080.png), [configurações](Validation/VisualPolish/settings.png), [HUD](Validation/VisualPolish/hud.png), [giro e defesa](Validation/VisualPolish/giro_defesa.png), [pause](Validation/VisualPolish/pause.png). A revisão revelou e corrigiu preenchimento indesejado do contorno em quad transparente e pouca luz nos rostos. São capturas controladas, não testes de dispositivo físico ou aprovação de game feel.

O runner batch encerra sua própria instância e não deve ser disparado na sessão interativa do usuário. As imagens são salvas em `ValidationCaptures` da cópia, fora da pasta Temp interna apagada pela Unity no encerramento.

Referências consultadas: documentação local do uGUI 1.0 — UICanvas, HOWTO-UIMultiResolution, UIBasicLayout e script-CanvasScaler. A ferramenta usa APIs disponíveis na Unity 2022.3.

Testes manuais após aplicar:

1. Conferir logo, parede, visibilidade/frente dos personagens, contraste de botões, hover e parallax; navegar menu, seleção, pause, configurações e voltar.
2. Conferir HUD em 1280×720 e 1920×1080: HP/Stamina, anéis e números dos cooldowns, estado pronto, dano recebido, onda/inimigos e buffs.
3. Atacar grupos com RMB: giro completo, rastro, dano único por alvo e ausência de explosão mágica. Tentar acertar através de parede, mover/dash durante o giro e pausar no meio da animação.
4. Receber dano durante e após o giro, acumular Resistência, morrer/interromper e reiniciar. Conferir que a defesa não permanece ativa e que buffs continuam corretos.
5. Testar combo/Q do Guerreiro e as três magias do Mago, seleção, cinco ondas, buffs, derrota/reinício/vitória. Avaliar dificuldade e conforto visual jogando; testes automatizados não aprovam balanceamento humano.

Arquivos desta etapa: GameInterface.cs, GameDefinition.cs, PlayerMelee.cs, PlayerCombat.cs, Vida.cs; novos MeleeSweepEffect.cs, VisualPolishSetup.cs, VisualPolishChecks.cs (+ metas); GameInterfaceChecks.cs e InterfacePlayChecks.cs; cópia PNG e metadados da logo; documentação/checkpoint/relatório. Cenas e presets locais do usuário ficam fora do commit; backups e projeto de verificação também.
