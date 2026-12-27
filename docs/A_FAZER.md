# A fazer

## 1. Modo principal: 5 contra 5 com bomba

**Situação:** etapas 1 a 6 prontas em 23/12/2026 (`src/match/bomb/`), e a 7 pronta para a Avenida do Relógio. Joga-se pelo menu, em **Modo bomba**. Próxima: etapa 7.

### Decidido

- Dois times de 5, Polícia contra Ferrugem. O jogador escolhe em qual começa; os outros nove são bots.
- Rodadas de plantar e desarmar a bomba, no ponto A ou no B.
- Compra no início de cada rodada e troca de lado no meio da partida.
- Desarmar leva 15 s na mão e 7 s com o kit, que só a defesa compra (400 do dinheiro da partida). O kit se perde com quem morre.
- A Ferrugem sempre ataca e a Polícia sempre defende: na troca de lado, os jogadores trocam também de time e de roupa.
- Vira o modo principal do menu. Campanha e Partida Livre continuam como modos secundários.
- Rede local para dois jogadores já existe na Partida Livre (`src/net`); no modo com bomba, fica para depois. Online pela internet fica para a versão em Unity. Aqui a regra já nasce separada do desenho, para poder ser portada.

### Regras propostas (valores a ajustar jogando)

| Item | Proposta |
|---|---|
| Vitória da partida | Primeiro a 7 rodadas; troca de lado depois da 6ª; empate em 6 a 6 vale mais uma rodada |
| Compra | 15 s, parado na base |
| Rodada | 1 min 45 s |
| Plantar | 3 s parado, só dentro de A ou B |
| Explosão | 40 s depois de plantada |
| Desarmar | 15 s parado, ou 7 s com kit; interrompeu, recomeça |
| Quem morre | Só volta na rodada seguinte e assiste a um aliado |
| Fogo amigo | Mesma opção da Partida Livre |

**Ataque vence** ao eliminar a defesa ou explodir a bomba. **Defesa vence** ao desarmar, ao eliminar o ataque antes de a bomba ser plantada ou quando o tempo acaba sem bomba plantada. Depois de plantada, o relógio da rodada para de valer e eliminar o ataque não basta: é preciso desarmar.

A bomba começa com um atacante. Se ele cai, ela fica no chão e qualquer atacante a recolhe ao passar.

**Dinheiro** é só da partida e não se mistura com os créditos da campanha: valor inicial, prêmio por abate, por vitória, por plantar e por desarmar, e um valor menor para quem perde. Quem sobrevive mantém as armas; quem morre perde.

### O que já existe e o que falta

| Parte | Já existe | Falta |
|---|---|---|
| Times, nomes e roupas | `src/match/squads.ts`, `roster.ts` | Trocar a roupa dos personagens na troca de lado |
| Partida | `TeamMatch.ts`: mata-mata com retorno em 4 s | Regra de rodadas em arquivo próprio, sem retorno |
| Placar | `Scoreboard.ts`: conta abates | Contar rodadas e dinheiro |
| Nascimento | `spawns.ts`: sorteia as duas bases | Bases fixas nos outros mapas (Galpão 12 e Avenida do Relógio prontos em `bomb/arenas.ts`) |
| Mapas | Cinco cenários da campanha | Marcar pontos e bases nos outros três (Galpão 12 e Avenida do Relógio prontos) |
| Bots | Procuram combate e avançam em grupo | Pronto; no difícil e no muito difícil lutam em equipe e lançam granadas (`src/enemies/doctrine.ts`) |
| Loja | Compra na rodada, com tela própria na tecla B (`BuyMenu.ts`) | Pronto |
| Tela | Rodadas, dinheiro, A e B, bomba, plantio, desarme, quem assiste, fim de rodada, troca de lado e resultado (`BombHud.ts`, `screens/bomb.ts`) | Pronto |
| Modelos e sons | Bomba no chão, plantada e nas costas do bot, bipe que acelera, explosão grande (`BombView.ts`) | Bomba na mão do jogador enquanto planta |

### Etapas

