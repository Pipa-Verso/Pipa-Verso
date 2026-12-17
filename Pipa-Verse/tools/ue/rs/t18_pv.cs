// T18: SÓ PARA O TESTE no Play — troca a profundidade do URP para 24 bits (como a tela sem textura intermediária) e volta.
// volta = "ver" | "24" | "volta"
using UnityEngine; using UnityEditor; using UnityEngine.Rendering.Universal;
public static class Script { public static string Run() {
  var a = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  var rd = new SerializedObject(a).FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue;
  var so = new SerializedObject(rd); var p = so.FindProperty("m_DepthAttachmentFormat");
  string arg = "volta";
  if (arg == "24") { int i = System.Array.FindIndex(p.enumNames, n => n.Contains("24")); p.enumValueIndex = i; so.ApplyModifiedPropertiesWithoutUndo(); }
  if (arg == "volta") { p.enumValueIndex = 0; so.ApplyModifiedPropertiesWithoutUndo(); }
  return "opções=" + string.Join(",", p.enumNames) + " agora=" + p.enumNames[p.enumValueIndex] + " dirty=" + EditorUtility.IsDirty(rd);
}}
