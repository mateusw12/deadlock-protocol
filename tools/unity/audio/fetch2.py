"""Baixa as fontes CC0 da segunda versão dos sons para tools/_cache/audio/src. Uso: python -I fetch2.py [--list]
fire2: só o começo das faixas originais da Free Firearm Sound Library (outras tomadas de perto e a gravação de longe); o arquivo fica cortado de propósito.
red: Red Library (USC) no Internet Archive. lav: pacotes numerados da coletânea lavender-cc0-sounds (CC0) no espelho Robj1925/free-sfx-library."""
import json, os, re, sys, urllib.parse, urllib.request
from concurrent.futures import ThreadPoolExecutor
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../_cache/audio')); SRC = os.path.join(ROOT, 'src'); UA = 'fps-asset-fetch/1.0'
FIRE = 'https://raw.githubusercontent.com/buddingmonkey/FreeFirearmsSFXLibrary/main/'
KEN = 'https://raw.githubusercontent.com/Robj1925/free-sfx-library/main/'
MB = 1_000_000
PREP = set('A_42 B_24 C_28 D_32 E_25 F_47 H_21 G_31 I_22 K_22 L_23 M_21 N_30 O_21 P_30 T_27 U_14 V_27 W_29 X_39'.split())
RED = {
 'Footsteps_1': 'R10-08 R10-17 R10-18', 'Footsteps_2': 'R10-35 R10-45 R10-43 R10-31 R10-46', 'Footsteps_3': 'R11-03 R11-13 R11-09', 'Footsteps_4': 'R30-17',
 'Guns_Machine': 'R12-06 R12-04 R30-43', 'Guns_Misc': 'R11-58 R11-57 R12-09 R12-26', 'Guns_Artillery': 'R12-07 R12-39',
 'Explosions': 'R30-01 R11-55 R09-47 R09-48 R28-38', 'Impacts': 'R27-18 R29-27', 'Metal': 'R15-07 R27-37', 'Foley_Props_3': 'R23-18 R22-38', 'Foley_Props_5': 'R28-32',
 'Nature_Rain': 'R22-16 R22-18 R22-21 R22-25 R22-26 R23-32 R30-25a R23-33 R22-22', 'Water_1': 'R01-18 R23-09',
}
LAV = ('75-cc0-breaking-falling-hit-sfx/', '25-CC0-bang-sfx/', '25-CC0-mud-sfx/', '100-CC0-wood-metal-SFX/', '100-cc0-sfx-2/', '30-cc0-sfx-loops/rain')

def get(url, dest, cap=0):
    if os.path.exists(dest) and os.path.getsize(dest) > 200: return 0
    os.makedirs(os.path.dirname(dest), exist_ok=True); h = {'User-Agent': UA}
    if cap: h['Range'] = f'bytes=0-{cap - 1}'
    for _ in range(3):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=h), timeout=90) as r: b = r.read(cap or -1)
            with open(dest + '.part', 'wb') as f: f.write(b)
            os.replace(dest + '.part', dest); return len(b)
        except Exception as e: err = e
    print('FALHOU', url, err); return 0

jobs = []
tree = lambda p: [(x['path'], x.get('size', 0)) for x in json.load(open(os.path.join(ROOT, p), encoding='utf-8'))['tree'] if x['type'] == 'blob']
rows = [l.rstrip('\n').split(' | ') for l in open(os.path.join(ROOT, 'master.txt'), encoding='utf-8')][1:]
paths = {p.split('/')[-1][:-4]: (p, s) for p, s in tree('tree_FreeFirearmsSFXLibrary.json') if p.startswith('Master Tracks') and p.endswith('.wav')}
for g in sorted({p[0] for p in PREP}):
    for kind, cap in (('near', 6 * MB), ('far', 4 * MB)):
        c = [r[0] for r in rows if r[0][0] == g and re.search(r'gunshot, ' + kind + ' distance', r[-1]) and not re.search('supp?ress|last round|burst', r[-1]) and r[0] in paths]
        if kind == 'near': c = [x for x in c if x not in PREP] or c
        if not c: print('sem', kind, g); continue
        p, s = paths[c[0]]; jobs.append((FIRE + urllib.parse.quote(p), os.path.join(SRC, 'fire2', f'{g}_{kind}.wav'), min(cap, s)))
for p, s in tree('tree_free-sfx-library.json'):
    if p.startswith('sounds/lavender') and p.endswith('.ogg') and any(k in p for k in LAV):
        jobs.append((KEN + urllib.parse.quote(p), os.path.join(SRC, 'lav', (p.split('/')[-2] + '_' if 'loops' in p else '') + p.split('/')[-1]), 0))
for item, codes in RED.items():
    m = json.load(open(os.path.join(ROOT, f'ia_Red_Library_{item}.json'), encoding='utf-8')); assert 'publicdomain/zero' in m['metadata']['licenseurl'], item
    for c in codes.split():
        f = [f for f in m['files'] if f['name'].endswith('.flac') and f['name'].startswith(c + '-')]
        if not f: print('sem', c); continue
        jobs.append((f'https://archive.org/download/Red_Library_{item}/' + urllib.parse.quote(f[0]['name']), os.path.join(SRC, 'red', f[0]['name']), 0))
if '--list' in sys.argv: print(len(jobs), [os.path.basename(j[1]) for j in jobs if 'lav' not in j[1]]); sys.exit()
with ThreadPoolExecutor(6) as ex: t = sum(ex.map(lambda j: get(*j), jobs))
print(len(jobs), 'arquivos,', round(t / 1e6, 1), 'MB baixados')
