# Situação e próximos passos (27/12/2026)

Branch `feat/unity-migration`, sem push; a `main` local acompanha. A lista completa do que vem depois está em [CONTEUDO.md](CONTEUDO.md), as mecânicas em [MECANICAS.md](MECANICAS.md) e os pedidos do dono em [DECISOES.md](DECISOES.md).

## Em andamento

| Frente | Feito | Falta |
|---|---|---|
| Neve | Relevo, cristais e luz no shader; beirada arredondada; pingentes afinados | Conferir nas fotos da Vila e da Base na neve |
| Vila na montanha | Ruas, fachadas, interiores e fumaça nas chaminés | FPS em jogo; reduzir a quantidade de sólidos |
| Cidade destruída | Veículos, entulho, pneus, sucata e pontos de ônibus com modelo; três fumaças simuladas; sombra mais clara; 20 luzes. No Alto, no Editor: 1.300 a 5.900 draws e 8 a 16 ms de placa | Interiores ainda escuros; marca no capô da ambulância; draws das ruas abertas. O modo Bomba ainda não tem pontos neste mapa |
| Base na neve | Regras e planta; testes passam | 8 objetos, fotos e FPS |
| Acessórios de arma | Regras, bots, compra, 13 modelos na arma em primeira pessoa e tela Arsenal | Mostrar na arma dos outros soldados; modelo das coronhas; ficha com acessórios na loja da partida |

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
6. Alicate na mão ao desarmar com o kit (hoje não aparece nada).
7. Bateria completa de [TESTES.md](TESTES.md) e uma build para confirmar o FPS fora do Editor.
8. Antes de publicar: conferir o nome por causa do *Deadlock* da Valve e a autoria de 80 sons do pacote `lavender-cc0-sounds`.

## Regras de trabalho

No máximo 3 agentes. Parar em 95% do uso da seção e esperar a renovação. O número que vale é o do `/usage`. Commits pequenos, sem push.
