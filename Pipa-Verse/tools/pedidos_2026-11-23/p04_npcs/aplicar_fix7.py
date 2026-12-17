# -*- coding: utf-8 -*-
"""P04 FIX7 (25/11 17:10): VENDEDORA +156 mm sobre o piso de dentro da loja. JogoInteriores leva o vendedor para o ponto "vendedor" da sala
(JogoInteriores.cs:232–238) na altura do ponto, sem olhar o piso. Agora a altura é a do colisor do piso da própria sala (colisao/chao), por um
raio só nele (Collider.Raycast), logo depois de ligar a sala.
Uso: python -I aplicar_fix7.py [--copia DIR]"""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "JogoInteriores.cs"
A = "                    m.Reposicionar(ponto.position, Tri.YawDe(ponto.forward));"
B = NL.join([
 "                    // 25/11/2026 (P04 FIX7): o pé no piso REAL da sala (colisao/chao), não na altura do ponto (vendedora +156 mm sobre o piso)",
 "                    var alvoV = ponto.position; var pisoV = l.sala.Find(\"colisao/chao\"); var colV = pisoV != null ? pisoV.GetComponent<Collider>() : null;",
 "                    if (colV != null) { Physics.SyncTransforms(); if (colV.Raycast(new Ray(alvoV + Vector3.up * 1.5f, Vector3.down), out var hV, 4f)) alvoV.y = hV.point.y; }",
 "                    m.Reposicionar(alvoV, Tri.YawDe(ponto.forward));"])
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX7" in t: print("já aplicado"); return 0
    if t.count(A) != 1: print("FALHA: âncora", t.count(A)); return 1
    t = t.replace(A, B); os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", REL); return 0
if __name__ == "__main__": sys.exit(main())
