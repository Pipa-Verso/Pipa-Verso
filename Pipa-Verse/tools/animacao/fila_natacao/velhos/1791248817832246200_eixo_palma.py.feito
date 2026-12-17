import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
def P(b): return G.matrix_world @ G.pose.bones[b].head
print([b.name for b in G.pose.bones if "Left" in b.name and ("Hand" in b.name or "Thumb" in b.name or "Index" in b.name or "Pinky" in b.name or "Middle" in b.name)])
for l in ("Left", "Right"):
    nomes = [b.name for b in G.pose.bones if b.name.startswith(l)]
    def ach(k): return next((n for n in nomes if k in n and n.endswith("1")), None)
    idx, pin, mid, tho = ach("Index"), ach("Pinky"), ach("Middle"), ach("Thumb")
    h = P(l + "Hand"); dedos = (P(mid) - h).normalized(); lado = (P(idx) - P(pin)).normalized()
    n = dedos.cross(lado).normalized(); polegar = P(tho) - h
    if n.dot(polegar - dedos * polegar.dot(dedos)) < 0: n = -n            # polegar fica do lado da palma
    R = (G.matrix_world @ G.pose.bones[l + "Hand"].matrix).to_3x3().normalized()
    loc = R.inverted() @ n
    print(l, idx, pin, mid, tho, "palma (mundo):", tuple(round(x, 2) for x in n), "palma (local da mao):", tuple(round(x, 2) for x in loc))
