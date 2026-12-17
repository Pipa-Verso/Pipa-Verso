using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    var sb = new System.Text.StringBuilder();
    string P = "Assets/PipaVerse/Objetos/BMX/";
    AssetDatabase.Refresh();
    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(P + "bike.png");
    var js = JObject.Parse(System.IO.File.ReadAllText(P + "materiais_bmx.json"));
    var baseM = Resources.Load<Material>("MatBase/LitOpaco");
    var mats = new Dictionary<string, Material>();
    foreach (var kv in js)
    {
        var o = (JObject)kv.Value; var c = o["cor"].ToObject<float[]>();
        var m = new Material(baseM) { name = "BMX_" + kv.Key.Replace(".001", "").Replace(" ", "_") };
        m.SetColor("_BaseColor", new Color(c[0], c[1], c[2], 1f));
        if ((bool)o["textura"] && tex) { m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); }
        m.SetFloat("_Metallic", (float)o["metal"]); m.SetFloat("_Smoothness", 1f - (float)o["aspereza"]);
        var caminho = P + m.name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
        AssetDatabase.CreateAsset(m, caminho); mats[kv.Key.Replace(".001", "")] = m;
    }
    var prefabs = new Dictionary<string, GameObject>();
    foreach (var cor in new[] { "Azul", "Vermelha", "Lilas", "Preta" })
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(P + "BMX_" + cor + ".fbx");
        var go = (GameObject)Object.Instantiate(fbx); go.name = "BMX_" + cor;
        // a raiz do FBX é o Empty BMX_<cor>: usa ela se vier como filho único
        Transform raiz = go.transform;
        if (raiz.childCount == 1 && raiz.GetChild(0).name.StartsWith("BMX_")) { var r = raiz.GetChild(0); r.SetParent(null, true); Object.DestroyImmediate(go); go = r.gameObject; go.name = "BMX_" + cor; raiz = go.transform; }
        raiz.position = Vector3.zero; raiz.rotation = Quaternion.identity;
        var b = new Bounds(raiz.position, Vector3.zero); bool tem = false;
        foreach (var rd in go.GetComponentsInChildren<Renderer>())
        {
            var ms = rd.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) { var n = ms[i] ? ms[i].name.Replace(".001", "").Replace(" (Instance)", "") : ""; if (mats.TryGetValue(n, out var mm)) ms[i] = mm; }
            rd.sharedMaterials = ms; rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (tem) b.Encapsulate(rd.bounds); else { b = rd.bounds; tem = true; }
        }
        var bc = go.AddComponent<BoxCollider>(); bc.center = b.center - raiz.position; bc.size = b.size;
        go.AddComponent<PipaVerse.Bicicleta>();
        var fw = raiz.Find("Front Wheel"); var pe = raiz.Find("Pedal"); var cs = raiz.Find("Crankset.008") ?? raiz.Find("Crankset");
        sb.AppendLine($"{cor}: filhos {raiz.childCount} tamanho {b.size:F2} rodaF local {(fw ? fw.localPosition.ToString("F3") : "-")} pedal {(pe ? pe.GetComponent<Renderer>().bounds.center.ToString("F3") : "-")} escala raiz {raiz.localScale:F3}");
        var cam = P + "BMX_" + cor + ".prefab";
        prefabs[cor] = PrefabUtility.SaveAsPrefabAsset(go, cam); Object.DestroyImmediate(go);
    }
    // cena: tira as bikes antigas e põe as 4 BMX, uma em cada lugar (chão por raio)
    var cena = EditorSceneManager.GetActiveScene();
    System.IO.Directory.CreateDirectory("../Backups/cena_antes_bmx_0610"); System.IO.File.Copy(cena.path, "../Backups/cena_antes_bmx_0610/ReeloCity.unity", true);
    var velha = GameObject.Find("Bicicletas"); int tiradas = 0;
    if (velha) { tiradas = velha.transform.childCount; Object.DestroyImmediate(velha); }
    var raizC = new GameObject("Bicicletas");
    var lugares = new (string, string, Vector3, float)[] { ("Azul", "inicio", new Vector3(-28f, 6.02f, -20f), 20f), ("Vermelha", "oficina", new Vector3(9f, 0.08f, 56.5f), 95f),
        ("Lilas", "campinho", new Vector3(-35.59f, 3f, 9.41f), 210f), ("Preta", "mirante", new Vector3(2f, 13.02f, -88f), 140f) };
    foreach (var (cor, nome, p, yaw) in lugares)
    {
        var pos = p;
        if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 10f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[cor], raizC.transform); g.name = "BMX_" + cor + "_" + nome;
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, 4f));
        sb.AppendLine($"{g.name} em {pos:F2} (chão {(hit.collider ? hit.collider.name : "sem raio")})");
    }
    EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    sb.AppendLine($"bikes antigas tiradas: {tiradas}");
    return sb.ToString();
} }
