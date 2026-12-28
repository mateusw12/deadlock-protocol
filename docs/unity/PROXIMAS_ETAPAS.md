# Próximas etapas: objetos vivos, progresso e campanha

Pedidos do dono em 27/12/2026, com sugestões. **Etapas 1, 2 e 3 feitas em 27/12/2026; o resto não foi aprovado em detalhe.** Números, nomes e preços são ponto de partida e se ajustam jogando.

O que já estava combinado (mapas, armas, acessórios, mecânicas) continua em [CONTEUDO.md](CONTEUDO.md) e [MECANICAS.md](MECANICAS.md).

## Resumo e ordem sugerida

Tamanho: **P** é ajuste no que existe, **M** pede regra nova ou alguns modelos, **G** junta as duas coisas em quantidade.

| Etapa | O que entra | Tamanho | Depende de |
|---|---|---|---|
| 1 (feita) | Opções de clima e sombra | P | - |
| 2 (feita, com sobras) | Caixas que quebram de verdade, marca de tiro em objeto e lâmpadas | M | - |
| 3 (feita, com sobras) | Pegar, bater e arremessar: cadeira, pneu e caixa | G | 2 |
| 4 (feita, com sobras) | Extintor | M | 3 |
| 5 | Objetos pequenos mais bonitos | G | - |
| 6 | Cenário que varia a cada partida | M | Fica melhor depois da 5 |
| 7 | Níveis e recompensas | M | - |
| 8 | Classes | G | 7 |
| 9 | Campanha, primeiro episódio | G | 2, 3 e 4 enriquecem, mas não travam |
| 10 | Loja com dinheiro real | M | Jogo publicado na Steam |

**Por onde começar:** 1 e 2 juntas. São as mais baratas, aparecem em toda partida e preparam a 3, que é a que mais muda o jeito de jogar. A 5 é quase só modelagem e pode andar em paralelo com qualquer outra.

Toda regra nova segue o padrão atual: fica no Core, com teste, vale para os bots e é decidida por quem hospeda a partida, para funcionar em rede.

## O que já existe

Vale saber antes, porque parte dos pedidos está pronta pela metade.

| Pedido | Hoje | Falta |
|---|---|---|
| Quebrar caixa | Papelão, caixote, engradado, balde, vaso, TV, notebook, cadeira e banco de madeira já se desfazem com tiro, faca e explosão | Os pedaços são lascas genéricas. A caixa passa de inteira a nada, sem estágio danificado. Caixa militar, caixa de munição e um dos caixotes não quebram |
| Marcar tiro | Parede, chão e peça fixa guardam o furo | Objeto solto e porta não guardam: a marca ficaria parada no ar quando eles se mexem |
| Extintor | Três modelos: sai da parede, bate, solta jato, fura, corre e estoura | Apagar fogo, quando a regra de fogo existir |
| Lâmpada | A luminária industrial pendurada balança, solta faísca e apaga | Lâmpada tubular, de parede e de mesa não reagem. O escuro não atrapalha a visão dos bots |
| Cadeira | A de café é empurrada e quebra | Pegar e arremessar. As de escritório e de espera são cenário fixo |
| Pneu | O solto é empurrado por tiro e explosão; o de veículo fura e esvazia | Rolar (na física ele é uma caixa), pegar, arremessar e se desfazer |
| Clima na partida | Já se escolhe **Dinâmico** ou um clima fixo ao montar a partida | Qualidade do clima nas configurações |
| Sombra | Só liga e desliga; a qualidade segue o nível gráfico geral | Escolher a qualidade separada |
| Recompensas | Moedas por partida, fardas por moeda ou objetivo, acessórios por moeda. Fardas de dinheiro real aparecem bloqueadas | Nível, experiência e classes |
| Campanha | Não há na versão Unity. A versão web, já removida, tinha cinco fases com objetivos | Tudo; as regras de objetivo da web (commit `59890a5`) servem de referência |

---

## Etapa 1: opções de clima e sombra

Nas configurações de vídeo:

