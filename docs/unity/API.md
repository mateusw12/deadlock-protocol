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

**Tabelas.** `Weapons.Get/All/List(ordem da loja)/Starting/WeightLabel`, `Enemies.Get(EnemyKind)`, `Gears`, `Grenades`, `Upgrades`, `Materials.Get(string)`, `Props.Get(string)` (é o `propInfo`), `Props.All/Explosive/Wheels`, `Credits.All`. Pares da ficha são vetores: `int[] Burst`, `float[] BurstPause/Preferred/Linger`. Campo opcional ausente é `null` (`Melee`, `Body`, `Linger`), 0 (`SpinUp`) ou `float?` (materiais). `EnemyDef.Clone()` para variar uma ficha.

**GrenadeCounts** é classe com `Frag/Smoke/Flash`, indexador por `GrenadeId` e `Clone()`; `new GrenadeCounts()` é o `noGrenades()`. **UpgradeLevels** idem, por `UpgradeId`. `StatsRules.ComputeStats(UpgradeLevels)` aceita nulo.

**Combate.**
- `IVitals { float Health {get;set;} float Armor {get;set;} }` no lugar de `Vitals`; `DamageRules.ApplyDamage(IVitals, amount, absorb = ArmorAbsorb)`, `DamageAtDistance(def, dist)`.
- `WeaponState.Update(dt)` devolve `ReloadTick { None, End, Next }`; `Trigger(held)` devolve `TriggerResult { None, Fire, Dry, Spin }`. `addReserve` é `AddReserve(fraction)`.
- `MeleeState.Update(...)` devolve `MeleeTick { Swing Start, Land }` (nulos quando não há).
- `GrenadeHand.Phase` é `HandPhase { Idle, Pin, Ready, Throw }`; `Update` devolve `HandTick { bool Pin; ThrowKind? Release; bool Done }`.
- `combat/grenades.ts` é `GrenadesRules` (`PinTime`, `ReleaseTime`, `ThrowTime`, `Launch(Thrower, how)`, `BlastDamage`, `Exposure`, `BlastOn`, `FlashStrength`, `Facing`, `StunSeconds`, `BlindSeconds`, `Blindness`, `RestMask`, `GrenadeR`...). `GrenadeSystem(IPhysicsWorld, LevelDef)`: `Throw(id, eye, p, v)`, `Update(dt)` devolve `IReadOnlyList<SimEvent>` reaproveitada, `Live`, `Clouds`, `BlocksSight`, `Sees`, `Threat(eye, harms)`.
- Estruturas de entrada por valor: `Thrower(pos, eyeY, yaw, pitch, vel)`, `Body(pos, height)`, `Blast(radius, power)`, `Bearer(pos, yaw, pitch, crouched, guard)`. `ShieldRules.ShieldHit(bearer, from, dir, max)` devolve `ShieldHit?`.
- `surfaceOf` fica em `PhysicsRules.SurfaceOf(string mat)`, junto de `core/physics.ts`.

**Partida.** `ModeConfig { Level, Skill, FriendlyFire }` é a base de `MatchConfig` e `BombConfig`. `Squads.Get(id)`; `SquadsRules.SidesOf/BodyOf`; `RosterRules.ProfileOf/Gunner`; `ArsenalRules.Shopping/Outfit/Unfit/FighterDef/Catalog/Armory`. `Refusal.None` é o "pode comprar". `Scoreboard.Winner` é `int?`. `Tally.On(SimEvent, BombMatch)`.

**Gravação.** `SaveRules`, `EconomyRules`, `SettingsStore`, `MatchConfigRules` e `BombConfigRules` recebem um `ISaveStore`. Chaves: `save`, `settings`, `match`, `bomb`. `SaveData` é tratado como imutável: cada compra devolve uma cópia em `ShopResult { Ok, Save, Reason }`.
