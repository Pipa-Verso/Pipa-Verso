import bpy, math
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\parado.py", encoding="utf-8").read()
cab = src[:src.index("# ---- contato:")]
gg = {"__name__": "__dbg__", "bpy": bpy}; exec(compile(cab, "parado_dbg", "exec"), gg)
info, erros, phi = gg["pose"](0)
P = gg["P"]; O = gg["O"]
def r(v): return tuple(round(c, 3) for c in (v - O))
print("pedal D (centro)", r(gg["pedal"]("Right")), "| pedal E", r(gg["pedal"]("Left")))
for b in ("Hips", "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase", "LeftUpLeg", "LeftFoot"):
    print(b, r(P(b)))
print("phi", phi, "info", info)
