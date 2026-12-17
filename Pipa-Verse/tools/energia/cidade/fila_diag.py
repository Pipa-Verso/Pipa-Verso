import bpy, json
from mathutils import Vector
Q = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\quadros_postes.json"))
for n in ['Fios_RE_0066_0067','Fios_RE_0161_0162','Fios_RE_0320_0321','Fios_RE_0341_0342','Fios_RE_0528_0529','Fios_RE_0543_0544','Fios_RE_0547_0548','Fios_RE_0581_0582','Fios_RE_0399_0395','Fios_RE_0401_0402','Fios_RE_0424_0429','Fios_RE_0785_0786','Fios_RE_0790_0791']:
    a, b = int(n.split('_')[2]), int(n.split('_')[3]); A, B = Q[a]['p'], Q[b]['p']
    print(n, [round(x,1) for x in A], [round(x,1) for x in B], 'L', round((Vector(A)-Vector(B)).length,1))
