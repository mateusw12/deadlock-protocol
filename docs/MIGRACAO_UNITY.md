# Deadlock Protocol: plano de migração para Unity e lançamento na Steam

Situação em 23/12/2026: projeto criado em `deadlock/` e migração em andamento (seção 5). A versão web foi removida em 28/12/2026; o último commit com ela é `59890a5`. Regras de trabalho e de código: [deadlock/AGENTES.md](deadlock/AGENTES.md).

## 0. O que se quer desta versão

Pedido do dono em 23/12/2026:

| Tema | Decisão |
|---|---|
| Nome | **Deadlock Protocol** (era Linha Morta) |
| Memória de vídeo | Mínimo 1 GB, recomendado 2 GB, e o jogo usa até 4 GB no gráfico máximo |
| Taxa de quadros | 30 FPS no mínimo exigido, 60 ou mais no recomendado |
| Modo de vídeo | **Qualidade:** trava em 60 FPS (72 em monitor de 144 Hz com sincronia). **Desempenho:** sem trava. Nos dois, o jogador pode escolher outro limite de FPS |
| Modos | **Só Partida Livre, sem campanha.** O jogador configura modo, cenário, quantidade de jogadores (com bots nas vagas) e condição de vitória. Cinco modos: Equipes, Bomba, Eliminação, Cada um por si e Conquista (seção 4.4) |
| Regras | Portadas da versão web com os mesmos valores e testes |
| Telas | Refeitas, com distribuição melhor e paleta nova |
| Fases | Refeitas em qualidade e desenho, no padrão de mapas competitivos, e fases novas |
| Personagens | Modelos melhores e movimento fluido, com animação de verdade no lugar da pose por código |
| Som e efeitos | Passos por piso, tiros por arma, luz de disparo, explosões e impactos detalhados |
| Arte de fora | Permitida, só com licença CC0 |

### Orçamento de memória de vídeo

Inclui texturas, malhas, sombras e alvos de render. O nível é sugerido pela placa na primeira abertura.

| Nível | Placa | Teto do jogo | Textura em memória | Sombra | Alvo em 1080p |
|---|---|---|---|---|---|
| Baixo | 1 GB | 0,85 GB | 0,35 GB | 1 cascata | 30 FPS ou mais |
| Médio | 2 GB | 1,7 GB | 0,9 GB | 2 cascatas | 60 FPS |
| Alto | 3 a 4 GB | 2,6 GB | 1,5 GB | 3 cascatas | 60 FPS ou mais |
| Ultra | 6 GB ou mais | 4 GB | 2,7 GB | 4 cascatas | 60 FPS ou mais |

São metas. O número medido entra aqui ao fim de cada etapa. Máquina de teste: Radeon integrada, que serve de piso, e RTX 4050 de 6 GB.

## 1. Decisões recomendadas

| Tema | Recomendação | Motivo |
|---|---|---|
| Motor | Unity 6000.4.7f1 no início; passar para a LTS (6.7 já saiu) antes do lançamento | Editor e licença já instalados e conhecidos |
| Render | **URP**, com Forward+ | O Unity não planeja recursos novos para o HDRP. O URP também roda em placa integrada e no Steam Deck |
| Licença | Unity Personal | Gratuita com receita e investimento de até US$ 200 mil em 12 meses; tela "Made with Unity" opcional |
| Plataforma | Windows 64 bits primeiro; Steam Deck pelo Proton, sem versão Linux própria | Uma só versão para manter |
| Jogadores | **Decidido em 23/12/2026:** só Partida Livre, sozinho com bots ou com outras pessoas | A simulação já nasce com várias pessoas e anfitrião decidindo; o transporte entra na etapa F |
| Repositório | Pasta `deadlock/`, com Git LFS para arte | A versão web, que ficava ao lado, saiu em 28/12/2026 |

## 2. O que se aproveita

