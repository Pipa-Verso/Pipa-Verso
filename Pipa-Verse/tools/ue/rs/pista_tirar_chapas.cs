// 19/10/2026 (Eduardo: "porque tem isso na frente da rampa? os skatistas vão cair"): APAGA a chapa de aço xadrez que o gerador
// da pista punha no chão na frente de cada transição (QP_*_Chapa, 6 mm) em todas as pistas (PF_pista_*). Fora do Play.
// GRAVAR = false só lista; true apaga e salva a cena (combinar com as outras sessões antes de salvar).
using UnityEngine; using UnityEditor; using System.Text; using System.Collections.Generic;
public static class Script {
  const bool GRAVAR = false;
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não";
    var sb = new StringBuilder(); var alvo = new List<GameObject>();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!t.name.EndsWith("_Chapa") && !t.name.Contains("_Chapa.")) continue;
      var p = t; bool pista = false; while (p != null) { if (p.name.StartsWith("PF_pista_")) { pista = true; break; } p = p.parent; }
      if (!pista) continue;
      var r = t.GetComponent<Renderer>(); var mf = t.GetComponent<MeshFilter>();
      sb.AppendLine($"{Caminho(t)} | renderer {(r != null)} malha {(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-")} | colisor {(t.GetComponent<Collider>() != null)} | filhos {t.childCount} | tam {(r != null ? r.bounds.size.ToString("F3") : "-")}");
      alvo.Add(t.gameObject);
    }
    if (!GRAVAR) return $"{alvo.Count} chapas (só lista)\n" + sb;
    foreach (var g in alvo) Object.DestroyImmediate(g);
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
    return $"{alvo.Count} chapas apagadas e cena salva\n" + sb;
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
}
