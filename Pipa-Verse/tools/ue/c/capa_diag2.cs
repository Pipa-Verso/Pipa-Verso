using UnityEngine; using System.Text; using System.Reflection; using PipaVerse;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var j = Object.FindFirstObjectByType<Jogo>();
  sb.Append("cenaLoja=" + typeof(Jogo).GetField("cenaLoja", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(j) + "; ");
  foreach (var c in Object.FindObjectsByType<Cloth>(FindObjectsSortMode.None)) { var s = c.GetComponent<SkinnedMeshRenderer>(); var v = c.vertices; float minY = 9, maxY = -9; foreach (var p in v) { var w = c.transform.TransformPoint(p); minY = Mathf.Min(minY, w.y); maxY = Mathf.Max(maxY, w.y); }
    sb.Append($"Cloth em {c.name} enabled={c.enabled} verts={v.Length} caps={c.capsuleColliders.Length} y={minY:F2}..{maxY:F2} v0={v[0]:F3} sleep={c.sleepThreshold} smrVisivel={s.isVisible} bones={s.bones.Length}; "); }
  foreach (var g in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)) if (g.name.StartsWith("Capa")) sb.Append("obj " + g.name + " ativo=" + g.activeInHierarchy + "; ");
  return sb.ToString(); } }
