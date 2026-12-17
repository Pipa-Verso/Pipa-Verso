import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, ali_jeans as aj; importlib.reload(aj)
import foto; importlib.reload(foto)
V = aj.A15['azul']
for ap in ('lacos', 'flores'):
    bm = aj.short15(aplique=ap)
    o = camisa.objeto('A15_Short_' + ap, bm, 'A15_Short', (0.2, 0.3, 0.5, 1)); bm.free()
    aj.conferir(o)
    aj.previa(o.name, aj.cfg_a15(V), aj.pintores_a15(V))
bpy.data.objects['A15_Short_flores'].hide_viewport = True
foto.ver('aj_15p_frente', ['Corpo_F', 'A15_Short'], 'frente', perto=((0.0, 0.0, 0.71), 0.55))
foto.ver('aj_15p_34', ['Corpo_F', 'A15_Short'], '34', perto=((0.0, 0.0, 0.71), 0.55))
foto.ver('aj_15p_cos', ['Corpo_F', 'A15_Short'], 'frente', perto=((0.0, -0.03, 0.80), 0.22))
foto.ver('aj_15p_laco', ['Corpo_F', 'A15_Short'], '34', perto=((-0.08, -0.06, 0.70), 0.16))
bpy.data.objects['A15_Short_flores'].hide_viewport = False; bpy.data.objects['A15_Short_lacos'].hide_viewport = True
foto.ver('aj_15p_flores', ['Corpo_F', 'A15_Short'], 'frente', perto=((0.0, 0.0, 0.71), 0.55))
foto.ver('aj_15p_florz', ['Corpo_F', 'A15_Short'], '34', perto=((-0.09, -0.06, 0.68), 0.14))
bpy.data.objects['A15_Short_lacos'].hide_viewport = False
lb1 = camisa.bvh_de('LB1_guide'); o = bpy.data.objects['A15_Short_lacos']; fora = 0; pior = -1
for v in o.data.vertices:
    if v.co.z < 0.78: continue
    h = lb1.find_nearest(v.co)
    if h[0] is None: continue
    d = (v.co - h[0]).dot(h[1]); pior = max(pior, d)
    if d > -0.003: fora += 1
print('LB1: vértices do cós a menos de 3 mm por dentro da LB1:', fora, ' pior', round(pior * 1000, 1), 'mm')
bpy.data.objects['A15_Short_flores'].hide_viewport = True
foto.ver('aj_15p_babado', ['Corpo_F', 'A15_Short'], '34', perto=((0.03, -0.03, 0.83), 0.18))
foto.ver('aj_15p_laco2', ['Corpo_F', 'A15_Short'], 'frente', perto=((-0.088, -0.06, 0.70), 0.13))
bpy.data.objects['A15_Short_flores'].hide_viewport = False
