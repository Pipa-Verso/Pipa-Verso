using UnityEngine;
public static class Script { public static string Run() {
    Application.runInBackground = true;
    var sb = new System.Text.StringBuilder($"t={Time.time:F1} timeScale={Time.timeScale} cena={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} | ");
    foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) sb.Append(r.name + (r.activeSelf ? "" : "(off)") + ", ");
    return sb.ToString();
} }
