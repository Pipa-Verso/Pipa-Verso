"""Alinha a coluna do corpo base ao centro do tronco do Hunyuan (profundidade),
mantendo a base da cabeca no lugar, e aplica como pose de repouso."""
import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from moldar import bvh_de_peca
from bl_ext.blender_org.mpfb.services.rigservice import RigService


def _centro(bvh, z):
    f, _, _, _ = bvh.ray_cast(Vector((0.0, -0.5, z)), Vector((0, 1, 0)), 2.0)
    t, _, _, _ = bvh.ray_cast(Vector((0.0, 0.5, z)), Vector((0, -1, 0)), 2.0)
    return (f.y + t.y) / 2 if f and t else None


def alinhar_coluna(corpo, hy, rig, cabeca, pecas_tronco, contexto):
    bvh_hy = bvh_de_peca(hy, pecas_tronco)
    dg = bpy.context.evaluated_depsgraph_get()
    bm = bmesh.new(); bm.from_object(corpo, dg); bm.transform(corpo.matrix_world)
    bvh_c = BVHTree.FromBMesh(bm); bm.free()
    mw = rig.matrix_world; mwi = mw.inverted()
    base_cabeca = (mw @ rig.pose.bones['neck_01'].tail).copy()

    def alinhar(nome, alvo):
        pb = rig.pose.bones[nome]
        bpy.context.view_layer.update()
        q = (pb.tail - pb.head).normalized().rotation_difference((mwi @ alvo - pb.head).normalized())
        m = pb.matrix.copy(); loc = m.to_translation()
        r = q.to_matrix().to_4x4() @ m; r.translation = loc
        pb.matrix = r
        bpy.context.view_layer.update()

    rel = {}
    for nome in ('spine_01', 'spine_02', 'spine_03'):
        cauda = mw @ rig.data.bones[nome].tail_local
        a, b = _centro(bvh_hy, cauda.z), _centro(bvh_c, cauda.z)
        dy = (a - b) if a is not None and b is not None else 0.0
        rel[nome] = round(dy, 3)
        alinhar(nome, Vector((cauda.x, cauda.y + dy, cauda.z)))
    alinhar('neck_01', base_cabeca)
    arm = cabeca.modifiers.get('Armature')
    if arm:
        cabeca.modifiers.remove(arm)
    with bpy.context.temp_override(**contexto):
        RigService.apply_pose_as_rest_pose(rig)
    m = cabeca.modifiers.new('Armature', 'ARMATURE'); m.object = rig
    return rel
