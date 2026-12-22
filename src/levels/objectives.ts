import type { SimEvent } from '../core/events';
import type { LevelDef, ObjectiveDef } from './types';

/** Consulta e ações que os objetivos precisam da simulação. */
export interface ObjectiveWorld {
  aliveIn(groups: readonly string[]): number;
  totalIn(groups: readonly string[]): number;
  spawnGroup(group: string): void;
  playerIn(zone: { p: readonly [number, number, number]; r: number }): boolean;
  openGate(index: number): void;
  emit(e: SimEvent): void;
}

export class ObjectiveTracker {
  index = 0;
  readonly usedTerminals = new Set<string>();
  /** Segundos acumulados em objetivos de defesa. */
  timer = 0;
  /** Soma das recompensas já conquistadas. */
  earned = 0;
  won = false;
  private readonly launched = new Set<string>();

  constructor(private readonly level: LevelDef, private readonly world: ObjectiveWorld) {}

  get current(): ObjectiveDef | null { return this.level.objectives[this.index] ?? null; }

  start(): void {
    this.spawn('start');
    this.enter();
  }

  private spawn(group: string): void {
    if (this.launched.has(group)) return;
    this.launched.add(group);
    this.world.spawnGroup(group);
    if (this.level.spawns.some((s) => s.group === group && s.alerted)) this.world.emit({ type: 'wave', group });
  }

  private enter(): void {
    const o = this.current;
    if (!o) return;
    this.timer = 0;
    for (const g of o.spawn ?? []) this.spawn(g);
    this.world.emit({ type: 'objectiveStart', index: this.index, label: o.label });
  }

  /** Terminais que podem ser usados agora. */
  activeTerminals(): readonly string[] {
    const o = this.current;
    return o?.type === 'activate' ? o.terminals.filter((t) => !this.usedTerminals.has(t)) : [];
  }

  useTerminal(id: string): boolean {
    if (!this.activeTerminals().includes(id)) return false;
    this.usedTerminals.add(id);
    this.world.emit({ type: 'terminal', id });
    return true;
  }

  update(dt: number): void {
    const o = this.current;
    if (!o || this.won) return;
    let done = false;
    switch (o.type) {
      case 'eliminate': done = this.world.aliveIn(o.groups) === 0; break;
      case 'activate': done = o.terminals.every((t) => this.usedTerminals.has(t)); break;
      case 'reach': done = this.world.playerIn(o.zone); break;
      case 'defend': {
        // O tempo só corre com o jogador na área.
        if (this.world.playerIn(o.zone)) this.timer += dt;
        for (const w of o.waves) if (this.timer >= w.at) this.spawn(w.group);
        done = this.timer >= o.seconds;
        break;
      }
    }
    if (done) this.finish(o);
  }

  private finish(o: ObjectiveDef): void {
    this.earned += o.reward;
    this.world.emit({ type: 'objectiveDone', index: this.index, reward: o.reward });
    this.level.gates.forEach((g, i) => { if (g.opensOn === this.index) this.world.openGate(i); });
    this.index++;
    if (this.index >= this.level.objectives.length) { this.won = true; this.world.emit({ type: 'won' }); } else this.enter();
  }

  /** Texto de progresso curto para o HUD. */
  progress(): string {
    const o = this.current;
    if (!o) return '';
    switch (o.type) {
      case 'eliminate': { const t = this.world.totalIn(o.groups); return `${t - this.world.aliveIn(o.groups)} / ${t}`; }
      case 'activate': return `${o.terminals.filter((t) => this.usedTerminals.has(t)).length} / ${o.terminals.length}`;
      case 'defend': return this.world.playerIn(o.zone) ? `${Math.ceil(o.seconds - this.timer)} s` : 'Volte para a área';
      case 'reach': return '';
    }
  }
}
