# Compara as POSIÇÕES (vértices) dos .glb low poly: original x cópia de build (PipaVerse-Web) x "antes" do T18.
# Só lê. Imprime quantos arquivos da cópia têm a geometria do original de hoje e quantos têm a geometria velha (antes do T18).
import json, struct, os, glob, hashlib, sys
ORIG = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\LowPoly_Predios\Glb"
COP = r"D:\Pipa Verse\PipaVerse-Web\Assets\PipaVerse\Cenario\LowPoly_Predios\Glb"
ANT = [r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-19\t18_vidros_predios\antes\lod1_glb",
       r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-19\t18_vidros_predios\antes\glb"]
def geo(c):
    b = open(c, "rb").read(); jl = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + jl]); off = 20 + jl
    bl = struct.unpack("<I", b[off:off + 4])[0]; binario = b[off + 8:off + 8 + bl]
    h = hashlib.md5()
    for m in j["meshes"]:
        for p in m["primitives"]:
            a = j["accessors"][p["attributes"]["POSITION"]]; bv = j["bufferViews"][a["bufferView"]]
            base = bv.get("byteOffset", 0) + a.get("byteOffset", 0); passo = bv.get("byteStride", 12)
            for i in range(a["count"]): h.update(binario[base + i * passo: base + i * passo + 12])
    return h.hexdigest()
iguais = velhos = outros = falta = 0; lista_velhos = []; lista_outros = []
web = {}
try: web = json.load(open(r"D:\Pipa Verse\PipaVerse-Web\web_origem.json", encoding="utf-8"))
except Exception as e: print("sem web_origem.json", e)
for o in sorted(glob.glob(os.path.join(ORIG, "*.glb"))):
    n = os.path.basename(o); c = os.path.join(COP, n)
    if not os.path.isfile(c): falta += 1; continue
    go, gc = geo(o), geo(c)
    if go == gc: iguais += 1; continue
    ga = [geo(os.path.join(a, n)) for a in ANT if os.path.isfile(os.path.join(a, n))]
    if gc in ga: velhos += 1; lista_velhos.append(n)
    else: outros += 1; lista_outros.append(n)
print("glb no original:", len(glob.glob(os.path.join(ORIG, '*.glb'))))
print("cópia = original de hoje:", iguais, "| cópia = ANTES do T18 (regressão):", velhos, "| diferente de ambos:", outros, "| faltando na cópia:", falta)
for n in lista_velhos[:200]:
    rel = "Assets/PipaVerse/Cenario/LowPoly_Predios/Glb/" + n; so = os.stat(os.path.join(ORIG, n))
    print("  VELHO", n, "carimbo registro:", web.get(rel), "original agora:", so.st_size, int(so.st_mtime), "cópia mtime:", int(os.stat(os.path.join(COP, n)).st_mtime))
for n in lista_outros[:30]: print("  OUTRO", n)
