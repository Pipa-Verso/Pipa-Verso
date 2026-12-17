// #7: shaders e propriedades (texturas/cores) usados nos avatares Genies dos moradores.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var sb = new StringBuilder(); var vistos = new Dictionary<string, int>();
  foreach (var a in Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).Where(a => a.Raiz))
    foreach (var s in a.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var m in s.sharedMaterials.Where(x => x)) {
      var k = m.shader.name; vistos[k] = vistos.TryGetValue(k, out var c) ? c + 1 : 1; if (c > 0) continue;
      var sh = m.shader; var props = Enumerable.Range(0, sh.GetPropertyCount()).Select(i => sh.GetPropertyName(i) + ":" + sh.GetPropertyType(i).ToString()[0]);
      sb.Append($"[{k}] ex {m.name}: {string.Join(" ", props)} || "); }
  return string.Join(", ", vistos.Select(kv => kv.Key + "x" + kv.Value)) + " ## " + sb; } }
