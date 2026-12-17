using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não mexo";
    var cena = EditorSceneManager.GetActiveScene();
    var sb = new System.Text.StringBuilder($"cena={cena.name} suja_antes={cena.isDirty}\n");
    // ---- prefab: só o modelo da bike do pacote + colisor (sem a física do pacote, que depende do Input antigo)
    var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimpleBikeControl/Models/BikeTest.fbx");
    var pasta = "Assets/PipaVerse/Objetos/Bicicleta";
    if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder("Assets/PipaVerse/Objetos", "Bicicleta");
    var tmp = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
    tmp.name = "Bicicleta";
    var b = new Bounds(tmp.transform.position, Vector3.zero);
    foreach (var r in tmp.GetComponentsInChildren<Renderer>()) { b.Encapsulate(r.bounds); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
    var bc = tmp.AddComponent<BoxCollider>(); bc.center = b.center - tmp.transform.position; bc.size = b.size;
    var caminho = pasta + "/Bicicleta.prefab";
    var pf = PrefabUtility.SaveAsPrefabAsset(tmp, caminho);
    Object.DestroyImmediate(tmp);
    sb.AppendLine($"prefab {caminho} tamanho {b.size:F2}");
    var filhos = new System.Collections.Generic.List<string>(); foreach (Transform t in pf.transform) filhos.Add(t.name);
    sb.AppendLine("peças: " + string.Join(", ", filhos));
    // ---- cinco bikes paradas, no descanso (8° de lado em volta da linha das rodas no chão)
    var raiz = GameObject.Find("Bicicletas") ?? new GameObject("Bicicletas");
    for (int i = raiz.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(raiz.transform.GetChild(i).gameObject);
    var lugares = new (string, Vector3, float)[] { ("inicio", new Vector3(-28.00f, 6.02f, -20.00f), 20f), ("oficina", new Vector3(9.00f, 0.08f, 56.50f), 95f),
        ("campinho", new Vector3(-35.59f, 3.00f, 9.41f), 210f), ("beco", new Vector3(-14.50f, 3.00f, 34.00f), 300f), ("mirante", new Vector3(2.00f, 13.02f, -88.00f), 140f) };
    foreach (var (nome, p, yaw) in lugares)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, raiz.transform);
        go.name = "Bicicleta_" + nome;
        go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, 8f));
        sb.AppendLine($"{go.name} {p:F2} yaw {yaw}");
    }
    EditorSceneManager.MarkSceneDirty(cena);
    EditorSceneManager.SaveScene(cena);
    return sb.ToString();
} }
