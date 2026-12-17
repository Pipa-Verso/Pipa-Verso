// O12L (15/11): no Play — passaros do bando Passaros_mata_9: posição e se algum está dentro de prédio LP_.
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var sb = new StringBuilder(); var g = GameObject.Find("Passaros_mata_9");
  if (g == null) return "sem Passaros_mata_9";
  var lps = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_") && !l.name.Contains("_medio")).Select(l => l.GetComponentInChildren<BoxCollider>()).Where(b => b != null).ToList();
  sb.Append($"bando em {g.transform.position:F1} comps {string.Join(",", g.GetComponents<Component>().Select(c => c.GetType().Name))} filhos {g.transform.childCount}\n");
  int dentro = 0; foreach (Transform t in g.transform) { var p = t.position; var b = lps.FirstOrDefault(x => x.bounds.Contains(p)); if (b != null) { dentro++; sb.Append($"  {t.name} {p:F1} DENTRO de {b.name}\n"); } }
  return $"dentro {dentro}\n" + sb; } }
