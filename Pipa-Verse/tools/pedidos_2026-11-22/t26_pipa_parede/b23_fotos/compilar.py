# -*- coding: utf-8 -*-
# T26 b23 — PROVA fora do Unity, tudo em CÓPIAS (pasta temporária nova a cada vez): nada é gravado no projeto nem em tools/ue, a trava
# real não é tocada, nenhuma cena é aberta. Recusa com tools/.PARAR_MEMORIA:
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar.py
# Usa as funções do b19/provar.py (mesmo csc do editor 6000.3.25f1 e a lista do Unity em Library/Bee). Grava b23_fotos/compilacao.txt:
#  1. fotos.py em cópia: sem argumento/--help -> código 2; sobre o teste ATUAL e sobre o teste com b19 + lote: --conferir, --aplicar,
#     2º --aplicar recusado, --desfazer -> md5 igual; dono.txt de outro dono -> recusado (código 3, arquivo intacto)
#  2. IDA E VOLTA dos 4: b19 laco,fita -> b19_corpo -> lote -> fotos; compila Assembly-CSharp da cópia e, contra ele, o t26_teste.cs
#     com os 4 (0 erros); desfaz fotos -> lote -> b19_corpo -> b19 e confere os md5 dos 4 arquivos com os do projeto
import os, sys, io, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); PP = os.path.dirname(AQUI); B19 = os.path.join(PP, "b19")
sys.path.insert(0, B19)
import provar as P   # só funções e constantes; o main() dele não roda no import

FOTOS = os.path.join(AQUI, "fotos.py"); LOTE = os.path.join(PP, "b20", "lote.py")
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
L = P.L; confere = P.confere; T = "t26_teste.cs"; MD5_TESTE = "f41e98c6263c2edd53b96252012dd7f0"


def md5(p): return P.md5(p)


def main():
    L("T26 b23 — compilação e prova das fotos/setores (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    L("teste do projeto (tools/ue/rs/t26_teste.cs) md5 %s (%s)" % (md5(P.ORIG[T]), "o original esperado" if md5(P.ORIG[T]) == MD5_TESTE else "DIFERENTE de " + MD5_TESTE))
    L(""); L("1. FOTOS (fotos.py) em cópias")
    for a_ in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, o = P.py(FOTOS, *a_); confere(r == 2, "fotos.py %s -> código %d, só mostra o uso" % (" ".join(a_) or "(sem argumento)", r))
    for rotulo, pilha in (("teste ATUAL", False), ("teste com b19 laco,fita + lote", True)):
        c = P.copia()
        if pilha:
            r0, _ = P.py(P.APL, "--aplicar", "--partes", "laco,fita", "--copia", c); r00, _ = P.py(LOTE, "--aplicar", "--copia", c)
            confere(r0 == 0 and r00 == 0, "b19 laco,fita (%d) + lote (%d) na cópia" % (r0, r00))
        m0 = md5(os.path.join(c, T))
        r1, o1 = P.py(FOTOS, "--conferir", "--copia", c); r2, o2 = P.py(FOTOS, "--aplicar", "--copia", c); m1 = md5(os.path.join(c, T))
        r3, o3 = P.py(FOTOS, "--aplicar", "--copia", c); r4, o4 = P.py(FOTOS, "--desfazer", "--copia", c); m2 = md5(os.path.join(c, T))
        confere(r1 == 0 and r2 == 0 and m1 != m0 and r3 == 3 and r4 == 0 and m2 == m0,
                "%s (md5 %s): --conferir %d; --aplicar %d (md5 %s); 2º --aplicar recusado (código %d); --desfazer %d -> md5 %s" % (rotulo, m0[:8], r1, r2, m1, r3, r4, "IGUAL ao de antes" if m2 == m0 else "DIFERENTE"))
        if r1 != 0: L("        " + o1[:600])
    c = P.copia(); io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("P05 — outra sessão — teste\n"); m0 = md5(os.path.join(c, T))
    r, o = P.py(FOTOS, "--aplicar", "--copia", c)
    confere(r == 3 and md5(os.path.join(c, T)) == m0, "dono.txt de outro dono: --aplicar RECUSADO (código %d), arquivo intacto" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("RODADA_b21 T23 T26\n"); r, o = P.py(FOTOS, "--aplicar", "--copia", c)
    confere(r == 0 and md5(os.path.join(c, T)) != m0, "dono.txt \"RODADA_b21 T23 T26\": --aplicar aceito (código %d)" % r)

    L(""); L("2. IDA E VOLTA dos 4 patches + COMPILAÇÃO fora do Unity (csc do editor 6000.3.25f1)")
    c = P.copia(); m_ini = {n: md5(os.path.join(c, n)) for n in P.ORIG}
    r1, _ = P.py(P.APL, "--aplicar", "--partes", "laco,fita", "--copia", c); r2, _ = P.py(P.CORPO, "--aplicar", "--copia", c)
    r3, _ = P.py(LOTE, "--aplicar", "--copia", c); m_lote = md5(os.path.join(c, T)); r4, o4 = P.py(FOTOS, "--aplicar", "--copia", c); m_fotos = md5(os.path.join(c, T))
    confere(r1 == 0 and r2 == 0 and r3 == 0 and r4 == 0, "cópia %s: b19 laco,fita (%d) -> corpo (%d) -> lote (%d; teste md5 %s) -> fotos (%d; teste md5 %s)" % (c, r1, r2, r3, m_lote, r4, m_fotos))
    if r4 != 0: L("        " + o4[:600])
    if r1 == 0 and r2 == 0 and r3 == 0 and r4 == 0:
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
            P.csc("t26_teste.cs [b19 laco,fita + LOTE + FOTOS]", ed + ['-out:"%s"' % os.path.join(c, "ed_0.dll"), '"%s"' % os.path.join(c, T)], c)
    d4, o4 = P.py(FOTOS, "--desfazer", "--copia", c); d3, o3 = P.py(LOTE, "--desfazer", "--copia", c)
    d2, o2 = P.py(P.CORPO, "--desfazer", "--copia", c); d1, o1 = P.py(P.APL, "--desfazer", "--partes", "laco,fita", "--copia", c)
    confere(d4 == 0 and d3 == 0 and d2 == 0 and d1 == 0, "desfazer na ordem inversa: fotos (%d) -> lote (%d) -> corpo (%d) -> b19 (%d)" % (d4, d3, d2, d1))
    for n in sorted(P.ORIG):
        m = md5(os.path.join(c, n)); confere(m == m_ini[n] and m == md5(P.ORIG[n]), "%s de volta: md5 %s %s" % (n, m, "= o do projeto" if m == md5(P.ORIG[n]) else "DIFERENTE do projeto (%s)" % md5(P.ORIG[n])))
    confere(md5(os.path.join(c, T)) == MD5_TESTE, "t26_teste.cs de volta = %s (o original)" % MD5_TESTE)
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()
