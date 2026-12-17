// 17/10/2026 (lojas_rodas): volta a ReeloCity e os .bytes das aberturas ao backup de antes da integração (para refazer com o corte novo).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
    var sb = new StringBuilder(); var cena = EditorSceneManager.GetActiveScene(); string cam = cena.path;
    string bk = "D:/Pipa Verse/Pipa-Verse/Backups/cena_antes_lojas_rodas_1710/ReeloCity.unity";
    foreach (var ab in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
        var full = Path.GetFullPath(AssetDatabase.GetAssetPath(ab.Dados));
        if (File.Exists(full + ".bak_rodas")) { File.Copy(full + ".bak_rodas", full, true); File.Delete(full + ".bak_rodas"); sb.AppendLine("bytes restaurado: " + full); }
    }
    File.Copy(bk, Path.GetFullPath(cam), true);
    AssetDatabase.Refresh();
    EditorSceneManager.OpenScene(cam, OpenSceneMode.Single);
    sb.AppendLine("cena restaurada do backup e reaberta: " + cam);
    return sb.ToString();
} }
