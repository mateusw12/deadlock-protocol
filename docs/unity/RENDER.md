# Render e efeitos (frente 9)

## Shader de superfície: `Deadlock/Surface`

Nomes iguais aos do URP Lit: trocar `material.shader` conserva texturas e valores. Metal, oclusão, altura e lisura vão em **uma textura só**.

| Propriedade | O que é |
|---|---|
| `_BaseMap`, `_BaseColor` | Cor (BC7, sRGB) e tinta. Alfa só com recorte |
| `_BumpMap`, `_BumpScale` | Normal (BC5). Ligue a keyword `_NORMALMAP` |
| `_MetallicGlossMap` | Máscara linear (BC7): **R metal, G oclusão, B altura, A lisura**. Keyword `_METALLICSPECGLOSSMAP`. Enquanto usar URP Lit, ponha a mesma textura em `_OcclusionMap` |
| `_Metallic`, `_Smoothness` | Valem sem máscara |
| `_RoughScale` | Multiplica a aspereza da máscara (`rough` de materials.ts). Padrão 1 |
| `_MetalScale` | Multiplica o metal da máscara. Padrão 1 |
| `_OcclusionStrength` | 0 a 1 |
| `_EmissionMap`, `_EmissionColor` | Keyword `_EMISSION` |
| `_Tile` | Metros por repetição. UV0 da malha **em metros**; objeto com UV própria (0 a 1) usa 1 |
| `_WorldUV` (`_WORLDUV`) | UV projetada pela posição no mundo, em metros: dispensa UV na malha |
| `_Breakup` (`_BREAKUP`) | Quebra a repetição misturando duas amostras. Médio em diante; use em piso e parede grandes |
| `_Wear` | Vetor: x manchas, y sujeira junto ao piso e escorridos, z quinas gastas, w = 1 mostra metal nu na quina. É o `wearOf()` de materials.ts |
| `_WearMode` (`_WEAR_FACE`, `_WEAR_COLOR`) | 0: altura medida do pivô do objeto (origem no pé), sem quinas. 1: por face, no UV3. 2: máscara na cor do vértice, R quina, G sujeira, B abrigo da chuva (1 = seco), A queimado |
| `_WetResponse` | Quanto o material reage à chuva: 1 concreto e asfalto, 0,5 metal, 0 interior sempre seco |
| `_Puddles` | 0 a 1: poças nas faces viradas para cima |
| `_Snow` (`_SNOW`) | Neve: ondas do vento, relevo miúdo até 30 m (marolas, torrões e grão; Médio em diante), cristais ao sol (Médio em diante) e luz atravessando. O ArtBuilder liga em todo material `snow*` |
| `_Burn` | 0 a 1: queimado do objeto inteiro. Explosões queimam sozinhas o que está no raio |
| `_Cutoff`, `_AlphaClip` (`_ALPHATEST_ON`), `_Cull` | Recorte e face dupla |

UV3 do modo 1 (mesma convenção da web): `x, y` posição na face a partir do centro, em metros; `z` meia largura; `w` meia altura, positiva se a base da face encosta no piso, negativa se não.

O nível Low usa sozinho a versão barata (sem normal, desgaste só de cor). Não crie material por nível.

## Níveis de qualidade

A tabela é `Render/Scripts/TierDef.cs`. O menu **Deadlock/Render/Montar recursos** (`GraphicsSetup`) grava os valores em `Assets/Settings/Deadlock_<Nível>_RPAsset` e `_Renderer`, no `Deadlock_Volume`, nos materiais de `Render/Materials` e na `GraphicsLibrary` (Resources). Edite `TierDef` e rode o menu; não ajuste os assets à mão.

| | Low | Medium | High | Ultra |
|---|---|---|---|---|
| Sombra do sol | 1024, 1 cascata, 24 m | 2048, 2, 40 m | 4096, 3, 60 m | 4096, 4, 90 m |
| Sombra de lâmpada | não | 1024 | 2048 | 4096 |
| Textura | um mipmap a menos, 350 MB | 900 MB | 1500 MB | 2200 MB |
| Anisotropia | 2 | 4 | 8 | 16 |
| SSAO | não | meia resolução, 8 amostras | cheia, 8 | cheia, 12 |
| Fumaça volumosa | 1/3 da resolução | 1/2, com sol na poeira | 1/2 | cheia |
| Marcas no cenário | 48 | 128 | 256 | 440 |
| Partículas | 0,35 | 0,65 | 1 | 1,3 |
| Suavização | FXAA e FSR | STP | STP | STP |

