# Bateria de testes

24/12/2026. Editor da Unity 6000.4.7f1 em Play Mode (não é build), RTX 4050 Laptop 6 GB, 1920x1080, Galpão 12. A máquina estava com 0 a 1 GB de RAM livre: os picos ("1% pior") e os tempos de carregamento estão inflados e valem só como teto.

Tudo aqui é **de antes** das nuvens baixas e do clarão do sol, menos as linhas marcadas com (depois).

## Desempenho

Bomba, 8 contra 8, semente 7, tempo limpo, modo Desempenho sem limite, escala 1. Seis vistas fixas, 300 quadros cada. Média / 1% pior.

| Nível | Quadro, ms | CPU do jogo, ms | Soma dos passes da placa, ms | Draw calls | Texturas + malhas + alvos, MB | Teto, MB |
|---|---|---|---|---|---|---|
| Baixo | 19,21 / 79,58 | 7,36 / 28,70 | 1,11 / 1,51 | 1098 / 1873 | 460 | 850 |
| Médio | 19,18 / 76,74 | 8,16 / 33,17 | 2,89 / 3,27 | 1469 / 2461 | 675 | 1700 |
| Alto | 18,81 / 50,80 | 7,21 / 12,63 | 3,84 / 4,27 | 1769 / 3124 | 731 | 2600 |
| Ultra | 18,58 / 25,25 | 7,46 / 11,74 | 5,24 / 5,73 | 2006 / 3774 | 754 | 4000 |

Com o robô jogando por 40 s, a média do quadro foi 20,14 / 23,04 / 18,90 / 18,84 ms, do Baixo ao Ultra.

- **A meta de 60 FPS não está comprovada.** No Editor o quadro fica preso em cerca de 18,5 ms (54 FPS) em qualquer nível, por espera de apresentação de causa não identificada. A CPU do jogo e os passes da placa cabem em 16,7 ms na média. Só um build confirma.
- Memória: soma do que o Profiler lista, inclusive texturas sem arquivo, que em parte são do Editor. Não é a memória do processo de um build.
- Baixo: draw calls subiram de 981 para 1098 com a prioridade de profundidade ligada. Falta comparar com ela desligada só nesse nível.

## Partidas e trocas

| Teste | Resultado |
|---|---|
| Equipes, 5 contra 5, robô até o fim | Passou: 300 s de jogo, 97 quedas, 3 coronhadas de bots, 0 erros |
| Eliminação, 5 contra 5 | Passou: 7 a 0, 36 quedas, 0 erros |
| Cada um por si, 10 pessoas | Passou: 226 s de jogo, 70 quedas, 0 erros |
| Bot fora do mapa ou parado mais de 60 s nas três | Nenhum |
| Bomba até o fim | Não terminou: o Editor recompilou no meio da partida e saiu do jogo |
| Trocar os 4 níveis duas vezes no meio da partida | Passou, 0 erros; a primeira troca para Baixo e Médio parou 1,4 e 1,3 s |
| Modo, limite de FPS (30, 120, sem), sincronia, resolução, efeitos, sangue, volume | Passou, 0 erros |
| Nublado, chuva leve, chuva forte e névoa: abrir a partida | Passou, 0 erros; números na seção Climas |
| CheckLogic | 356 de 356 |
| Quatro partidas seguidas em modos e níveis diferentes, 15 s cada (depois) | Passou, 0 erros; corpos em uso voltam a 0 ao sair |

## Abertura e carregamento (depois)

| Medida | Resultado |
|---|---|
| Abertura, com a cena recarregada em Play Mode | 1,0 s e 0,5 s |
| Carregar a 1ª, 2ª, 3ª e 4ª partida | 2,5 / 2,8 / 1,2 / 1,4 s |
| Texturas + malhas + alvos no menu, do Baixo ao Ultra | 147 / 280 / 295 / 307 MB |
| O mesmo em partida, do Baixo ao Ultra | 263 / 549 / 653 / 652 MB |

Medido com a memória do PC livre. Com ela cheia, na rodada anterior, as mesmas partidas levaram de 10,7 a 56,5 s: a espera era do disco. Não há medida de antes do carregamento novo.

## Coronhada