| Hoje | No Unity | Trabalho |
|---|---|---|
| Regras em TypeScript: dano, armas, faca, granadas, economia, progressão | Portar para C# puro, sem depender do motor | Médio |
| Dados de armas, inimigos, melhorias e fases | Tabelas em C# junto das regras | Pequeno |
| Fases montadas por código (5) | O montador (`builder`, `kit`, `zones`) vira C# e passa a gerar as fases novas; um importador cria a cena com malhas, objetos, luzes, inimigos e itens | Médio |
| Modelos (armas, mãos, inimigos, objetos) | Reexportar pelos scripts do Blender, com texturas de 2K em PNG | Médio |
| Testes de regras e o robô que joga cada fase | Reescrever no Unity Test Framework com os mesmos valores esperados | Médio |
| Sons sintetizados no navegador | Gravar em WAV por script e usar o Audio Mixer | Pequeno |
| Interface em HTML/CSS | Refazer em UI Toolkit, com o mesmo desenho | Grande |
| Render, física, navegação e efeitos | Refazer com os recursos do Unity | Grande |
| Destruição, clima dinâmico e rede | Não existem hoje: são criados direto no Unity (seção 4) | Grande |

Dois cuidados na importação:

- **Texturas WebP:** os modelos atuais usam WebP, que o importador glTF do Unity não lê. Por isso é preciso reexportar.
- **Eixos:** o Three.js e o Unity têm orientação oposta. O importador das fases deve inverter o mesmo eixo que o importador de modelos.

## 3. Como manter ou superar a qualidade visual

| Recurso atual | Equivalente no Unity |
|---|---|
| Luz pré-calculada no Blender | Adaptive Probe Volumes como base, com um cenário de luz por clima e transição entre eles. Lightmap só em interiores sem clima |
| Grade de sondas para objetos e personagens | As mesmas sondas, que também iluminam objetos que quebram ou mudam de lugar |
| Reflexo do céu atenuado na sombra | Reflection Probes por ambiente, com projeção em caixa |
| Shader de desgaste (manchas, sujeira, quinas) | Shader próprio do URP com a mesma lógica, mais dois controles: **molhado** e **queimado** |
| Copa das árvores em placas de folhas | Mesmos modelos, com vento e luz atravessando a folha |
| Fachos de luz | Névoa volumétrica própria no URP |
| MSAA, bloom, oclusão | SSAO, bloom, STP/TAA e, opcionalmente, DLSS/FSR |
| Níveis de detalhe | LOD Group, GPU Resident Drawer e oclusão pela GPU |

**Critério:** cada fase tem fotos de referência tiradas dos mesmos pontos nas duas versões. A fase só é aprovada quando a versão Unity ficar igual ou melhor lado a lado.

## 4. Recursos novos

### 4.1 Destruição parcial

A estrutura (paredes principais, piso, telhado, escadas) nunca cai. Isso preserva as rotas, a navegação dos inimigos e o desempenho. O resto reage em três níveis:

| Nível | O que acontece | Exemplos |
|---|---|---|
| **1. Reage** | É empurrado, tomba e rola | Cadeiras, caixas de papelão, cones, baldes, vasos, pneus |
| **2. Quebra** | Tem resistência e se parte em pedaços | Mesas, bancos, caixotes, paletes, barracas, vidros, luminárias, máquinas de venda |
| **3. Trecho marcado** | Partes escolhidas da fase abrem passagem ou perdem cobertura | Divisória de gesso, porta de madeira, muro baixo, vitrine, pilha de carga |

- **Granadas** empurram, quebram e espalham tudo no raio, com força menor quanto mais longe. Cobertura sólida protege o que está atrás.
- **Balas** lascam e furam. A madeira e o vidro deixam passar, o concreto e o aço grosso não.
- **Barris e botijões** explodem e podem causar reação em cadeia.
- **Pedaços** são preparados antes, por script no Blender (6 a 20 por objeto). Nada é cortado durante o jogo.
- **Inimigos** percebem a mudança: procuram outra cobertura quando a deles quebra, e o caminho é recalculado só naquele trecho.
- **Luz:** objetos que quebram ficam fora da luz pré-calculada. Sem isso, sobraria a sombra deles no chão depois de destruídos.

### 4.2 Marcas no cenário

| Causa | Marca |
|---|---|
| Tiro | Furo próprio de cada material: concreto, metal, madeira, vidro, terra, tecido |
| Faca | Risco na direção do golpe |
| Explosão | Mancha preta irregular no chão, paredes e teto, com respingos e trincas |
| Fogo | Superfície queimada que escurece aos poucos, com brasa e fumaça por alguns segundos |
| Objetos próximos | Ficam chamuscados pelo controle "queimado" do shader, sem trocar de modelo |

