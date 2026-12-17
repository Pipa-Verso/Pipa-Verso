# -*- coding: utf-8 -*-
# T26 b25 — PROVA fora do Unity, tudo em CÓPIAS (pasta temporária nova a cada vez): nada é gravado no projeto nem em tools/ue, a trava
# real não é tocada. Recusa com tools/.PARAR_MEMORIA:
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar.py
# Usa as funções do b19/provar.py (csc do editor 6000.3.25f1 e a lista do Unity em Library/Bee). Grava b25_fita/compilacao.txt:
#  1. aplicar.py em cópia: sem argumento/--help -> código 2; sem o b19 fita -> recusado; dono.txt de outro dono -> recusado
#  2. IDA E VOLTA: b19 laco,fita -> corpo -> lote -> fotos -> b25; compila Assembly-CSharp da cópia e, contra ele, o t26_teste.cs
#     (0 erros); 2º --aplicar recusado; desfaz b25 -> fotos -> lote -> corpo -> b19 e confere os md5 com os do projeto
import os, sys, io, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); PP = os.path.dirname(AQUI); B19 = os.path.join(PP, "b19")
sys.path.insert(0, B19)
import provar as P   # só funções e constantes; o main() dele não roda no import

B25 = os.path.join(AQUI, "aplicar.py"); LOTE = os.path.join(PP, "b20", "lote.py"); FOTOS = os.path.join(PP, "b23_fotos", "fotos.py")
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
L = P.L; confere = P.confere; T = "t26_teste.cs"; C = "CaudaFisica.cs"


def md5(p): return P.md5(p)


def main():
    L("T26 b25 — compilação e prova do diagnóstico por osso (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    for n in sorted(P.ORIG): L("projeto: %s md5 %s" % (n, md5(P.ORIG[n])))
    L(""); L("1. aplicar.py em cópias")
    for a_ in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, o = P.py(B25, *a_); confere(r == 2, "aplicar.py %s -> código %d, só mostra o uso" % (" ".join(a_) or "(sem argumento)", r))
    c = P.copia(); m0 = (md5(os.path.join(c, C)), md5(os.path.join(c, T)))
    r, o = P.py(B25, "--aplicar", "--copia", c)
    confere(r != 0 and (md5(os.path.join(c, C)), md5(os.path.join(c, T))) == m0, "sobre o código ATUAL (sem o b19 fita): --aplicar RECUSADO (código %d), arquivos intactos" % r)

    L(""); L("2. IDA E VOLTA dos 5 patches + COMPILAÇÃO fora do Unity (csc do editor 6000.3.25f1)")
    c = P.copia(); m_ini = {n: md5(os.path.join(c, n)) for n in P.ORIG}
    r1, _ = P.py(P.APL, "--aplicar", "--partes", "laco,fita", "--copia", c); r2, _ = P.py(P.CORPO, "--aplicar", "--copia", c)
    r3, _ = P.py(LOTE, "--aplicar", "--copia", c); r4, _ = P.py(FOTOS, "--aplicar", "--copia", c)
    m_antes = (md5(os.path.join(c, C)), md5(os.path.join(c, T)))
    confere(r1 == 0 and r2 == 0 and r3 == 0 and r4 == 0, "cópia %s: b19 laco,fita (%d) -> corpo (%d) -> lote (%d) -> fotos (%d); CaudaFisica md5 %s, teste md5 %s" % (c, r1, r2, r3, r4, m_antes[0], m_antes[1]))
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("P05 — outra sessão — teste\n")
    r, o = P.py(B25, "--aplicar", "--copia", c)
    confere(r == 3 and (md5(os.path.join(c, C)), md5(os.path.join(c, T))) == m_antes, "dono.txt de outro dono: --aplicar RECUSADO (código %d), arquivos intactos" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("RODADA_b25 T26\n")
    r5, o5 = P.py(B25, "--conferir", "--copia", c); r6, o6 = P.py(B25, "--aplicar", "--copia", c)
    m_dep = (md5(os.path.join(c, C)), md5(os.path.join(c, T)))
    confere(r5 == 0 and r6 == 0 and m_dep[0] != m_antes[0] and m_dep[1] != m_antes[1], "b25 com dono.txt \"RODADA_b25 T26\": --conferir %d; --aplicar %d -> CaudaFisica md5 %s, teste md5 %s" % (r5, r6, m_dep[0], m_dep[1]))
    if r5 != 0 or r6 != 0: L("        " + (o5 + o6)[:900])
    r7, _ = P.py(B25, "--aplicar", "--copia", c)
    confere(r7 == 3 and (md5(os.path.join(c, C)), md5(os.path.join(c, T))) == m_dep, "2º --aplicar RECUSADO (código %d), arquivos intactos" % r7)
    if r6 == 0:
        troca = {"Assets/PipaVerse/Scripts/Pipa.cs": "Pipa.cs", "Assets/PipaVerse/Scripts/PipaParede.cs": "PipaParede.cs", "Assets/PipaVerse/Scripts/CaudaFisica.cs": "CaudaFisica.cs"}
        jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca)
        tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
        for d_, _, fs_ in os.walk(P.SCR):      # .cs novo no disco que a lista do Unity ainda não tem (outra sessão)
            if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
            for f_ in fs_:
                rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
                if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
        L("  Assembly-CSharp: %d arquivos .cs" % sum(1 for l in jogo if l.endswith('.cs"')))
        if P.csc("Assembly-CSharp [b19 laco,fita + corpo + b25 DiagOssos]", jogo, c) == 0:
            ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
            ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
            ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
            P.csc("t26_teste.cs [b19 laco,fita + lote + fotos + b25]", ed + ['-out:"%s"' % os.path.join(c, "ed_0.dll"), '"%s"' % os.path.join(c, T)], c)
    d5, o5 = P.py(B25, "--desfazer", "--copia", c)
    confere(d5 == 0 and (md5(os.path.join(c, C)), md5(os.path.join(c, T))) == m_antes, "desfazer b25 (%d): CaudaFisica e teste com o md5 de antes do b25" % d5)
    os.remove(os.path.join(c, "dono.txt"))
    d4, _ = P.py(FOTOS, "--desfazer", "--copia", c); d3, _ = P.py(LOTE, "--desfazer", "--copia", c)
    d2, _ = P.py(P.CORPO, "--desfazer", "--copia", c); d1, _ = P.py(P.APL, "--desfazer", "--partes", "laco,fita", "--copia", c)
    confere(d4 == 0 and d3 == 0 and d2 == 0 and d1 == 0, "desfazer o resto na ordem inversa: fotos (%d) -> lote (%d) -> corpo (%d) -> b19 (%d)" % (d4, d3, d2, d1))
    for n in sorted(P.ORIG):
        m = md5(os.path.join(c, n)); confere(m == m_ini[n] and m == md5(P.ORIG[n]), "%s de volta: md5 %s %s" % (n, m, "= o do projeto" if m == md5(P.ORIG[n]) else "DIFERENTE do projeto (%s)" % md5(P.ORIG[n])))
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()
