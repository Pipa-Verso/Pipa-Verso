import json
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
exec(open(AQUI + "/segurar_foto_pinca.py", encoding="utf-8").read())
foto = criar_foto()
z, r = buscar3()
json.dump(z, open(AQUI + "/pinca3.json", "w"))
print("busca:", [round(v, 3) for v in z], "vão %.1f mm, foto→olhos %.0f° a %.0f cm, pulso torção %.0f° dobra %.0f°" % (r[2] * 1000, r[3], r[4] * 100, r[5], r[6]))
NOME = "segurar_foto"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
foto.animation_data_clear()
rel, rel_cab, cru, pior = [], [], 0, 0
for fr in range(N):
    Mp = pose3(fr, z)
    tw, dob = pulso(M_); pior = max(pior, dob)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    foto.matrix_world = Mp; foto.keyframe_insert("location", frame=fr); foto.keyframe_insert("rotation_euler", frame=fr)
    if fr % 15 == 0: cru = max(cru, contato(M_, Mp)[0])
    Mo = Matrix((-L, U, F)).transposed().to_4x4(); Mo.translation = O
    loc, q, s = (Mo.inverted() @ Mp).decompose()
    rel.append(dict(pos=[round(loc.x, 5), round(loc.y, 5), round(loc.z, 5)], rot=[round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]))
    rel_cab.append([round(c, 5) for c in (Mo.inverted() @ olhos())])
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
json.dump(dict(acao=NOME, quadros=N, largura_m=W, altura_m=H, quadros_foto=rel, olhos=rel_cab), open(AQUI + "/foto_na_mao.json", "w"))
print("CONFERIDOR: pulso dobra pior %.0f°, mão atravessando o papel: %d arestas" % (pior, cru))
