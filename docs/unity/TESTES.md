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
| Bomba até o fim | Não rodou nesta bateria |
| Trocar os 4 níveis duas vezes no meio da partida | Passou, 0 erros; a primeira troca para Baixo e Médio parou 1,4 e 1,3 s |
| Modo, limite de FPS (30, 120, sem), sincronia, resolução, efeitos, sangue, volume | Passou, 0 erros |
| Nublado, chuva leve, chuva forte e névoa: abrir a partida | Passou, 0 erros; sem foto e sem FPS |
| CheckLogic | 356 de 356 |
| Quatro partidas seguidas em modos e níveis diferentes, 15 s cada (depois) | Passou, 0 erros; corpos em uso voltam a 0 ao sair |

## Abertura e carregamento (depois)

| Medida | Resultado |
|---|---|
| Abertura, com a cena recarregada em Play Mode | 10,5 s e 15,5 s |
| Carregar a 1ª, 2ª, 3ª e 4ª partida | 44,1 / 56,5 / 52,1 / 10,7 s |
| Texturas + malhas + alvos no menu, do Baixo ao Ultra | 281 / 420 / 434 / 446 MB |
| O mesmo em partida, do Baixo ao Ultra | 398 / 715 / 775 / 790 MB |

Não há medida anterior de carregamento para comparar. A do Baixo fica abaixo de 1 GB.

## Coronhada

| Teste | Resultado |
|---|---|
| Tecla V, 1ª rodada (pistola, fuzil, escopeta, metralhadora) | Um golpe por toque em todas |
| Tecla V, 2ª rodada, depois de recarregar a cena | **Falhou: nenhum golpe.** Causa não investigada; pode ser do teste |
| Primeira pessoa com pistola | Vista: sobe e desce, sem deformar |
| Primeira pessoa com fuzil | **Não vista**: na 1ª rodada o teste mostrou a pistola; na 2ª o golpe não saiu |
| Bot colado bate sozinho | Passou, nas duas rodadas, com 16 de dano |
| Pose do soldado | Fuzil lê bem. Com pistola quase não se nota, porque o braço já está esticado |

## Não testado

Build; Radeon integrada; FPS com chuva forte e neve; foto de cada clima; nuvens, clarão, sombras e reflexos desligados, Detalhe Baixo e Alto; caixa e vidro quebrando; memória depois de dez trocas; outros mapas, outros tamanhos de time e dificuldades; Conquista. Os roteiros estão em `tools/unity/game/Perf.cs` (`Skies`, `Air`, `Ablate`) e `Battery.cs` (`Modes`, `Leak`).