| Teste | Resultado |
|---|---|
| Tecla V, duas rodadas com a cena recarregada entre elas | Um golpe por toque em pistola, fuzil, escopeta e metralhadora |
| Falha antiga da 2ª rodada | Não se repetiu. Causa provável, não provada: o Editor descarta o teclado sem foco; o teste agora não depende dele |
| Primeira pessoa | Vista nas quatro armas. Nas longas, a coronha ficava para trás e o cano apontava à frente; corrigido, agora a coronha vai ao alvo |
| Bot colado bate sozinho | Passou, nas duas rodadas, com 16 de dano |
| Pose do soldado | Fuzil lê bem. Com pistola quase não se nota, porque o braço já está esticado |

## Céu, sombras, reflexos e detalhe

Milissegundos da placa / draws, com os corpos parados, na base da defesa e na vista alta:

| Opção | Baixo | Ultra |
|---|---|---|
| Tudo ligado | 1,03 / 1024 e 1,15 / 1868 | 5,09 / 1692 e 5,84 / 4001 |
| Sem nuvem | 1,02 e 1,14 | 5,06 e 5,82 |
| Sem sombras | 1,00 / 872 e 1,11 / 1817 | 4,30 / 1075 e 4,53 / 2693 |
| Sem reflexos | 1,03 e 1,15 | 5,08 e 5,79 |
| Detalhe Baixo | 1,01 / 933 e 1,10 / 1703 | 4,98 / 1576 e 5,54 / 3643 |
| Detalhe Alto | 1,03 / 1071 e 1,19 / 2061 | 5,20 / 1762 e 5,99 / 4154 |

- Sol: o sol da foto do céu ficava cerca de 150 graus fora da luz da fase. O céu agora gira até coincidir. O clarão aparece olhando para o sol e some atrás de parede.
- Sombra de nuvem: cobria o mapa inteiro ou nada. Com manchas menores (420 m no lugar de 760), escurece em cerca de 15% de 2 a 5% da vista alta. Continua discreta.
- Quebra: um laptop e um vidro se desfizeram em pedaços. Caixa de papelão não foi vista.

## Climas (Médio)

| Clima | Placa, ms |
|---|---|
| Limpo | 2,84 |
| Chuva leve | 2,88 |
| Tempestade | 2,53 |
| Névoa | 2,86 |
| Neve | 2,49 |

Zero erros. Neve e tempestade ficam bem escuras, e o chão do Galpão 12 não fica branco com neve.

## Build de medição e GPU Resident Drawer (28/12/2026)

Build de desenvolvimento (Windows 64, Mono), RTX 4050, D3D12, 1920x1080, **nível Alto**. `Bench.cs`: 7 vistas, duas passadas de 240 quadros, semente fixa. Quadro em média / 1% pior. CPU = linha principal ocupada (`PlayerLoop` menos `WaitForLastPresentation`), média. Placa = mediana por vista, média. O quadro fica preso pela espera da apresentação, causa não identificada.

| Mapa | Drawer | Quadro, ms | CPU, ms | Placa, ms | Desenhos | SetPass | Mil triângulos | Memória / placa, MB |
|---|---|---|---|---|---|---|---|---|
| Galpão 12 | Desligado | 19,53 / 106,15 | 6,88 | 11,75 | 2343 | 110 | 1517 | 273 / 967 |
| Galpão 12 | Ligado | 19,43 / 86,81 | 6,75 | 11,65 | 1827 | 110 | 1574 | 293 / 970 |
| Galpão 12 | Com oclusão | 19,48 / 91,42 | 6,86 | 13,15 | 2247 | 115 | 855 | 295 / 970 |
| Avenida do Relógio | Desligado | 18,53 / 22,17 | 4,92 | 9,43 | 2401 | 96 | 1527 | 514 / 982 |
| Avenida do Relógio | Ligado | 18,53 / 21,44 | 4,84 | 8,81 | 1237 | 87 | 1527 | 477 / 987 |
| Avenida do Relógio | Com oclusão | 18,57 / 25,82 | 5,11 | 9,65 | 1609 | 91 | 601 | 476 / 988 |
| Vila na Montanha | Desligado | 18,54 / 22,48 | 5,27 | 10,73 | 2355 | 81 | 2240 | 374 / 920 |
| Vila na Montanha | Ligado | 18,95 / 63,77 | 5,59 | 10,32 | 1537 | 77 | 2319 | 345 / 923 |
| Vila na Montanha | Com oclusão | 18,56 / 24,31 | 5,56 | 11,90 | 1901 | 80 | 1231 | 346 / 924 |
| Cidade Destruída | Desligado | 18,77 / 49,19 | 5,08 | 11,21 | 3053 | 89 | 1811 | 680 / 1149 |
| Cidade Destruída | Ligado | 18,76 / 49,29 | 5,00 | 10,48 | 2022 | 86 | 1828 | 628 / 1154 |
| Cidade Destruída | Com oclusão | 18,89 / 56,86 | 5,25 | 11,57 | 2657 | 90 | 754 | 535 / 1154 |

