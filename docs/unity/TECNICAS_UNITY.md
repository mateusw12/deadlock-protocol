# Técnicas da Unity: mais bonito e mais leve

28/12/2026. Unity 6000.4.7f1, URP 17.4. Feito lendo o código do projeto, o pacote do URP instalado e o manual da versão 6.4. **Ligados até agora: a água (item 1) e o GPU Resident Drawer (item 2). Nada foi medido em build**: a tentativa de 28/12/2026 foi cancelada pelo tempo de compilação dos shaders. Onde há número, ele vem do Editor, de [TESTES.md](TESTES.md), [RETOMADA.md](RETOMADA.md) ou da contagem das fases; onde não há, o ganho é expectativa.

## Resumo

1. **O gargalo provável é a quantidade de desenhos, não a placa.** São de 1.150 a 5.900 por quadro nos mapas novos.
2. **A memória de vídeo sobra.** O Alto usa cerca de 650 MB de um teto de 2.600 MB. Dá para gastar em textura melhor.
3. **Vegetação é o ponto mais fraco da imagem**, e também o que mais multiplica desenhos. As duas coisas se resolvem juntas.

| Ordem | Técnica | Beleza | Desempenho | Trabalho |
|---|---|---|---|---|
| 0 | [Medir em build](#0-medir-antes) (modo pronto, build travada nos shaders) | - | Base de tudo | Pequeno |
| 1 | [Ligar o shader de água que já existe](#1-água) (feito em Cais Morto) | Alta, onde há água | Neutro | Pequeno |
| 2 | [GPU Resident Drawer](#2-gpu-resident-drawer) (ligado, ganho em CPU não provado) | - | A confirmar | Médio |
| 3 | [Vegetação nova, com capim instanciado](#3-vegetação) | Muito alta | Alto | Grande |
| 4 | [Texturas 2K só nos objetos grandes](#4-texturas) | Alta | Usa memória que sobra | Médio |
| 5 | [Relevo das paredes e pisos pelo mapa de altura](#5-relevo-e-mistura-de-materiais) | Alta de perto | Custa placa; Alto em diante | Médio |
| 6 | [Reflexo por ambiente](#6-luz-e-reflexo) | Alta em interior e piso molhado | Baixo custo se feito uma vez | Médio |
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

**Falta a build.** A de desenvolvimento (Windows 64, Mono) de 28/12/2026 foi cancelada com 8 min 36 s, ainda no `ForwardLit` de `Deadlock/Foliage`: 1.152 variantes de fragmento, a cerca de 0,5 a 0,7 por segundo nesta máquina. `Deadlock/Surface` tem os mesmos `multi_compile` e há 11 combinações de keyword nos materiais: a **estimativa** é de várias horas. Antes de tentar de novo, cortar variantes (tirar `multi_compile` sem uso ou filtrar na build). Cancelar a build deixa sujos os assets do URP e o `ProjectSettings`: conferir o `git status`.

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

**Medido em 28/12/2026, no Editor, nível Alto, 1080p, cena parada** (`tools/unity/game/Drawer.cs`, mediana por vista, duas passadas):

| Mapa | Desenhos sem / com | Linha principal sem / com | Placa sem / com |
|---|---|---|---|
| Galpão 12 | 2.916 / 1.958 | 7,61 / 8,29 ms | 13,00 / 12,94 ms |
| Avenida do Relógio | 2.658 / 1.169 | 5,88 / 6,08 ms | 10,69 / 9,09 ms |
| Vila na Montanha | 3.538 / 1.942 | 7,09 / 7,48 ms | 12,79 / 12,88 ms |

- Os desenhos caem de 33% a 56%, mas no Editor a linha principal ficou de 0,2 a 0,7 ms mais lenta. A linha de render não serve de medida ali: fica presa em cerca de 18 ms. **O ganho em CPU não está provado.**
- Corte por oclusão na placa: não compensou em nenhum dos três mapas. Fica desligado.
- Imagem: igual em 13 vistas; só o vidro de algumas janelas da Avenida muda um pouco.
- Partida com robôs no Galpão 12, trocando os quatro níveis e com objetos quebrando: sem erro. Com ele ligado o Console repete o aviso `JobTempAlloc` (27 e 49 vezes em duas partidas; nenhuma com ele desligado). Investigar.

**Falta:**
1. Medir na build, com e sem ele, nos mesmos mapas (ver item 0). Keep All aumenta o tempo da build e o número de variantes de shader.
2. Granada em sala cheia, neve, vento e troca de nível de detalhe em movimento.
3. Testar *Small-Mesh Screen-Percentage*: some com objeto minúsculo na tela. Nada que sirva de cobertura pode entrar.

**O aviso `JobTempAlloc`** não vem de código nosso: o projeto não usa Jobs nem `NativeArray`. Ele aparece no `Editor.log` depois de o drawer ser criado. A pilha só sai abrindo o Editor com `-diag-job-temp-memory-leak-validation`. Se aparece na build, não foi verificado.

**Riscos:** objeto criado, quebrado ou arremessado atualiza a lista; medir com granada em sala cheia. A transição animada entre níveis de detalhe não funciona com ele, só a por distância.

**Ficar com ele só se** o tempo de CPU cair na build sem defeito de imagem. Se piorar, desligar e registrar.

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

A máscara de cada textura já guarda a **altura** no canal B, e o shader `Surface` não a usa. É detalhe pago e parado.

| Técnica | Onde | Nível |
|---|---|---|
| Parallax Occlusion Mapping: pedra e tijolo com fundura de verdade | Calçamento, tijolo, entulho, até uns 8 m | Alto e Muito alto |
| Mistura pela altura: terra entra primeiro nas frestas da pedra | Beira de grama, neve e entulho | Médio em diante |
| Normal de detalhe, pequena e repetida | Parede e metal vistos de perto | Médio em diante |
| Decalques: rachadura, cartaz, infiltração, óleo | Paredes grandes | Todos, com limite |

Parallax não muda a silhueta nem a colisão. Ligar por material, com keyword, e medir de perto e de lado.

## 6. Luz e reflexo

- **Reflexo por ambiente.** Existe uma sonda só, a do céu. Interior reflete céu onde deveria refletir a sala. Uma sonda por sala importante, desenhada **uma vez** ao carregar, 128 px, com projeção em caixa (já ligada nos assets). O limite de memória e o tempo de carregamento decidem quantas.
- **Light cookies:** desenho de janela, grade e folha na luz. O asset já aceita e nenhum mapa usa. Muito efeito por pouco custo.
- **Menos lâmpada, mais intenção:** Base na Neve tem 101 luzes, Galpão 12 e Ícaro têm 95. Encurtar o alcance das que não se notam antes de criar novas.
- **Cor por mapa:** uma correção própria para cada fase, em vez da mesma para todas. Custo quase nulo.
- **Sombra:** cada cascata redesenha o cenário. Objeto pequeno não precisa fazer sombra na última.

## 7. Oclusão

A assada da Unity não serve, porque a fase nasce por código. A da placa depende do item 2.

- Ajuda em mapa fechado e com objetos repetidos: Cidade Destruída, Mercado, Complexo Ícaro.
- Cada objeto é testado por uma **esfera**. Uma malha de parede de 24 m vira uma esfera enorme e quase nunca é descartada. Testar regiões menores (12 m) junto: mais malhas, porém melhor descarte.
- Em mapa aberto pode piorar. Ligar por mapa só com medida.
- Medido só no Editor: não compensou em três mapas. Num ensaio no Galpão 12 cortou os triângulos pela metade sem ganho de tempo. Fica desligada; falta a build.

## 8. Engasgos

- **Shaders:** a primeira vez que um efeito aparece, a placa compila e o jogo trava um instante. `Fx.WarmUp` já cobre os efeitos. `GraphicsStateCollection` grava numa partida o que foi usado e prepara tudo no carregamento. A Unity marca essa API como experimental.
- **Memória:** evitar criar objeto em combate; reaproveitar pedaços de destruição e sons.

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
