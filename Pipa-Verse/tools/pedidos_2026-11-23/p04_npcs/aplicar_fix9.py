# -*- coding: utf-8 -*-
"""P04 FIX9 (25/11 17:50): DESLIZE dos empinadores andando com a pipa (Bento, Helena, Valentina: "andar" a 0,8 m/s, pernas paradas).
Causa: EmpinarComoJogador.cs:107 so solta as pernas para a caminhada se movel.agente.velocity > 0,3 m/s; o corpo anda (0,8 m/s medido no censo)
com o agente parado/sem velocidade -> pernas = 1 (pose de empinar parada nas pernas) enquanto o corpo desliza. Agora vale a velocidade REAL do
corpo (deslocamento do transform por quadro, > 0,2 m/s) ou a do agente."""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "EmpinarComoJogador.cs"
A = "            bool pernasAndam = andando && movel.agente != null && movel.agente.enabled && movel.agente.velocity.sqrMagnitude > 0.09f;"
B = ("            var posAgora = transform.position; var dpos = posAgora - posAnt; dpos.y = 0f; posAnt = posAgora;   // P04 FIX9: velocidade REAL do corpo" + NL +
     "            float vReal = dt > 1e-4f ? dpos.magnitude / dt : 0f;" + NL +
     "            bool pernasAndam = andando && ((movel.agente != null && movel.agente.enabled && movel.agente.velocity.sqrMagnitude > 0.09f) || (vReal > 0.2f && vReal < 15f));")
C = "        float pernas = 1f;"
D = "        float pernas = 1f;" + NL + "        Vector3 posAnt;   // P04 FIX9"
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX9" in t: print("ja aplicado"); return 0
    for a, b in ((A, B), (C, D)):
        if t.count(a) != 1: print("FALHA ancora", t.count(a), a[:50]); return 1
        t = t.replace(a, b)
    os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", REL); return 0
if __name__ == "__main__": sys.exit(main())
