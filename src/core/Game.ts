import { MathUtils, Vector3, type Object3D, type PerspectiveCamera, type Texture } from 'three';
import { AssetManager } from '../assets/AssetManager';
import { AudioEngine } from '../audio/AudioEngine';
import { Blood, makeBloodTexture } from '../combat/Blood';
import { Effects, makeFxTextures, type FxTextures } from '../combat/Effects';
import { GrenadeEffects } from '../combat/GrenadeEffects';
import { ENEMIES, type EnemyKind } from '../data/enemies';
import { GRENADE_LIST, type GrenadeId } from '../data/grenades';
import { computeStats } from '../data/stats';
import type { WeaponId } from '../data/weapons';
import { ENEMY_WEAPON, EnemyView } from '../enemies/EnemyView';
import { PLAYER_ID, type Enemy } from '../enemies/Enemy';
import { getLevel } from '../levels';
import { LevelView } from '../levels/LevelView';
import type { LevelDef } from '../levels/types';
import { ARMORY, outfit } from '../match/bomb/arsenal';
import { SQUAD_OF, type BombEvent } from '../match/bomb/BombMatch';
import { bombLevel, type BombConfig } from '../match/bomb/config';
import { freeLevel, type MatchConfig } from '../match/config';
import { gunner, profileOf } from '../match/roster';
import { SQUAD_IDS, sidesOf, SQUADS } from '../match/squads';
import { RESPAWN } from '../match/TeamMatch';
import type { LevelOutcome } from '../persistence/economy';
import type { Replica } from '../net/Replica';
import type { SaveData } from '../persistence/save';
import { CameraMotion, STILL } from '../player/CameraMotion';
import { Daze } from '../player/Daze';
import { ViewModel } from '../player/ViewModel';
import { BombView } from '../world/BombView';
import { FlashOverlay } from '../ui/FlashOverlay';
import { Hud } from '../ui/Hud';
import { FixtureView } from '../world/FixtureView';
import type { SimEvent } from './events';
import { Input } from './Input';
import { initPhysics, newHit, SIGHT_MASK, type SurfaceKind } from './physics';
import { GameRenderer } from './Renderer';
import { QUALITY, type Settings } from './settings';
import { FIXED_DT, Simulation } from './Simulation';

export type Phase = 'idle' | 'loading' | 'ready' | 'playing' | 'paused' | 'ending' | 'over';

/** O que o jogo avisa para a interface. */
export interface GameHooks {
  paused(): void;
  progress(ratio: number, what: string): void;
  won(outcome: LevelOutcome, sim: Simulation): void;
  lost(sim: Simulation): void;
  /** Fim de uma partida livre. */
  over(sim: Simulation): void;
  contextLost(): void;
}

interface Run {
  level: LevelDef;
  sim: Simulation;
  /** A mesma `sim` quando a partida é em rede: ela não para na pausa. */
  net: Replica | null;
  view: LevelView;
  vm: ViewModel;
  fx: Effects;
  gfx: GrenadeEffects;
  blood: Blood;
  scenery: FixtureView;
  flash: FlashOverlay;
  hud: Hud;
  /** Só no modo com bomba. */
  charge: BombView | null;
  enemies: Map<number, EnemyView>;
}

const STEP: Record<SurfaceKind, 'stepHard' | 'stepMetal' | 'stepWood' | 'stepDirt'> = { concrete: 'stepHard', glass: 'stepHard', metal: 'stepMetal', wood: 'stepWood', dirt: 'stepDirt' };
const IMPACT: Record<SurfaceKind, 'impactHard' | 'impactMetal' | 'impactWood'> = { concrete: 'impactHard', glass: 'impactHard', dirt: 'impactHard', metal: 'impactMetal', wood: 'impactWood' };
const PICKED = { ammo: 'Munição', health: 'Kit médico', armor: 'Proteção' } as const;
const MAX_STEPS = 5;
/** Por segundo: o recuo chega à câmera em uns 50 ms, antes do tiro seguinte mesmo na arma mais rápida. */
const KICK_RISE = 45;
const v = new Vector3();
const w = new Vector3();
const fwd = new Vector3();
const right = new Vector3();
const ray = newHit();
/** Câmera de quem assiste: atrás, acima do ombro do aliado. */
const CHASE = { back: 2.7, side: 0.5, up: 1.62, wall: 0.25 };

/** Dono do laço principal: liga simulação, render, áudio e HUD de uma partida. */
export class Game {
  readonly renderer: GameRenderer;
  readonly assets = new AssetManager();
  readonly audio: AudioEngine;
  readonly input: Input;
  phase: Phase = 'idle';
  run: Run | null = null;
  /** Desenha outra coisa no lugar da partida (loja). */
  stage: ((dt: number) => void) | null = null;
  /** Câmera solta, usada para capturar imagens. */
  freeCam: { p: [number, number, number]; yaw: number; pitch: number; fov?: number } | null = null;
  private fxTex: (FxTextures & { blood: Texture }) | null = null;
  private loadId = 0;
  private lastLevel = -1;
  private lastT = 0;
  private acc = 0;
  private clock = 0;
  private hurt = 0;
  private readonly daze = new Daze();
  private readonly motion = new CameraMotion();
  private endIn = 0;
  /** Adaptação do olho: multiplica a exposição conforme a luz em volta. */
  private adapt = 1;
  private readonly amb = Array.from({ length: 6 }, () => new Vector3());
  private readonly eye0 = new Vector3();
  private readonly eye1 = new Vector3();
  private kick0 = { p: 0, y: 0 };
  /** Mira e escudo no passo anterior. */
  private aim0 = 0;
  private guard0 = 0;
  /** Graus somados ao campo de visão além do zoom: corrida e sobra de uma mira cortada pela troca de arma. */
  private fovEase = 0;
  private aimCut = false;
  /** Recuo mostrado: persegue o da simulação para subir em vez de saltar. */
  private readonly kick = { p: 0, y: 0 };
  /** Aliado assistido e o ponto que a câmera acompanha. */
  private chased = -1;
  private readonly chase = new Vector3();

