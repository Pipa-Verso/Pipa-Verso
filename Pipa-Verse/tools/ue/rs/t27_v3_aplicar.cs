using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Linq;
// T27 v3 (21/10): liga no URP a sombra de luz adicional (só as 4 luzes de poste mais perto da câmera a usam — CicloDiaNoite) e
// atlas 4096 (cabem 16 fatias de 1024: as 4 dos postes + a luz de estúdio da loja sem reduzir a resolução).
// As 7 luzes dos interiores fora do mapa (casa e prólogo) estavam marcadas com sombra, mas a sombra nunca apareceu (o URP tinha
// a sombra adicional desligada). Para elas ficarem EXATAMENTE como estão hoje (e não custarem 6 fatias cada uma), passam para
// "sem sombra". Salva a cena e o asset.
public static class Script {
  public static string Run() {
    string s = "";
    var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
    var so = new SerializedObject(urp);
    s += "antes: sombra adicional=" + so.FindProperty("m_AdditionalLightShadowsSupported").boolValue + " atlas=" + so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue + "\n";
    so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
    so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;
    so.ApplyModifiedProperties(); EditorUtility.SetDirty(urp); AssetDatabase.SaveAssetIfDirty(urp);
    // todas as qualidades usam este asset?
    for (int q = 0; q < QualitySettings.names.Length; q++) { var rp = QualitySettings.GetRenderPipelineAssetAt(q); s += "qualidade " + QualitySettings.names[q] + " -> " + (rp != null ? rp.name : "(padrão " + GraphicsSettings.defaultRenderPipeline?.name + ")") + "\n"; }
    so.Update(); s += "depois: sombra adicional=" + urp.supportsAdditionalLightShadows + " atlas=" + urp.additionalLightsShadowmapResolution + "\n";
    int n = 0;
    foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (l.type == LightType.Directional || l.shadows == LightShadows.None) continue;
      var p = l.transform; string cam = ""; while (p != null) { cam = "/" + p.name + cam; p = p.parent; }
      if (!cam.StartsWith("/Interiores/")) { s += "NÃO mexi (fora de /Interiores): " + cam + "\n"; continue; }
      Undo.RecordObject(l, "t27"); l.shadows = LightShadows.None; EditorUtility.SetDirty(l); n++; s += "sem sombra: " + cam + "\n";
    }
    var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena);
    bool ok = EditorSceneManager.SaveScene(cena);
    s += "luzes de interior ajustadas=" + n + " cena salva=" + ok + "\n";
    return s;
  }
}
