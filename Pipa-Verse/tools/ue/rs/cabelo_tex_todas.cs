using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var g = Resources.FindObjectsOfTypeAll<Texture>().Where(t => t.name.Contains("AlbedoTransparency") && t.name.ToLower().Contains("hair")).GroupBy(t => t.width).Select(k => $"{k.Key}px: {k.Count()}");
  return string.Join(" | ", g); } }