  constructor(readonly canvas: HTMLCanvasElement, private readonly layer: HTMLElement, private settings: Settings, private readonly hooks: GameHooks, fakeLock: boolean) {
    this.renderer = new GameRenderer(canvas);
    this.audio = new AudioEngine(settings);
    this.input = new Input(canvas, settings, fakeLock);
    this.input.onPause = () => this.pause();
    window.addEventListener('resize', () => { this.renderer.resize(); if (this.run && this.phase !== 'playing' && !this.stage) this.renderer.render(0); });
    canvas.addEventListener('webglcontextlost', (e) => {
      e.preventDefault();
      this.input.enable(false);
      this.audio.stopAll();
      this.phase = 'idle';
      this.stage = null;
      this.hooks.contextLost();
    });
    window.addEventListener('beforeunload', (e) => { if (this.phase === 'playing') e.preventDefault(); });
    requestAnimationFrame(this.frame);
  }

  apply(s: Settings): void {
    this.settings = s;
    this.renderer.apply(s);
    this.assets.anisotropy = QUALITY[s.quality].anisotropy;
    this.audio.apply(s);
    this.input.apply(s);
    const r = this.run;
    if (!r) return;
    r.hud.options({ minimap: s.minimap, fps: s.showFps, keys: s.keys });
    r.blood.enable(s.blood);
    this.renderer.setup(r.view.scene, r.vm.scene, r.vm.camera, r.level.env.exposure);
    if (this.phase === 'paused') this.draw(0);
  }

