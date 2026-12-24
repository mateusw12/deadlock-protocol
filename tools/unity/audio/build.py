"""Gera deadlock/Assets/Deadlock/Audio/Clips e o manifesto. Uso: python -I build.py [guns foley world ui beds]"""
import os, sys, json, glob, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dsp
from dsp import *

MAN = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'manifest.json')
man = json.load(open(MAN, encoding='utf-8')) if os.path.exists(MAN) else {}

REBUILT = json.load(open(os.path.join(os.path.dirname(MAN), 'manifest2.json'), encoding='utf-8'))

def emit(cid, xs, lufs, note='', loop=False, ceil=0.89):
    """Grava as variações de um som já niveladas. A id é o nome do arquivo sem o número."""
    src = sorted(dsp.USED); dsp.USED.clear()
    if cid in REBUILT: return  # refeito por build2.py
    for old in glob.glob(os.path.join(OUT, cid + '_[0-9][0-9].wav')): os.remove(old)
    for i, x in enumerate(xs):
        x = np.asarray(x, float); x = x - (x.mean(axis=0) if loop else 0)
        if not loop: x = fade(first(hp(x, 22, 1), 0.012, 0.0012), 0.0004, min(0.02, len(x) / SR * .2))
        save(f'{cid}_{i + 1:02d}', level(x, lufs, ceil))
    man[cid] = dict(n=len(xs), lufs=lufs, src=src, note=note or ('' if src else 'síntese própria'), loop=loop)


if __name__ == '__main__':
    parts = sys.argv[1:] or ['guns', 'foley', 'world', 'ui', 'beds']
    for p in parts:
        t = time.time(); dsp.USED.clear(); before = set(man); __import__(p).build(emit); dsp._cache.clear(); dsp._memo.clear()
        print(p, round(time.time() - t), 's')
        json.dump(man, open(MAN, 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=0, sort_keys=True)