As marcas ficam até o fim da fase, dentro de um limite por qualidade gráfica. Ao passar do limite, somem primeiro as mais antigas e fora da visão.

### 4.3 Clima dinâmico

- **Estados:** limpo, nublado, chuva leve, chuva pesada, neblina e neve, com transição suave. O horário do dia é fixo em cada fase na primeira versão.
- **Neve:** só nos mapas preparados para ela (piso, telhados e árvores com neve). Haverá mapas feitos para neve.
- **Visual:** céu, cor e força do sol, neblina, superfícies molhadas, poças, gotas, raios e vento nas árvores, toldos e fumaça.
- **Som:** chuva diferente em telhado de metal, asfalto e interior; trovão com atraso conforme a distância.
- **Efeito no jogo:** chuva abafa passos e tiros distantes, neblina reduz a visão dos dois lados, vento desloca a fumaça e a chuva apaga o fogo. Os bots sofrem os mesmos efeitos.

  | Clima | Passos e tiros | Visão | Movimento |
  |---|---|---|---|
  | Chuva leve | Um pouco abafados | Quase igual | Igual |
  | Chuva pesada | Bem abafados; o trovão encobre tiros | Menor à distância | Piso de metal e barro menos firme |
  | Neve | Abafados; passo na neve tem som próprio | Menor na nevasca; pegadas ficam marcadas | Um pouco mais lento na neve funda |

  Intensidade **moderada**: dá para sentir na visão, no som e no movimento, sem atrapalhar a mira. Valores a ajustar jogando. Efeito que muda a regra é igual em todos os níveis gráficos, para ninguém ganhar vantagem baixando a qualidade.
- **Interiores:** áreas marcadas não recebem chuva, só o som e a luz que entram pelas aberturas.
- **Controle:** na montagem da partida, escolhe-se **Dinâmico** (muda durante a partida) ou um clima fixo. Cada fase tem uma lista de climas possíveis e a tela só mostra os permitidos nela. O sorteio usa uma semente, para que todos os jogadores vejam o mesmo clima.

### 4.4 Quantidade de jogadores

A versão Unity não tem campanha. Na Partida Livre, cada modo tem suas opções:

| Modo | Jogadores | Vitória | Opções |
|---|---|---|---|
| Equipes | 1 a 10 por time (16 nos mapas grandes) | Mais abates quando acaba o tempo, ou primeiro time a chegar ao limite | 3, 5, 10, 15 min ou sem limite; 25, 50, 75, 100 abates ou sem limite. Um dos dois é obrigatório |
| Bomba | 1 a 10 por time (16 nos mapas grandes) | Primeiro a vencer o número de rodadas | 4, 7, 10 ou 13 vitórias; rodada de 75, 105 ou 150 s; dinheiro inicial de 800, 2400 ou 9000 |
| Eliminação | 1 a 10 por time (16 nos mapas grandes) | Rodadas sem renascer: vence quem elimina o outro time ou tem mais vivos no fim do tempo | As mesmas da Bomba |
| Cada um por si | 2 a 16 | Mais abates no fim, ou primeiro a chegar ao limite | 5, 10, 15 min ou sem limite; 10, 20, 30, 50 abates ou sem limite. Um dos dois é obrigatório |
| Conquista | 4 a 32 por time | Primeiro time a chegar à pontuação, ou o que tem mais pontos no fim do tempo | 250, 500 ou 1000 pontos; 15, 20, 30 min ou sem limite |

Em todos: nível dos bots e, menos no Cada um por si, fogo amigo. Nos modos por time, os tamanhos podem ser diferentes. **O máximo depende do mapa:** os pequenos ficam em até 10 por time e os grandes chegam a 16 por time, ou 32 por time na Conquista.

**Conquista** (inspirada nos jogos de guerra em larga escala, com regras e nomes próprios):

- Cinco setores no mapa. Quem fica dentro captura: um setor inimigo primeiro fica neutro, depois muda de dono. Mais gente captura mais rápido, até três pessoas. Com os dois times dentro, a captura para.
- Cada setor dominado rende 1 ponto a cada 5 s, e cada abate rende 1 ponto. Com três setores, 500 pontos levam cerca de 14 min. Valores a ajustar jogando.
- Quem cai escolhe onde voltar: na base ou em um setor do time que não esteja em disputa.
- Bots se dividem entre atacar, defender e retomar setores.
- A pé na primeira versão. Veículos ficam fora até o modo estar bom sem eles.
- Mapas próprios, de cerca de 250 × 300 m. Tamanho final depende do custo medido de rota dos bots, memória de vídeo e FPS com 32 pessoas.

