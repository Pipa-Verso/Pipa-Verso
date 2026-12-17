import sys
p=sys.argv[1]; s=open(p,encoding='utf-8').read()
a='''descargas {CenasSetores.TotalDescargas}, segurado {VezesSegurado}x)";'''
b='''descargas {CenasSetores.TotalDescargas}, carga média {CenasSetores.MediaCargaS:F2} s máx {CenasSetores.MaiorCargaS:F2} s, segurado {VezesSegurado}x)";'''
assert a in s; s=s.replace(a,b); open(p,'w',encoding='utf-8').write(s); print('ok')
