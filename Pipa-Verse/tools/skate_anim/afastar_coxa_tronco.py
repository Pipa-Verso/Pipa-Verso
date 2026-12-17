# 18/10/2026 — Lei: nada entra em nada. No agachamento do ollie a coxa encosta na barriga (perna×corpo 5,7 mm, q6). Em cada quadro
# em que alguma perna entra no corpo, o tronco (Spine) inclina para trás em passos de 1° (máx. 15°) até sair; o ângulo é
# suavizado entre quadros vizinhos (sem tranco) e gravado só no Spine. Uso: ACAO_AF = "..." → exec
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
a = bpy.data.actions[ACAO_AF]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions.get(ACAO_AF + "_skate"); n = int(a.frame_range[1]) + 1
def pen():
    vs = _malha(); return max(medir_membro(mb, vs)['corpo'][0] for mb in ('perna_Left', 'perna_Right'))
def inclinar(ang):
    fp, rp, upp = bio._frame('Hips'); girar_em(P['Spine'], Wi.to_3x3() @ rp, rad(ang))
angs = []
for f in range(n):
    sc.frame_set(f); upd(); p0 = pen(); ang = 0.0
    if p0 > 0.0005:
        for sg in (1, -1):
            for k in range(1, 16):
                sc.frame_set(f); upd(); inclinar(sg * k)
                if pen() <= 0.0003: ang = sg * k; break
            if ang: break
    angs.append(ang); print("q", f, "entra", round(p0 * 1000, 1), "mm → tronco", ang, "°")
# suaviza: cada quadro recebe o maior |ângulo| dos vizinhos com rampa (±3 quadros)
sm = []
for f in range(n):
    v = 0.0
    for k in range(-3, 4):
        if 0 <= f + k < n and abs(angs[f + k]) > 0: v = max(v, abs(angs[f + k]) * (1 - abs(k) / 4.0), key=abs) if False else (angs[f + k] * (1 - abs(k) / 4.0) if abs(angs[f + k] * (1 - abs(k) / 4.0)) > abs(v) else v)
    sm.append(v)
poses = []
for f in range(n):
    sc.frame_set(f); upd()
    if sm[f]: inclinar(sm[f])
    poses.append(P['Spine'].rotation_quaternion.copy())
for f, q in enumerate(poses):
    P['Spine'].rotation_quaternion = q; P['Spine'].keyframe_insert('rotation_quaternion', frame=f)
pior = 0.0
for f in range(n):
    sc.frame_set(f); upd(); pior = max(pior, pen())
print("AFASTAR", ACAO_AF, "ângulos", [round(x, 1) for x in sm], "| perna×corpo depois", round(pior * 1000, 1), "mm")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
