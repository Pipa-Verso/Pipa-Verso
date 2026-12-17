# 16/10/2026 — braço estendido (pose4) + PEGA pelo contato real: polpa do polegar encostada na frente do papel, polpa do
# indicador encostada atrás, nada da mão atravessando. Ajusta só os dedos da pinça e a foto entre eles (presa na mão).
import json
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
exec(open(AQUI + "/pinca4_gerar.py", encoding="utf-8").read().split("NOME = \"segurar_foto\"")[0])
VT = [i for i, d in enumerate(DONO) if d.startswith(M_ + "HandThumb")]
VI = [i for i, d in enumerate(DONO) if d.startswith(M_ + "HandIndex")]
VM = [i for i, d in enumerate(DONO) if d.startswith(M_ + "Hand")]

def medir(Mp):
    """(polegar: menor distância da pele à frente do papel, indicador: menor distância atrás, arestas atravessando)"""
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); Wmx = MESH.matrix_world; inv = Mp.inverted()
    loc = {i: inv @ (Wmx @ me.vertices[i].co) for i in VM}
    dentro = lambda q: abs(q.x) <= W / 2 and abs(q.y) <= H / 2
    zt = [loc[i].z for i in VT if dentro(loc[i])]; zi = [loc[i].z for i in VI if dentro(loc[i])]
    cru = 0
    for e in me.edges:
        a, b = e.vertices
        if a in loc and b in loc and (loc[a].z > 0) != (loc[b].z > 0):
            t = loc[a].z / (loc[a].z - loc[b].z); p = loc[a].lerp(loc[b], t)
            if dentro(p): cru += 1
    MESH.evaluated_get(dg).to_mesh_clear()
    return (min(zt) if zt else 0.05), (-max(zi) if zi else 0.05), cru

def montar(fr, v):
    """v = [deslocamento da foto ao longo da normal, ao longo de x, ao longo de y, dobra do indicador, polegar fechar, polegar opor]"""
    corpo3(fr)
    fase = 2 * math.pi * fr / N
    l = M_; sh = P(l + "Arm"); polo = sh - U * 0.35 + fora_de(l) * 0.25 - F * 0.05
    ik2(l + "Arm", l + "ForeArm", l + "Hand", P_MAO + F * AVANCO + U * (0.004 * math.sin(fase)), polo)
    Mh2 = Wm(l + "Hand"); Rn = R_MAO.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    pinca_formar(l, [0, 0, 0, v[3], v[4], v[5], v[6]]); upd()
    return Wm(l + "Hand") @ REL @ Matrix.Translation((v[1], v[2], v[0]))

def nota(v):
    t, i, c = medir(montar(0, v))
    alvo = 0.0004                                   # cada polpa a ~0,4 mm do papel (encostada)
    return c * 0.01 + abs(t - alvo) + abs(i - alvo) + (0.02 if t < 0 or i < 0 else 0), t, i, c

v = json.load(open(AQUI + "/pinca5.json")) + [Z[9]]
melhor = nota(v); passo = [0.003, 0.003, 0.003, 5.0, 6.0, 6.0, 8.0]
for rodada in range(12):
    for k in range(7):
        for s in (1, -1):
            u = list(v); u[k] += s * passo[k]; r = nota(u)
            if r[0] < melhor[0]: melhor, v = r, u
    passo = [p * 0.6 for p in passo]
json.dump(v, open(AQUI + "/pinca5.json", "w"))
print("pega: polegar a %.1f mm do papel (frente), indicador a %.1f mm (atrás), atravessando %d" % (melhor[1] * 1000, melhor[2] * 1000, melhor[3]))

NOME = "segurar_foto"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
foto.animation_data_clear()
rel, rel_cab, pior = [], [], (0, 0, 0)
for fr in range(N):
    Mp = montar(fr, v)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    foto.matrix_world = Mp; foto.keyframe_insert("location", frame=fr); foto.keyframe_insert("rotation_euler", frame=fr)
    if fr % 10 == 0:
        t, i, c = medir(Mp); pior = (max(pior[0], t), max(pior[1], i), max(pior[2], c))
    Mo = Matrix((-L, U, F)).transposed().to_4x4(); Mo.translation = O
    loc, q, s = (Mo.inverted() @ Mp).decompose()
    rel.append(dict(pos=[round(loc.x, 5), round(loc.y, 5), round(loc.z, 5)], rot=[round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]))
    rel_cab.append([round(c, 5) for c in (Mo.inverted() @ olhos())])
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
json.dump(dict(acao=NOME, quadros=N, largura_m=W, altura_m=H, quadros_foto=rel, olhos=rel_cab), open(AQUI + "/foto_na_mao.json", "w"))
tw, dob = pulso(M_)
print("CONFERIDOR (todos os quadros): polegar até o papel ≤ %.1f mm, indicador ≤ %.1f mm, atravessando ≤ %d; pulso dobra %.0f° torção %.0f°; foto a %.0f cm dos olhos" %
      (pior[0] * 1000, pior[1] * 1000, pior[2], dob, tw, (olhos() - montar(0, v).translation).length * 100))
