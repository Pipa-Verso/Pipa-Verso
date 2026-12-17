# -*- coding: utf-8 -*-
"""P04 FIX11 (25/11 18:00): PERNAS DE QUEM SENTA/LEVANTA DENTRO DA CADEIRA (fotos final6: Pai 2 em pé com a cadeira nas pernas, 558 vértices).
Causa (Morador.AtualizarCadeira): no FIX3 o "levantar" e o "de_pe" passaram a recuar até a borda da frente medida (RecuoEmPe, até 1 m), mas a
fase "sentar" continuou partindo de STAND = 0,42 m: ao começar a sentar o corpo SALTA do recuo (ex.: 0,60 m) para 0,42 m — com as pernas dentro
do assento — e vai até 0 com a pose "sentar". Agora o "sentar" parte do mesmo recuo do "de_pe" (sem salto) e o peso da elevação (w) usa o mesmo
recuo como referência.
Uso: python -I aplicar_fix11.py [--copia DIR]"""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "Morador.cs"
T = [
 ("                seatOffset = STAND * (1f - Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f))));",
  "                seatOffset = Mathf.Max(STAND, RecuoEmPe()) * (1f - Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f))));   // P04 FIX11: sem salto do recuo para STAND"),
 ("seatPhase == \"de_pe\" ? 0f : 1f - Mathf.Clamp01(seatOffset / STAND);",
  "seatPhase == \"de_pe\" ? 0f : 1f - Mathf.Clamp01(seatOffset / Mathf.Max(STAND, RecuoEmPe()));   // P04 FIX11"),
]
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX11" in t: print("ja aplicado"); return 0
    for a, b in T:
        if t.count(a) != 1: print("FALHA ancora", t.count(a), a[:60]); return 1
        t = t.replace(a, b)
    os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", REL); return 0
if __name__ == "__main__": sys.exit(main())
