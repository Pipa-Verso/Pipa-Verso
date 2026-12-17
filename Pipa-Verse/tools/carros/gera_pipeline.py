# gera montar_carros.py (pipeline completo) a partir das etapas, e põe a cópia de UV na separação das rodas
import os
D = os.path.dirname(os.path.abspath(__file__))
def ler(n): return open(os.path.join(D, n), encoding='utf-8').read()
s = ler('separar_rodas.py')
old = '''                    dst = bms[k]; mp = {}
                    for v in vs: mp[v] = dst.verts.new(v.co - c)
                    for f in fs:
                        m = o.data.materials[f.material_index] if o.data.materials else None
                        if m not in mats[k]: mats[k].append(m)
                        try:
                            nf = dst.faces.new([mp[v] for v in f.verts]); nf.material_index = mats[k].index(m); nf.smooth = f.smooth
                        except ValueError: pass'''
new = '''                    dst = bms[k]; mp = {}
                    uv_src = bm.loops.layers.uv.active; uv_dst = dst.loops.layers.uv.verify()
                    for v in vs: mp[v] = dst.verts.new(v.co - c)
                    for f in fs:
                        m = o.data.materials[f.material_index] if o.data.materials else None
                        if m not in mats[k]: mats[k].append(m)
                        try:
                            nf = dst.faces.new([mp[v] for v in f.verts]); nf.material_index = mats[k].index(m); nf.smooth = f.smooth
                            if uv_src is not None:
                                for la, lb in zip(f.loops, nf.loops): lb[uv_dst].uv = la[uv_src].uv
                        except ValueError: pass'''
if old in s:
    s = s.replace(old, new); open(os.path.join(D, 'separar_rodas.py'), 'w', encoding='utf-8').write(s)
def ate_foto(t):
    i = t.find('w = bpy.context.window_manager'); return t if i < 0 else t[:i]
imp = ler('importar.py'); imp = imp[:imp.index('bpy.ops.wm.save_as_mainfile')]
partes = [imp, ate_foto(ler('prep.py')), ate_foto(ler('prep_fusca.py')), ate_foto(ler('normalizar.py')), ler('separar_rodas.py')]
out = ['import bpy',
       '# Carros animados — pipeline completo (05/10/2026): importar -> achatar hierarquia -> Fusca com esqueleto aplicado -> escala/frente -> separar rodas (com UV).',
       '# Gerado por gera_pipeline.py a partir de importar.py, prep.py, prep_fusca.py, normalizar.py e separar_rodas.py.']
for i, p in enumerate(partes):
    out.append("exec(compile(%r, 'etapa%d', 'exec'), {'__name__': '__x__', 'bpy': bpy})" % (p, i))
open(os.path.join(D, 'montar_carros.py'), 'w', encoding='utf-8').write("\n".join(out) + "\n")
print("ok")
