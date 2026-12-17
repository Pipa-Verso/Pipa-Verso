using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var av = g.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var s = "";
  foreach (var r in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s += $"{r.name} v={r.sharedMesh?.vertexCount} ossos={r.bones.Length} mao={r.bones.Count(b => b != null && b.name.Contains("Hand"))} ex={string.Join(",", r.bones.Where(b => b != null && b.name.Contains("Hand")).Take(4).Select(b => b.name))} | ";
  return s; } }
