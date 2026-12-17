// O12L (16/11): só lê. Camada dos prédios LP_ e se entra na máscara do cenário (NavMesh/raios).
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  int mask = PipaVerse.Tri.MascaraCenario;
  var g = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).GroupBy(l => l.gameObject.layer).Select(x => $"camada {x.Key} ({LayerMask.LayerToName(x.Key)}) na máscara={((mask >> x.Key) & 1) == 1}: {x.Count()} prédios");
  var q = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(l => l.name == "LP_Predio_Q20_113");
  return string.Join("\n", g) + $"\nQ20_113 caixa {q.GetComponent<BoxCollider>().bounds.min:F2}..{q.GetComponent<BoxCollider>().bounds.max:F2} ligado {q.GetComponent<BoxCollider>().enabled}"; } }
