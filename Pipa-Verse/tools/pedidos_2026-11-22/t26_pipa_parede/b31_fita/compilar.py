# -*- coding: utf-8 -*-
# T26 b31 — PROVA fora do Unity, tudo em CÓPIAS (pasta temporária nova a cada vez): nada é gravado no projeto nem em tools/ue; a trava
# real não é tocada. Recusa com tools/.PARAR_MEMORIA:
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar.py
# Usa as funções do b19/provar.py (csc do editor 6000.3.25f1 e a lista do Unity em Library/Bee). Grava b31_fita/compilacao.txt:
#  1. aplicar.py em cópia: sem argumento/--help/erro/dois modos -> código 2; dono.txt de outro dono -> recusado (3)
#  2. IDA E VOLTA: b31 -> lote -> fotos; compila Assembly-CSharp da cópia e, contra ele, o t26_teste.cs (0 erros); 2º --aplicar
#     recusado; desfaz fotos -> lote -> b31 e confere os md5 com os do projeto
import os, sys, io, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); PP = os.path.dirname(AQUI); B19 = os.path.join(PP, "b19")
sys.path.insert(0, B19)
import provar as P   # só funções e constantes; o main() dele não roda no import

B31 = os.path.join(AQUI, "aplicar.py"); LOTE = os.path.join(PP, "b20", "lote.py"); FOTOS = os.path.join(PP, "b23_fotos", "fotos.py")
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
L = P.L; confere = P.confere; T = "t26_teste.cs"; C = "CaudaFisica.cs"


def md5(p): return P.md5(p)