- **Conexão:** um jogador hospeda a partida pela rede da Steam, com convite de amigos. Não exige servidor próprio.
- **Base técnica:** Netcode for GameObjects, com o anfitrião decidindo dano, inimigos, economia e destruição.
- **Destruição e clima em rede:** só trafegam o evento e a semente. Cada máquina simula os pedaços pequenos por conta própria, e apenas objetos que servem de cobertura são sincronizados.
- **Entrada:** é possível entrar com a partida em andamento, no lugar de um bot.

Partida ranqueada fica para depois do lançamento: exige servidor dedicado, proteção contra trapaça e público suficiente.

**Decidido:** toda regra, objeto destrutível e clima é feito para rede desde o começo, e jogar sozinho é uma partida hospedada localmente com um jogador e bots.

### 4.5 Fases maiores

Hoje o Galpão 12 ocupa cerca de 94 × 122 m. Esticar o mapa só aumentaria a caminhada, então o crescimento vem de áreas novas com função:

- **Alvo inicial:** de duas a três vezes a área jogável de hoje, confirmado na etapa D.
- **Estrutura:** de três a cinco setores por fase, ligados por pelo menos duas rotas.
- **Times:** corredores e portas largos o bastante para até 8 por time; nos mapas de Conquista, até 16.
- **Combate:** trechos curtos, médios e longos em cada fase, para que todas as armas tenham utilidade.
- **Mapas pequenos:** mais complexos, com vários corredores, armazéns, salas, andares e rotas que se cruzam.
- **Mapas grandes:** escala e detalhe de guerra em larga escala: relevo, construções abertas, trincheiras, vegetação e vista distante, para até 32 pessoas.
- **Variedade:** cada mapa com lugar, luz, clima e tipo de combate próprios; pelo menos um pequeno e um grande de neve.
- **Desempenho:** setores carregados e descarregados por proximidade, com oclusão entre eles.

| Fase | Ampliação sugerida |
|---|---|
| Galpão 12 | Pátio ferroviário e prédio administrativo |
| Estação Lameiro | Segunda plataforma e túnel de manutenção |
| Avenida do Relógio | Interiores de lojas, telhados e metrô |
| Complexo Ícaro | Subsolo e heliponto |
| **Novos, grandes** (Conquista, até 32 pessoas, cerca de 250 × 300 m, cinco setores) | |
| Vila na montanha | Neve: casas, igreja, trincheiras, floresta de pinheiros |
| Campo e trincheiras | Relevo aberto, fazenda, moinho, barro e chuva pesada |
| Cidade destruída | Ruas largas, prédios abertos em ruínas, praça central |
| Porto industrial | Navios, guindastes, contêineres e armazéns; avaliar se nasce do Cais Morto ampliado |
| Cais Morto | Interior do navio e pátio de contêineres maior |
| **Novos, pequenos e complexos** (até 8 por time) | |
| Base na neve | Neve: hangares, corredores e túneis |
| Fábrica abandonada | Linhas de produção, passarelas, dutos e vários andares |
| Mercado e becos | Ruelas, lojas, telhados e pátios internos |
| Hospital ou presídio | Muitas salas e corredores, combate de perto |

Ordem dos novos: um grande (Vila na montanha) e um pequeno (Base na neve) primeiro, que também provam a neve; os outros seguem o que se aprender neles.

## 5. Etapas

A versão web já separa a simulação do desenho. A Unity mantém isso: as regras são C# puro, sem o motor, e rodam em teste sem abrir o Editor. O Unity só mostra, toca e lê os controles. Como a simulação já aceita várias pessoas com o anfitrião decidindo, a rede entra como transporte, depois que o jogo estiver jogável, sem refazer regra.

### Etapa A. Fundação (feita em 23/12/2026)

Projeto URP em `deadlock/`, pacotes, contratos entre as partes, testes fora do Editor, trava de uso do Editor e guia de trabalho.

### Etapa B. Frentes em paralelo

Cada frente tem pastas próprias, para não haver conflito.

