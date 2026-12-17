using UnityEngine; using UnityEngine.AI; using System.Text;
// T12 (21/10/2026): só leitura — medições na frente do Hall (chão, vãos das portas, NavMesh)
public static class Script { public static string Run() { var s=new StringBuilder();
 Physics.SyncTransforms();
 foreach (var z in new[]{99.5f,100.6f,101.0f,102.2f,103.0f,105f}) { var o=new Vector3(770f,6f,z); s.Append($"chao z{z}: "); if (Physics.Raycast(o,Vector3.down,out var h,10f,~0,QueryTriggerInteraction.Ignore)) s.Append($"{h.point.y:F3} {h.collider.name}\n"); else s.Append("nada\n"); }
 // varredura horizontal ao longo da fachada (y=1.0 e 2.0), do lado de fora para dentro
 foreach (var y in new[]{1.0f,2.0f}) { s.Append($"vaos y{y} (raio de z=100 para +z, 4 m): "); bool ab=false; float ini=0; for (float x=745.5f;x<=784.5f;x+=0.1f){ bool livre=!Physics.Raycast(new Vector3(x,y,100.0f),Vector3.forward,out var h,4f,~0,QueryTriggerInteraction.Ignore); if(livre&&!ab){ab=true;ini=x;} if(!livre&&ab){ab=false;s.Append($"[{ini:F1}..{x-0.1f:F1}] ");} } if(ab) s.Append($"[{ini:F1}..fim]"); s.Append("\n"); }
 // o que o raio bate em cada porta
 foreach (var x in new[]{766.5f,767.5f,769.5f,770.5f,772.5f,773.5f}) { if (Physics.Raycast(new Vector3(x,1.2f,100f),Vector3.forward,out var h,4f,~0,QueryTriggerInteraction.Ignore)) s.Append($"x{x}: bate {h.collider.name} z{h.point.z:F2}\n"); else s.Append($"x{x}: livre\n"); }
 // NavMesh
 var fora=new Vector3(770f,0.3f,99.5f); var dentro=new Vector3(780.4f,0.3f,120.6f);
 bool a=NavMesh.SamplePosition(fora,out var hf,2f,NavMesh.AllAreas), b=NavMesh.SamplePosition(dentro,out var hd,2f,NavMesh.AllAreas);
 s.Append($"navmesh fora {a} {hf.position} dentro {b} {hd.position}\n");
 if(a&&b){ var p=new NavMeshPath(); NavMesh.CalculatePath(hf.position,hd.position,NavMesh.AllAreas,p); s.Append($"caminho {p.status} cantos {p.corners.Length}: "); foreach(var c in p.corners) s.Append(c.ToString("F1")+" "); s.Append("\n"); }
 foreach (var sf in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None)) s.Append($"surface {sf.name} collect {sf.collectObjects} geom {sf.useGeometry}\n");
 var obs = Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None); s.Append($"NavMeshObstacle na cena: {obs.Length}\n");
 // portas: lado mais grosso
 return s.ToString(); } }
