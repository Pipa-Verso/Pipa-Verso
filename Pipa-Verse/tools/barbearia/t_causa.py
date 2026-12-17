# Causa: capa gravada (capa_barbearia.bytes, a que o jogo toca) sobre o avatar ATUAL, ancorada no pescoço como no jogo
import bpy, sys, importlib, struct, numpy as np
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\barbearia\blender")
import avatar_unity, medir; importlib.reload(medir)
from mathutils import Vector
raw = open(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\capa_barbearia.bytes","rb").read()
o=8; nq,nc=struct.unpack_from("<ii",raw,o); o+=8; nt=struct.unpack_from("<i",raw,o)[0]; o+=4+nt*4
ng=struct.unpack_from("<i",raw,o)[0]; o+=4; nt2=struct.unpack_from("<i",raw,o)[0]; o+=4+nt2*4
per=3*(nc+ng+1)
Q=np.frombuffer(raw,np.float32,nq*per,o).reshape(nq,-1)
av=avatar_unity.Avatar()
ref=bpy.data.objects["cena_ref"].matrix_world
corpo=[ob for ob in bpy.data.collections["JogadorAtual"].objects if ob.type=='MESH' and "_cabelo_" not in ob.name]
raiz=[ob for ob in bpy.data.collections["Barbearia"].objects if ob.type=="EMPTY" and ob.name.startswith("cadeira_barbeiro")][0]
cad=[ob for ob in raiz.children_recursive if ob.type=='MESH']
for k in (0,40,80):
    bpy.context.scene.frame_set(k)
    M=av.mundo(k); pesc=M[av.idx["Neck"]][:3,3]
    q=Q[k]; capa=q[:3*nc].reshape(-1,3); pn=q[3*(nc+ng):]
    capa=capa+(pesc-pn)
    pts=[ref@Vector(p) for p in avatar_unity.u2b(capa)]
    r=medir.medir(pts,{"corpo+roupa":medir.bvh_de(corpo),"cadeira":medir.bvh_de(cad)})
    # profundidade dos de dentro
    arv=medir.bvh_de(corpo); prof=[ (arv.find_nearest(pts[i])[0]-pts[i]).length*1000 for i in r["corpo+roupa"][2]]
    print("quadro",k,"desvio pescoço %.1f mm"%(np.linalg.norm(pesc-pn)*1000),{n:(v[0],round(v[1],1)) for n,v in r.items()},"de %d vért"%nc,"prof máx %.0f mm"%(max(prof) if prof else 0))
