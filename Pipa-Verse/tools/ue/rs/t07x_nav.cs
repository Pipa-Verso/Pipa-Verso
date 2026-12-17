// 29/10 T07 (assumida pelo T30) — Play: NavMesh dentro das casas da Quadras_T07? Para cada casa, 9 pontos no miolo da planta (60%):
// NavMesh.SamplePosition a 0,4 m do chão. Casa com NavMesh no chão de dentro = NPC/carro atravessa. Grava t07/nav_play.txt
using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var raiz = GameObject.Find("ReeloCityBairros/CasasNovas/Quadras_T07"); var sb = new StringBuilder(); int n = 0, ruins = 0, pts = 0;
  foreach (Transform u in raiz.transform) { var rs = u.GetComponentsInChildren<MeshRenderer>().Where(r => !r.name.Contains("LOD1") && !r.name.Contains("Longe")).ToArray(); if (rs.Length == 0) continue;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); n++; int dentro = 0;
    for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) { var p = new Vector3(b.center.x + i * b.extents.x * 0.6f, b.min.y + 0.1f, b.center.z + k * b.extents.z * 0.6f);
      if (NavMesh.SamplePosition(p, out var h, 0.4f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - p.y) < 0.4f && new Vector2(h.position.x - p.x, h.position.z - p.z).magnitude < 0.3f) dentro++; }
    pts += dentro; if (dentro >= 3) { ruins++; sb.AppendLine($"NAVMESH_DENTRO\t{u.name}\t{dentro}/9"); } }
  var tri = NavMesh.CalculateTriangulation(); var cab = $"casas={n} com_navmesh_dentro(>=3/9)={ruins} pontos={pts} navmesh_tri={tri.indices.Length / 3}";
  System.IO.Directory.CreateDirectory("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07"); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/nav_play.txt", cab + "\n" + sb); return cab; } }
