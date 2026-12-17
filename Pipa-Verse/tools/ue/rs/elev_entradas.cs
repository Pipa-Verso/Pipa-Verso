using UnityEngine; using System.Linq;
public static class Script { public static string Run() =>
  string.Join(";", Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsSortMode.None).OrderBy(e => int.Parse(e.torre.Substring(1))).Select(e => {
      var d = e.terreo.chamar - e.entrada; d.y = 0; d.Normalize(); var p = e.entrada - d * 2.5f;   // 2,5 m para fora da porta, na calçada
      return $"{e.torre},{p.x:F2},{p.z:F2}"; })); }
