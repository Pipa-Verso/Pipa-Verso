# 16/10/2026 — Eduardo: "os dedos não estão segurando a foto, o dedão ficou do lado". A pega agora é medida pela POLPA
# da ponta de cada dedo: a polpa do polegar tem que estar SOBRE a frente da foto (dentro da borda) e encostada; a do
# indicador SOBRE as costas e encostada; nada da mão atravessando o papel. Foto centralizada e de frente (pinca6).
import json
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
_s = open(AQUI + "/pinca6_gerar.py", encoding="utf-8").read()
exec(_s.split("melhor = None")[0])
DIST6, DESCE6 = json.load(open(AQUI + "/pinca6.json"))
PT = [i for i, d in enumerate(DONO) if d == M_ + "HandThumb3Bind"]
PI = [i for i, d in enumerate(DONO) if d == M_ + "HandIndex3Bind"]

def montar7(fr, v):
    global REL_T, DEDOS
    REL_T = REL @ Matrix.Translation((v[1], v[2], v[0])) @ Matrix.Rotation(math.radians(v[7]), 4, 'Z') @ Matrix.Rotation(math.radians(v[8]), 4, 'X')
    DEDOS = [0, 0, 0, v[3], v[4], v[5], v[6], v[9]]
    return montar6(fr, DIST6, DESCE6)

def polpas(Mp):
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); Wmx = MESH.matrix_world; inv = Mp.inverted()
    q = lambda i: inv @ (Wmx @ me.vertices[i].co)
    t = min((q(i) for i in PT), key=lambda p: abs(p.z)); ix = min((q(i) for i in PI), key=lambda p: abs(p.z))
    MESH.evaluated_get(dg).to_mesh_clear()
    return t, ix

def fora_da_foto(p, margem=0.005):
    return max(0.0, abs(p.x) - (W / 2 - margem)) + max(0.0, abs(p.y) - (H / 2 - margem))

def nota7(v):
    Mp, err = montar7(0, v)
    t, i = polpas(Mp); zt, zi, cru = medir(Mp)
    n = (fora_da_foto(t) + fora_da_foto(i)) * 20 + abs(t.z - 0.0004) + abs(i.z + 0.0004) + cru * 0.01
    n += 0.05 if t.z < 0 else 0; n += 0.05 if i.z > 0 else 0; n += max(0.0, err - 0.003)
    tw, dob = pulso(M_); n += max(0, dob - 65) * 0.01 + max(0, tw - 15) * 0.01
    return n, t, i, cru, dob, tw

v = json.load(open(AQUI + "/pinca7.json")) + [-10.0]
# grade grossa no deslocamento da foto em relação à mão (põe o canto entre as polpas), depois descida em tudo
melhor, vbest = None, list(v)
for ty in (-50, -30, -10, 10, 30):
    for opor in (-10, 10, 30):
        u = list(v); u[9] = ty; u[5] = opor; r = nota7(u)
        if melhor is None or r[0] < melhor[0]: melhor, vbest = r, u
v = vbest; passo = [0.003, 0.004, 0.004, 6.0, 8.0, 8.0, 8.0, 8.0, 8.0, 10.0]
for rodada in range(12):
    for k in range(10):
        for sgn in (1, -1):
            u = list(v); u[k] += sgn * passo[k]; r = nota7(u)
            if r[0] < melhor[0]: melhor, v = r, u
    passo = [p * 0.65 for p in passo]
n, t, i, cru, dob, tw = melhor
print("polpa do polegar: %.1f mm da frente do papel, %s; polpa do indicador: %.1f mm das costas, %s; atravessando %d; pulso %.0f°/%.0f°"
      % (t.z * 1000, "SOBRE a foto" if fora_da_foto(t) == 0 else "FORA %.1f mm" % (fora_da_foto(t) * 1000),
         -i.z * 1000, "SOBRE a foto" if fora_da_foto(i) == 0 else "FORA %.1f mm" % (fora_da_foto(i) * 1000), cru, dob, tw))
json.dump(v, open(AQUI + "/pinca7.json", "w"))
NOME = "segurar_foto"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
foto.animation_data_clear()
rel, rel_cab, pior = [], [], [0, 0, 0, 0]
for fr in range(N):
    Mp, err = montar7(fr, v)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    foto.matrix_world = Mp; foto.keyframe_insert("location", frame=fr); foto.keyframe_insert("rotation_euler", frame=fr)
    if fr % 10 == 0:
        t, i = polpas(Mp); cru = medir(Mp)[2]
        pior = [max(pior[0], abs(t.z)), max(pior[1], abs(i.z)), max(pior[2], fora_da_foto(t) + fora_da_foto(i)), max(pior[3], cru)]
    Mo = Matrix((-L, U, F)).transposed().to_4x4(); Mo.translation = O
    loc, q, s = (Mo.inverted() @ Mp).decompose()
    rel.append(dict(pos=[round(loc.x, 5), round(loc.y, 5), round(loc.z, 5)], rot=[round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]))
    rel_cab.append([round(c, 5) for c in (Mo.inverted() @ olhos())])
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
json.dump(dict(acao=NOME, quadros=N, largura_m=W, altura_m=H, quadros_foto=rel, olhos=rel_cab), open(AQUI + "/foto_na_mao.json", "w"))
print("CONFERIDOR (todos os quadros): polpa do polegar ≤ %.1f mm do papel, polpa do indicador ≤ %.1f mm, polpas fora da foto ≤ %.1f mm, atravessando ≤ %d"
      % (pior[0] * 1000, pior[1] * 1000, pior[2] * 1000, pior[3]))
