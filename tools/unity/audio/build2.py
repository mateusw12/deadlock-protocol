"""Segunda versão dos sons. Grava em pasta própria e nunca em Clips, a menos que se peça.
Uso: python -I build2.py [--out PASTA] [guns2 steps2 impacts2 reload2 blasts2 rain2 weather]   (padrão da saída: tools/_cache/audio/novos)"""
import glob, json, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dsp
from dsp import *

args = sys.argv[1:]; out = os.path.join(ROOT, 'tools', '_cache', 'audio', 'novos')
if '--out' in args: i = args.index('--out'); out = os.path.abspath(args[i + 1]); del args[i:i + 2]
dsp.OUT = out; MAN = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'manifest2.json'); os.makedirs(out, exist_ok=True)
man = json.load(open(MAN, encoding='utf-8')) if os.path.exists(MAN) else {}
# Sonoridade medida nos clipes da primeira versão: a nova sai no mesmo nível e a mixagem do jogo não muda.
OLD = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'levels1.json'), encoding='utf-8'))


def reach(x, lufs, ceil):
    """Nível pedido; o que o pico não deixa subir vem de saturação suave, no máximo até k 5."""
    y = level(x, lufs, ceil)
    for k in (1.2, 1.7, 2.4, 3.5, 5):
        if loud(y) > lufs - .8: break
        y = level(drive(x, k), lufs, ceil)
    return y


def lead(x, most=.008):
    """Garante que o som abre em até most segundos."""
    m = np.abs(mono(x)); return x[max(0, int(np.argmax(m > m.max() * .1)) - n(most)):]


def emit(cid, xs, lufs, note='', loop=False, ceil=.89):
    src = sorted(dsp.USED); dsp.USED.clear()
    for old in glob.glob(os.path.join(out, cid + '_[0-9][0-9].wav')): os.remove(old)
    shot = cid.endswith(('_close', '_tailout', '_tailin')); lufs = lufs if shot or loop else OLD.get(cid, lufs); done = []
    for x in xs:
        x = np.asarray(x, float); x = x - (x.mean(axis=0) if loop else 0)
        if not loop: x = first(hp(x, 22, 1), .012, .0012); x = x if '_tail' in cid else lead(x); x = fade(x, .0006, min(.02, len(x) / SR * .2))
        done.append(level(x, lufs, ceil) if loop or '_tail' in cid else reach(x, lufs, ceil))
    low = min(map(loud, done)) + 1.2
    for i, x in enumerate(done): save(f'{cid}_{i + 1:02d}', x * min(1, db(low - loud(x))))
    man[cid] = dict(n=len(xs), lufs=lufs, src=src, note=note, loop=loop)


for p in args or ['guns2', 'steps2', 'impacts2', 'reload2', 'blasts2', 'rain2', 'weather']:
    t = time.time(); dsp.USED.clear(); __import__(p).build(emit); dsp._cache.clear(); dsp._memo.clear(); print(p, round(time.time() - t), 's')
    json.dump(man, open(MAN, 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=0, sort_keys=True)
