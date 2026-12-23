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
```

Sem evento na simulação, chamados à mão: `BombBeep(pos, near)` e `BombKey(pos)` (ritmo de `BombView` da web: intervalo `0,11 + 0,89 * resto/pavio`; tecla a cada 0,36 s ao armar), `PlayUi(UiSound.*)` (menus e loja), `Aim()`, `Selector()`, `PlayMusic(clip)`, `Hold(pausado)`, `StopAll()`.

- Pausa usa `AudioListener.pause`; só a interface e a música seguem.
- Audio Mixer é opcional: `SfxGroup`, `AmbienceGroup`, `UiGroup`, `MusicGroup`. Os volumes de `GameSettings` já são aplicados nas fontes; se criar o mixer, deixe os grupos em 0 dB.
- A biblioteca (`Audio/Resources/Audio/AudioLibrary.asset`) é montada pelo Editor; à mão: menu Deadlock/Audio/Montar biblioteca.
- Gerar e conferir clipes: `python -I tools/unity/audio/fetch.py`, `build.py`, `check.py` (mesma pasta).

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
