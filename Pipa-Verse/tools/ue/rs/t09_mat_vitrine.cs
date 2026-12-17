// t09: em Play, estado do material do cachorro_animado da vitrine (texturas carregadas? tamanho/formato)
using UnityEngine; public static class Script { public static string Run() {
  var g = GameObject.Find("T09_Vitrine/cachorro_animado"); if (g == null) return "sem vitrine";
  var s = ""; foreach (var r in g.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) { s += $"{m.name} {m.shader.name}\n";
    foreach (var n in m.GetTexturePropertyNames()) { var t = m.GetTexture(n) as Texture2D; if (t != null) s += $"  {n}={t.name} {t.width}x{t.height} {t.format} mips={t.mipmapCount} id={t.GetInstanceID()} gpu={t.GetNativeTexturePtr()}\n"; } }
  return s; } }