Partida no Galpão 12, 8 contra 8 com granadas, 40 s por rodada, aquecimento descartado:

| Rodada | Quadro médio, ms | 1% pior | Pior | Quadros acima de 33 ms |
|---|---|---|---|---|
| Sem drawer 1 | 26,36 | 447 | 624 | 79 |
| Com drawer 1 | 23,30 | 321 | 745 | 75 |
| Com drawer 2 | 22,66 | 307 | 752 | 65 |
| Sem drawer 2 | 21,73 | 259 | 1385 | 59 |

- As rodadas melhoram com o tempo, com ou sem drawer: não dá para concluir sobre ele. Os engasgos são grandes e a causa não foi separada.
- `Player.log` das cinco execuções: nenhum erro, exceção, variante faltando nem `JobTempAlloc`.
- **Decisão:** drawer continua ligado (empate em CPU); oclusão continua desligada. Detalhes em [TECNICAS_UNITY.md](TECNICAS_UNITY.md), itens 2 e 7.

### Corte de variantes: a imagem não mudou

No Editor, shaders antigos contra novos, em Galpão 12, Avenida do Relógio e Cidade Destruída, nos quatro níveis, 4 vistas: diferença média de 0,60 a 1,14 em 255, contra 0,57 a 1,30 entre duas fotos do mesmo shader. Conferido a olho. Não foram fotografados a neve nem a vila, e as fotos não comparam build antiga com nova.

Tempo de placa do `dynamic_branch` no Editor, shaders antigos e novos alternados, 4 vistas, média das medianas por vista, em ms (entre parênteses, menor e maior passada):

| Mapa | Nível | Antigo | Novo |
|---|---|---|---|
| Galpão 12 | Baixo | 8,33 (8,07 a 8,74) | 8,11 (8,05 a 8,21) |
| Galpão 12 | Alto | 13,34 (12,94 a 13,64) | 13,12 (12,62 a 13,46) |
| Avenida do Relógio | Baixo | 5,09 (4,87 a 5,34) | 5,13 (4,88 a 5,37) |
| Avenida do Relógio | Alto | 9,75 (9,55 a 10,04) | 9,27 (9,13 a 9,40) |

Sem piora além do ruído. Na Avenida são três passadas do antigo e duas do novo. Falta medir na Radeon integrada, onde o `if` pode pesar mais.

## Teto de quadros, engasgos e variantes (28/12/2026)

Build de desenvolvimento com strict matching, RTX 4050, D3D12, 1920x1080.

**Teto de 54 quadros.** O perfil global do driver da NVIDIA (610.91) tem *Frame Rate Limiter* = 54. Causa encontrada, a confirmar quando o dono desligar (app da NVIDIA, configurações globais de gráficos, taxa máxima de quadros). Mediana no menu, por `-benchpace`: 18,54 ms; sem câmera nem interface 18,53; teto 240: 18,51; teto 30: 33,33; fila 1 e 4: 18,52; janela 640x360: 18,52; sincronia 1: 18,21.

**Engasgos.** Galpão 12, 8 contra 8, granadas, nível Alto, 40 s por rodada:

| Rodada | Acima de 33 ms, antes | depois | 1% pior, ms, antes | depois | Maior, ms, antes | depois |
|---|---|---|---|---|---|---|
| Sem drawer 1 | 79 | 1 | 447 | 25 | 624 | 110 |
| Com drawer 1 | 75 | 0 | 321 | 19 | 745 | 21 |
| Com drawer 2 | 65 | 7 | 307 | 38 | 752 | 137 |
| Sem drawer 2 | 59 | 0 | 259 | 20 | 1385 | 24 |

"Depois" é a mesma partida repetida após o computador reiniciar, **não uma correção**: nada do combate mudou. É uma rodada só de cada. Memória livre na repetição: 0,9 a 3,3 GB. A causa dos valores de antes não está provada ([TECNICAS_UNITY.md](TECNICAS_UNITY.md), item 8). `Player.log` sem exceção nem variante faltando.

