using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var lp = LightmapSettings.lightProbes;
  var arv = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.sharedMaterial && r.sharedMaterial.name.Contains("Folhas")).Take(1).FirstOrDefault();
  return $"sondas de luz: {(lp == null ? 0 : lp.count)} | lightmaps {LightmapSettings.lightmaps.Length} | árvore {arv?.name} probeUsage {arv?.lightProbeUsage} lightmapIndex {arv?.lightmapIndex} static {arv?.gameObject.isStatic} | refl probes {Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).Length}"; } }
