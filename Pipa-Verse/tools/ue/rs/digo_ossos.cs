using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (m == null) return "sem missão (fora do Play?)";
  return string.Join(",", m.digo.GetComponentsInChildren<Transform>(true).Select(t => t.name).Where(n => n.ToLower().Contains("head") || n.ToLower().Contains("neck"))); } }
