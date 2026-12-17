using UnityEngine; using Unity.AI.Navigation;
// NavMesh próprio da Praça do Vento (o da cena cobre só Vila/lago): volume em volta do bairro, mesmas camadas; assa e salva a cena.
public static class Script { public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "em Play: não mexer";
    var velho = GameObject.Find("Navegacao"); var sv = velho.GetComponent<NavMeshSurface>();
    var go = GameObject.Find("Navegacao_PracaVento") ?? new GameObject("Navegacao_PracaVento");
    var s = go.GetComponent<NavMeshSurface>() ?? go.AddComponent<NavMeshSurface>();
    s.agentTypeID = sv.agentTypeID; s.layerMask = sv.layerMask; s.useGeometry = sv.useGeometry; s.defaultArea = sv.defaultArea;
    s.collectObjects = CollectObjects.Volume; go.transform.position = Vector3.zero;
    s.center = new Vector3(736f, 20f, 151f); s.size = new Vector3(390f, 70f, 270f);
    var t0 = System.Diagnostics.Stopwatch.StartNew();
    s.BuildNavMesh();
    // o asset do NavMesh precisa existir em disco para a cena guardar a referência
    var caminho = "Assets/PipaVerse/Cenas/ReeloCity/NavMesh_PracaVento.asset";
    System.IO.Directory.CreateDirectory("Assets/PipaVerse/Cenas/ReeloCity");
    UnityEditor.AssetDatabase.DeleteAsset(caminho);
    UnityEditor.AssetDatabase.CreateAsset(s.navMeshData, caminho);
    UnityEditor.EditorUtility.SetDirty(s);
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(go.scene);
    var tri = UnityEngine.AI.NavMesh.CalculateTriangulation();
    int n = 0; foreach (var v in tri.vertices) if (v.x > 500f) n++;
    return $"assado em {t0.Elapsed.TotalSeconds:F0} s; vértices na praça: {n}; asset {caminho}";
} }
