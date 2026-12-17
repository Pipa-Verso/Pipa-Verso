# P01c: mede as 4 emendas (andar→entrada, entrada→laço, laço→saída, saída→andar) em relação ao SHAPE de cada clipe (é como o jogo
# encaixa): salto de posição de cada osso entre o último quadro de um clipe e o primeiro do seguinte, aceleração na emenda
# (quadro anterior, emenda, quadro seguinte) comparada com o maior pico que os dois clipes já têm, e quanto o tornozelo de apoio
# anda sobre o shape dentro de cada clipe. SUFS = ("_APROVADA", "_v2"). Só lê. Saída: emendas_medidas.json
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import json
OS = ['Hips', 'Spine2', 'Head', 'LeftLeg', 'RightLeg', 'LeftFoot', 'RightFoot', 'LeftToeBase', 'RightToeBase', 'LeftHand', 'RightHand']
def seq(acao):
    a = bpy.data.actions[acao]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[acao + "_skate"]; out = []
    for f in range(int(a.frame_range[1]) + 1):
        sc.frame_set(f); upd(); Ti = (SK.matrix_world @ M0.inverted()).inverted(); out.append({o: Ti @ PH(o) for o in OS})
    return out
def acel(s, o): return [((s[i + 1][o] - 2 * s[i][o] + s[i - 1][o]).length) for i in range(1, len(s) - 1)]
EM = (("andar→entrada", "xl_andar", 299, "xl_remar_entra", 0), ("entrada→laço", "xl_remar_entra", 14, "xl_remar", 0),
      ("laço→saída", "xl_remar", 25, "xl_remar_sai", 0), ("saída→andar", "xl_remar_sai", 20, "xl_andar", 0), ("laço→laço", "xl_remar", 41, "xl_remar", 0))
res = {}
for suf in globals().get("SUFS", ("_APROVADA", "_v2")):
    S = {n: seq(n + suf) for n in ("xl_andar", "xl_remar_entra", "xl_remar", "xl_remar_sai")}; res[suf] = {}
    for n, s in S.items():
        for o, apoio in (('LeftFoot', 'E'), ('RightFoot', 'D')):
            xs = [p[o].x for p in s]; ys = [p[o].y for p in s]
            print(f"{n}{suf}: tornozelo {apoio} sobre o shape: x {min(xs) * 1000:.0f}…{max(xs) * 1000:.0f} mm, y {min(ys) * 1000:.0f}…{max(ys) * 1000:.0f} mm")
    for nome, a, qa, b, qb in EM:
        sa, sb = S[a], S[b]; salto = {o: round((sa[qa][o] - sb[qb][o]).length * 1000, 1) for o in OS}
        ac = {}
        for o in OS:
            antes = sa[qa - 1][o] if qa > 0 else sa[qa][o]
            if a == "xl_remar_entra": antes = sa[qa - 2][o]                    # o clipe repete o último quadro: usa o anterior de verdade
            v = (sb[qb + 1][o] - 2 * sb[qb][o] + antes).length * 100          # o jogo mostra: quadro anterior, 1º do clipe seguinte, 2º
            ac[o] = (round(v, 1), round(max(max(acel(sa, o)), max(acel(sb, o))) * 100, 1))
        res[suf][nome] = {"salto_mm": salto, "acel_cm_q2": ac}
        print(f"{suf} {nome}: salto (mm)", salto)
        print(f"      aceleração na emenda / maior pico dos dois clipes (cm/q²):", {o: v for o, v in ac.items()})
json.dump(res, open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/emendas_medidas.json", "w"), indent=1)
