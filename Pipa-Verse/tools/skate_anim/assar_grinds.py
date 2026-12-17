# 18/10/2026 — GRINDS/SLIDES ASSADOS (o que toca é o que foi medido). O player antigo subia o boneco+shape até o corrimão com
# uma altura fixa "no olho" e o shape entrava no ferro. Agora, para cada quadro do clipe conferido (pés colados no shape):
#  • o giro (yaw) do conjunto fica fixo em relação ao corrimão (média do clipe), girando em volta do ponto de apoio;
#  • o ponto de apoio da manobra (truck de trás, da frente, os dois, meio do shape, tail) fica em cima do eixo do corrimão;
#  • o conjunto sobe/desce EXATAMENTE até a malha do shape (tábua + rodas) encostar no cilindro do corrimão (0,5 mm), sem
#    nenhum vértice dentro; o ângulo do corrimão é o menor (0..40°) em que quem encosta é a peça certa (truck/tábua/tail).
# Grava vm_<manobra> (corpo + transformação do boneco) e vm_<manobra>_skate, e o corrimão na ação (propriedade 'trilho').
import bpy, math
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils import Matrix, Vector, Quaternion
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_quaternion = (1, 0, 0, 0); upd(); G0 = G.matrix_world.copy()
MS = [o for o in SK.children_recursive if o.type == 'MESH']
RAIO = 0.025; TOPO_TRILHO = 0.45; VEL = 1.6; FOLGA = 0.0005
HF, HB = Vector((-0.079, -0.230, 0.012)), Vector((-0.079, 0.214, 0.012))       # meio dos trucks (eixo), no espaço do shape
GRINDS = globals().get("GRINDS_ASSAR") or [
    ("grind_50_50", "mn_5050", 'F', 'trucks'), ("grind_5_0", "mn_5_0", 'F', 'tras'), ("nosegrind", "mn_nosegrind", 'F', 'frente'),
    ("smith", "mn_smith", 'F', 'tras'), ("feeble", "mn_feeble", 'F', 'tras'), ("crooked", "mn_crooked", 'F', 'frente'),
    ("boardslide", "mn_boardslide", 'L', 'meio'), ("lipslide", "mn_lipslide", 'L', 'meio'), ("tailslide", "mn_tailslide", 'L', 'tail'),
    ("darkslide", "mn_darkslide", 'L', 'meio')]
ZONA = {'trucks': (HF + HB) / 2, 'tras': HB, 'frente': HF, 'meio': Vector((-0.079, -0.008, 0.03)), 'tail': Vector((-0.079, 0.325, 0.03))}


def trilho_obj():
    t = bpy.data.objects.get("_Ver_Trilho")
    if t is None or len(t.data.vertices) < 100:                                # ferro redondo de verdade (64 lados, ponta chanfrada)
        import bmesh
        if t: bpy.data.objects.remove(t)
        me = bpy.data.meshes.new("_Ver_Trilho"); t = bpy.data.objects.new("_Ver_Trilho", me); sc.collection.objects.link(t)
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=64, radius1=RAIO, radius2=RAIO, depth=1.0)
        bmesh.ops.bevel(bm, geom=[e for e in bm.edges if abs(e.verts[0].co.z) > 0.49 and abs(e.verts[1].co.z) > 0.49 and len(e.link_faces) == 2 and abs(e.link_faces[0].normal.z - e.link_faces[1].normal.z) > 0.5],
                        offset=0.003, segments=3, affect='EDGES')
        bm.to_mesh(me); bm.free()
        for p in me.polygons: p.use_smooth = True
        mat = bpy.data.materials.get("_Ver_Ferro_PBR") or bpy.data.materials.new("_Ver_Ferro_PBR"); mat.use_nodes = True
        bs = mat.node_tree.nodes.get("Principled BSDF"); bs.inputs["Base Color"].default_value = (0.42, 0.44, 0.47, 1)
        bs.inputs["Metallic"].default_value = 1.0; bs.inputs["Roughness"].default_value = 0.32; mat.diffuse_color = (0.45, 0.47, 0.5, 1); mat.metallic = 1.0
        me.materials.append(mat)
    return t


def verts_deck():
    """Malha AVALIADA (o shape tem modificador de esqueleto: v.co cru é a pose de repouso, errada)."""
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o in MS:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world; out += [M @ v.co for v in me.vertices]; ev.to_mesh_clear()
    return out


def hor(v): v = Vector((v.x, v.y, 0)); return v.normalized()
def giro_z(c, ang): return Matrix.Translation(c) @ Matrix.Rotation(ang, 4, 'Z') @ Matrix.Translation(-c)


