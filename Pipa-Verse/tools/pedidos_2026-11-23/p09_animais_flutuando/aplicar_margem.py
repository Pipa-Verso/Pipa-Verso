# -*- coding: utf-8 -*-
"""P09 (26/11) — M: colisor da margem do lago (ReeloCityBairros/Chao_lago_margem, Gerado/Cidade/ReeloCity.unity) na altura da margem
DESENHADA. Play 11 r2: gato da diária +3 mm no colisor e +118…+129 mm contra a malha da margem (q11r2_capivara.txt, linha VISUAL).
O Play 12 mede de novo só contra a malha que está sendo desenhada de perto (isVisible); se o colisor estiver acima, o roteiro testa no
Play o colisor mais baixo ("mover_y", só em memória) e, se o gato entrar na régua, grava aqui o novo y do Transform na cena (cópia datada).
Uso: python -I aplicar_margem.py <dy em m (negativo = desce)> | --desfazer      (exige as travas do P09 e o Unity fora do Play/fechado)
"""
import os, sys, re, shutil, hashlib
CENA = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity"
AQUI = os.path.dirname(os.path.abspath(__file__)); COPIA = os.path.join(AQUI, "antes/ReeloCity_margem_2026-11-26.unity")
T = r"D:/Pipa Verse/Pipa-Verse/tools"
def dono_p09(n):
    try: return open(os.path.join(T, n, "dono.txt"), encoding="utf-8").read().startswith("P09")
    except OSError: return False
def main():
    if not (dono_p09(".trava_unity") and dono_p09(".trava_codigo")): print("FALHA: as travas não estão com o P09"); return 1
    if "--desfazer" in sys.argv:
        if not os.path.exists(COPIA): print("nada aplicado"); return 1
        shutil.copyfile(COPIA, CENA); os.remove(COPIA); print("devolvido ReeloCity.unity"); return 0
    dy = float(sys.argv[1]); t = open(CENA, encoding="utf-8").read()
    blocos = t.split("--- !u!"); go = None
    for b in blocos:
        if re.search(r"m_Name: Chao_lago_margem\n", b): go = re.match(r"\d+ &(-?\d+)", b.split("\n", 1)[0]).group(1); break
    if go is None: print("FALHA: Chao_lago_margem não achado"); return 1
    for i, b in enumerate(blocos):
        if b.split("\n")[1].startswith("Transform:") and f"m_GameObject: {{fileID: {go}}}" in b:
            m = re.search(r"m_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", b)
            if not m: print("FALHA: posição"); return 1
            y = float(m.group(2)); novo = b.replace(m.group(0), f"m_LocalPosition: {{x: {m.group(1)}, y: {y + dy:.4f}, z: {m.group(3)}}}", 1)
            if not os.path.exists(COPIA): shutil.copyfile(CENA, COPIA)
            blocos[i] = novo; open(CENA, "w", encoding="utf-8", newline="\n").write("--- !u!".join(blocos))
            print(f"gravado Chao_lago_margem y {y:.4f} -> {y + dy:.4f}"); return 0
    print("FALHA: Transform não achado"); return 1
if __name__ == "__main__": sys.exit(main())
