# Item 8 — SÓ LEITURA. Para os ramais cujo alvo de 19/10 sumiu da cena (ramais_refino.txt "0"), qual objeto ATIVO de hoje tem o
# pivô mais perto da ponta na parede (cena02.pkl do L02). Pivô a > 6 m e nenhum prédio/casa = ponta no nada (forte candidato).
import json, re, sys, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados")
import base02 as B
R = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade/rede_nova.json", encoding="utf-8"))
alvo = [int(l.split()[1].split("_")[-1]) for l in open("ramais_refino.txt", encoding="utf-8") if l.startswith("0")]
CAS = re.compile(r"^(LP_)?(CasaNova|Casa|Predio|Vila_Casa|Praca_Casa|LP_Predio|Loja|Edificio|Sobrado|Barraco)", re.I)
pts = []
for ti in list(B.trs.keys()) + list(B.strip_tr.keys()):
    n = B.nome_go(ti)
    if not CAS.match(n): continue
    try:
        if not B.ativo(ti): continue
        W = B.mundo(ti); pts.append((n, W[0, 3], W[2, 3]))
    except Exception: pass
print(f"objetos casa/prédio ativos hoje: {len(pts)}")
fortes = []
for i in alvo:
    x, z = R["ramais"][i]["ate"]
    d, n = min(((math.hypot(px - x, pz - z), nm) for nm, px, pz in pts), default=(1e9, "-"))
    tag = "NADA a <= 8 m" if d > 8 else "casa/prédio perto (pivô)"
    if d > 8: fortes.append(i)
    print(f"Ramal_RE_{i:04d} ponta ({x:.1f}; {z:.1f}) -> mais perto {n} a {d:.1f} m  [{tag}]")
print(f"\nFORTES (nenhuma casa/prédio com pivô a <= 8 m da ponta): {len(fortes)}")
print(" ".join(f"Ramal_RE_{i:04d}" for i in fortes))
