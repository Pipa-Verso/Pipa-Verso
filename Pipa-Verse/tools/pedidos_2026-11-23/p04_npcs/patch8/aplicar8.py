# -*- coding: utf-8 -*-
"""P04 patch 8 (25/11/2026, PROPOSTA — só aplicar depois que o rastro por quadro da V5c confirmar a causa):
O AssentoNpc mede o corpo com os PÉS PLANTADOS (pes.suspenso só liga quando a solução já vale — AssentoNpc.cs:102) e desconta só a elevação/frente
aplicadas (AssentoNpc.cs:130); depois de valer, o PesNoChaoNpc passa ao caminho do sentado e soma o AJUSTE CONGELADO dos pés antes da elevação
(PesNoChaoNpc.cs:339–345). Se o ajuste congelado ≠ o ajuste durante a medida, o corpo fica deslocado por essa diferença (Banco/palco: ~4–6 cm abaixo).
Correção: congelar os pés ANTES de amostrar — pes.suspenso = sentado && (vale || sentadoHa >= ESPERA_POSE) — para medida e aplicação usarem o mesmo ajuste.
Uso: python -I aplicar8.py [--ensaio | --copia DIR]   (sem --ensaio/--copia grava no Assets e exige as travas)"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10); REL = "Mundo/AssentoNpc.cs"
A = "            pes.suspenso = sentado && vale;" + NL
B = ("            // 25/11/2026 (P04 patch 8): os pés ficam CONGELADOS já na medida (antes só depois de valer) — a medida e a aplicação usam o" + NL +
     "            // mesmo ajuste congelado do PesNoChaoNpc (antes o corpo ficava deslocado pela diferença entre os dois ajustes)" + NL +
     "            pes.suspenso = sentado && (vale || sentadoHa >= ESPERA_POSE);" + NL)
def main():
    ensaio = "--ensaio" in sys.argv; destino = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    src = os.path.join(destino, REL) if os.path.exists(os.path.join(destino, REL)) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 patch 8" in t: print("já aplicado"); return 0
    if t.count(A) != 1: print(f"FALHA: âncora {t.count(A)}x"); return 1
    t = t.replace(A, B); print("conferido:", REL)
    if ensaio: return 0
    if destino == RAIZ: os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True); shutil.copyfile(os.path.join(RAIZ, REL), os.path.join(AQUI, "antes", "AssentoNpc.cs"))
    pf = os.path.join(destino, REL); os.makedirs(os.path.dirname(pf), exist_ok=True)
    open(pf, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", pf)
    return 0
if __name__ == "__main__": sys.exit(main())
