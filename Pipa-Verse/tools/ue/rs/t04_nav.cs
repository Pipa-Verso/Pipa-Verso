using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb=new System.Text.StringBuilder();
  foreach (var n in new[]{"Navegacao","Navegacao_PracaVento"}) { var g=GameObject.Find(n); sb.AppendLine(n+": "+string.Join(", ", g.GetComponents<Component>().Select(c=>c.GetType().Name)));
    var s=g.GetComponent<Unity.AI.Navigation.NavMeshSurface>(); if(s) sb.AppendLine($"  collect={s.collectObjects} geom={s.useGeometry} layers={s.layerMask.value} data={(s.navMeshData?AssetDatabase.GetAssetPath(s.navMeshData):"-")} agent={s.agentTypeID}"); }
  sb.AppendLine("obstaculos na cena: "+Object.FindObjectsByType<UnityEngine.AI.NavMeshObstacle>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length+" carve="+Object.FindObjectsByType<UnityEngine.AI.NavMeshObstacle>(FindObjectsInactive.Include,FindObjectsSortMode.None).Count(o=>o.carving));
  foreach (var p in new[]{ new Vector3(37,3.1f,-7.94f), new Vector3(37,3.1f,-9.5f), new Vector3(37,3.1f,-11.6f), new Vector3(22.06f,3.1f,8), new Vector3(20.5f,3.1f,8), new Vector3(53.5f,3.1f,8), new Vector3(-46.2f,6.1f,-30), new Vector3(0,13.1f,-96.2f)}) {
    UnityEngine.AI.NavMeshHit h; bool ok=UnityEngine.AI.NavMesh.SamplePosition(p,out h,0.3f,-1); sb.AppendLine($"navmesh em {p}: {ok} {(ok?h.position.ToString():"")}");
    if (Physics.Raycast(p+Vector3.up*3, Vector3.down, out var rh, 6)) sb.AppendLine($"   chao {rh.point.y:F2} {rh.collider.name}"); }
  var t=GameObject.FindWithTag("Player"); if(t){ var cc=t.GetComponent<CharacterController>(); sb.AppendLine($"Player {t.name} layer={LayerMask.LayerToName(t.layer)} cc={(cc?cc.radius+"/"+cc.height:"-")}"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/nav.txt", sb.ToString()); return "ok"; }}
