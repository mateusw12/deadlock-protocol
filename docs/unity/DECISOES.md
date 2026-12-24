# Decisões pendentes do dono

O trabalho segue com o padrão da coluna do meio. Tudo aqui pode mudar depois.

| Assunto | Padrão adotado | Para decidir |
|---|---|---|
| Galpão 12, modo bomba | Equilíbrio fica para depois do primeiro jogável; entre bots o ataque vence 60% | - |
| Cada um por si | 8 participantes por padrão, 10 min ou 30 abates | - |
| Modo Desempenho sem limite | FPS livre; a resolução automática mira a taxa do monitor, entre 60 e 120 | - |
| Nível sugerido na primeira abertura | Placa de 4 GB começa no Alto; Ultra a partir de 5,5 GB | - |
| Sons novos | Prontos fora do jogo (143 grupos), esperando a comparação | Trocar os antigos pelos novos? |
| Origem de 80 gravações | Coletânea lavender-cc0-sounds: declarada CC0, mas pacotes sem autor nem aviso próprios (impactos, passo no vidro, explosões, granada de luz, chuva) | Confirmar a origem ou trocar antes de publicar |
| Rede local | Desativada, "em breve" | - |
| Nome | Deadlock Protocol | Conferir a marca *Deadlock*, da Valve, antes de publicar |
| Recuperação de cena da Unity (`deadlock/Assets/_Recovery`) | Fica no disco, fora do git | Pode apagar? |

## Decidido em 24/12/2026

| Assunto | Decisão |
|---|---|
| Soldados | **Mais realistas**: rosto, tecido e proporções próximos de pessoas reais, além das correções de axila, ombro, joelheira e dedos |
| Camisa da Polícia | Azul-marinho |
| Emblema da Ferrugem | O X simples do boné |
| Eliminação, empate | Ninguém pontua |
| Eliminação, bots | Tática própria de equipe: avançam juntos, cercam e se protegem |
| Modo Qualidade em 144 Hz | 72 FPS com sincronia vertical; nos outros monitores, 60 |
| Galpão 12 | Tarde clara |
| Telas | **Aprovadas** as novas ("ficaram ótimas"), em estilo FPS: partida limpa como no CS2, menus com imagem como no Call of Duty, mapa e Conquista como no Battlefield. Manter esse padrão em qualquer tela nova |
| Clima | Neve, chuva leve e chuva pesada, com efeito na partida; dinâmico ou fixo, escolhido na montagem; neve só em mapas próprios. Força **moderada** |
| Mapas | Pequenos mais complexos (corredores, armazéns); grandes e detalhados para até 32 pessoas; bastante variedade. Máximo de 32 no total, 16 por time |
| Sons | **Reprovados; refazer.** O dono ouviu e achou genéricos e muito parecidos entre si. Causa nos tiros: `guns.py` corta a gravação cedo e soma o mesmo grave, estalo e saturação a todas; `D_32` serve a três armas e `C_28` a duas. Refazer com uma gravação própria por arma (há 21 pares para 20 armas), pouco tratamento e a cauda real; depois buscar mais fontes CC0 para passos, recarga, impactos e explosões. Conferir com página de escuta antes de trocar. Primeira versão dos tiros em teste (24/12/2026), fora do jogo: a diferença média até a arma mais parecida só subiu de 3,3 para 3,7 dB, então falta acentuar o caráter de cada classe |
| Memória de vídeo | Mínimo 1 GB de placa; o jogo pode usar até 4 GB no Ultra (era 3,5) |
| Mapas novos grandes | Vila na montanha com neve, Cidade destruída, Campo e trincheiras, Porto industrial |
| Mapas novos pequenos | Base na neve, Fábrica abandonada, Mercado e becos, Hospital ou presídio |
| Pasta do projeto Unity | `unity/` virou `deadlock/` |
