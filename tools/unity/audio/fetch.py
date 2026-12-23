"""Baixa só as gravações CC0 usadas por build.py para tools/_cache/audio/src. Uso: python -I fetch.py
Fontes (todas CC0 1.0, licença conferida na origem): espelho da Free Firearm Sound Library no GitHub, Red Library (USC) no Internet Archive,
pacotes de som da Kenney em Robj1925/free-sfx-library. OpenGameArt, kenney.nl e Freesound barram agentes no robots.txt: não usar daqui."""
import json, os, sys, time, urllib.parse, urllib.request
from concurrent.futures import ThreadPoolExecutor

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../_cache/audio'))
SRC = os.path.join(ROOT, 'src')
UA = {'User-Agent': 'fps-asset-fetch/1.0'}
FIRE = 'https://raw.githubusercontent.com/buddingmonkey/FreeFirearmsSFXLibrary/main/'
KEN = 'https://raw.githubusercontent.com/Robj1925/free-sfx-library/main/'

# Tiros isolados já preparados: perto (primeiro) e meia distância.
PREPARED = 'A_42 A_34 B_24 B_16 C_28 C_31 D_32 D_24 E_25 E_18 F_47 F_41 H_21 H_16 G_31 G_20 I_22 I_17 K_22 K_17 L_23 L_17 M_21 M_26 N_30 N_26 O_21 O_17 P_30 P_16 S_14 S_11 T_27 T_17 U_14 U_19 V_27 V_22 W_29 W_24 X_39 X_31'
# Mecânica: carregador, ferrolho, telha, alavanca, cão, cartucho.
MASTER = ('X_2 X_3 X_4 X_8 X_11 X_16 X_18 A_4 A_5 A_8 A_11 A_17 V_0 V_2 V_3 V_6 V_8 V_12 C_0 C_1 C_7 C_10 C_11 C_12 C_13 C_14 C_3 '
          'D_3 D_4 D_5 D_9 D_13 D_14 D_16 G_3 G_8 G_9 G_10 G_2 O_4 O_5 O_6 O_8 H_3 H_4 H_5 H_7 H_8 K_6 I_2 I_4 I_8 I_10 W_4 W_5 W_9 W_12 W_13 W_16 B_1 B_3 B_5 B_6 U_4 U_5 U_6 U_11 X_26')
RED = {
 'Guns_Misc': 'R18-09 R18-10 R11-51', 'Explosions': 'R30-06 R09-50 R09-49 R29-33 R09-52 R09-53', 'Guns_Artillery': 'R12-39',
 'Nature_Rain': 'R22-17 R30-24 R30-25a R22-23 R30-28 R30-29 R30-30', 'Nature_Wind': 'R22-11 R22-15',
 'Crashes': 'R28-11 R28-12 R28-13 R28-09 R28-14 R27-17', 'Doors': 'R18-37 R09-01 R09-10 R09-05 R09-06 R09-20 R18-51 R09-83',
 'Impacts': 'R19-29 R28-56 R29-27', 'Metal': 'R16-35 R08-55 R16-31 R27-39 R16-34', 'Boats': 'R05-35', 'Water_1': 'R23-11 R23-15',
 'Animals_Birds': 'R04-46 R01-71 R04-34 R01-24 R30-39', 'Machines_2': 'R29-19 R17-53 R18-32 R21-36', 'Sci-Fi': 'R21-41',
 'Ambience_1': 'R08-47', 'Ambience_2': 'R20-05 R10-02', 'Ambience_3': 'R22-40', 'Trains': 'R08-20 R20-46',
 'Footsteps_1': 'R10-09 R10-21', 'Footsteps_2': 'R10-56 R10-31 R10-46 R10-50', 'Footsteps_3': 'R11-14 R11-11', 'Footsteps_4': 'R11-41 R27-45 R19-19',
 'Foley_Props_5': 'R27-41 R29-08', 'Air_Industry': 'R28-37 R17-34 R19-39',
}
KEN_RE = ('kenney_impactsounds/', 'kenney_rpgaudio/', 'kenney_interfacesounds/', 'kenney_uiaudio/')

def get(url, dest):
    if os.path.exists(dest) and os.path.getsize(dest) > 200: return 0
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    for i in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r: b = r.read()
            with open(dest + '.part', 'wb') as f: f.write(b)
            os.replace(dest + '.part', dest); return len(b)
        except Exception as e:
            err = e; time.sleep(2 + 3 * i)
    print('FALHOU', url, err); return 0

def tree(repo, branch='main'):
    p = os.path.join(ROOT, 'tree_' + repo.split('/')[1] + '.json')
    if not os.path.exists(p): get(f'https://api.github.com/repos/{repo}/git/trees/{branch}?recursive=1', p)
    return [x['path'] for x in json.load(open(p, encoding='utf-8'))['tree'] if x['type'] == 'blob']

jobs = []
t = tree('buddingmonkey/FreeFirearmsSFXLibrary')
want = {f'{n}P.wav' for n in PREPARED.split()} | {f'{n}.wav' for n in MASTER.split()}
for p in t:
    n = p.split('/')[-1]
    if n in want and (p.startswith('Prepared SFX') == n.endswith('P.wav')): jobs.append((FIRE + urllib.parse.quote(p), os.path.join(SRC, 'fire', n)))
for p in tree('Robj1925/free-sfx-library'):
    if p.startswith('sounds/') and any(k in p for k in KEN_RE):
        jobs.append((KEN + urllib.parse.quote(p), os.path.join(SRC, 'kenney', p.split('/')[-1])))
for item, codes in RED.items():
    meta = os.path.join(ROOT, f'ia_Red_Library_{item}.json')
    get(f'https://archive.org/metadata/Red_Library_{item}', meta)
    m = json.load(open(meta, encoding='utf-8'))
    assert 'publicdomain/zero' in m['metadata']['licenseurl'], item
    names = [f['name'] for f in m['files'] if f['name'].endswith('.flac')]
    for c in codes.split():
        hit = [n for n in names if n.startswith(c + '-')]
        if not hit: print('sem arquivo', item, c); continue
        jobs.append((f'https://archive.org/download/Red_Library_{item}/' + urllib.parse.quote(hit[0]), os.path.join(SRC, 'red', hit[0])))
if '--list' in sys.argv: print(len(jobs)); sys.exit()
with ThreadPoolExecutor(4) as ex: n = sum(ex.map(lambda j: get(*j), jobs))
print(len(jobs), 'arquivos,', round(n / 1e6, 1), 'MB baixados')