| Opção | Valores | O que muda |
|---|---|---|
| Qualidade do clima | Automático, Baixo, Médio, Alto, Muito alto | Quantidade de gotas e flocos, respingos, poças, gotas na tela e névoa |
| Qualidade da sombra | Automático, Desligada, Baixa, Média, Alta, Muito alta | Nitidez, distância, suavidade e quantas lâmpadas fazem sombra |
| Clima dinâmico | Ligado, desligado | Com ele desligado, a opção Dinâmico some da montagem da partida e o clima fica fixo |

- **Automático** segue o nível gráfico geral, como hoje, e é o padrão.
- A qualidade do clima só muda o desenho. A chuva abafa som e reduz a visão do mesmo jeito em todos os níveis, para ninguém ganhar vantagem baixando a qualidade.
- A sombra ocupa memória de vídeo. A barra de memória da tela precisa contar com a escolha.

**Pronto quando:** cada opção muda na hora, fica salva ao reabrir, e o FPS foi medido no Baixo e no Muito alto com chuva pesada.

## Etapa 2: caixas, marcas e lâmpadas

> **Feito:** objeto solto guarda o furo, racha, quebra em pedaços próprios e os deixa no chão; faca quebra em poucos golpes; toda lâmpada estoura e apaga, a tubular pisca e a pendente balança com a luz; os bots enxergam menos no escuro.
> **Ficou de fora:** caixas grandes fixas do mapa só guardam marca; caixa de munição só fura; conteúdo sorteado nas caixas; quadro de luz; tubular pendurada por um lado; fio de luz pelo furo. A luz indireta, que é pré-calculada, não escurece com a lâmpada.

**Caixas**
- Três estágios: inteira, danificada (tábua solta, papelão amassado e furado) e quebrada.
- Pedaços próprios de cada tipo, preparados no Blender: tábuas com prego, tampa, retalhos de papelão. Eles caem, batem e param no chão, com limite por nível gráfico.
- A faca hoje tira 12 por golpe, e o caixote aguenta 100: são nove golpes. Sugestão: três ou quatro golpes no caixote e um ou dois no papelão.
- Caixa militar e de munição: metal amassa e fura, madeira quebra.
- **Sugestão:** algumas caixas guardam coisas. Munição, granada, garrafas, papéis que voam. O conteúdo é sorteado com a semente da partida, igual para todos.

**Marcas**
- O furo fica preso ao objeto e anda com ele. Vale para caixa, cadeira, porta, barril e geladeira.
- Risco de faca na direção do golpe.
- Furo em objeto oco deixa passar um fio de luz ou poeira nos níveis Alto e Ultra.

**Lâmpadas**
- Todos os tipos reagem: pendente, tubular, de parede, de mesa e de poste.
- Tiro na lâmpada: estouro, vidro caindo, faíscas e escuro naquele ponto. Tiro no fio ou no suporte: ela balança e a luz varre a sala.
- **Sugestão:** a tubular pisca antes de morrer e pode ficar pendurada por um lado só.
- **Sugestão:** quadro de luz que apaga uma ala inteira, por tiro ou pela tecla de usar.
- Os bots enxergam menos no escuro, e o visor noturno passa a valer a pena. Já estava na lista de mecânicas (número 9).

**Pronto quando:** cada tipo de caixa e de lâmpada reage a tiro, faca e granada; as marcas acompanham o objeto; e uma sala com tudo quebrado não derruba o FPS abaixo do mínimo do nível.

## Etapa 3: pegar, bater e arremessar

> **Feito:** 21 objetos com ficha em `Core/Data/Carries.cs`; pegar, bater, juntar força, arremessar e largar; o objeto segura parte do tiro de frente e se gasta; o botijão estoura nas mãos; o pneu rola; os bots desviam, e nas duas dificuldades mais altas também arremessam.
> **Ficou de fora:** cadeira de escritório e de metal (são cenário fixo); garrafa, lata e caneca (não existem soltas, entram com a etapa 5); papelão tampando a visão; pilha de pneus; pneu queimando; modo em rede.

Uma regra só para todos os objetos, em vez de uma para cada um. Objeto novo entra preenchendo uma ficha.

