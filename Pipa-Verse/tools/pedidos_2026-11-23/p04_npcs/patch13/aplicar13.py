# -*- coding: utf-8 -*-
"""P04 patch 13 (25/11/2026) — CADEIRA de plástico (Objetos.cs, item SEPARADO e reversível sozinho):
A elevação era o MAIOR (tampo − vértice) entre os pontos até 5 cm à frente do quadril (ElevacaoCadeira, Objetos.cs:468–478) — isso inclui as MÃOS ao lado
do quadril, mais baixas que as nádegas, e o corpo subia demais: despejos estáveis da V5c (cadeiraR q1–q3) com a pelve a +16 mm do tampo.
Correção: a elevação sai só da PELVE (pontos a ≤ 12 cm do osso do quadril na horizontal — a origem da amostra é o quadril, Objetos.cs:392); a busca da
cadeira (escala/largura/recuo) continua exigindo 0 vértices dentro de tudo (mãos incluídas). Reprodução fora do Unity nos 3 despejos: descer 15 mm ->
pelve +1 mm do tampo e 0 vértices dentro (face de trás, malha aberta).
Uso: python -I aplicar13.py [--ensaio | --copia DIR]"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); REL = "Objetos.cs"
A = "                if (l.z >= ap.hipZ + AjusteCadeira.BUMBUM_FRENTE) continue;"
B = ("                if (l.z >= ap.hipZ + AjusteCadeira.BUMBUM_FRENTE) continue;\n"
     "                if (Mathf.Abs(l.x) > 0.12f || Mathf.Abs(l.z - ap.hipZ) > 0.12f) continue;   // 25/11/2026 (P04 patch 13): só a pelve (as mãos ao lado do quadril subiam o corpo +16 mm)")
def main():
    ensaio = "--ensaio" in sys.argv; destino = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    src = os.path.join(destino, REL) if os.path.exists(os.path.join(destino, REL)) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
    if "P04 patch 13" in t: print("já aplicado"); return 0
    if t.count(A) != 1: print(f"FALHA: âncora {t.count(A)}x"); return 1
    t = t.replace(A, B); print("conferido:", REL)
    if ensaio: return 0
    if destino == RAIZ: os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True); shutil.copyfile(os.path.join(RAIZ, REL), os.path.join(AQUI, "antes", REL))
    pf = os.path.join(destino, REL); os.makedirs(os.path.dirname(pf), exist_ok=True)
    open(pf, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace("\n", "\r\n") if crlf else t); print("gravado", pf)
    return 0
if __name__ == "__main__": sys.exit(main())
