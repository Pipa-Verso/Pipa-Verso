// [Reelo City -> Unity, 05/10/2026] Importa tools/uniao/unity/cidade.bin + cidade.json + floresta.json (tools/uniao/exportar_reelo_unity.py)
// na cena do jogo (cena ativa = ReeloCity), raiz "ReeloCityBairros" com a mesma hierarquia do Blender (Bairro_* > colecoes > objetos).
// Malhas/materiais/floresta em Assets/PipaVerse/Cenario/ReeloCity. A Vila (CenarioBlender) nao e tocada aqui (ver integrar_reelo.cs).
// Roda via: bash tools/rs.sh importar_reelo.cs 1800   (fora do Play)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Collections.Generic; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script {
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/uniao/unity/";
    const string ASSETS = "Assets/PipaVerse/Cenario/ReeloCity/";
    const string RAIZ = "ReeloCityBairros";
    static string Limpo(string s) { var sb = new System.Text.StringBuilder(); foreach (var c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.' ? c : '_'); return sb.ToString(); }
    static Color Cor(JToken t) { var a = (JArray)t; return new Color((float)a[0], (float)a[1], (float)a[2], a.Count > 3 ? (float)a[3] : 1f); }
    // vegetacao: sem MeshCollider (arvore alta ganha capsula no tronco)
    static readonly string[] VEG = { "arv", "tree", "palm", "arbust", "bush", "leaf", "planta", "plant", "jacaranda", "copa", "moita", "capim", "samambaia", "hera", "trepadeira", "sebe", "cerca_viva" };
    static readonly string[] VEG_COL = { };
    static readonly string[] SEM_COLISAO = { "agua", "water", "luz", "lampada", "fio", "cabo", "vidro", "sombra", "decal", "grafite", "placa_texto", "escadamao", "escada_mao", "escadaagarrar" };
    static bool Tem(string s, string[] l) { s = s.ToLowerInvariant(); foreach (var x in l) if (s.Contains(x.ToLowerInvariant())) return true; return false; }
    static void TexturaNormal(string caminho, bool deAltura, float forca) {
        var imp = AssetImporter.GetAtPath(caminho) as TextureImporter; if (imp == null) return;
        bool mudou = false;
        if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; mudou = true; }
        if (deAltura && !imp.convertToNormalmap) { imp.convertToNormalmap = true; imp.heightmapScale = Mathf.Clamp(0.05f * forca, 0.01f, 0.1f); mudou = true; }
        if (mudou) imp.SaveAndReimport();
    }
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: editor em Play; sair do Play antes de importar.";
        var cena = SceneManager.GetActiveScene(); if (!cena.path.EndsWith("ReeloCity.unity")) return "ERRO: cena ativa nao e a ReeloCity: " + cena.path;
        var log = new System.Text.StringBuilder(); var t0 = System.Diagnostics.Stopwatch.StartNew();
        var J = JObject.Parse(System.IO.File.ReadAllText(PASTA + "cidade.json"));
        foreach (var d in new[] { "Materiais", "Malhas", "Floresta" }) System.IO.Directory.CreateDirectory(ASSETS + d);
        AssetDatabase.Refresh();
        // ---------- texturas normal/altura
        int nNorm = 0;
        foreach (var kv in (JObject)J["materiais"]) {
            var info = (JObject)kv.Value; float f = info["normal_forca"] != null ? (float)info["normal_forca"] : 1f;
            if (info["normal"] != null) { TexturaNormal((string)info["normal"], false, f); nNorm++; }
            if (info["altura"] != null) { TexturaNormal((string)info["altura"], true, f); nNorm++; }
        }
        // ---------- materiais (URP Lit, instancing ligado)
        var mats = new Dictionary<string, Material>(); var urp = Shader.Find("Universal Render Pipeline/Lit"); int novos = 0;
        foreach (var kv in (JObject)J["materiais"]) {
            var info = (JObject)kv.Value; var nome = kv.Key;
            string caminho = ASSETS + "Materiais/" + Limpo(nome) + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho); bool criar = m == null;
            if (criar) m = new Material(urp) { name = nome };
            var cor = info["cor"] != null ? Cor(info["cor"]) : Color.gray; var corG = new Color(cor.r, cor.g, cor.b, 1f).gamma;
            float alpha = info["alpha"] != null ? (float)info["alpha"] : 1f;
            string img = info["img"] != null ? (string)info["img"] : null;
            Texture2D tex = img != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(img) : null;
            m.SetColor("_BaseColor", new Color(corG.r, corG.g, corG.b, alpha)); m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Smoothness", Mathf.Clamp01(1f - (info["rough"] != null ? (float)info["rough"] : 0.8f)) * 0.8f); m.SetFloat("_Metallic", info["metal"] != null ? (float)info["metal"] : 0f);
            string nimg = info["normal"] != null ? (string)info["normal"] : info["altura"] != null ? (string)info["altura"] : null;
            if (nimg != null) {
                var nt = AssetDatabase.LoadAssetAtPath<Texture2D>(nimg);
                if (nt != null) { m.SetTexture("_BumpMap", nt); m.SetFloat("_BumpScale", Mathf.Clamp(info["normal_forca"] != null ? (float)info["normal_forca"] : 1f, 0.2f, 2f)); m.EnableKeyword("_NORMALMAP"); }
            }
            if (info["emissao"] != null) {
                var et = AssetDatabase.LoadAssetAtPath<Texture2D>((string)info["emissao"]);
                if (et != null) { m.SetTexture("_EmissionMap", et); float ef = info["emissao_forca"] != null ? (float)info["emissao_forca"] : 1f; m.SetColor("_EmissionColor", Color.white * Mathf.Max(ef, 0.5f)); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            }
            m.SetFloat("_Cull", 0f);
            if (info["alpha_tex"] != null && (bool)info["alpha_tex"]) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; }
            if (alpha < 0.999f) {
                float a = Mathf.Max(alpha, 0.2f); m.SetColor("_BaseColor", new Color(corG.r, corG.g, corG.b, a));
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
            }
            m.enableInstancing = true;
            if (criar) { AssetDatabase.CreateAsset(m, caminho); novos++; } else EditorUtility.SetDirty(m);
            mats[nome] = m;
        }
        var cinza = mats.ContainsKey("sem") ? mats["sem"] : new Material(urp) { name = "sem" };
        // a Vila reaproveita os materiais que ja usava no Unity (CenarioBlender, mesmo nome): fica com a mesma cara
        var matsVila = new Dictionary<string, Material>();
        foreach (var r in cena.GetRootGameObjects()) if (r.name == "CenarioBlender")
            foreach (var mr0 in r.GetComponentsInChildren<Renderer>(true)) foreach (var m0 in mr0.sharedMaterials) if (m0 != null) { matsVila[m0.name] = m0; matsVila[Limpo(m0.name)] = m0; }
        int nVilaMat = 0;
        log.AppendLine($"materiais: {mats.Count} (novos {novos}); texturas normal/altura {nNorm} ({t0.Elapsed.TotalSeconds:F0}s)");
        // ---------- malhas (um .asset por colecao; floresta a parte)
        var malhas = new Dictionary<string, Mesh>(); var grupoDe = new Dictionary<string, string>(); var usos = new Dictionary<string, int>();
        foreach (var o in (JArray)J["objetos"]) if ((string)o["modo"] == "mesh") {
            var me = (string)o["me"]; if (!grupoDe.ContainsKey(me)) grupoDe[me] = (string)o["col"] ?? "Raiz";
            usos[me] = usos.TryGetValue(me, out var u) ? u + 1 : 1;
        }
        var porGrupo = new Dictionary<string, List<Mesh>>(); long tris = 0;
        using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(PASTA + "cidade.bin"))) {
            foreach (var kv in (JObject)J["malhas"]) {
                var info = (JObject)kv.Value; br.BaseStream.Seek((long)info["pos"], System.IO.SeekOrigin.Begin);
                int nv = br.ReadInt32(), nt = br.ReadInt32(), nmat = br.ReadInt32(), temUV = br.ReadInt32();
                var buf = br.ReadBytes(nv * 32); var V = new Vector3[nv]; var N = new Vector3[nv]; var UV = new Vector2[nv];
                for (int i = 0, p = 0; i < nv; i++, p += 32) {
                    V[i] = new Vector3(System.BitConverter.ToSingle(buf, p), System.BitConverter.ToSingle(buf, p + 4), System.BitConverter.ToSingle(buf, p + 8));
                    N[i] = new Vector3(System.BitConverter.ToSingle(buf, p + 12), System.BitConverter.ToSingle(buf, p + 16), System.BitConverter.ToSingle(buf, p + 20));
                    UV[i] = new Vector2(System.BitConverter.ToSingle(buf, p + 24), System.BitConverter.ToSingle(buf, p + 28));
                }
                var tb = br.ReadBytes(nt * 12); var T = new int[nt * 3]; System.Buffer.BlockCopy(tb, 0, T, 0, tb.Length);
                var cont = new int[nmat]; for (int i = 0; i < nmat; i++) cont[i] = br.ReadInt32();
                var mesh = new Mesh { name = kv.Key, indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(V); mesh.SetNormals(N); if (temUV == 1) mesh.SetUVs(0, UV);
                mesh.subMeshCount = nmat; int ini = 0;
                for (int s = 0; s < nmat; s++) { var sub = new int[cont[s] * 3]; System.Array.Copy(T, ini * 3, sub, 0, cont[s] * 3); mesh.SetTriangles(sub, s, false); ini += cont[s]; }
                mesh.RecalculateBounds(); if (temUV == 1) mesh.RecalculateTangents();
                malhas[kv.Key] = mesh; tris += nt;
                string g = kv.Key.StartsWith("ArvF_") ? "_Floresta" : grupoDe.ContainsKey(kv.Key) ? grupoDe[kv.Key] : "Raiz";
                if (!porGrupo.ContainsKey(g)) porGrupo[g] = new List<Mesh>(); porGrupo[g].Add(mesh);
            }
        }
        AssetDatabase.StartAssetEditing();
        try {
            foreach (var kv in porGrupo) {
                string caminho = ASSETS + (kv.Key == "_Floresta" ? "Floresta/Arvores" : "Malhas/" + Limpo(kv.Key)) + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Object>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
                AssetDatabase.CreateAsset(kv.Value[0], caminho); for (int i = 1; i < kv.Value.Count; i++) AssetDatabase.AddObjectToAsset(kv.Value[i], caminho);
            }
        } finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();
        log.AppendLine($"malhas: {malhas.Count}, tris unicos {tris}, assets {porGrupo.Count} ({t0.Elapsed.TotalSeconds:F0}s)");
        // ---------- objetos
        foreach (var r in cena.GetRootGameObjects()) if (r.name == RAIZ) Object.DestroyImmediate(r);
        var raiz = new GameObject(RAIZ); SceneManager.MoveGameObjectToScene(raiz, cena);
        var gos = new Dictionary<string, GameObject>(); var mundo = new Dictionary<string, Matrix4x4>();
        int nMesh = 0, nMC = 0, nCap = 0, nSem = 0, nLote = 0; var semCol = new Dictionary<string, int>();
        var flagsTudo = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.ContributeGI;
        var flagsInst = StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
        foreach (var o in (JArray)J["objetos"]) {
            string modo = (string)o["modo"]; if (modo != "mesh" && modo != "empty") continue;
            string nome = (string)o["n"]; string pai = o["p"] != null && o["p"].Type != JTokenType.Null ? (string)o["p"] : null;
            var mw = (JArray)o["mw"]; var W = new Matrix4x4();
            for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) W[r, c] = (float)mw[r][c];
            var go = new GameObject(nome); Transform tp = raiz.transform; Matrix4x4 Wp = Matrix4x4.identity;
            if (pai != null && gos.ContainsKey(pai)) { tp = gos[pai].transform; Wp = mundo[pai]; }
            go.transform.SetParent(tp, false);
            var L = Wp.inverse * W; go.transform.localPosition = L.GetColumn(3); go.transform.localRotation = L.rotation; go.transform.localScale = L.lossyScale;
            gos[nome] = go; mundo[nome] = W;
            if (modo != "mesh") continue;
            string col = (string)o["col"] ?? ""; string me = (string)o["me"];
            var mesh = malhas[me]; go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); var nomesMat = ((JArray)J["malhas"][me]["mats"]).Select(x => (string)x).ToArray();
            bool vila = col.StartsWith("Vila_");
            mr.sharedMaterials = nomesMat.Select(n => vila && (matsVila.ContainsKey(n) || matsVila.ContainsKey(Limpo(n))) ? (nVilaMat++ >= 0 ? (matsVila.ContainsKey(n) ? matsVila[n] : matsVila[Limpo(n)]) : null) : mats.ContainsKey(n) ? mats[n] : cinza).ToArray(); nMesh++;
            bool unica = usos[me] == 1 && mesh.vertexCount < 300000;
            GameObjectUtility.SetStaticEditorFlags(go, unica ? flagsTudo : flagsInst); if (unica) nLote++;
            // colisao
            var b = mesh.bounds; var esc = go.transform.lossyScale; var tam = Vector3.Scale(b.size, new Vector3(Mathf.Abs(esc.x), Mathf.Abs(esc.y), Mathf.Abs(esc.z)));
            bool veg = Tem(nome, VEG) || Tem(me, VEG) || VEG_COL.Contains(col) || nomesMat.All(n => Tem(n, VEG));
            if (Tem(nome, SEM_COLISAO) || Tem(me, SEM_COLISAO) || nomesMat.All(n => Tem(n, new[] { "agua", "water", "vidro", "glass" }))) { nSem++; semCol[col] = semCol.TryGetValue(col, out var z1) ? z1 + 1 : 1; }
            else if (veg) {
                if (tam.y > 2.5f && Mathf.Max(tam.x, tam.z) > 1.2f) {
                    var cc = go.AddComponent<CapsuleCollider>(); float sx = Mathf.Max(0.01f, Mathf.Abs(esc.x)), sy = Mathf.Max(0.01f, Mathf.Abs(esc.y));
                    cc.center = new Vector3(b.center.x, b.min.y + Mathf.Min(b.size.y, 3.5f / sy) * 0.5f, b.center.z); cc.height = Mathf.Min(b.size.y, 3.5f / sy); cc.radius = 0.3f / sx; nCap++;
                } else { nSem++; semCol[col] = semCol.TryGetValue(col, out var z2) ? z2 + 1 : 1; }
            }
            else if (Mathf.Max(tam.x, tam.y, tam.z) < 0.35f) { nSem++; }
            else { go.AddComponent<MeshCollider>().sharedMesh = mesh; nMC++; }
        }
        log.AppendLine($"objetos: malhas {nMesh} (static batching {nLote}); materiais da Vila reaproveitados {nVilaMat}; MeshCollider {nMC}; capsulas {nCap}; sem colisor {nSem} ({t0.Elapsed.TotalSeconds:F0}s)");
        log.AppendLine("   sem colisor por colecao: " + string.Join(", ", semCol.OrderByDescending(k => k.Value).Take(14).Select(k => k.Key + "=" + k.Value)));
        // ---------- floresta (instancias)
        var F = JObject.Parse(System.IO.File.ReadAllText(PASTA + "floresta.json"));
        var mods = (JArray)F["modelos"]; var mats2 = (JArray)F["matrizes"];
        using (var ms = new System.IO.MemoryStream()) using (var bw = new System.IO.BinaryWriter(ms)) {
            int tot = 0;
            for (int q = 0; q < mats2.Count; q++) { var l = (JArray)mats2[q]; bw.Write(l.Count); foreach (var t in l) { foreach (var x in (JArray)t) bw.Write((float)x); } tot += l.Count; }
            System.IO.File.WriteAllBytes(ASSETS + "Floresta/arvores.bytes", ms.ToArray());
            log.AppendLine($"floresta: {tot} arvores");
        }
        AssetDatabase.ImportAsset(ASSETS + "Floresta/arvores.bytes");
        var fgo = new GameObject("Floresta"); fgo.transform.SetParent(raiz.transform, false);
        var comp = fgo.AddComponent(System.Type.GetType("PipaVerse.FlorestaReelo, Assembly-CSharp"));
        if (comp == null) log.AppendLine("ERRO: componente PipaVerse.FlorestaReelo nao compilado");
        else {
            var so = new SerializedObject(comp);
            so.FindProperty("Matrizes").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(ASSETS + "Floresta/arvores.bytes");
            var pm = so.FindProperty("Modelos"); pm.arraySize = mods.Count;
            for (int q = 0; q < mods.Count; q++) {
                var e = pm.GetArrayElementAtIndex(q); var perto = malhas[(string)mods[q]["perto"]]; var longe = malhas[(string)mods[q]["longe"]];
                e.FindPropertyRelative("Perto").objectReferenceValue = perto; e.FindPropertyRelative("Longe").objectReferenceValue = longe;
                var nm = ((JArray)J["malhas"][(string)mods[q]["perto"]]["mats"]).Select(x => (string)x).ToArray();
                var pmat = e.FindPropertyRelative("Materiais"); pmat.arraySize = nm.Length;
                for (int s = 0; s < nm.Length; s++) pmat.GetArrayElementAtIndex(s).objectReferenceValue = mats.ContainsKey(nm[s]) ? mats[nm[s]] : cinza;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(cena);
        log.AppendLine($"pronto, cena marcada (nao salva) ({t0.Elapsed.TotalSeconds:F0}s)");
        return log.ToString();
    }
}