  /** Carrega uma fase, ou o cenário dela para uma partida livre ou com bomba. Uma chamada nova cancela a anterior. `join` cria a partida em rede. */
  async load(index: number, save: SaveData, mode?: MatchConfig | BombConfig, join?: () => Replica): Promise<boolean> {
    this.unload();
    const id = this.loadId;
    const stale = (): boolean => id !== this.loadId;
    this.phase = 'loading';
    const say = (r: number, what: string): void => { if (!stale()) this.hooks.progress(r, what); };
    say(0, 'Preparando o mapa');
    await initPhysics();
    if (index !== this.lastLevel) await this.assets.releaseLevel();
    this.lastLevel = index;
    // Cede um quadro para a tela de carregamento aparecer antes do trabalho pesado.
    await pause();
    if (stale()) return false;
    const bomb = mode && 'mode' in mode ? mode : null, match = mode && !('mode' in mode) ? mode : null;
    const level = bomb ? bombLevel(getLevel(index), bomb.skill) : match ? freeLevel(getLevel(index), match.skill) : getLevel(index);
    // Na partida livre ninguém entra só com a pistola.
    const primary = save.primary ?? (match && !save.shield ? 'smg' : null);
    const preset = QUALITY[this.settings.quality];
    // Com bomba, todos começam iguais: equipamento e melhorias da campanha não entram, só a faca.
    const stats = bomb ? { ...computeStats({}), startArmor: 0 } : computeStats(save.upgrades);
    const gear = bomb ? { ...outfit([]), melee: save.melee, shield: false } : { primary, sidearm: save.sidearm, melee: save.melee, grenades: save.grenades, vest: save.vest, shield: save.shield };
    this.fxTex ??= { ...makeFxTextures(), blood: makeBloodTexture() };
    const net = join?.() ?? null;
    const sim = net ?? new Simulation(level, { ...gear, stats }, (Math.random() * 1e9) | 0, mode);
    const view = new LevelView(level, this.assets, preset);
    const vm = new ViewModel(this.fxTex);
    await pause();
    this.assets.resetProgress();
    this.assets.onProgress = (r) => say(0.1 + r * 0.7, 'Carregando cenário');
    // Em rede, o time deste aparelho pode não ser o de quem criou a partida.
    const squad = sim.match?.config.squad;
    const bots = match && squad ? sidesOf(squad).flatMap((s) => Array.from({ length: match.perTeam }, (_, i) => profileOf(i, s.id))) : [];
    const kinds = [...new Set(level.spawns.map((s) => s.kind))] as EnemyKind[];
    const dressed = bomb ? ARMORY.flatMap((g) => SQUAD_IDS.map((s) => gunner(g, s))) : bots;
    const bodies = [...new Set([...kinds, ...dressed.map((b) => b.body ?? b.kind)])];
    const guns: WeaponId[] = gear.primary ? [gear.sidearm, gear.melee, gear.primary] : [gear.sidearm, gear.melee];
    const mine = bomb ? SQUAD_OF[bomb.side] : squad;
    const models = {} as Record<GrenadeId, Object3D>;
    await Promise.all([
      view.load(this.renderer.gl), vm.load(this.assets, guns, GRENADE_LIST.map((g) => g.id), gear.shield, mine ? SQUADS[mine].sleeve : null),
      ...GRENADE_LIST.map(async ({ id }) => { models[id] = await this.assets.model(`models/grenades/${id}.glb`, true); }),
      ...bodies.map((b) => this.assets.model(`models/enemies/${b}.glb`, !mode)),
      ...kinds.map((k) => this.assets.model(`models/weapons/${ENEMY_WEAPON[k]}.glb`, true)),
      ...[...new Set(dressed.map((b) => b.weapon))].map((g) => this.assets.model(`models/weapons/${g}.glb`, true)),
    ]);
    this.assets.onProgress = null;
    if (stale()) { sim.dispose(); view.dispose(); vm.dispose(); return false; }
    vm.setEnvironment(view.scene.environment as Texture | null, level.env.envIntensity);
    vm.setWeapon(sim.player.weapon.def.id);
    const fx = new Effects(view.scene, this.fxTex, preset, level.env, view.probes, this.settings.reduceEffects);
    const reduce = this.settings.reduceEffects;
    const gfx = new GrenadeEffects({ scene: view.scene, phys: sim.phys, probes: view.probes, models, billow: this.fxTex.billow, light: (at, power, color, fade) => fx.light(at, 1, power, color, fade) }, preset, reduce);
    const blood = new Blood({ scene: view.scene, phys: sim.phys, probes: view.probes, tex: this.fxTex }, preset, reduce, this.settings.blood);
    const scenery = new FixtureView(view, sim.fixtures, sim.phys, fx, reduce);
    const flash = new FlashOverlay(reduce);
    const hud = new Hud(level, sim.match, sim.bomb, (id) => this.audio.play(id, { bus: 'ui', gain: id === 'uiHover' ? 0.35 : 0.7, minGap: 0.04 }), sim.humans[0]!.shop);
    const charge = sim.bomb && new BombView(view.scene, view.probes, (at, near) => this.audio.play('beep', { at, gain: 2.2 + near, rate: near > 0.85 ? 1.25 : 1, wet: 0.3, minGap: 0.05 }), (at) => this.audio.play('beep', { at, gain: 0.7, rate: 0.7 + Math.random() * 0.5 }));
    hud.el.prepend(flash.el);
    hud.options({ minimap: this.settings.minimap, fps: this.settings.showFps, keys: this.settings.keys });
    this.run = { level, sim, net, view, vm, fx, gfx, blood, scenery, flash, hud, charge, enemies: new Map() };
    this.input.onBuy = hud.shop && (() => hud.shop!.toggle());
    this.input.clear();
    this.input.state.yaw = sim.player.yaw;
    this.input.state.pitch = 0;
    this.acc = this.hurt = 0;
    this.chased = -1;
    this.daze.clear();
    this.motion.clear();
    this.eye0.set(sim.player.pos.x, sim.player.eyeY, sim.player.pos.z);
    this.eye1.copy(this.eye0);
    this.aim0 = this.guard0 = this.fovEase = 0;
    this.aimCut = false;
    say(0.85, 'Compilando materiais');
    await pause();
    for (const e of sim.drain()) if (e.type === 'enemySpawn') await this.spawnView(e.id);
    this.marker();
    // Em ambiente fechado a neblina esconde tudo além deste ponto.
    this.renderer.camera.far = level.env.sky ? 400 : level.env.fog.far + 4;
    this.renderer.camera.updateProjectionMatrix();
    this.renderer.setup(view.scene, vm.scene, vm.camera, level.env.exposure);
    await Promise.all([this.renderer.compile(view.scene, this.renderer.camera), this.renderer.compile(vm.scene, vm.camera)]);
    if (stale()) return false;
    this.draw(0);
    this.renderer.warm(view.scene, vm.scene);
    await pause();
    if (stale()) return false;
    // Dois quadros reais enviam texturas e sombras para a GPU antes de o jogador assumir.
    for (let i = 0; i < 2; i++) { this.draw(FIXED_DT); await pause(); }
    if (stale()) return false;
    say(1, 'Pronto');
    this.phase = 'ready';
    return true;
  }

  /** Começa ou retoma. Falso quando o navegador ainda não libera o cursor. */
  async start(): Promise<boolean> {
    const r = this.run;
    if (!r || (this.phase !== 'ready' && this.phase !== 'paused')) return false;
    this.audio.unlock();
    try { await this.input.lock(); } catch { return false; }
    if (this.run !== r) return false;
    const first = this.phase === 'ready';
    this.input.enable(true);
    this.audio.hold(false);
    this.layer.append(r.hud.el);
    this.lastT = performance.now();
    this.phase = 'playing';
    if (first) {
      this.audio.startLevel(r.level.env);
      r.net?.ready();
      if (r.net && !r.net.live) r.hud.message('Esperando o outro jogador', '', 120); else if (r.hud.rounds) r.hud.rounds.shop.toggle(true); else this.intro(r);
    }
    return true;
  }

  private intro(r: Run): void {
    r.hud.message(r.level.name, r.sim.match ? `Vence quem somar mais abates em ${r.sim.match.config.minutes} minutos` : r.sim.objectives.current?.label ?? '');
  }

  pause(): void {
    if (this.phase !== 'playing') return;
    this.phase = 'paused';
    this.input.enable(false);
    // O clique guardado pela arma não pode sair na volta.
    this.run?.sim.player.weapon.forget();
    if (!this.run?.net) this.audio.hold(true);
    this.hooks.paused();
  }

