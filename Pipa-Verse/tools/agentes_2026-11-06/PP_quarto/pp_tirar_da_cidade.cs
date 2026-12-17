// PP (06/11/2026): tira da ReeloCity as duas salas do Prólogo (agora na cena Quarto). A casa do jogador (Interior_casa, com o
// guarda-roupa da casa) e as lojas ficam. Não salva se a cena já estava com mudança de outro agente (isDirty antes).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "editor em Play/compilando";
    var cidade = SceneManager.GetSceneByName("ReeloCity");
    if (!cidade.IsValid() || !cidade.isLoaded) return "ReeloCity não está aberta";
    if (cidade.isDirty) return "ReeloCity já tem mudança não salva de outra pessoa: não mexi";
    if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/PipaVerse/Cenas/Quarto.unity") == null) return "Quarto.unity não existe: não mexi";
    GameObject it = null; foreach (var r in cidade.GetRootGameObjects()) if (r.name == "Interiores") it = r;
    if (it == null) return "sem Interiores";
    string feito = "";
    foreach (var id in new[] { "Interior_prologo_adulto", "Interior_prologo_crianca" }) {
      var s = it.transform.Find(id); if (s == null) { feito += id + " já não estava; "; continue; }
      Object.DestroyImmediate(s.gameObject); feito += id + " tirado; "; }
    var casa = it.transform.Find("Interior_casa");
    EditorSceneManager.MarkSceneDirty(cidade);
    bool ok = EditorSceneManager.SaveScene(cidade);
    string resto = ""; foreach (Transform t in it.transform) resto += t.name + ",";
    return $"{feito}salva={ok}; Interior_casa {(casa != null ? "fica" : "NÃO ACHADA")}; Interiores agora: {resto}";
  }
}
