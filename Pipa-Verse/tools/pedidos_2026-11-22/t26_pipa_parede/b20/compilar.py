# -*- coding: utf-8 -*-
# T26 b20 — PROVA fora do Unity, tudo em CÓPIAS (pasta temporária nova a cada vez): nada é gravado no projeto nem em tools/ue, a trava
# real não é tocada, nenhuma cena é aberta. Recusa com tools/.PARAR_MEMORIA:
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar.py
# Usa as funções do b19/provar.py (mesmo csc do editor 6000.3.25f1 e a lista do Unity em Library/Bee). Faz, e grava em b20/compilacao.txt:
#  0. gera t26_guarnicoes_colisor_contar.cs (cópia do _desfazer.cs com MODO = "conferir")
#  1. lote.py em cópia: sem argumento/--help -> código 2; --conferir; --aplicar -> --desfazer -> md5 igual (sobre o teste ATUAL e sobre o
#     teste com o b19 laco,fita); recusa com dono.txt de outro dono (código 3, arquivo intacto)
#  2. compila: Assembly-CSharp da cópia com b19 laco,fita + corpo; contra ele o t26_teste.cs com b19 + LOTE e os scripts de editor:
#     b20 (_desfazer, _contar, t26_memoria_play, t26_play_leve) e os dois do b19 (_desfazer e _desfazer_aplicar), 0 erros cada
import os, sys, io, shutil, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); B19 = os.path.join(os.path.dirname(AQUI), "b19")
sys.path.insert(0, B19)
import provar as P   # só funções e constantes; o main() dele não roda no import

LOTE = os.path.join(AQUI, "lote.py")
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
L = P.L; confere = P.confere
T = "t26_teste.cs"


def md5(p): return P.md5(p)


def main():
    L("T26 b20 — compilação e prova do lote (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    g1 = os.path.join(AQUI, "t26_guarnicoes_colisor_desfazer.cs"); g2 = os.path.join(AQUI, "t26_guarnicoes_colisor_contar.cs")
    s = io.open(g1, encoding="utf-8").read(); a = 'const string MODO = "desfazer";'
    assert s.count(a) == 1
    io.open(g2, "w", encoding="utf-8", newline="\n").write(s.replace(a, 'const string MODO = "conferir";'))
    L("0. gerado t26_guarnicoes_colisor_contar.cs (MODO = \"conferir\": só conta, não exige trava, nada gravado)")
    L(""); L("1. LOTE (lote.py) em cópias")
    for a_ in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, o = P.py(LOTE, *a_); confere(r == 2, "lote.py %s -> código %d, só mostra o uso" % (" ".join(a_) or "(sem argumento)", r))
    for rotulo, b19 in (("teste ATUAL", False), ("teste com b19 laco,fita", True)):
        c = P.copia()
        if b19: r0, _ = P.py(P.APL, "--aplicar", "--partes", "laco,fita", "--copia", c); confere(r0 == 0, "b19 laco,fita na cópia (código %d)" % r0)
        m0 = md5(os.path.join(c, T))
        r1, o1 = P.py(LOTE, "--conferir", "--copia", c); r2, o2 = P.py(LOTE, "--aplicar", "--copia", c); m1 = md5(os.path.join(c, T))
        r3, o3 = P.py(LOTE, "--aplicar", "--copia", c); r4, o4 = P.py(LOTE, "--desfazer", "--copia", c); m2 = md5(os.path.join(c, T))
        confere(r1 == 0 and r2 == 0 and m1 != m0 and r3 == 3 and r4 == 0 and m2 == m0,
                "%s (md5 %s): --conferir %d; --aplicar %d (md5 %s); 2º --aplicar recusado (código %d); --desfazer %d -> md5 %s" % (rotulo, m0[:8], r1, r2, m1[:8], r3, r4, "IGUAL ao de antes" if m2 == m0 else "DIFERENTE"))
        if r1 != 0: L("        " + o1[:600])
    c = P.copia(); io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("P05 — outra sessão — teste\n"); m0 = md5(os.path.join(c, T))
    r, o = P.py(LOTE, "--aplicar", "--copia", c)
    confere(r == 3 and md5(os.path.join(c, T)) == m0, "dono.txt de outro dono: --aplicar RECUSADO (código %d), arquivo intacto" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("T26 — teste\n"); r, o = P.py(LOTE, "--aplicar", "--copia", c)
    confere(r == 0 and md5(os.path.join(c, T)) != m0, "dono.txt com T26: --aplicar aceito (código %d)" % r)
    L(""); L("2. COMPILAÇÃO fora do Unity (csc do editor 6000.3.25f1): b19 laco,fita + corpo + LOTE")
    c = P.copia(); r1, _ = P.py(P.APL, "--aplicar", "--partes", "laco,fita", "--copia", c); r2, _ = P.py(P.CORPO, "--aplicar", "--copia", c); r3, o3 = P.py(LOTE, "--aplicar", "--copia", c)
    confere(r1 == 0 and r2 == 0 and r3 == 0, "cópia %s: b19 laco,fita (%d) + corpo (%d) + lote (%d); t26_teste.cs md5 %s" % (c, r1, r2, r3, md5(os.path.join(c, T))))
    if r1 == 0 and r2 == 0 and r3 == 0:
        troca = {"Assets/PipaVerse/Scripts/Pipa.cs": "Pipa.cs", "Assets/PipaVerse/Scripts/PipaParede.cs": "PipaParede.cs", "Assets/PipaVerse/Scripts/CaudaFisica.cs": "CaudaFisica.cs"}
        jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca)
        tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
        for d_, _, fs_ in os.walk(P.SCR):      # .cs novo no disco que a lista do Unity ainda não tem (outra sessão)
            if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
            for f_ in fs_:
                rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
                if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
        L("  Assembly-CSharp: %d arquivos .cs" % sum(1 for l in jogo if l.endswith('.cs"')))
        if P.csc("Assembly-CSharp [b19 laco,fita + corpo]", jogo, c) == 0:
            ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
            ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
            ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
            alvos = [("t26_teste.cs [b19 laco,fita + LOTE]", os.path.join(c, T))]
            alvos += [("b20 " + n, os.path.join(AQUI, n)) for n in ("t26_guarnicoes_colisor_desfazer.cs", "t26_guarnicoes_colisor_contar.cs", "t26_memoria_play.cs", "t26_play_leve.cs")]
            alvos += [("b19 " + n, os.path.join(B19, n)) for n in ("t26_guarnicoes_colisor_desfazer.cs", "t26_guarnicoes_colisor_desfazer_aplicar.cs")]
            for i, (nome, arq) in enumerate(alvos):
                P.csc(nome, ed + ['-out:"%s"' % os.path.join(c, "ed_%d.dll" % i), '"%s"' % arq], c)
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()
