# Desvios de nome na API do Core

Só o que foge das regras de [AGENTES.md](AGENTES.md).

## IA e partidas (frente 2)

- `AIContext` e `MatchWorld` são classes com campos e delegates (`Enemies/AIContext.cs`, `Match/MatchWorld.cs`). `BombWorld` não existe: `Bench`, `Equip` e `Explode` ficam em `MatchWorld`.
- `ISafeTarget : ITargetView` tem `Safe` com `set`; o `Me` da Simulation e o `Enemy` implementam.
- `NavGrid(phys, level)`: `CELL` é `NavRules.Cell`; `open` é `Open`. `FindPath` e `Search` devolvem `List` vazia sem rota; há versões que escrevem em uma lista sua, sem alocar. `avoid` é `Func<int, bool>`.
- `new Enemy(id, spawn, phys, nav, level, rng, team = 1, def = null)`; `body3` é `BodyHeight` (com `Pos`); `Gear` é struct e `default` é mãos com a arma; `Def.Weapon` e `Held` são `WeaponId`.
- `Enemy.Frozen` e `Enemy.Sync()` existem para testes e cenas montadas; `Enemy.Flanking` e `TeamMatch.Wings(team)` só expõem estado.
- `BombMatch.Bomb` é struct com `State` (`BombState`), `By`, `Site`, `At`; `Action` é `BombAction?` com `Kind` (`ActKind`); `BombPlay.Chance` é `ActKind`. O relógio é `double` por dentro.

## Frente 1 (Regras)

Nomes públicos dos arquivos de `data`, `combat`, `persistence`, `match` (config, roster, squads, Scoreboard, FreeShop) e `match/bomb` (rules, config, Wallet, Tally, arsenal). Time é `int` (0 ou 1).

**Texto e enum.** `Names.Of(id)` dá o id da web ("carbine"); `Names.TryParse<T>(texto, out T)` volta. Item comprado (arma, colete, granada, "kit") continua `string`: `Purchase { string Id; int Price }`, `items` é `IReadOnlyList<string>`. Por isso `Player.Gain(string id, Action<SimEvent> emit)`.

**Tabelas.** `Weapons.Get/All/List(ordem da loja)/Starting/WeightLabel`, `Enemies.Get(EnemyKind)`, `Gears`, `Grenades`, `Materials.Get(string)`, `Props.Get(string)` (é o `propInfo`), `Props.All/Explosive/Wheels`, `Credits.All`. Pares da ficha são vetores: `int[] Burst`, `float[] BurstPause/Preferred/Linger`. Campo opcional ausente é `null` (`Melee`, `Body`, `Linger`), 0 (`SpinUp`) ou `float?` (materiais). `EnemyDef.Clone()` para variar uma ficha.

**GrenadeCounts** é classe com `Frag/Smoke/Flash`, indexador por `GrenadeId` e `Clone()`; `new GrenadeCounts()` é o `noGrenades()`. `StatsRules.ComputeStats()` dá os atributos de base.

**Combate.**
- `IVitals { float Health {get;set;} float Armor {get;set;} }` no lugar de `Vitals`; `DamageRules.ApplyDamage(IVitals, amount, absorb = ArmorAbsorb)`, `DamageAtDistance(def, dist)`.
- `WeaponState.Update(dt)` devolve `ReloadTick { None, End, Next }`; `Trigger(held)` devolve `TriggerResult { None, Fire, Dry, Spin }`. `addReserve` é `AddReserve(fraction)`.
- `MeleeState.Update(...)` devolve `MeleeTick { Swing Start, Land }` (nulos quando não há).
- `GrenadeHand.Phase` é `HandPhase { Idle, Pin, Ready, Throw }`; `Update` devolve `HandTick { bool Pin; ThrowKind? Release; bool Done }`.
- `combat/grenades.ts` é `GrenadesRules` (`PinTime`, `ReleaseTime`, `ThrowTime`, `Launch(Thrower, how)`, `BlastDamage`, `Exposure`, `BlastOn`, `FlashStrength`, `Facing`, `StunSeconds`, `BlindSeconds`, `Blindness`, `RestMask`, `GrenadeR`...). `GrenadeSystem(IPhysicsWorld, LevelDef)`: `Throw(id, eye, p, v)`, `Update(dt)` devolve `IReadOnlyList<SimEvent>` reaproveitada, `Live`, `Clouds`, `BlocksSight`, `Sees`, `Threat(eye, harms)`.
- Estruturas de entrada por valor: `Thrower(pos, eyeY, yaw, pitch, vel)`, `Body(pos, height)`, `Blast(radius, power)`, `Bearer(pos, yaw, pitch, crouched, guard)`. `ShieldRules.ShieldHit(bearer, from, dir, max)` devolve `ShieldHit?`.
- `surfaceOf` fica em `PhysicsRules.SurfaceOf(string mat)`, junto de `core/physics.ts`.

