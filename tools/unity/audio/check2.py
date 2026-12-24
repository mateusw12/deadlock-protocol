"""Confere uma pasta de sons: taxa, pico, clipe, começo, fundo, fim, emenda dos laços e nível. Uso: python -I check2.py PASTA [PASTA_DE_REFERENCIA]
Compara com a referência os nomes, a quantidade de tomadas e os canais."""
import glob, os, sys, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dsp import SR, envelope, loud

sys.stdout.reconfigure(encoding='utf-8'); out = os.path.abspath(sys.argv[1]); ref = os.path.abspath(sys.argv[2]) if len(sys.argv) > 2 else None
rel = lambda d: {os.path.relpath(f, d).replace('\\', '/')[:-4]: f for f in glob.glob(os.path.join(d, '**', '*.wav'), recursive=True)}


def rd(f):
    with wave.open(f) as w: return np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()) / 32768, w.getframerate()


bad, stats, new = [], {}, rel(out)
for k, f in sorted(new.items()):
    x, sr = rd(f); a = np.abs(x).max(1); pk = a.max(); g = k.rsplit('_', 1)[0]; loop = 'rain_' in k or k.endswith('loop_01')
    lead = np.argmax(a > pk * .1) / SR * 1000; e = envelope(x, .01); dbs = lambda v: 20 * np.log10(v / e.max() + 1e-9); end = dbs(np.sqrt((x[-1440:-480] ** 2).mean()))
    flat = int(max((np.diff(np.flatnonzero(np.diff(np.r_[0, (a >= pk * .9995).astype(int), 0])))[::2]), default=0)); dc = abs(x.mean())
    if sr != SR: bad.append(f'{k}: taxa {sr}')
    if pk > .93 or (a >= .999).any(): bad.append(f'{k}: pico {pk:.2f}')
    if pk < .005: bad.append(f'{k}: mudo')
    if flat > 24: bad.append(f'{k}: topo achatado por {flat} amostras')
    if dc > .003: bad.append(f'{k}: nível contínuo {dc:.4f}')
    if not loop and lead > 12 and '_tailout' not in k: bad.append(f'{k}: começa {lead:.0f} ms depois')
    if not loop and end > -20: bad.append(f'{k}: ainda a {end:.0f} dB perto do fim')
    if loop:
        d = np.abs(np.diff(x, axis=0)).max(1); j = np.abs(x[0] - x[-1]).max(); m = 4800; h = np.array([20 * np.log10(np.sqrt((x[i:i + m] ** 2).mean()) + 1e-9) for i in range(0, len(x) - m, m)]); s = abs(h[0] - h[-1])
        print(f'laço {k}: {len(x) / SR:.1f}s, salto {j:.4f} (99,9% interno {np.percentile(d, 99.9):.4f}), degrau de nível {s:.1f} dB (interno até {np.abs(np.diff(h)).max():.1f}), {loud(x):.1f} LUFS')
        if j > np.percentile(d, 99.9) * 1.5 or s > max(1.5, np.abs(np.diff(h)).max()): bad.append(f'{k}: emenda')
    stats.setdefault(g, []).append((pk, lead, end, loud(x), x.shape[1]))
S = np.array([v[:4] for q in stats.values() for v in q]); print(f'{len(stats)} grupos, {len(new)} arquivos, {sum(map(os.path.getsize, new.values())) / 1e6:.1f} MB; pico até {S[:, 0].max():.2f}; começo: mediana {np.median(S[:, 1]):.1f} ms, maior {S[:, 1].max():.1f} ms; 30 a 10 ms antes do fim: mediana {np.median(S[:, 2]):.0f} dB')
print('nível irregular entre tomadas (> 1,5 LU):', ', '.join(f"{g.split('/')[1]} {np.ptp([v[3] for v in q]):.1f}" for g, q in stats.items() if np.ptp([v[3] for v in q]) > 1.5) or 'nenhum')
if ref:
    old = rel(ref); og = {}; [og.setdefault(k.rsplit('_', 1)[0], []).append(f) for k, f in old.items()]
    print('grupos novos:', ', '.join(g for g in stats if g not in og) or 'nenhum'); print('quantidade ou canais diferentes:', [g for g in stats if g in og and (len(og[g]) != len(stats[g]) or rd(og[g][0])[0].shape[1] != stats[g][0][4])])
    dv = {g: np.mean([v[3] for v in q]) - np.mean([loud(rd(f)[0]) for f in og[g]]) for g, q in stats.items() if g in og}; print('nível contra o antigo (> 3 LU):', ', '.join(f"{g.split('/')[1]} {d:+.1f}" for g, d in dv.items() if abs(d) > 3) or 'nenhum')
print(len(bad), 'problemas'); [print(' ', b) for b in bad[:50]]
