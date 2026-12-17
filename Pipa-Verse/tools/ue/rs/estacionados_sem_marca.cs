// [16/10/2026] Carros estacionados sem marca:
//  1) Resources/Povoamento/Carros: um prefab por carro novo (glb de Veiculos/<Nome>, frente +Z); os 6 antigos (com marca)
//     vão para Assets/PipaVerse/_Desligados/Povoamento_Carros_com_marca (guardados, fora do Resources).
//  2) ModelosCenario/carro_* da cena ReeloCity: o modelo novo entra no lugar do antigo (mesmo centro e eixo); o antigo fica desligado.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
    static readonly string[] NOVOS = { "Fusca", "Chevette", "Kia", "Sedan86", "Compacto67", "Perua68", "Sedan94", "Hatch95", "Picape89", "Furgao92", "Onibus", "CaminhaoGas", "CaminhaoBau" };
    static readonly Dictionary<string, string> CENA = new Dictionary<string, string> {
        { "carro_fusca", "Fusca" }, { "carro_voyage", "Sedan86" }, { "carro_chevette", "Chevette" }, { "carro_suv", "Kia" }, { "carro_onibus", "Onibus" }, { "carro_caminhao", "CaminhaoGas" } };
    static GameObject Modelo(string nome, Transform pai) {
        var glb = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PipaVerse/Veiculos/{nome}/{nome}.glb");
        var m = (GameObject)PrefabUtility.InstantiatePrefab(glb); m.name = "Modelo";
        m.transform.SetParent(pai, false); m.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // no glb a frente é -Z
        return m;
    }
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var sb = new System.Text.StringBuilder();
        // ---- 1) prefabs do povoamento
        const string P = "Assets/PipaVerse/Resources/Povoamento/Carros", DESL = "Assets/PipaVerse/_Desligados/Povoamento_Carros_com_marca";
        if (!AssetDatabase.IsValidFolder("Assets/PipaVerse/_Desligados")) AssetDatabase.CreateFolder("Assets/PipaVerse", "_Desligados");
        if (!AssetDatabase.IsValidFolder(DESL)) AssetDatabase.CreateFolder("Assets/PipaVerse/_Desligados", "Povoamento_Carros_com_marca");
        foreach (var velho in new[] { "caminhao", "chevette", "fusca", "onibus", "suv", "voyage" }) {
            var de = $"{P}/{velho}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(de) == null) continue;
            var err = AssetDatabase.MoveAsset(de, $"{DESL}/{velho}.prefab");
            sb.Append(string.IsNullOrEmpty(err) ? $"desligado {velho}; " : $"ERRO mover {velho}: {err}; ");
        }
        foreach (var nome in NOVOS) {
            var raiz = new GameObject(nome.ToLowerInvariant().Replace("caminhaogas", "caminhao_gas").Replace("caminhaobau", "caminhao_bau"));
            Modelo(nome, raiz.transform);
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            PrefabUtility.SaveAsPrefabAsset(raiz, $"{P}/{raiz.name}.prefab"); Object.DestroyImmediate(raiz);
        }
        sb.Append($"\n{NOVOS.Length} prefabs em {P}\n");
        // ---- 2) cena
        var cena = EditorSceneManager.GetActiveScene();
        if (cena.name != "ReeloCity") return sb + "cena ativa não é ReeloCity: " + cena.name;
        if (cena.isDirty) return sb + "CENA COM ALTERAÇÕES NÃO SALVAS (outra sessão?) — não mexi na cena";
        var mc = GameObject.Find("ModelosCenario"); if (mc == null) return sb + "sem ModelosCenario";
        foreach (Transform c in mc.transform) {
            if (!CENA.TryGetValue(c.name, out var nome)) continue;
            if (c.Find("sem_marca") != null) { sb.Append($"{c.name}: já trocado; "); continue; }
            var velhos = c.Cast<Transform>().ToList();
            // caixa do modelo antigo no espaço do carro_*
            var pts = new List<Vector3>();
            foreach (var r in c.GetComponentsInChildren<Renderer>(false)) {
                var b = r.bounds;
                for (int i = 0; i < 8; i++) pts.Add(c.InverseTransformPoint(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z)));
            }
            if (pts.Count == 0) { sb.Append($"{c.name}: sem malha; "); continue; }
            var mn = new Vector3(pts.Min(p => p.x), pts.Min(p => p.y), pts.Min(p => p.z)); var mx = new Vector3(pts.Max(p => p.x), pts.Max(p => p.y), pts.Max(p => p.z));
            bool aoLongoDeX = (mx.x - mn.x) > (mx.z - mn.z);
            var novo = new GameObject("sem_marca"); novo.transform.SetParent(c, false);
            novo.transform.localPosition = new Vector3((mn.x + mx.x) / 2f, 0f, (mn.z + mx.z) / 2f);
            novo.transform.localRotation = aoLongoDeX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            Modelo(nome, novo.transform);
            foreach (var v in velhos) v.gameObject.SetActive(false);
            sb.Append($"{c.name} -> {nome} (eixo {(aoLongoDeX ? "X" : "Z")}, antigo desligado: {string.Join(",", velhos.Select(v => v.name))}); ");
        }
        EditorSceneManager.MarkSceneDirty(cena);
        bool ok = EditorSceneManager.SaveScene(cena);
        AssetDatabase.SaveAssets();
        return sb + $"\ncena salva: {ok}";
    }
}
