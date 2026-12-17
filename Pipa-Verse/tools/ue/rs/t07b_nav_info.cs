using UnityEngine; using UnityEditor; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var s in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None)) sb.AppendLine($"{s.name} pos={s.transform.position} centro={s.center} tam={s.size} collect={s.collectObjects} data={(s.navMeshData ? AssetDatabase.GetAssetPath(s.navMeshData) : "-")} voxel={s.overrideVoxelSize}/{s.voxelSize}");
  var P = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/v2/plano_colocar.json"));
  foreach (var g in P.GroupBy(p => (string)p["regiao"])) { int dentro = 0; foreach (var p in g) { var v = new Vector3((float)p["x"], (float)p["y"], (float)p["z"]);
      foreach (var s in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None)) { var b = new Bounds(s.transform.TransformPoint(s.center), s.size); if (b.Contains(v + Vector3.up)) { dentro++; break; } } }
    sb.AppendLine($"{g.Key}: {g.Count()} casas, dentro de volume de NavMeshSurface da cena: {dentro}"); }
  return sb.ToString(); } }
