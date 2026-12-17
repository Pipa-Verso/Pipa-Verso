using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play";
    var caminho = "Assets/PipaVerse/Objetos/Bicicleta/Bicicleta.prefab";
    var raiz = PrefabUtility.LoadPrefabContents(caminho);
    string r = "";
    var sel = raiz.transform.Find("Saddle");
    if (sel != null && !raiz.name.Contains("x")) { }
    // selim 6 cm mais alto (como no Blender: pedalar_APROVADA, SOBE_SELIM)
    if (sel != null && Mathf.Abs(sel.localPosition.y - 0.570f) < 0.005f) { sel.localPosition += Vector3.up * 0.06f; r += $"selim y={sel.localPosition.y:F3} "; }
    else r += $"selim já em y={(sel ? sel.localPosition.y : -1):F3} ";
    if (raiz.GetComponent<PipaVerse.Bicicleta>() == null) { raiz.AddComponent<PipaVerse.Bicicleta>(); r += "+Bicicleta "; }
    var pais = ""; foreach (var n in new[] { "Pendal_Left", "Pendal_R" }) foreach (var t in raiz.GetComponentsInChildren<Transform>()) if (t.name == n) pais += $"{n}<-{t.parent.name} ";
    PrefabUtility.SaveAsPrefabAsset(raiz, caminho); PrefabUtility.UnloadPrefabContents(raiz);
    EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    return r + pais;
} }
