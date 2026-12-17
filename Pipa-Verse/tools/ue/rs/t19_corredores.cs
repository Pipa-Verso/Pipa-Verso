// 12/11 (t19): SÓ LEITURA. Procura corredores estreitos (1,0–2,6 m entre duas paredes altas, livre ≥ 6 m no comprimento).
using UnityEngine; using System.Collections.Generic; using System.Linq;
public static class Script {
 public static string Run(){
  var cols = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  var b = new Bounds(Vector3.zero, Vector3.zero); bool tem=false;
  foreach(var c in cols){ if(c.isTrigger) continue; if(!tem){b=c.bounds;tem=true;} else b.Encapsulate(c.bounds); }
  var achados = new List<Vector4>();
  float x0=Mathf.Max(b.min.x,-700), x1=Mathf.Min(b.max.x,700), z0=Mathf.Max(b.min.z,-700), z1=Mathf.Min(b.max.z,700);
  for(float x=x0;x<x1;x+=1.5f) for(float z=z0;z<z1;z+=1.5f){
   var top=new Vector3(x,60,z);
   if(!Physics.Raycast(top,Vector3.down,out var hc,120f,~0,QueryTriggerInteraction.Ignore)) continue;
   if(hc.normal.y<0.9f) continue;
   var p=hc.point+Vector3.up*0.8f;
   foreach(var d in new[]{Vector3.right,Vector3.forward}){
    var perp=new Vector3(d.z,0,d.x);
    if(!Physics.Raycast(p,d,out var a,2.6f,~0,QueryTriggerInteraction.Ignore)) continue;
    if(!Physics.Raycast(p,-d,out var c2,2.6f,~0,QueryTriggerInteraction.Ignore)) continue;
    float w=a.distance+c2.distance; if(w<1.0f||w>2.6f) continue;
    var p2=p+Vector3.up*1.7f;
    if(!Physics.Raycast(p2,d,3f,~0,QueryTriggerInteraction.Ignore)||!Physics.Raycast(p2,-d,3f,~0,QueryTriggerInteraction.Ignore)) continue;
    if(Physics.Raycast(p,perp,6f,~0,QueryTriggerInteraction.Ignore)||Physics.Raycast(p,-perp,6f,~0,QueryTriggerInteraction.Ignore)) continue;
    achados.Add(new Vector4(p.x,hc.point.y,p.z,w));
   }
  }
  // agrupa a cada 12 m
  var grupos=new List<List<Vector4>>();
  foreach(var a in achados){ var g=grupos.FirstOrDefault(gg=>gg.Any(q=>(new Vector2(q.x-a.x,q.z-a.z)).magnitude<3.1f)); if(g==null) grupos.Add(new List<Vector4>{a}); else g.Add(a); }
  var qs=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Quiosque")).Select(t=>t.position).ToList();
  var s=new System.Text.StringBuilder(); foreach(var q in qs) s.Append($"quiosque {q}\n"); s.Append($"cols={cols.Length} bounds={b.min}..{b.max} pontos={achados.Count} grupos={grupos.Count}\n");
  foreach(var g in grupos.Where(g=>g.Count>=4).OrderBy(g=>qs.Count==0?0:qs.Min(q=>(new Vector2(q.x-g[0].x,q.z-g[0].z)).magnitude)).Take(40)){ var m=new Vector3(g.Average(q=>q.x),g.Average(q=>q.y),g.Average(q=>q.z));
   var h=Physics.OverlapSphere(m+Vector3.up,3f).Select(c=>c.name).Distinct().Take(4);
   float dq=qs.Count==0?-1:qs.Min(q=>(new Vector2(q.x-m.x,q.z-m.z)).magnitude); s.Append($"dq={dq:F0} n={g.Count} centro=({m.x:F1};{m.y:F2};{m.z:F1}) larg={g.Average(q=>q.w):F2} [{string.Join(",",h)}]\n"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t19_bike_parede/corredores.txt",s.ToString());
  return "ok "+achados.Count;
 }
}
