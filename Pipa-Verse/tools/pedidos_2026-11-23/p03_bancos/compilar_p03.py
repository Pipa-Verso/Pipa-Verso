"""P03 (24/11/2026): compila a seco, fora do Unity, os scripts da rodada do P03 contra o Assembly-CSharp de AGORA no disco
(csc do editor 6000.3.25f1 e a lista do Unity em Library/Bee, como o b19/provar.py do T26). Cada script de rs com os marcadores
já trocados como a rodada troca. Nada é gravado no projeto: tudo numa pasta temporária. Saída: compilacao_p03.txt."""
import os, sys, io, tempfile, datetime
B19 = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-22\t26_pipa_parede\b19"
sys.path.insert(0, B19)
import provar as P
AQ = os.path.dirname(os.path.abspath(__file__)); RS = r"D:\Pipa Verse\Pipa-Verse\tools\ue\rs"
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
c = tempfile.mkdtemp(prefix="p03_seco_")
def preparar(nome, trocas):
    s = io.open(os.path.join(RS, nome), encoding="utf-8").read()
    for a, b in trocas.items(): s = s.replace(a, b)
    out = os.path.join(c, nome); io.open(out, "w", encoding="utf-8").write(s); return out
pontos = io.open(os.path.join(AQ, "pontos_laje.txt"), encoding="utf-8").read().strip()
scripts = [
    preparar("p03_fotos_tipos.cs", {"@LISTA@": "Banco_027@Perto_13_1"}),
    preparar("p03_fotos_banco.cs", {"@LISTA@": "Banco_027@Perto_13_1|Banco_alameda_12@Perto_14_7"}),
    preparar("p03_fotos_pavilhao.cs", {"@PONTOS@": pontos}),
    preparar("p03_sonda.cs", {"@PASTA@": "x", "@MODO@": "bater", "@ALVO@": "Banco_027@610"}),
    preparar("p03_frestas_laje.cs", {"@MODO@": "medir"}),
    preparar("p03_frestas_limpar.cs", {"@MODO@": "medir"}),
    preparar("p03_fotos_laje.cs", {"@PONTOS@": pontos, "@NOME@": "antes"}),
    os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-22\t26_pipa_parede\b20", "t26_play_leve.cs"),
]
P.L("P03 — compilação a seco em %s (Assembly-CSharp do disco + %d scripts)" % (datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"), len(scripts)))
jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, {})
tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
for d_, _, fs_ in os.walk(P.SCR):
    if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
    for f_ in fs_:
        rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
        if f_.endswith(".cs") and rel.lower() not in tem: jogo.append('"%s"' % rel)
if P.csc("Assembly-CSharp (disco de agora)", jogo, c) == 0:
    ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
    ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
    ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
    for i, s in enumerate(scripts):
        P.csc(os.path.basename(s), ed + ['-out:"%s"' % os.path.join(c, "ed_%d.dll" % i), '"%s"' % s], c)
P.L("ERROS TOTAIS: %d" % P.RUIM[0])
io.open(os.path.join(AQ, "compilacao_p03.txt"), "w", encoding="utf-8").write("\n".join(P.SAI) + "\n")
