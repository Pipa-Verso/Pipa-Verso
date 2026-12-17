using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var hairs = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Where(r => r.sharedMaterials.Any(m => m != null && m.shader.name.Contains("MegaHair"))).ToList();
  var shs = hairs.SelectMany(r => r.sharedMaterials).Where(m => m != null && m.shader.name.Contains("MegaHair")).Select(m => m.shader).Distinct().ToList();
  var prof = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Count(r => r.name == "CabeloProfundidade" && r.enabled);
  ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/tela_eduardo.png");
  return $"cabelos {hairs.Count}, shaders {string.Join(",", shs.Select(s => s.name + "#" + s.GetInstanceID()))}, cópias profundidade ativas {prof}, CabeloAposPose {(Object.FindFirstObjectByType<PipaVerse.CabeloAposPose>() != null)}"; } }