def main():
    L("T26 b31 — compilação e prova do aplicador (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    for n in sorted(P.ORIG): L("projeto: %s md5 %s" % (n, md5(P.ORIG[n])))
    L(""); L("1. aplicar.py em cópias")
    for a_ in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, o = P.py(B31, *a_); confere(r == 2, "aplicar.py %s -> código %d, só mostra o uso" % (" ".join(a_) or "(sem argumento)", r))
    c = P.copia()
    # ponto de partida do b31: CaudaFisica original e t26_teste d35f157f. Se o projeto estiver com outra rodada aplicada AGORA (o teste
    # muda durante as rodadas), a cópia recebe os dois arquivos de partida/ (guardados da rodada b28, md5 conferido) — só na cópia.
    for n, m_ in ((C, "f93e3085d8fc8dc0fdf36a1a0d1e83a5"), (T, "d35f157f31c65a0fb646fc325f1b2ffa")):
        if md5(os.path.join(c, n)) != m_:
            g_ = os.path.join(AQUI, "partida", n)
            confere(os.path.exists(g_) and md5(g_) == m_, "o projeto está com %s md5 %s (outra rodada aplicada agora): a cópia usa partida/%s (md5 %s)" % (n, md5(os.path.join(c, n)), n, m_))
            io.open(os.path.join(c, n), "wb").write(io.open(g_, "rb").read())
    m_ini = {n: md5(os.path.join(c, n)) for n in P.ORIG}; m0 = (md5(os.path.join(c, C)), md5(os.path.join(c, T)))
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("P05 — outra sessão — teste\n")
    r, o = P.py(B31, "--aplicar", "--copia", c)
    confere(r == 3 and (md5(os.path.join(c, C)), md5(os.path.join(c, T))) == m0, "dono.txt de outro dono: --aplicar RECUSADO (código %d), arquivos intactos" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("RODADA_b31 T26\n")

    L(""); L("2. IDA E VOLTA b31 -> lote -> fotos + COMPILAÇÃO fora do Unity (csc do editor 6000.3.25f1)")
    r5, o5 = P.py(B31, "--conferir", "--copia", c); r6, o6 = P.py(B31, "--aplicar", "--copia", c)
    m_dep = (md5(os.path.join(c, C)), md5(os.path.join(c, T)))
    confere(r5 == 0 and r6 == 0 and m_dep[0] != m0[0] and m_dep[1] != m0[1], "cópia %s, dono.txt \"RODADA_b31 T26\": --conferir %d; --aplicar %d -> CaudaFisica md5 %s (era %s), teste md5 %s (era %s)" % (c, r5, r6, m_dep[0], m0[0], m_dep[1], m0[1]))
    if r5 != 0 or r6 != 0: L("        " + (o5 + o6)[:1500])
    if r6 == 0:   # b31: o código novo existe FORA de comentário (o b28 compilou com a atribuição da vez dentro de um "//")
        import re
        sem = "\n".join(re.sub(r"//.*$", "", l_) for l_ in io.open(os.path.join(c, C), encoding="utf-8").read().split("\n"))
        for frase in ("orcamento = MED_POR_QUADRO;", "MedirPele(ch);", "orcamento--; custoMedidas++;", "ch.rUso[k] = Mathf.Min(ch.rMed[k], ch.largoK[k]);", "ch.apP[k] = h.point; ch.apN[k] = nS; ch.apOk[k] = cabe || lat;", "lat = Laterais(ch, k, h.point, nS, dP);",
                      "quer = !cabe && !baixo && !lat;", "ch.empurra[k] = emp;", "ch.p[k] += ch.empurra[k]; ch.prev[k] += ch.empurra[k]; ch.ok[k] = ch.p[k]; ch.empurra[k] = Vector3.zero;", "Mathf.Min(ch.finoRK[k], ESP_CABE)",
                      "ch.levAnt[k] = ch.levanta[k];", "ch.gid0 = lg.ini != null ? lg.ini[c] : 0; medida = lg;", "lg.vDe[g] = listas[g].ToArray();", "ch.rMed = new float[n];"):
            confere(sem.count(frase) == 1, "CaudaFisica sem os comentários: \"%s\" aparece %d vez (tem de ser 1)" % (frase, sem.count(frase)))
        semT = "\n".join(re.sub(r"//.*$", "", l_) for l_ in io.open(os.path.join(c, T), encoding="utf-8").read().split("\n"))
        for frase in ("cfF.PousoB31(", "CAMINHO NOVO NÃO AGIU", "pousoB31.Clear(); paredeB31.Clear();", "RESUMO b31 caminho novo"):
            confere(semT.count(frase) == 1, "t26_teste sem os comentários: \"%s\" aparece %d vez (tem de ser 1)" % (frase, semT.count(frase)))
    r7, o7 = P.py(B31, "--aplicar", "--copia", c)
    confere(r7 == 3 and (md5(os.path.join(c, C)), md5(os.path.join(c, T))) == m_dep, "2º --aplicar RECUSADO (código %d), arquivos intactos" % r7)
    os.remove(os.path.join(c, "dono.txt"))
    r3, o3 = P.py(LOTE, "--aplicar", "--copia", c); r4, o4 = P.py(FOTOS, "--aplicar", "--copia", c)
    confere(r3 == 0 and r4 == 0, "por cima do b31: b20/lote.py --aplicar (%d) -> b23_fotos/fotos.py --aplicar (%d); teste md5 %s" % (r3, r4, md5(os.path.join(c, T))))
    if r3 != 0 or r4 != 0: L("        " + (o3 + o4)[:1500])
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
        if P.csc("Assembly-CSharp [Pipa e PipaParede do projeto + CaudaFisica com b19 fita + b31]", jogo, c) == 0:
            ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
            ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
            ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
            P.csc("t26_teste.cs [b19 fita + b31%s]" % (" + lote + fotos" if r3 == 0 and r4 == 0 else " (SEM lote/fotos: não aplicaram)"), ed + ['-out:"%s"' % os.path.join(c, "ed_0.dll"), '"%s"' % os.path.join(c, T)], c)
    d4, _ = (P.py(FOTOS, "--desfazer", "--copia", c) if r4 == 0 else (0, "")); d3, _ = (P.py(LOTE, "--desfazer", "--copia", c) if r3 == 0 else (0, ""))
    confere(d4 == 0 and d3 == 0 and (md5(os.path.join(c, C)), md5(os.path.join(c, T))) == m_dep, "desfazer fotos (%d) -> lote (%d): CaudaFisica e teste com o md5 do b31" % (d4, d3))
    d1, o1 = P.py(B31, "--desfazer", "--copia", c)
    confere(d1 == 0, "desfazer b31 (%d)" % d1)
    if d1 != 0: L("        " + o1[:900])
    for n in sorted(P.ORIG):
        m = md5(os.path.join(c, n)); confere(m == m_ini[n], "%s de volta: md5 %s = o do começo da cópia%s" % (n, m, "" if m == md5(P.ORIG[n]) else " (o projeto AGORA tem %s: outra rodada aplicada)" % md5(P.ORIG[n])))
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()
