// O12L (15/11): só lê. Árvores dos colisores órfãos e o poste do Ramal_RE_0419.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb = new StringBuilder();
    var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    foreach (var n in new[] { "Arvore_Rua_Centro_Praca_042", "Arvore_Rua_Centro_Praca_043", "Arvore_Rua_Centro_Parque_N_050", "Arvore_Rua_Centro_Praca_041" })
      foreach (var t in todos.Where(t => t.name.StartsWith(n)))
        sb.Append($"{Cam(t)} pos={t.position:F2} ativo={t.gameObject.activeInHierarchy} comps={string.Join(",", t.GetComponents<Component>().Select(c => c.GetType().Name))} filhos={t.childCount}\n");
    var alvo = new Vector3(307.1f, 0, 397.4f);
    foreach (var t in todos.Where(t => t.name.StartsWith("Poste_RE_")).OrderBy(t => Vector3.Distance(new Vector3(t.position.x, 0, t.position.z), alvo)).Take(3))
      sb.Append($"poste perto do ramal 0419: {Cam(t)} {t.position:F2} d={Vector3.Distance(new Vector3(t.position.x, 0, t.position.z), alvo):F2}\n");
    foreach (var t in todos.Where(t => t.name.StartsWith("Ramal_RE_0419") || t.name == "RE_Ramais" || t.name == "RE_Fiacao" || t.name == "RE_Postes"))
      sb.Append($"{Cam(t)} pos={t.position:F2} rot={t.eulerAngles:F0} esc={t.lossyScale:F2}\n");
    // árvores Arvore_Rua_* : quantas, quantas com renderer
    var ar = todos.Where(t => t.name.StartsWith("Arvore_Rua_")).ToList();
    sb.Append($"Arvore_Rua_*: {ar.Count}; com Renderer {ar.Count(t => t.GetComponentInChildren<Renderer>(true) != null)}; com Collider {ar.Count(t => t.GetComponentInChildren<Collider>(true) != null)}\n");
    return sb.ToString();
  }
  static string Cam(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
}
