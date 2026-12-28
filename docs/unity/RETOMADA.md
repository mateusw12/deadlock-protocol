# Situação e próximos passos (27/12/2026)

Trabalho direto na `main`, sem push. A lista completa do que vem depois está em [CONTEUDO.md](CONTEUDO.md), as mecânicas em [MECANICAS.md](MECANICAS.md) e os pedidos do dono em [DECISOES.md](DECISOES.md).

## Em andamento

| Frente | Feito | Falta |
|---|---|---|
| Neve | Relevo, cristais e luz no shader; beirada arredondada; pingentes afinados; montes de neve com forma própria (`SolidShape.Heap`); relevo miúdo e pisada de cada passo, do jogador e dos soldados | - |
| Vila na montanha | Ruas, fachadas, interiores, fumaça nas chaminés, ladeiras com beira de neve e arrimo, moita de pinheiros em um modelo só. No Alto, no Editor: 1.300 a 4.500 draws, 8 a 13 ms de placa e 19,5 ms por quadro em jogo (cerca de 51 FPS) | Draws das ruas abertas; medir em build |
| Cidade destruída | Veículos, entulho, pneus, sucata e pontos de ônibus com modelo; três fumaças simuladas; modo Bomba na metade leste (`ArenaRuins.Bomb`: A na travessa do Banco, B no tanque do Posto; ataque vence 52% entre bots); sombra e interiores mais claros (`LevelEnv.Shade` e `Indoor`); 20 luzes. No Alto, no Editor: 1.300 a 5.900 draws e 8 a 16 ms de placa | Draws das ruas abertas |
| Base na neve | Pronta: regras, planta, objetos, neve e luz conferidos em foto. No Alto, no Editor: 1.150 a 5.800 draws e 11 a 17 ms de placa; quadro de 22 ms em jogo | Draws no pátio e nas ruas |
| Acessórios de arma | Regras, bots, compra, 15 modelos em primeira pessoa, na mão dos soldados e no chão, tela Arsenal e loja da partida; luneta só na Sucuri e na Mandacaru (pedido do dono) | Lanterna |
| Armas novas | Varn .45, Lodek 9, Bacamarte, Hadrek 45, Coral e Terçado: regras, modelo, mãos, sons e loja | Os bots só usam as que acham no chão |
| Extintor | Três modelos, pino, mangueira e jato em primeira pessoa, pó no chão, furo e estouro | Apagar fogo, com a regra de fogo |

## Escrito, mas ainda não visto em jogo

- Tiro que atravessa, pular obstáculos e marcar no mapa.
- Som do silenciador (o clarão já foi conferido).
- Sons de chuva, pingos e passos molhados: ninguém ouviu ainda.

## Depois

1. Ligar as quatro primeiras skins aos soldados na partida.
2. Morros ao fundo com chuva e neve: conferir se deixaram de parecer recortes lisos.
3. Imagem de abertura e retratos com os soldados novos (`tools/unity/ui/KeyArt.cs`).
4. Texturas de objetos em 2K e sons de impacto.
5. FPS da Avenida: no Editor deu cerca de 46 no Ultra e 51 no Low, com a máquina ocupada; a placa no Ultra trabalha mais que antes (6.192 draws no saguão contra 3.601). Medir numa build e reduzir.
6. Bateria completa de [TESTES.md](TESTES.md) e uma build para confirmar o FPS fora do Editor.
7. Antes de publicar: conferir o nome por causa do *Deadlock* da Valve e a autoria de 80 sons do pacote `lavender-cc0-sounds`.

## Regras de trabalho

No máximo 3 agentes. Parar em 95% do uso da seção e esperar a renovação. O número que vale é o do `/usage`. Commits pequenos, sem push.
