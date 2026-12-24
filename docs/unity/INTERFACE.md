# Interface de Deadlock Protocol

## Ideia

A história é uma linha de carga que precisa ser fechada. Quem fecha uma linha de trem é a sala de controle, com o **painel de intertravamento**: um quadro azul-noite em que a rota travada acende em lâmpadas amarelas. Toda a interface é esse painel.

- **O trilho de lâmpadas** é a única peça de efeito, e aparece em tudo: menu, abas, modos, rodadas, carregamento, vida, recarga, volume. Lâmpada acesa quer dizer a mesma coisa em qualquer tela: feito, cheio ou escolhido.
- **Cor só carrega sentido.** O painel é azul-noite; matiz aparece para time, perigo, dinheiro e escolha. Nada de enfeite colorido.
- **O escolhido vira placa acesa:** fundo amarelo, tinta escura. Serve de foco para teclado e controle e se vê de longe.
- **A planta da fase** é imagem de primeira classe: está na montagem da partida, na pausa, no carregamento e no minimapa, sempre com o mesmo traço.

## Paleta

| Papel | Nome | Cor | Sobre a noite | Sobre o painel | Sobre o alto |
|---|---|---|---|---|---|
| Fundo | Noite | `#1A2136` | | | |
| Superfície | Painel | `#252E49` | | | |
| Superfície de controle | Alto | `#334063` | | | |
| Lâmpada apagada, divisão | Linha | `#5E6E96` | 3,2 | 2,6 | 2,0 |
| Texto | Texto | `#EEF2FA` | 14,2 | 12,0 | 9,1 |
| Texto de apoio | Apoio | `#B3BFD8` | 8,6 | 7,3 | 5,5 |
| Destaque, escolha, feito | Lâmpada | `#FFD66B` | 11,5 | 9,6 | 7,3 |
| Aliado (Polícia nos modos de time) | Azul | `#74B9FF` | 7,7 | 6,5 | 4,9 |
| Inimigo (Ferrugem nos modos de time) | Laranja | `#FF9A5C` | 7,6 | 6,4 | 4,9 |
| Perigo, vida baixa, recusa | Perigo | `#FF6B78` | 5,8 | 4,9 | 3,7 |
| Dinheiro | Dinheiro | `#86E3A6` | 10,3 | 8,7 | 6,6 |

Contraste calculado pela fórmula da WCAG. Texto comum fica em 4,5 ou mais; `Linha` nunca é texto; `Perigo` sobre `Alto` só em número grande. Tinta escura sobre a Lâmpada tem 11,5.

Azul e laranja continuam distintos nos tipos comuns de daltonismo. Mesmo assim, time nunca depende só da cor: o seu fica sempre à esquerda, aliado tem marca sobre a cabeça e inimigo não.

Nos modos de time a cor segue a farda, como no resto do jogo: quem joga pela Ferrugem é laranja. No Cada um por si não há aliado: cada nome leva a cor da farda de quem é, e o seu vai em Lâmpada.

## Letra

| Uso | Fonte | Corpo em 1080p |
|---|---|---|
| Títulos, nomes de fase, números | Big Shoulders Display, Black e ExtraBold | 148, 64, 44, 32 |
| Texto, rótulos, botões | Barlow Semi Condensed, Medium e SemiBold | 24, 22, 18 |

Big Shoulders vem do letreiro ferroviário e industrial americano: alta, estreita e pesada, cabe nome comprido e se lê de relance. Barlow vem das placas de estrada e some atrás do conteúdo. As duas são OFL e têm todos os acentos. Nada abaixo de 18 em 1080p (12 em 720p). Frases em caixa normal, sem rótulo todo em maiúsculas.

## Grade e espaço

- Referência de 1920 × 1080. A escala aumenta a área e nunca corta: 1280 × 720 usa 0,67; 3440 × 1440 usa 1,33 e sobra largura.
- Margem de 72 nas telas e 36 no HUD. Em tela larga o conteúdo do menu para em 2200, centrado; o HUD para em 2320.
- Espaços: 4, 8, 12, 16, 24, 36, 72. Canto de 3 em tudo.
- HUD: estado seu embaixo à esquerda, arma embaixo à direita, mapa em cima à esquerda, placar em cima no centro, abates em cima à direita. O centro fica livre.

## Movimento

- Resposta a ação em 90 a 140 ms: foco, apertar, trocar de aba.
- Um só momento encenado: na abertura, as lâmpadas acendem de ponta a ponta e o título entra.
- No HUD, só o que mudou se move. Com **Reduzir efeitos**, o clarão vira véu cinza e o abalo não treme a tela.

## Telas

- **Menu:** Partida livre, Rede local, Configurações, Créditos, Sair. Os cinco modos ficam no trilho de baixo.
- **Montar a partida:** modo em abas no alto (LB/RB ou Q/E), cenário e planta à esquerda, lado e regras à direita. Combinação sem tempo e sem limite de abates fica desligada. Conquista aparece como "Em breve".
- **Rodadas:** empate é marca clara sobre o trilho, sem lado.

## Peças

Estilo todo em `UI/Resources/DeadlockUi/Theme.uss`. `Deadlock > Interface > Montar recursos` recria o `PanelSettings` e o `Assets.asset`.

## Capturas

Em [telas/](telas/), uma pasta por resolução, feitas com o `DemoHost` por `Deadlock > Interface > Capturar telas`, sem entrar no Play. A captura também lista texto cortado, foco que as setas não alcançam e controle que o mouse não acerta.
