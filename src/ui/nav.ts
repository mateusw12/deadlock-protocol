const SELECTOR = 'button:not([disabled]), input, a[href], [tabindex="0"]';

const items = (root: ParentNode): HTMLElement[] => [...root.querySelectorAll<HTMLElement>(SELECTOR)].filter((e) => e.offsetParent !== null || e.getClientRects().length > 0);

/** Setas movem o foco para o elemento mais próximo naquela direção. */
export function moveFocus(root: ParentNode, dx: number, dy: number): boolean {
  const all = items(root);
  const cur = document.activeElement as HTMLElement | null;
  if (!cur || !all.includes(cur)) { all[0]?.focus(); return all.length > 0; }
  const a = cur.getBoundingClientRect();
  const ax = a.left + a.width / 2, ay = a.top + a.height / 2;
  let best: HTMLElement | null = null, score = Infinity;
  for (const e of all) {
    if (e === cur) continue;
    const b = e.getBoundingClientRect();
    // Distância entre bordas no eixo do movimento e desalinhamento no outro.
    const gap = dx ? (dx > 0 ? b.left - a.right : a.left - b.right) : dy > 0 ? b.top - a.bottom : a.top - b.bottom;
    if (gap < -4) continue;
    const off = dx ? Math.max(0, b.top - a.bottom, a.top - b.bottom) : Math.max(0, b.left - a.right, a.left - b.right);
    const mid = dx ? Math.abs(b.top + b.height / 2 - ay) : Math.abs(b.left + b.width / 2 - ax);
    const s = Math.max(0, gap) + off * 3 + mid * 0.2;
    if (s < score) { score = s; best = e; }
  }
  best?.focus();
  best?.scrollIntoView({ block: 'nearest' });
  return best !== null;
}

/** Mantém o Tab dentro da tela aberta. */
export function trapTab(root: ParentNode, back: boolean): void {
  const all = items(root);
  if (!all.length) return;
  const i = all.indexOf(document.activeElement as HTMLElement);
  all[(i + (back ? -1 : 1) + all.length) % all.length]!.focus();
}
export const focusFirst = (root: ParentNode): void => { (root.querySelector<HTMLElement>('[data-first]:not([disabled])') ?? items(root)[0])?.focus({ preventScroll: true }); };
