# -*- coding: utf-8 -*-
"""P04 patch 2 (23/11/2026, revisão do Controle de Qualidade). Edições PONTUAIS, relendo o disco; cada trecho 1 vez, senão não grava.
 - PesNoChaoNpc: sola medida na MALHA em pé (era estimada: sola 11–35 mm dentro do chão em todos os moradores).
 - AssentoNpc: teto da subida 0,20 -> 0,32 m (os 4 casos sem solução pediam mais que 20 cm).
Uso: python -I aplicar2.py --ensaio | --copia DIR | (sem nada: grava no Assets; exige tools/.trava_unity e .trava_codigo) | --desfazer
"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__))
BLOCO = open(os.path.join(AQUI, "bloco_sola.cs.txt"), encoding="utf-8").read().replace("\r\n", "\n")
NL = chr(10)
PATCHES = {
 "Avatar/PesNoChaoNpc.cs": [
  ("            solaDedo = solaPe = -1f;" + NL,
   "            solaDedo = solaPe = -1f;" + NL + "            solaMedida = false; solaTentativas = 0;   // 23/11/2026 (P04): sola medida de novo no corpo novo" + NL),
  ("            if (solaPe < 0f && !Calibrar()) { Elevar(); return; }" + NL,
   "            if (solaPe < 0f && !Calibrar()) { Elevar(); return; }" + NL + "            MedirSolaNaMalha();   // 23/11/2026 (P04): sola medida na malha, em pé (era estimada e enterrava 11–35 mm)" + NL),
  ("        bool Calibrar()" + NL, BLOCO.rstrip(NL) + NL + NL + "        bool Calibrar()" + NL),
 ],
 "Mundo/AssentoNpc.cs": [
  ("SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.20f;", "SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.32f;   // 23/11 (Play): 4 casos pediam > 20 cm"),
 ],
}
def L(s): return s.replace("\r\n", "\n")
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def main():
    ensaio = "--ensaio" in sys.argv; destino = arg("--copia") or RAIZ
    if "--desfazer" in sys.argv:
        for rel in PATCHES: shutil.copyfile(os.path.join(AQUI, "antes", os.path.basename(rel)), os.path.join(RAIZ, rel)); print("devolvido", rel)
        return 0
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige tools/.trava_unity e tools/.trava_codigo"); return 1
    novos = {}
    for rel, pares in PATCHES.items():
        p = os.path.join(RAIZ, rel); raw = open(p, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"
        txt = raw.decode("utf-8-sig"); crlf = "\r\n" in txt; t = L(txt)
        if "MedirSolaNaMalha" in t and rel.endswith("PesNoChaoNpc.cs"): print("já aplicado:", rel); continue
        if "SUBIDA_MAX = 0.32f" in t: print("já aplicado:", rel); continue
        for a, b in pares:
            n = t.count(L(a))
            if n != 1: print(f"FALHA {rel}: trecho {n}x: {a[:70]!r}"); return 1
            t = t.replace(L(a), L(b))
        novos[rel] = (p, t.replace("\n", "\r\n") if crlf else t, bom)
    print("conferido:", ", ".join(novos))
    if ensaio: return 0
    os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True)
    for rel, (p, t, bom) in novos.items():
        if destino == RAIZ: shutil.copyfile(p, os.path.join(AQUI, "antes", os.path.basename(rel)))
        d = os.path.join(destino, rel); os.makedirs(os.path.dirname(d), exist_ok=True)
        open(d, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t); print("gravado", d)
    return 0
if __name__ == "__main__": sys.exit(main())
