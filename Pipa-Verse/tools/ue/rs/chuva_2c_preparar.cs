// 19/10/2026 (chuva 2c) — FORA DO PLAY: (1) gotas e respingos passam para o shader PipaVerse/GotaChuva (acende perto das luzes);
// (2) Loja_Pipas_Luz_2 de 1,3 para 1,0 e salva a ReeloCity (só se ela estava limpa e o valor era 1,3).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: em Play";
    var r = "";
    var sh = Shader.Find("PipaVerse/GotaChuva");
    if (sh == null) return "ABORTADO: shader PipaVerse/GotaChuva não compilou";
    foreach (var c in new[] { "Assets/PipaVerse/Resources/Clima/GotaChuva.mat", "Assets/PipaVerse/Resources/Clima/RespingoChuva.mat" }) {
      var m = AssetDatabase.LoadAssetAtPath<Material>(c); var tex = m.GetTexture("_BaseMap");
      m.shader = sh; m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Brilho", 0.55f); m.SetFloat("_Espalha", 1.2f);
      m.renderQueue = 3000; EditorUtility.SetDirty(m); r += $"{System.IO.Path.GetFileNameWithoutExtension(c)}={m.shader.name} tex={(tex != null)}; ";
    }
    AssetDatabase.SaveAssets();
    var cena = EditorSceneManager.GetActiveScene();
    if (cena.isDirty) return r + " | LUZ NÃO MEXIDA: a cena já estava suja (dono desconhecido)";
    Light alvo = null; int achadas = 0;
    foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (l.name == "Loja_Pipas_Luz_2") { alvo = l; achadas++; }
    if (alvo == null || achadas != 1) return r + $" | LUZ: achadas {achadas} Loja_Pipas_Luz_2 — não mexi";
    float antes = alvo.intensity;
    if (Mathf.Abs(antes - 1.3f) > 0.051f) return r + $" | LUZ: Loja_Pipas_Luz_2 está em {antes:0.###}, não 1,3 — não mexi";
    Undo.RecordObject(alvo, "Luz Pipas 1.0"); alvo.intensity = 1.0f;
    PrefabUtility.RecordPrefabInstancePropertyModifications(alvo);
    EditorSceneManager.MarkSceneDirty(cena);
    bool ok = EditorSceneManager.SaveScene(cena);
    return r + $" | LUZ Loja_Pipas_Luz_2 {antes:0.###} -> {alvo.intensity:0.###} (alcance {alvo.range:0.0}); cena salva={ok}";
  }
}
