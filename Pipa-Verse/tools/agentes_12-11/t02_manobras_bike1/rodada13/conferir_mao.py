# t02 rodada13 — mão×manopla (pulso×centro da manopla, já gravado em todo quadro: "mão×manopla=NNNmm") no PULO INTEIRO, chão e ar
# (a prova só media no ar e o estalo da rodada12 começava ainda no chão, q11,5). Base = quadro antes do Espaço. Critério ≤ 10 mm no
# pulo inteiro: o CLIPE APROVADO sozinho já dá 134 mm (9 mm) em q15 no chão (prova12 pulo 1, 2,283 s, mistura já em 1). No ar ≤ 8 (prova).
# Uso: python conferir_mao.py play_prova13.txt
import re, sys
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
rx = re.compile(r"^(\d+,\d+)s .*?pul=(\d) ar=(\d).*?mão×manopla=(\d+)mm.*?qP=(\S+)")
R = [m.groups() for m in map(rx.match, open(sys.argv[1], encoding="utf-8")) if m]
ok = True; n = 0
for i in range(1, len(R)):
    if R[i][1] == "1" and R[i-1][1] == "0":
        base = int(R[i-1][3]); j = i; pior = (0, "", "")
        while j < len(R) and R[j][1] == "1":
            d = abs(int(R[j][3]) - base)
            if d > pior[0]: pior = (d, R[j][0], R[j][4])
            j += 1
        n += 1; bom = pior[0] <= 10; ok &= bom
        seq = " ".join(R[k][3] for k in range(i, min(j, i + 24)))
        print(f"pulo {n} ({R[i][0]} s): base {base} mm | varia até {pior[0]} mm em {pior[1]} s qP {pior[2]} (≤ 10) → {'OK' if bom else 'FORA'}\n   mm por quadro: {seq}")
print("MÃO×MANOPLA NO PULO INTEIRO:", "OK" if ok and n >= 2 else "FORA")