- **Pegar:** tecla de usar, perto e olhando para ele. A arma é guardada. Trocar de arma larga o objeto.
- **Bater:** botão de tiro. **Arremessar:** botão de mira, segurando para ganhar força.
- **Peso:** quanto mais pesado, mais lento se anda e mais perto cai. Com objeto pesado não se corre.
- **Defesa:** o objeto na mão segura alguns tiros e se desgasta. Cadeira de metal segura mais que a de madeira.
- **Bots:** desviam do que vem voando. No Difícil e no Muito difícil também pegam e arremessam quando estão perto ou sem munição.

| Objeto | Peso | Batida | Arremesso | O que acontece |
|---|---|---|---|---|
| Cadeira de madeira | Médio | 40 | 45 | Quebra no impacto: pés, encosto e lascas |
| Cadeira de metal ou de escritório | Médio | 45 | 50 | Entorta e quica; aguenta uns três usos |
| Pneu | Pesado | 30 | 35 | Rola e quica; derruba quem ele acerta correndo |
| Caixa de papelão | Leve | 5 | 5 | Tampa a visão de quem leva; o conteúdo se espalha |
| Caixote | Pesado | 45 | 55 | Quebra no impacto |
| Garrafa, lata, caneca | Leve | 15 | 20 | O barulho atrai os bots para onde caiu |
| Botijão | Pesado | 45 | 40 | Já explode com tiro: arremessar e atirar no ar |

**Pneu:** precisa de uma forma redonda na física para rolar de verdade. Granada dentro ou ao lado lança o pneu para cima e solta pedaços de borracha. Quando a regra de fogo existir, ele queima com fumaça preta que atrapalha a visão. Pilha de pneus desaba ao ser atingida.

**Cuidado:** objeto que se carrega não pode fechar passagem de vez nem servir de escada para fora do mapa. Granada e tiro sempre desfazem a barricada.

**Pronto quando:** dá para vencer um duelo com uma cadeira, os bots reagem, e os objetos fazem o mesmo em todos os aparelhos.

## Etapa 4: extintor

**Feita.** Na primeira vez que se segura recarregar, a mão esquerda puxa o pino, pega a mangueira e só então o jato sai (1,2 s); depois ele abre na hora. O pó deixa o chão branco. No máximo 3 nuvens ao mesmo tempo, igual em todos os níveis gráficos para ninguém enxergar mais que o outro. Fotos: `tools/unity/game/Cans.cs`. **Sobra:** apagar fogo (item 6) e bots usarem o jato.

Três modelos, que substituem os enfeites atuais nas paredes:

| Modelo | Aparência | Ao ser furado | Efeito especial |
|---|---|---|---|
| Pó químico, 6 kg | Vermelho, mangueira preta, manômetro | Nuvem branca densa por cerca de 6 s | Fecha a visão, como uma granada de fumaça menor |
| Gás carbônico | Cilindro alto, difusor preto em forma de corneta | Jato frio e barulhento, névoa rente ao chão | Empurra o cilindro como foguete e embaça a tela de quem está perto |
| Compacto e velho, 2 kg | Pequeno, enferrujado, tinta descascada | Estoura mais fácil | Leve: o melhor para arremessar |

**O que faz**
1. **Na parede:** a tecla de usar tira do suporte. Tiro fura ou derruba.
2. **Na mão:** botão de tiro bate (55 de dano, lento); segurar a tecla de recarregar solta o jato, que cega de perto; botão de mira arremessa.
3. **Furado:** o jato sai pelo furo, e o cilindro gira e corre pelo chão conforme o lado do buraco.
4. **Estouro:** com dano forte ou explosão por perto. Raio de 3 m, até 60 de dano, empurra e atordoa. É pressão, sem fogo.
5. **Na mão de alguém:** tiro no extintor estoura ali mesmo. Quem carrega corre esse risco.
6. **Com fogo:** quando a regra de fogo entrar, o jato apaga.

**Animação e som:** pino saindo, mangueira balançando, manômetro caindo, pó que assenta e deixa o chão branco por um tempo, chiado que perde força, batida metálica.

**Pronto quando:** os três modelos funcionam na parede, na mão, no ar e estourando, com limite de nuvens ao mesmo tempo por nível gráfico.

## Etapa 5: objetos pequenos mais bonitos

Vários são montados no código com caixas e cilindros coloridos e destoam do resto. Trocar por modelos com textura de até 2K, desgaste e sujeira.

