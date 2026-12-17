// 18/10/2026 (Eduardo: ponto branco na amarela de plástico "não pode"): afasta a Loja_Pipas_Luz_2 0,7 m do painel de pipas
// (painel em x = 29,72; a luz vai de x = 28,40 para 27,70, mesma altura e z) e volta a intensidade para 1,3 (a loja não escurece).
// Só esta Light: nada de ReflectionProbes/RenderSettings (a chuva mexe neles). Fora do Play; recusa cena suja; salva e confere !u!115.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script {
  const float AFASTAR = 0.7f, INTENSIDADE = 1.3f;
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não mexo";
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (cena.isDirty) return "RECUSADO: a cena já estava suja";
    var l = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.name == "Loja_Pipas_Luz_2" && x.transform.parent && x.transform.parent.parent && x.transform.parent.parent.name == "PF_Shop_ReeloPipas");
    if (!l) return "sem Loja_Pipas_Luz_2";
    var antes = l.transform.position; float ia = l.intensity;
    if (antes.x < 28.0f) return $"já afastada: pos={antes.ToString("F2")} int={ia:F2}";
    Undo.RecordObject(l.transform, "afastar luz"); Undo.RecordObject(l, "afastar luz");
    l.transform.position = antes + new Vector3(-AFASTAR, 0f, 0f); l.intensity = INTENSIDADE;
    EditorUtility.SetDirty(l); EditorUtility.SetDirty(l.transform);
    EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    int n = 0; foreach (var s in System.IO.File.ReadLines(cena.path)) if (s.StartsWith("--- !u!115 ")) n++;
    return $"Loja_Pipas_Luz_2: pos {antes.ToString("F2")} -> {l.transform.position.ToString("F2")}, int {ia:F2} -> {l.intensity:F2}; cena salva; !u!115 = {n}"; } }
