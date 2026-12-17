# 18/10/2026 — gancho do Capítulo 2: cartaz lambe-lambe do Campeonato da Vila do Alto (arte cartaz_campeonato.png), papel A2
# (42 × 59,4 cm, 0,2 mm) colado num muro: bolhas de cola, leve ondulação do papel molhado de cola e o canto de baixo à direita
# descolando. Objetos sólidos: a parede é o plano y = 0 e o papel fica todo na frente dela (y < 0). Vai para Resenha_Laje.blend.
import bpy, bmesh, math, os
from mathutils import Vector, noise

AQUI = r"D:\Pipa Verse\Pipa-Verse\tools\historia\cap2\resenha"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\vila\Resenha_Laje.blend"
L, A, ESP = 0.42, 0.594, 0.0002
NX, NZ = 84, 118
COLA = 0.0003   # a camada de cola entre o papel e o muro

for o in [o for o in bpy.data.objects if o.name.startswith(("Cartaz_", "_MuroFoto"))]: bpy.data.objects.remove(o, do_unlink=True)
col = bpy.data.collections.get("Cartaz_Campeonato") or bpy.data.collections.new("Cartaz_Campeonato")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)

# ---------------------------------------------------------------- material: arte impressa, couché fosco, sujeira leve nas bordas
m = bpy.data.materials.get("Cartaz_Papel") or bpy.data.materials.new("Cartaz_Papel"); m.use_nodes = True
nt = m.node_tree; nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial"); b = nt.nodes.new("ShaderNodeBsdfPrincipled"); nt.links.new(b.outputs[0], out.inputs[0])
tx = nt.nodes.new("ShaderNodeTexImage"); tx.image = bpy.data.images.load(os.path.join(AQUI, "cartaz_campeonato.png"), check_existing=True)
nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 9.0; nz.inputs["Detail"].default_value = 10.0
uvn = nt.nodes.new("ShaderNodeTexCoord"); nt.links.new(uvn.outputs["UV"], nz.inputs["Vector"])
rmp = nt.nodes.new("ShaderNodeValToRGB"); rmp.color_ramp.elements[0].position = 0.45; rmp.color_ramp.elements[1].position = 0.75
rmp.color_ramp.elements[0].color = (1, 1, 1, 1); rmp.color_ramp.elements[1].color = (0.82, 0.78, 0.70, 1)
nt.links.new(nz.outputs["Fac"], rmp.inputs["Fac"])
mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs["Factor"].default_value = 0.55
nt.links.new(tx.outputs["Color"], mul.inputs["A"]); nt.links.new(rmp.outputs["Color"], mul.inputs["B"]); nt.links.new(mul.outputs["Result"], b.inputs["Base Color"])
b.inputs["Roughness"].default_value = 0.55
bp = nt.nodes.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = 0.12; bp.inputs["Distance"].default_value = 0.0004
nz2 = nt.nodes.new("ShaderNodeTexNoise"); nz2.inputs["Scale"].default_value = 420.0; nt.links.new(uvn.outputs["UV"], nz2.inputs["Vector"])
nt.links.new(nz2.outputs["Fac"], bp.inputs["Height"]); nt.links.new(bp.outputs["Normal"], b.inputs["Normal"])
mv = bpy.data.materials.get("Cartaz_Verso") or bpy.data.materials.new("Cartaz_Verso"); mv.use_nodes = True
mv.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.86, 0.84, 0.80, 1)
mv.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8

# ---------------------------------------------------------------- malha do papel: frente para −Y, colado em y = −COLA
bolhas = [(0.12, 0.42, 0.035, 0.0025), (-0.10, 0.18, 0.028, 0.002), (0.05, 0.08, 0.022, 0.0015), (-0.14, 0.50, 0.02, 0.0012)]
bm = bmesh.new(); uv = bm.loops.layers.uv.new(); grade = []
for j in range(NZ + 1):
    linha = []
    for i in range(NX + 1):
        u, v = i / NX, j / NZ
        x, z = (u - 0.5) * L, v * A
        afasta = COLA + 0.0006 * (0.5 + 0.5 * noise.noise(Vector((x * 9, 0, z * 9))))   # ondulação do papel com cola
        for bx, bz, br, bh in bolhas:
            dd = ((x - bx) ** 2 + (z - bz) ** 2) / br ** 2
            if dd < 1: afasta += bh * (1 - dd) ** 2
        # canto de baixo à direita descolando (curva para fora, 6 cm de aba)
        cx, cz = L / 2 - x, z
        aba = max(0.0, 0.06 - (cx + cz) / 1.4142)
        if aba > 0: afasta += 0.35 * aba ** 1.6 / 0.06 ** 0.6
        linha.append(bm.verts.new((x, -afasta, z)))
    grade.append(linha)
for j in range(NZ):
    for i in range(NX):
        f = bm.faces.new((grade[j][i], grade[j][i + 1], grade[j + 1][i + 1], grade[j + 1][i]))
        for l, (di, dj) in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
            l[uv].uv = ((i + di) / NX, (j + dj) / NZ)
for f in bm.faces: f.normal_update()
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
if bm.faces[0].normal.y > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)   # frente (arte) para −Y
me = bpy.data.meshes.new("Cartaz_Campeonato"); bm.to_mesh(me); bm.free()
for p in me.polygons: p.use_smooth = True
o = bpy.data.objects.new("Cartaz_Campeonato", me); col.objects.link(o)
me.materials.append(m); me.materials.append(mv)
s = o.modifiers.new("espessura", "SOLIDIFY"); s.thickness = ESP; s.offset = 1.0; s.material_offset = 1   # o verso fica do lado do muro
o.location = (2.0, 0.0, 1.0)   # longe do lanche, só para mostrar; no jogo vai num muro de verdade

# ---------------------------------------------------------------- muro só para a foto (reboco pintado)
bpy.ops.mesh.primitive_plane_add(size=1.0); mu = bpy.context.object; mu.name = "_MuroFoto"
for c in list(mu.users_collection): c.objects.unlink(mu)
col.objects.link(mu)
mu.scale = (1.4, 1.6, 1); mu.rotation_euler = (math.radians(90), 0, 0); mu.location = (2.0, 0.0, 1.3)
mm = bpy.data.materials.get("_Reboco") or bpy.data.materials.new("_Reboco"); mm.use_nodes = True
bb = mm.node_tree.nodes["Principled BSDF"]; bb.inputs["Base Color"].default_value = (0.78, 0.72, 0.62, 1); bb.inputs["Roughness"].default_value = 0.95
mu.data.materials.append(mm)
bpy.context.view_layer.update()

# ---------------------------------------------------------------- conferência: nada atrás do muro (plano y = 0)
dg = bpy.context.evaluated_depsgraph_get(); oe = o.evaluated_get(dg); mm2 = oe.to_mesh()
ys = [(o.matrix_world @ v.co).y for v in mm2.vertices]; oe.to_mesh_clear()
print(f"papel: y máx {1000 * max(ys):+.2f} mm (≤ 0 = na frente do muro), afastamento máx {1000 * -min(ys):.1f} mm, vértices {len(ys)}")
bpy.ops.wm.save_as_mainfile(filepath=SAIDA); print("salvo", SAIDA)