  /** Descarta a partida atual e sua memória de GPU. */
  unload(): void {
    this.loadId++;
    this.input.enable(false);
    this.audio.stopAll();
    const r = this.run;
    this.run = null;
    this.phase = 'idle';
    if (!r) return;
    this.renderer.teardown();
    r.hud.el.remove();
    for (const e of r.enemies.values()) e.dispose();
    r.charge?.dispose();
    this.input.onBuy = this.input.panel = null;
    r.scenery.dispose(); r.gfx.dispose(); r.blood.dispose(); r.fx.dispose(); r.vm.dispose(); r.view.dispose(); r.sim.dispose();
    this.renderer.gl.renderLists.dispose();
  }

  private async spawnView(id: number): Promise<void> {
    const r = this.run;
    const e = r?.sim.enemies[id];
    if (!r || !e || !this.fxTex) return;
    const ev = await EnemyView.create(e, this.assets, this.fxTex.blob);
    if (this.run !== r) { ev.dispose(); return; }
    r.enemies.set(id, ev);
    r.view.scene.add(ev.root);
  }

  private marker(): void {
    const r = this.run!;
    const o = r.sim.objectives.current;
    if (o?.type === 'reach' || o?.type === 'defend') r.view.setMarker(o.zone.p, o.zone.r); else r.view.setMarker(null);
  }

  private readonly frame = (t: number): void => {
    requestAnimationFrame(this.frame);
    const dt = Math.min(0.25, Math.max(0, (t - this.lastT) / 1000));
    this.lastT = t;
    if (this.stage) { this.stage(Math.min(dt, 0.1)); return; }
    const r = this.run;
    if (!r || (this.phase !== 'playing' && this.phase !== 'ending' && !(r.net && this.phase === 'paused'))) return;
    this.acc = Math.min(this.acc + dt, FIXED_DT * MAX_STEPS);
    const p = r.sim.player;
    while (this.acc >= FIXED_DT) {
      this.acc -= FIXED_DT;
      this.eye0.copy(this.eye1);
      this.kick0 = { p: p.kickPitch, y: p.kickYaw };
      this.aim0 = p.aim; this.guard0 = p.guard;
      const waiting = r.net?.live === false;
      this.daze.through(this.input.state, () => r.sim.step(this.input.state));
      if (waiting && r.net?.live) this.intro(r);
      this.eye1.set(p.pos.x, p.eyeY, p.pos.z);
      // Trocar de arma zera a mira de uma vez: a arma nova não pode aparecer mirando.
      if (p.aim === 0) { this.aimCut ||= this.aim0 > 0.01; this.aim0 = 0; }
      for (const e of r.sim.drain()) this.on(r, e);
      if (r.sim.status !== 'running' && (this.phase === 'playing' || this.phase === 'paused')) this.finish(r);
    }
    this.draw(dt);
    if (this.settings.showFps) r.hud.diagnostics(dt, () => { const i = this.renderer.gl.info.render; return `${i.calls} chamadas · ${Math.round(i.triangles / 1000)} mil tri · ${Math.round(window.innerHeight * this.renderer.pixelRatio)}p`; });
    if (this.phase === 'ending') {
      this.endIn -= dt;
      if (this.endIn <= 0) this.conclude(r);
    }
  };

  private finish(r: Run): void {
    this.phase = 'ending';
    this.input.active = false;
    this.input.clear();
    const { match, bomb } = r.sim, won = match ? match.board.winner === 0 : bomb ? bomb.rules.winner === 0 : r.sim.status === 'won';
    this.endIn = match ? 2.4 : won ? 1.6 : 2;
    if (match) {
      this.audio.play(won ? 'win' : match.board.winner === 1 ? 'lose' : 'objective', { bus: 'ui' });
      r.hud.message('Fim do tempo', match.board.score.join(' a '), 3);
      return;
    }
    this.audio.play(won ? 'win' : 'lose', { bus: 'ui' });
    if (won && !bomb) r.hud.message('Fase concluída', '', 3);
  }

  private conclude(r: Run): void {
    this.phase = 'over';
    this.input.enable(false);
    this.audio.stopAll();
    r.hud.el.remove();
    const s = r.sim;
    if (s.status === 'won') this.hooks.won({ level: r.level.index, objectives: s.objectives.earned, bounty: s.bounty, levelReward: r.level.reward, time: s.time, accuracy: s.accuracy, grenades: { ...s.player.belt.used } }, s);
    else if (s.status === 'over') this.hooks.over(s);
    else this.hooks.lost(s);
  }

