# t17 rodada6 (13/11/2026) — monta o arquivo NOVO da animação (LEI: arquivo novo por animação) a partir do
# bike_genies_pe_pedal_APROVAR_2026-11-13.blend (t02, salvo e fechado): avatar Genies + corpo Default + tênis do jogo Tenis_T2_M_unity.
# 1) salva JÁ como Animacoes/Blender/genies_andar_2m6_APROVAR_2026-11-13.blend (o arquivo do t02 não é tocado);
# 2) apaga a BMX e o resto; deixa Genies e filhos; tira as ações da bike (cópia — as originais continuam no arquivo do t02);
#    mantém andar_natural (o andar aprovado antigo, referência dos dedos);
# 3) Genies na origem, filho do "Esteira" (anda 2,6 m/s só na prévia); chão com xadrez de 20 cm; câmera de lado que acompanha.
import bpy, math
from mathutils import Vector
NOVO = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\genies_andar_2m6_APROVAR_2026-11-13.blend"

def montar():
    assert bpy.data.filepath.endswith("bike_genies_pe_pedal_APROVAR_2026-11-13.blend"), bpy.data.filepath
    bpy.ops.wm.save_as_mainfile(filepath=NOVO, copy=False)
    G = bpy.data.objects["Genies"]; manter = {G} | set(G.children)
    for o in list(bpy.data.objects):
        if o not in manter: bpy.data.objects.remove(o, do_unlink=True)
    for o in list(G.children):
        if o.name == "muro_ver": bpy.data.objects.remove(o, do_unlink=True)
    for a in list(bpy.data.actions):
        if a.name != "andar_natural": bpy.data.actions.remove(a)
    for c in list(bpy.data.collections):
        if not c.all_objects: bpy.data.collections.remove(c)
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    G.animation_data_create(); G.animation_data.action = None
    G.parent = None; G.matrix_world.identity()
    sc = bpy.context.scene; col = sc.collection
    # esteira (pai) — anda 2,6 m/s para −Y (frente do avatar), só na prévia
    E = bpy.data.objects.new("Esteira", None); col.objects.link(E); E.empty_display_size = 0.3
    G.parent = E; G.matrix_parent_inverse.identity()
    # chão xadrez 20 cm (para ver o pé parado no chão)
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, -6, 0)); C = bpy.context.active_object; C.name = "Chao_xadrez"
    C.scale = (3, 16, 1)
    m = bpy.data.materials.new("chao_xadrez"); m.use_nodes = True; nt = m.node_tree; bs = nt.nodes["Principled BSDF"]
    ch = nt.nodes.new("ShaderNodeTexChecker"); ch.inputs["Scale"].default_value = 1.0
    ch.inputs["Color1"].default_value = (0.55, 0.55, 0.55, 1); ch.inputs["Color2"].default_value = (0.25, 0.25, 0.25, 1)
    tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (5, 5, 5)
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], ch.inputs["Vector"])
    nt.links.new(ch.outputs["Color"], bs.inputs["Base Color"]); bs.inputs["Roughness"].default_value = 0.9
    C.data.materials.append(m)
    # o xadrez do Object fica com 20 cm só se a escala for desfeita no mapeamento:
    mp.inputs["Scale"].default_value = (5 * 3, 5 * 16, 5)
    # câmera de lado (lado esquerdo dele, +X), acompanha o Esteira
    cam = bpy.data.cameras.new("Cam_lado"); cam.lens = 40; CO = bpy.data.objects.new("Cam_lado", cam); col.objects.link(CO)
    CO.parent = E; CO.location = (4.2, -0.2, 0.75); CO.rotation_euler = (math.radians(88), 0, math.radians(90)); sc.camera = CO
    L = bpy.data.lights.new("Sol", "SUN"); L.energy = 3.0; LO = bpy.data.objects.new("Sol", L); col.objects.link(LO)
    LO.rotation_euler = (math.radians(40), math.radians(10), math.radians(30))
    bpy.ops.wm.save_mainfile()
    return dict(arquivo=bpy.data.filepath, objetos=[o.name for o in bpy.data.objects], acoes=[a.name for a in bpy.data.actions])

def preview(acao="andar_2m6", ciclos=4):
    """Esteira anda V m/s em linha reta por `ciclos` passadas e o laço da cena volta ao início; marca os apoios no chão."""
    sc = bpy.context.scene; G = bpy.data.objects["Genies"]; E = bpy.data.objects["Esteira"]; a = bpy.data.actions[acao]
    q0 = int(a["q0"]); N = int(a["n"]); V = float(a["vel"]); fps = sc.render.fps
    G.animation_data.action = a
    if G.animation_data.action_slot is None and len(a.slots): G.animation_data.action_slot = a.slots[0]
    # a ação toca em laço pelo NLA? mais simples: modificador Cycles nas curvas (laço perfeito: quadro N = 0)
    for ly in a.layers:
        for st in ly.strips:
            for cb in st.channelbags:
                for fc in cb.fcurves:
                    if not any(md.type == 'CYCLES' for md in fc.modifiers): fc.modifiers.new('CYCLES')
    E.animation_data_clear(); E.location = (0, 0, 0)
    E.keyframe_insert("location", frame=q0)
    E.location = (0, -V * (ciclos * N) / fps, 0); E.keyframe_insert("location", frame=q0 + ciclos * N)
    ea = E.animation_data.action
    for ly in ea.layers:
        for st in ly.strips:
            for cb in st.channelbags:
                for fc in cb.fcurves:
                    for k in fc.keyframe_points: k.interpolation = 'LINEAR'
    sc.frame_start = q0; sc.frame_end = q0 + ciclos * N - 1; sc.frame_set(q0)
    return dict(inicio=sc.frame_start, fim=sc.frame_end, fps=fps)
