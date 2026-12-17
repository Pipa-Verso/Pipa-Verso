# -*- coding: utf-8 -*-
"""P04 FIX12 (25/11 18:08): piora da sola entre final6 e final7 (Arthur −34, Lucas −23, Vitor −28 mm).
Causa: nos empinadores o Ajustar roda 2x por quadro (LateUpdate 10050 na pose do Animator, e depois da pose calculada, FIX3). A medida da sola na
malha (FIX10, a cada 0,4 s) podia cair na 1ª chamada — a pose que a pose calculada APAGA em seguida — e o resíduo dessa pose ia para a
correcaoMalha aplicada na pose de empinar (erro de até ±3 cm, sorteado pelo instante). Agora quem tem pose calculada só mede DEPOIS da pose.
Também: braço 1 vértice a 1–3 mm do tronco (Heitor, Bento) -> afastar 12° (era 8°).
Uso: python -I aplicar_fix12.py [--copia DIR]"""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "Avatar/PesNoChaoNpc.cs"
T = [
 ("            if (Time.time >= proxMalha) MedirSolaNaMalha();",
  "            if (Time.time >= proxMalha && (emPose || Time.frameCount - quadroPose > 2)) MedirSolaNaMalha();   // P04 FIX12: com pose calculada, só depois dela"),
 ("            LimitarTornozelos(); Ajustar(); AfastarBracosDoTronco();   // P04 FIX6",
  "            quadroPose = Time.frameCount; emPose = true;   // P04 FIX12" + NL +
  "            LimitarTornozelos(); Ajustar(); AfastarBracosDoTronco();   // P04 FIX6" + NL +
  "            emPose = false;"),
 ("        float proxMalha;", "        int quadroPose = -10; bool emPose;   // P04 FIX12" + NL + "        float proxMalha;"),
 ("BRACO_AFASTAR = 8f;", "BRACO_AFASTAR = 12f;   // P04 FIX12: 8° deixou 1 vértice a 1–3 mm |"),
]
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX12" in t: print("ja aplicado"); return 0
    for a, b in T:
        if t.count(a) != 1: print("FALHA ancora", t.count(a), a[:60]); return 1
        t = t.replace(a, b)
    os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", REL); return 0
if __name__ == "__main__": sys.exit(main())