| Prioridade | Objetos |
|---|---|
| 1, aparecem em quase todo mapa | Máquina de refrigerante, cadeira de escritório, banco de espera, computador com monitor e teclado, geladeira |
| 2 | Mesa de escritório, micro-ondas, cafeteira, bebedouro, impressora, telefone, lixeira, ventilador |
| 3 | Fogão, pia, sofá, colchão, estante, quadros, relógio, extensão elétrica |

- Duas ou três variações de cada: nova, usada e destruída.
- **Reação própria**, em vez de só quebrar:
  - **Máquina de refrigerante:** o vidro estoura, latas rolam, a luz pisca. Bater nela solta uma lata.
  - **Computador e TV:** a tela racha, solta faísca e apaga.
  - **Geladeira:** a porta abre, serve de cobertura fraca e derruba o que tem dentro.
  - **Bebedouro:** o galão fura, esvazia e molha o chão.
- Modelo de fora só com licença livre, anotado em [CREDITOS.md](CREDITOS.md).

**Pronto quando:** a troca foi conferida de perto em foto, em todos os mapas, sem passar da memória de vídeo de cada nível.

## Etapa 6: cenário que varia

O mapa continua o mesmo; o recheio muda. Usa a semente da partida, para todos verem igual.

1. **Objetos a mais ou a menos:** cada ponto pequeno tem uma chance de aparecer. Caixas, vasos, cadeiras, lixo.
2. **Troca entre parecidos:** no lugar de um caixote pode vir um barril, uma pilha de pneus ou um carrinho do mesmo tamanho.
3. **Arrumações de sala:** duas a quatro por ambiente. O escritório pode estar em ordem, revirado ou em mudança.
4. **Situação do mapa:** uma por partida, às vezes. Luz caída, alarme tocando, obra, caminhão a mais no pátio.

**Limites:** cobertura grande só troca por outra do mesmo tamanho. No modo Bomba e na Eliminação, a cobertura grande não muda, porque decorar o mapa faz parte do jogo. Nenhum sorteio pode fechar rota nem cobrir ponto de nascimento.

**Opção na montagem da partida:** Cenário fixo ou variado.

**Pronto quando:** um teste gera muitas variações de cada mapa e confirma que todas as rotas continuam abertas e que a vantagem entre os times não muda.

## Etapa 7: níveis e recompensas

**Experiência:** mesma conta das moedas de hoje, por minuto, abate, tiro na cabeça e vitória. Uma partida de 10 minutos com 12 abates, 3 na cabeça e vitória, no Normal, rende 214.

Passar do nível *n* para o seguinte custa 300 + 50 × *n*. O teto é 50. Contando partidas como a do exemplo:

| Nível | Partidas, somando desde o começo | O que libera |
|---|---|---|
| 5 | 8 | Segunda classe à escolha, emblema |
| 10 | 23 | Terceira classe, primeira pintura de arma |
| 20 | 71 | Todas as classes, farda própria, título |
| 30 | 142 | Pintura animada, pose de vitória |
| 50 | 355, cerca de 60 horas | Farda de veterano e **recomeço com insígnia** |

Nos níveis entre esses: moedas, emblemas, adesivos e frases de rádio.

**Outras formas de ganhar**

| Forma | Exemplo |
|---|---|
| Domínio de arma | 50, 150 e 400 abates com a mesma arma liberam pinturas dela |
| Desafios do dia e da semana | Três abates com objeto arremessado; vencer uma rodada só com pistola; apagar dez lâmpadas |
| Feitos raros | Vencer duelo contra três; abater com extintor furado; devolver uma cadeira no ar |
| Coleção de mapa | Vencer em todos os modos do mesmo mapa |

**O que se compra**

| Com moedas do jogo | Com dinheiro real |
|---|---|
| Acessórios de arma, como já é hoje | Fardas especiais |
| Fardas e pinturas | Pinturas, adesivos e amuletos de arma |
| Trocar os desafios do dia | Poses, animações de inspeção e quadros de perfil |
| | Pacote de apoiador e passe de temporada só com aparência |

**Recomendação:** dinheiro real compra só aparência. Isso já está decidido para acessórios, e vale estender a classes, armas e nível. Também recomendo não vender caixa surpresa: o preço e o item ficam sempre à vista. Tudo o que muda a partida continua liberado jogando.

