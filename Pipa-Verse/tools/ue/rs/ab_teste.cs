using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  // A/B em Play, sem salvar: sombras, floresta, moradores, Vila
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  var modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/ab.txt").Trim();
  string s = $"[{modo}] batches {UnityStats.batches} tris {UnityStats.triangles / 1000}k render {UnityStats.renderTime * 1000:F1}ms; ";
  if (modo == "sombra0") rp.shadowDistance = 0; if (modo == "sombra150") rp.shadowDistance = 150;
  if (modo.StartsWith("off:") || modo.StartsWith("on:")) { var n = modo.Split(':')[1]; var g = GameObject.Find(n); if (g) g.SetActive(modo.StartsWith("on:")); s += n + (g ? " ok" : " ?"); }
  return s;
} }
