# Guia de quem trabalha na versão Unity

Leia inteiro antes de escrever código. O plano está em [../MIGRACAO_UNITY.md](../MIGRACAO_UNITY.md).

## Regras da casa

- **Não commitar, não trocar de branch, não usar `git stash`, `reset` ou `checkout`.** O dono do projeto commita. Outros agentes trabalham na mesma pasta ao mesmo tempo.
- **Só mexa nas pastas da sua frente.** Precisa de algo em outra? Peça no relatório final. `Contracts/` só muda com autorização do coordenador.
- **A versão web foi removida; o último commit com ela é `59890a5`.** Para consultar: `git show 59890a5:src/<arquivo>`. `tools/blender` faz armas, granadas, escudo, árvores e veículos, e as fontes ficam em `tools/models`. Script novo de arte vai em `tools/unity/`.
- Comentários em português, curtos, só para o que o código não diz. Nomes de código em inglês. Sem emoji.
- Não invente resultado. Se não rodou, diga que não rodou.

## Máquina: 16 GB de RAM, disco quase cheio, um Editor só

- Todo trabalho pesado passa pela trava. `tools/unity/lock.sh heavy <comando>` para Blender; `tools/unity/u.sh <comando do pipeline>` para o Editor (já usa a trava); `tools/unity/check.sh` para compilar e testar sem Editor.
- **Nunca** abra outro Editor, nem feche ou mate o que está aberto. Segure a trava pelo menor tempo: um script por vez, sem dormir com ela na mão.
- Erro de compilação em qualquer pasta trava todos no Editor. Antes de recompilar no Editor, passe em `check.sh <Pasta>`.
- **Disco e memória são limitados (37 GB e 6,5 GB livres em 24/12/2026).** Confira o disco antes e depois de trabalho pesado, pare e relate se cair abaixo de 4 GB, baixe no máximo 300 MB por frente e não gere build do jogo sem combinar com o coordenador.
- Comando lento: divida em partes de cerca de um minuto; rode a suíte inteira só no fim. Não encerre programa que você não iniciou e não apague o que não criou.
- Downloads somados de todos: até 4 GB. Guarde brutos em `tools/_cache/` (fora do git) e apague o que baixou quando não precisar mais.
- Extraia pacotes baixados em pasta própria e vazia; não execute nada que veio dentro. Python sobre esses arquivos com `-I`.
- Requisições para fora: User-Agent genérico (`fps-asset-fetch/1.0`), sem nome, e-mail ou dado do dono.

## Licença

Só entra conteúdo **CC0** ou próprio. CC-BY apenas sem alternativa, com crédito. Nada de licença "não comercial", "editorial", de fã, extraído de outro jogo, nem marca real de arma. Registre tudo em `docs/unity/CREDITOS.md` (uma linha: item, autor, link, licença), na seção da sua frente.

## Estrutura de `deadlock/Assets/Deadlock`

| Pasta | Assembly | Conteúdo |
|---|---|---|
| `Contracts` | Deadlock.Contracts | Tipos compartilhados: ids, eventos, fase, física, configurações. Namespace `Deadlock.Core` |
| `Characters` | Deadlock.Characters | Soldados, esqueleto e animação |
| `Core` | Deadlock.Core | Regras e simulação, **sem UnityEngine**. |
| `Tests~/Core` | testes NUnit das regras | |
| `Art` | Deadlock.Art | Modelos, texturas, materiais e `ArtLibrary` |
| `Render` | Deadlock.Render | Qualidade gráfica, shaders, efeitos visuais |
| `Audio` | Deadlock.Audio | Sons e mixagem |
| `UI` | Deadlock.UI | UI Toolkit: menus, HUD, compra |
| `Editor` | Deadlock.Editor | Importadores e montadores. Um subdiretório por frente |
| `Game` | (integração) | Liga a simulação ao que se vê. Coordenador |

## Coordenadas

O Core usa o sistema da web: metros, Y para cima, mão direita, yaw 0 olha para **-Z**, frente = (-sen yaw, 0, -cos yaw). Unity é mão esquerda. Conversão única, igual à do glTFast: **posição (x, y, z) vira (-x, y, z)**; rotação (x, y, z, w) vira (x, -y, -z, w); uma rotação `ry` vira `-ry`. Só `Game` e os montadores de fase convertem. `Render`, `Audio` e `UI` recebem tudo já em coordenadas do Unity.

## Como portar TypeScript para o Core

