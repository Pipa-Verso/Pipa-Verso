# -*- coding: utf-8 -*-
# T26 b21 — prova fora do Unity, em cópias: laco + corpo + lote + fotos (sem a fita) e conferência de laco,fita (md5 do teste inalterado)
import os, sys, io, datetime
PP = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-22\t26_pipa_parede"; sys.path.insert(0, os.path.join(PP, "b19"))
import provar as P
FOTOS = os.path.join(PP, "b23_fotos", "fotos.py"); LOTE = os.path.join(PP, "b20", "lote.py")
if os.path.exists(P.PARAR): print("RECUSADO: .PARAR_MEMORIA"); sys.exit(4)
L = P.L; confere = P.confere; T = "t26_teste.cs"; md5 = P.md5
ESP = {"Pipa.cs": "0ba02eacba5d93877cc348c128f3c556", "CaudaFisica.cs": "f93e3085d8fc8dc0fdf36a1a0d1e83a5", "PipaParede.cs": "c0c8a6af70e77946194fe64cfb4081a5", T: "f41e98c6263c2edd53b96252012dd7f0"}
L("T26 b21 — laco + corpo + lote + fotos em cópia, %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
for n in sorted(ESP): confere(md5(P.ORIG[n]) == ESP[n], "projeto %s md5 %s" % (n, md5(P.ORIG[n])))
for partes, compila in (("laco,fita", False), ("laco", True)):
    L(""); L("PARTES %s" % partes)
    c = P.copia()
    r1, o1 = P.py(P.APL, "--aplicar", "--partes", partes, "--copia", c); m_b19 = md5(os.path.join(c, T)); r2, o2 = P.py(P.CORPO, "--aplicar", "--copia", c)
    k3, ok3 = P.py(LOTE, "--conferir", "--copia", c); r3, o3 = P.py(LOTE, "--aplicar", "--copia", c); m_lote = md5(os.path.join(c, T))
    k4, ok4 = P.py(FOTOS, "--conferir", "--copia", c); r4, o4 = P.py(FOTOS, "--aplicar", "--copia", c); m_fotos = md5(os.path.join(c, T))
    confere(r1 == 0 and r2 == 0 and r3 == 0 and r4 == 0 and k3 == 0 and k4 == 0, "cópia %s: b19 %s (%d; teste %s) -> corpo (%d) -> lote (conferir %d, aplicar %d; teste %s) -> fotos (conferir %d, aplicar %d; teste %s)" % (c, partes, r1, m_b19, r2, k3, r3, m_lote, k4, r4, m_fotos))
    for r, o in ((r1, o1), (r2, o2), (k3, ok3), (r3, o3), (k4, ok4), (r4, o4)):
        if r != 0: L("        " + o[:900])
    if partes == "laco,fita": confere(m_fotos == "b4cbcf3758e4e5fa34376bee6f328047", "teste laco,fita + lote + fotos = b4cbcf3758e4e5fa34376bee6f328047 (o da rodada das 22:19)")
    else: confere(md5(os.path.join(c, "CaudaFisica.cs")) == ESP["CaudaFisica.cs"], "CaudaFisica.cs NÃO tocado pela parte laco (md5 %s)" % md5(os.path.join(c, "CaudaFisica.cs")))
    for n in sorted(ESP): L("        aplicado: %s md5 %s%s" % (n, md5(os.path.join(c, n)), " (= original)" if md5(os.path.join(c, n)) == ESP[n] else ""))
    if compila and r1 == 0 and r2 == 0 and r3 == 0 and r4 == 0:
        troca = {"Assets/PipaVerse/Scripts/Pipa.cs": "Pipa.cs", "Assets/PipaVerse/Scripts/PipaParede.cs": "PipaParede.cs"}   # CaudaFisica.cs = o ORIGINAL do projeto
        jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca)
        tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
        for d_, _, fs_ in os.walk(P.SCR):
            if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
            for f_ in fs_:
                rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
                if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
        L("  Assembly-CSharp: %d arquivos .cs" % sum(1 for l in jogo if l.endswith('.cs"')))
        if P.csc("Assembly-CSharp [b19 laco + corpo, CaudaFisica original]", jogo, c) == 0:
            ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
            ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
            ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
            P.csc("t26_teste.cs [b19 laco + LOTE + FOTOS]", ed + ['-out:"%s"' % os.path.join(c, "ed_0.dll"), '"%s"' % os.path.join(c, T)], c)
    d4, _ = P.py(FOTOS, "--desfazer", "--copia", c); d3, _ = P.py(LOTE, "--desfazer", "--copia", c); d2, _ = P.py(P.CORPO, "--desfazer", "--copia", c); d1, x1 = P.py(P.APL, "--desfazer", "--partes", partes, "--copia", c)
    confere(d4 == 0 and d3 == 0 and d2 == 0 and d1 == 0, "desfazer na ordem inversa: fotos (%d) -> lote (%d) -> corpo (%d) -> b19 %s (%d)" % (d4, d3, d2, partes, d1))
    for n in sorted(ESP): confere(md5(os.path.join(c, n)) == ESP[n], "%s de volta: md5 %s" % (n, md5(os.path.join(c, n))))
L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
io.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "compilacao_laco_b24.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
sys.exit(1 if P.RUIM[0] else 0)