**Pronto quando:** a progressão tem testes, o perfil atual é lido sem perder nada e o fim da partida mostra o ganho com clareza.

## Etapa 8: classes

Counter-Strike não tem classes: ele se apoia na compra. Battlefield tem. A sugestão é usar cada ideia onde ela funciona:

- **Equipes, Conquista e Cada um por si:** com classes.
- **Bomba e Eliminação:** sem classes, só a compra, para continuar justo.

| Classe | Papel | Vantagem | Equipamento próprio | O preço |
|---|---|---|---|---|
| Assalto | Abre caminho | Recarrega 10% mais rápido | Granada extra ou carga de porta | Nenhuma resistência a mais |
| Socorrista | Mantém o time | Levanta aliado caído na metade do tempo | Kit que cura aos poucos | Menos munição de reserva |
| Engenheiro | Controla o terreno | Quebra objeto e porta mais rápido | Mina Arapuca ou barreira dobrável | Anda um pouco mais devagar |
| Vigia | Informação e distância | Marca o inimigo por mais tempo | Sensor Coruja | Menos vida |
| Couraça | Segura posição | Mais proteção | Escudo ou bipé | Lento e barulhento |

- **Armas:** todas abertas a todos. A classe dá desconto na loja para o tipo de arma dela, em vez de proibir.
- **Liberação:** Assalto desde o começo, e as outras pelos níveis da etapa 7. Nunca por dinheiro.
- **Nível por classe:** cada uma vai até 10 e libera um segundo equipamento e uma roupa.
- **Bots:** já têm jeitos parecidos (Fuzileiro, Vigia, Couraça, Arrombador). As classes aproveitam esses perfis.
- **Aparência:** silhueta própria, para saber de longe quem é quem.

Depende de duas coisas já listadas: socorrer aliado caído (mecânica 7) e os explosivos Arapuca e Coruja.

**Pronto quando:** em séries só de bots, nenhuma classe vence muito mais que as outras.

## Etapa 9: campanha

> Isto muda a decisão de 23/12/2026, que dizia "versão Unity sem campanha". Se você confirmar, o plano da migração precisa ser atualizado.

### Três modelos possíveis

| Modelo | Como é | A favor | Contra |
|---|---|---|---|
| **A. Dois lados** (recomendado) | Uma história só, alternando um policial e uma pessoa da Ferrugem | Usa os dois times e nove mapas que já existem; o jogador entende os dois lados | Pede roteiro bem amarrado |
| B. Contos | Seis histórias curtas e independentes, uma por mapa | Cada uma pode sair sozinha | Pouco apego aos personagens |
| C. Operações | Missões de 10 minutos, sem história forte, para repetir e pontuar | O mais barato | Não é bem uma campanha |

### História sugerida: "A Carga"

A versão web (commit `59890a5`) já tinha a base: o **Consórcio Hélix** despacha carga sem registro, e essa carga vira arma.

**Premissa:** a Polícia caça a Ferrugem. A Ferrugem, gente das antigas oficinas e da ferrovia, rouba a Hélix para sobreviver. As duas seguem a mesma carga sem saber que a Hélix arma os dois lados para esconder o que testa na cidade.

**Protagonistas:** **Moura**, da Polícia, segue ordens que param de fazer sentido. **Fagulha**, da Ferrugem, procura o irmão que sumiu trabalhando para a Hélix.

