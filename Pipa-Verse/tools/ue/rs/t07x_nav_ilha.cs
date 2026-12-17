// 29/10 T07 (T30): o NavMesh no chão de DENTRO das casas é ilha fechada (NPC não entra) ou liga com a rua? Edição: carrega os NavMesh dos bairros,
// para cada casa da Quadras_T07 com NavMesh dentro, tenta caminho da calçada (4 lados, 2,5 m fora) até o miolo. PathComplete = NPC entra (ruim).
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "ERRO play";
  var inst = new List<NavMeshDataInstance>(); foreach (var b in new[] { "Praca", "LajeNova", "Parque", "Centro", "Arena" }) { var d = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/PipaVerse/Resources/NavMeshBairros/" + b + ".asset"); if (d) inst.Add(NavMesh.AddNavMeshData(d)); }
  var sb = new StringBuilder(); int n = 0, comIlha = 0, entra = 0, semFora = 0; var path = new NavMeshPath();
  try { foreach (Transform u in GameObject.Find("ReeloCityBairros/CasasNovas/Quadras_T07").transform) {
      var rs = u.GetComponentsInChildren<MeshRenderer>().Where(r => !r.name.Contains("LOD1") && !r.name.Contains("Longe")).ToArray(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); n++;
      var c = new Vector3(b.center.x, b.min.y + 0.1f, b.center.z); if (!NavMesh.SamplePosition(c, out var hi, 0.5f, NavMesh.AllAreas) || new Vector2(hi.position.x - c.x, hi.position.z - c.z).magnitude > 0.4f) continue; comIlha++;
      bool achouFora = false, ok = false;
      foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) { float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
        var f = c + d * (ext + 2.5f); if (!NavMesh.SamplePosition(f, out var hf, 1.5f, NavMesh.AllAreas)) continue; achouFora = true;
        if (NavMesh.CalculatePath(hf.position, hi.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) { ok = true; break; } }
      if (!achouFora) semFora++; if (ok) { entra++; sb.AppendLine("NPC_ENTRA\t" + u.name); } } }
  finally { foreach (var i in inst) NavMesh.RemoveNavMeshData(i); }
  var r2 = $"casas={n} com_navmesh_no_miolo={comIlha} caminho_rua->miolo_completo={entra} sem_navmesh_fora={semFora}";
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/nav_ilha.txt", r2 + "\n" + sb); return r2; } }
