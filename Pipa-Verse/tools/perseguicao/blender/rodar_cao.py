# Gera o galope de uma raça, confere e faz a folha de fotos de lado (todas as fases). Globais: RACA_, ACAO_, TAG_, AJUSTE_...
import bpy
from mathutils import Vector
B = "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/blender/"
def _ex(nome, g):
    exec(compile(open(B + nome, encoding="utf-8").read(), B + nome, "exec"), g); return g
RACA = globals().get("RACA_", "cur"); ACAO = globals().get("ACAO_", "cao_%s_galope_8ms" % RACA); TAG = globals().get("TAG_", "v")
gg = {k: v for k, v in globals().items() if k.endswith("_") and not k.startswith("__")}; gg["__name__"] = "galope"
G = _ex("galope_cao.py", gg)
res = {"gerar": G["gerar"](ACAO)}
ck = _ex("conferir_cao.py", {"__name__": "ck"})
res["conferir"] = ck["conferir"](RACA, ACAO, fps=G["FPS"])
if globals().get("FOTOS_", True):
    fo = _ex("foto.py", {"__name__": "foto"}); mo = _ex("montagem.py", {"__name__": "mont"})
    arm = bpy.data.objects[RACA + "_gamerig"]; arm.animation_data.action = bpy.data.actions[ACAO]
    x0 = arm.matrix_world.translation.x; alt = G["ALT"]["T"]
    lst = []
    outros = [o for o in bpy.data.objects if o.type in ('ARMATURE', 'MESH') and o.name != "Chao_ref" and o != arm and o.parent != arm]
    vis0 = {o.name: o.hide_viewport for o in outros}
    for o in outros: o.hide_viewport = True
    for f in range(0, G["T"], max(1, G["T"] // 20)):
        p = B + "fotos/%s_%s_lado_%02d.png" % (RACA, TAG, f)
        fo["foto"](p, Vector((x0, 0.0, alt * 0.75)), dist=alt * 4.8, az=180, el=4, lente=50, quadro=f); lst.append(p)
    res["folha"] = mo["montar"](lst, 5, B + "fotos/%s_%s_folha_lado.png" % (RACA, TAG), 0.25)
    for o in outros: o.hide_viewport = vis0[o.name]
result = res
