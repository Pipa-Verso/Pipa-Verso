// 29/10 T30 (Play): NPCs do Centro andam e não entram em prédio? "ini" guarda posições dos NavMeshAgent no Centro; "fim" (10–20 s depois)
// diz quantos andaram >1 m e quantos estão dentro da planta (miolo 60%) de algum prédio do Centro abaixo de 2 m do chão. Grava predios/npc_centro.txt
using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script { const string K = "t30_npc_ini";
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var c = new Bounds(new Vector3(371, 0, 371.5f), new Vector3(334, 200, 326));
    var ags = Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None).Where(a => a && a.isActiveAndEnabled && c.Contains(a.transform.position)).ToList();
    if ("@ARG@" == "ini") { System.AppDomain.CurrentDomain.SetData(K, ags.ToDictionary(a => a.GetInstanceID(), a => a.transform.position)); return $"ini: {ags.Count} agentes no Centro, navmesh={ags.Count(a => a.isOnNavMesh)}"; }
    var ini = System.AppDomain.CurrentDomain.GetData(K) as Dictionary<int, Vector3>; if (ini == null) return "sem ini";
    var pred = new List<Bounds>();
    foreach (var gp in new[] { "ReeloCityBairros/Bairro_Centro/PrediosNovos", "ReeloCityBairros/Bairro_Centro/PrediosReais" }) foreach (Transform u in GameObject.Find(gp).transform) {
      var rs = u.GetComponentsInChildren<MeshRenderer>().Where(r => !r.name.Contains("LOD1")).ToArray(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      b.SetMinMax(new Vector3(b.center.x - b.extents.x * 0.6f, b.min.y - 0.5f, b.center.z - b.extents.z * 0.6f), new Vector3(b.center.x + b.extents.x * 0.6f, b.min.y + 2f, b.center.z + b.extents.z * 0.6f)); pred.Add(b); }
    int andaram = 0, dentro = 0, n = 0; var sb = new StringBuilder();
    foreach (var a in ags) { n++; var p = a.transform.position; if (ini.TryGetValue(a.GetInstanceID(), out var p0) && Vector3.Distance(p, p0) > 1f) andaram++;
      if (pred.Any(b => b.Contains(p))) { dentro++; sb.AppendLine($"DENTRO {a.name} ({p.x:F1};{p.y:F1};{p.z:F1})"); } }
    var r2 = $"fim: agentes={n} andaram>1m={andaram} dentro_de_predio={dentro} no_navmesh={ags.Count(a => a.isOnNavMesh)}";
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/npc_centro.txt", r2 + "\n" + sb); return r2; } }
