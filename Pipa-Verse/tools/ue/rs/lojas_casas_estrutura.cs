// 17/10/2026 (lojas_casas): SÓ LÊ. Lista filhos de Bairro_Vila/Bairro_LajeNova/Bairro_Centro/CasasNovas/MalhaViaria
// com caixa dos Renderers, rotação e componentes especiais. Grava em tools/lojas_rodas/casas/estrutura.txt
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static string Comps(GameObject g) {
    var h = new HashSet<string>();
    foreach (var m in g.GetComponentsInChildren<MonoBehaviour>(true)) if (m) h.Add(m.GetType().Name);
    return string.Join(",", h.Take(12));
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var alvos = new[] { "Bairro_Vila", "Bairro_LajeNova", "Bairro_Centro", "CasasNovas", "MalhaViaria" };
    var sb = new StringBuilder(); var resumo = new StringBuilder();
    var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    foreach (var a in alvos) {
      foreach (var t in todos.Where(x => x.name == a)) {
        sb.AppendLine($"### {Caminho(t)} filhos={t.childCount} ativo={t.gameObject.activeInHierarchy} pos={t.position} rot={t.eulerAngles} esc={t.lossyScale}");
        resumo.Append($"{Caminho(t)}:{t.childCount}; ");
        foreach (Transform c in t) {
          var rs = c.GetComponentsInChildren<Renderer>(true); Bounds b = default; bool ok = false;
          foreach (var r in rs) { if (r is ParticleSystemRenderer) continue; if (!ok) { b = r.bounds; ok = true; } else b.Encapsulate(r.bounds); }
          string cx = ok ? $"{b.min.x:F2} {b.max.x:F2} {b.min.y:F2} {b.max.y:F2} {b.min.z:F2} {b.max.z:F2}" : "- - - - - -";
          sb.AppendLine($"{c.name}|{c.childCount}|{(c.gameObject.activeInHierarchy?1:0)}|{cx}|{c.position.x:F2} {c.position.y:F2} {c.position.z:F2}|{c.eulerAngles.y:F1}|{rs.Length}|{Comps(c.gameObject)}");
        }
      }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/lojas_rodas/casas/estrutura.txt", sb.ToString());
    return resumo.ToString();
  }
}
