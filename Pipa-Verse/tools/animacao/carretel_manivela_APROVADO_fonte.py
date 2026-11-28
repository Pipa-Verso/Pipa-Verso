# Carretel com manivela (05/10/2026, pedido do Eduardo): cópia do carretel do jogo (carretel_ref) com o puxador
# levado do centro da aba para perto da borda (vira manivela) e uma ponta de eixo no centro da outra aba, onde a mão
# esquerda segura. Malha no espaço local do modelo: eixo = Z, centro do tambor em z = 0,049, abas r 0,055.
import bpy, bmesh, math
from mathutils import Vector
src = bpy.data.objects["carretel_ref"]
old = bpy.data.objects.get("carretel_manivela")
if old: bpy.data.objects.remove(old, do_unlink=True)
me = src.data.copy(); me.name = "carretel_manivela"
ob = bpy.data.objects.new("carretel_manivela", me); bpy.context.scene.collection.objects.link(ob)
Z_ABA_D, Z_ABA_E = 0.049 + 0.055, 0.049 - 0.055        # faces de fora das abas (lado da manivela / lado do eixo)
DESLOC = 0.034                                          # puxador r 0,016 -> fica 5 mm para dentro da borda (0,055)
bm = bmesh.new(); bm.from_mesh(me)
pux = [v for v in bm.verts if v.co.z > Z_ABA_D - 0.0005 and math.hypot(v.co.x, v.co.y) < 0.02]
for v in pux: v.co.y += DESLOC
# ponta de eixo do outro lado: cilindro r 1,2 cm, 6 cm para fora, madeira
mad = [i for i, m in enumerate(me.materials) if m.name.startswith("madeira")][0]
r = bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=0.012, radius2=0.012, depth=0.060)
for v in r["verts"]: v.co.z += Z_ABA_E - 0.030
for f in {f for v in r["verts"] for f in v.link_faces}: f.material_index = mad; f.smooth = True
bm.to_mesh(me); bm.free()
print("vértices do puxador movidos:", len(pux))
# mostra parado ao lado do personagem, na escala do jogo, eixo deitado, aba da manivela virada para a câmera
ob.scale = (0.145 / 0.165,) * 3
ob.location = (4.45, 47.90, 0.95)
ob.rotation_mode = 'XYZ'; ob.rotation_euler = (0, math.radians(-90), 0)
src.hide_set(True)
for n in ("linha_ref",):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True)
