"""Mede o quanto os sons de uma família se parecem entre si. Uso: python -I compare2.py PASTA [PASTA2 ...] [--parte do nome da família] [--matrix] [--piso=30]
Espectro em 24 faixas (60 Hz a 16 kHz) por 4 janelas de tempo, relativo ao pico, com piso de -60 dB (--piso=30 conta só o que domina o som); a distância é a diferença média em dB.
perto = distância até o mais parecido; dentro = distância entre as tomadas do mesmo som; acerto = tomadas que caem no próprio grupo quando ele é julgado sem elas."""
import glob, os, sys, wave
import numpy as np
FLOOR = next((float(a[7:]) for a in sys.argv if a.startswith('--piso=')), 60.0)
SR = 48000; EDGES = np.geomspace(60, 16000, 25)
GUNS = 'pistol autopistol revolver smg pdw carbine bullpup scout battle lmg dmr precision marksman antimat lever shotgun pump drum rotary minigun'.split()
S5 = 'concrete metal wood dirt glass'.split(); S6 = S5 + ['snow']; MAGS = 'pistol smg rifle heavy sniper'.split()
F = {
 'tiro de perto': [[f'Weapons/shot_{g}_close'] for g in GUNS],
 'tiro como se ouve': [[f'Weapons/shot_{g}_close', f'Weapons/shot_{g}_tailout'] for g in GUNS],
 'tiro de longe': [[f'Weapons/shot_{g}_far'] for g in GUNS],
 'cauda externa': [[f'Weapons/shot_{g}_tailout'] for g in GUNS],
 'cauda interna': [[f'Weapons/shot_{g}_tailin'] for g in GUNS],
 'passo andar': [[f'Footsteps/step_{s}_walk'] for s in S6], 'passo correr': [[f'Footsteps/step_{s}_run'] for s in S6],
 'passo agachado': [[f'Footsteps/step_{s}_crouch'] for s in S6], 'queda no piso': [[f'Footsteps/land_{s}'] for s in S6],
 'impacto': [[f'Impacts/imp_{s}'] for s in S5 + 'snow body vest helmet shield'.split()],
 'capsula': [[f'Impacts/shell_{s}'] for s in 'concrete metal wood dirt hull'.split()],
 'tirar carregador': [[f'Weapons/magout_{m}'] for m in MAGS], 'por carregador': [[f'Weapons/magin_{m}'] for m in MAGS], 'ferrolho': [[f'Weapons/bolt_{m}'] for m in MAGS],
 'mecanica do tiro': [[f'Weapons/mech_{m}'] for m in 'slide open bolt heavy'.split()],
 'explosao': [[f'World/{b}'] for b in 'blast_near blast_far bomb_blast'.split()] + [['Grenades/flash'], ['Grenades/flash_far']],
}
WIN = {'explosao': ((0, .06), (.06, .3), (.3, .9), (.9, 2.2)), 'tiro como se ouve': ((0, .03), (.03, .12), (.12, .4), (.4, 1.2))}

def rd(f):
    with wave.open(f) as w: x = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()) / 32768
    return x.mean(1)

def feat(x, wins):
    x = np.pad(x, (0, max(0, int(wins[-1][1] * SR) - len(x)))); h = np.fft.rfftfreq(131072 if wins[-1][1] > 1 else 32768, 1 / SR); rows = []
    for a, b in wins:
        c = np.concatenate([[0], np.cumsum(np.abs(np.fft.rfft(x[int(a * SR):int(b * SR)], 2 * (len(h) - 1))) ** 2)]); i = np.searchsorted(h, EDGES)
        rows.append(10 * np.log10(c[i[1:]] - c[i[:-1]] + 1e-6))
    r = np.array(rows); return np.maximum(r - r.max(), -FLOOR).ravel()

def group(d, ids, wins):
    a = [rd(f) for f in sorted(glob.glob(os.path.join(d, ids[0] + '_[0-9][0-9].wav')))]
    if len(ids) > 1:
        t = [rd(f) for f in sorted(glob.glob(os.path.join(d, ids[1] + '_[0-9][0-9].wav')))]; o = []
        for i, x in enumerate(a): y = t[i % len(t)]; z = np.zeros(max(len(x), len(y))); z[:len(x)] += x; z[:len(y)] += .9 * y; o.append(z)
        a = o
    return np.array([feat(x, wins) for x in a])

def measure(d, fam):
    wins = WIN.get(fam, ((0, .03), (.03, .1), (.1, .25), (.25, .6))); G = [(ids[0].split('/')[1], group(d, ids, wins)) for ids in F[fam]]; G = [g for g in G if len(g[1])]
    if len(G) < 2: return None
    dist = lambda p, q: np.sqrt(((p - q) ** 2).mean(-1)); M = np.array([g.mean(0) for _, g in G]); D = dist(M[:, None], M[None]); np.fill_diagonal(D, np.inf)
    inside = [np.mean([dist(g[i], g[j]) for i in range(len(g)) for j in range(i)]) for _, g in G if len(g) > 1]; ok = tot = 0
    for k, (_, g) in enumerate(G):
        if len(g) < 2: continue
        for i in range(len(g)):
            m = M.copy(); m[k] = np.delete(g, i, 0).mean(0); ok += dist(m, g[i]).argmin() == k; tot += 1
    i, j = np.unravel_index(D.argmin(), D.shape)
    return dict(near=D.min(1).mean(), low=D.min(), pair=(G[i][0], G[j][0]), all=D[np.isfinite(D)].mean(), inside=np.mean(inside), hit=ok / max(1, tot), names=[g[0] for g in G], D=D)

if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8'); args = [a for a in sys.argv[1:] if not a.startswith('--')]; only = [a[2:] for a in sys.argv[1:] if a.startswith('--') and a != '--matrix' and '--piso=' not in a]
    for fam in F:
        if only and not any(o in fam for o in only): continue
        for d in args:
            r = measure(d, fam)
            if r: print(f"{fam:18} {os.path.basename(d.rstrip('/'))[:6]:6} perto {r['near']:4.1f}  menor {r['low']:4.1f} ({' e '.join(r['pair'])})  todos {r['all']:4.1f}  dentro {r['inside']:4.1f}  acerto {r['hit']:.0%}")
            if r and '--matrix' in sys.argv:
                for n, row in zip(r['names'], r['D']): print('   ', n, ' '.join(f"{r['names'][k]}:{row[k]:.1f}" for k in np.argsort(row)[:3]))
