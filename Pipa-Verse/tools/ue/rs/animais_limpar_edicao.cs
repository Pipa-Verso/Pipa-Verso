using UnityEngine; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "em play, nada feito";
    var cena = EditorSceneManager.GetActiveScene(); bool sujaAntes = cena.isDirty; int n = 0;
    foreach (var nome in new[]{"AnimaisCidade_boot","AnimaisCidade"}) { var g = GameObject.Find(nome); while (g) { Object.DestroyImmediate(g); n++; g = GameObject.Find(nome); } }
    return $"removidos={n} cena={cena.path} sujaAntes={sujaAntes} sujaAgora={cena.isDirty}";
} }
