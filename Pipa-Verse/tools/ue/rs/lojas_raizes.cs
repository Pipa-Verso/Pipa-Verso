// 17/10/2026 (lojas_rodas): só lê — raízes da cena e filhos diretos dos bairros (para escolher as casas das 6 lojas)
using UnityEngine; using System.Text; using System.Linq;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder($"play={UnityEditor.EditorApplication.isPlaying}\n");
    var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); sb.Append(sc.name + "\n");
    foreach (var r in sc.GetRootGameObjects()) {
      sb.Append($"{r.name} ativo={r.activeSelf} filhos={r.transform.childCount}\n");
      if (r.transform.childCount < 40) foreach (Transform c in r.transform) sb.Append($"   {c.name} ({c.childCount}) {c.gameObject.activeSelf}\n");
    }
    return sb.ToString();
  }
}
