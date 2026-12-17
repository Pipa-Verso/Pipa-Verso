# -*- coding: utf-8 -*-
"""Conferência de sintaxe por código (Unity fechado): chaves/parênteses balanceados nos 7 .cs alterados (sem strings e comentários)
e os .cs antes × depois: só os trechos do item 14 mudaram (diff resumido)."""
import re, difflib, os
B = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
AQUI = os.path.dirname(os.path.abspath(__file__))
ARQ = ["Scripts/CarretelNaMao.cs", "Scripts/Jogo.cs", "Scripts/MaosPipaPrimeiraPessoa.cs", "Scripts/EmpinarComoJogador.cs",
       "Scripts/Demo/PreviaManobra.cs", "Editor/ImportarClipesGenies.cs", "Editor/PrepararAnimacoesGenies.cs"]
STR = re.compile(r'@"(?:[^"]|"")*"|\$?"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\])\'|//[^\n]*|/\*.*?\*/', re.S)
ok = True
for a in ARQ:
    t = open(B + a, encoding="utf-8-sig").read()
    s = STR.sub("", t)
    par = [(s.count(x), s.count(y)) for x, y in ("{}", "()", "[]")]
    bal = all(p == q for p, q in par)
    ok &= bal
    antes = open(os.path.join(AQUI, "antes", os.path.basename(a)), encoding="utf-8-sig").read().splitlines()
    d = [l for l in difflib.unified_diff(antes, t.splitlines(), lineterm="", n=0) if l[:1] in "+-" and l[:3] not in ("+++", "---")]
    print(f"{'OK ' if bal else 'ERRO'} {a}: {{}} {par[0]} () {par[1]} [] {par[2]} | linhas -{sum(1 for l in d if l[0]=='-')} +{sum(1 for l in d if l[0]=='+')}")
print("SINTAXE (balanço):", "PASSA" if ok else "FALHA")
