# Pega no cabo pela MALHA (29/10): palma encostada no cabo e cada falange dobra até tocar o cabo (sem entrar).
# Roda depois do gerar.py (usa PEGA, FIXO, pose_quadro, VAS, R_CABO). Grava pega_cabo.json.
import bpy, json, math
from mathutils import Vector, Quaternion

QUADRO = 18
C = bpy.data.objects["Default"]
GN = {g.index: g.name for g in C.vertex_groups}
DOM = {}
for v in C.data.vertices:
    if v.groups:
        DOM[v.index] = GN[max(v.groups, key=lambda x: x.weight).group]

def verts_de(nomes):
    s = set(nomes); return [i for i, n in DOM.items() if n in s]

def folga(idx):
    dg = bpy.context.evaluated_depsgraph_get(); ev = C.evaluated_get(dg); me = ev.to_mesh(); M = C.matrix_world
    B = VAS.matrix_world.translation.copy(); d = VAS.matrix_world.to_3x3().col[2].normalized()
    m = 9.0
    for i in idx:
        w = M @ me.vertices[i].co - B; s_ = w.dot(d)
        if s_ < 0.25: continue
        m = min(m, (w - d * s_).length - R_CABO)
    ev.to_mesh_clear()
    return m

base = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\agentes_29-10\gari\novo_varrer\pega_escada.json"))
ID = [1.0, 0.0, 0.0, 0.0]
FIXO.clear(); FIXO.update({"Left": (-1, 180), "Right": (1, 215)})
ARM.animation_data.action = None; VAS.animation_data.action = None
rel = {}
for lado in ("Left", "Right"):
    pl0 = Vector(base[lado]["ponto_local"]); al = Vector(base[lado]["eixo_local"]).normalized()
    u = -pl0; u = (u - al * u.dot(al)).normalized()          # do eixo do cabo para o pulso (lado da palma)
    PEGA[lado]["ded"] = {n: ID for n in base[lado]["ded"]}
    palma = verts_de([lado + "HandBind"])
    # 1) palma encostada: desliza a mão em u até a palma ficar a ~0,5 mm do cabo
    melhor = None
    for k in range(-14, 15):
        dl = k * 0.002
        PEGA[lado]["ponto_local"] = list(pl0 + u * dl)
        pose_quadro(QUADRO)
        f = folga(palma)
        sc = abs(f - 0.0005) + (1 if f < 0 else 0)
        if melhor is None or sc < melhor[0]: melhor = (sc, dl, f)
    PEGA[lado]["ponto_local"] = list(pl0 + u * melhor[1])
    pose_quadro(QUADRO)
    # 2) dedos: cada falange dobra no eixo da pega aprovada até a malha tocar o cabo (≤ 1 mm), sem entrar
    ded = {}
    for dd in ("Index", "Middle", "Ring", "Pinky", "Thumb"):
        for j in (1, 2, 3):
            n = f"{lado}Hand{dd}{j}"
            q0 = Quaternion(base[lado]["ded"][n])
            eixo = q0.axis if q0.angle > 1e-3 else Vector((1, 0, 0))
            seg = verts_de([f"{lado}Hand{dd}{x}Bind" for x in range(j, 4)])
            pb = ARM.pose.bones[n]
            ang_ok = 0
            if dd == "Thumb":                    # polegar: melhor ângulo (dos dois lados) que encosta sem entrar
                best = None
                for a in range(-90, 91, 3):
                    pb.rotation_quaternion = Quaternion(eixo, math.radians(a)); bpy.context.view_layer.update()
                    f = folga(seg); sc = abs(f - 0.0005) if f >= 0 else 1 - f
                    if best is None or sc < best[0]: best = (sc, a)
                ang_ok = best[1]
            else:
              for a in range(0, 101, 3):
                pb.rotation_quaternion = Quaternion(eixo, math.radians(a)); bpy.context.view_layer.update()
                f = folga(seg)
                if f < 0: break
                ang_ok = a
                if f <= 0.001: break
            pb.rotation_quaternion = Quaternion(eixo, math.radians(ang_ok)); bpy.context.view_layer.update()
            ded[n] = list(pb.rotation_quaternion)
    for n in base[lado]["ded"]:
        ded.setdefault(n, ID)
    PEGA[lado]["ded"] = ded
    rel[lado] = {"desliza_mm": round(melhor[1] * 1000), "palma_mm": round(melhor[2] * 1000, 1),
                 "dedos_graus": {k.replace(lado + "Hand", ""): round(math.degrees(Quaternion(v).angle)) for k, v in ded.items() if "Bind" not in k}}
json.dump(PEGA, open(r"D:\Pipa Verse\Pipa-Verse\tools\agentes_29-10\gari\novo_varrer\pega_cabo.json", "w"))
