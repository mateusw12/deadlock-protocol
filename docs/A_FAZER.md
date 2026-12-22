# A fazer

## 1. Modo principal: 5 contra 5 com bomba

**Situação:** não iniciado. Anotado em 22/12/2026.

### Decidido

- Dois times de 5, Polícia contra Ferrugem. O jogador escolhe o time; os outros nove são bots.
- Rodadas de plantar e desarmar a bomba, no ponto A ou no B.
- Compra no início de cada rodada e troca de lado no meio da partida.
- Vira o modo principal do menu. Campanha e Partida Livre continuam como modos secundários.
- Online fica para a versão em Unity. Aqui a regra já nasce separada do desenho, para poder ser portada.

### Regras propostas (valores a ajustar jogando)

| Item | Proposta |
|---|---|
| Vitória da partida | Primeiro a 7 rodadas; troca de lado depois da 6ª; empate em 6 a 6 vale mais uma rodada |
| Compra | 15 s, parado na base |
| Rodada | 1 min 45 s |
| Plantar | 3 s parado, só dentro de A ou B |
| Explosão | 40 s depois de plantada |
| Desarmar | 7 s parado; interrompeu, recomeça |
| Quem morre | Só volta na rodada seguinte e assiste a um aliado |
| Fogo amigo | Mesma opção da Partida Livre |

**Ataque vence** ao eliminar a defesa ou explodir a bomba. **Defesa vence** ao desarmar, ao eliminar o ataque antes de a bomba ser plantada ou quando o tempo acaba sem bomba plantada. Depois de plantada, o relógio da rodada para de valer e eliminar o ataque não basta: é preciso desarmar.

A bomba começa com um atacante. Se ele cai, ela fica no chão e qualquer atacante a recolhe ao passar.

**Dinheiro** é só da partida e não se mistura com os créditos da campanha: valor inicial, prêmio por abate, por vitória, por plantar e por desarmar, e um valor menor para quem perde. Quem sobrevive mantém as armas; quem morre perde.

### O que já existe e o que falta

| Parte | Já existe | Falta |
|---|---|---|
| Times, nomes e roupas | `src/match/squads.ts`, `roster.ts` | Separar time (Polícia, Ferrugem) de lado (ataque, defesa) |
| Partida | `TeamMatch.ts`: mata-mata com retorno em 4 s | Regra de rodadas em arquivo próprio, sem retorno |
| Placar | `Scoreboard.ts`: conta abates | Contar rodadas e dinheiro |
| Nascimento | `spawns.ts`: sorteia as duas bases | Bases fixas por lado em cada mapa |
| Mapas | Cinco cenários da campanha | Pontos A e B, bases e pelo menos dois caminhos para cada ponto |
| Bots | Procuram combate e avançam em grupo | Plantar, defender ponto, girar para o outro, desarmar, recolher a bomba, comprar |
| Loja | Loja da campanha, com créditos do save | Compra rápida na rodada, com o dinheiro da partida |
| Tela | `MatchHud.ts`, minimapa, placar no Tab | Rodadas, dinheiro, A e B, bomba, barra de plantar e desarmar, assistir aliado |
| Modelos e sons | Granadas e barris que explodem | Bomba no chão e na mão, bipe que acelera, explosão grande, avisos |

### Etapas

1. **Regra pura:** rodadas, bomba, dinheiro e troca de lado, com testes e sem desenho.
2. **Um mapa:** marcar A, B e bases em um cenário e testar que os dois times alcançam os dois pontos em tempo parecido.
3. **Bots:** jogar o objetivo. Teste: partidas só de bots terminam, com vitórias dos dois lados.
4. **Jogador:** plantar, desarmar, comprar e assistir a aliado.
5. **Tela, sons e modelo da bomba.** As telas novas passam por aprovação visual antes do código.
6. **Menu:** o modo vira a primeira opção.
7. **Outros mapas:** adaptar os que servirem, com melhoria gráfica junto.

### Pronto quando

- Uma partida completa vai do menu ao resultado, com troca de lado, sem erro no navegador.
- Há testes para cada forma de vencer a rodada, para a queda da bomba e para o dinheiro.
- Nenhum lado vence muito mais que o outro em uma série de partidas só de bots.
- O desempenho em qualidade baixa fica perto do da Partida Livre atual (cerca de 60 FPS).

## 2. Pendências menores

- Mangas em primeira pessoa são verdes nos dois times; deveriam ter a cor do time.
- A Polícia quase some de longe em lugar escuro, como a garagem.
- Medir o desempenho com 8 contra 8 e os times novos em qualidade média e alta.
- Itens do mapa não reaparecem na Partida Livre.
- Cúpula da luminária continua clara depois de quebrada.
- `rotary` mostra dois triângulos pretos em primeira pessoa.
- Pequena dobra na base do polegar em `smg`, `carbine` e `dmr`.