  private draw(dt: number): void {
    const r = this.run!;
    const { sim, view, vm, fx, gfx } = r;
    const p = sim.player, cam = this.renderer.camera, reduce = this.settings.reduceEffects;
    this.clock += dt;
    const k = this.phase === 'playing' || (r.net && this.phase === 'paused') ? this.acc / FIXED_DT : 1;
    cam.position.lerpVectors(this.eye0, this.eye1, k);
    const sway = reduce ? 0.4 : 1;
    cam.rotation.order = 'YXZ';
    this.kick.p = MathUtils.damp(this.kick.p, this.kick0.p + (p.kickPitch - this.kick0.p) * k, KICK_RISE, dt);
    this.kick.y = MathUtils.damp(this.kick.y, this.kick0.y + (p.kickYaw - this.kick0.y) * k, KICK_RISE, dt);
    cam.rotation.set(this.input.state.pitch + this.kick.p * sway, this.input.state.yaw + this.kick.y * sway, 0);
    cam.rotation.x += gfx.shake.pitch; cam.rotation.y += gfx.shake.yaw; cam.rotation.z += gfx.shake.roll;
    const motion = this.motion;
    if (!p.alive || this.freeCam) motion.clear(); else motion.update(dt, sim.status === 'running' ? p : STILL, reduce);
    cam.position.x += motion.x; cam.position.y += motion.y; cam.position.z += motion.z; cam.rotation.z += motion.roll;
    const daze = this.daze;
    daze.update(dt, reduce);
    cam.rotation.x += daze.pitch; cam.rotation.y += daze.yaw; cam.rotation.z += daze.roll;
    // Caído: na campanha a partida acaba; na partida livre a câmera espera no chão.
    const down = !!sim.teams && !p.alive, ally = sim.bomb?.watching ?? null;
    if (ally) this.follow(sim, ally, cam, dt);
    else if (down || sim.status === 'lost') {
      const f = down ? (sim.match ? RESPAWN - sim.match.wait : sim.bomb!.downFor) / 2 : 1 - Math.max(0, this.endIn) / 2, fall = Math.min(1, f * 2.2);
      cam.position.y -= (p.eyeY - p.pos.y - 0.3) * fall * fall;
      cam.rotation.z = fall * 0.9;
    }
    if (!ally) this.chased = -1;
    const def = p.weapon.def;
    const aim = this.aim0 + (p.aim - this.aim0) * k;
    const zoom = 1 + (def.aimZoom - 1) * (def.scope ? (p.aim > 0.8 ? 1 : 0) : aim * aim * (3 - 2 * aim));
    let fov = this.settings.fov * zoom;
    // O zoom anda junto com a arma, pela mesma curva; só o que muda de repente é amortecido aqui.
    if (this.aimCut && !def.scope) this.fovEase = cam.fov - fov;
    this.aimCut = false;
    this.fovEase = MathUtils.damp(this.fovEase, p.sprinting && !reduce ? 3 : 0, 18, dt);
    fov += this.fovEase;
    if (this.freeCam) { cam.position.set(...this.freeCam.p); cam.rotation.set(this.freeCam.pitch, this.freeCam.yaw, 0); fov = this.freeCam.fov ?? 70; }
    if (Math.abs(cam.fov - fov) > 0.01) { cam.fov = fov; cam.updateProjectionMatrix(); }
    this.input.zoom = 1 + (zoom - 1) * 0.85;
    cam.updateMatrixWorld(true);
    cam.getWorldDirection(fwd);

    r.scenery.update(dt, this.clock);
    view.update(dt, this.clock, cam, this.renderer.gl.shadowMap, this.renderer.shadowStride);
    for (const [id, e] of r.enemies) {
      e.update(dt, view.probes, cam.position, fwd);
      if (e.gone) { view.scene.remove(e.root); e.dispose(); r.enemies.delete(id); }
    }
    view.probes.sample(cam.position.x, cam.position.y, cam.position.z, this.amb);
    const lum = this.amb.reduce((n, c) => n + c.x * 0.21 + c.y * 0.72 + c.z * 0.07, 0) / 6 + r.level.env.fill;
    const want = MathUtils.clamp((r.level.env.sky ? 1.9 : 1.1) / lum, 0.55, 9) ** 0.5;
    this.adapt = dt > 0 ? MathUtils.damp(this.adapt, want, want > this.adapt ? 1.1 : 2.4, dt) : want;
    vm.update(dt, p, this.input.state, aim, this.guard0 + (p.guard - this.guard0) * k, cam, view.probes, reduce);
    vm.scene.visible = !this.freeCam && !down;
    fx.update(dt, this.clock, cam, window.innerHeight);
    gfx.update(dt, sim.grenades, k);
    r.blood.update(dt, cam);
    this.renderer.clouds(sim.grenades.clouds, view.probes);
    r.flash.update(dt);
    if (this.phase === 'playing') r.charge?.update(dt, sim);
    r.hud.update(dt, sim, cam, this.input.scores);
    this.input.panel = r.hud.shop?.open ? r.hud.shop : null;
    this.hurt = Math.max(0, this.hurt - dt * 1.7);
    // Quem assiste vê e ouve normalmente.
    const ratio = ally ? 1 : p.health / p.loadout.stats.maxHealth;
    this.renderer.grade(Math.min(1, this.hurt + (ratio < 0.3 ? 0.35 : 0)), Math.max(0, 1 - ratio / 0.3), this.clock, this.adapt);
    this.renderer.daze(daze.haze, daze.blur);
    if (this.phase === 'playing') this.audio.listener(cam.position, fwd.x, fwd.y, fwd.z, ratio, daze.muffle);
    this.renderer.render(dt);
  }

  /** Segue um aliado por cima do ombro, com a direção livre no mouse e sem atravessar parede. */
  private follow(sim: Simulation, ally: Enemy, cam: PerspectiveCamera, dt: number): void {
    const { yaw, pitch } = this.input.state, { chase } = this;
    v.set(ally.pos.x, ally.pos.y + CHASE.up, ally.pos.z);
    if (this.chased !== ally.id) { this.chased = ally.id; chase.copy(v); } else chase.lerp(v, 1 - Math.exp(-dt * 14));
    cam.rotation.set(pitch, yaw, 0);
    w.set(CHASE.side, 0, CHASE.back).applyEuler(cam.rotation);
    const far = w.length();
    w.divideScalar(far);
    const free = sim.phys.raycast(chase.x, chase.y, chase.z, w.x, w.y, w.z, far + CHASE.wall, SIGHT_MASK, ray) ? Math.max(0, ray.dist - CHASE.wall) : far;
    cam.position.copy(chase).addScaledVector(w, free);
  }

