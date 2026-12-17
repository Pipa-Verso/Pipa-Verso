using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using Newtonsoft.Json.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var inst = new List<NavMeshDataInstance>();
  foreach (var b in new[]{"Praca","LajeNova","Parque"}) { var d = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/PipaVerse/Resources/NavMeshBairros/" + b + ".asset"); if (d) inst.Add(NavMesh.AddNavMeshData(d)); }
  try {
    var P = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/v2/plano_colocar.json"));
    var r = new Dictionary<string, int[]>();
    foreach (var p in P) { string g = (string)p["regiao"]; if (!r.ContainsKey(g)) r[g] = new int[3]; r[g][0]++;
      var c = new Vector3((float)p["x"], (float)p["y"] + 0.3f, (float)p["z"]); var f = new Vector3((float)p["fx"], 0, (float)p["fz"]); float dep = (float)p["dep"];
      if (NavMesh.SamplePosition(c, out var h, 0.4f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - (float)p["y"]) < 0.6f) r[g][1]++;   // navmesh no chão DENTRO da casa (não devia)
      var fr = c + f * (dep / 2f + 1.5f); if (NavMesh.SamplePosition(fr, out var h2, 1.0f, NavMesh.AllAreas)) r[g][2]++; }   // calçada/viela na frente andável
    var u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"), @"--- !u!115 ").Count;
    var t7 = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/Quadras_T07");
    return string.Join("\n", r.Select(kv => $"{kv.Key}: casas={kv.Value[0]} navmesh_no_chao_dentro_da_casa={kv.Value[1]} frente_andavel={kv.Value[2]}")) + $"\nQuadras_T07={(t7 ? t7.childCount : -1)} !u!115={u115}";
  } finally { foreach (var i in inst) NavMesh.RemoveNavMeshData(i); }
} }
