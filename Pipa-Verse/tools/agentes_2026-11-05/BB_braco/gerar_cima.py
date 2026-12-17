# BB (05/11) — gera a ação "segurar_foto_cima" (60 quadros, ciclo de respiração como a aprovada) + a foto, confere TODOS os
# quadros (biomecânica, torção nos Twist, pinça na pele, nada atravessa o papel, membro × corpo) e exporta para unity_stage/.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
exec(open(BB + "/cima_lib.py", encoding="utf-8").read())
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/exportar_pose_json_skate.py", encoding="utf-8").read())
corpo3(0); REL_C = rel_cima(); V = json.load(open(BB + "/cima.json"))
NOME = "segurar_foto_cima"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True
G.animation_data.action = acao
MFS = []; pior = {}; rel = []
def piora(k, x):
    if k not in pior or abs(x) > abs(pior[k]): pior[k] = x
for fr in range(N):
    Mf, err = montar_c(fr, V)
    for pb in G.pose.bones:
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    MFS.append(Mf.copy())
    m = BIO.medir(); fora = BIO.fora(m)
    pts, tris_ = _avaliar(); M = Mf @ Matrix.Translation(((W / 2 - CX), -(H / 2 - SOBE), 0))
    _, r = quadro_pega(XD[11:14], pts); rt, ro, med = atravessa(M, pts)
    cc = colisao_corpo(pts, tris_)
    piora("alcance_mm", err * 1000); piora("fora", len(fora)); piora("torcao_total", TW[M_]); piora("twist3_osso", TW[M_] * 0.75)
    for k in ("Right_punho", "Right_punho_lat", "Right_cotovelo_flex", "Left_punho", "Left_punho_lat", "Left_cotovelo_flex", "pescoco_flex"):
        if k in m: piora(k, m[k])
    piora("vao_pele_mm", r["gap"] * 1000); piora("polegar_atras", rt); piora("dedos_atravessando", ro); piora("cruzando", cruzando(Mf))
    piora("dedos_vs_vertical", dedos_para_cima())
    piora("corpo_menor_mm", min(x[0] for x in cc.values())); piora("corpo_vertices_dentro", sum(x[1] for x in cc.values()))
    if fora: print("FORA q", fr, fora)
G.animation_data.action = acao
foto.animation_data_clear(); foto.rotation_mode = 'QUATERNION'
for fr, Mf in enumerate(MFS):
    foto.matrix_world = Mf; foto.keyframe_insert("location", frame=fr); foto.keyframe_insert("rotation_quaternion", frame=fr)
foto.animation_data.action.name = NOME + "_foto"; foto.animation_data.action.use_fake_user = True
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print("CONFERIDOR (60 quadros):", {k: (round(v, 1) if isinstance(v, float) else v) for k, v in pior.items()})
pior_b, fora_b = BIO.conferir_acao(NOME, passo=1); print(Biomecanica.resumo(pior_b, fora_b))
G.animation_data.action = acao
# exporta (para tools, NÃO para Assets)
UN = BB + "/unity_stage/"; os.makedirs(UN, exist_ok=True)
d = exportar(NOME, G, UN + "pose_segurar_foto.json")
Gi = G.matrix_world.inverted(); q = []
for Mf in MFS:
    p, r_, s = (Gi @ Mf).decompose(); w, x, y, z = r_.w, r_.x, -r_.z, r_.y
    if w < 0: w, x, y, z = -w, -x, -y, -z
    q += [round(-p.x, 5), round(p.z, 5), round(-p.y, 5), round(x, 6), round(y, 6), round(z, 6), round(w, 6)]
json.dump(dict(quadros=len(q) // 7, largura_m=W, altura_m=round(H, 5), q=q), open(UN + "foto_na_mao_quadros.json", "w"))
json.dump(pior, open(BB + "/conferencia_segurar_cima.json", "w"), indent=1)
print("exportado", d["quadros"], "quadros")
