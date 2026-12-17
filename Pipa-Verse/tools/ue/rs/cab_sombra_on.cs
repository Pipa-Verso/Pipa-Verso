using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora"; int n = 0;
  foreach (var m in Resources.FindObjectsOfTypeAll<Material>().Where(x => x.shader != null && x.shader.name.Contains("MegaHair"))) { m.SetShaderPassEnabled("ShadowCaster", true); n++; } return "sombra do cabelo religada em " + n; } }
