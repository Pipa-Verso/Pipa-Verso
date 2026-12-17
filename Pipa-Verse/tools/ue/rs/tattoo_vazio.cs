using UnityEngine; using UnityEngine.Rendering; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var sb = new StringBuilder(); int vistos = 0;
  foreach (var av in Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).Where(a => a.Pronto && a.Raiz != null).Take(12)) {
    RenderTexture rt = null;
    foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && m.HasProperty("_Tattoos") && m.GetTexture("_Tattoos") is RenderTexture x) rt = x;
    if (rt == null) { sb.Append(av.name + ": sem RT; "); continue; }
    long soma = 0; int maxA = 0;
    for (int s = 0; s < rt.volumeDepth; s++) {
      var req = AsyncGPUReadback.Request(rt, 0, 0, rt.width, 0, rt.height, s, 1); req.WaitForCompletion();
      if (req.hasError) { sb.Append("erro; "); break; }
      var d = req.GetData<byte>(); for (int i = 3; i < d.Length; i += 64) { soma += d[i]; if (d[i] > maxA) maxA = d[i]; }
    }
    vistos++; sb.Append($"{av.name}: alfa máx {maxA}, soma {soma}; ");
  }
  return $"{vistos} lidos | " + sb.ToString(); } }
