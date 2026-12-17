# P01c 24/11/2026 — mede o DESLIZE do pé apoiado em relação ao shape (só leitura), quadro a quadro, nas ações pedidas.
# Pé "em contato" = distância real malha do tênis × malha do shape ≤ CONTATO mm no quadro anterior E no atual.
# Deslize do quadro = quanto o tornozelo e a ponta do pé andaram no plano do shape entre os dois quadros (mm).
# Para cada pé: maior deslize por quadro e o total percorrido depois do último pouso (último quadro em que o pé estava no ar).
# Saída: deslize_medidas.json. Parâmetros: ACOES (padrão: as 4 v2 e as 4 aprovadas), CONTATO (padrão 1.0 mm).
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import json
ACOES = globals().get("ACOES", ("xl_remar_sai_v2", "xl_remar_entra_v2", "xl_remar_v2", "xl_andar_v2", "xl_remar_sai_APROVADA"))
CONTATO = globals().get("CONTATO", 1.0)
def T(): return SK.matrix_world @ M0.inverted()
def rel(o): return T().inverted() @ (W @ P[o].head)
def _slot(o, a):
    o.animation_data.action = a
    if o.animation_data.action_slot is None and a.slots: o.animation_data.action_slot = a.slots[0]
res = {}
for nome in ACOES:
    a = bpy.data.actions[nome]; _slot(G, a); _slot(SK, bpy.data.actions[nome + "_skate"]); n = int(a.frame_range[1]) + 1
    passo = 1 if n <= 60 else 3; Q = []
    for f in range(0, n, passo):
        sc.frame_set(f); upd(); vs = _malha(); q = {'q': f}
        for l in ('Left', 'Right'):
            d = dist_real(l, vs); q[l] = {'mm': None if d is None else round(d * 1000, 2), 'torn': tuple(rel(l + 'Foot')), 'ponta': tuple(rel(l + 'ToeBase'))}
        Q.append(q)
    res[nome] = {}
    for l in ('Left', 'Right'):
        linhas = []; ultimo_ar = -1
        for i in range(1, len(Q)):
            a0, a1 = Q[i - 1][l], Q[i][l]
            em = a0['mm'] is not None and a1['mm'] is not None and a0['mm'] <= CONTATO and a1['mm'] <= CONTATO
            if not em: ultimo_ar = i; continue
            dt = (Vector(a1['torn']) - Vector(a0['torn'])); dp = (Vector(a1['ponta']) - Vector(a0['ponta'])); dt.z = 0; dp.z = 0
            linhas.append((Q[i]['q'], round(dt.length * 1000, 1), round(dp.length * 1000, 1), i))
        depois = [x for x in linhas if x[3] > ultimo_ar]
        res[nome][l] = {'quadros_em_contato': len(linhas), 'maior_torn_mm_q': max([x[1] for x in linhas], default=0.0), 'maior_ponta_mm_q': max([x[2] for x in linhas], default=0.0),
                        'pouso_q': Q[ultimo_ar]['q'] if ultimo_ar >= 0 else 0, 'total_torn_depois_do_pouso_mm': round(sum(x[1] for x in depois), 1), 'total_ponta_depois_do_pouso_mm': round(sum(x[2] for x in depois), 1),
                        'por_quadro': [x[:3] for x in linhas]}
        r = res[nome][l]
        print(f"{nome} pé {'E' if l == 'Left' else 'D'}: em contato em {r['quadros_em_contato']} quadros | maior deslize por quadro: tornozelo {r['maior_torn_mm_q']} mm, ponta {r['maior_ponta_mm_q']} mm | depois do pouso (q{r['pouso_q']}): tornozelo {r['total_torn_depois_do_pouso_mm']} mm, ponta {r['total_ponta_depois_do_pouso_mm']} mm")
        if nome == "xl_remar_sai_v2": print("     (quadro, tornozelo mm, ponta mm):", r['por_quadro'])
json.dump(res, open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/deslize_medidas.json", "w"), indent=1)
print("deslize medido (passo 3 nas ações com mais de 60 quadros)")
