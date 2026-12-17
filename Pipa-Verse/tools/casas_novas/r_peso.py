# Triângulos por peça nos modelos pesados (para reduzir só o que pesa sem mudar o visual).
import bpy
for ident in ("Praca_Casa1", "Predio1", "Praca_Casa2"):
    raiz = bpy.data.objects["CASA_" + ident]
    linhas = []
    vistos = set()
    for o in raiz.children_recursive:
        if o.type != 'MESH': continue
        tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
        linhas.append((tris, o.name, o.data.name in vistos, [s.material.name for s in o.material_slots if s.material][:2]))
        vistos.add(o.data.name)
    tot = sum(l[0] for l in linhas)
    print("=====", ident, "total", tot)
    por_mat = {}
    for t, n, rep, m in linhas: por_mat[m[0] if m else "-"] = por_mat.get(m[0] if m else "-", 0) + t
    for m, t in sorted(por_mat.items(), key=lambda x: -x[1])[:8]: print("   mat %-40s %8d (%4.1f%%)" % (m[:40], t, 100 * t / tot))
