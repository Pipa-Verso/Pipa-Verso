# Item 9 — conferência por cálculo (fora do Play): roda o MESMO medidor da análise (medir_faixas.py) sobre a malha nova.
# Uso: python verificar.py bin   -> mede saida/novo/l09_branca.bin (antes de aplicar)
#      python verificar.py asset -> mede o .asset gravado no projeto (depois de aplicar)
# Saída: verificar_<modo>.txt (mesmo formato do medir_faixas.txt) e resumo no fim.
import os, sys, struct, numpy as np, json
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua")
import malha_unity as MU
modo = sys.argv[1]
ler_orig = MU.ler
def ler_bin(caminho):
    if "R1_MalhaViaria_Sinalizacao_branca" not in caminho or modo != "bin": return ler_orig(caminho)
    f = open(os.path.join(AQUI, "saida", "novo", "l09_branca.bin"), "rb")
    nv, nf = struct.unpack("<ii", f.read(8)); A = np.frombuffer(f.read(nv * nf * 4), np.float32).reshape(nv, nf)
    ns = struct.unpack("<i", f.read(4))[0]; idx = []; subs = []; fb = 0
    for _ in range(ns):
        c = struct.unpack("<i", f.read(4))[0]; a = np.frombuffer(f.read(c * 4), np.int32).astype(np.int64)
        subs.append(dict(firstByte=fb * 4, indexCount=c, baseVertex=0, firstVertex=0, vertexCount=nv)); idx.append(a); fb += c
    return dict(idx=np.concatenate(idx), fmt=1, pos=A[:, :3].copy(), nv=nv, stride=nf * 4, subs=subs)
MU.ler = ler_bin
src = open(os.path.join(AQUI, "medir_faixas.py"), encoding="utf-8").read()
src = src.replace('"medir_faixas.txt"', '"verificar_%s.txt"' % modo).replace('"medir_faixas.json"', '"verificar_%s.json"' % modo)
src = src.replace("objs = json.load(open(os.path.join(AQUI, \"cena_faixas.json\"), encoding=\"utf-8\"))",
                  "objs = [o for o in json.load(open(os.path.join(AQUI, \"cena_faixas.json\"), encoding=\"utf-8\")) if o[\"malha\"].startswith(\"R1\")]")
assert "verificar_" in src and 'startswith("R1")]' in src
g = {"__file__": os.path.join(AQUI, "medir_faixas.py"), "__name__": "__main__"}
exec(compile(src, "medir_faixas.py", "exec"), g)
R1 = g["R1"]
curtas = [x for x in R1 if x["atravessa_m"] < x["larg_rua"] - 1.5 and x["dist_eixo"] < 6]
print("RESUMO %s: faixas=%d | >1°=%d | >3°=%d | centro >0,2 m do eixo=%d | curtas=%d" % (modo, len(R1), sum(x["ang_rua"] > 1 for x in R1),
      sum(x["ang_rua"] > 3 for x in R1), sum(x["dist_eixo"] > 0.2 for x in R1), len(curtas)))
for x in sorted(R1, key=lambda x: -x["ang_rua"])[:15]:
    if x["ang_rua"] > 1 or x["dist_eixo"] > 0.2: print("  ", x)
