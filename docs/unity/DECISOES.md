# Decisões pendentes do dono

O trabalho segue com o padrão da coluna do meio. Tudo aqui pode mudar depois.

| Assunto | Padrão adotado | Para decidir |
|---|---|---|
| Galpão 12, modo bomba | Equilíbrio fica para depois do primeiro jogável; entre bots o ataque vence 60% | - |
| Cada um por si | 8 participantes por padrão, 10 min ou 30 abates | - |
| Modo Desempenho sem limite | FPS livre; a resolução automática mira a taxa do monitor, entre 60 e 120 | - |
| Nível sugerido na primeira abertura | Placa de 4 GB começa no Alto; Ultra a partir de 5,5 GB | - |
| Origem de 80 gravações | Coletânea lavender-cc0-sounds: declarada CC0, mas pacotes sem autor nem aviso próprios (impactos, passo no vidro, explosões, granada de luz, chuva) | Confirmar a origem ou trocar antes de publicar |
| Rede local | Desativada, "em breve" | - |
| Nome | Deadlock Protocol | Conferir a marca *Deadlock*, da Valve, antes de publicar |

## Decidido em 24/12/2026

| Assunto | Decisão |
|---|---|
| Soldados | **Mais realistas**: rosto, tecido e proporções próximos de pessoas reais, além das correções de axila, ombro, joelheira e dedos |
| Camisa da Polícia | Azul-marinho |
| Emblema da Ferrugem | O X simples do boné |
| Eliminação, empate | Ninguém pontua |
| Eliminação, bots | Tática própria de equipe: avançam juntos, cercam e se protegem (nas condições da linha abaixo) |
| Táticas de equipe dos bots (feito) | Sempre no Muito difícil; no Difícil, só na Eliminação e na Conquista; nunca no Cada um por si. Fora disso, cada bot age por conta própria, com um jeito de jogar diferente |
| Céu e luz (escrito, falta ver no jogo) | Nuvens e sol com sombra e reflexo: nuvem mais baixa faz sombra que passa pelo chão; olhar para o sol dá ofuscamento e reflexo de lente; materiais que pedem (vidro, metal, água, piso molhado) refletem |
| Destruição (feito, falta ver no jogo) | Objetos leves (caixas de papelão, cadeiras, vasos, TVs) se desfazem com tiro e explosão, além dos vidros, que agora caem em placas e pó |
| Opções gráficas (feito, falta ver no jogo) | Nível de detalhamento, ligar ou desligar sombras e ligar ou desligar reflexos, além das opções atuais. As novidades de céu, reflexo e destruição respeitam essas opções e os limites de FPS e memória |
| Nomes das armas | Inventados, com cara de arma e sem marca real; são os mesmos gravados no metal dos modelos. Só 8 brasileiros: Sucuri, Carcará, Harpia, Cascavel, Mandacaru, Coral, Bacamarte e Terçado (28/12/2026) |
| Coronhada | Em todas as armas de fogo, tecla V: pistolas e revólver 30 de dano, médias 45, pesadas 55, mais lenta quanto maior o peso. Interrompe a recarga e impede de atirar durante o golpe. Não mata sozinha quem está com a vida cheia; a faca continua melhor. Bots usam quando colados |
| Modo Qualidade em 144 Hz | 72 FPS com sincronia vertical; nos outros monitores, 60 |
| Galpão 12 | Tarde clara |
| Telas | **Aprovadas** as novas ("ficaram ótimas"), em estilo FPS: partida limpa como no CS2, menus com imagem como no Call of Duty, mapa e Conquista como no Battlefield. Manter esse padrão em qualquer tela nova |
| Clima | Neve, chuva leve e chuva pesada, com efeito na partida; dinâmico ou fixo, escolhido na montagem; neve só em mapas próprios. Força **moderada** |
| Mapas | Pequenos mais complexos (corredores, armazéns); grandes e detalhados para até 32 pessoas; bastante variedade. Desde 28/12/2026: Conquista até 32 por time; nos outros modos por equipes, 16 nos mapas grandes e 10 nos demais |
| Sons | Os antigos foram reprovados (genéricos e parecidos entre si). **Trocados** pelos refeitos com gravações CC0, a pedido do dono; falta ele ouvir no jogo |
| Memória de vídeo | Mínimo 1 GB de placa; o jogo pode usar até 4 GB no Ultra (era 3,5) |
| Mapas novos grandes | Vila na montanha com neve, Cidade destruída, Campo e trincheiras, Porto industrial |
| Mapas novos médios | Fábrica abandonada, Hospital ou presídio |
| Mapas novos pequenos | Base na neve, Mercado e becos |
| Padrão de todo mapa (novo ou antigo) | Bem detalhado. Luz com motivo em cada ambiente (janela, luminária) e raios de sol por janelas, telhados e árvores. Vegetação onde couber. Interiores mobiliados conforme o uso, em casas, prédios e armazéns: nada de sala vazia. Texturas de objetos em 2K. Em cada área de combate, objetos pequenos que quebram com tiro e explosão (caixas, vidros, vasos, móveis leves). Depois dos mapas novos, revisar os interiores dos cinco antigos. **Nada de parede, piso ou prédio liso:** reboco, rodapé, pilar, viga e moldura por dentro; base, meio-fio, calçada, bueiro e fiação por fora. Luz que rebate, sombra das lâmpadas, sujeira, lixo e sombra de contato entram sozinhas em todo mapa (`Bounce.cs`, `LampShadows.cs`, `Grime.cs`, `Backdrop.cs`); interior tem que continuar claro o bastante para jogar |
| Pasta do projeto Unity | `unity/` virou `deadlock/` |
| Carregamento (feito, falta medir) | Ao abrir o jogo: tela inicial com imagens bonitas, já carregando o que é comum a todas as partidas (armas, personagens, sons, efeitos). No carregamento de cada partida, só o mapa, para entrar mais rápido. Medir o tempo antes e depois e respeitar o limite de memória de cada qualidade |
| Skins (regras, loja e 4 texturas feitas; falta ligar ao soldado na partida) | Moedas ganhas ao terminar partidas, sem relação com o dinheiro da Bomba. Skins por moedas, por objetivo e com dinheiro de verdade; estas ficam bloqueadas por enquanto. A cor que identifica o time continua em todas |
| Bomba plantada (feita, falta ver de perto no jogo) | Modelo bem mais realista: explosivo, fios, visor com contagem e luz piscando |
| Carregamento da partida | Fotos do mapa passando em tela cheia, sem mostrar a planta, como no CS |
| Texturas de objetos e árvores (a fazer) | Subir de 1K para 2K e melhorar folhas e galhos, dentro do limite de memória de cada nível gráfico |
