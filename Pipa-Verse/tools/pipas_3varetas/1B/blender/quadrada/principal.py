# 11/11/2026 (1B): quadrada para aprovação — A vermelha e amarela (como a aprovada de 17/10) e C rasgada (encomenda da 2.1)
pipa("PipaA_quadrada", None, None, [0, 1, 2], (-0.45, 0, 1.9), semente=1)
pipa("PipaC_rasgada_quadrada", None, None, [4, 2, 5], (0.45, 0, 1.9), rasgada=True, semente=3)
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
def dentro(x, z, m=0.012):
    pol = [(c.x, c.z) for c in CANTOS]
    for k in range(len(pol)):
        ax, az = pol[k]; bx, bz = pol[(k + 1) % len(pol)]
        nx, nz = (bz - az), -(bx - ax); l = math.hypot(nx, nz)
        if ((x - ax) * nx + (z - az) * nz) / l < m: return False
    return True
assert dentro(0, 0.3)
falhas = {}
for nome_p, dx in (("PipaA_quadrada", -0.45), ("PipaC_rasgada_quadrada", 0.45)):
    n_ok = n_tot = 0
    for ix in range(-130, 131):
        for iz in range(0, 351):
            x, z = ix * 0.002, iz * 0.002
            if not dentro(x, z): continue
            org = Vector((dx + x, -0.2, 1.9 + z))
            for _ in range(3):
                ok, loc, nr, i, o, m = sc.ray_cast(dg, org, Vector((0, 1, 0)))
                if not ok or "cabresto" not in o.name: break
                org = loc + Vector((0, 0.0005, 0))
            if not ok: continue
            n_tot += 1
            if "_papel" in o.name or ("rasgada" in nome_p and math.hypot(x - 0.10, z - 0.25) < 0.1): n_ok += 1
            else: falhas.setdefault(nome_p, {}).setdefault(o.name, 0); falhas[nome_p][o.name] += 1
    print(f"conferidor {nome_p}: {n_tot} raios, papel na frente em {n_ok}")
print("FALHAS (peça na frente do papel):", falhas if falhas else "nenhuma")
tris = 0
for o in bpy.data.objects:
    if o.type == 'MESH':
        e = o.evaluated_get(dg); me = e.to_mesh(); tris += sum(len(p.vertices) - 2 for p in me.polygons); e.to_mesh_clear()
print("triângulos (2 pipas):", tris)
bpy.ops.wm.save_as_mainfile(filepath=SAIDA + "/Pipa_Quadrada_PARA_APROVAR_2026-11-11.blend")
print("salvo")
