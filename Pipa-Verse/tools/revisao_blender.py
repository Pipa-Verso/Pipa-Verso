import bpy,json,math,os,sys,runpy,shutil
from pathlib import Path
from mathutils import Vector
ROOT=Path.cwd(); AS=ROOT/'PipaVerse-Unity63/Assets/PipaVerse'; OUT=AS/'Cenario/RevisaoBlender'; OUT.mkdir(parents=True,exist_ok=True)
RES=AS/'Resources'; BACK=ROOT/'Backups/Revisao-2026-09-27-Codex/Resources';BACK.mkdir(parents=True,exist_ok=True)
# Re-export from the actual animated Genies armature, without synthetic arm overlays.
source=ROOT/'Animacoes/Blender/locomocao_genies_pegar.blend'
bpy.ops.wm.open_mainfile(filepath=str(source))
for action,file in [('cmu_subir_escada','pose_cmu_subir_escada'),('cmu_descer_escada','pose_cmu_descer_escada'),('cadeira_sentar','pose_cadeira_sentar'),('cadeira_sentado','pose_cadeira_sentado'),('cadeira_levantar','pose_cadeira_levantar')]:
 dest=RES/(file+'.json')
 if dest.exists() and not (BACK/dest.name).exists():shutil.copy2(dest,BACK/dest.name)
 sys.argv=['export','--',str(dest),action]
 runpy.run_path(str(ROOT/'Animacoes/CMU/exportar_pose_json.py'),run_name='__main__')
 if 'escada' in file:
  data=json.loads(dest.read_text());data['revisao']='Genies original Blender completo';dest.write_text(json.dumps(data))
  alt=RES/(file+'_1466.json')
  if alt.exists() and not (BACK/alt.name).exists():shutil.copy2(alt,BACK/alt.name)
  hips=data['quadril'];initial=hips[1]
  for i in range(0,len(hips),3):hips[i+1]=initial+(hips[i+1]-initial)*(0.1904761046/0.1875);hips[i+2]*=0.2925/0.27
  alt.write_text(json.dumps(data))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'animacoes_genies_revisadas.blend'))
bpy.ops.wm.read_factory_settings(use_empty=True)
con=bpy.data.materials.new('Concreto');con.diffuse_color=(.52,.46,.36,1)
metal=bpy.data.materials.new('Corrimao');metal.diffuse_color=(.09,.11,.12,1)
meshes=[]
def mesh(name,verts,faces,mat):
 m=bpy.data.meshes.new(name);m.from_pydata([(x,-z,y) for x,y,z in verts],[],faces);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);m.materials.append(mat)
 # Unity has clockwise front faces. Model coordinates exported explicitly in metres.
 m.calc_loop_triangles();tri=[]
 for t in m.loop_triangles:tri.extend(t.vertices)
 meshes.append(dict(nome=name,vertices=[c for v in verts for c in v],triangulos=tri,metal=mat==metal))
 return o
def box(v,f,center,size):
 b=len(v);x,y,z=center;dx,dy,dz=[s/2 for s in size]
 v.extend([(x+sx*dx,y+sy*dy,z+sz*dz) for sx,sy,sz in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]])
 for ids in [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]:f.append(tuple(b+i for i in ids))
def bar(v,f,p,q,r=.035):
 p,q=Vector(p),Vector(q);axis=(q-p).normalized();u=axis.cross(Vector((0,1,0)))
 if u.length<.01:u=Vector((1,0,0))
 u.normalize();w=axis.cross(u).normalized();b=len(v);n=10
 for c in (p,q):
  for i in range(n):v.append(tuple(c+r*(u*math.cos(math.tau*i/n)+w*math.sin(math.tau*i/n))))
 for i in range(n):j=(i+1)%n;f.append((b+i,b+j,b+n+j,b+n+i))
 f.extend([tuple(b+i for i in reversed(range(n))),tuple(b+n+i for i in range(n))])
