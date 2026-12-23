import { BoxGeometry, Color, CylinderGeometry, Float32BufferAttribute, Group, Mesh, MeshBasicMaterial, MeshStandardMaterial, SphereGeometry, Vector3, type BufferGeometry, type Scene } from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { AmbientCube, dynamicMaterial } from '../assets/shading';
import type { P3 } from '../core/events';
import type { Simulation } from '../core/Simulation';
import type { ProbeGrid } from '../levels/LevelView';
import { FUSE_TIME } from '../match/bomb/rules';

const LED_ON = new Color(6, 0.35, 0.2), LED_OFF = new Color(0.12, 0.01, 0.01);
const amb = Array.from({ length: 6 }, () => new Vector3());
const paint = (g: BufferGeometry, color: number): BufferGeometry => {
  const c = new Color(color), n = g.getAttribute('position').count, a = new Float32Array(n * 3);
  for (let i = 0; i < n; i++) c.toArray(a, i * 3);
  g.setAttribute('color', new Float32BufferAttribute(a, 3));
  g.deleteAttribute('uv');
  return g.index ? g.toNonIndexed() : g;
};
const box = (x: number, y: number, z: number, px: number, py: number, pz: number, color: number): BufferGeometry => paint(new BoxGeometry(x, y, z).translate(px, py, pz), color);

/** Maleta aberta por cima: três cargas atadas, visor, teclado e antena. A origem é o meio da base. */
function model(): BufferGeometry {
  const parts = [
    box(0.44, 0.09, 0.3, 0, 0.045, 0, 0x1c241d), box(0.46, 0.02, 0.32, 0, 0.09, 0, 0x2a3327),
    ...[-1, 1].flatMap((s) => [box(0.035, 0.1, 0.33, s * 0.15, 0.05, 0, 0x8a6818), box(0.02, 0.03, 0.06, s * 0.232, 0.06, 0, 0x9aa0a2)]),
    box(0.2, 0.05, 0.13, 0.08, 0.12, 0.06, 0x23282a), box(0.13, 0.012, 0.05, 0.08, 0.148, 0.035, 0x5b1712),
    box(0.012, 0.012, 0.2, -0.02, 0.17, -0.05, 0xb5432a), box(0.012, 0.012, 0.16, 0.03, 0.165, -0.05, 0xe6b93c),
  ];
  for (let i = 0; i < 3; i++) parts.push(paint(new CylinderGeometry(0.032, 0.032, 0.26, 10).rotateZ(Math.PI / 2).translate(-0.05, 0.13, -0.1 + i * 0.062), 0x7c2c18));
  for (let i = 0; i < 9; i++) parts.push(box(0.02, 0.008, 0.012, 0.03 + (i % 3) * 0.028, 0.149, 0.078 + Math.floor(i / 3) * 0.018, 0xc9cfc0));
  parts.push(paint(new CylinderGeometry(0.004, 0.006, 0.24, 5).translate(0.19, 0.21, -0.11), 0x1b2022));
  const g = mergeGeometries(parts);
  for (const p of parts) p.dispose();
  return g;
}

/** A bomba no cenário: nas costas do bot que a leva, no chão ou plantada, com a luz piscando junto do bipe. */
export class BombView {
  private readonly root = new Group();
  private readonly cube = new AmbientCube();
  private readonly mat = dynamicMaterial(new MeshStandardMaterial({ vertexColors: true, roughness: 0.62, metalness: 0.15 }), this.cube, 0.65);
  private readonly glow = new MeshBasicMaterial({ color: LED_OFF.clone(), toneMapped: false });
  private readonly led = new Mesh(new SphereGeometry(0.014, 10, 8), this.glow);
  private readonly body = new Mesh(model(), this.mat);
  private yaw = 0;
  private lit = 0;
  private next = 0;
  private probe = 0;

  /** `beep` toca o bipe; `key` é o toque de quem está plantando ou desarmando. */
  constructor(private readonly scene: Scene, private readonly probes: ProbeGrid, private readonly beep: (at: P3, near: number) => void, private readonly key: (at: P3) => void) {
    this.body.castShadow = true;
    this.led.position.set(0.155, 0.152, 0.04);
    this.root.add(this.body, this.led);
    this.root.visible = false;
    scene.add(this.root);
  }

  update(dt: number, sim: Simulation): void {
    const { rules } = sim.bomb!, { bomb, phase, placing } = rules, carrier = bomb.state === 'carried' ? sim.bomb!.bodyOf(bomb.by) : null, bot = carrier ? sim.enemies.find((e) => e === carrier) : undefined;
    const blown = bomb.state === 'planted' && sim.bomb!.tally.rounds.length === rules.round && sim.bomb!.tally.rounds[rules.round - 1]!.reason === 'explosion';
    const at = bomb.state !== 'carried' ? bomb.at : placing ?? bot?.pos ?? null;
    this.root.visible = at !== null && !blown;
    if (!at || blown) return;
    if (bot && !placing) {
      // Presa nas costas, de pé.
      this.yaw = bot.yaw;
      this.root.position.set(at.x + Math.sin(bot.yaw) * 0.2, at.y + bot.def.height * 0.52, at.z + Math.cos(bot.yaw) * 0.2);
      this.root.rotation.set(Math.PI / 2, bot.yaw, 0, 'YXZ');
    } else {
      if (bomb.state === 'carried' && !bot) this.yaw = sim.player.yaw;
      this.root.position.set(at.x, at.y, at.z);
      this.root.rotation.set(0, this.yaw, 0);
    }
    this.root.scale.setScalar(bot && !placing ? 0.8 : 1);
    this.probe -= dt;
    if (this.probe <= 0) { this.probe = 0.1; this.probes.sample(at.x, at.y + 0.5, at.z, amb); this.cube.set(amb, 0.7); }
    this.lit = Math.max(0, this.lit - dt);
    this.next -= dt;
    const act = rules.action;
    if (this.next <= 0 && phase === 'planted') {
      const k = Math.max(0, rules.left) / FUSE_TIME;
      // Um por segundo no começo e quase contínuo no fim.
      this.next = 0.11 + 0.89 * k;
      this.lit = Math.min(0.12, this.next * 0.6);
      this.beep(at, 1 - k);
    } else if (this.next <= 0 && act?.kind === 'plant') { this.next = 0.36; this.lit = 0.08; this.key(at); }
    this.glow.color.copy(this.lit > 0 ? LED_ON : LED_OFF);
    this.led.scale.setScalar(this.lit > 0 ? 1.5 : 1);
  }

  dispose(): void {
    this.scene.remove(this.root);
    this.body.geometry.dispose(); this.led.geometry.dispose(); this.mat.dispose(); this.glow.dispose();
  }
}
