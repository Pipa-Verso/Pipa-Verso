// T18: formato de profundidade usado pelo URP (só leitura)
using UnityEngine; using UnityEditor; using UnityEngine.Rendering.Universal; using System.Linq;
public static class Script { public static string Run() {
  var a = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  var so = new SerializedObject(a); var rd = so.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue;
  var s = "reversedZ=" + SystemInfo.usesReversedZBuffer + " api=" + SystemInfo.graphicsDeviceType + " asset=" + a.name + " renderer=" + rd.name;
  var sr = new SerializedObject(rd); var it = sr.GetIterator(); bool e = true;
  while (it.NextVisible(e)) { e = false; if (it.name.ToLower().Contains("depth") || it.name.ToLower().Contains("rendering")) s += " | " + it.name + "=" + (it.propertyType == SerializedPropertyType.Enum ? it.enumNames[it.enumValueIndex] : it.propertyType == SerializedPropertyType.Integer ? it.intValue.ToString() : it.propertyType.ToString()); }
  return s;
}}
