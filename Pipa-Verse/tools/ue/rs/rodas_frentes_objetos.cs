// 17/10/2026 (lojas_rodas): só lê — objetos (renderers) na frente de cada loja (calçada até 3,5 m e da fachada até 6 m de altura)
using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var raiz = GameObject.Find("Lojas_Rodas");
  var todos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
  foreach (Transform pf in raiz.transform) {
    if (!pf.name.StartsWith("PF_loja")) continue;
    var caixa = new Bounds(new Vector3(0f, 3f, 1.9f), new Vector3(11f, 6.4f, 4.2f));
    var achados = todos.Where(r => !r.transform.IsChildOf(pf) && caixa.Contains(pf.InverseTransformPoint(r.bounds.center)) && r.bounds.size.magnitude < 12f)
      .Select(r => { var p = pf.InverseTransformPoint(r.bounds.center); return $"{r.name} [{r.transform.parent?.name}] local({p.x:F1},{p.y:F1},{p.z:F1})"; }).Distinct().Take(25);
    sb.AppendLine(pf.name + ":\n   " + string.Join("\n   ", achados));
  }
  return sb.ToString();
} }