1. **Regra pura (pronta):** rodadas, bomba, dinheiro e troca de lado, com testes e sem desenho.
2. **Um mapa (pronta):** Galpão 12. Ataque nasce no pátio, sob a marquise; defesa, no depósito sob o mezanino; A no corredor oeste e B entre as esteiras da triagem. Com bots andando, a defesa chega cerca de 5 s antes nos dois pontos; se ela vencer demais na etapa 3, aproximar a base do ataque.
3. **Bots (pronta):** compram, plantam, guardam os pontos, trocam de ponto, recolhem a bomba e desarmam (`BombPlay.ts`, `Tactics.ts`, `arsenal.ts`). Rodadas vencidas pelo ataque, em séries de 55 a 142 rodadas só de bots, já com o kit: 64% no fácil, 50% no normal, 42% no difícil (386 rodadas) e 60% no muito difícil (609), já com a estratégia em equipe. No muito difícil os dois lados lutam de esconderijos: na defesa, um espia e outro espera em emboscada; o ataque entra por dois lados, cega a porta vigiada e, depois de plantar, se esconde em volta da bomba.
4. **Jogador (pronta):** segurar E planta ou desarma, e enquanto isso ele não anda nem atira. A bomba caída é recolhida ao passar. Na compra fica parado na base; o que compra veste na hora. Caído, assiste a um aliado depois de 2 s: atirar passa ao próximo, mirar volta e o mouse gira a câmera. Os bots entram no ponto que ele escolher com a bomba e dão cobertura quando ele desarma. Todos começam iguais: melhorias e equipamento da campanha não valem aqui, só a faca. O escudo ficou de fora.
5. **Tela, sons e modelo da bomba (pronta):** loja na tecla B, contagem exata da bomba para os dois times, bipe que acelera, fim de rodada, troca de lado e resultado. A explosão fere e empurra quem está a até 20 m e conta como morte pela bomba, sem abate para ninguém. Quem cai na pausa depois da rodada perde o que levava.
6. **Menu (pronta):** **Modo bomba** é a primeira opção e abre a tela de montar a partida: time em que começa, dificuldade dos bots e fogo amigo, guardados para a próxima vez (`bombSetup`).
7. **Outros mapas (em andamento):** adaptar os que servirem, com melhoria gráfica junto. O cenário se escolhe na tela de montar a partida.
   - **Avenida do Relógio (pronta):** ataque nasce no recuo da praça, atrás do quarteirão; defesa, no vão entre dois prédios ao norte; A no beco oeste e B no canteiro de obra a leste do cruzamento (`buildingLot`). O ataque leva cerca de 17 s até cada ponto e a defesa chega entre 1 e 4 s antes. Para isso abriram-se a viela do meio, a oeste, e a viela e o quintal a leste, que antes eram fechados. Rodadas vencidas pelo ataque, só com bots, em séries de 114 a 129 rodadas: 34% no fácil, 56% no normal, 61% no difícil e 64% no muito difícil, antes do reforço do ataque no muito difícil.
   - **Faltam:** Estação Lameiro, Complexo Ícaro e Cais Morto.

### Pronto quando

- Uma partida completa vai do menu ao resultado, com troca de lado, sem erro no navegador.
- Há testes para cada forma de vencer a rodada, para a queda da bomba e para o dinheiro.
- Nenhum lado vence muito mais que o outro em uma série de partidas só de bots.
- O desempenho em qualidade baixa fica perto do da Partida Livre atual (cerca de 60 FPS).

## 2. Pendências menores

- Loja da Partida Livre (`FreeShop.ts`, tecla B, também em rede): começa com 800, cada abate rende 300 e abater aliado custa 300. Na versão Unity (`FreeShop.cs`) os bots também compram, desde 27/12/2026: começam com a submetralhadora e 800, juntam para a arma do jeito deles e depois compram colete, sempre ao voltar a campo. Em partidas de 5 min só de bots, metade troca de arma por volta dos 3 min. Falta ajustar os valores jogando. Nesta versão web os bots não compram.
- Partida Livre 8 contra 8 é pesada em vídeo integrado. Medido em 23/12/2026 na Avenida do Relógio, 1920x1080, Intel UHD 770, resolução automática desligada: 73 FPS em baixa, 30 em média e 13 em alta. Falta medir em placa dedicada.
