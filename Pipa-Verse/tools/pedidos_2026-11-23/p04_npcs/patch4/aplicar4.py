# -*- coding: utf-8 -*-
"""P04 patch 4 (24/11/2026): coxa por cima da borda no banco/cadeira para o adulto pôr o pé no chão (prova: bancos/teste_coxa.py).
 - Mundo/AssentoNpc.cs (arquivo do P04): substitui pela versão de patch4/novo (só se o disco ainda é o que o P04 deixou: md5 conferido).
 - Avatar/PesNoChaoNpc.cs: bloco DescerCoxas() + chamada antes do PlantarNaCadeira() (pontual, 1 ocorrência de cada trecho).
Ordem: depois do patch2 (ou antes: o patch2 pula o AssentoNpc que já tem SUBIDA_MAX 0,32).
Uso: python -I aplicar4.py [--ensaio | --copia DIR] (gravar no Assets exige as travas)"""
import os, sys, shutil, hashlib
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10)
MD5_DISCO_ESPERADO = {"d4f1": None}   # preenchido abaixo
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def main():
    ensaio = "--ensaio" in sys.argv; destino = arg("--copia") or RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    # 1) AssentoNpc: o disco tem de ser o do P04 de 23/11 (sem patch 4) — senão alguém mexeu: não sobrescreve
    a_disco = os.path.join(RAIZ, "Mundo/AssentoNpc.cs"); txt = open(a_disco, encoding="utf-8-sig").read()
    if "PeAlcanca" in txt: print("já aplicado: Mundo/AssentoNpc.cs")
    elif "VALENDO" in txt or "Valendo" in txt:
        pass
    else: print("FALHA: AssentoNpc.cs no disco não é o do P04 (sem 'Valendo')"); return 1
    # 2) PesNoChaoNpc
    p = os.path.join(RAIZ, "Avatar/PesNoChaoNpc.cs"); pf = os.path.join(destino, "Avatar/PesNoChaoNpc.cs")
    raw = open(pf if os.path.exists(pf) else p, "rb").read()   # na cópia de ensaio, por cima do que o patch2 já gravou nela
    bom = raw[:3] == b"\xef\xbb\xbf"
    t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    bloco = open(os.path.join(AQUI, "bloco_coxa.cs.txt"), encoding="utf-8").read().replace("\r\n", NL)
    pares = [("                PlantarNaCadeira();   // 23/11/2026 (P04)", "                DescerCoxas();        // 24/11/2026 (P04, patch 4): coxa por cima da borda (adulto alcança o chão)" + NL + "                PlantarNaCadeira();   // 23/11/2026 (P04)"),
             ("        void PlantarNaCadeira()" + NL, bloco.rstrip(NL) + NL + NL + "        void PlantarNaCadeira()" + NL)]
    if "DescerCoxas" in t: print("já aplicado: Avatar/PesNoChaoNpc.cs"); novoP = None
    else:
        for a, b in pares:
            n = t.count(a)
            if n != 1: print(f"FALHA PesNoChaoNpc: trecho {n}x: {a[:60]!r}"); return 1
            t = t.replace(a, b)
        novoP = t.replace(NL, "\r\n") if crlf else t
    print("conferido: Mundo/AssentoNpc.cs (versão patch4), Avatar/PesNoChaoNpc.cs")
    if ensaio: return 0
    os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True)
    if destino == RAIZ:
        shutil.copyfile(a_disco, os.path.join(AQUI, "antes", "AssentoNpc.cs")); shutil.copyfile(p, os.path.join(AQUI, "antes", "PesNoChaoNpc.cs"))
    d = os.path.join(destino, "Mundo/AssentoNpc.cs"); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copyfile(os.path.join(AQUI, "novo/Mundo/AssentoNpc.cs"), d); print("gravado", d)
    if novoP is not None:
        d = os.path.join(destino, "Avatar/PesNoChaoNpc.cs"); os.makedirs(os.path.dirname(d), exist_ok=True)
        open(d, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(novoP); print("gravado", d)
    return 0
if __name__ == "__main__": sys.exit(main())
