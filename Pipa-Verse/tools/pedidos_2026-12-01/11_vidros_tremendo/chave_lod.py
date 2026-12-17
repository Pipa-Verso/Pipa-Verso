# Para um .glb do original: nome+triângulos de cada malha (o que o glTFast cria) e as malhas geradas na cópia com a MESMA chave
# (= seriam reaproveitadas pelo WebLod/WebCirurgia/MalhasSetor) e a data delas. Só lê. uso: python chave_lod.py caminho_relativo.glb
import json, struct, os, sys, glob, datetime
ORIG = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"; GER = r"D:\Pipa Verse\PipaVerse-Web\Assets\WebGerado"
rel = sys.argv[1]; c = os.path.join(ORIG, rel)
g = open(c + ".meta").read().split("guid:")[1].split()[0]
b = open(c, "rb").read(); jl = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + jl])
mt = os.stat(c).st_mtime; d = lambda t: datetime.datetime.fromtimestamp(t).strftime('%d/%m %H:%M')
print(rel, "guid", g, "fonte mexida", d(mt))
for m in j["meshes"]:
    t = sum(j["accessors"][p["indices"]]["count"] // 3 for p in m["primitives"] if "indices" in p)
    nome = m.get("name", "")
    hits = [x for x in glob.glob(os.path.join(GER, "*", f"{g}_*.asset")) if f"_{t}" in os.path.basename(x) and nome[:30] in os.path.basename(x)]
    for h in hits:
        mh = os.stat(h).st_mtime
        print(("  VELHA " if mh < mt else "  ok    "), nome, t, os.path.relpath(h, GER), d(mh))
