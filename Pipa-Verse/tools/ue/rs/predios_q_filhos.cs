// [19/10/2026] Só leitura: nomes dos filhos dos Predio_Q* com muitas peças ou desligados (loja/missão dentro?).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  public static string Run() {
    var sb = new System.Text.StringBuilder();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!t.name.StartsWith("Predio_Q") || !t.parent || t.parent.name != "Bairro_Centro") continue;
      if (t.childCount < 20 && t.gameObject.activeSelf && t.name != "Predio_Q21_115") continue;
      sb.Append($"\n{t.name} ativo={t.gameObject.activeSelf}: " + string.Join(", ", t.Cast<Transform>().Select(c => c.name + (c.gameObject.activeSelf ? "" : "(off)") + (c.childCount > 0 ? $"[{c.childCount}]" : ""))));
    }
    return sb.ToString();
  }
}
