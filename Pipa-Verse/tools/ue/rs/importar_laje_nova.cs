// [05/10/2026] Laje Nova corrigida -> Unity (ordem do Eduardo: "Leve direto para o unity"). Le tools/uniao/unity/laje_nova.bin/json
// (tools/laje_nova/exportar_laje_nova_unity.py) e TROCA so os filhos de ReeloCityBairros/Bairro_LajeNova, com as mesmas regras de
// material e colisao do importar_reelo.cs. Malhas em assets NOVOS (Malhas/LajeNova_v2_*.asset); nenhum asset antigo e apagado,
// porque outros bairros podem dividir malha com eles. Backup da cena antes. Roda: bash tools/rs.sh importar_laje_nova.cs 1200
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
        if (cena.isDirty) return "ERRO: a cena tem alteracoes nao salvas (de outra sessao?) - nao mexo";
        var log = new System.Text.StringBuilder(); var t0 = System.Diagnostics.Stopwatch.StartNew();
        GameObject raizC = null; foreach (var r in cena.GetRootGameObjects()) if (r.name == RAIZ) raizC = r;
        if (raizC == null) return "ERRO: sem " + RAIZ;
        var bairro = raizC.transform.Find("Bairro_LajeNova"); if (bairro == null) return "ERRO: sem ReeloCityBairros/Bairro_LajeNova";
        System.IO.Directory.CreateDirectory("Backups/cena_antes_laje_nova_0610");
        System.IO.File.Copy(cena.path, "Backups/cena_antes_laje_nova_0610/ReeloCity.unity", true);
        var J = JObject.Parse(System.IO.File.ReadAllText(PASTA + "laje_nova.json"));
        AssetDatabase.Refresh();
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
        // ---------- malhas (um .asset por colecao; floresta a parte)
        var malhas = new Dictionary<string, Mesh>(); var grupoDe = new Dictionary<string, string>(); var usos = new Dictionary<string, int>();
        foreach (var o in (JArray)J["objetos"]) if ((string)o["modo"] == "mesh") {
            var me = (string)o["me"]; if (!grupoDe.ContainsKey(me)) grupoDe[me] = (string)o["col"] ?? "Raiz";
            usos[me] = usos.TryGetValue(me, out var u) ? u + 1 : 1;
        }
        var porGrupo = new Dictionary<string, List<Mesh>>(); long tris = 0;
        using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(PASTA + "laje_nova.bin"))) {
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
                string caminho = ASSETS + "Malhas/LajeNova_v2_" + Limpo(kv.Key) + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Object>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
                AssetDatabase.CreateAsset(kv.Value[0], caminho); for (int i = 1; i < kv.Value.Count; i++) AssetDatabase.AddObjectToAsset(kv.Value[i], caminho);
            }
        } finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();
        log.AppendLine($"malhas: {malhas.Count}, tris unicos {tris}, assets {porGrupo.Count} ({t0.Elapsed.TotalSeconds:F0}s)");
        int antes = bairro.GetComponentsInChildren<Transform>(true).Length - 1;
        var antigos = new List<string>(); foreach (var t in bairro.GetComponentsInChildren<Transform>(true)) if (t != bairro) antigos.Add(t.name);
        for (int i = bairro.childCount - 1; i >= 0; i--) Object.DestroyImmediate(bairro.GetChild(i).gameObject);
        var gos = new Dictionary<string, GameObject>(); var mundo = new Dictionary<string, Matrix4x4>();
        gos["Bairro_LajeNova"] = bairro.gameObject; mundo["Bairro_LajeNova"] = bairro.localToWorldMatrix;
        int nMesh = 0, nMC = 0, nCap = 0, nSem = 0, nLote = 0;
        var flagsTudo = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.ContributeGI;
        var flagsInst = StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
        var mw0 = (JArray)((JArray)J["objetos"])[0]["mw"]; var pos0 = new Vector3((float)mw0[0][3], (float)mw0[1][3], (float)mw0[2][3]);
        log.AppendLine($"Bairro_LajeNova no Unity {bairro.position} x Blender {pos0}");
        var nomesNovos = new HashSet<string>();
        foreach (var o in (JArray)J["objetos"]) {
            string modo = (string)o["modo"]; string nome = (string)o["n"]; if (nome == "Bairro_LajeNova") continue;
            if (modo != "mesh" && modo != "empty") continue;
            string pai = o["p"] != null && o["p"].Type != JTokenType.Null ? (string)o["p"] : "Bairro_LajeNova";
            var mw = (JArray)o["mw"]; var W = new Matrix4x4();
            for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) W[r, c] = (float)mw[r][c];
            var go = new GameObject(nome); nomesNovos.Add(nome);
            var tp = gos.ContainsKey(pai) ? gos[pai].transform : bairro; var Wp = gos.ContainsKey(pai) ? mundo[pai] : mundo["Bairro_LajeNova"];
            go.transform.SetParent(tp, false);
            var L = Wp.inverse * W; go.transform.localPosition = L.GetColumn(3); go.transform.localRotation = L.rotation; go.transform.localScale = L.lossyScale;
            gos[nome] = go; mundo[nome] = W;
            if (modo != "mesh") continue;
            string me = (string)o["me"];
            var mesh = malhas[me]; go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); var nomesMat = ((JArray)J["malhas"][me]["mats"]).Select(x => (string)x).ToArray();
            mr.sharedMaterials = nomesMat.Select(n => mats.ContainsKey(n) ? mats[n] : cinza).ToArray(); nMesh++;
            bool unica = usos[me] == 1 && mesh.vertexCount < 300000;
            GameObjectUtility.SetStaticEditorFlags(go, unica ? flagsTudo : flagsInst); if (unica) nLote++;
            var b = mesh.bounds; var esc = go.transform.lossyScale; var tam = Vector3.Scale(b.size, new Vector3(Mathf.Abs(esc.x), Mathf.Abs(esc.y), Mathf.Abs(esc.z)));
            bool veg = Tem(nome, VEG) || Tem(me, VEG) || nomesMat.All(n => Tem(n, VEG));
            if (Tem(nome, SEM_COLISAO) || Tem(me, SEM_COLISAO) || nomesMat.All(n => Tem(n, new[] { "agua", "water", "vidro", "glass", "cabo" }))) nSem++;
            else if (veg) {
                if (tam.y > 2.5f && Mathf.Max(tam.x, tam.z) > 1.2f) {
                    var cc = go.AddComponent<CapsuleCollider>(); float sx = Mathf.Max(0.01f, Mathf.Abs(esc.x)), sy = Mathf.Max(0.01f, Mathf.Abs(esc.y));
                    cc.center = new Vector3(b.center.x, b.min.y + Mathf.Min(b.size.y, 3.5f / sy) * 0.5f, b.center.z); cc.height = Mathf.Min(b.size.y, 3.5f / sy); cc.radius = 0.3f / sx; nCap++;
                } else nSem++;
            }
            else if (Mathf.Max(tam.x, tam.y, tam.z) < 0.35f) nSem++;
            else { go.AddComponent<MeshCollider>().sharedMesh = mesh; nMC++; }
        }
        int depois = bairro.GetComponentsInChildren<Transform>(true).Length - 1;
        var sumiram = antigos.Where(n => !nomesNovos.Contains(n)).Distinct().ToList();
        log.AppendLine($"Bairro_LajeNova: {antes} objetos antes -> {depois} agora; malhas {nMesh} (static batching {nLote}); MeshCollider {nMC}; capsulas {nCap}; sem colisor {nSem}");
        log.AppendLine($"nomes que existiam e nao voltaram ({sumiram.Count}): " + string.Join(", ", sumiram.Take(40)));
        EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        log.AppendLine($"cena salva ({t0.Elapsed.TotalSeconds:F0}s); backup em Backups/cena_antes_laje_nova_0610");
        return log.ToString();
    }
}