A linha Textura e a Anisotropia seguem a opção **Texturas** (`GameSettings.Textures`): em Automático valem as do nível gráfico; nos outros quatro, as do nível escolhido (`TierDef.Of(TextureLevel, QualityTier)`).

Em jogo, `GraphicsDirector` usa uma cópia do asset do nível: mudar escala e sombra não toca no arquivo.

**Build:** os quatro `Deadlock_*_RPAsset` precisam constar nos níveis do Quality Settings. O URP só guarda as variantes de shader dos assets que encontra lá.

## Efeitos

- Folhas de fumaça (`puff`, `jet`, `boom`) têm luz de seis direções; `_a` guarda direita, cima, frente e alfa, `_b` esquerda, baixo, trás e calor. São dados lineares. Geradas por `tools/unity/fx/sim.py`.
- Pisada na neve: `Core/World/Tread.cs` emite `SnowPrint` a cada passo sobre o material `snow`; `Fx.Print` põe a marca e o `Decal.shader` (`_Print`) calcula a sola, a borda e a sombra, sem mapa. O limite é o `Marks` do nível (48 a 440).
- `marks_a/b` é a folha de marcas (`marks.py`), `muzzle` a chama de cano (`muzzle.py`), `glow` o halo (`glow.py`).
- Fumaça e fogo são Shuriken com `FxSmoke`. Faísca, traçante, clarão, caco, cápsula e marca são lotes instanciados desenhados por `Fx`.
- Pó de extintor: a nuvem é marchada em `Volumetrics.shader` com forma própria (rolos que crescem com ela, assenta e se desfia ao sumir); jato e estouro usam a folha `powder_a/b` (`Powder.mat`), refeita por `python tools/unity/art/powder.py` em uns 10 min. Toda fumaça marchada recebe a luz da sala por `DLAmbient`.
- Coluna de fumaça no horizonte (`Plumes`, `Plume.shader`): uma fita por coluna que toca uma de três folhas de 64 quadros, em laço de 8 s, com luz da direita, da esquerda e de cima. Para refazer: `smoke.py sim` no Blender e `smoke.py bake`.
- Faces de peças diferentes no mesmo plano piscam. `Planes.Apart` separa as peças em degraus de 2 mm só no desenho, e `FlickerTests` cobra isso de toda fase.
- `LevelEnv.Shade` é o ganho da luz do céu na sombra. Objeto com menos de 2,6 m não faz sombra no último nível de detalhe.
- Regra de importação nova em `RenderImporter` só vale para o que entrar depois. Mude o `Stamp` e rode **Montar recursos**: ele reimporta o que ficou com a regra velha. Normal lida como cor vira parede sem sol.
- O reflexo do céu vem de uma sonda própria do `Weather`, refeita a cada troca de clima. Sonda assada na fase tem prioridade e não muda com o clima.

## Água e neve na lente

Opção `GameSettings.LensDrops` (ligada por padrão). `LensWater.Step` (chamado por `MatchRun`) leva a quantidade: enche em 2,5 s a céu aberto, seca em 6 s debaixo de teto, mais olhando para cima; com Reduzir efeitos, metade e sem escorrer. O passe `Lens` de `Volumetrics.shader` roda depois do pós-processamento e antes do clarão, só com quantidade acima de 0,01, e descarta os pixels sem gota. O meio da tela fica quase limpo e a mira nunca é coberta. Fotos e custo: `tools/unity/game/Lens.cs`.

## Conferência

| Comando (dentro de `deadlock/`) | O que faz |
|---|---|
| `../tools/unity/u.sh script run --file ../tools/unity/fx/CheckVariants.cs --entry CheckVariants.Run --args '["Surface"]' --timeout 280` | Compila as combinações usadas em cada nível de um shader |
| `../tools/unity/u.sh script run --file ../tools/unity/fx/CheckLogic.cs --entry CheckLogic.Run` | Governador, sugestão de nível, ritmo de quadros e sorteio do clima |
| `../tools/unity/lock.sh heavy ../tools/unity/fx/shoot.sh <pasta> tiers fx boom smoke weather measure alloc governor` | Abre `Render/Dev/RenderDemo`, entra em jogo, grava as capturas e mede |

A cena é montada pelo menu **Deadlock/Render/Montar cena de demonstração**. As pastas `Render/Dev` só compilam no Editor.
