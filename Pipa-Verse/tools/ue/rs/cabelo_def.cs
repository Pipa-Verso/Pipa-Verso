using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var sb = new StringBuilder();
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.name == "Jogo" || (a.Raiz != null && a.Raiz.root.name == "Jogador"));
  if (av?.Raiz != null) foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && m.shader != null && m.shader.name.Contains("Hair")) sb.Append($"[{r.name} / {m.name} / {m.shader.name}] ");
  foreach (var k in new[] { "pipaverse.demo", "pipaverse.avatar", "avatar" }) if (PlayerPrefs.HasKey(k)) { var v = PlayerPrefs.GetString(k); int i = v.IndexOf("air", System.StringComparison.OrdinalIgnoreCase); sb.Append($" | PlayerPrefs {k}: {(i >= 0 ? v.Substring(Mathf.Max(0, i - 80), Mathf.Min(260, v.Length - Mathf.Max(0, i - 80))) : v.Substring(0, Mathf.Min(200, v.Length)))}"); }
  return sb.ToString(); } }
