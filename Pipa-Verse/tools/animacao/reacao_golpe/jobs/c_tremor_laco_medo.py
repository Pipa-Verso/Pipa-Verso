ACAO_T="andar_com_medo"
import bpy
ACAO = globals().get("ACAO_T", "andar_apressado")
G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions[ACAO]; sc = bpy.context.scene
q0, q1 = map(int, bpy.data.actions[ACAO].frame_range); N = q1 - q0   # quadro q1 == q0
OS = ("Hips", "Spine2", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftFoot", "RightFoot", "LeftLeg", "RightLeg")
pos = {}
for f in range(N):
    sc.frame_set(f); bpy.context.view_layer.update(); pos[f] = {b: (G.matrix_world @ G.pose.bones[b].head).copy() for b in OS}
sc.frame_set(N); bpy.context.view_layer.update()
dif = max((G.matrix_world @ G.pose.bones[b].head - pos[0][b]).length for b in OS)
trem = []
for b in OS:
    acc = {k: (pos[(k + 1) % N][b] - pos[k][b]) - (pos[k][b] - pos[(k - 1) % N][b]) for k in range(N)}
    for k in range(N):
        a, p, n = acc[k], acc[(k - 1) % N], acc[(k + 1) % N]
        if min(a.length, p.length, n.length) > 0.004 and a.dot(p) < 0 and a.dot(n) < 0: trem.append((b, k))
print(ACAO, "laço: quadro", N, "x quadro 0 dif máx (mm):", round(dif * 1000, 3), "| TREMOR periódico:", len(trem), trem)
sc.frame_set(0)
