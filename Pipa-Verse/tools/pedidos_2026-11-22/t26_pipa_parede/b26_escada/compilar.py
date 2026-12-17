# -*- coding: utf-8 -*-
# T26 b26_escada (cópia do b20_escada/compilar.py + o teste de subida): gera t26_escada_colisor_aplicar.cs e t26_escada_colisor_desfazer.cs (cópias com a constante MODO trocada) e compila
# os três FORA do Unity (csc do editor, lista de referências que o Unity gerou em Library/Bee para o Assembly-CSharp-Editor, contra o
# Assembly-CSharp do projeto). Não grava nada no projeto: as saídas vão para uma pasta temporária nova a cada rodada.
# Recusa com tools/.PARAR_MEMORIA.
#   python compilar.py
import os, sys, io, subprocess, tempfile, datetime
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; P = os.path.join(RAIZ, "PipaVerse-Unity63"); U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BEE = os.path.join(P, r"Library\Bee\artifacts\1900b0aE.dag"); AQUI = os.path.dirname(os.path.abspath(__file__))
if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
G1 = os.path.join(AQUI, "t26_escada_colisor.cs"); MODO = 'const string MODO = "%s";'
t = io.open(G1, encoding="utf-8").read(); assert t.count(MODO % "conferir") == 1
ARQS = [G1, os.path.join(AQUI, "t26_escada_subida.cs")]
for modo in ("aplicar", "desfazer"):
    g = os.path.join(AQUI, "t26_escada_colisor_%s.cs" % modo); ARQS.insert(len(ARQS) - 1, g)
    io.open(g, "w", encoding="utf-8", newline="\n").write(t.replace(MODO % "conferir", MODO % modo))
C = tempfile.mkdtemp(prefix="t26_b26_escada_"); SAI = []


def L(s):
    print(s); SAI.append(s)


L("compilação %s — cópia em %s" % (datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"), C))
ed = []
for l in io.open(os.path.join(BEE, "Assembly-CSharp-Editor.rsp"), encoding="utf-8-sig").read().splitlines():
    if l.startswith("-analyzer:") or l.startswith("/additionalfile:") or l.startswith("-refout:") or l.startswith("-out:"): continue
    if l.startswith('"') and l.endswith('.cs"'): continue
    ed.append(l)
refs = [l for l in ed if "Assembly-CSharp" in l and "Editor" not in l]
L("referência ao código do jogo (da lista do Unity): %s" % ("; ".join(refs) or "NENHUMA"))
total = 0
for i, arq in enumerate(ARQS):
    dll = os.path.join(C, "ed_%d.dll" % i); rsp = os.path.join(C, "ed_%d.rsp" % i)
    io.open(rsp, "w", encoding="utf-8").write("\n".join(ed + ['-out:"%s"' % dll, '"%s"' % arq]) + "\n")
    r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=P, capture_output=True, text=True, encoding="utf-8", errors="replace")
    saida = (r.stdout + r.stderr).splitlines(); erros = [x for x in saida if ": error " in x or x.startswith("error ")]
    avisos = [x for x in saida if os.path.basename(arq) in x and ": warning " in x]
    L("%s: %d erros, %d avisos do arquivo (código de saída %d, dll %s)" % (os.path.basename(arq), len(erros), len(avisos), r.returncode, "gerada" if os.path.exists(dll) else "NÃO gerada"))
    for x in (erros + avisos)[:30]: L("    " + x)
    total += len(erros) + (0 if r.returncode == 0 else 1)
io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8").write("\n".join(SAI) + "\n")
sys.exit(1 if total else 0)
