using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
  if (av == null) return "sem avatar";
  var s = ""; foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && m.shader.name.Contains("Hair")) { var t = m.GetTexture("_AlbedoTransparency"); s += $"{m.name}: {t?.name} {t?.width}x{t?.height}; "; }
  return $"pronto={av.Pronto} | {s}"; } }
