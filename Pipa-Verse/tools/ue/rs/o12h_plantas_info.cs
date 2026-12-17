// o12h: quantos PlantasInstanciadas existem no Play e onde
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var ps = Object.FindObjectsByType<PipaVerse.PlantasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  return $"n={ps.Length} " + string.Join(" ; ", ps.Take(12).Select(p => $"{p.gameObject.scene.name}/{p.name} on={p.isActiveAndEnabled} carreg={p.Carregadas} tipos={p.Tipos?.Length} perto={p.cenaPerto}"));
} }
