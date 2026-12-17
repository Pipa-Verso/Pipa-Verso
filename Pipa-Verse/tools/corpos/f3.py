import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/corpos")
import formas, foto; importlib.reload(formas); importlib.reload(foto)
formas.aplicar()
m = formas.medir()
for k, r in m.items(): print(k, {p: (v['esticar_max'], v['encolher_min'], v['desloc_max_mm'], v['zmin_mm']) for p, v in r.items() if p in ('3_pele', '6_pele', '7_roupa', '8_roupa')})
T = ['Menino_antes', 'Menino_novo', 'Menina_nova', 'Menina_antes']
N = 'f5'
foto.ver(N + '_frente', T + ['Esqueleto_Esq_' + t for t in T], 'frente', lente=50, folga=1.0)
foto.ver(N + '_costas', T + ['Esqueleto_Esq_' + t for t in T], 'costas', lente=50, folga=1.0)
for t in T:
    x = bpy.data.objects['Esq_' + t].location.x
    foto.ver(N + '_rosto_' + t, [t, 'Esqueleto_Esq_' + t], 'frente', perto=((x, 0, 1.33), 0.6))
    foto.ver(N + '_rosto34_' + t, [t, 'Esqueleto_Esq_' + t], '34', perto=((x, 0, 1.33), 0.6))
    foto.ver(N + '_lado_' + t, [t, 'Esqueleto_Esq_' + t], 'lado', lente=50, folga=1.1)
for t in ['Menino_novo', 'Menina_nova']:
    x = bpy.data.objects['Esq_' + t].location.x
    foto.ver(N + '_ombro_' + t, [t, 'Esqueleto_Esq_' + t], 'frente', perto=((x + 0.15, 0, 1.06), 0.5))
    foto.ver(N + '_mao_' + t, [t, 'Esqueleto_Esq_' + t], 'frente', perto=((x + 0.5, 0, 0.88), 0.4))
    foto.ver(N + '_pe_' + t, [t, 'Esqueleto_Esq_' + t], '34', perto=((x, 0, 0.06), 0.6))
