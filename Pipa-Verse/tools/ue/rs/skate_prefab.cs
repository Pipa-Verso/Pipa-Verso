// 14/10/2026: monta os prefabs do skate (Objetos/Skate/Skate_XX.prefab) a partir do pacote "Skateboard Animated" (SR Studios):
// modelo em 2,2× (shape 0,81 m, rodas 44 mm, entre-eixos 0,44 m), sem Animator/WheelCollider, materiais URP (MatBase/LitOpaco com a
// textura do pacote), BoxCollider pelo tamanho real e o componente Skateboard. Depois coloca 3 skates parados na cena, ao lado das
// BMX (2,5 m à direita de cada uma), em chão plano e livre. Fora do Play.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Collections.Generic;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não mexo";
    var sb = new System.Text.StringBuilder();
    const float ESCALA = 2.2f;
    var pasta = "Assets/PipaVerse/Objetos/Skate";
    if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder("Assets/PipaVerse/Objetos", "Skate");
    var baseM = Resources.Load<Material>("MatBase/LitOpaco");
    if (baseM == null) return "sem MatBase/LitOpaco";
    var mats = new Dictionary<string, Material>();
    Material Converter(Material m)
    {
        if (m == null) return null;
        if (mats.TryGetValue(m.name, out var c)) return c;
        var caminhoM = $"{pasta}/Skate_{m.name.Replace(" ", "_")}.mat";
        var ex = AssetDatabase.LoadAssetAtPath<Material>(caminhoM);
        if (ex == null)
        {
            ex = new Material(baseM) { name = "Skate_" + m.name };
            var tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            ex.SetTexture("_BaseMap", tex); ex.SetColor("_BaseColor", m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
            ex.SetFloat("_Smoothness", 0.4f);
            AssetDatabase.CreateAsset(ex, caminhoM);
        }
        mats[m.name] = ex; return ex;
    }
    var prefabs = new List<GameObject>();
    foreach (var k in new[] { "01", "03", "07" })
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/SkateBoard/Prefabs/SkateBoard_{k}.prefab");
        if (src == null) { sb.AppendLine($"SkateBoard_{k} não achado"); continue; }
        var tmp = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(tmp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        tmp.name = "Skate_" + k; tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var a in tmp.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
        foreach (var w in tmp.GetComponentsInChildren<WheelCollider>(true)) Object.DestroyImmediate(w);
        foreach (var col in tmp.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
        int nm = 0;
        foreach (var r in tmp.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { ms[i] = Converter(ms[i]); nm++; }
            r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        // escala no filho (modelo): a raiz fica em escala 1 (o Skateboard mede tudo no espaço da raiz = metros)
        if (tmp.transform.childCount > 0) tmp.transform.GetChild(0).localScale = Vector3.one * ESCALA;
        var b = new Bounds(Vector3.zero, Vector3.zero); bool first = true;
        foreach (var r in tmp.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        var bc = tmp.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size;
        tmp.AddComponent<PipaVerse.Skateboard>();
        var pf = PrefabUtility.SaveAsPrefabAsset(tmp, $"{pasta}/Skate_{k}.prefab");
        Object.DestroyImmediate(tmp);
        prefabs.Add(pf);
        sb.AppendLine($"prefab Skate_{k}: tamanho {b.size:F3} centro {b.center:F3} ({nm} materiais)");
    }
    if (prefabs.Count == 0) return sb.ToString();
    // ---- na cena: 3 skates parados, 2,5 m à direita de BMX diferentes (chão plano e livre); se não der, âncoras conhecidas
    var cena = EditorSceneManager.GetActiveScene();
    var raiz = GameObject.Find("Skates") ?? new GameObject("Skates");
    for (int i = raiz.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(raiz.transform.GetChild(i).gameObject);
    var candidatos = new List<(string, Vector3, float)>();
    foreach (var bk in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None))
    {
        var f = bk.transform.forward; f.y = 0f; f.Normalize(); var dir = Vector3.Cross(Vector3.up, f);   // direita da bike
        candidatos.Add((bk.name, bk.transform.position + dir * 2.5f, bk.transform.eulerAngles.y));
    }
    candidatos.Add(("inicio", new Vector3(-30f, 6f, -20f), 20f)); candidatos.Add(("praca", new Vector3(26f, 6f, -26f), 0f)); candidatos.Add(("entrada", new Vector3(-4f, 0f, 66f), 90f));
    int n = 0; float alturaOrigem = 0.038f * ESCALA;
    foreach (var (nome, p0, yaw) in candidatos)
    {
        if (n >= 3) break;
        Vector3? lugar = null;
        for (float r = 0f; r <= 6f && lugar == null; r += 1.5f)
            for (int k = 0; k < (r == 0f ? 1 : 8) && lugar == null; k++)
            {
                float ang = k * Mathf.PI / 4f;
                var p = p0 + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r;
                if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 10f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.98f) continue;
                if (hit.collider.GetComponentInParent<PipaVerse.Bicicleta>() != null) continue;
                var c = Physics.OverlapBox(hit.point + Vector3.up * 0.5f, new Vector3(0.6f, 0.45f, 0.6f), Quaternion.identity, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                bool livre = true; foreach (var cc in c) if (!(cc.bounds.max.y <= hit.point.y + 0.03f)) { livre = false; break; }
                if (!livre) continue;
                lugar = hit.point;
            }
        if (lugar == null) { sb.AppendLine($"{nome}: sem lugar"); continue; }
        bool repetido = false; foreach (Transform t in raiz.transform) if (Vector3.Distance(t.position, lugar.Value) < 8f) repetido = true;
        if (repetido) continue;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[n % prefabs.Count], raiz.transform);
        go.name = "Skate_" + nome;
        go.transform.SetPositionAndRotation(lugar.Value + Vector3.up * alturaOrigem, Quaternion.Euler(0f, yaw, 0f));
        sb.AppendLine($"{go.name} em {go.transform.position:F2} yaw {yaw:F0}");
        n++;
    }
    EditorSceneManager.MarkSceneDirty(cena);
    EditorSceneManager.SaveScene(cena);
    AssetDatabase.SaveAssets();
    return sb.ToString();
} }
