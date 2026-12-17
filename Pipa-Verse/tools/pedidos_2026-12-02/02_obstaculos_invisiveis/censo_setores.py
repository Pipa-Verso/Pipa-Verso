# Censo dos colisores sem desenho em TODAS as cenas de setor de uma pasta (Perto_*.unity): roda indice.py + censo.py em cada.
# Uso: python censo_setores.py <pasta_setores> <saida.tsv>
import sys, os, glob, subprocess, tempfile
S = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/10_colisao_fantasma/scripts/indice.py"
C = os.path.join(os.path.dirname(os.path.abspath(__file__)), "censo.py")
tmp = tempfile.mkdtemp()
out = open(sys.argv[2], "w", encoding="utf-8"); tot = {}
for f in sorted(glob.glob(os.path.join(sys.argv[1], "Perto_*.unity"))):
    nome = os.path.splitext(os.path.basename(f))[0]
    pk = os.path.join(tmp, nome + ".pkl"); ts = os.path.join(tmp, nome + ".tsv")
    subprocess.run([sys.executable, S, f, pk], capture_output=True)
    r = subprocess.run([sys.executable, C, pk, ts], capture_output=True, text=True, encoding="utf-8")
    for l in open(ts, encoding="utf-8").readlines()[1:]:
        out.write(nome + "\t" + l); k = l.split("\t")[0]; tot[k] = tot.get(k, 0) + 1
    os.remove(pk); os.remove(ts)
print(tot)