  private onBomb(r: Run, e: BombEvent): void {
    const rules = r.sim.bomb!.rules;
    if (e.type === 'round') {
      // Campo limpo: saem os corpos e o sangue da rodada passada.
      for (const [id, ev] of r.enemies) if (!ev.enemy.alive) { r.view.scene.remove(ev.root); ev.dispose(); r.enemies.delete(id); }
      r.blood.clear();
    } else if (e.type === 'sides') r.vm.sleeve(SQUADS[rules.squads[0]].sleeve);
    r.hud.rounds!.on(e);
    const a = this.audio;
    if (e.type === 'phase' && e.phase === 'live') a.play('objective', { bus: 'ui', gain: 0.5 });
    else if (e.type === 'planted') a.play('alert', { bus: 'ui', gain: 0.8, rate: 0.7 });
    else if (e.type === 'picked') a.play('pickup', { at: this.run!.sim.player.pos, gain: 0.5 });
    else if (e.type === 'defused') a.play('terminal', { bus: 'ui', gain: 0.8 });
    else if (e.type === 'roundEnd' && rules.winner === null) this.later(r, e.reason === 'explosion' ? 1.2 : 0.3, () => a.play(e.winner === 0 ? 'win' : 'lose', { bus: 'ui', gain: 0.5 }));
    else if (e.type === 'exploded') {
      const c = this.renderer.camera.position, d = Math.hypot(c.x - e.at.x, c.y - e.at.y, c.z - e.at.z);
      r.gfx.bomb(e.at);
      // Mais grave e mais longa que a granada.
      a.play('blast', { at: e.at, gain: 4.5, rate: 0.55, wet: 1.2 });
      this.later(r, 0.5, () => a.play('blastDebris', { at: e.at, gain: 1.4, rate: 0.7, wet: 0.5 }));
      r.gfx.jolt(d * 0.35, true);
      for (const ev of r.enemies.values()) ev.blown(e.at);
    }
  }

