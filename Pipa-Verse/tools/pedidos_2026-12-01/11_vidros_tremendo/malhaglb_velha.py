# As cópias em PipaVerse-Web/Assets/WebGerado/MalhaGlb/<guid>_<localId>.asset (WebGlbNaoLegivelCenas) têm a geometria de HOJE
# ou a de ANTES do T18 (19/11)? Compara os vértices de cada cópia com o .glb do original e com o .glb guardado em antes/.
# Só lê. uso: python malhaglb_velha.py [filtro]
import json, struct, os, glob, re, sys
COP = r"D:\Pipa Verse\PipaVerse-Web\Assets"
ORIG = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\LowPoly_Predios\Glb"
ANT = [r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-19\t18_vidros_predios\antes\lod1_glb",
       r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-19\t18_vidros_predios\antes\glb"]
filtro = sys.argv[1] if len(sys.argv) > 1 else ""
FMT = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
def pos_glb(c):
    b = open(c, "rb").read(); jl = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + jl]); off = 20 + jl
    bl = struct.unpack("<I", b[off:off + 4])[0]; binario = b[off + 8:off + 8 + bl]; s = set()
    for m in j["meshes"]:
        for p in m["primitives"]:
            a = j["accessors"][p["attributes"]["POSITION"]]; bv = j["bufferViews"][a["bufferView"]]
            base = bv.get("byteOffset", 0) + a.get("byteOffset", 0); passo = bv.get("byteStride", 12)
            for i in range(a["count"]):
                x, y, z = struct.unpack_from("<3f", binario, base + i * passo); s.add((round(-x, 3), round(y, 3), round(z, 3)))
    return s
def pos_asset(c):
    t = open(c, encoding="utf-8", errors="ignore").read()
    vc = int(re.search(r"m_VertexCount: (\d+)", t).group(1))
    ch = re.findall(r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", t)
    stride0 = sum(FMT[int(f)] * (int(d) & 15) for s, o, f, d in ch if s == "0")
    hexd = re.search(r"_typelessdata: ([0-9a-f]*)", t).group(1); raw = bytes.fromhex(hexd); s = set()
    for i in range(vc):
        x, y, z = struct.unpack_from("<3f", raw, i * stride0); s.add((round(x, 3), round(y, 3), round(z, 3)))
    return s
res = {"hoje": 0, "antes_T18": 0, "indef": 0}; velhos = []
for meta in sorted(glob.glob(os.path.join(ORIG, "*.glb.meta"))):
    nome = os.path.basename(meta)[:-5]
    if filtro and filtro not in nome: continue
    g = re.search(r"^guid: (\w+)", open(meta).read(), re.M).group(1)
    copias = [c for c in glob.glob(os.path.join(COP, "WebGerado", "MalhaGlb", g + "_*.asset"))]
    if not copias: continue
    ant = [os.path.join(a, nome) for a in ANT if os.path.isfile(os.path.join(a, nome))]
    if not ant: continue  # o T18 não mexeu neste .glb
    ph = pos_glb(os.path.join(ORIG, nome)); pa = pos_glb(ant[0])
    so_h, so_a = ph - pa, pa - ph
    for c in copias:
        try: pc = pos_asset(c)
        except Exception as e: print("falhou", c, e); continue
        h, a = len(pc & so_h), len(pc & so_a)
        k = "hoje" if h > a else "antes_T18" if a > h else "indef"
        res[k] += 1
        if k != "hoje": velhos.append((nome, os.path.basename(c), h, a, len(pc)))
print(res)
for v in velhos[:80]: print("  ", v)
