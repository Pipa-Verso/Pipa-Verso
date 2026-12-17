# 16/10/2026 — Eduardo: "tá bom desse jeito, só o braço precisa ficar estendido pra frente". A PEGA aprovada (mão, dedos e
# foto presa na pinça) fica idêntica: a foto vai grudada na mão (mesmo referencial da mão) e a mão mantém a mesma rotação no
# mundo; só o braço estica, levando a mão para a frente.
import json
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
exec(open(AQUI + "/segurar_foto_pinca.py", encoding="utf-8").read())
# a pega aprovada foi feita com a pele medida a 12 mm do canto (versão que estava na tela quando o Eduardo aprovou)
_src = open(AQUI + "/segurar_foto_pinca.py", encoding="utf-8").read()
exec(_src[_src.index("_pinca_foto_osso = pinca_foto"):].replace("_pinca_foto_osso = pinca_foto", "_pinca_foto_osso = _pinca_foto_osso").replace("< 0.025 and", "< 0.012 and"))
Z = json.load(open(AQUI + "/pinca_APROVADA_pega_2026-10-16.json"))
foto = criar_foto()
corpo3(0)
M_ok, vao = pinca_foto(M_, Z)
Mh_ok = Wm(M_ + "Hand")
REL = Mh_ok.inverted() @ M_ok                      # foto no referencial da mão (fica sempre igual)
R_MAO = Mh_ok.to_3x3().normalized()
P_MAO = Mh_ok.translation.copy()
print("pega aprovada: vão %.1f mm, foto a %.0f cm dos olhos" % (vao * 1000, (olhos() - M_ok.translation).length * 100))
AVANCO = 0.13                                      # a mão vai 13 cm para a frente (braço estendido)

def pose4(fr):
    corpo3(fr)
    fase = 2 * math.pi * fr / N
    l = M_; sh = P(l + "Arm"); polo = sh - U * 0.35 + fora_de(l) * 0.25 - F * 0.05
    alvo = P_MAO + F * AVANCO + U * (0.004 * math.sin(fase))
    ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
    Mh2 = Wm(l + "Hand"); Rn = R_MAO.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    pinca_formar(l, [0, 0, 0, Z[6], Z[7], Z[8], Z[9]]); upd()
    return Wm(l + "Hand") @ REL

NOME = "segurar_foto"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
foto.animation_data_clear()
rel, rel_cab, cru, pior_d, pior_t = [], [], 0, 0, 0
for fr in range(N):
    Mp = pose4(fr)
    tw, dob = pulso(M_); pior_d = max(pior_d, dob); pior_t = max(pior_t, tw)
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
Mp0 = pose4(0)
print("braço estendido: foto a %.0f cm dos olhos, mão a %.0f cm do ombro (braço %.0f cm)" % ((olhos() - Mp0.translation).length * 100,
      (P(M_ + "Hand") - P(M_ + "Arm")).length * 100, ((P(M_ + "Arm") - P(M_ + "ForeArm")).length + (P(M_ + "ForeArm") - P(M_ + "Hand")).length) * 100))
json.dump(dict(acao=NOME, quadros=N, largura_m=W, altura_m=H, quadros_foto=rel, olhos=rel_cab), open(AQUI + "/foto_na_mao.json", "w"))
print("CONFERIDOR: pulso dobra %.0f° torção %.0f°, mão atravessando o papel: %d arestas (a pega é a mesma da aprovada)" % (pior_d, pior_t, cru))