As frentes portam arquivos que dependem uns dos outros **ao mesmo tempo**. Funciona porque a tradução é mecânica: você sabe o nome do que o outro vai escrever.

1. `src/<pasta>/<arquivo>.ts` vira `Core/<Pasta>/<Arquivo>.cs`, com a pasta e o arquivo em PascalCase. Namespace único: `Deadlock.Core`.
2. Classe exportada mantém o nome. Membro público vira PascalCase: `player.kickPitch` é `player.KickPitch`; campo mutável por fora é campo ou propriedade com `set`.
3. Função e constante de módulo vão para `public static class <Arquivo>Rules` (`damage.ts` é `DamageRules.ApplyDamage`, `DamageRules.ArmorAbsorb`; `bomb/rules.ts` é `BombRules`, `bomb/config.ts` é `BombConfigRules`, `match/config.ts` é `MatchConfigRules`, `levels/index.ts` é `Levels`, `bomb/arenas.ts` é `ArenaRules`).
4. Tabela exportada (`WEAPONS`, `ENEMIES`, `GEAR`, `GRENADES`, `UPGRADES`, `MATERIALS`) vira classe estática no plural (`Weapons`, `Enemies`, `Gears`, `Grenades`, `Upgrades`, `Materials`) com `Get(id)` e `All`, na ordem do original. Definição é `WeaponDef`, `EnemyDef`, `GearDef`, `GrenadeDef`, `UpgradeDef`, `MaterialDef`.
5. União de textos já é enum em `Contracts/Ids.cs`. `X | null` de id é `None`. Objeto opcional é `null`. `MaterialId` e `PropId` são `string`.
6. `P3` é `struct Vec3`, **por valor**. No original vários objetos dividem a mesma referência (`me.pos = player.pos`): exponha por propriedade que lê do dono, nunca guarde cópia que envelhece.
7. `number` é `float`; contador e índice é `int`. `Rng.Next()` é `double` e tem a mesma sequência da web: **mantenha a ordem e a quantidade de sorteios**.
8. Evento: `emit({ type: 'dry' })` é `emit(new DryFire())`, com `Action<SimEvent>`. Mapa completo em `Contracts/Events.cs`.
9. Tipo que implementa `TargetView` implementa `ITargetView`. Física só por `IPhysicsWorld`; máscara é o conjunto de grupos (`G.Sight`), sem os bits de membro do Rapier.
10. C# 9, netstandard2.1. Nada de `UnityEngine`, `System.IO` ou relógio real no Core; gravação é por `ISaveStore { string Read(string key); void Write(string key, string json); }` (frente Regras). JSON: leitor e escritor próprios e pequenos em `Core/Persistence/Json.cs`.
11. Sem alocação por passo onde der para evitar: nada de LINQ em caminho quente.
12. Porte o teste junto (`tests/x.test.ts` vira `Tests~/Core/XTests.cs`), com os **mesmos valores esperados**. Teste que falha por diferença de motor físico: explique e ajuste a tolerância, nunca o sentido.

Enquanto a classe do outro não existe, seu código não compila; escreva mesmo assim pela regra acima e confira quando ela chegar. Para testar antes, crie o seu próprio `.csproj` temporário no scratchpad com os arquivos que já fecham. Se a sua API pública precisar fugir da regra, anote em `docs/unity/API.md`.

## Meta de desempenho

| Nível | Placa | VRAM do jogo inteiro | Alvo em 1080p |
|---|---|---|---|
| Baixo | 1 GB (mínimo) | até 0,85 GB | 30 FPS ou mais |
| Médio | 2 GB (recomendado) | até 1,7 GB | 60 FPS |
| Alto | 3 a 4 GB | até 2,6 GB | 60 FPS ou mais |
| Ultra | 6 GB ou mais | até 4 GB | 60 FPS ou mais |

Isso inclui os alvos de render. Textura sempre comprimida (BC7 cor e normal BC5; BC1/BC4 onde servir), com mipmaps e streaming de mipmaps ligado. Tamanho máximo: cenário 2K, objeto grande 2K, objeto pequeno 1K, arma em primeira pessoa 2K, personagem 2K. Um material por objeto sempre que possível. Todo modelo com mais de 500 triângulos tem LODs.

A máquina de teste tem duas placas: Radeon integrada (serve de piso) e RTX 4050 de 6 GB.

## Relatório final de cada frente

Curto: o que ficou pronto, como foi conferido (comando e resultado), o que ficou faltando, API pública que a integração vai usar, e pedidos a outras frentes.
