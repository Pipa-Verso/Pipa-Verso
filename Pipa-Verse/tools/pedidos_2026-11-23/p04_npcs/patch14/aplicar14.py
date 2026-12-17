# -*- coding: utf-8 -*-
"""P04 patch 14 (25/11/2026) — DESLIZAR (caso a): trava do pé de apoio também ANDANDO.
Causa (dados por quadro, medidas/pe_quadro.csv): no clipe "andar" o pé de apoio recua em relação à raiz entre 0,59 e 0,90 m/s dentro do MESMO apoio —
o próprio clipe escorrega o pé; nenhum valor de velocidade natural zera (escorregar mediano 12,0 cm Igor / 15,7 cm Caio por apoio). O PesNoChaoNpc já tem
a trava da ponta do pé no chão por IK de dois ossos, mas só correndo (PesNoChaoNpc.cs:133 `correndoQ = v >= 2.5f`; TravarPes :146–168, solta a 10 cm).
Correção: a mesma trava andando (≥ 0,2 m/s), soltando a 25 cm andando (10 cm correndo). Simulação nos apoios gravados: com 10 cm seguram 6 de 10
(os outros se afastam 10–19 cm); com 25 cm seguram os 10 -> escorregar do pé de apoio 0 cm por apoio (critério ≤ 2 cm).
Uso: python -I aplicar14.py [--ensaio | --copia DIR]"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); REL = "Avatar/PesNoChaoNpc.cs"; NL = "\n"
T = [
 ("        bool correndoQ; readonly bool[] trava = new bool[2]; readonly Vector3[] travaP = new Vector3[2];",
  "        bool correndoQ, andandoQ; readonly bool[] trava = new bool[2]; readonly Vector3[] travaP = new Vector3[2];   // P04 patch 14: andandoQ"),
 ("            correndoQ = v >= 2.5f && !degrau;" + NL,
  "            correndoQ = v >= 2.5f && !degrau;" + NL + "            andandoQ = v >= 0.2f && !degrau;   // 25/11/2026 (P04 patch 14): o pé de apoio também trava andando (o clipe \"andar\" escorrega o pé no apoio)" + NL),
 ("                if (!correndoQ || dedo == null || pe == null) { trava[k] = false; temDedoAnt[k] = false; continue; }",
  "                if (!(correndoQ || andandoQ) || dedo == null || pe == null) { trava[k] = false; temDedoAnt[k] = false; continue; }   // P04 patch 14"),
 ("                if (d.magnitude > 0.10f) { trava[k] = false; continue; }",
  "                if (d.magnitude > (correndoQ ? 0.10f : 0.25f)) { trava[k] = false; continue; }   // P04 patch 14: andando solta a 25 cm"),
]
def main():
    ensaio = "--ensaio" in sys.argv; destino = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    src = os.path.join(destino, REL) if os.path.exists(os.path.join(destino, REL)) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 patch 14" in t: print("já aplicado"); return 0
    for a, b in T:
        if t.count(a) != 1: print(f"FALHA: âncora {t.count(a)}x: {a[:70]!r}"); return 1
        t = t.replace(a, b)
    print("conferido:", REL)
    if ensaio: return 0
    if destino == RAIZ: os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True); shutil.copyfile(os.path.join(RAIZ, REL), os.path.join(AQUI, "antes", "PesNoChaoNpc.cs"))
    pf = os.path.join(destino, REL); os.makedirs(os.path.dirname(pf), exist_ok=True)
    open(pf, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", pf)
    return 0
if __name__ == "__main__": sys.exit(main())