E=json.loads((RES/'escadas_novas.json').read_text())['escadas']
for idx,e in enumerate(E):
 n=e['degraus'];r=e['espelho'];t=e['piso'];start=e['sIni'];width=2*e['meia']
 def world(s,y,l):return(e['ox']+e['dx']*s-e['dz']*l,e['baseY']+y,e['oz']+e['dz']*s+e['dx']*l)
 # Closed flight, with a continuous concrete soffit below the step profile.
 profile=[(start,-.16),(start,r)]
 for k in range(n):
  profile.append((start+(k+1)*t,(k+1)*r))
  if k+1<n:profile.append((start+(k+1)*t,(k+2)*r))
 profile.extend([(start+n*t,n*r-.16),(start,-.16)])
 profile=profile[:-1];N=len(profile)
 verts=[world(s,y,l) for l in (-width/2,width/2) for s,y in profile];faces=[tuple(reversed(range(N))),tuple(range(N,2*N))]
 for i in range(N):j=(i+1)%N;faces.append((i,j,N+j,N+i))
 # Recalculate normals in Blender to handle opposite flight directions consistently.
 obj=mesh('Escada_'+str(e['id']),verts,faces,con)
 rv=[];rf=[]
 for side in (-1,1):
  lateral=side*(width/2-.055);a=world(start+.10,r+.95,lateral);b=world(start+(n-.25)*t,n*r+.95,lateral)
  bar(rv,rf,a,b,.037);bar(rv,rf,world(start+.10,r+.48,lateral),world(start+(n-.25)*t,n*r+.48,lateral),.023)
  for k in sorted(set(list(range(0,n,3))+[n-1])):
   s=start+(k+.45)*t;y=(k+1)*r;bar(rv,rf,world(s,y,lateral),world(s,y+.95,lateral),.028)
 mesh('Corrimao_'+str(e['id']),rv,rf,metal)
 # Connect adjacent return flights with a landing beyond the last riser.
 if idx+1<len(E):
  nxt=E[idx+1];end=Vector(world(start+n*t,n*r,0));ns=Vector((nxt['ox']+nxt['dx']*nxt['sIni'],nxt['baseY'],nxt['oz']+nxt['dz']*nxt['sIni']))
  if e.get('gerada_por') and nxt.get('gerada_por') and abs(ns.y-end.y)<.035 and (ns-end).length<2.0 and e['dx']*nxt['dx']+e['dz']*nxt['dz']<-.9:
   center=(end+ns)*.5+Vector((e['dx']*.45,-.08,e['dz']*.45));sz=[abs(ns.x-end.x)+width,.16,abs(ns.z-end.z)+width]
   if abs(e['dx'])>.5:sz[0]=1.0
   else:sz[2]=1.0
   v=[];f=[];box(v,f,center,sz);mesh('Patamar_'+str(e['id']),v,f,con)
# Correct winding consistently using Blender's mesh normal operator, then export the corrected triangles.
for obj,entry in zip(list(bpy.context.scene.objects),meshes):
 pass
for entry in meshes:
 obj=bpy.data.objects[entry['nome']];bpy.context.view_layer.objects.active=obj;obj.select_set(True)
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');obj.select_set(False)
 obj.data.calc_loop_triangles();entry['triangulos']=[i for tri in obj.data.loop_triangles for i in tri.vertices]
(OUT/'escadas_blender.json').write_text(json.dumps(dict(malhas=meshes)))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'escadas_com_corrimao.blend'))
print('STAIRS_EXPORTED',len(E),'MESHES',len(meshes))
# Seated barber cloth: neck opening, shoulders, lap drape and folds. Unity Y-up geometry.
bpy.ops.wm.read_factory_settings(use_empty=True)
cloth=bpy.data.materials.new('TecidoBarbeiro');cloth.diffuse_color=(.07,.075,.08,1)
v=[];f=[];segments=48
rings=[(.53,.09,.08,.0),(.46,.24,.16,.015),(.32,.31,.23,.035),(.12,.34,.34,.12),(-.03,.38,.46,.22),(-.24,.40,.49,.25),(-.48,.42,.47,.24)]
for row,(y,rx,rz,cz) in enumerate(rings):
 for i in range(segments):
  a=math.tau*i/segments;fold=1+.026*math.cos(a*12)*(row/(len(rings)-1));v.append((rx*math.cos(a)*fold,y,cz+rz*math.sin(a)*fold))
for row in range(len(rings)-1):
 for i in range(segments):a=row*segments+i;b=row*segments+(i+1)%segments;f.append((a,b,b+segments,a+segments))
o=mesh('CapaBarbeiroSentado',v,f,cloth);bpy.context.view_layer.objects.active=o;o.select_set(True)
solid=o.modifiers.new('Espessura tecido','SOLIDIFY');solid.thickness=.003
bpy.ops.object.modifier_apply(modifier=solid.name)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'toalha_barbeiro_sentado.blend'))
dest=RES/'Visuals/barber_cape.fbx'
if dest.exists() and not (BACK/dest.name).exists():shutil.copy2(dest,BACK/dest.name)
bpy.ops.export_scene.fbx(filepath=str(dest),use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
print('CAPE_EXPORTED',dest)
