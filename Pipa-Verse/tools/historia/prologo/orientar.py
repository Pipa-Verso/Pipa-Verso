# Mede cada modelo de "Elementos do quarto": caixa total, centro da parte alta (cabeceira/encosto) e caixa por peça.
import bpy, os
import numpy as np
PASTA = r"D:\Pipa Verse\Pipa-Verse\cenarios\Elementos do quarto"
for arq in ("cama de solteiro e abajur.glb", "Cama casal.glb", "Cadeira.glb", "Computador.glb", "guarda roupa branco.glb"):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(PASTA, arq))
    novos = [o for o in bpy.data.objects if o not in antes]
    bpy.context.view_layer.update()
    tudo, pecas = [], []
    for o in novos:
        if o.type != "MESH" or not len(o.data.vertices):
            continue
        n = len(o.data.vertices)
        co = np.empty(n * 3); o.data.vertices.foreach_get("co", co); co = co.reshape(n, 3)
        M = np.array(o.matrix_world)
        w = co @ M[:3, :3].T + M[:3, 3]
        tudo.append(w)
        pecas.append((o.name, o.data.materials[0].name if o.data.materials else "-", w.min(0), w.max(0), n))
    P = np.vstack(tudo)
    mn, mx = P.min(0), P.max(0)
    alto = P[P[:, 2] > mn[2] + 0.8 * (mx[2] - mn[2])]
    print(f"== {arq}: min {np.round(mn, 3)} max {np.round(mx, 3)} centro {np.round(P.mean(0), 3)} alto(80%+) {np.round(alto.mean(0), 3)}")
    for nome, mat, a, b, n in sorted(pecas, key=lambda x: -x[4])[:14]:
        print(f"    {nome[:22]:22} {mat[:14]:14} min {np.round(a, 2)} max {np.round(b, 2)}")
    for o in novos:
        bpy.data.objects.remove(o, do_unlink=True)
print("fim")
