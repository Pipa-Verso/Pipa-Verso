ETAPA = "gerar"
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/pegar_cima.py", encoding="utf-8").read())
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/exportar_pose_json_skate.py", encoding="utf-8").read())
import time; t0 = time.time()
p = PRM; K = chaves(p); acao = bpy.data.actions[NOME]
PREV.update(Middle=0.0, Index=0.0); AJ_GER = dict(AJ_DEDOS); ESQ_GER = dict(ESQ); AJ_DEDOS.clear()
# conferência de TODOS os quadros (refaz cada quadro igual ao gerado e mede)
pior = {}; MFS = []; ruins = []
def piora(k, x):
    if k not in pior or abs(x) > abs(pior[k]): pior[k] = x
VM = [i for i, d in enumerate(DONO) if d.startswith(M_ + "Hand")]
for f in range(N_TOT):
    CONTATO.clear(); Mf, err = montar(min(f, F_FIM), p, K); MFS.append(Mf.copy())
    m = BIO.medir(); fo = BIO.fora(m); pts, tris_ = _avaliar(); cc = colisao_corpo(pts, tris_)
    piora("torcao", TORCAO[M_]); piora("twist3_osso", TORCAO[M_] * 0.75)
    for k in ("Right_punho", "Right_punho_lat", "Right_cotovelo_flex", "Left_punho", "Left_punho_lat", "Right_tornozelo", "Left_tornozelo", "Right_joelho_flex", "Left_joelho_flex", "Right_quadril_flex", "coluna_flex", "pescoco_flex"):
        if k in m: piora(k, m[k])
    menor = min(x[0] for x in cc.values()); piora("corpo_menor_mm", menor); piora("corpo_vertices_dentro", sum(x[1] for x in cc.values()))
    zm = min(pts[i].z for i in VM) - O.z; piora("mao_chao_min_mm", zm * 1000)
    if f > F_PEGA - 1 and f in CONTATO: piora("vao_pinca_mm", CONTATO[f] * 1000)
    cr = cruzando(Mf); piora("mao_atravessa_foto", cr)
    if fo or menor < 0 or cr: ruins.append((f, fo, {k: x for k, x in cc.items() if x[0] < 0}, cr))
print("CONFERIDOR pegar (84 quadros):", {k: (round(v, 1) if isinstance(v, float) else v) for k, v in pior.items()})
print("quadros com problema:", ruins[:30]); print("dedos ajustados (geração):", AJ_GER); print("mão esquerda afastada mm:", {k: v for k, v in ESQ_GER.items() if v})
G.animation_data.action = acao
pb_, fb_ = BIO.conferir_acao(NOME, passo=1); print(Biomecanica.resumo(pb_, fb_))
UN = BB + "/unity_stage/"
d = exportar(NOME, G, UN + "pose_pegar_foto_chao.json")
Gi = G.matrix_world.inverted(); q = []
for Mf in MFS:
    pp, r_, s = (Gi @ Mf).decompose(); w, x, y, z = r_.w, r_.x, -r_.z, r_.y
    if w < 0: w, x, y, z = -w, -x, -y, -z
    q += [round(-pp.x, 5), round(pp.z, 5), round(-pp.y, 5), round(x, 6), round(y, 6), round(z, 6), round(w, 6)]
json.dump(dict(quadros=len(q) // 7, d=p["d"], e=p["e"], psi=p["psi"], quadro_pega=F_PEGA, largura_m=0.15, altura_m=round(H, 5), q=q), open(UN + "pegar_foto_chao_quadros.json", "w"))
json.dump(dict(pior=pior, ruins=ruins), open(BB + "/conferencia_pegar.json", "w"), indent=1, default=str)
print("exportado", d["quadros"], "quadros", "%.0fs" % (time.time() - t0))
