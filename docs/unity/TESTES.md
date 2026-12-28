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

**Não há medida em build.** A build de desenvolvimento foi cancelada com 8 min 36 s, compilando as variantes de `Deadlock/Foliage` (222 de 1.152 no passe de fragmento aos 8 min). Detalhes em [TECNICAS_UNITY.md](TECNICAS_UNITY.md), item 0.

Ensaio do `Bench.cs` **dentro do Editor** (serve para conferir o roteiro, não prova ganho): Galpão 12, Alto, 1920x1080, RTX 4050, 7 vistas, duas passadas de 240 quadros, média das medianas por vista, em ms.

| Drawer | Quadro | Linha principal | Linha de render | Placa | Mil triângulos | Memória / placa (MB) |
|---|---|---|---|---|---|---|
| Desligado | 19,08 | 16,34 | 17,70 | 13,11 | 1.515 | 2.827 / 1.697 |
| Ligado | 18,52 | 15,94 | 16,74 | 11,21 | 1.645 | 2.803 / 1.701 |
| Ligado com oclusão | 18,52 | 16,00 | 17,43 | 12,84 | 804 | 2.803 / 1.701 |

- A contagem de desenhos saiu inválida nesse ensaio; o contador foi corrigido e não foi rodado de novo.
- Fotos das mesmas vistas, sem contra com: diferença média de 0,9 a 1,4 em 255 (ruído); não foram conferidas a olho.
- Partida de 6 s no ensaio, 8 contra 8 com granadas: sem exceção; quadro de cerca de 19,8 ms com e sem (uma das rodadas sem o drawer saiu fora do padrão, 43 ms, e foi desconsiderada). Curta demais para concluir sobre engasgo.
- Decisão: **não tomada**. O drawer segue como estava (ligado); a regra pede ganho de CPU em build.

## Não testado

Build; Radeon integrada; memória depois de dez trocas; outros mapas, outros tamanhos de time e dificuldades; Conquista. Os roteiros estão em `tools/unity/game/Perf.cs` e `Battery.cs`.