trilho = trilho_obj(); trilho.hide_set(False)
for rot, base, eixo, onde in GRINDS:
    a = bpy.data.actions[base]; b = bpy.data.actions[base + "_skate"]; N = int(a.frame_range[1]) + 1
    G.matrix_world = G0; G.animation_data.action = a; SK.animation_data.action = b
    Q = []
    for f in range(N):
        sc.frame_set(f); upd(); Msk = SK.matrix_world.copy(); T = Msk @ M0.inverted(); R3 = T.to_3x3().normalized()
        ax = hor(R3 @ (Vector((0, -1, 0)) if eixo == 'F' else Vector((1, 0, 0))))
        Q.append((Msk, T, verts_deck(), math.atan2(ax.y, ax.x), [v.copy() for v in _malha()]))
    th_m = math.atan2(sum(math.sin(q[3]) for q in Q), sum(math.cos(q[3]) for q in Q))
    yaw_dev = max(abs((q[3] - th_m + math.pi) % (2 * math.pi) - math.pi) for q in Q)
    QQ = []                                                                    # conjunto girado para o yaw médio em volta do apoio
    for Msk, T, vs, th, corpo in Q:
        Z = T @ ZONA[onde]; Y = giro_z(Z, th_m - th); Ti = T.inverted()
        mask = []
        for v in vs:                                                           # vértices dos trucks (eixo + base), no espaço do shape
            lc = Ti @ v
            mask.append(0 if abs(lc.x + 0.079) > 0.035 or lc.z > 0.035 else 1 if abs(lc.y - HF.y) < 0.045 else 2 if abs(lc.y - HB.y) < 0.045 else 0)
        QQ.append((Y, Z, [Y @ v for v in vs], Y @ (T @ HF), Y @ (T @ HB), mask, [Y @ v for v in corpo[::2]]))

    def resolver(alfa):
        d = Vector((math.cos(th_m + alfa), math.sin(th_m + alfa), 0)); n = Vector((0, 0, 1)).cross(d)
        out = []; pior = 0.0
        A = TOPO_TRILHO - RAIO
        for Y, Z, vs, pf, pb, mask, corpo in QQ:
            best = -9.0; bv = None
            for v in vs:
                w = (v - Z).dot(n)
                if abs(w) >= RAIO: continue
                need = A + math.sqrt(RAIO * RAIO - w * w) - v.z
                if need > best: best = need; bv = v
            if bv is None: return None
            if eixo == 'F':                                                    # o(s) truck(s) da manobra ENCOSTA(M) no ferro (≤ 3 mm)
                for k_ in {'trucks': (1, 2), 'tras': (2,), 'frente': (1,)}[onde]:
                    g = min(math.sqrt(((v - Z).dot(n)) ** 2 + (v.z + best + FOLGA - A) ** 2) - RAIO for v, m in zip(vs, mask) if m == k_)
                    if g > 0.003: return None
                    pior = max(pior, g)
            lift = best + FOLGA                                                # corpo nunca encosta no ferro (≥ 5 mm)
            for v in corpo:
                w = (v - Z).dot(n)
                if abs(w) < RAIO + 0.006 and math.sqrt(w * w + (v.z + lift - A) ** 2) < RAIO + 0.005: return None
            out.append(lift)
        return out, pior, d, n
    sol = None
    for k in range(0, 41):
        for sg in ((1,) if k == 0 else (1, -1)):
            r_ = resolver(math.radians(sg * k))
            if r_: sol = (sg * k, r_); break
        if sol: break
    if sol is None: print(f"ASSAR {rot}: SEM corrimão possível (nenhum ângulo 0..40° encosta a peça certa)"); continue
    alfa, (vals, pior, d, n) = sol
    Z0 = QQ[0][1]
    nm = "vm_" + rot
    for x in (nm, nm + "_skate"):
        if bpy.data.actions.get(x): bpy.data.actions.remove(bpy.data.actions[x])
    va = a.copy(); va.name = nm; va.use_fake_user = True; vb = bpy.data.actions.new(nm + "_skate"); vb.use_fake_user = True
    G.animation_data.action = va; SK.animation_data.action = vb
    for f, ((Y, Z, vs, pf, pb, mask, corpo), lift) in enumerate(zip(QQ, vals)):
        lat = -((Z - Z0).dot(n)) * n
        X = Matrix.Translation(lat + d * (VEL * f / 30.0) + Vector((0, 0, lift))) @ Y
        G.matrix_world = X @ G0; SK.matrix_world = X @ Q[f][0]
        G.keyframe_insert('location', frame=f); G.keyframe_insert('rotation_euler', frame=f)
        SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
    comp = VEL * (N - 1) / 30.0 + 2.0
    meio = Vector((Z0.x, Z0.y, TOPO_TRILHO - RAIO)) + d * (VEL * (N - 1) / 30.0 / 2.0)
    Mt = Matrix.Translation(meio) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Diagonal((1, 1, comp, 1))
    va['trilho'] = [x for row in Mt for x in row]; va['manobra'] = rot
    print(f"ASSAR {rot}: {N} q | yaw do clipe variava {math.degrees(yaw_dev):.1f}° (fixado) | corrimão a {alfa:+d}° do {'shape' if eixo == 'F' else 'través'} | truck da manobra a ≤{pior * 1000:.1f} mm do ferro | subida {min(vals):.3f}..{max(vals):.3f} m")
G.animation_data.action = None; SK.animation_data.action = None; G.matrix_world = G0
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
