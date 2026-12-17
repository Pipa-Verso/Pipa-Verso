using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class Script { public static string Run() {
  var s = "play=" + EditorApplication.isPlaying + "\n";
  var a = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  s += "asset=" + AssetDatabase.GetAssetPath(a) + " q=" + QualitySettings.GetQualityLevel() + "\n";
  s += "addLights=" + a.additionalLightsRenderingMode + " perObj=" + a.maxAdditionalLightsCount + " addShadows=" + a.supportsAdditionalLightShadows + " hdr=" + a.supportsHDR + "\n";
  var so = new SerializedObject(a);
  foreach (var n in new[]{"m_RendererDataList","m_DefaultRendererIndex"}) { var p = so.FindProperty(n); s += n + "=" + (p==null?"null":(p.isArray? p.GetArrayElementAtIndex(0).objectReferenceValue+"":p.intValue+"")) + "\n"; }
  var rd = so.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue as UniversalRendererData;
  if (rd != null) s += "renderer=" + AssetDatabase.GetAssetPath(rd) + " path=" + rd.renderingMode + "\n";
  for (int i = 0; i < QualitySettings.count; i++) { var r = QualitySettings.GetRenderPipelineAssetAt(i); s += "Q" + i + " " + QualitySettings.names[i] + " " + (r? AssetDatabase.GetAssetPath(r):"-") + "\n"; }
  // postes na cena
  int nP = 0, nLed = 0, nLuz = 0; var exemplos = "";
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    var n = t.name; if (t.GetComponent<Light>() && t.GetComponent<Light>().type != LightType.Directional) nLuz++;
    if (!n.StartsWith("Poste") && !n.StartsWith("Praca_redonda_poste")) continue;
    if (t.parent != null && t.parent.name.StartsWith("Poste")) continue;
    nP++; foreach (Transform f in t) if (f.name == "LuzLED") nLed++;
    if (nP <= 6) exemplos += "  " + n + " pai=" + (t.parent? t.parent.name:"") + " pos=" + t.position + "\n";
  }
  s += "postes=" + nP + " LuzLED=" + nLed + " luzesNaoDirecionais=" + nLuz + "\n" + exemplos;
  return s;
}}
