# -*- coding: utf-8 -*-
"""P07 / BUG-ROUPA-NPC-AXILA (25/11): pesos da manga na axila, passo único ao montar a peça (FormaCorpo.Malha → AxilaRoupa.Corrigir).
Reversível: python aplicar7.py --desfazer (tira a chamada e apaga AxilaRoupa.cs). SÓ com a trava, fora do Play. Cópia datada em antes/."""
import os, sys, shutil, datetime
S = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/AvatarProprio/"; AQ = os.path.dirname(os.path.abspath(__file__))
A = os.path.join(AQ, "antes"); C = datetime.datetime.now().strftime("%Y-%m-%d_%H%M"); SECO = "--seco" in sys.argv; DESF = "--desfazer" in sys.argv
V = "            if (!Deformar(m, ossos, tipo, cat)) { if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m); m = origem; }\n"
N = V + "            else AxilaRoupa.Corrigir(m, ossos);   // 25/11 (P07/BUG-ROUPA-NPC-AXILA): manga da roupa não entra no tronco na axila\n"
f = S + "FormaCorpo.cs"; raw = open(f, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
de, para = (N, V) if DESF else (V, N)
if t.count(de) != 1: print("NADA GRAVADO: âncora", t.count(de)); sys.exit(1)
t = t.replace(de, para)
if crlf: t = t.replace("\n", "\r\n")
if not SECO:
    shutil.copy2(f, os.path.join(A, f"FormaCorpo_antes_{'desfazer' if DESF else 'aplicar7'}_{C}.cs"))
    open(f, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t)
    novo = S + "AxilaRoupa.cs"
    if DESF:
        for x in (novo, novo + ".meta"):
            if os.path.exists(x): shutil.copy2(x, os.path.join(A, os.path.basename(x).replace(".cs", f"_apagado_{C}.cs"))); os.remove(x)
    elif not os.path.exists(novo): shutil.copy2(os.path.join(AQ, "novo", "AxilaRoupa.cs"), novo)
print(("[seco] " if SECO else "") + ("desfeito" if DESF else "aplicado"))
