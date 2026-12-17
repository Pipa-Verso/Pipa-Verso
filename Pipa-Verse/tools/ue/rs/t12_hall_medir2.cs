using UnityEngine; using UnityEngine.AI; using System.Text;
// T12 (21/10/2026): só leitura — chão na porta e se o interior do Hall tem outra entrada além das 3 portas
public static class Script { public static string Run() { var s=new StringBuilder();
 foreach (var z in new[]{99.5f,100.6f,101.0f,102.2f,103.0f,105f}) { var o=new Vector3(770f,2.0f,z); s.Append($"chao z{z}: "); if (Physics.Raycast(o,Vector3.down,out var h,5f,~0,QueryTriggerInteraction.Ignore)) s.Append($"{h.point.y:F3} {h.collider.name}\n"); else s.Append("nada\n"); }
 var dentro=new Vector3(770f,0.3f,110f); NavMesh.SamplePosition(dentro,out var hd,2f,NavMesh.AllAreas);
 var fora=new[]{new Vector3(740f,0.3f,95f),new Vector3(740f,0.3f,125f),new Vector3(770f,0.3f,130f),new Vector3(790f,0.3f,125f),new Vector3(790f,0.3f,95f)};
 foreach (var f in fora){ if(!NavMesh.SamplePosition(f,out var hf,4f,NavMesh.AllAreas)){s.Append($"{f}: sem navmesh\n");continue;} var p=new NavMeshPath(); NavMesh.CalculatePath(hf.position,hd.position,NavMesh.AllAreas,p);
   bool pelaPorta=false; for(int i=1;i<p.corners.Length;i++){var a=p.corners[i-1];var b=p.corners[i]; if((a.z-101.6f)*(b.z-101.6f)<=0){float t=(101.6f-a.z)/(b.z-a.z+1e-6f); float x=a.x+(b.x-a.x)*t; if(x>765.9f&&x<774.1f) pelaPorta=true; else s.Append($"  cruza z101.6 em x{x:F1}! ");}}
   s.Append($"{f}: {p.status} cantos {p.corners.Length} pela porta={pelaPorta} | "); foreach(var c in p.corners) s.Append(c.ToString("F1")+" "); s.Append("\n"); }
 // caixa de navmesh do interior: triângulos dentro do Hall
 var tri=NavMesh.CalculateTriangulation(); int n=0; Vector3 mn=Vector3.one*1e9f,mx=-Vector3.one*1e9f; foreach(var v in tri.vertices){ if(v.x>746&&v.x<784&&v.z>101.8f&&v.z<123.4f&&v.y<1.5f){n++;mn=Vector3.Min(mn,v);mx=Vector3.Max(mx,v);} } s.Append($"vértices navmesh dentro do hall (térreo): {n} {mn} {mx}\n");
 foreach (var o in Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None)) s.Append($"obst {o.name} carve {o.carving} pos {o.transform.position}\n");
 return s.ToString(); } }
