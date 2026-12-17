import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, conjuntos as CJ, foto
for m in (V, CJ, foto): importlib.reload(m)
print(V.ziper_reto(bpy.data.objects['Moletom_M5_Digo_M']))
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/r85.py", encoding='utf-8').read().split('# frente do Digo')[0].split('for t in')[0])
zv = np.where(np.isin(vv,(1,7)) & (np.abs(B[:,0])<0.03))[0]; tec = np.where(np.isin(vv,(0,3,12)) & (np.abs(C[:,0])<0.03))[0]
for z in np.arange(C[zv,2].min(), C[zv,2].max()+0.01, 0.02):
    a = zv[np.abs(C[zv,2]-z)<0.005]; b = tec[np.abs(C[tec,2]-z)<0.005]
    if len(a) and len(b): print(round(z,3), 'zip na frente do tecido mm', round((C[b,1].min()-C[a,1].min())*1000,1))
CJ.mostrar(2); G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Digo_conj2']
foto.ver('c2_20_tronco', G, 'frente', perto=((0.0, 0.0, 0.88), 1.0)); foto.ver('c2_20_ziper', G, '34', perto=((0.0, -0.1, 0.78), 0.4))
CJ.mostrar(0); bpy.ops.wm.save_mainfile()