**Partida.** `ModeConfig { Level, Skill, FriendlyFire, PerTeam, Rivals }` é a base de todo modo (opções abaixo). `Squads.Get(id)`; `SquadsRules.SidesOf/BodyOf`; `RosterRules.ProfileOf/Gunner`; `ArsenalRules.Shopping/Outfit/Unfit/FighterDef/Catalog/Armory`. `Refusal.None` é o "pode comprar". `Scoreboard.Winner` é `int?`. `Tally.On(SimEvent, BombMatch)`.

**Gravação.** `SettingsStore`, `MatchConfigRules` e `BombConfigRules` recebem um `ISaveStore`. Chaves: `settings`, `match`, `bomb`, `elimination`, `ffa`.

**Sem campanha.** Não existem objetivos, terminais, portões, ondas, créditos, melhorias nem progresso. `SimStatus` é `Running` ou `Over`. `Simulation` sem modo é um cenário solto (testes): inimigos entram por `AddEnemy(EnemySpawn)`.

**Opções de partida** (0 = sem limite; valor fora da lista volta ao padrão):

| Onde | Campo | Opções (padrão em negrito) |
|---|---|---|
| `ModeConfig` | `PerTeam` | 1 a 8 (**5**), time 0, contando o jogador |
| `ModeConfig` | `Rivals` | 1 a 8; **0** = igual a `PerTeam`. Ler com `SizeOf(team)` |
| `MatchConfig` | `Minutes` | 3, **5**, 10, 15, 0 (`MatchConfigRules.Minutes`) |
| `MatchConfig` | `KillLimit` | **0**, 25, 50, 75, 100 (`KillLimits`); com `Minutes` 0 e `KillLimit` 0 volta 5 min |
| `RoundConfig` | `WinRounds` | 4, **7**, 10, 13; troca de lado após `WinRounds - 1` rodadas |
| `RoundConfig` | `RoundTime` | 75, **105**, 150 s |
| `RoundConfig` | `StartMoney` | **800**, 2400, 9000 |

`BombConfig` e `EliminationConfig : RoundConfig` (que também tem `Side` e `Watch`); listas em `RoundConfigRules`; `EliminationConfigRules.Parse/Load/Store/Write`. `Scoreboard.Timed` falso: não há relógio para mostrar. `BombMatch.Options/TeamSize(team)/SeatOf(id)`; `Tally(mine, rivals)`. Modo novo: derivar de `ModeConfig` e entrar no `switch` do construtor da `Simulation`.

**Eliminação** roda em `sim.Bomb` (`BombPlay.Config` é `RoundConfig`), em qualquer cenário. `Bomb.Rules.HasBomb` falso: `Bomb.Arena` é nulo, `Sites` não vale, `BombRound.Carrier` é -1, a loja não oferece o kit. Rodada: vence quem elimina o outro time; no fim do tempo, quem tem mais vivos; igual (ou queda dupla) é empate, `BombRoundEnd.Winner` -1, ninguém pontua e os dois times recebem `LossPrize`. A partida tem no máximo `MaxRounds` (2 × vitórias − 1) rodadas; acabando, leva quem tem mais, e igual dá `BombMatchEnd.Winner` -1.

