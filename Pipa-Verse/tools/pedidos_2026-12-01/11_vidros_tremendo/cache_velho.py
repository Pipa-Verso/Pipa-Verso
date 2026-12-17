# Prova da causa sistêmica: malhas GERADAS na cópia de build (PipaVerse-Web/Assets/WebGerado/{Lod,Cirurgia,MalhaGlb,...}) cujo
# arquivo-fonte no ORIGINAL foi alterado DEPOIS que a cópia gerada foi feita. Os passos WebLod/WebCirurgia/WebMalhas/
# WebGlbNaoLegivelCenas reaproveitam a gerada se já existir um arquivo com a chave guid_nome_triângulos — e uma correção que
# só move vértices (mesmo guid, mesmo nome, mesma contagem de triângulos) NÃO muda a chave. Só lê.
import os, glob, re, collections
ORIG = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
GER = r"D:\Pipa Verse\PipaVerse-Web\Assets\WebGerado"
EXT = ('.asset', '.glb', '.fbx', '.obj', '.gltf')
# guid -> (caminho, mtime) só das malhas-fonte do original
fonte = {}
for raiz in ("Assets/PipaVerse",):
    for r, ds, fs in os.walk(os.path.join(ORIG, raiz)):
        for f in fs:
            if not f.endswith('.meta') or not f[:-5].lower().endswith(EXT): continue
            alvo = os.path.join(r, f[:-5])
            if not os.path.isfile(alvo): continue
            try:
                with open(os.path.join(r, f), encoding='utf-8', errors='ignore') as h: h.readline(); g = h.readline().split('guid:')[-1].strip()
            except OSError: continue
            fonte[g] = (os.path.relpath(alvo, ORIG).replace(os.sep, '/'), os.stat(alvo).st_mtime)
import datetime
d = lambda t: datetime.datetime.fromtimestamp(t).strftime('%d/%m %H:%M')
tot = collections.Counter(); velhos = collections.defaultdict(list)
for pasta in ("Lod", "Cirurgia", "MalhaGlb", "MalhasSetor"):
    for c in glob.glob(os.path.join(GER, pasta, "*.asset")):
        g = os.path.basename(c)[:32]
        if g not in fonte: continue
        tot[pasta] += 1
        src, mt = fonte[g]; mc = os.stat(c).st_mtime
        if mt > mc + 60: velhos[pasta].append((src, d(mt), os.path.basename(c), d(mc)))
for pasta in ("Lod", "Cirurgia", "MalhaGlb", "MalhasSetor"):
    v = velhos[pasta]
    print(f"{pasta}: {tot[pasta]} geradas com fonte achada; {len(v)} MAIS VELHAS que a fonte (fonte mexida depois)")
    por = collections.Counter(x[0] for x in v)
    for s, n in por.most_common(40):
        ex = next(x for x in v if x[0] == s); print(f"   {n:3d}  {s}  (fonte {ex[1]}  gerada {ex[3]})")
