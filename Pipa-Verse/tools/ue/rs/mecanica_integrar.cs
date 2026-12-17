using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
// [19/10/2026] Fachada da MECÂNICA (G129, Vila), APROVADA no Blender (cenarios/Lojas/Fachada_Mecanica_APROVADO_2026-10-19.blend).
// Lê tools/mecanica/unity (exportar_mecanica_unity.py): copia FBX e texturas para Assets/PipaVerse/Environment/Shops/ReeloMecanica,
// cria os materiais URP Lit, monta Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica (LODGroup, Static, BoxColliders, MeshCollider nas
// rampas) e salva o prefab. Peças antigas da fachada da G129 são APAGADAS (lei: substituído = apagado); das malhas que continuam
// (pedras/marcas da casa e pedrinhas do meio-fio) só saem os triângulos que ficariam atravessando a fachada nova ou as rampas.
// Só fora do Play. Backup da cena antes. Idempotente (refaz o PF e não corta duas vezes).
public static class Script {
    const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/mecanica/unity/";
    const string TEXO = "D:/Pipa Verse/Pipa-Verse/tools/fachadas/texturas/";
    const string RAIZ = "Assets/PipaVerse/Environment/Shops";
    const string LOJA = "ReeloMecanica";
    static readonly StringBuilder sb = new StringBuilder();

