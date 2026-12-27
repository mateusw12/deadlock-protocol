# Situação e próximos passos (27/12/2026)

Branch `feat/unity-migration`, sem push; a `main` local acompanha. A lista completa do que vem depois está em [CONTEUDO.md](CONTEUDO.md), as mecânicas em [MECANICAS.md](MECANICAS.md) e os pedidos do dono em [DECISOES.md](DECISOES.md).

## Em andamento

| Frente | Feito | Falta |
|---|---|---|
| Vila na montanha | Neve, telhados e pinheiros; fotos conferidas | Ruas, fachadas e interiores (sendo feitos); reduzir a quantidade de sólidos; fumaça nas chaminés; fotos e FPS |
| Cidade destruída | Primeira versão das regras e da planta | Entorno, padrão de detalhe, 2 testes que ainda falham (`NinguemEnxergaOVazio(7)` e `FasesACeuAbertoTemEntornoEAsFechadasNao`), fotos e FPS |
| Base na neve | Regras e planta; testes passam | Gerar a arte na Unity (materiais `corrugatedTint` e `labFloor` e 8 objetos), fotos e FPS |
| Acessórios de arma | Regras, bots, compra, 13 modelos, encaixe na arma em primeira pessoa e tela Arsenal | Gerar os prefabs na Unity e ver tudo em jogo; mostrar na arma dos outros soldados; modelo das coronhas; ficha com acessórios na loja da partida |
| Tempo de carregamento | Medição por etapa em `tools/unity/game/Load.cs` (sendo feita) | Achar e corrigir a causa da demora em Avenida e Mercado |

## Escrito, mas ainda não visto em jogo

- Tiro que atravessa, pular obstáculos e marcar no mapa.
- Som e clarão do silenciador.
- Bomba nova, plantada e vista de perto.

## Depois

1. Ligar as quatro primeiras skins aos soldados na partida.
2. Morros ao fundo dos mapas abertos: ainda parecem recortes lisos.
3. Imagem de abertura e retratos com os soldados novos (`tools/unity/ui/KeyArt.cs`).
4. Texturas de objetos em 2K e sons de impacto.
5. Bateria completa de [TESTES.md](TESTES.md) e uma build para confirmar o FPS fora do Editor.
6. Antes de publicar: conferir o nome por causa do *Deadlock* da Valve e a autoria de 80 sons do pacote `lavender-cc0-sounds`.

## Regras de trabalho

No máximo 3 agentes. Nada novo acima de 90% do uso da seção; parar em 95% e esperar a renovação. O número que vale é o do `/usage`. Commits pequenos, sem push.
