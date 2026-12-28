# Interface de Deadlock Protocol

Segunda direção de arte (24/12/2026). A primeira, azul-noite com lâmpadas amarelas, foi reprovada: cor, cara de site e menus.

Estado: todas as telas estão nesta direção. Imagens em `docs/unity/telas`.

## O que a pesquisa mostrou

| Fonte | O que se tira |
|---|---|
| Counter-Strike 2, HUD ([Dexerto](https://dexerto.com/counter-strike-2/cs2-hud-changes-leave-players-nostalgic-for-csgos-old-display-2331423)) | A queixa foi trocar a contagem de vivos por imagem: quem está de pé tem que ser lido de relance, junto do relógio |
| Menus de Modern Warfare II ([Kotaku](https://kotaku.com/call-of-duty-mw2-modern-warfare-multiplayer-ui-menu-1849715947), [GamesRadar](https://www.gamesradar.com/modern-warfare-2-menus-are-confusing-the-hell-out-of-players)) e Battlefield 6 ([PC Gamer](https://www.pcgamer.com/games/fps/battlefield-6s-netflix-ui-has-already-been-rejected-and-redesigned-by-players-and-im-on-board)) | Fileiras de cartões grandes ("menu de streaming") foram rejeitadas: escondem o que se procura e pedem rolagem. Lista vertical resolve; imagem entra como fundo e como apoio |
| Battlefield 6, letra ([Fonts In Use](https://fontsinuse.com/uses/71228/battlefield-6-video-game)) | Título em letra estreita e muito pesada, com uma segunda letra neutra para o resto |

A posição dos elementos (vida embaixo à esquerda, arma embaixo à direita, relógio no alto) é convenção do gênero. Nenhum logotipo, ícone, fonte ou arte de outro jogo foi usado.

## Ideia

**Noite de operação no pátio de trens.** A imagem do jogo ocupa a tela inteira e dá a cor; a interface é osso e preto, chapada, por cima dela.

1. **A imagem é a tela.** Nada de painel: o texto fica sobre a arte, com um escuro que some para o centro.
2. **O escolhido é uma placa clara com letra preta.** No menu ela nasce na borda da tela. É o único bloco sólido, então o foco se vê de longe, com qualquer aparelho.
3. **Cor só com função:** azul e laranja são times, verde é começar e dinheiro, vermelho é perigo. Todo o resto é osso, cinza e preto.

## Paleta

| Papel | Token | Cor | Contraste sobre o preto |
|---|---|---|---|
| Fundo | `--night` | `#0C0E10` | |
| Superfície opaca | `--panel` | `#15181B` | |
| Superfície alta | `--high` | `#262A2E` | |
| Risco e divisão, nunca texto | `--line` | `#575D62` | 2,9 |
| Texto | `--text` | `#F2F0EA` | 17,0 |
| Apoio | `--soft` | `#B4B7B8` | 9,6 |
| Escolhido (placa) | `--lamp` | `#EDEAE0` | 16,1 |
| Polícia | `--police` | `#82B4E6` | 8,9 |
| Ferrugem | `--rust` | `#EB9748` | 8,3 |
| Perigo, bomba, vida baixa | `--danger` | `#F2594B` | 5,8 |
| Dinheiro | `--money` | `#A9CC83` | 10,7 |
| Começar | `--go` | `#86BF5B` | 8,9 |

Contraste pela fórmula da WCAG. Sobre a partida: `rgba(12,14,16,0.74)` atrás de número e linha de abate. As mesmas cores estão em `Kit/Look.cs`.

Time nunca depende só da cor: o seu fica à esquerda, e aliado tem marca sobre a cabeça.

## Letra

| Uso | Fonte | Corpo em 1080p |
|---|---|---|
| Item de menu, modo, mapa, time, números do HUD | Big Shoulders Display Black, em maiúsculas | 118, 92, 56, 46, 40, 28 |
| Rótulo, opção, tecla, texto | Barlow Semi Condensed Medium e SemiBold, em caixa normal | 22, 20, 18 |

Maiúscula só na letra pesada (`Kit.Caps`). Nada abaixo de 18 em 1080p. As duas fontes são OFL e têm os acentos.

## Marca

Um D de aço trancado por um ferrolho de latão: o *deadlock* ao pé da letra. O latão não é cor de time. Arquivos em `docs/unity/marca`: horizontal, empilhada, símbolo e ícone, com fundo transparente.

Para refazer: `tools/blender/logo.py` desenha as três imagens em 3D, `tools/unity/ui/logo.py` gera os tamanhos e **Deadlock > Interface > Marca e ícone** liga o ícone e a primeira tela ao programa. De 48 px para baixo, o ícone usa o mesmo desenho chapado.

## Grade

- Referência de 1920 × 1080, escala por expansão: 1280 × 720 usa 0,67 e 3440 × 1440 usa 1,33, sobrando largura.
- Margem de 72 nos menus e 36 no HUD. Conteúdo encostado nas bordas, nunca centrado em bloco. O que é diálogo pode ficar no centro.
- Espaços: 4, 8, 12, 16, 24, 48, 72. Canto reto em tudo.
- Separação por risco de 1 px ou por espaço. Sem contorno em volta de grupo e sem caixa dentro de caixa.

## Regras de peça

- **Item de menu:** só texto; vira placa ao receber foco.
- **Cartão com imagem** (modo, mapa, time): a imagem enche o cartão, o texto fica embaixo sobre o escuro. Só para o que tem imagem própria.
- **Opção:** nome à esquerda, `‹ valor ›` à direita, risco embaixo. Setas trocam. Fileira de casas só quando ver todas ajuda (clima, duração).
- **Botão verde:** um por tela, e só o que começa a partida.
- **Teclas** no rodapé, conforme o aparelho em uso.
- **Barra** contínua de 4 a 8 px, sem segmentos.

## Movimento

- Foco e aperto em 110 ms; imagem do cartão cresce 7% em 220 ms.
- No HUD só se move o que mudou. **Reduzir efeitos** troca o clarão por véu cinza e tira o tremor.

## Telas

- **Menu:** marca no alto, lista à esquerda, última partida e os outros modos embaixo à direita.
- **Montar a partida:** foto do mapa cheia. Modos no alto (Q/E ou LB/RB), mapas à esquerda, planta, nome e **clima** no meio, time e regras à direita. A planta fica sobre a foto, em traço claro.
- **Abertura:** a marca sozinha no preto, já na primeira tela do programa; 2,6 s depois, as artes dos modos com a marca embaixo. A barra corre desde o começo, com o que está sendo lido: armas, soldados e capas dos mapas. Qualquer tecla passa.
- **Loja:** a tela toda, uma coluna por tipo, silhueta grande, preço em verde. Dois números compram. O que não dá para comprar fica apagado, com o motivo.
- **Arsenal:** armas à esquerda, acessórios por encaixe no meio e, à direita, o que o acessório em foco muda: verde ajuda, vermelho custa. Escolher compra, põe ou tira.
- **Placar, fim de rodada e troca de lado:** retrato, nome e número do time; a sua linha é a placa clara. O fim de rodada é uma faixa de ponta a ponta na cor de quem venceu, com a linha das rodadas e o dinheiro embaixo. O resto do HUD sai de trás.
- **Pausa e fim de partida:** a mesma lista do menu, na borda esquerda. A pausa mostra a planta; o fim, o placar.
- **Configurações:** abas no alto (Q/E ou LB/RB). À direita, o que faz a opção em foco ou sob o mouse e quanto o nível gráfico usa da memória da placa.
- **Carregamento:** foto do mapa cheia, nome enorme, times, missão e teclas; a barra é a borda de baixo da tela.
- **Rede local:** no menu fica desativada, com "em breve", até o host mandar `SetupVm.Lan = true`.
- **Dano e vida baixa:** vinheta vermelha que some para o centro (`Vignette`), nunca moldura.
- **HUD de Bomba:** mapa em cima à esquerda; placar, vivos e relógio no alto; vida e dinheiro embaixo à esquerda; munição e armas embaixo à direita; abates em cima à direita. O centro fica livre.

### Conquista

As regras ainda não existem no Core; a tela está pronta e usa só o estado abaixo. Setor é um quadrado com a letra, na cor do dono; quem toma sobe por dentro dele.

- `HudState.Sectors`, `SectorCount`: um `SectorMark` por setor (letra, lugar, dono, quem toma, progresso, disputa, gente dos dois lados). Lados sempre do ponto de vista de quem joga.
- `HudState.InSector` (conta de 1; 0 é fora), `GoalPoints`, e `Ours`/`Theirs` como pontos.
- `HudState.ShowMap` abre o mapa grande. Quem cai vê o mesmo mapa, com `RespawnIn`, e escolhe onde voltar: `HudView.DeployPick` (0 é a base) ou o aviso `HudView.Deployed`. `UiRoot.WantsCursor` já conta com isso.
- `ModeVm.Points` e `MatchSetup.Points`: pontos para vencer, na montagem.

### Clima e tamanho de time

- `LevelVm.Weathers`: climas fixos que o mapa aceita (padrão: todos menos neve). **Dinâmico** sempre aparece.
- `LevelVm.MaxPerTeam`: 8 nos mapas pequenos, 16 nos grandes. Corta `ModeVm.PerTeam`, e o dobro dele corta `ModeVm.Players`: mande as listas inteiras.
- `MatchSetup.Weather`: o escolhido. Se o mapa novo não aceita, volta para Dinâmico.

## Imagens de fundo

Ficam em `UI/Resources/DeadlockUi/Art`: `menu.jpg` (2560 × 1440), `mode_<modo>.jpg` (800 × 640), `yard.jpg` (1920 × 1080) e `team_<time>.png` (720 × 988). As duas últimas aparecem quando `IUiHost.Photo` e `TeamPhoto` devolvem nulo. Para trocar, substitua o arquivo ou responda em `Look.ArtSource`.

São renders da arte do próprio jogo. Quando os soldados mudarem, refaça:

1. `tools/unity/u.sh script run --file <repo>/tools/unity/ui/KeyArt.cs --entry KeyArt.Run --args '["menu,mode_teams","<pasta>",2560,1440]'` (modos: 1600 × 1280).
2. `python tools/unity/ui/keyart.py <pasta> <saída.jpg> menu 2560 1440` (`mode_conquest`, `yard` e `hud` levam `dia` no fim; `team_*` leva `recorte` e sai em PNG).

## Peças e capturas

Estilo todo em `UI/Resources/DeadlockUi/Theme.uss`. `Deadlock > Interface > Montar recursos` recria o `PanelSettings` e o `Assets.asset`. `UiCapture.Run(largura, altura, "menu,setup-bomb")` captura sem entrar no Play e lista texto cortado, foco que as setas não alcançam e controle que o mouse não acerta. O fundo do HUD nas capturas é montagem (`UI/Dev/DeadlockUiDemo/hud.jpg`), não partida.

`UI/Dev` é só do Editor: `DemoHost` compila com `UNITY_EDITOR` e as imagens de demonstração ficam fora de `Resources`. Nada disso entra no jogo pronto.
