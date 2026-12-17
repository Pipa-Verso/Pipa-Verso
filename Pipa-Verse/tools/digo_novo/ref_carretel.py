# Carretel e linha de REFERÊNCIA (só para olhar a pose; não vão para o Unity), pela regra do jogo (Objetos.CarretelNaMao):
# eixo = 2º eixo principal dos vértices da mão (polegar↔mindinho), tambor afastado 0,42·comprimento do centro da mão.
import bpy, numpy as np
from mathutils import Vector, Matrix
COMP = 0.15; RAIO = 0.035
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
def _obj(nome, raio, prof):
    o = bpy.data.objects.get(nome)
    if o is None:
        me = bpy.data.meshes.new(nome); o = bpy.data.objects.new(nome, me); bpy.context.scene.collection.objects.link(o)
        import bmesh; bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=raio, radius2=raio, depth=prof); bm.to_mesh(me); bm.free()
        mat = bpy.data.materials.new(nome + "_mat"); mat.diffuse_color = (0.85, 0.75, 0.2, 1) if "carretel" in nome else (0.95, 0.95, 0.95, 1)
        mat.use_nodes = True; mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = mat.diffuse_color; me.materials.append(mat)
    o.hide_set(False); o.hide_render = False; return o
def atualizar(sinal=1.0, dir_pipa=Vector((0, -0.75, 0.66))):
    bpy.context.view_layer.update()
    ev = M.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh(); nv = len(me.vertices)
    co = np.empty(nv * 3); me.vertices.foreach_get("co", co); ev.to_mesh_clear(); W = np.array(M.matrix_world); co = co.reshape(-1, 3) @ W[:3, :3].T + W[:3, 3]
    gi = M.vertex_groups["RightHand"].index
    idx = [v.index for v in M.data.vertices if any(g.group == gi and g.weight >= 0.5 for g in v.groups)]
    P = co[idx]; c = P.mean(0); C = np.cov((P - c).T); w, V = np.linalg.eigh(C)
    dedos = V[:, 2]; lat = V[:, 1]
    pulso = np.array(R.matrix_world @ R.pose.bones["RightHand"].head)
    if np.dot(dedos, c - pulso) < 0: dedos = -dedos
    lat = Vector(lat * sinal); cen = Vector(c) + lat * (COMP * 0.42)
    car = _obj("ref_carretel", RAIO, COMP)
    z = lat.normalized(); x = Vector(dedos).cross(z).normalized(); y = z.cross(x)
    car.matrix_world = Matrix.Translation(cen) @ Matrix((x, y, z)).transposed().to_4x4()
    ponta = cen + lat * (COMP * 0.15)
    lin = _obj("ref_linha", 0.0025, 1.0); comp = 2.5
    zl = dir_pipa.normalized(); xl = zl.orthogonal().normalized(); yl = zl.cross(xl)
    lin.matrix_world = Matrix.Translation(ponta + zl * comp / 2) @ (Matrix((xl, yl, zl)).transposed().to_4x4() @ Matrix.Diagonal((1, 1, comp, 1)))
    return cen, lat
