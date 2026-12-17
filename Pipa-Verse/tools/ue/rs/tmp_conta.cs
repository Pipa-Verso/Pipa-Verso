using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var t = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_")).ToList();
  var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_")).ToList();
  return $"objetos Empinador_ {t.Count} (ativos {t.Count(x => x.gameObject.activeInHierarchy)}) | Personagem {p.Count} | jogador {PipaVerse.Jogador.Atual?.transform.position} | {string.Join(", ", t.Take(4).Select(x => x.name + "@" + x.position.ToString("F0")))}"; } }
