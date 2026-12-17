"""Cabeca do NPC: recorta a cabeca do Hunyuan acima do pescoco, fecha e refaz a malha."""
import bpy
import bmesh


def extrair_cabeca(hy, nome, z_corte, voxel=0.003, faces_alvo=7000, contexto=None):
    if nome in bpy.data.objects:
        bpy.data.objects.remove(bpy.data.objects[nome])
    cab = hy.copy(); cab.data = hy.data.copy(); cab.name = nome
    for m in list(cab.modifiers):
        cab.modifiers.remove(m)
    bpy.context.scene.collection.objects.link(cab)
    bm = bmesh.new(); bm.from_mesh(cab.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)      # costuras de UV do glTF
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:],
                           plane_co=(0, 0, z_corte), plane_no=(0, 0, 1), clear_inner=True)
    # fica so a maior parte conectada (o plano pode pegar maos/bracos)
    visto, partes = set(), []
    for v in bm.verts:
        if v in visto:
            continue
        comp, pilha = [], [v]; visto.add(v)
        while pilha:
            a = pilha.pop(); comp.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in visto:
                    visto.add(b); pilha.append(b)
        partes.append(comp)
    partes.sort(key=len, reverse=True)
    bmesh.ops.delete(bm, geom=[v for p in partes[1:] for v in p], context='VERTS')
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(cab.data); bm.free()
    m = cab.modifiers.new('voxel', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = voxel
    with bpy.context.temp_override(**contexto, active_object=cab, object=cab, selected_objects=[cab]):
        bpy.ops.object.modifier_apply(modifier='voxel')
        d = cab.modifiers.new('reduzir', 'DECIMATE'); d.ratio = faces_alvo / len(cab.data.polygons)
        bpy.ops.object.modifier_apply(modifier='reduzir')
        bpy.ops.object.shade_smooth()
    return cab
