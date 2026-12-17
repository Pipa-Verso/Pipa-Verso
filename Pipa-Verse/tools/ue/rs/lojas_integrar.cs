using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
// Passo 2 das fachadas (07/10): monta PF_Shop_* na Vila (LODGroup, Static, BoxColliders, luzes), salva os prefabs, esconde as peças
// antigas (placas, portas de aço, vigas, sacada, vidros escuros, portas laterais, marquises, toldo cinza, porta da barbearia) e
// recorta das malhas das casas só o que fica atrás/na frente da fachada nova. Backup da cena antes. Idempotente.
public static class Script {
    const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/fachadas/unity/";
    const string RAIZ = "Assets/PipaVerse/Environment/Shops";
    static StringBuilder sb = new StringBuilder();

    static void Cortar(Transform casas, string nome, System.Func<Vector3, Vector3, bool> sai) {
        var t = casas.Find(nome); if (!t) { sb.AppendLine("  (não achei " + nome + ")"); return; }
        var mf = t.GetComponent<MeshFilter>(); var orig = mf.sharedMesh;
        if (orig.name.EndsWith("_cortada")) { sb.AppendLine("  " + nome + " já cortada"); return; }
        var m = Object.Instantiate(orig); m.name = orig.name + "_cortada";
        var v = m.vertices; var M = t.localToWorldMatrix; int tirados = 0;
        for (int s = 0; s < m.subMeshCount; s++) {
            var tri = m.GetTriangles(s); var fica = new List<int>();
            for (int i = 0; i < tri.Length; i += 3) {
                Vector3 a = M.MultiplyPoint3x4(v[tri[i]]), b = M.MultiplyPoint3x4(v[tri[i + 1]]), c = M.MultiplyPoint3x4(v[tri[i + 2]]);
                if (sai((a + b + c) / 3f, Vector3.Cross(b - a, c - a).normalized)) { tirados++; continue; }
                fica.Add(tri[i]); fica.Add(tri[i + 1]); fica.Add(tri[i + 2]);
            }
            m.SetTriangles(fica, s);
        }
        m.RecalculateBounds();
        string cam = RAIZ + "/Shared/MalhasCortadas/" + m.name + ".asset";
        AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(m, cam);
        mf.sharedMesh = m; var mc = t.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == orig) mc.sharedMesh = m;
        sb.AppendLine($"  {nome}: {tirados} triângulos tirados");
    }

    public static string Run() {
        if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
        sb.Clear();
        var cena = EditorSceneManager.GetActiveScene();
        string bk = "D:/Pipa Verse/Pipa-Verse/Backups/cena_antes_fachadas_0710";
        Directory.CreateDirectory(bk);
        if (!File.Exists(bk + "/ReeloCity.unity")) File.Copy(Path.GetFullPath(cena.path), bk + "/ReeloCity.unity");
        var vila = GameObject.Find("ReeloCityBairros/Bairro_Vila").transform;
        var casas = vila.Find("Vila_Casas"); var rua = vila.Find("Vila_Rua");

        // ---------------- peças antigas que saem (desligadas, não apagadas)
        var sai = new[] { "Casa_G121_Placa", "Casa_G121_Placa.001", "Casa_G122_Placa.001", "Casa_G121_Metal_3a3d40", "Casa_G122_Metal_3a3d40",
            "Casa_G121_Liso_0b0e12", "Casa_G122_Liso_0b0e12", "Casa_G121_Telhado", "Casa_G122_Telhado", "Casa_G121_Metal_8a8f94", "Casa_G122_Metal_8a8f94",
            "Casa_G122_Metal_2a2d31", "Casa_G121_Vidros", "Casa_G122_Vidros", "Casa_G121_Porta_03", "Casa_G122_Porta_02", "Casa_G122_PortaSacada_01",
            "Casa_G121_Liso_ffe9a8", "Casa_G122_Liso_ffc6d9", "Casa_G124_Porta_09", "Toldo_Casa_G124_lona", "Toldo_Casa_G124_estrutura" };
        foreach (var n in sai) { var t = casas.Find(n); if (t) { t.gameObject.SetActive(false); } else sb.AppendLine("  (não achei " + n + ")"); }
        foreach (Transform t in rua) if (t.name.StartsWith("Objeto_75_")) t.gameObject.SetActive(false);
        sb.AppendLine("antigas desligadas: " + sai.Length + " + Objeto_75_*");

        // ---------------- recortes das malhas das casas
        Cortar(casas, "Casa_G121_Paredes_fec350", (c, n) => Mathf.Abs(c.z - 55f) < 0.03f && n.z > 0.9f);
        Cortar(casas, "Casa_G122_Paredes_f48989", (c, n) => Mathf.Abs(c.z - 55f) < 0.03f && n.z > 0.9f);
        Cortar(casas, "Casa_G124_Paredes_fada75", (c, n) => Mathf.Abs(c.z - 54.61f) < 0.03f && n.z > 0.9f);
        Cortar(casas, "Casa_G124_Marcas", (c, n) => c.x < 41.7f && c.z < 54.7f && n.z > 0.5f);
        Cortar(casas, "Casa_G121_Pedras", (c, n) => c.z > 55.03f && c.y < 6.3f);
        Cortar(casas, "Casa_G122_Pedras", (c, n) => c.z > 55.03f && c.y < 6.3f);
        Cortar(casas, "Casa_G124_Pedras", (c, n) => c.x > 35.5f && c.x < 41.75f && c.y < 2.85f && c.z > 54.62f);
        Cortar(casas, "Casa_G122_Laje", (c, n) => c.x > 14.6f && c.x < 16.7f && c.y < 2.9f && c.z > 55.03f);
        Cortar(casas, "Casa_G124_Vidros", (c, n) => c.x < 41.7f);

        // ---------------- lojas novas
        var velho = vila.Find("Lojas_Reelo"); if (velho) Object.DestroyImmediate(velho.gameObject);
        var raiz = new GameObject("Lojas_Reelo"); raiz.transform.SetParent(vila, false);
        var frente = new Dictionary<string, (Vector3 min, Vector3 max)> {
            { "ReeloPipas", (new Vector3(22.2f, 0f, 54.95f), new Vector3(29.8f, 2.3f, 55.12f)) },
            { "ReeloWear", (new Vector3(11.2f, 0f, 54.95f), new Vector3(18.8f, 2.3f, 55.12f)) },
            { "BarbeariaDaQuebrada", (new Vector3(35.6f, 0f, 54.61f), new Vector3(41.69f, 2.8f, 55.16f)) } };
        foreach (var loja in new[] { "ReeloPipas", "ReeloWear", "BarbeariaDaQuebrada" }) {
            var J = JObject.Parse(File.ReadAllText(ORIG + loja + ".json"));
            var pv = J["pivo"]; var pivo = new Vector3((float)pv[0], (float)pv[1], (float)pv[2]);
            var pf = new GameObject("PF_Shop_" + loja); pf.transform.SetParent(raiz.transform, false); pf.transform.position = pivo;
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(RAIZ + "/" + loja + "/Models/" + (string)J["fbx"]);
            var mod = (GameObject)PrefabUtility.InstantiatePrefab(fbx); mod.name = "SM_Shop_" + loja;
            mod.transform.SetParent(pf.transform, true); mod.transform.position = Vector3.zero; mod.transform.rotation = Quaternion.identity;
            var calc = mod.transform.Find("SM_Calcada_" + loja); if (calc) calc.position += Vector3.up * 0.16f;   // calçada real está a +0,16 m
            // colisores
            void Caixa(string n, Vector3 mn, Vector3 mx) {
                var g = new GameObject(n); g.transform.SetParent(pf.transform, false);
                var bc = g.AddComponent<BoxCollider>(); bc.center = pf.transform.InverseTransformPoint((mn + mx) / 2f); bc.size = mx - mn;
            }
            foreach (var c in J["colisores"]) {
                var a = c["min"]; var b = c["max"];
                float dy = ((string)c["nome"]) == "Collider_Sign" ? 0f : 0.16f;
                Caixa((string)c["nome"], new Vector3((float)a[0], (float)a[1] + dy, (float)a[2]), new Vector3((float)b[0], (float)b[1] + dy, (float)b[2]));
            }
            Caixa("Collider_Frente_Vidro", frente[loja].min, frente[loja].max);
            // luzes da loja por dentro (pontuais, sem sombra)
            var gl = new GameObject("Luzes_Interior"); gl.transform.SetParent(pf.transform, false);
            foreach (var l in J["luzes"]) {
                var p = l["pos"]; var cor = l["cor"];
                var g = new GameObject((string)l["nome"]); g.transform.SetParent(gl.transform, false); g.transform.position = new Vector3((float)p[0], (float)p[1] - 0.25f, (float)p[2]);
                var lt = g.AddComponent<Light>(); lt.type = LightType.Point; lt.color = new Color((float)cor[0], (float)cor[1], (float)cor[2]);
                lt.intensity = 1.6f; lt.range = 5.5f; lt.shadows = LightShadows.None; lt.lightmapBakeType = LightmapBakeType.Realtime;
            }
            // LODs: 0 = tudo; 1 = placa simplificada + fachada + estrutura da loja + calçada; 2 = placa bem simplificada + fachada
            var rs = mod.GetComponentsInChildren<MeshRenderer>();
            MeshRenderer R(string n) => rs.FirstOrDefault(r => r.name == n);
            var lod0 = new[] { R("SM_Sign_" + loja), R("SM_Facade_" + loja), R("SM_Interior_Estrutura_" + loja), R("SM_Interior_Detalhes_" + loja), R("SM_Calcada_" + loja) }.Where(r => r).ToArray();
            var lod1 = new[] { R("SM_Sign_" + loja + "_LOD1"), R("SM_Facade_" + loja), R("SM_Interior_Estrutura_" + loja), R("SM_Calcada_" + loja) }.Where(r => r).ToArray();
            var lod2 = new[] { R("SM_Sign_" + loja + "_LOD2"), R("SM_Facade_" + loja) }.Where(r => r).ToArray();
            var lg = pf.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(0.22f, lod0), new LOD(0.07f, lod1), new LOD(0.012f, lod2) }); lg.RecalculateBounds();
            foreach (var t in pf.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            // prefab da loja (o objeto na cena fica ligado a ele)
            PrefabUtility.SaveAsPrefabAssetAndConnect(pf, RAIZ + "/" + loja + "/Prefabs/PF_Shop_" + loja + ".prefab", InteractionMode.AutomatedAction);
            sb.AppendLine($"{loja}: pivô {pivo}, LOD0 {lod0.Length} / LOD1 {lod1.Length} / LOD2 {lod2.Length}, colisores {J["colisores"].Count() + 1}, luzes {J["luzes"].Count()}");
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        sb.AppendLine("cena salva; backup em " + bk);
        return sb.ToString();
    }
}
