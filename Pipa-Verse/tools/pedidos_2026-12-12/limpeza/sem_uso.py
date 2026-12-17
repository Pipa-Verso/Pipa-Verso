# 12/12/2026 (Eduardo: "esses arquivos antigos nem deveriam estar no projeto mais, exclui essas merdas"):
# lista os arquivos de Assets que NADA usa: nenhum guid deles é citado por cena/prefab/material/asset/ProjectSettings,
# o nome não aparece em nenhum código (.cs do projeto, tools/**/*.cs|.py|.sh) e não estão em pasta carregada por nome.
import os, re, sys, json, collections
R = r"D:\Pipa Verse\Pipa-Verse"; O = os.path.join(R, "PipaVerse-Unity63")
PROTEGE = ('/Resources/', '/Editor/', '/Plugins/', '/StreamingAssets/', '/Gerado/', '/AddressableAssetsData/', '/TextMesh Pro/', '/Settings/')
CODIGO = ('.cs', '.shader', '.hlsl', '.cginc', '.compute', '.asmdef', '.asmref', '.uss', '.uxml', '.shadergraph', '.dll', '.json', '.txt', '.unity')
TEXTO = ('.unity', '.prefab', '.mat', '.asset', '.controller', '.overrideController', '.anim', '.playable', '.mask', '.lighting', '.spriteatlas', '.shadergraph', '.vfx', '.preset', '.signal', '.renderTexture', '.physicMaterial', '.mixer', '.guiskin', '.fontsettings', '.flare', '.terrainlayer', '.brush', '.cubemap')
guid_de = {}; arquivos = []
for r, ds, fs in os.walk(os.path.join(O, 'Assets')):
    for f in fs:
        p = os.path.join(r, f)
        if f.endswith('.meta'):
            try:
                m = re.search(r'^guid: ([0-9a-f]{32})', open(p, encoding='utf-8', errors='ignore').read(), re.M)
                if m: guid_de[os.path.normcase(p[:-5])] = m.group(1)
            except OSError: pass
        else: arquivos.append(p)
usados = set()
def varre(p):
    try: usados.update(re.findall(rb'guid: ?([0-9a-f]{32})', open(p, 'rb').read()))
    except OSError: pass
for p in arquivos:
    if p.endswith(TEXTO): varre(p)
for r, ds, fs in os.walk(os.path.join(O, 'ProjectSettings')):
    for f in fs: varre(os.path.join(r, f))
for f in ('manifest.json',): pass
usados = {u.decode() for u in usados}
# nomes citados em código (Resources.Load, AssetDatabase.LoadAssetAtPath, geradores em tools/)
txt = []
for base in (os.path.join(O, 'Assets'), os.path.join(R, 'tools')):
    for r, ds, fs in os.walk(base):
        if 'pedidos_2026-12-12' in r or '.git' in r or 'node_modules' in r or 'venv' in r: continue
        for f in fs:
            if f.endswith(('.cs', '.py', '.sh')) and os.path.getsize(os.path.join(r, f)) < 20_000_000:
                try: txt.append(open(os.path.join(r, f), encoding='utf-8', errors='ignore').read())
                except OSError: pass
nomes = set()
for t in txt:
    nomes.update(re.findall(r'[A-Za-z0-9_\-]{4,}', t))
    for q in re.findall(r'"([^"\n]{4,200})"', t):
        b = q.replace('\\', '/').split('/')[-1]; nomes.add(b); nomes.add(os.path.splitext(b)[0])
cnt_g = cnt_n = 0
cand = []; tam = 0; por = collections.Counter(); porsz = collections.Counter()
for p in arquivos:
    rel = os.path.relpath(p, O).replace('\\', '/')
    if any(k in '/' + rel for k in PROTEGE): continue
    if p.endswith(CODIGO): continue
    g = guid_de.get(os.path.normcase(p))
    if g is None or g in usados: cnt_g += 1; continue
    stem = os.path.splitext(os.path.basename(p))[0]
    if stem in nomes: cnt_n += 1; continue
    s = os.path.getsize(p); cand.append(rel); tam += s
    top = '/'.join(rel.split('/')[:3]); por[top] += 1; porsz[top] += s
open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'sem_uso.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(cand))
print('barrados por guid usado:', cnt_g, 'por nome em código:', cnt_n)
print('arquivos sem uso:', len(cand), f'{tam/2**30:.2f} GB')
for k, v in porsz.most_common(30): print(f'{v/2**20:8.0f} MB {por[k]:6d}  {k}')
