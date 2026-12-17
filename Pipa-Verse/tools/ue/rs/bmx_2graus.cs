using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    var raiz = GameObject.Find("Bicicletas"); if (raiz == null) return "sem Bicicletas";
    var sb = new System.Text.StringBuilder();
    foreach (var b in raiz.GetComponentsInChildren<PipaVerse.Bicicleta>(true))
    {
        float yaw = b.transform.eulerAngles.y;
        b.transform.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, PipaVerse.Bicicleta.INCLINACAO_PARADA);
        sb.Append($"{b.name} yaw={yaw:F1} ");
    }
    var cena = raiz.scene; EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    return sb.ToString() + "salvo";
} }
