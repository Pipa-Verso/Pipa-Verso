using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Linq; using System.Reflection; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder("features no projeto (todas as classes): ");
  var tipos = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).Where(t => typeof(ScriptableRendererFeature).IsAssignableFrom(t) && !t.IsAbstract);
  sb.Append(string.Join(", ", tipos.Select(t => t.Assembly.GetName().Name + ":" + t.Name)));
  var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
  var lista = (ScriptableRendererData[])typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(urp);
  foreach (var d in lista) if (d != null) sb.Append($" || {d.name}: " + string.Join(", ", d.rendererFeatures.Select(f => f == null ? "(nulo)" : f.GetType().Name + (f.isActive ? "" : "[off]"))));
  sb.Append($" || qualidade: {QualitySettings.names[QualitySettings.GetQualityLevel()]} pipeline da qualidade {(QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "padrão")}");
  return sb.ToString(); } }
