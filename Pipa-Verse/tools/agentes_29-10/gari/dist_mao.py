import bpy, json
from mathutils import Vector
J=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Varrer/"
sc=bpy.context.scene; g=bpy.data.objects['Genies']; corpo=bpy.data.objects['Default']
ad=g.animation_data; a0=ad.action; s0=ad.action_slot
S=0.719/0.869; R=0.0226
B=lambda p: Vector((-p.x,-p.z,p.y))
gi={vg.index:vg.name for vg in corpo.vertex_groups}
dono={}
for p in corpo.data.vertices:
    if p.groups:
        e=max(p.groups,key=lambda e:e.weight); dono[p.index]=gi[e.group]
ad.action=bpy.data.actions['varrer_ida']; ad.action_slot=ad.action.slots[0]
js=json.load(open(J+'varrer_ida.json',encoding='utf-8'))
for f in (0,18,36):
    sc.frame_set(f); q=js['frames'][f]; o=g.matrix_world.translation
    cer=o+B(Vector(q['cerdas_r']))*S; up=B(Vector(q['cabo_r'])).normalized()
    ev=corpo.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=ev.to_mesh(); mw=corpo.matrix_world
    dentro={}
    for v in me.vertices:
        n=dono.get(v.index,''); 
        if 'Hand' not in n: continue
        d=mw@v.co-cer; t=d.dot(up)
        if t<0.24 or t>1.49: continue
        r=(d-up*t).length
        if r<0.04:
            k=n.replace('Bind',''); dentro.setdefault(k,[]).append(round(r*1000,1))
    ev.to_mesh_clear()
    print(f, {k:(len(x),min(x),max(x)) for k,x in sorted(dentro.items())})
    print(f, "pega_cima*S", round(q['pega_cima']*S,3), "pega_baixo*S", round(q['pega_baixo']*S,3))
ad.action=a0; ad.action_slot=s0
