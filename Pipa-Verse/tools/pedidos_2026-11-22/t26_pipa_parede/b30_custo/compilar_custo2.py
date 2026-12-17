# -*- coding: utf-8 -*-
# T26 b30 — COMPILAÇÃO A SECO dos scripts de Editor da 2ª medida do custo das molduras (t26_molduras_custo2.cs e
# t26_molduras_religar2.cs), fora do Unity, em pasta temporária NOVA a cada vez: nada é gravado no projeto nem em tools/ue.
# Recusa com tools/.PARAR_MEMORIA:
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar_custo2.py
# Cópia do b25_fita/compilar_custo.py (mesmas funções do b19/provar.py: csc do editor 6000.3.25f1 e a lista do Unity em Library/Bee).
# Compila o Assembly-CSharp do projeto COMO ESTÁ no disco (os scripts usam PipaVerse.Jogador.Atual, PipaVerse.Tri.MascaraCenario,
# PipaVerse.Mundo.StreamingSetores, PipaVerse.Mundo.CenasSetores, PipaVerse.FilaCarga e typeof(PipaVerse.CaudaFisica)) e, contra ele,
# cada script com as referências do Assembly-CSharp-Editor. Grava b30_custo/compilacao_custo2.txt.
import os, sys, io, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); PP = os.path.dirname(AQUI); B19 = os.path.join(PP, "b19")
sys.path.insert(0, B19)
import provar as P   # só funções e constantes; o main() dele não roda no import

try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
L = P.L
SCRIPTS = ("t26_molduras_custo2.cs", "t26_molduras_religar2.cs")


def main():
    L("T26 b30 — compilação a seco dos scripts da 2ª medida do custo das molduras (compilar_custo2.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    for n in SCRIPTS: L("script: %s md5 %s" % (n, P.md5(os.path.join(AQUI, n))))
    c = P.copia()   # pasta temporária nova (só para as saídas .dll/.rsp; os 4 arquivos copiados não são usados)
    jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, {})
    tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
    for d_, _, fs_ in os.walk(P.SCR):      # .cs novo no disco que a lista do Unity ainda não tem (outra sessão)
        if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
        for f_ in fs_:
            rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
            if f_.endswith(".cs") and rel.lower() not in tem: jogo.append('"%s"' % rel)
    L("  Assembly-CSharp (projeto como está no disco): %d arquivos .cs; saída em %s" % (sum(1 for l in jogo if l.endswith('.cs"')), c))
    if P.csc("Assembly-CSharp [projeto atual]", jogo, c) == 0:
        ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
        ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
        ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
        for i, n in enumerate(SCRIPTS):
            P.csc(n, ed + ['-out:"%s"' % os.path.join(c, "ed_custo2_%d.dll" % i), '"%s"' % os.path.join(AQUI, n)], c)
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao_custo2.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()