| Frente | Entrega | Pronto quando |
|---|---|---|
| 1. Regras | Dados, dano, armas, granadas, faca, escudo, economia, save | Mesmos testes da web passam com os mesmos valores |
| 2. IA e partidas | Inimigos, estratégia em equipe, Partida Livre e modo bomba | Séries só de bots terminam sem erro e com equilíbrio parecido |
| 3. Simulação | Física em C#, navegação, jogador, portas, vidros e objetos soltos | Robô conclui a fase 1 em teste |
| 4. Fases | Montador e as cinco fases em C#; depois, fases ampliadas e novas | Testes de alcance, rota e visão passam em todas |
| 5. Arte de cenário | Conversão dos modelos, texturas maiores, LODs, objetos novos CC0 | Tudo carrega por id, comprimido e dentro do orçamento |
| 6. Personagens | Corpo, roupa dos dois times, esqueleto padrão, animações e armas na mão | Andar, correr, agachar, mirar, recarregar e cair sem deslizar o pé |
| 7. Som | Tiros por arma, passos por piso, impactos, explosões, ambientes, mixagem | Todo evento da simulação tem som |
| 8. Interface | Menus, HUD, loja, compra, placar, configurações, em português e inglês | Funciona só com teclado e só com mouse, de 1280 a 3440 de largura |
| 9. Render e efeitos | Níveis de qualidade, modos de FPS, materiais, luz, disparos, explosões, fumaça | Cada nível medido dentro do teto |

### Etapa C. Integração

Liga simulação, arte, som e tela. Primeiro jogável: **modo bomba no Galpão 12**, do menu ao resultado.
*Pronto quando:* uma partida completa roda sem erro no console e a comparação com a versão web é igual ou melhor.

### Bateria de testes

Pedida pelo dono em 23/12/2026. Roda no primeiro jogável e de novo ao fim de cada etapa. Falha vira correção, não ajuste no teste. Resultado em `docs/unity/TESTES.md`: data, build, máquina, número medido e captura.

**Gráficos** (RTX 4050 e Radeon integrada)

| Teste | Passa quando |
|---|---|
| Níveis Baixo, Médio, Alto e Ultra, em cada cenário, percurso fixo de câmera de 60 s em build | VRAM dentro do teto; média e 1% pior dentro da meta de FPS |
| Qualidade e Desempenho | Sem limite escolhido, Qualidade não passa de 60 FPS (72 em 144 Hz com sincronia) e Desempenho passa; com limite, os dois o respeitam |
| Resolução de 1280x720 a 3440x1440, escala de renderização, tela cheia e janela | Nada cortado nem esticado; HUD legível |
| Cada opção isolada (sombra, textura, fumaça, clima, reduzir efeitos) | Muda na hora, sem reiniciar, sem erro no console e volta ao valor salvo ao reabrir |
| Pior caso: 16 personagens, três fumaças, explosões e chuva | Não cai abaixo do mínimo do nível |
| Dez trocas seguidas de cenário e de nível | Memória volta ao patamar inicial |

**Jogabilidade**

| Teste | Passa quando |
|---|---|
| Cada modo, com 1, 5 e 8 por time (2, 8 e 16 no Cada um por si), nas quatro dificuldades | Partida só de bots chega ao fim, sem bot preso nem fora do mapa |
| Cada opção de partida nos valores extremos | Encerra pela condição certa e é lembrada na próxima abertura |
| Comparação com a web: dano, recuo, dispersão, recarga, velocidade, salto e granadas | Mesmos valores |
| Sensibilidade, inversão, teclas trocadas, campo de visão | Efeito igual em 30, 60 e 144 FPS |
| Partida completa jogada por robô, do menu ao resultado | Sem erro no console |

### Etapa D. Fases em qualidade final

Uma por vez, na ordem: Galpão 12, Avenida do Relógio, Estação Lameiro, Complexo Ícaro, Cais Morto e as novas. Cada uma passa por desenho (três rotas, dois pontos, tempos de chegada medidos com bots), arte, luz pré-calculada e medição.

Regras de desenho para o modo bomba: três rotas principais com ligação entre elas; dois pontos com pelo menos duas entradas cada; defesa chega antes do ataque por 1 a 4 s; nenhuma linha de visão de base a base; cobertura para combate curto, médio e longo; marcos visuais que dizem onde se está.

### Etapa E. Recursos novos

Destruição em três níveis, marcas e clima (seção 4), começando pelo Galpão 12.

