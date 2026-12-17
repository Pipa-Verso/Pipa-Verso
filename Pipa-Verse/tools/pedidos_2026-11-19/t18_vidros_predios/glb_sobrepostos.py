# T18 (19/11/2026): conserto geral dos .glb low poly (O12G): toda face VERTICAL de atlas (LP_*_Atlas: janela, vitrine, porta)
# que está a menos de 2 cm NA FRENTE de uma parede paralela (outra primitiva do mesmo .glb) e a cobre, vai para mais longe:
#   LOD1 (versão de longe): +0,14 m (15 cm da parede);  LOD0: +0,05 m (6 cm; é a porta da cobertura, a 1 cm da casa de máquinas).
# Só muda números de POSITION (+ min/max) dentro do .glb: mesma estrutura, nomes e materiais (o Unity mantém os IDs).
# Uso: python -I glb_sobrepostos.py medir|aplicar
import json, struct, sys, os, shutil, glob
PASTA = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\LowPoly_Predios\Glb"
ANTES = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-19\t18_vidros_predios\antes\glb"
modo = sys.argv[1] if len(sys.argv) > 1 else "medir"

def ler(c):
    b = open(c, "rb").read(); jl = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + jl]); off = 20 + jl
    bl = struct.unpack("<I", b[off:off + 4])[0]; return j, bytearray(b[off + 8:off + 8 + bl])
def gravar(c, j, binario):
    js = json.dumps(j, separators=(",", ":")).encode("utf-8"); js += b" " * ((4 - len(js) % 4) % 4)
    bn = bytes(binario) + b"\0" * ((4 - len(binario) % 4) % 4); total = 28 + len(js) + len(bn)
    open(c, "wb").write(struct.pack("<III", 0x46546C67, 2, total) + struct.pack("<II", len(js), 0x4E4F534A) + js + struct.pack("<II", len(bn), 0x004E4942) + bn)
def acc(j, binario, ia):
    a = j["accessors"][ia]; bv = j["bufferViews"][a["bufferView"]]; base = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    if a["type"] == "VEC3": passo = bv.get("byteStride", 12); return [struct.unpack_from("<3f", binario, base + i * passo) for i in range(a["count"])], base, passo
    fmt = {5121: "B", 5123: "H", 5125: "I"}[a["componentType"]]; sz = struct.calcsize(fmt); passo = bv.get("byteStride", sz)
    return [struct.unpack_from("<" + fmt, binario, base + i * passo)[0] for i in range(a["count"])], base, passo
def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def cruz(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def tris(P, I):
    out = []
    for k in range(0, len(I) - 2, 3):
        a, b, c = P[I[k]], P[I[k + 1]], P[I[k + 2]]; cr = cruz(sub(b, a), sub(c, a)); m = dot(cr, cr) ** 0.5
        if m < 1e-8: continue
        n = (cr[0] / m, cr[1] / m, cr[2] / m); out.append((I[k], I[k + 1], I[k + 2], n, dot(n, a), (a, b, c)))
    return out
def caixa_plano(pts, n):
    u = (-n[2], 0.0, n[0]); return (min(dot(u, p) for p in pts), max(dot(u, p) for p in pts), min(p[1] for p in pts), max(p[1] for p in pts))

tot_arq = tot_tri = 0
for arq in sorted(glob.glob(os.path.join(PASTA, "*.glb"))):
    lod1 = arq.endswith("_LOD1.glb"); desl = 0.14 if lod1 else 0.05
    j, binario = ler(arq); mats = [m["name"] for m in j.get("materials", [])]
    for mesh in j["meshes"]:
        prims = mesh["primitives"]; dados = []
        for p in prims:
            P, pb, ps = acc(j, binario, p["attributes"]["POSITION"]); I, _, _ = acc(j, binario, p["indices"])
            dados.append((p, P, pb, ps, I, tris(P, I), mats[p["material"]] if p.get("material") is not None else ""))
        paredes = [t for d in dados if not d[6].endswith("_Atlas") for t in d[5] if abs(t[3][1]) < 0.3]
        for (p, P, pb, ps, I, T, mat) in dados:
            if not mat.endswith("_Atlas"): continue
            marcar = set(); manter = set()
            for (i0, i1, i2, n, d, pts) in T:
                if abs(n[1]) >= 0.3: manter.update((i0, i1, i2)); continue
                cx = caixa_plano(pts, n); achou = False
                for (_, _, _, nw, dw, pw) in paredes:
                    if dot(n, nw) < 0.999 or not (0.003 < d - dw < 0.02): continue
                    cw = caixa_plano(pw, n)
                    if cx[0] < cw[1] - 1e-3 and cw[0] < cx[1] - 1e-3 and cx[2] < cw[3] - 1e-3 and cw[2] < cx[3] - 1e-3: achou = True; break
                (marcar if achou else manter).update((i0, i1, i2))
            mover = marcar - manter
            if not marcar: continue
            tot_arq += 1; tot_tri += len(marcar)
            print(f"{os.path.basename(arq)} [{mat}]: {len(mover)} vértices de {len(marcar)} (+{desl} m)" + ("" if mover == marcar else f" — {len(marcar - mover)} vértices presos a faces que não mudam"))
            if modo != "aplicar": continue
            N, nb, ns = acc(j, binario, p["attributes"]["NORMAL"])
            for i in mover:
                x, y, z = P[i]; nx, ny, nz = N[i]; struct.pack_into("<3f", binario, pb + i * ps, x + nx * desl, y + ny * desl, z + nz * desl)
            P2, _, _ = acc(j, binario, p["attributes"]["POSITION"]); a = j["accessors"][p["attributes"]["POSITION"]]
            a["min"] = [min(q[k] for q in P2) for k in range(3)]; a["max"] = [max(q[k] for q in P2) for k in range(3)]
            os.makedirs(ANTES, exist_ok=True)
            if not os.path.exists(os.path.join(ANTES, os.path.basename(arq))): shutil.copy2(arq, ANTES)
    if modo == "aplicar":   # grava só se algo mudou neste arquivo
        _, b2 = ler(arq)
        if b2 != binario: gravar(arq, j, binario)
print(f"{modo}: {tot_arq} primitivas em .glb com face de atlas colada (<2 cm) na parede; {tot_tri} vértices")
