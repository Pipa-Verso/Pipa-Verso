using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var t = Object.FindObjectsByType<PipaVerse.Demo.TelaCarregando>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  return "carregando=" + t.Any(x => x.Aberta) + " n=" + t.Length + " t=" + Time.time.ToString("F0"); } }
