# -*- coding: utf-8 -*-
"""T05/T11 - compila a seco (fora do Unity) o gerador corrigido novos/ruas_texturas_aplicar.cs com o csc do editor
6000.3.25f1, contra as referencias do Assembly-CSharp-Editor (lista do Unity em Library/Bee) + Assembly-CSharp.dll ja
compilado em Library/ScriptAssemblies. Nada e gravado no projeto. Grava compilacao.txt.
Uso (com a trava): [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
"""
import os, sys, io, tempfile, datetime
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-22\t26_pipa_parede\b19")
import provar as P

AQUI = os.path.dirname(os.path.abspath(__file__))
GER = os.path.join(AQUI, "novos", "ruas_texturas_aplicar.cs")
ORIG = r"D:\Pipa Verse\Pipa-Verse\tools\ue\rs\ruas_texturas_aplicar.cs"
SA = os.path.join(P.P, r"Library\ScriptAssemblies\Assembly-CSharp.dll")


def main():
    if os.path.exists(P.PARAR):
        print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
    c = tempfile.mkdtemp(prefix="t05_compilar_")
    P.L("T05/T11 - compilacao a seco em %s (%s)" % (c, datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S")))
    ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
    ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l
          and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
    ed += ['-r:"%s"' % SA, "-target:library"]
    P.csc("ORIGINAL ruas_texturas_aplicar (referencia)", ed + ['-out:"%s"' % os.path.join(c, "orig.dll"), '"%s"' % ORIG], c)
    n = P.csc("CORRIGIDO ruas_texturas_aplicar", ed + ['-out:"%s"' % os.path.join(c, "novo.dll"), '"%s"' % GER], c)
    P.L("RESULTADO: %s" % ("0 erros no gerador corrigido" if n == 0 else "FALHA"))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(0 if n == 0 else 1)


if __name__ == "__main__":
    main()
