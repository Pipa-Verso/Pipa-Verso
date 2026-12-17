using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  var lista = (ScriptableRendererData[])typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(rp);
  var s = "renderers: " + string.Join(" | ", lista.Where(r => r).Select(r => r.name + ": " + string.Join(",", r.rendererFeatures.Select(f => f.name + (f.isActive ? "" : "(off)")))));
  foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None)) s += $" | volume {v.name} global={v.isGlobal}: " + string.Join(",", v.sharedProfile.components.Select(c => c.GetType().Name + (c.active ? "" : "(off)")));
  return s;
} }
