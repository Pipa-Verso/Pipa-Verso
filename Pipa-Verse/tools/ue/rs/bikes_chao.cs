// Bikes da cena: altura da raiz, ponto mais baixo das rodas (malha), chão embaixo de cada roda (MascaraCenario).
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var b in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var rodas = b.GetComponentsInChildren<Renderer>(true).Where(r => r.name.Contains("Wheel") || r.name.ToLower().Contains("tire") || r.name.ToLower().Contains("pneu")).ToList();
    var todos = b.GetComponentsInChildren<Renderer>(true); float minTudo = todos.Min(r => r.bounds.min.y);
    string rs = string.Join(", ", rodas.Take(4).Select(r => { float chao = float.NaN; var c = r.bounds.center; var hs = Physics.RaycastAll(new Vector3(c.x, c.y + 1, c.z), Vector3.down, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).Where(h => h.collider.GetComponentInParent<PipaVerse.Bicicleta>() == null).OrderBy(h => h.distance); if (hs.Any()) chao = hs.First().point.y; return $"{r.name} min{r.bounds.min.y:F3} chão{chao:F3} (afunda {(chao - r.bounds.min.y) * 100:F0} cm)"; }));
    sb.Append($"{b.name} ativo={b.gameObject.activeInHierarchy} raizY {b.transform.position.y:F3} menorY {minTudo:F3} | {rs} || "); }
  return sb.ToString(); } }