  private on(r: Run, e: SimEvent): void {
    const { hud, fx, vm, view, sim } = r;
    const a = this.audio, cam = this.renderer.camera, p = sim.player, ally = sim.bomb?.watching, ear = ally?.pos ?? p.pos;
    const near = (q: { x: number; y: number; z: number }): number => Math.hypot(q.x - ear.x, q.z - ear.z);
    switch (e.type) {
      case 'playerShot': {
        const def = p.weapon.def;
        a.play(e.weapon, { gain: 0.85, rate: 0.97 + Math.random() * 0.06, wet: 0.7, minGap: 0.01 });
        vm.fire(def.recoil, this.settings.reduceEffects);
        vm.muzzleWorld(cam, v);
        fx.muzzle(v, 0, 0.6 + def.recoil * 0.25, fwd);
        const len = Math.min(60, def.rangeMax);
        for (const d of e.dirs.slice(0, 3)) if (def.pellets > 1 || Math.random() < 0.5) fx.tracer(v, { x: p.pos.x + d.x * len, y: p.eyeY + d.y * len, z: p.pos.z + d.z * len });
        const eject = (): void => {
          right.set(Math.cos(p.yaw), 0, -Math.sin(p.yaw));
          fx.shell(w.copy(vm.muzzleWorld(cam, v)).addScaledVector(fwd, -0.35), right, p.pos.y);
        };
        // Alavanca e bomba só soltam o cartucho quando abrem.
        const cycle = def.id === 'lever' ? 'leverCycle' : def.id === 'pump' ? 'pumpCycle' : null;
        if (cycle) this.later(r, 0.16, () => { if (p.weapon.def === def) { a.play(cycle, { gain: 0.6 }); eject(); } });
        else eject();
        break;
      }
      case 'grenadeDraw': vm.holdGrenade(e.id); a.play('switch', { gain: 0.45, rate: 1.15 }); break;
      case 'grenadePin': a.play('pin', { gain: 0.6 }); break;
      case 'grenadeThrow': r.gfx.thrown(e.id, e.uid); a.play('toss', { at: e.from, gain: 0.5, rate: e.how === 'long' ? 1 : 0.8 }); break;
      case 'grenadeBounce': a.play(e.surface === 'dirt' || e.surface === 'wood' ? 'grenadeSoft' : 'grenadeHard', { at: e.p, gain: Math.min(1, 0.2 + e.speed / 11), rate: 0.92 + Math.random() * 0.16, wet: 0.3, minGap: 0.04 }); break;
      case 'grenadeBurst':
        r.gfx.burst(e);
        if (e.id === 'smoke') { a.play('smokeOpen', { at: e.p, gain: 0.9, wet: 0.3 }); break; }
        if (e.id === 'flash') { a.play('flashBang', { at: e.p, gain: 1.6, wet: 0.7 }); break; }
        a.play('blast', { at: e.p, gain: 2.2, wet: 0.8 });
        this.later(r, 0.35, () => a.play('blastDebris', { at: e.p, gain: 0.7, wet: 0.3 }));
        { const eyeY = ally?.eyeY ?? p.eyeY; r.gfx.jolt(Math.hypot(near(e.p), e.p.y - eyeY), sim.phys.clear(e.p.x, e.p.y, e.p.z, ear.x, eyeY, ear.z, SIGHT_MASK)); }
        for (const c of r.enemies.values()) c.blown(e.p);
        break;
      case 'shocked':
        this.daze.hit(e.strength, e.from, p.pos, p.yaw);
        vm.jolt();
        a.play('ringing', { bus: 'ear', gain: 0.6 * e.strength, minGap: 0.4 });
        break;
      case 'flashed': r.flash.hit(e.strength); if (e.strength > 0.15) a.play('ringing', { gain: 0.5 * e.strength }); break;
      case 'enemyStunned': r.enemies.get(e.id)?.hit(); break;
      case 'spin': a.play('spinUp', { gain: 0.5, rate: 0.6 / (p.weapon.def.spinUp ?? 0.6), minGap: 0.4 }); break;
      case 'swing': vm.swing(e.kind, e.side, e.seconds, e.windup); a.play(e.kind, { gain: 0.6, rate: 0.93 + Math.random() * 0.14 }); break;
      case 'inspect': vm.inspect(); a.play('bladeDraw', { gain: 0.25 }); break;
      case 'impact':
        fx.impact(e.p, e.n, e.surface, e.blade);
        if (e.blade) { vm.jolt(); a.play('bladeWall', { at: e.p, gain: e.surface === 'metal' ? 0.6 : 0.35, rate: 0.92 + Math.random() * 0.16 }); }
        a.play(IMPACT[e.surface], { at: e.p, gain: 0.5, rate: 0.9 + Math.random() * 0.25, minGap: 0.035 });
        break;
      case 'dry': a.play('dry', { gain: 0.7 }); break;
      case 'reloadStart':
        vm.reload(e.seconds);
        if (p.weapon.def.perShell) {
          this.later(r, e.seconds * 0.55, () => { if (p.weapon.reloading > 0) a.play('shellIn', { gain: 0.6, rate: 0.95 + Math.random() * 0.1 }); });
          break;
        }
        a.play('magOut', { gain: 0.6 });
        this.later(r, e.seconds * 0.68, () => { if (p.weapon.reloading > 0) a.play('magIn', { gain: 0.7 }); });
        this.later(r, e.seconds * 0.8, () => { if (p.weapon.reloading > 0) a.play('bolt', { gain: 0.6 }); });
        break;
      case 'reloadEnd':
        vm.stopReload();
        if (p.weapon.def.perShell && !e.cut) { vm.rack(); this.later(r, 0.24, () => { if (p.weapon.def.perShell) a.play('pumpCycle', { gain: 0.6 }); }); }
        break;
      case 'switch': vm.setWeapon(e.weapon); if (sim.teams) void vm.bring(this.assets, e.weapon); a.play(p.weapon.def.melee ? 'bladeDraw' : 'switch', { gain: 0.6 }); break;
      case 'enemyHit':
        r.blood.hit(e.p, e.dir, e);
        if (e.by !== PLAYER_ID) { fx.bodyHit(e.p, e.armored, e.head); r.enemies.get(e.id)?.hit(); break; }
        {
          const mate = sim.enemies[e.id]?.team === 0;
          hud.hit(e.killed, e.head, mate);
          if (mate && e.killed) hud.note('Fogo amigo  −1');
        }
        fx.bodyHit(e.p, e.armored, e.head);
        r.enemies.get(e.id)?.hit();
        if (e.blade) { vm.jolt(); a.play('bladeFlesh', { gain: 0.8, rate: 0.92 + Math.random() * 0.16 }); }
        a.play(e.killed ? 'kill' : e.head ? 'head' : 'hit', { gain: 0.7, minGap: 0.03 });
        break;
      case 'enemyDeath': {
        const ev = r.enemies.get(e.id);
        ev?.die(e, sim.phys);
        if (ev) r.blood.body(ev);
        if (!sim.teams) hud.note(`${e.stealth ? 'Abate furtivo · ' : ''}${ENEMIES[sim.enemies[e.id]!.def.kind].name}  +${e.bounty}`);
        break;
      }
      case 'enemyShot': {
        const ev = r.enemies.get(e.id);
        ev?.shoot();
        const from = ev && ev.root.visible ? v.copy(ev.muzzle) : v.set(e.from.x, e.from.y, e.from.z);
        if (from.distanceToSquared(w.set(e.from.x, e.from.y, e.from.z)) > 4) from.copy(w);
        fx.muzzle(from, 1, 0.8, w.set(e.to.x, e.to.y, e.to.z).sub(from).normalize());
        fx.tracer(from, e.to);
        a.play(sim.teams ? sim.enemies[e.id]!.gun : 'enemyShot', { at: e.from, gain: 0.9, rate: 0.92 + Math.random() * 0.12, wet: 0.6 });
        if (!e.hit && near(e.to) < 4) a.play('whiz', { gain: 0.35, rate: 0.85 + Math.random() * 0.4, minGap: 0.12 });
        break;
      }
      case 'enemySpotted': a.play('alert', { at: e.p, gain: 0.7, minGap: 0.5 }); break;
      case 'enemySpawn': void this.spawnView(e.id); break;
      case 'playerHit':
        this.hurt = Math.min(1, this.hurt + 0.25 + e.amount / 60);
        hud.hurt(e.from.x, e.from.z);
        r.blood.self({ x: p.pos.x, y: p.eyeY - 0.3, z: p.pos.z }, e.from);
        a.play('hurt', { gain: 0.6, minGap: 0.12 });
        break;
      case 'shieldHit':
        vm.shieldHit(e.u, e.v, e.raised, this.settings.reduceEffects);
        fx.tracer(v.set(e.p.x, e.p.y, e.p.z), e.to);
        a.play('impactMetal', { gain: 0.55, rate: 0.62 + Math.random() * 0.12, wet: 0.3, minGap: 0.03 });
        a.play('impactWood', { gain: 0.7, rate: 0.5 + Math.random() * 0.08, minGap: 0.03 });
        break;
      case 'guard': a.play('switch', { gain: 0.4, rate: e.up ? 0.75 : 0.65 }); break;
      case 'playerDeath': if (sim.teams) { vm.stopReload(); a.play('land', { gain: 0.9, rate: 0.7 }); } break;
      case 'kill': hud.kill(e); break;
      case 'bomb': this.onBomb(r, e.event); break;
      case 'playerSpawn':
        // Teletransporte: sem isto a câmera atravessaria o mapa num quadro.
        this.eye0.copy(this.eye1);
        this.kick.p = this.kick.y = this.guard0 = this.fovEase = 0;
        this.aimCut = false;
        this.hurt = 0;
        this.daze.clear();
        this.motion.clear();
        vm.setWeapon(p.weapon.def.id);
        a.play('switch', { gain: 0.6 });
        break;
      case 'lastMinute': hud.message('Último minuto', '', 2.4); a.play('beep', { gain: 0.7 }); break;
      case 'matchOver': break;
      case 'footstep':
        if (e.player) this.motion.step();
        if (e.player) a.play(STEP[e.surface], { gain: 0.28 * e.loud, rate: 0.92 + Math.random() * 0.16, wet: 0.15 });
        else if (near(e.p) < 22) a.play(STEP[e.surface], { at: e.p, gain: 0.55 * e.loud, rate: 0.85 + Math.random() * 0.16, minGap: 0.05 });
        break;
      case 'door':
        if (e.kind === 'lift') { a.play('relay', { at: e.p, gain: 0.7 }); a.play('shutterMove', { at: e.p, gain: 1.1, wet: 0.5 }); } else if (e.open) a.play(e.wood ? 'woodOpen' : 'doorOpen', { at: e.p, gain: 0.9, rate: 0.92 + Math.random() * 0.16, wet: 0.3 });
        break;
      case 'doorEnd': if (e.kind === 'lift') a.play('shutterEnd', { at: e.p, gain: 0.9, wet: 0.5 }); else if (!e.open) a.play('doorClose', { at: e.p, gain: 0.9, rate: 0.94 + Math.random() * 0.12, wet: 0.4 }); break;
      case 'glass':
        r.scenery.on(e);
        a.play('glassBreak', { at: e.p, gain: 1.1, rate: 0.9 + Math.random() * 0.2, wet: 0.4, minGap: 0.04 });
        this.later(r, 0.4, () => a.play('glassFall', { at: e.p, gain: 0.6, rate: 0.9 + Math.random() * 0.2, minGap: 0.1 }));
        break;
      case 'tyre': r.scenery.on(e); a.play('tyrePop', { at: e.p, gain: 1.2, rate: 0.95 + Math.random() * 0.1, wet: 0.4 }); a.play('tyreLeak', { at: e.p, gain: 1, rate: 0.95 + Math.random() * 0.1 }); break;
      case 'lamp': r.scenery.on(e); if (e.broke) a.play('bulb', { at: e.p, gain: 0.9, rate: 0.95 + Math.random() * 0.15, wet: 0.4 }); else a.play('impactMetal', { at: e.p, gain: 0.35, rate: 1.2, minGap: 0.1 }); break;
      case 'propLand': if (near(e.p) < 26) a.play(e.metal ? 'thudHard' : 'thudSoft', { at: e.p, gain: Math.min(0.9, e.speed / 6), rate: 0.85 + Math.random() * 0.3, wet: 0.3, minGap: 0.06 }); break;
      case 'propGone': r.scenery.on(e); break;
      case 'belt': a.play('relay', { at: e.p, gain: 0.9, rate: e.on ? 1.05 : 0.9 }); break;
      case 'jump': a.play('jump', { gain: 0.35 }); break;
      case 'land': vm.landed(e.speed); this.motion.land(e.speed, p.aim); a.play('land', { gain: Math.min(0.8, e.speed / 10) }); break;
      case 'pickup':
        if (e.index >= 0) view.takePickup(e.index);
        hud.note(e.index >= 0 ? PICKED[e.kind] : 'Pente de emergência');
        a.play('pickup', { gain: 0.6 });
        break;
      case 'taken': view.takePickup(e.index); break;
      case 'restock': view.restock(e.index); break;
      case 'terminal': view.terminalDone(e.id); a.play('terminal', { gain: 0.7 }); break;
      case 'gate': { view.openGate(e.index); const g = r.level.gates[e.index]; if (g) a.play('gate', { at: { x: g.p[0], y: g.p[1], z: g.p[2] }, gain: 1.4, wet: 0.5 }); break; }
      case 'objectiveStart': this.marker(); if (e.index > 0) hud.message('Novo objetivo', e.label); break;
      case 'objectiveDone': a.play('objective', { gain: 0.6 }); hud.note(`Objetivo  +${e.reward}`); this.marker(); break;
      case 'wave': hud.message('Reforços chegando', '', 2.2); a.play('beep', { gain: 0.6 }); break;
      case 'won': view.setMarker(null); break;
    }
  }

  /** Som agendado que morre junto com a partida. */
  private later(r: Run, seconds: number, fn: () => void): void { setTimeout(() => { if (this.run === r && this.phase === 'playing') fn(); }, seconds * 1000); }
}

/** Cede o controle ao navegador; funciona mesmo com a aba em segundo plano. */
const pause = (): Promise<void> => new Promise((r) => { const c = new MessageChannel(); c.port1.onmessage = () => r(); setTimeout(() => c.port2.postMessage(0), 16); });
