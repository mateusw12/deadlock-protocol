"""Confere os clipes contra o manifesto. Uso: python -I check.py"""
import glob, json, os, sys, wave
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from dsp import OUT, SR, loud

man = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'manifest.json'), encoding='utf-8'))
errors, warns, seen, total = [], [], set(), 0
for cid, m in sorted(man.items()):
    for i in range(m['n']):
        path = os.path.join(OUT, f'{cid}_{i + 1:02d}.wav')
        if not os.path.exists(path): errors.append(f'falta {cid}_{i + 1:02d}'); continue
        seen.add(os.path.normcase(os.path.abspath(path))); total += os.path.getsize(path)
        with wave.open(path) as w:
            sr, ch = w.getframerate(), w.getnchannels(); d = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float) / 32768
        x = d.reshape(-1, ch) if ch > 1 else d; a = np.abs(x).max(axis=1) if ch > 1 else np.abs(x)
        dur, pk = len(a) / SR, a.max(); name = f'{cid}_{i + 1:02d}'
        if sr != SR: errors.append(f'{name}: taxa {sr}')
        if not .008 <= dur <= (30 if m['loop'] else 8): errors.append(f'{name}: duração {dur:.2f}s')
        if pk > .93: errors.append(f'{name}: pico {pk:.3f}')
        if pk < .005: errors.append(f'{name}: mudo')
        if (a >= .999).sum() > 0: errors.append(f'{name}: clipping')
        if not m['loop']:
            lead = np.argmax(a > pk * .04) / SR
            # Sons que entram devagar (ambiente, porta, tosse de gás) podem demorar mais.
            if lead > .08 and not cid.startswith('Ambience/'): warns.append(f'{name}: {lead * 1000:.0f} ms de silêncio no início')
        else:
            jump = np.abs(x[0] - x[-1]).max()
            if jump > max(.02, 1.5 * np.abs(np.diff(x, axis=0)).max()): errors.append(f'{name}: emenda do laço salta {jump:.3f}')
        diff = loud(x) - m['lufs']
        if diff > 1.5: errors.append(f'{name}: {diff:+.1f} LU acima do alvo')
        elif diff < -6: warns.append(f'{name}: {diff:+.1f} LU abaixo do alvo')
for p in glob.glob(os.path.join(OUT, '**', '*.wav'), recursive=True):
    if os.path.normcase(os.path.abspath(p)) not in seen: errors.append('sobrando ' + os.path.relpath(p, OUT))
print(len(man), 'ids,', len(seen), 'clipes,', round(total / 1e6, 1), 'MB;', len(errors), 'erros,', len(warns), 'avisos')
for e in errors[:60]: print('ERRO', e)
for w_ in warns[:40]: print('aviso', w_)
sys.exit(1 if errors else 0)
