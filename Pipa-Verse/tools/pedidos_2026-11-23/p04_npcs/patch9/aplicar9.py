# -*- coding: utf-8 -*-
"""P04 patch 9 (25/11/2026): bancos ALTOS sem solução. Rastro da V5c: no Banco_passeio (assento 0,60 m) o AssentoNpc pediu subida = 20 cm = o TETO
(AssentoNpc.cs:24, SUBIDA_MAX = 0.20f) e ficou sem solução (valendo False, elevação 0) -> corpo com os pés no chão, dentro do banco; na alameda
(0,49 m) pediu 15 cm, valeu e ficou com 0 vértices dentro. Correção: teto 0,32 m (o mesmo da prova de 24/11). Só aplicar se a reprodução fora do Unity
zerar com subida <= 0,32 nos bancos aceitos (Banco 0,58, Banco_passeio 0,60).
Uso: python -I aplicar9.py [--ensaio | --copia DIR]"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); REL = "Mundo/AssentoNpc.cs"
A = "SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.20f;"; B = "SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.32f;   // 25/11/2026 (P04 patch 9): era 0,20 — bancos de 0,58–0,60 m pediam > 20 cm e ficavam sem solução"
def main():
    ensaio = "--ensaio" in sys.argv; destino = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    src = os.path.join(destino, REL) if os.path.exists(os.path.join(destino, REL)) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig")
    if "P04 patch 9" in t: print("já aplicado"); return 0
    if t.count(A) != 1: print(f"FALHA: âncora {t.count(A)}x"); return 1
    t = t.replace(A, B); print("conferido:", REL)
    if ensaio: return 0
    if destino == RAIZ: os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True); shutil.copyfile(os.path.join(RAIZ, REL), os.path.join(AQUI, "antes", "AssentoNpc.cs"))
    pf = os.path.join(destino, REL); os.makedirs(os.path.dirname(pf), exist_ok=True)
    open(pf, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t); print("gravado", pf)
    return 0
if __name__ == "__main__": sys.exit(main())
