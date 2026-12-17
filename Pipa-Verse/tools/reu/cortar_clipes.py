# 2B-reu: corta a ação mestra "reu_completo" nas 4 ações das fases (quadros recomeçam em 0) — para o 2A usar no código.
# Só o esqueleto (os objetos pedra/meada/linha ficam na ação mestra, para ver no Blender).
import bpy
FASES = {"reu_pegar": (0, 60), "reu_girar": (60, 84), "reu_arremessar": (108, 162), "reu_puxar": (162, 192)}
def cortar(mestra="reu_completo"):
    G = bpy.data.objects["Genies"]; src = bpy.data.actions[mestra]
    fcs_src = [fc for fc in src.layers[0].strips[0].channelbag(src.slots[0]).fcurves]
    out = {}
    for nome, (a, b) in FASES.items():
        velho = bpy.data.actions.get(nome)
        if velho: bpy.data.actions.remove(velho)
        act = bpy.data.actions.new(nome); act.use_fake_user = True
        slot = act.slots.new('OBJECT', G.name)
        lay = act.layers.new("Layer"); st = lay.strips.new(type='KEYFRAME'); cb = st.channelbag(slot, ensure=True)
        for fc in fcs_src:
            n = cb.fcurves.new(fc.data_path, index=fc.array_index, group_name=fc.group.name if fc.group else "")
            vals = [fc.evaluate(q) for q in range(a, b + 1)]
            n.keyframe_points.add(len(vals))
            co = []
            for i, v in enumerate(vals): co += [float(i), v]
            n.keyframe_points.foreach_set("co", co); n.keyframe_points.foreach_set("interpolation", [1] * len(vals)); n.update()
        out[nome] = (a, b, b - a, round((b - a) / 30.0, 3))
    return out