**Bots na loja da Partida Livre** (Equipes, Conquista e Cada um por si): começam com `RosterRules.Starter` e `BombRules.StartMoney`; `RosterRules.Shopping(wish, money, items)` diz o que compram ao voltar a campo, e `TeamMatch.MoneyOf(member)` quanto têm. A arma do bot, e com ela `Def.Kind`, pode mudar de uma vida para outra. Granadas continuam vindo da dificuldade.

**Cada um por si** é `FreeForAllConfig : MatchConfig` em `sim.Match`: `Players` 2 a 16 (**8**), `Minutes` 5, **10**, 15, 0, `KillLimit` 10, 20, **30**, 50, 0 (um dos dois obrigatório); `FreeForAllConfigRules`. Fogo amigo sempre ligado. Cada participante tem `Team` igual ao número dele (jogador 0): `Board.Score` tem uma posição por participante, `Board.Winner`/`MatchOver.Winner` é o participante (nulo no empate), `Board.Ranking()` ordena todos, `Board.Solo` é verdadeiro. Cor e roupa: `Board.SideOf(member)`, nunca `Sides[team]`.

## Som (Deadlock.Audio)

Integração em `Game`:

```csharp
var audio = AudioDirector.Create(transform);
audio.SetListener(camera.transform);          // o AudioListener fica na câmera
audio.OcclusionMask = camadasDoCenario;       // parede que abafa e faz teto
audio.EnemyWeapon = id => armaDoInimigo(id);  // sem isto, todos soam como carabina
audio.TeamMatch = sim.Teams;                  // cair não toca derrota
audio.Apply(settings);                        // de novo a cada mudança de volume
audio.StartLevel(level.Env, posicoesDosPortoes);
audio.On(simEvent);                           // todo SimEvent, já em coordenadas do Unity
audio.SetCondition(vida01, daze.muffle);      // por quadro
audio.OpenSky = Weather.Exposed;              // pingos e respingos só a céu aberto
audio.SetWeather(chuva, alcance, molhado, neve); // por quadro
```

Sem evento na simulação, chamados à mão: `BombBeep(pos, near)` e `BombKey(pos)` (ritmo de `BombView` da web: intervalo `0,11 + 0,89 * resto/pavio`; tecla a cada 0,36 s ao armar), `PlayUi(UiSound.*)` (menus e loja), `Aim()`, `Selector()`, `PlayMusic(clip)`, `Hold(pausado)`, `StopAll()`.

- Tempo (`AudioDirector.Weather.cs`): chuva a céu aberto e no telhado tocam juntas, misturadas pelos raios de teto (dentro, a de fora fica baixa e abafada); pingos soltos (`Ambience/drip`) continuam enquanto o chão está molhado; `Footsteps/splash_*` por cima do passo; vento baixo na neve. Respingo e pingo só usam voz livre. Clipes: `python -I tools/unity/audio/build2.py --out <Audio/Clips> weather`.
- Pausa usa `AudioListener.pause`; só a interface e a música seguem.
- Audio Mixer é opcional: `SfxGroup`, `AmbienceGroup`, `UiGroup`, `MusicGroup`. Os volumes de `GameSettings` já são aplicados nas fontes; se criar o mixer, deixe os grupos em 0 dB.
- A biblioteca (`Audio/Resources/Audio/AudioLibrary.asset`) é montada pelo Editor; à mão: menu Deadlock/Audio/Montar biblioteca.
- Gerar e conferir clipes: `python -I tools/unity/audio/fetch.py`, `build.py`, `check.py` (mesma pasta).

## Render (Deadlock.Render)

Tudo em coordenadas do Unity. Monta-se uma vez por jogo; o clima começa a cada fase.

