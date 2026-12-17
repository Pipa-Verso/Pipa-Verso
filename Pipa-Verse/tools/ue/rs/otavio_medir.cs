// 11/12/2026: custo do Otávio novo na tela: fps médio, batches/triângulos (UnityStats) com o Otávio visível e com ele escondido.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var v = Object.FindFirstObjectByType<PipaVerse.Avatares.OtavioNovoVisual>(); if (v == null) return "sem Otávio novo";
  string Estado() => $"fps={1f / Time.smoothDeltaTime:F0} ms={Time.smoothDeltaTime * 1000:F1} batches={UnityEditor.UnityStats.batches} setpass={UnityEditor.UnityStats.setPassCalls} tris={UnityEditor.UnityStats.triangles / 1000}k";
  var on = @ARG@;
  foreach (var r in v.GetComponentsInChildren<Renderer>(true).Where(r => r.transform.IsChildOf(v.Visual) || r.name.Contains("Cacho") || r.name.Contains("Brinco"))) r.forceRenderingOff = !on;
  return (on ? "VISIVEL " : "ESCONDIDO ") + Estado();
} }