**Variantes que faltam.** `-benchvariants`, antes da correção: 24 de 48 combinações com erro de variante (`Surface`, `Foliage`, `Grime`). Faltam: nível Baixo com sombra Média, Alta ou Ultra; níveis Médio a Ultra com sombra Baixa; e níveis Médio a Ultra com o SSAO cortado e sombra de lâmpada ligada. A correção no `GraphicsDirector` ainda não foi conferida em build. Níveis Baixo, Médio e Ultra só foram abertos neste teste; fotos não conferidas, e não houve medida neles.

## Relevo e mistura de materiais (28 e 29/12/2026)

No Editor, 1920x1080, RTX 4050. Milissegundos de placa a mais no passe opaco (`DrawOpaqueObjects`), ligado menos desligado na mesma vista: 4 voltas alternadas de 60 quadros, mediana. O quadro inteiro oscila mais que isso e não serve para comparar.

| Fase | Vista | Baixo | Médio | Alto | Muito alto |
|---|---|---|---|---|---|
| Galpão 12 | Tijolo, de lado | 0,00 | 0,01 | 0,07 | 0,05 |
| Galpão 12 | Bloquete, de perto | 0,00 | 0,01 | 0,13 | 0,13 |
| Galpão 12 | Geral | 0,00 | 0,01 | 0,09 | 0,05 |
| Galpão 12 | Contêiner, de perto | 0,00 | 0,03 | 0,03 | 0,03 |
| Cidade | Tijolo, de lado | 0,00 | 0,00 | 0,10 | 0,10 |
| Cidade | Geral | 0,00 | 0,00 | 0,03 | 0,02 |
| Vila na Montanha | Calçamento, de perto | 0,00 | 0,04 | **0,18** | **0,18** |
| Vila na Montanha | Calçamento, de lado | 0,00 | 0,04 | 0,16 | 0,13 |
| Vila na Montanha | Geral | 0,00 | 0,03 | 0,12 | 0,12 |
| Vila na Montanha | Muro de pedra, de perto | 0,00 | 0,04 | 0,14 | 0,11 |
| Ruínas | Tijolo, de lado | 0,00 | 0,01 | 0,10 | 0,11 |
| Ruínas | Bloquete, de perto | 0,00 | 0,01 | 0,16 | 0,16 |
| Ruínas | Geral | 0,00 | 0,00 | 0,05 | 0,04 |

- As primeiras medidas da segunda fase de cada lista davam zero por erro do roteiro (o material dividido ficava desligado dos dois lados) e foram descartadas. O roteiro foi corrigido.
- Na Vila, o Médio foi medido antes do último ajuste da beira da neve no calçamento (uma leitura de textura a mais).
- Neve nas pedras, troncos e tocos: 0,01 ms no Alto e 0,00 a 0,01 no Baixo, em três vistas de perto.
- Normal de detalhe em concreto, no Médio: a foto muda 0,9 em 255, contra 0,7 a 1,0 entre duas capturas iguais. Ficou só na chapa.
- Variantes contadas no Editor, antes do corte: 22.083.054.707 antes e depois. A build não foi refeita.
- GPU Resident Drawer ativo durante as medidas: 244 plantas nas Ruínas, Console sem erro.
- O Editor pinta de ciano o que ainda compila. `Relief.cs` espera a compilação antes de cada foto e medida.

## Pedaços de destruição (01/01/2027)

Editor, Galpão 12, Muito alto, tempo da linha principal para desfazer 13 objetos no mesmo quadro (129 pedaços), quatro voltas alternadas na mesma partida:

| Volta | Reserva vazia, como era | Reserva pronta | Montar a reserva de 200, uma vez por fase |
|---|---|---|---|
| 1 | 12,80 ms | 2,43 ms | 6,26 ms |
| 2 | 8,42 ms | 2,45 ms | 6,83 ms |
| 3 | 8,45 ms | 2,31 ms | 6,02 ms |
| 4 | 8,97 ms | 2,43 ms | 6,12 ms |

Duas granadas de verdade num objeto: pedaços no chão, 0 erros no Console. Não medido em build nem nos outros níveis.

## Não testado

Relevo e neve das pedras em build. Build nos níveis Baixo, Médio e Ultra; build de lançamento; Radeon integrada; memória depois de dez trocas; outros mapas, outros tamanhos de time e dificuldades; Conquista. Furo de tiro de outro jogador no banco, no monitor e no gabinete em partida em rede (conferido só o tiro local e o dos bots). Os roteiros estão em `tools/unity/game/Perf.cs` e `Battery.cs`.