```csharp
var gfx = GraphicsDirector.Create(raiz); var fx = Fx.Create(raiz); var sky = Weather.Create(raiz);
if (!haSaveDeOpcoes) settings.Quality = GraphicsDirector.Suggest();   // primeira abertura
gfx.Attach(camera); gfx.Attach(cameraDaArma); gfx.Apply(settings);     // Apply de novo a cada opção mudada
fx.SetView(camera); sky.SetView(camera); fx.World = camadasDoCenario;

// Fase nova
fx.Clear(); gfx.Exposure = ev; gfx.Restart();
sky.Begin(new Air { Sun = sol, SunColor, SunIntensity, Sky = hdri, Up, Side, Down, Fog, FogNear, FogFar, Dust, SkyExposure, SkyRotation }, Weather.Pick(semente, climasDaFase), semente);
sky.BuildShelter(limitesDaFase, camadasDoCenario);                     // depois de montar a física
fx.WarmUp();

// Por quadro
camera.transform.localRotation *= Quaternion.Euler(fx.Shake);
gfx.Grade(golpe, vidaBaixa, atordoado, turvo);                         // 0 a 1
ScreenBlind.Set(cegueira, settings.ReduceEffects);
Volumetrics.SetSmoke(id, piso, raio, densidade, idade, celula, grade); // cada nuvem viva; RemoveSmoke(id) ao sumir
```

| Evento da simulação | Chamada |
|---|---|
| `PlayerShot`, `EnemyShot` | `fx.Muzzle(boca, dir, arma)`, `fx.Tracer(boca, fim)`, `fx.Shell(janela, direita, arma)` |
| `Impact` | `fx.Impact(p, n, superficie, sentidoDaBala, blade, mark)`; `mark` falso em porta, vidro e objeto solto |
| `EnemyHit`, `PlayerHit` | `fx.Body(p, dir, dealt, head, killed, armored)`; corpo parado: `fx.Pool(tronco)` |
| `GrenadeBurst` | frag e barril `fx.Explosion(p, n)`; clarão `fx.Flash(p)`; fumaça `fx.SmokePop(p)` |
| `Flashed` | `ScreenBlind.Flash()` no estouro, depois `ScreenBlind.Set` por quadro |
| `BombExploded` | `fx.Bomb(p)` |
| `GlassBreak` | `fx.GlassBreak(centro, direita * largura, cima * altura, dir)` |
| `LampHit`, `TyreBurst`, `Footstep` | `fx.Spark(p)`, `fx.Blow(p, dir, forca)`, `fx.Step(p, superficie, loud)` |

- `Apply` só refaz o que mudou e não reinicia nada. No Editor não mexe na janela. Ao destruir o `GraphicsDirector`, o motor volta ao que era.
- `FpsLimit` vale nos dois modos. Com 0, `PerfMode.Quality` trava em 60 e `Performance` fica livre. Com VSync, divide a taxa do monitor quando ela é múltipla do teto (120 e 240 Hz); em 144 Hz o teto passa a 72, metade exata. Nas outras taxas a sincronia sai e fica só o limite.
- `Governor` persegue 60, o `FpsLimit`, ou a taxa do monitor (60 a 120) sem limite. Baixa a resolução até 0,6; depois corta SSAO, bloom e distância de sombra, nessa ordem.
- `sky.Set(clima, segundos)` muda durante a partida; `sky.Rain`, `sky.Wind` e o evento `sky.Thunder(ponto, atraso)` servem ao som. `Weather.Exposed(p)` diz se chove no ponto.
- `Air.Dust` é o sol na poeira: 0,0012 já dá feixe; 0,01 vira nevoeiro.
- Área interna é o que tem teto em `BuildShelter`. Refaça se um telhado mudar.
- O limite de marcas é por nível; a mais antiga fora da visão some primeiro.
- Os valores de cada nível ficam em `TierDef`. Mudou algo lá: menu Deadlock/Render/Montar recursos.

## Personagens (Deadlock.Characters)

