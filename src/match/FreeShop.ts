import type { SimEvent } from '../core/events';
import { GRENADE_LIST, GRENADES, type GrenadeId } from '../data/grenades';
import { WEAPONS, type WeaponId } from '../data/weapons';
import type { Player } from '../player/Player';
import { CATALOG, type Purchase, type Refusal } from './bomb/arsenal';
import { ALLY_FINE, KILL_PRIZE, KIT, MAX_MONEY, START_MONEY } from './bomb/rules';

/** O que se vende na partida livre; a posição na lista é o que viaja pela rede. */
export const STOCK: readonly Purchase[] = CATALOG.filter((p) => p.id !== KIT);
export type Offer = Purchase & { refused: Refusal | null };

/** Loja e dinheiro de uma pessoa na partida livre. O que ela compra fica até o fim da partida. */
export class FreeShop {
  money = START_MONEY;
  private wanted = 0;

  constructor(private readonly player: Player) {}

  /** Itens que a pessoa leva agora. */
  get items(): string[] {
    const p = this.player, { vest } = p.loadout;
    return [...p.slots.slice(0, 2).flatMap((w) => (w ? [w.def.id] : [])), ...(vest ? [vest] : []), ...GRENADE_LIST.flatMap((g) => Array.from({ length: p.belt.count[g.id] }, () => g.id))];
  }
  get offers(): Offer[] { return STOCK.map((p) => ({ ...p, refused: this.refusal(p) })); }

  private refusal({ id, price }: Purchase): Refusal | null {
    const p = this.player, { vest } = p.loadout;
    if (id in GRENADES) { if (p.belt.count[id as GrenadeId] >= GRENADES[id as GrenadeId].max) return 'owned'; }
    // O mesmo colete volta à venda quando está gasto.
    else if (id === 'vest' || id === 'military') { if ((id === vest && p.armor >= p.fullArmor) || (id === 'vest' && vest === 'military')) return 'owned'; }
    else if (WEAPONS[id as WeaponId].slot === 'primary' && p.shield) return 'shield';
    else if (p.slots.some((w) => w?.def.id === id)) return 'owned';
    return price > this.money ? 'money' : null;
  }

  /** Pede um item pela tela; a compra acontece no próximo passo da simulação. */
  purchase(id: string): boolean {
    const i = STOCK.findIndex((p) => p.id === id);
    if (i < 0 || this.refusal(STOCK[i]!)) return false;
    this.wanted = i + 1;
    return true;
  }
  /** Entrega o pedido, contado a partir de 1, e o esquece. */
  take(): number { const n = this.wanted; this.wanted = 0; return n; }

  /** Compra o item `n`, contado a partir de 1, e devolve o que custou; nulo se não pode. */
  buy(n: number, emit: (e: SimEvent) => void): number | null {
    const p = STOCK[n - 1];
    if (!p || this.refusal(p)) return null;
    this.money -= p.price;
    this.player.gain(p.id as WeaponId | GrenadeId, emit);
    return p.price;
  }

  /** Adversário rende, aliado custa. */
  kill(ally: boolean): void { this.money = Math.min(MAX_MONEY, Math.max(0, this.money + (ally ? -ALLY_FINE : KILL_PRIZE))); }
}
