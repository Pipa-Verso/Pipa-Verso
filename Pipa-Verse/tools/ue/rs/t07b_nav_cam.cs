using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using Newtonsoft.Json.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  var t7 = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/Quadras_T07");
  sb.AppendLine("layers casas: " + string.Join(",", t7.GetComponentsInChildren<Collider>().GroupBy(c => LayerMask.LayerToName(c.gameObject.layer) + "(" + c.gameObject.layer + ")").Select(g => g.Key + "x" + g.Count())));
  sb.AppendLine("MascaraCenario=" + (int)System.Type.GetType("PipaVerse.Tri, Assembly-CSharp").GetField("MascaraCenario").GetValue(null));
  var P = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/v2/plano_colocar.json"));
  int n = 0, completo = 0, dentro = 0; var path = new NavMeshPath(); float maxl = 0;
  foreach (var p in P) { if ((string)p["regiao"] == "Laje_Nova" || (string)p["regiao"] == "Parque_Solto") continue;
    var c = new Vector3((float)p["x"], (float)p["y"] + 0.3f, (float)p["z"]); var f = new Vector3((float)p["fx"], 0, (float)p["fz"]); float dep = (float)p["dep"];
    if (!NavMesh.SamplePosition(c, out var hc, 0.4f, NavMesh.AllAreas)) continue; dentro++;
    var fr = c + f * (dep / 2f + 1.5f); if (!NavMesh.SamplePosition(fr, out var hf, 1.0f, NavMesh.AllAreas)) continue; n++;
    if (NavMesh.CalculatePath(hf.position, hc.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) { completo++; float l = 0; for (int i = 1; i < path.corners.Length; i++) l += Vector3.Distance(path.corners[i-1], path.corners[i]); maxl = Mathf.Max(maxl, l); } }
  sb.AppendLine($"casas com navmesh no centro={dentro}; testadas frente->centro={n}; caminho completo (entra pela porta/portão)={completo}; maior caminho={maxl:F1} m");
  // conferir se algum caminho atravessa parede: raio horizontal ao longo dos cantos do caminho contra colisores da casa
  return sb.ToString(); } }