```csharp
var rig = CharacterRig.Create(SquadId.Police, EnemyKind.Scout, pai);   // Resources/Characters/police_scout
rig.Ground = camadasDoPiso;                  // pé acompanha degrau e rampa; zero desliga
rig.Equip(WeaponId.Carbine);                 // modelo vem de ArtLibrary.WeaponWorld
rig.transform.position = pesNoUnity;         // por quadro
rig.Drive(new MoveState { Velocity = v, Yaw = yaw, Pitch = pitch, Crouched = c, Grounded = g, Aiming = a, Guard = escudo, Daze = d, Working = w });
rig.Fire(); rig.Reload(seg); rig.Swing(MeleeKind.Stab, seg); rig.Throw(ThrowKind.Long, seg, soltaEm);
rig.Hit(sentidoDaBala, forca, cabeca); rig.Die(sentido, cabeca, explosao); rig.Revive();
```

- Tudo em coordenadas do Unity; `Yaw` e `Pitch` em graus, `Pitch` positivo olha para baixo, como no Unity. Quem converte do Core é `Game`.
- Não há Animator: `SoldierPose` calcula a pose a partir de `clips.bytes` e `CharacterRig` escreve os ossos em `LateUpdate`. O passo segue a velocidade recebida, então o pé não desliza; não mova por animação.
- Eventos: `Footstep(pe, ponto, forca)` para som e poeira; `GrenadeReleased(ponto)` quando a granada sai da mão.
- `Weapon`, `Muzzle`, `Head`, `Shield`, `Dead` para clarão, mira e acerto. Modelo de arma com filhos `muzzle` e `mag`: a boca e o carregador são usados sozinhos.
- `Rate` limita atualizações por segundo de quem está longe (0 = todo quadro; com `Rate` maior que zero o pé não procura o chão).
- Modelos: `Characters/Models/<time>_<funcao>.fbx`; prefab e material saem do menu Deadlock/Personagens/Montar prefabs. Regenerar: `tools/unity/characters` (`soldier.py`, depois `export.py`; poses em `anims.py` e `grips.py`; conferência em `sim/`).

## Interface (Deadlock.UI)

`UiRoot.Create(host)`; o jogo implementa `IUiHost` (`UI/Dev/DemoHost.cs` é o exemplo completo). A UI só vê `Contracts`: tudo o que é regra chega pelos modelos de `UI/Model`.

- `Setup`: cenários (`LevelVm`, `Bomb` diz se aceita o modo) e um `ModeVm` por modo, com as listas copiadas das regras (`MatchConfigRules`, `RoundConfigRules`, `FreeForAllConfigRules`). Lista nula: o modo não tem a opção. Conquista vai com `Available = false`.
- `LastMatch` e `LastOf(mode)` devolvem `MatchSetup` (chaves `match`, `bomb`, `elimination`, `ffa`). `StartMatch(MatchSetup)` serve a todos os modos: `PerTeam`, `Rivals`, `Players`, `Minutes`, `KillLimit`, `WinRounds`, `RoundTime`, `StartMoney`, `Skill`, `FriendlyFire`, `Squad` (Equipes), `Side` (rodadas).
- `Items`: id da web e nome de armas, granadas e proteções (HUD e compra).
- `Arsenal`: uma `GunVm` por arma que aceita acessório, com `PartVm` (nome e nota em português; o inglês está em `TextsContent`, chaves `part.<id>.name` e `.note`) e os efeitos já escritos. `BuyPart` compra para todas as armas; `FitPart` põe ou tira de uma. `Setups.Begin(..., kits)` leva a escolha para a partida.
- Telas: `ShowSetup(mode?)`, `ShowLoading`, `ShowPause`, `ShowEnd(MatchEndVm)` (Equipes e Cada um por si), `ShowEnd(RoundsEndVm)` (Bomba e Eliminação).
- `HudState`: `Mode`, `Timed` (`Scoreboard.Timed`; falso esconde o relógio), `KillLimit`. No Cada um por si, `Ours`/`Theirs` são os meus abates e os do melhor dos outros, com `Place`, `People`, `LeaderName`, `LeaderSquad`; `Squad` é `Board.SideOf(eu)`; `MapBlip.Squad` e `KillNote.BySquad/VictimSquad` vêm de `Board.SideOf(m)`.
- `ScoresVm.Mode`; no Cada um por si, `OursRows` é `Board.Ranking()` com `ScoreRow.Squad`.
- Empate (`Winner` -1 ou nulo): `RoundEndVm.Draw`, `RoundMark.Draw`, `MatchEndVm.Outcome = 0`, `RoundsEndVm.Outcome = 0`.
- `BuyVm.Bomb` falso fora da Bomba; na Eliminação não mande a oferta "kit". `Mates` nulo fora dos modos por rodadas.

