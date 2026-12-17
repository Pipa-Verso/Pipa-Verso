# Régua: perfis da cabeça do Digo de referência (só pele, sem cabelo/sobrancelha) x cabeça do Digo Genies. Nada é copiado.
import bpy, numpy as np
mo = bpy.data.objects['Molde_Digo']; mo.hide_set(True); mo.hide_render = True
me = mo.data
img = None
for m in me.materials:
    for n in m.node_tree.nodes:
        if n.type == 'TEX_IMAGE' and n.image and 'normal' not in n.image.name.lower() and 'metal' not in n.image.name.lower() and 'rough' not in n.image.name.lower(): img = n.image; break
W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
vi = np.zeros(len(me.loops), dtype=np.int64); me.loops.foreach_get('vertex_index', vi)
cor = np.zeros((len(me.vertices), 3)); cor[vi] = px[np.clip((uv[:, 1] * H).astype(int), 0, H - 1), np.clip((uv[:, 0] * W).astype(int), 0, W - 1), :3]
P = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
lum = cor.mean(1); pele = (cor[:, 0] > cor[:, 2] * 1.25) & (lum > 0.22)
np.save('molde_pele_mask.npy', pele)
# cabeça do Genies (Digo atual)
G = np.array([v.co[:] for v in bpy.data.objects['Digo_genies_3_pele'].data.shape_keys.key_blocks['Digo'].data])
def perfil(Q, z0, z1):
    out = []
    for z in np.linspace(z0, z1, 15):
        s = Q[np.abs(Q[:, 2] - z) < 0.006]
        if len(s) < 5: out.append((z, 0, 0)); continue
        mid = s[np.abs(s[:, 0]) < 0.012]
        out.append((z, np.ptp(s[:, 0]), mid[:, 1].min() if len(mid) else 0))
    return out
cab = pele & (P[:, 2] > 1.18)
Hm = P[cab]
zc_m, zt_m = Hm[:, 2].min(), P[P[:, 2] > 1.18][:, 2].max()
print('referência: cabeça z', round(zc_m, 3), round(zt_m, 3))
print('genies: cabeça z', round(G[:, 2].min(), 3), round(G[:, 2].max(), 3))
for a, b in zip(perfil(Hm, 1.20, 1.52), perfil(G, 1.20, 1.50)):
    print(f"ref z{a[0]:.3f} larg {a[1]*100:5.1f} frente {a[2]*100:6.1f} | gen z{b[0]:.3f} larg {b[1]*100:5.1f} frente {b[2]*100:6.1f}")
