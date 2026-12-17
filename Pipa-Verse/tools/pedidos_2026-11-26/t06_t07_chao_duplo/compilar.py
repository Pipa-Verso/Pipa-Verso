# T06/T07: compila a seco t06_aplicar.cs e t06_desfazer.cs com o csc do editor 6000.3.25f1 e as referências do Assembly-CSharp-Editor
# (lista do Unity em Library/Bee), cada um sozinho (são scripts do rs.sh, classe Script). Nada gravado no projeto. Saída: compilacao.txt
import os, sys, io, tempfile, datetime
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-22\t26_pipa_parede\b19")
import provar as P
AQUI = os.path.dirname(os.path.abspath(__file__))
if os.path.exists(P.PARAR): print("RECUSADO: .PARAR_MEMORIA"); sys.exit(4)
c = tempfile.mkdtemp(prefix="t06c_")
P.L("T06/T07 compilação a seco em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and not l.startswith("-out:")]
for n in ("t06_aplicar.cs", "t06_desfazer.cs"):
    P.csc(n, ed + ['-out:"%s"' % os.path.join(c, n + ".dll"), '"%s"' % os.path.join(AQUI, n)], c)
io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8").write("\n".join(P.SAI) + "\n")
print("\n".join(P.SAI)); sys.exit(1 if P.RUIM[0] else 0)
