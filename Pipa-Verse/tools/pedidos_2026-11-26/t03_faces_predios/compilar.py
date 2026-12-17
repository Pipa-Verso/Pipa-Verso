# Compila a seco (csc do editor 6000.3.25f1, referências do Assembly-CSharp-Editor do Library/Bee) as cópias com guarda dos
# scripts de recorte T18 (geradores/*.cs), cada uma sozinha (são scripts do rs.sh: classe Script). Nada vai para o projeto.
# Uso (com a trava de compilação): [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
import os, sys, tempfile
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-22\t26_pipa_parede\b19")
import provar as P
AQUI = os.path.dirname(os.path.abspath(__file__))
c = tempfile.mkdtemp(prefix="t03_csc_")
ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and not l.startswith("-out:") and "Assembly-CSharp.ref.dll" not in l]
ed = [l for l in ed if "Assembly-CSharp.dll" not in l] + ['-r:"%s"' % os.path.join(P.P, r"Library\ScriptAssemblies\Assembly-CSharp.dll")]
tot = 0
for f in sorted(os.listdir(os.path.join(AQUI, "geradores"))):
    if not f.endswith(".cs"): continue
    linhas = ed + ['-out:"%s"' % os.path.join(c, f + ".dll"), '"%s"' % os.path.join(AQUI, "geradores", f)]
    n = P.csc(f, linhas, c); tot += max(n, 0) if n >= 0 else 1
print("\n".join(P.SAI)); print("TOTAL de erros:", tot)
