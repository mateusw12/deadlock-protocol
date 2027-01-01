# Técnicas da Unity: mais bonito e mais leve

28/12/2026. Unity 6000.4.7f1, URP 17.4. Feito lendo o código do projeto, o pacote do URP instalado e o manual da versão 6.4. **Ligados até agora: a água (item 1) e o GPU Resident Drawer (item 2). A build de desenvolvimento sai e foi medida em 28/12/2026** (itens 0, 2 e 7; só no nível Alto). Onde há número, ele vem dessa build, do Editor, de [TESTES.md](TESTES.md), [RETOMADA.md](RETOMADA.md) ou da contagem das fases; onde não há, o ganho é expectativa.

## Resumo

1. **O gargalo provável é a quantidade de desenhos, não a placa.** São de 1.150 a 5.900 por quadro nos mapas novos.
2. **A memória de vídeo sobra.** O Alto usa cerca de 650 MB de um teto de 2.600 MB. Dá para gastar em textura melhor.
3. **Vegetação é o ponto mais fraco da imagem**, e também o que mais multiplica desenhos. As duas coisas se resolvem juntas.

| Ordem | Técnica | Beleza | Desempenho | Trabalho |
|---|---|---|---|---|
| 0 | [Medir em build](#0-medir-antes) (feito: build e medida no Alto) | - | Base de tudo | Pequeno |
| 1 | [Ligar o shader de água que já existe](#1-água) (feito em Cais Morto) | Alta, onde há água | Neutro | Pequeno |
| 2 | [GPU Resident Drawer](#2-gpu-resident-drawer) (ligado; na build, empate em CPU) | - | Menos desenhos; tempo igual | Médio |
| 3 | [Vegetação nova, com capim instanciado](#3-vegetação) | Muito alta | Alto | Grande |
| 4 | [Texturas 2K só nos objetos grandes](#4-texturas) | Alta | Usa memória que sobra | Médio |
| 5 | [Relevo das paredes e pisos pelo mapa de altura](#5-relevo-e-mistura-de-materiais) (feito) | Alta em pedra e calçamento de perto; discreta no tijolo | até 0,18 ms no Alto | Médio |
| 6 | [Reflexo por sala, lâmpada curta e cor por mapa](#6-luz-e-reflexo) (feito) | Média: aparece em metal, vidro e piso liso | Ícaro: até 0,10 ms a menos no Baixo e 0,21 no Médio; Alto e Muito alto por medir | Médio |
| 7 | [Oclusão pela placa](#7-oclusão) | - | Depende do mapa | Pequeno, depois do 2 |
| 8 | [Preparar shaders no carregamento](#8-engasgos) | - | Menos engasgo | Médio |

## Já temos: não refazer

| Assunto | Como está |
|---|---|
| Luzes | Forward+ nos quatro níveis: muitas lâmpadas por área sem limite por objeto |
| Luz que rebate | Própria (`Bounce.cs`), calculada ao carregar. A da Unity (Adaptive Probe Volumes) precisa ser assada no Editor, e as fases aqui nascem por código |
| Suavização e escala | STP do Médio ao Ultra; FXAA e FSR no Baixo; resolução automática |
| Sombra de contato | SSAO do Médio em diante, mais `Grime.cs` |
| Névoa, fumaça, fachos, clima, neve, chão molhado | Próprios |
| Textura | BC7 e BC5, mipmaps com streaming, recorte da folha preservado de longe |
| Paredes e pisos | Juntos em malhas por região de 24 m, material e tinta |
| Cor final | ACES, com exposição por fase |
| Vento | No shader `Foliage`: tronco, galho e folha |

## 0. Medir antes

No Editor o quadro fica preso em cerca de 18,5 ms em **qualquer** nível, então ele não mostra o ganho de quase nada. Antes da primeira técnica: uma build, os mesmos pontos de vista e a mesma semente.

Anotar por ponto: média e 1% pior do quadro, tempo de CPU, tempo da placa, desenhos, memória. `tools/unity/game/Perf.cs` já faz isso no Editor; falta levar para a build.

**O modo de medição está pronto** (`Game/Scripts/Bench.cs`, só no Editor e em build de desenvolvimento): `-bench <pasta> -benchmaps warehouse,city,village,ruins -benchtier High -benchlive warehouse -benchseconds 40`. Ele não lê nem grava as opções do jogador, compara o drawer desligado, ligado e com oclusão, e roda partidas com robôs e granadas.

**A build sai.** Desenvolvimento, Windows 64, Mono, em `Builds/bench` (fora do Git), com *strict shader variant matching* ligado só para o teste:

| Build | Tempo | Tamanho |
|---|---|---|
| Primeira depois do corte, cache limpo | 38 min 10 s | 2,13 GB |
| Seguinte, só `Surface` recompilado | 13 min 27 s | 2,13 GB |
| Com os shaders já em cache | 11 min 12 s | 2,13 GB |

**O que travava eram as variantes.** Contadas na build, depois do corte que o URP e a Unity já fazem:

| Shader | Antes | Depois |
|---|---|---|
| `Deadlock/Surface` | 2.694 | 333 |
| `Deadlock/Foliage` | 1.254 | 666 |
| Todos os shaders | 5.563 | 2.822 |

- As keywords de material (normal, metal, brilho, coordenada do mundo, quebra de repetição, neve, desgaste) viraram `dynamic_branch_local`: um `if` na placa, sem variante. Só o recorte (`_ALPHATEST_ON`) continua como variante.
- Tempo de placa do `if` no Editor (RTX 4050, Baixo e Alto, Galpão 12 e Avenida): igual dentro do ruído. Números em [TESTES.md](TESTES.md). Radeon integrada não medida.
- A névoa virou `dynamic_branch _ FOG_LINEAR`, a única que o jogo usa.
- `LOD_FADE_CROSSFADE` saiu de `Surface`: só `tree_a`, `tree_b` e `tree_c` esmaecem, com `Deadlock/Foliage`. Um `LODGroup` em CrossFade com `Surface` pede a linha de volta.
- Lightmap, probe volumes, sombra suave por qualidade e as demais suspeitas já eram removidas pela Unity; as linhas ficaram.
- Ficaram as que o reflexo por sala e a máscara de luz vão usar, o `DOTS_INSTANCING_ON` e o Keep All.
- Dois defeitos que só apareceriam na build: a névoa era removida por inteiro (a cena não tem névoa; o `GraphicsSettings` agora mantém a linear), e a pintura ligava combinação de desgaste que a build não tinha.
- **Ainda em aberto, reproduzido na build em 28/12/2026:** o URP só guarda `_ADDITIONAL_LIGHT_SHADOWS` junto com `_SCREEN_SPACE_OCCLUSION`, os dois ou nenhum. Com strict matching, faltam variantes em `Surface`, `Foliage` e `Grime` em 24 das 48 combinações de nível, opção de sombra e corte de SSAO (todas as que misturam os dois). `GraphicsDirector.Cuts` agora liga a sombra de lâmpada só com o SSAO; **não conferido em build**.

**O modo de medição** (`Game/Scripts/Bench.cs`, só no Editor e em build de desenvolvimento): `-bench <pasta> -benchmaps warehouse,city,village,ruins -benchtier High -benchlive warehouse -benchseconds 40`. Ele não lê nem grava as opções do jogador, compara o drawer desligado, ligado e com oclusão, e roda partidas com robôs e granadas.

**Na build o quadro também fica preso**, em 18,52 ms (54 FPS). **Causa encontrada:** o perfil global do driver da NVIDIA tem *Frame Rate Limiter* = 54 (lido por NVAPI, nada alterado); a confirmar quando o dono desligar. No menu, sem câmera nem interface, teto 240, fila 1 ou 4 e janela de 640x360 deram a mesma mediana; teto 30 deu 33,33 ms. Vale o tempo de CPU ocupada e o da placa. Cancelar ou terminar uma build deixa sujos os assets do URP e o `ProjectSettings`: conferir o `git status`.

**Mapas que valem como teste**, pela contagem das fases:

| Mapa | Objetos | Modelos diferentes | Plantas | Os mais repetidos |
|---|---|---|---|---|
| Avenida do Relógio | 1.407 | 62 | 638 | flores 373, ar-condicionado 268, capim 104 |
| Cidade Destruída | 1.010 | 54 | 62 | entulho 346, barreira 64 |
| Galpão 12 | 607 | 71 | 343 | capim 266, caixa de papelão 60 |
| Vila na Montanha | 559 | 34 | 165 | pinheiros 105, pedras 91 |

Muito objeto e pouco modelo diferente é o caso ideal para agrupar.

## 1. Água

**Feito em Cais Morto.** O mar tinha se perdido na migração: a oeste do cais só havia vazio. `Backdrop.cs` agora monta uma malha única com o material `Render/Water` (shader `Deadlock/Water`: ondas, cor pela profundidade, espuma na borda, reflexo por ângulo). Todo mapa com `Yard.Shore` ganha mar.

- **Medido no Editor, 1080p, uma vista do convés:** 4,35 ms de GPU sem mar e 4,22 ms com mar, ou seja, diferença dentro da variação. Falta medir em build.
- **Falta:** a superfície `water`, para tanque e poça, ainda cai em `flat` (`Paint.cs`), mas nenhum mapa a usa hoje.
- **Cuidado:** água transparente fica fora do lote de opacos. Uma malha por trecho, não por ladrilho.

## 2. GPU Resident Drawer

A placa guarda a lista de objetos e desenha os iguais de uma vez. Alivia a CPU.

**Situação no projeto:**

| Requisito | Estado |
|---|---|
| Forward+ | Pronto nos quatro níveis |
| SRP Batcher | Ligado |
| Shaders com DOTS Instancing | O arquivo está incluído em `Surface`, `Foliage`, `Emissive`, `Glass` e `LightShaft`. Provado em tela |
| Sem `MaterialPropertyBlock` no cenário | Só personagens e efeitos usam |
| BatchRendererGroup Variants em Keep All | Ligado; sem isso o drawer se recusa a ligar |
| Opção no asset de cada nível | Ligada nos quatro (`GraphicsSetup.cs` grava o mesmo) |

**O que esperar:** ganha nos objetos repetidos da tabela acima. As paredes ganham menos, porque cada malha de região é única e não há com o que agrupar; são de 226 a 1.091 malhas por mapa, no mínimo.

**Medido na build em 28/12/2026**: nível Alto, 1920x1080, RTX 4050, D3D12, cena parada, 7 vistas, duas passadas de 240 quadros. CPU = linha principal ocupada (`PlayerLoop` menos a espera da apresentação), média; placa = mediana por vista, média.

| Mapa | Desenhos sem / com | CPU sem / com | Placa sem / com |
|---|---|---|---|
| Galpão 12 | 2.343 / 1.827 | 6,88 / 6,75 ms | 11,75 / 11,65 ms |
| Avenida do Relógio | 2.401 / 1.237 | 4,92 / 4,84 ms | 9,43 / 8,81 ms |
| Vila na Montanha | 2.355 / 1.537 | 5,27 / 5,59 ms | 10,73 / 10,32 ms |
| Cidade Destruída | 3.053 / 2.022 | 5,08 / 5,00 ms | 11,21 / 10,48 ms |

- Os desenhos caem de 22% a 48%. **O tempo de CPU empata** dentro do ruído (na Vila, a média com ele foi puxada por engasgos). A placa fica um pouco menor.
- Imagem: diferença média de 0,4 a 1,1 em 255, sem defeito (Galpão e Avenida conferidos a olho).
- Partida de 40 s no Galpão 12, 8 contra 8 com granadas: sem exceção; os números variam mais entre rodadas iguais do que entre com e sem.
- Nenhum `JobTempAlloc`, erro ou variante faltando nos cinco `Player.log`. No Editor o aviso continua aparecendo.

**Decisão:** como é empate, o drawer **continua ligado**, sem mudança. Revisar se a CPU passar a ser o limite.

**Falta:**
1. Medir nos outros níveis, na Radeon integrada e em build de lançamento.
2. Neve, vento e troca de nível de detalhe em movimento.
3. Testar *Small-Mesh Screen-Percentage*: some com objeto minúsculo na tela. Nada que sirva de cobertura pode entrar.

**Riscos:** objeto criado, quebrado ou arremessado atualiza a lista. A transição animada entre níveis de detalhe não funciona com ele, só a por distância.

## 3. Vegetação

Hoje são duas árvores e dois pinheiros. As árvores têm 2.540 triângulos, copa em placas com textura 1K e sem mapa de normal.

**Modelos:** pacotes 96 a 98, 116, 118 a 120 de [MODELOS_VEGETACAO.md](MODELOS_VEGETACAO.md), à espera da escolha do dono.

**Para ficar bonito:**
- Mapa de normal na folha e normais da copa apontando para fora, como numa esfera: a árvore ganha volume em vez de parecer papel.
- Luz atravessando a folha: o shader já tem (`_Translucency`); ajustar com o sol baixo.
- Variação de cor, tamanho e giro por planta, calculada pela posição, sem material novo.
- Grupos, não espalhamento igual: árvore, arbusto em volta, capim e folhas no pé.
- Chão que combina: `forestFloor` e `grassLush` já existem.

**Para ficar leve:**
- **Capim não pode ser um objeto por tufo.** Desenhar em lotes por região com `Graphics.RenderMeshInstanced`, como `FxPools.cs` já faz com faíscas, e descartar por distância.
- Folha recortada justa ao desenho: menos área transparente, menos pixel pintado duas vezes. É o maior custo de placa da folhagem.
- Árvore com três níveis mais uma imagem plana para longe.
- Sombra do capim desligada longe.

**Opção Vegetação** (proposta: Baixo, Médio, Alto, Muito alto) muda capim, distância, vento e sombra. Árvore, arbusto e mato que **escondem jogador** ficam iguais em todos os níveis.

## 4. Texturas

- 381 dos 679 arquivos de objeto são 1K e 149 são 512. Paredes e pisos já são quase todos 2K.
- **Custo:** cor e normal em 2K com máscara em 1K dão cerca de 12,6 MB por material; em 1K com máscara 512, cerca de 3,2 MB. Cem materiais a mais em 2K somam perto de 950 MB sem streaming: cabe no Alto, não no Baixo.
- **Fazer:** 2K só em veículo, árvore, porta, máquina e móvel grande. Objeto de mão fica em 1K.
- O teto do importador (`ArtTextures.cs`) já aceita 2K em objeto grande, mas o arquivo de origem tem de ser baixado de novo em 2K. Aumentar arquivo de 1K não cria detalhe.
- **Opção Texturas** (Automático, Baixo, Médio, Alto, Muito alto): escrita em 28/12/2026. Com as texturas de hoje, a diferença entre Médio e Muito alto está mais na nitidez de lado (anisotropia 4, 8 e 16) do que no tamanho.

## 5. Relevo e mistura de materiais

**Feito.** O plano dizia que a máscara já guardava a altura no canal B. Não guardava: o B era zero em tudo, menos em quatro ferrugens. A altura agora vem dos mapas de deslocamento das mesmas fotos (Poly Haven, CC0), gravados por `tools/unity/art/height.py` em 16 máscaras. Rodar `surfaces.py` de novo zera o B: rode `height.py` depois.

| Técnica | Onde | Nível | Resultado |
|---|---|---|---|
| Parallax Occlusion Mapping, com sombra do sol na própria junta | Tijolo, calçamento, pedra, entulho e bloquete; some entre 4,5 e 8 m | Alto e Muito alto | Entrou. Forte em pedra e calçamento; de frente, discreto no tijolo e no bloquete, de 2 cm |
| Mistura pela altura: terra e neve entram primeiro nas frestas | Os mesmos, mais brita e asfalto | Médio em diante | Entrou. O maior ganho é a neve nas juntas da Vila |
| Normal de detalhe | Só chapa pintada: contêiner, aço, telha; até 7 m | Médio em diante | Entrou na chapa. Em reboco, concreto e tijolo ficou fora: a foto muda 0,9 em 255, o mesmo que o ruído entre duas capturas |
| Marcas em paredes grandes: trinca e reboco caído | `Grime.Marks`: até 48 por fase, sorteio fixo, 8 recortes espelhados e de tamanho variado, junto do rodapé ou da ponta da parede, até 2,4 m | Todos | Entrou. Cartaz, pichação, óleo, escorrido e trinca de asfalto já existiam em `Grime.cs` |
| Neve pousada em pedra, tronco e toco soltos | `Stage.Frost`, só nas fases nevadas e a céu aberto | Todos | Entrou. A pedra de deserto (`boulder_b`) puxa para o cinza frio só nessas fases |

**Como ligar.** Por material, sem keyword nova: `_Relief` (x fundura em metros, y sujeira pela altura, z normal de detalhe) na tabela `Reliefs` de `Paint.cs`; `_Frost` (x neve, y cinza) na tabela `Snowed` de `Stage.cs`. A contagem de variantes não mudou.

**Cuidados.**

- Toda variável do `UnityPerMaterial` precisa estar no bloco `Properties` dos **dois** shaders, `Surface` e `Foliage`. Faltando em um, o GPU Resident Drawer não desenha os objetos dele e o Console acusa.
- O relevo não muda silhueta nem colisão: na quina, a parede continua reta.
- As derivadas da textura ficam as da face lisa; as do ponto achado riscam a beira do tijolo.
- A quebra de repetição (`_BREAKUP`) mistura dois recortes e deixa tijolos pela metade na faixa de encontro. Já era assim; o relevo acompanha o mesmo recorte.

Medidas em [TESTES.md](TESTES.md). Fotos e tempo por vista: `tools/unity/game/Relief.cs`.

## 6. Luz e reflexo

**Feito, com medidas pendentes** (lista no fim do item).

| Técnica | Onde | Nível | Resultado |
|---|---|---|---|
| Reflexo por sala | `Mirrors.cs` acha os interiores por raios ao carregar (piso, teto e quatro paredes) e fotografa cada um uma vez, 64 px; `Reflect.hlsl` usa a foto com projeção em caixa | 4, 8, 12 e 16 salas, do Baixo ao Muito alto | Entrou. Piso, metal e vidro refletem a sala, não o céu |
| Lâmpada mais curta | `Stage.Lights`: a lâmpada para onde soma menos de 0,05 de luz; a intensidade sobe 5% para devolver o que o corte tira de perto | Todos | Entrou. Com 0,08 o ganho era maior, mas o Ícaro escurecia até 10% |
| Cor por mapa | `GameHost.Moods`: temperatura, tom, contraste e saturação. Vai na tabela de cor do URP, sem passe novo | Todos | Entrou. Pouca de propósito: laranja e azul são cores de time. Contraste só na Vila, na Base na Neve e na Cidade; em mapa escuro ele fechava a sombra |
| Recorte de luz (cookie) | Refletores | - | Ficou fora: o Galpão 12 perdeu 16% de claridade, os riscos parecem soltos no chão e o atlas ocuparia cerca de 16 MB (estimado) |
| Objeto pequeno sem sombra de longe | Níveis de detalhe 1 em diante | - | Ficou fora: 0,00 a 0,02 ms |

**Cuidados.**

- A foto entra com a cor da sala e a força da luz do ponto (`here` em `DLReflect`). Sem isso, o interior escurecia até 18%.
- Salas ligadas por uma passagem: `Mirrors.Join` faz as caixas se cruzarem em 1,5 m e o reflexo muda aos poucos. Sem isso aparecia uma linha vertical na parede da Base na Neve.
- Superfície fosca puxa para a cor média da sala, para o teto escuro não apagar o piso.
- Foto só 10 quadros depois de trocar o nível gráfico, e cancelada ao trocar de fase. O Editor perdeu a placa uma vez numa troca dessas; a causa não ficou provada.
- 128 px por sala levava o atlas do URP a 32 MB no Alto. Em piso fosco, 64 px sai igual.

**Medido** (Editor, 1920x1080, RTX 4050).

Complexo Ícaro, antes / depois, na mesma sessão, duas vistas, em ms:

| Nível | Passe opaco | Placa, quadro inteiro | CPU |
|---|---|---|---|
| Baixo | 1,14 / 1,10 e 1,26 / 1,16 | 4,01 / 3,89 e 4,17 / 4,04 | 2,18 / 2,12 e 2,14 / 2,18 |
| Médio | 2,41 / 2,25 e 2,51 / 2,30 | 10,70 / 10,58 e 11,30 / 11,06 | 4,06 / 4,16 e 4,25 / 4,25 |

Claridade média da foto no Alto (0 a 255), antes / depois: Galpão 12 78,7 / 80,0; Ícaro 65,5 / 65,2 e 74,5 / 77,3; Base na Neve 78,6 / 87,0; Estação 75,1 / 85,4 na sala 1 e **51,3 / 47,4 na sala 3**, a única que escureceu de modo visível (o céu deixou de clarear o galpão dos trens; os soldados seguem legíveis).

Soldados dos dois times conferidos no Alto em Ícaro, Estação e Ruínas, antes do último ajuste do fosco. Chuva na Cidade: claridade igual (60,9 / 60,3).

**Falta conferir** (parado em 29/12/2026):

- custo no Alto e no Muito alto; custo em Galpão 12, Estação, Cidade, Vila e Ruínas nos quatro níveis; repetir uma medida para ver se é estável;
- salas com 64 px: memória e tempo de carregamento (com 128 px: 282 ms de procura, 123 de escolha e 649 ms nas 12 fotos do Alto);
- tronco da Vila e salas do Ícaro no Baixo, no Médio e no Muito alto;
- contagem de variantes (referência: 22.083.054.707);
- tudo isso em build.

Ferramenta: `tools/unity/game/Luz.cs` (fotos, custo, soldados dos dois times, prova de troca de nível).

## 7. Oclusão

A assada da Unity não serve, porque a fase nasce por código. A da placa depende do item 2.

- Ajuda em mapa fechado e com objetos repetidos: Cidade Destruída, Mercado, Complexo Ícaro.
- Cada objeto é testado por uma **esfera**. Uma malha de parede de 24 m vira uma esfera enorme e quase nunca é descartada. Testar regiões menores (12 m) junto: mais malhas, porém melhor descarte.
- Em mapa aberto pode piorar. Ligar por mapa só com medida.
- **Medido na build** (mesma medida do item 2), com o drawer ligado, sem / com oclusão:

| Mapa | Mil triângulos | CPU | Placa |
|---|---|---|---|
| Galpão 12 | 1.574 / 855 | 6,75 / 6,86 ms | 11,65 / 13,15 ms |
| Avenida do Relógio | 1.527 / 601 | 4,84 / 5,11 ms | 8,81 / 9,65 ms |
| Vila na Montanha | 2.319 / 1.231 | 5,59 / 5,56 ms | 10,32 / 11,90 ms |
| Cidade Destruída | 1.828 / 754 | 5,00 / 5,25 ms | 10,48 / 11,57 ms |

Corta metade dos triângulos, mas não ganha tempo em mapa nenhum. **Fica desligada.**

## 8. Engasgos

- **Variantes:** cortadas (item 0).
- **Shaders:** a primeira vez que um efeito aparece, a placa compila e o jogo trava um instante. `Fx.WarmUp` já cobre os efeitos. `GraphicsStateCollection` grava numa partida o que foi usado e prepara tudo no carregamento. A Unity marca essa API como experimental.
- **Preparo no carregamento: escrito em 01/01/2027, sem medida e sem arquivo gravado, portanto ainda sem efeito no jogo.**
  - `StateWarmer.cs` lê `Assets/StreamingAssets/States/<nível>.graphicsstate` e aquece em lotes, fora da linha principal, enquanto a fase é montada. Depois da fase pronta, espera no máximo 4 s (`GameHost.WarmWait`); o que faltar fica para o próximo carregamento.
  - Sem arquivo, com arquivo de outra API gráfica, sem compilação em paralelo ou com erro, o jogo abre sem o preparo. No Editor ele não roda.
  - Gravar só funciona em build de desenvolvimento, um arquivo por nível: `-benchtrace <pasta> -benchtour <mapas> -benchwarm no`. Comparar: `-benchwarm no` contra `-benchwarm <pasta>`, com `-benchrounds 2`. Shader de computação fica de fora da gravação (limite da Unity). Mudou shader ou nível gráfico, grave de novo.
- **Medido em 28/12/2026, Galpão 12, 8 contra 8, Alto, 4 rodadas de 40 s** (tabela em [TESTES.md](TESTES.md)):
  - Primeira medida: 59 a 79 quadros acima de 33 ms por rodada, pior de 0,6 a 1,4 s, linha principal com 1% pior de 240 a 420 ms.
  - Repetição depois de o computador reiniciar, sem mudar o código do combate: 0 a 7 por rodada, pior de 21 a 137 ms.
  - **Causa dos engasgos grandes: não provada.** A suspeita é memória cheia (16 GB; o Editor tinha 9,4 GB reservados e sobravam menos de 1 GB numa conferência), mas a primeira medida não registrou memória. A rodada curta de 15 s, antes do reinício, teve 2 a 16 quadros acima de 33 ms e pior de 280 ms.
  - Na repetição, 7 dos 11 quadros lentos caíram numa rodada só (`com 2`), quase todos entre 1,5 e 2 s do começo, esperando a placa (`DXGI.WaitOnSwapChain`); o pior (137 ms) veio no quadro de uma granada. Nenhum teve coleta de lixo; os três piores tiveram 0 a 2 falhas de página.
- **Limitador do driver:** o perfil global da NVIDIA tem *Frame Rate Limiter* = 54 (item 0). Enquanto existir, comparar CPU, placa e quadros acima de 33 ms, não a média.
- **Em aberto:** repetir a medida com memória cheia de propósito e com a memória livre; partida longa; primeira execução com o cache de shader do driver vazio (`-benchtrace` e `-benchwarm` refeitos em 01/01/2027, nunca rodados); `-benchprofile`, nunca rodado.
- **Objetos criados em combate** (lido no código; na build, 2 a 4 KB de lixo por quadro e nenhuma coleta nos quadros lentos):
  - Já reaproveitam: sons, granadas, marcas, faíscas, cápsulas, corpos e armas no chão sem acessório.
  - **Corrigido** (medido só no Editor, [TESTES.md](TESTES.md)): cada pedaço de objeto quebrado nascia com cinco componentes no meio da explosão. `Debris.cs` agora cria a reserva do nível (24, 60, 120 ou 200) ao montar a fase: 13 objetos desfeitos no mesmo quadro caíram de 8,4 a 12,8 ms para 2,3 a 2,5 ms. Falta conferir na build. Indício de que pesava: depois de uma granada com 13 objetos quebrados, um quadro de 45 ms tinha criação de objeto entre os marcadores.
  - Ficaram, por serem poucos: a malha escura de cada lâmpada tubular quebrada, o desenho "estragado" de cada objeto, a primeira granada e a primeira arma no chão de cada tipo, e arma no chão com acessório, que é destruída e não volta para a reserva.

## Modelos novos: regras

- Um material por objeto; juntar texturas em atlas na importação.
- Níveis de detalhe acima de 500 triângulos. O **Mesh LOD** da Unity gera sozinho ao importar e economiza trabalho. Não funciona em desenho instanciado à mão, como o capim, nem na malha que o jogo monta ao carregar.
- O importador atual já espera modelos com níveis próprios. Testar Mesh LOD em cinco objetos antes de trocar o processo.
- Repetir modelo com giro, escala e sujeira diferentes é melhor do que ter mais modelos: enche o mapa e agrupa.

## Não vale agora

| Técnica | Por quê |
|---|---|
| Reflexo em espaço de tela | Não vem no URP 17.4 instalado. Só trocando a versão da Unity |
| Surface Cache GI | Está no pacote, mas atrás de uma chave de teste. O `Bounce.cs` já faz o papel |
| Trocar para HDRP | Refaria todos os shaders e não cabe na placa de 1 GB |
| Ray tracing | Fora do alcance do Baixo e do Médio |
| Static batching | Não combina com o Resident Drawer nem com fase montada ao carregar |
| Terrain da Unity | As fases usam sólidos com física própria; seriam dois chãos |

## Como aprovar cada técnica

1. Uma por vez, em um mapa.
2. Foto do mesmo ponto antes e depois, nos quatro níveis.
3. Build: média, 1% pior, CPU, placa, desenhos e memória.
4. Entra se melhora a imagem sem estourar o orçamento, ou melhora o tempo sem piorar a imagem.
5. Resultado anotado em [TESTES.md](TESTES.md), inclusive quando não der certo.

## Fontes

Manual da Unity 6.4: [GPU Resident Drawer](https://docs.unity3d.com/6000.4/Documentation/Manual/urp/gpu-resident-drawer.html) · [objetos compatíveis](https://docs.unity3d.com/6000.4/Documentation/Manual/urp/make-object-compatible-gpu-rendering.html) · [oclusão pela placa](https://docs.unity3d.com/6000.4/Documentation/Manual/urp/gpu-culling.html) · [Mesh LOD](https://docs.unity3d.com/6000.4/Documentation/Manual/lod/mesh-lod-introduction.html) · [preparar shaders](https://docs.unity3d.com/6000.4/Documentation/Manual/shader-pso-trace-warming.html) · [Adaptive Probe Volumes](https://docs.unity3d.com/6000.4/Documentation/Manual/urp/probevolumes-use.html) · [streaming de texturas](https://docs.unity3d.com/6000.4/Documentation/Manual/TextureStreaming.html)