## Arte (Deadlock.Art)

- Tudo por `ArtLibrary`: `Prop`, `Weapon`, `WeaponWorld`, `Item` (`bomb` com o filho `led`, `kit`, `arms`, `grenades/frag|smoke|flash`, `gear/shield`, `attachments/<id>`), `Surface`.
- `Surface(id)` usa UV0 em metros. A tinta do `Solid` multiplica `_BaseColor` (em linear); quem monta a fase cria a variante. `glass` é `Deadlock/Glass`.
- Objetos sem colisor. `Weapon` e `arms` sem LOD; `WeaponWorld`, granadas e escudo com LOD.
- Gerar de novo: `python tools/unity/art/weapons.py`, `attachments.py`, `rail.py` (Blender), `arena.py <ids>`; no Editor, `u.sh script run --file ../tools/unity/art/Art.cs --entry Art.Run --args '["textures",0,40]'` e depois os passos `surfaces`, `props`, `built`, `weapons`. Conferência: `ArtCheck.cs`; fotos: `ArtShots.cs` e `sheets.py`.

### Modelos que substituem caixas do Galpão 12

Posições em coordenadas do Core (converter como qualquer `PropInstance`), `ry` 0, escala 1. Os sólidos correspondentes devem continuar colidindo e deixar de ser desenhados.

| Sólidos do mapa | Id em `Prop` | x, y, z |
|---|---|---|
| `Freight` L3 sul (oficina) | `wagon_hopper_080_9c4a2f` | -47, 0, 40.2 |
| `Freight` linha 1 | `wagon_box_100_9c4a2f` | -26, 0, 15.8 |
| `Freight` linha 1 | `wagon_box_130_7d7f55` | -26, 0, -2.6 |
| `Freight` linha 1 | `wagon_tank_096_b9bdb6` | -26, 0, -14.4 |
| `Freight` linha 2 | `wagon_box_120_4c6b4a` | -40, 0, 17.5 |
| `Freight` linha 2 | `wagon_hopper_090_b58a3a` | -40, 0, 5 |
| `Freight` linha 2 | `wagon_box_110_35586b` | -40, 0, -9.4 |
| `Freight` linha 2 | `wagon_tank_090_8f9a8c` | -40, 0, -24 |
| `Freight` linha 3 | `wagon_flat_100_ffffff` | -47, 0, 13.5 |
| `Freight` linha 3 | `wagon_hopper_120_9c4a2f` | -47, 0, -7.5 |
| `Freight` anel oeste | `wagon_box_090_9c4a2f` | -60, 0, 38.4 |
| `Freight` norte | `wagon_flat_090_ffffff` | -40, 0, -39.4 |
| `Track` z 28.5 a 45 | `rail_track_165` | -47, 0, 36.75 |
| `Track` z -29.6 a 27.5 | `rail_track_571` | -26, 0, -1.05 |
| `Track` z -29.6 a 27.5 | `rail_track_571` | -40, 0, -1.05 |
| `Track` z -29.6 a 28.5 | `rail_track_581` | -47, 0, -0.55 |
| `Track` z 28.6 a 45.8 | `rail_track_172` | -60, 0, 37.2 |
| `Track` z -47 a -30.4 | `rail_track_166` | -47, 0, -38.7 |
| `Track` z -47 a -30.4 | `rail_track_166` | -40, 0, -38.7 |
| `Gantry(-38.3, -27.7, -1.5, 7.2)` | `gantry` | -33, 0, -1.5 |
| `WaterTower(50.6, 23.4, 9.5)` | `water_tower` | 50.6, 0, 23.4 |
| Cabine: base, laje, sala e telhado (não inclui mesa, lâmpada nem o vidro) | `signal_cabin` | -36.2, 0, -18.8 |
