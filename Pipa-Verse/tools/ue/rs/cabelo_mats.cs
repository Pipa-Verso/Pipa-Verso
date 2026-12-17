using UnityEngine; using System.Linq; using System.Text; using System.Reflection; using System.Collections;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var sb = new StringBuilder();
  var tr = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(b => b.GetType().Name == "TingirRoupas" && b.transform.root.name == "Jogador").FirstOrDefault();
  if (tr == null) return "sem TingirRoupas no jogador";
  var foscos = tr.GetType().GetField("foscos", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(tr) as IDictionary;
  foreach (DictionaryEntry e in foscos) {
    var nossa = e.Key as Material; var orig = e.Value as Material; if (nossa == null || orig == null || !nossa.shader.name.Contains("Hair")) continue;
    sb.Append($"{orig.name}: fila {orig.renderQueue}/{nossa.renderQueue}, keywords iguais {orig.shaderKeywords.OrderBy(x => x).SequenceEqual(nossa.shaderKeywords.OrderBy(x => x))} | ");
    foreach (var p in orig.GetTexturePropertyNames()) { var a = orig.GetTexture(p); var b = nossa.GetTexture(p); if (a == null && b == null) continue;
      sb.Append($"{p}: orig {(a ? a.name + " " + a.width : "-")} / nossa {(b ? b.name + " " + b.width : "-")}{(a == b ? " (mesma)" : " DIFERENTE")}; "); }
    foreach (var p in new[] { "_Cutoff", "_AlphaClipThreshold", "_AlphaCutoff", "_Surface", "_AlphaClip" }) if (orig.HasProperty(p)) sb.Append($"{p} {orig.GetFloat(p)}/{nossa.GetFloat(p)}; ");
  }
  return sb.ToString(); } }
