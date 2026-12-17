using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run(){ var t=NavMesh.CalculateTriangulation(); string s=$"tris={t.indices.Length/3}";
  foreach(var p in new[]{new Vector3(-22f,0.2f,56.5f),new Vector3(-64f,0.2f,56.5f),new Vector3(63f,0.2f,57f),new Vector3(-24.7f,0.98f,54.85f)}){ bool ok=NavMesh.SamplePosition(p,out var h,0.3f,-1); s+=$" | {p}: {(ok?"navegável "+h.position.ToString("F2"):"não")}"; } return s; } }
