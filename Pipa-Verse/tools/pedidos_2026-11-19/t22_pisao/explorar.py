# T22 (22/11/2026): medidas da geometria do avatar na guarda q0, para planejar o pisão. Grava num arquivo e fecha o Blender.
import bpy, math, sys
W = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t22_pisao/"
B = "D:/Pipa Verse/Pipa-Verse/tools/animacao/kb/"
def rodar():
    out = []
    try:
        g = {"__name__": "golpe", "GOLPE": "chute_chao", "JOELHO_FORA": 0.05}
        exec(compile(open(B + "golpe_chao.py", encoding="utf-8").read(), B + "golpe_chao.py", "exec"), g)
        G = bpy.data.objects["Genies"]; sc = bpy.context.scene
        O, F, L, U = g["O"], g["F"], g["L"], g["U"]; P = g["P"]
        out.append("O %s F %s L %s H_ANK %.4f D_BOLA %.4f" % (tuple(round(x, 4) for x in O), tuple(round(x, 4) for x in F), tuple(round(x, 4) for x in L), g["g"]["H_ANK"] if "g" in g else -1, -1))
        G.animation_data.action = bpy.data.actions["kb_guarda_APROVADA"]; sc.frame_set(0); bpy.context.view_layer.update()
        def rel(v): d = v - O; return (round(d.dot(F), 3), round(d.dot(L), 3), round(v.z, 3))
        for b in ("Hips", "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg", "LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase", "Head", "LeftHand", "RightHand"):
            out.append("%s %s" % (b, rel(P(b))))
        for l in ("Left", "Right"):
            out.append("%s la %.3f lb %.3f" % (l, (P(l + "Leg") - P(l + "UpLeg")).length, (P(l + "Foot") - P(l + "Leg")).length))
        CORPO = bpy.data.objects["Default"]
        GRP = {gr.index: gr.name for gr in CORPO.vertex_groups}
        dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); M = CORPO.matrix_world
        vs = [M @ v.co for v in me.vertices]
        dono = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in CORPO.data.vertices]
        CORPO.evaluated_get(dg).to_mesh_clear()
        for l in ("Left", "Right"):
            idx = [i for i, d in enumerate(dono) if d.replace("Bind", "") in (l + "Foot", l + "ToeBase")]
            fr = [rel(vs[i]) for i in idx]
            out.append("%s pe malha: frente %.3f..%.3f lado %.3f..%.3f z %.4f..%.3f n=%d" % (l, min(f[0] for f in fr), max(f[0] for f in fr), min(f[1] for f in fr), max(f[1] for f in fr), min(f[2] for f in fr), max(f[2] for f in fr), len(idx)))
        # repouso (pose zerada): pé chapado — sola abaixo do tornozelo e extensão em relação ao tornozelo
        G.animation_data.action = None
        for pb in G.pose.bones: pb.matrix_basis.identity()
        bpy.context.view_layer.update()
        dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); vs = [M @ v.co for v in me.vertices]; CORPO.evaluated_get(dg).to_mesh_clear()
        for l in ("Right",):
            a = P(l + "Foot"); idx = [i for i, d in enumerate(dono) if d.replace("Bind", "") in (l + "Foot", l + "ToeBase")]
            out.append("repouso %s tornozelo z %.4f | sola min z %.4f | frente rel tornozelo %.3f..%.3f | lado %.3f..%.3f" % (
                l, a.z, min(vs[i].z for i in idx), min((vs[i] - a).dot(F) for i in idx), max((vs[i] - a).dot(F) for i in idx),
                min((vs[i] - a).dot(L) for i in idx), max((vs[i] - a).dot(L) for i in idx)))
        out.append("acoes: " + ", ".join(a.name for a in bpy.data.actions if a.name.startswith("kb_")))
        out.append("objetos visiveis: " + ", ".join(o.name for o in bpy.context.scene.objects if o.visible_get()))
    except Exception:
        import traceback; out.append(traceback.format_exc())
    open(W + "medidas/explorar.txt", "w", encoding="utf-8").write("\n".join(out))
    bpy.ops.wm.quit_blender()
    return None
bpy.app.timers.register(rodar, first_interval=2.0)
