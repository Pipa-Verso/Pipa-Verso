// 02/12/2026 item 04 — renomeia as calçadas boas do Parque para o prefixo "Calcadas" (Calcada_beirarua -> Calcadas_Parque_beirarua,
// Calcada_anel_rua -> Calcadas_Parque_anel_rua): o sistema que já existe, Mundo/CorrecaoCalcadas.cs (Prefixos: "Calcadas", ...), põe em
// runtime a saia de meio-fio na borda aberta (calçada -> grama). Fora do Play, trava "item 04". Também faz AssetDatabase.Refresh (malhas
// recortadas copiadas para Recortes). Salva a cena só se renomeou algo.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlayingOrWillChangePlaymode) return "EM PLAY — recusado";
    AssetDatabase.Refresh();
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity");
    if (!cena.IsValid() || !cena.isLoaded) return "cena não aberta";
    // a cena pode estar marcada como alterada só por liga/desliga de renderer das fotos (item04_foto*.cs); com a trava do Unity na mão,
    // nenhum aplicador de outro item está no meio: recarrega do DISCO (a verdade) em vez de salvar o que está na memória.
    if (cena.isDirty) { cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single); if (cena.isDirty) return "cena continua suja — recusado"; }
    Transform parque = null;
    foreach (var r in cena.GetRootGameObjects()) if (r.name == "ReeloCityBairros") parque = r.transform.Find("Bairro_Parque");
    if (!parque) return "Bairro_Parque não achado";
    string log = ""; int n = 0;
    foreach (var (de, para) in new[] { ("Calcada_beirarua", "Calcadas_Parque_beirarua"), ("Calcada_anel_rua", "Calcadas_Parque_anel_rua") }) {
      var t = parque.Find(de); if (!t) { log += $"{de}: não existe ({(parque.Find(para) ? "já renomeado" : "FALTA")})\n"; continue; }
      Undo.RecordObject(t.gameObject, "item04"); t.gameObject.name = para; n++; log += $"{de} -> {para}\n"; }
    if (n > 0) { EditorSceneManager.MarkSceneDirty(cena); log += "cena salva=" + EditorSceneManager.SaveScene(cena) + "\n"; }
    return log;
  }
}
