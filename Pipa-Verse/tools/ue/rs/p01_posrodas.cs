using UnityEditor; using UnityEngine; using System.Linq; public static class Script { public static string Run() {
  var b = PipaVerse.Skateboard.Todos.FirstOrDefault(); if (b == null) return "sem skate";
  var bt = b.transform; float minY = b.PosRodas.Min(p => p.y);
  return "PosRodas=" + b.PosRodas.Length + " " + string.Join(" ", b.PosRodas.Select(p => p.ToString("F3"))) + " Centro=" + b.CentroRodas.ToString("F3") + " R=" + b.RaioRoda.ToString("F3") + " AlturaOrigem=" + b.AlturaOrigem.ToString("F3");
} }
