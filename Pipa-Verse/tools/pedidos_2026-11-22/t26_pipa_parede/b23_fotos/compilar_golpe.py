# -*- coding: utf-8 -*-
# T26 b23 — etapa E da rodada_b21 (1º golpe do T23, novo5): PROVA fora do Unity, em CÓPIA (pasta temporária nova): aplica o novo5 com
# --copia, compila o Assembly-CSharp com CorpoLuta.cs/ReacaoNpc.cs da cópia e, contra ele, o t23_chao_diag.cs da cópia; desfaz e
# confere os md5 com os do projeto. Nada é gravado no projeto nem em tools/ue. Recusa com tools/.PARAR_MEMORIA:
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar_golpe.py      -> b23_fotos/compilacao_golpe.txt
import os, sys, io, shutil, tempfile, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); PP = os.path.dirname(AQUI)
sys.path.insert(0, os.path.join(PP, "b19"))
import provar as P

NOVO5 = os.path.join(P.RAIZ, r"tools\pedidos_2026-11-19\t23_chao_unity\novo5\aplicar.py")
REL = {r"PipaVerse-Unity63\Assets\PipaVerse\Scripts\Mundo\CorpoLuta.cs": "89c421f78b384b72990a0040e179d7b1",
       r"PipaVerse-Unity63\Assets\PipaVerse\Scripts\ReacaoNpc.cs": "56e851a62a3f2a7e89644fbd3af60c52",
       r"tools\ue\rs\t23_chao_diag.cs": "b4d6460f71242480819943ad9d470c2a"}
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
L = P.L; confere = P.confere


def main():
    L("T26 b23 — etapa E (golpe T23 novo5): compilação em cópia (compilar_golpe.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    c = tempfile.mkdtemp(prefix="t26_b23_golpe_")
    for rel, m in REL.items():
        d = os.path.join(c, rel); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copyfile(os.path.join(P.RAIZ, rel), d)
        confere(P.md5(d) == m, "%s do projeto: md5 %s %s" % (os.path.basename(rel), P.md5(d), "= o esperado pela rodada" if P.md5(d) == m else "DIFERENTE de " + m))
    r, o = P.py(NOVO5, "--aplicar", "--copia", c); confere(r == 0, "novo5/aplicar.py --aplicar --copia %s (código %d)" % (c, r))
    if r != 0: L("        " + o[-600:])
    if r == 0:
        s = os.path.join(c, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
        troca = {"Assets/PipaVerse/Scripts/Mundo/CorpoLuta.cs": os.path.join(s, r"Mundo\CorpoLuta.cs"), "Assets/PipaVerse/Scripts/ReacaoNpc.cs": os.path.join(s, "ReacaoNpc.cs")}
        jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca)
        tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
        for d_, _, fs_ in os.walk(P.SCR):      # .cs novo no disco que a lista do Unity ainda não tem (outra sessão)
            if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
            for f_ in fs_:
                rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
                if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
        n_troca = sum(1 for l in jogo if l.strip('"').startswith(c))
        confere(n_troca == 2, "Assembly-CSharp: %d arquivos .cs, %d da cópia (CorpoLuta.cs e ReacaoNpc.cs com o novo5)" % (sum(1 for l in jogo if l.endswith('.cs"')), n_troca))
        if P.csc("Assembly-CSharp [T23 novo5]", jogo, c) == 0:
            ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
            ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
            ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
            P.csc("t23_chao_diag.cs [novo5]", ed + ['-out:"%s"' % os.path.join(c, "ed_0.dll"), '"%s"' % os.path.join(c, r"tools\ue\rs\t23_chao_diag.cs")], c)
        r2, o2 = P.py(NOVO5, "--desfazer", "--copia", c); confere(r2 == 0, "novo5/aplicar.py --desfazer --copia (código %d)" % r2)
        if r2 != 0: L("        " + o2[-600:])
        for rel, m in REL.items(): confere(P.md5(os.path.join(c, rel)) == m, "%s de volta: md5 %s" % (os.path.basename(rel), P.md5(os.path.join(c, rel))))
    for rel, m in REL.items(): confere(P.md5(os.path.join(P.RAIZ, rel)) == m, "%s do projeto intacto: md5 %s" % (os.path.basename(rel), m))
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao_golpe.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()
