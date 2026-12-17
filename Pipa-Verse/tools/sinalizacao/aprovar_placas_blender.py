# 16/10/2026: Blender visível SÓ para o Eduardo aprovar as placas que vão para a cidade (as do plano), em tamanho real,
# enfileiradas, com um boneco de referência de 1,75 m. Lê os .obj do catálogo convertido do DWG dele. Não grava nada.
import bpy, os, math
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\cenarios\Sinalização de transito\placas"
PLACAS = [("Reg", "R-1_parada_obrigatoria"), ("Reg", "R-2_"), ("Reg", "R-3_"), ("Reg", "R-19_30_"), ("Reg", "R-19_40_"),
          ("Reg", "R-19_50_"), ("Reg", "R-19_60_"), ("Reg", "R-24a_"), ("Adv", "A-2a_"), ("Adv", "A-2b_"), ("Adv", "A-32b_")]
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
import bmesh
SAPATA_Z = 0.85
def tirar_sapata(o):
    """A base branca (sapata) do BIM é a FUNDAÇÃO, enterrada na rua de verdade: some; o poste desce até 10 cm abaixo do chão.
    A chapa fica onde está (base a ~2,0 m do chão). Peças = partes ligadas da malha."""
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
    vistos = set(); apagar = []; descer = []
    for v0 in bm.verts:
        if v0.index in vistos: continue
        pilha = [v0]; peca = []
        vistos.add(v0.index)
        while pilha:
            v = pilha.pop(); peca.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w.index not in vistos: vistos.add(w.index); pilha.append(w)
        zs = [v.co.z for v in peca]
        if max(zs) <= SAPATA_Z + 0.02 and min(zs) <= 0.02: apagar.extend(peca)          # sapata
        elif min(zs) >= SAPATA_Z - 0.05 and min(zs) <= SAPATA_Z + 0.05: descer.append(peca)   # poste que saía da sapata
    for peca in descer:
        for v in peca:
            if v.co.z <= SAPATA_Z + 0.05: v.co.z = -0.10
    bmesh.ops.delete(bm, geom=list(set(apagar)), context='VERTS')
    bm.to_mesh(o.data); bm.free(); o.data.update()
    return len(set(apagar)), len(descer)
x = 0.0
for pasta, pref in PLACAS:
    arq = next((f for f in sorted(os.listdir(os.path.join(P, pasta))) if f.startswith(pref) and f.endswith('.obj')), None)
    if not arq: print('faltou', pref); continue
    antes = set(bpy.data.objects)
    bpy.ops.wm.obj_import(filepath=os.path.join(P, pasta, arq), forward_axis='Y', up_axis='Z')
    novos = [o for o in bpy.data.objects if o not in antes]
    for o in novos:
        o.location.x = x          # cada .obj já vem com a origem no pé do poste
        if o.type == 'MESH': tirar_sapata(o)
    txt = bpy.data.curves.new(arq[:-4] + '_nome', 'FONT'); txt.body = arq[:-4].split('_')[0]; txt.size = 0.25; txt.align_x = 'CENTER'
    t = bpy.data.objects.new(txt.name, txt); bpy.context.collection.objects.link(t); t.location = (x, -0.5, 0.05); t.rotation_euler = (math.radians(90), 0, 0)
    x += 1.6
# boneco de referência 1,75 m
bpy.ops.mesh.primitive_cylinder_add(radius=0.18, depth=1.75, location=(-1.2, 0, 0.875)); bpy.context.object.name = 'Referencia_1_75m'
bpy.ops.mesh.primitive_plane_add(size=1, location=(x / 2 - 1, 0, 0)); ch = bpy.context.object; ch.scale = (x + 4, 6, 1); ch.name = 'Chao'
m = bpy.data.materials.new('Asfalto'); m.diffuse_color = (0.25, 0.25, 0.27, 1); ch.data.materials.append(m)
sol = bpy.data.lights.new('Sol', 'SUN'); sol.energy = 3.5; so = bpy.data.objects.new('Sol', sol); bpy.context.collection.objects.link(so); so.rotation_euler = (math.radians(50), 0, math.radians(20))
bpy.context.scene.world.color = (0.55, 0.7, 0.9)
# câmera de frente para as placas (frente das placas em −Y): fica em −Y olhando para +Y, na altura dos olhos
cam_d = bpy.data.cameras.new('Vista'); cam_d.lens = 28; cam = bpy.data.objects.new('Vista', cam_d); bpy.context.collection.objects.link(cam)
xc = (x - 1.4) / 2; cam.location = (xc, -max(9.0, x * 0.85), 1.7); cam.rotation_euler = (math.radians(88), 0, 0)
bpy.context.scene.camera = cam
bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = 1920, 820
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
            sp.region_3d.view_perspective = 'CAMERA'
            a.header_text_set("APROVAR: placas de trânsito que vão para a cidade (tamanho real; cilindro = pessoa de 1,75 m)")
for o in bpy.data.objects:
    if o.type == 'MESH':
        cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
        print('OBJ', o.name[:40], 'min', tuple(round(min(c[i] for c in cs), 2) for i in range(3)), 'max', tuple(round(max(c[i] for c in cs), 2) for i in range(3)))
print('CAM', tuple(round(v, 2) for v in bpy.context.scene.camera.location))
print('PLACAS prontas', len(PLACAS))
# confere a vista: salva o que a janela 3D mostra (sem câmera temporária no jogo — é só o viewport do Blender)
SAIDA_IMG = os.path.join(os.path.dirname(P), 'catalogo', 'APROVAR_placas_vista.png')
def _foto():
    w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
    rg = [r for r in a.regions if r.type == 'WINDOW'][0]
    with bpy.context.temp_override(window=w, area=a, region=rg):
        bpy.ops.render.opengl(view_context=False)
    bpy.data.images['Render Result'].save_render(SAIDA_IMG); print('foto', SAIDA_IMG)
    return None
bpy.app.timers.register(_foto, first_interval=3.0)
