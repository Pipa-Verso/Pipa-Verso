// O12G — abre a ReeloCity.unity no editor (fora do Play). Não grava a cena que estava aberta; se ela tiver mudança, não abre.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var atual = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (atual.isDirty && atual.path != "Assets/PipaVerse/Cenas/ReeloCity.unity") return "ERRO: cena aberta com mudança não salva: " + atual.path;
    var t = System.Diagnostics.Stopwatch.StartNew();
    var s = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
    return $"aberta {s.path} raízes {s.rootCount} em {t.Elapsed.TotalSeconds:F0}s; memória {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB";
  }
}