    static Texture2D Tex(string arq, bool normal, bool srgb) {
        string dst = RAIZ + "/Shared/Textures/" + arq;
        if (!File.Exists(dst)) { File.Copy(TEXO + arq, dst); AssetDatabase.ImportAsset(dst); }
        var ti = (TextureImporter)AssetImporter.GetAtPath(dst); bool mudou = false;
        if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; mudou = true; }
        if (!normal && ti.sRGBTexture != srgb) { ti.sRGBTexture = srgb; mudou = true; }
        if (ti.maxTextureSize != 1024) { ti.maxTextureSize = 1024; mudou = true; }
        if (mudou) ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
    }
    static Color Cor(JToken c) => new Color((float)c[0], (float)c[1], (float)c[2], 1f).gamma;   // Blender guarda linear

    static void Cortar(Transform pai, string nome, System.Func<Vector3, Vector3, bool> sai) {
        var t = pai.Find(nome); if (!t) { sb.AppendLine("  (não achei " + nome + ")"); return; }
        var mf = t.GetComponent<MeshFilter>(); var orig = mf.sharedMesh;
        if (orig.name.EndsWith("_mecanica")) { sb.AppendLine("  " + nome + " já cortada"); return; }
        var m = Object.Instantiate(orig); m.name = orig.name + "_mecanica";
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


    // [T9 20/10] guia de pedras (Objeto_4_Pedras) na frente das rampas, igual ao t9_corrigir4.cs parte C: sai pedra INTEIRA no trecho
    // rebaixado (x -10,45..-1,60, rampas + rebaixo do pilar); as 2 pedras das pontas são cortadas na ponta da rampa com a ponta
    // CHANFRADA (topo recua 0,15 m; a face vira rampa, normal inclinada) e as juntas de 3 cm da fiada são fechadas (riscos pretos).
    static int[] par; static int Raiz(int a) { while (par[a] != a) a = par[a] = par[par[a]]; return a; } static void Une(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) par[a] = b; }
    static void GuiaRebaixada(Transform rua) {
        var pt = rua.Find("Objeto_4_Pedras"); if (!pt) { sb.AppendLine("  (não achei Objeto_4_Pedras)"); return; }
        var pmf = pt.GetComponent<MeshFilter>(); var pmc = pt.GetComponent<MeshCollider>();
        if (pmf.sharedMesh.name != "Objeto_4_Pedras") { sb.AppendLine("  guia já tratada (" + pmf.sharedMesh.name + ") — não refaz a partir da original para não desfazer cortes de outros (T1r: rampa da G131)"); return; }
        Mesh po = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Rua.asset").OfType<Mesh>().First(x => x.name == "Objeto_4_Pedras");
        var pv = po.vertices; var pn = po.normals; var PM = pt.localToWorldMatrix; var PI = pt.worldToLocalMatrix;
        par = Enumerable.Range(0, pv.Length).ToArray();
        var pos = new Dictionary<Vector3Int, int>(); for (int i = 0; i < pv.Length; i++) { var kk = Vector3Int.RoundToInt(pv[i] * 1000f); if (pos.TryGetValue(kk, out var j)) Une(i, j); else pos[kk] = i; }
        for (int s = 0; s < po.subMeshCount; s++) { var t = po.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { Une(t[i], t[i+1]); Une(t[i], t[i+2]); } }
        var W = pv.Select(p => PM.MultiplyPoint3x4(p)).ToArray(); var N = pn.Select(q => PM.MultiplyVector(q).normalized).ToArray();
        var ilhas = Enumerable.Range(0, pv.Length).GroupBy(Raiz).Select(g => new { r = g.Key, ids = g.ToList(), x0 = g.Min(i => W[i].x), x1 = g.Max(i => W[i].x), zc = g.Average(i => W[i].z), y1 = g.Max(i => W[i].y), eixoX = (g.Max(i => W[i].x) - g.Min(i => W[i].x)) >= (g.Max(i => W[i].z) - g.Min(i => W[i].z)) }).ToList();
        var Z = new Vector2(-10.45f, -1.60f); var sai = new HashSet<int>(); int cort = 0, juntas = 0;
        foreach (var il in ilhas) {
            if (il.zc < 57.4f || il.zc > 58.6f || il.x1 <= Z.x || il.x0 >= Z.y) continue;
            if (il.x0 >= Z.x - 0.001f && il.x1 <= Z.y + 0.001f) { sai.Add(il.r); continue; }
            bool ficaEsq = il.x0 < Z.x; float corte = ficaEsq ? Z.x : Z.y, sg = ficaEsq ? 1f : -1f;
            foreach (var i in il.ids) if (ficaEsq ? W[i].x > corte : W[i].x < corte) W[i].x = corte;
            var nCh = new Vector3(sg * il.y1, 0.15f, 0f).normalized;
            foreach (var i in il.ids) { if (Mathf.Abs(W[i].x - corte) >= 0.001f) continue; if (W[i].y > il.y1 - 0.001f) W[i].x -= sg * 0.15f; if (Vector3.Dot(N[i], new Vector3(sg, 0, 0)) > 0.9f) N[i] = nCh; }
            cort++;
        }
        foreach (var f in ilhas.Where(il => !sai.Contains(il.r) && il.eixoX).GroupBy(il => Mathf.RoundToInt(il.zc * 20f))) { var l = f.OrderBy(il => il.x0).ToList();
            for (int a = 0; a + 1 < l.Count; a++) { var A = l[a]; var B = l[a+1]; float ax1 = A.ids.Max(i => W[i].x), bx0 = B.ids.Min(i => W[i].x), gap = bx0 - ax1; if (gap <= 0.0005f || gap > 0.06f) continue;
                foreach (var i in A.ids) if (W[i].x > ax1 - 0.001f) W[i].x += gap / 2f; foreach (var i in B.ids) if (W[i].x < bx0 + 0.001f) W[i].x -= gap / 2f; juntas++; } }
        var nova = Object.Instantiate(po); nova.vertices = W.Select(p => PI.MultiplyPoint3x4(p)).ToArray(); nova.normals = N.Select(q => PI.MultiplyVector(q).normalized).ToArray();
        for (int s = 0; s < nova.subMeshCount; s++) { var t = nova.GetTriangles(s); var fica = new List<int>(); for (int i = 0; i < t.Length; i += 3) { if (sai.Contains(Raiz(t[i]))) continue; fica.Add(t[i]); fica.Add(t[i+1]); fica.Add(t[i+2]); } nova.SetTriangles(fica, s); }
        nova.RecalculateTangents(); nova.RecalculateBounds(); nova.name = "Objeto_4_Pedras_guia_v4";
        string pc = RAIZ + "/Shared/MalhasCortadas/Objeto_4_Pedras_guia_v4.asset"; AssetDatabase.DeleteAsset(pc); AssetDatabase.CreateAsset(nova, pc);   // asset NOVO (CopySerialized não atualiza a GPU)
        pmf.sharedMesh = nova; if (pmc) { pmc.sharedMesh = null; pmc.sharedMesh = nova; }
        sb.AppendLine($"  guia: {sai.Count} pedras tiradas, {cort} cortadas com chanfro, {juntas} juntas fechadas");
    }

    public static string Run() {
        if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
        sb.Clear();
        var cena = EditorSceneManager.GetActiveScene();
        if (cena.name != "ReeloCity") return "ABORTADO: cena aberta é " + cena.name;
        string bk = "D:/Pipa Verse/Pipa-Verse/Backups/ReeloCity.unity.antes-mecanica-2026-10-19";
        if (!File.Exists(bk)) File.Copy(Path.GetFullPath(cena.path), bk);
        var J = JObject.Parse(File.ReadAllText(ORIG + LOJA + ".json"));

        // ---------------- assets: FBX + materiais
        string L = RAIZ + "/" + LOJA;
        foreach (var p in new[] { RAIZ + "/Shared/Textures", RAIZ + "/Shared/MalhasCortadas", L, L + "/Models", L + "/Materials", L + "/Prefabs" }) Directory.CreateDirectory(p);
        string fbx = L + "/Models/" + (string)J["fbx"];
        File.Copy(ORIG + (string)J["fbx"], fbx, true);
        AssetDatabase.Refresh();
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var mats = new Dictionary<string, Material>();
        foreach (var m in J["materiais"]) {
            string nome = (string)m["nome"], tipo = (string)m["tipo"]; string cam = L + "/Materials/" + nome + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(cam);
            if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, cam); }
            mat.shader = lit; mat.SetColor("_BaseColor", Cor(m["cor"])); mat.enableInstancing = true;
            float rug = m["rug"] != null && m["rug"].Type != JTokenType.Null ? (float)m["rug"] : 0.5f;
            mat.SetTexture("_BaseMap", null); mat.SetTexture("_BumpMap", null); mat.SetTexture("_MetallicGlossMap", null);
            mat.DisableKeyword("_NORMALMAP"); mat.DisableKeyword("_METALLICSPECGLOSSMAP"); mat.DisableKeyword("_EMISSION");
            switch (tipo) {
                case "acm": mat.SetFloat("_Metallic", 0.25f); mat.SetFloat("_Smoothness", 0.84f); break;   // ACM brilhoso (igual às lojas)
                case "reboco":
                    mat.SetTexture("_BaseMap", Tex("reboco_cor.png", false, true)); mat.SetTexture("_BumpMap", Tex("reboco_normal.png", true, false)); mat.EnableKeyword("_NORMALMAP");
                    mat.SetFloat("_BumpScale", 0.9f); mat.SetTexture("_MetallicGlossMap", Tex("reboco_metalsmooth.png", false, false)); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_Metallic", 1f); break;
                case "metal_pintado": case "concreto":
                    mat.SetTexture("_BaseMap", Tex(tipo + "_cor.png", false, true)); mat.SetTexture("_BumpMap", Tex(tipo + "_normal.png", true, false)); mat.EnableKeyword("_NORMALMAP");
                    mat.SetFloat("_BumpScale", tipo == "concreto" ? 0.7f : 0.6f);
                    mat.SetFloat("_Metallic", tipo == "concreto" ? 0f : 0.55f); mat.SetFloat("_Smoothness", tipo == "concreto" ? 0.12f : 0.42f); break;
                case "vidro_escuro": mat.SetFloat("_Metallic", 0.2f); mat.SetFloat("_Smoothness", 0.9f); break;
                default: mat.SetFloat("_Metallic", (float)m["metal"]); mat.SetFloat("_Smoothness", 1f - rug); break;
            }
            if (m["emissao"] != null) {
                var e = m["emissao"]; var ec = new Color((float)e[0], (float)e[1], (float)e[2]).gamma * Mathf.Min(3f, (float)e[3]);
                mat.SetColor("_EmissionColor", ec); mat.EnableKeyword("_EMISSION"); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat); mats[nome] = mat;
        }
        AssetDatabase.SaveAssets();
        var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
        mi.bakeAxisConversion = true; mi.importLights = false; mi.importCameras = false; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
        mi.addCollider = false; mi.isReadable = true; mi.importNormals = ModelImporterNormals.Import; mi.meshCompression = ModelImporterMeshCompression.Off;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        foreach (var kv in mats) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
        mi.SaveAndReimport();
        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (!modelo) return "ERRO: FBX não importou";
        int semRemap = modelo.GetComponentsInChildren<MeshRenderer>().SelectMany(r => r.sharedMaterials).Count(mm => mm == null || !mats.ContainsValue(mm));
        sb.AppendLine($"assets: {mats.Count} materiais, materiais sem remap {semRemap}");

        // ---------------- peças antigas da fachada da G129: apagadas
        var vila = GameObject.Find("ReeloCityBairros/Bairro_Vila").transform;
        var casas = vila.Find("Vila_Casas"); var rua = vila.Find("Vila_Rua");
        var sai = new[] { "Casa_G129_Porta_01", "Casa_G129_Metal_3a3d40", "Casa_G129_Liso_0b0e12", "Casa_G129_Vidros", "Casa_G129_Metal_8a8f94",
            "Casa_G129_Placa", "Casa_G129_Placa.001", "Casa_G129_Telhado", "Toldo_Casa_G129_lona", "Toldo_Casa_G129_lona.001",
            "Toldo_Casa_G129_estrutura", "Toldo_Casa_G129_estrutura.001" };
        int apagadas = 0;
        foreach (var n in sai) { var t = casas.Find(n); if (t) { Object.DestroyImmediate(t.gameObject); apagadas++; } else sb.AppendLine("  (não achei " + n + ")"); }
        sb.AppendLine($"peças antigas apagadas: {apagadas}/{sai.Length}");

        // ---------------- recortes: o que atravessaria a fachada nova (frente da G129, até a laje) e as rampas da sarjeta
        Cortar(casas, "Casa_G129_Pedras", (c, n) => c.z > 55.0f && c.y < 3.58f && c.x > -13.3f && c.x < -0.7f);
        Cortar(casas, "Casa_G129_Marcas", (c, n) => c.z > 55.0f && c.y < 3.58f && c.x > -13.3f && c.x < -0.7f);
        GuiaRebaixada(rua);   // T9 20/10: pedras inteiras + pontas chanfradas + juntas fechadas (antes: triângulos soltos → pedras abertas)

        // ---------------- PF_Shop_ReeloMecanica
        var lojas = vila.Find("Lojas_Reelo"); if (!lojas) { lojas = new GameObject("Lojas_Reelo").transform; lojas.SetParent(vila, false); }
        var velho = lojas.Find("PF_Shop_" + LOJA); if (velho) Object.DestroyImmediate(velho.gameObject);
        var pv = J["pivo"]; var pivo = new Vector3((float)pv[0], (float)pv[1], (float)pv[2]);
        var pf = new GameObject("PF_Shop_" + LOJA); pf.transform.SetParent(lojas, false); pf.transform.position = pivo;
        var mod = (GameObject)PrefabUtility.InstantiatePrefab(modelo); mod.name = "SM_Shop_" + LOJA;
        mod.transform.SetParent(pf.transform, true); mod.transform.position = Vector3.zero; mod.transform.rotation = Quaternion.identity;
        void Caixa(string n, Vector3 mn, Vector3 mx) {
            var g = new GameObject(n); g.transform.SetParent(pf.transform, false);
            var bc = g.AddComponent<BoxCollider>(); bc.center = pf.transform.InverseTransformPoint((mn + mx) / 2f); bc.size = mx - mn;
        }
        foreach (var c in J["colisores"]) {
            var a = c["min"]; var b = c["max"];
            Caixa((string)c["nome"], new Vector3((float)a[0], (float)a[1], (float)a[2]), new Vector3((float)b[0], (float)b[1], (float)b[2]));
        }
        var rs = mod.GetComponentsInChildren<MeshRenderer>();
        MeshRenderer R(string n) => rs.FirstOrDefault(r => r.name == n);
        var rampa = R("SM_Rampa_" + LOJA);
        if (rampa) { var mc = rampa.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = rampa.GetComponent<MeshFilter>().sharedMesh; }
        foreach (var r in rs) if (r.name.StartsWith("SM_Rampa_")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var lod0 = new[] { R("SM_Sign_" + LOJA), R("SM_Facade_" + LOJA), rampa }.Where(r => r).ToArray();
        var lod1 = new[] { R("SM_Sign_" + LOJA + "_LOD1"), R("SM_Facade_" + LOJA + "_LOD1"), rampa }.Where(r => r).ToArray();
        var lod2 = new[] { R("SM_Sign_" + LOJA + "_LOD2"), R("SM_Facade_" + LOJA + "_LOD1") }.Where(r => r).ToArray();
        var lg = pf.AddComponent<LODGroup>();
        lg.SetLODs(new[] { new LOD(0.22f, lod0), new LOD(0.07f, lod1), new LOD(0.012f, lod2) }); lg.RecalculateBounds();
        foreach (var t in pf.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        PrefabUtility.SaveAsPrefabAssetAndConnect(pf, L + "/Prefabs/PF_Shop_" + LOJA + ".prefab", InteractionMode.AutomatedAction);
        sb.AppendLine($"{LOJA}: pivô {pivo}, LOD0 {lod0.Length} / LOD1 {lod1.Length} / LOD2 {lod2.Length}, colisores {J["colisores"].Count()} + rampa {(rampa ? "malha" : "FALTOU")}");

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        sb.AppendLine("cena salva; backup em " + bk);
        return sb.ToString();
    }
}
