using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SimpleBikeControl/Texture/Bike.png");
    var baseM = Resources.Load<Material>("MatBase/LitOpaco");
    var m = new Material(baseM) { name = "Bicicleta" };
    m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.35f);
    var caminhoM = "Assets/PipaVerse/Objetos/Bicicleta/Bicicleta.mat";
    AssetDatabase.CreateAsset(m, caminhoM);
    var caminho = "Assets/PipaVerse/Objetos/Bicicleta/Bicicleta.prefab";
    var raiz = PrefabUtility.LoadPrefabContents(caminho);
    int n = 0;
    foreach (var r in raiz.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = m; r.sharedMaterials = ms; n++; }
    PrefabUtility.SaveAsPrefabAsset(raiz, caminho); PrefabUtility.UnloadPrefabContents(raiz);
    EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    return $"material URP ({baseM.shader.name}) em {n} peças";
} }