### Etapa F. Rede

Os cinco modos entre pessoas, com bots nas vagas e o anfitrião decidindo.
*Pronto quando:* duas máquinas terminam uma partida juntas.

### Etapa G. Steam, teste e lançamento

Convites, conquistas, salvamento na nuvem, tela do Steam Deck, playtest, demo e lançamento.

**Metas de desempenho, a medir e não a prometer:** as da seção 0, e 40 a 60 FPS no Steam Deck. O pior caso do teste é uma granada em área cheia de objetos, com chuva e 8 contra 8.

**Limites iniciais por qualidade, a ajustar na etapa E** (Ultra usa os de Alta com o dobro de marcas)**:**

| | Baixa | Média | Alta |
|---|---|---|---|
| Pedaços soltos ao mesmo tempo | 60 | 150 | 350 |
| Marcas no cenário | 80 | 250 | 600 |
| Tempo até um pedaço pequeno sumir | 6 s | 15 s | 40 s |
| Chuva | Simples | Com respingos | Com respingos e poças |

Vai ser preciso um segundo PC para testar a rede.

## 6. O que falta para vender na Steam

Sem campanha, o jogo depende dos modos, dos mapas e de jogar com amigos. Antes de definir o preço, vale decidir entre estes caminhos:

- **Gratuito ou bem barato**, com os cinco modos e sete mapas;
- **Pago**, com mais mapas e partidas pela Steam;
- **Demo gratuita** primeiro, para medir interesse pela lista de desejos.

## 7. Publicação na Steam

- Cadastro no Steamworks com dados fiscais, bancários e de identidade.
- Taxa de **US$ 100 por jogo**, não reembolsável, recuperada quando a receita bruta ajustada chega a US$ 1.000.
- Espera mínima de **30 dias** entre pagar a taxa e lançar.
- Página "Em breve" publicada com antecedência. Quanto mais cedo, mais tempo para juntar lista de desejos.
- Página e versão do jogo passam por análise da Valve. Confirmar os prazos na documentação antes de marcar a data.
- Material: cápsulas em vários tamanhos, no mínimo cinco capturas, trailer e textos em português e inglês.
- Questionário de conteúdo: violência e **declaração do uso de IA** no conteúdo do jogo.
- Classificação indicativa para o Brasil.

## 8. Riscos

| Risco | O que fazer |
|---|---|
| **Nome "Deadlock Protocol":** a Valve tem um jogo chamado *Deadlock* na própria Steam. Pode gerar confusão, dificuldade de busca ou conflito de marca | O dono escolheu este nome em 23/12/2026. Continua valendo pesquisar marcas antes de abrir a página da loja, enquanto trocar é barato |
| Visual inferior na primeira importação | Levar uma fase à qualidade final antes das outras |
| Arte de fora em quantidade enche o repositório e o disco | Git LFS, limite de download por frente e texturas de no máximo 2K |
| Escopo: destruição, clima, rede e fases maiores somam muito trabalho | Provar os quatro em uma fase só. Se algum pesar demais, cortar nesta ordem: trechos marcados, tempestade, quinta fase ampliada |
| Destruição derruba o FPS ou diverge entre jogadores | Limites por qualidade, pedaços prontos e anfitrião decidindo o que é cobertura |
| Clima muda a visibilidade e deixa a fase injusta | Neblina e chuva afetam inimigos e jogadores da mesma forma, com alcance mínimo de visão |
| Regras diferentes entre as versões | Mesmos dados em JSON e mesmos casos de teste |
| Licença de algum recurso | O que vem de fora é CC0 (Poly Haven), que permite uso comercial. Manter a lista de créditos |
| Dois projetos ao mesmo tempo (este e o Vélthar) | Começar pela fatia vertical e só então decidir a prioridade |

## 9. Decisões em aberto

1. Gratuito, pago ou demo primeiro (seção 6).
2. Pesquisa de marca do nome (seção 8).

## Fontes

- [Steam: taxa por aplicativo](https://partner.steamgames.com/doc/gettingstarted/appfee)
- [Steam Direct](https://partner.steamgames.com/steamdirect)
- [Unity: estratégia de render para 2026](https://unity.com/topics/render-pipelines-strategy-for-2026)
- [Unity: planos](https://unity.com/products)
- [Unity: termos do editor](https://unity.com/legal/editor-terms-of-service/software)
