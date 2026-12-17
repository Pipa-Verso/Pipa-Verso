// T07 v3: leitura — NavMesh em volta das 14 casas novas: frente andável (raio 2,5 m), caminho frente→dentro, limites dos bairros
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using Newtonsoft.Json.Linq; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var inst = new List<NavMeshDataInstance>();
  var bt = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
  var dic = (Dictionary<string, (Vector3 centro, Vector2 meia)>)bt.GetField("Bairros").GetValue(null);
  foreach (var kv in dic) sb.AppendLine($"bairro {kv.Key}: x {kv.Value.centro.x - kv.Value.meia.x:F0}..{kv.Value.centro.x + kv.Value.meia.x:F0} z {kv.Value.centro.z - kv.Value.meia.y:F0}..{kv.Value.centro.z + kv.Value.meia.y:F0}");
  foreach (var s in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None)) sb.AppendLine($"surface {s.name} data={(s.navMeshData ? s.navMeshData.name : "-")} centro={s.transform.position + s.center} tam={s.size} coleta={s.collectObjects}");
  foreach (var b in new[]{"Praca","LajeNova","Parque"}) { var d = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/PipaVerse/Resources/NavMeshBairros/" + b + ".asset"); if (d) inst.Add(NavMesh.AddNavMeshData(d)); }
  try {
    var P = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/v3/plano_colocar.json"));
    foreach (var p in P) { var c = new Vector3((float)p["x"], (float)p["y"] + 0.3f, (float)p["z"]); var f = new Vector3((float)p["fx"], 0, (float)p["fz"]); float dep = (float)p["dep"];
      var fr = c + f * (dep / 2f + 1.5f); bool frente = NavMesh.SamplePosition(fr, out var hf, 2.5f, NavMesh.AllAreas);
      bool dentro = NavMesh.SamplePosition(c, out var hc, 0.4f, NavMesh.AllAreas) && Mathf.Abs(hc.position.y - (float)p["y"]) < 0.6f;
      string cam = "-"; if (frente && dentro) { var path = new NavMeshPath(); NavMesh.CalculatePath(hf.position, hc.position, NavMesh.AllAreas, path); cam = path.status.ToString(); }
      sb.AppendLine($"{p["regiao"]} ({(float)p["x"]:F1},{(float)p["z"]:F1}) frente={(frente ? "sim d=" + Vector3.Distance(hf.position, fr).ToString("F1") : "NAO")} ilha_dentro={dentro} caminho_frente_para_dentro={cam}"); }
  } finally { foreach (var i in inst) NavMesh.RemoveNavMeshData(i); }
  return sb.ToString();
} }