| # | Capítulo | Quem | Mapa | O que acontece | Jeito de jogar |
|---|---|---|---|---|---|
| 1 | Carga sem dono | Moura | Galpão 12 | A batida acha o galpão pronto para uma emboscada | Aprender a jogar, invadir |
| 2 | Linha 3 | Fagulha | Estação Lameiro | Leva a carga pelo túnel e descobre que não é cobre | Religar a energia, fugir no escuro |
| 3 | O informante | Moura | Mercado e Becos | Quem denunciou o galpão aparece com medo da própria Polícia | Furtivo, proteger |
| 4 | Vila Aurora | Fagulha | Avenida do Relógio | O bairro é evacuado, e a Ferrugem fica para trás | Defender em ondas |
| 5 | Ícaro | Moura | Complexo Ícaro | Encontra armas marcadas para os dois lados | Investigar, invadir, escapar |
| 6 | A testemunha | Fagulha | Vila na Montanha | Quem projetou a arma se esconde na neve | Longa distância, nevasca |
| 7 | Frequência | Moura e Fagulha | Base na Neve | Os dois se encontram e precisam um do outro | Dupla com bot aliado |
| 8 | O teste | Fagulha | Cidade Destruída | Vê o que a carga fez, e o que houve com o irmão | Explorar, combate pesado |
| 9 | Cais Morto | Moura | Cais Morto | Impedir o navio de sair | Sabotar, atacar em grupo |
| 10 | Protocolo | À escolha | Navio cargueiro (mapa novo) | Entregar as provas ou afundar tudo | Final com duas saídas |

**Duração:** 10 a 15 minutos por capítulo, cerca de duas horas no total, mais o que vier de repetir em dificuldade maior.

**Como contar:** rádio durante a missão, objetos e documentos no cenário e imagens com narração no carregamento. Sem cenas filmadas, que custam muito e envelhecem rápido.

**Em episódios:** capítulos 1 a 3 primeiro. Se agradarem, 4 a 7 e depois 8 a 10.

**O que falta construir**
- Objetivos: eliminar, ativar, chegar, defender, carregar, escoltar. Quatro existiam na versão web (commit `59890a5`).
- Ponto de retorno no meio do capítulo e progresso salvo.
- A Hélix como terceiro grupo, com uniforme próprio.
- Bot aliado que segue e obedece.
- Vozes: gravadas, sintéticas ou só texto com som de rádio.

**Recompensa:** terminar capítulos dá moedas, experiência e fardas que só saem na campanha.

## Etapa 10: loja com dinheiro real

Só faz sentido com o jogo publicado. Compra pela carteira da Steam, itens guardados na conta Steam e nunca só no computador do jogador. Antes de vender: definir o preço do jogo, as regras de reembolso, e conferir com um contador e a legislação brasileira sobre compras em jogos.

---

## Mais ideias para a partida ficar viva

Nenhuma foi pedida; marque as que agradam.

| Ideia | Por que é boa | Tamanho |
|---|---|---|
| **Pegar a arma de quem caiu** | Muda a decisão no meio do combate | M |
| **Barulho como isca:** alarme de carro, rádio, garrafa | Dá trabalho aos bots e abre jogo furtivo | P |
| **Chutar porta e objeto** | Entrada rápida; empurra mesa e cadeira em quem está atrás | P |
| **Virar mesa e geladeira** para fazer cobertura | O jogador monta a própria defesa | M |
| **Evento no meio da partida:** trem que passa, apagão, helicóptero com caixa de suprimentos | Obriga todo mundo a se mexer | M |
| **Canos e hidrantes:** vapor que cega, água que molha o chão | O cenário vira arma | M |
| **Água e eletricidade:** fio solto em poça | Armadilha que dá para montar e evitar | M |
| **Repetição do último abate** no fim da rodada | Momento para comemorar e mostrar aos amigos | G |
| **Rival da partida:** o bot que mais te abateu ganha destaque e vale mais | Cria história em cada partida | P |
| **Modo só com objetos:** sem arma de fogo, só o que achar no cenário | Usa toda a etapa 3 e é muito divertido com amigos | P, depois da 3 |
| **Modo infectado ou de ondas** com amigos | Jogo cooperativo sem precisar da campanha | M |

## Perguntas para você

1. **Ordem:** começo pela 1 e 2 juntas, ou prefere outra?
2. **Mapas em andamento:** a Cidade Destruída e a Base na Neve terminam antes, ou isto passa na frente?
3. **Campanha:** confirma que ela volta para a versão Unity? Qual modelo, A, B ou C?
4. **História:** gosta de "A Carga" com Moura e Fagulha, ou tem outra em mente?
5. **Classes:** concorda em deixar Bomba e Eliminação sem elas?
6. **Dinheiro real:** só aparência, ou quer vender algo mais?
7. **Objetos na mão:** mais realista (lento e perigoso para quem carrega) ou mais divertido (rápido e exagerado)?
8. **Ideias extras:** quais da tabela acima entram?
