// [18/10/2026] Fundo do lago (APROVADO no Lago_Reelo.blend): pedras, seixos, fita-d'água e elódea. Lê tools/uniao/unity/fundo_lago.bin/json
// (tools/lago/exportar_fundo.py). Cria "Fundo_lago" ao lado do Chao_lago na cena (cada pedra/touceira é um objeto), malhas em
// Assets/PipaVerse/Cenario/ReeloCity/Malhas/FundoLago.asset, materiais Pedra_submersa (cópia do Pedra_rocha com lodo) e Folha_aquatica
// (PipaVerse/PlantaAquatica, com balanço). Pedras grandes com MeshCollider (o mergulho apoia nelas); seixos e plantas sem colisor;
// plantas sem sombra própria e somem de longe (LODGroup). Reaplicar apaga o Fundo_lago anterior. Só fora do Play. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/uniao/unity/";
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        AssetDatabase.Refresh(); var log = new System.Text.StringBuilder();
        // materiais
        var shP = Shader.Find("PipaVerse/PlantaAquatica"); if (shP == null) return "ERRO: shader PipaVerse/PlantaAquatica não compilou";
        string mf = "Assets/PipaVerse/Agua/Folha_aquatica.mat"; var folha = AssetDatabase.LoadAssetAtPath<Material>(mf);
        if (folha == null) { folha = new Material(shP) { name = "Folha_aquatica" }; AssetDatabase.CreateAsset(folha, mf); }
        folha.shader = shP; folha.enableInstancing = true;
        string mpOrig = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Pedra_rocha.mat", mps = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Pedra_submersa.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(mps) == null) AssetDatabase.CopyAsset(mpOrig, mps);
        var pedra = AssetDatabase.LoadAssetAtPath<Material>(mps); pedra.SetColor("_BaseColor", new Color(0.62f, 0.74f, 0.52f, 1f)); pedra.enableInstancing = true;
        EditorUtility.SetDirty(pedra); EditorUtility.SetDirty(folha);
        // malhas
        var js = JObject.Parse(System.IO.File.ReadAllText(PASTA + "fundo_lago.json"));
        var malhas = new Dictionary<string, Mesh>(); var matDe = new Dictionary<string, string>();
        using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(PASTA + "fundo_lago.bin"))) {
            foreach (var kv in (JObject)js["malhas"]) {
                br.BaseStream.Seek((long)kv.Value["pos"], System.IO.SeekOrigin.Begin);
                int nv = br.ReadInt32(), nt = br.ReadInt32(), nmat = br.ReadInt32(), fl = br.ReadInt32();
                bool uv = (fl & 1) != 0, cor = (fl & 2) != 0; int st = cor ? 48 : 32;
                var buf = br.ReadBytes(nv * st); var V = new Vector3[nv]; var N = new Vector3[nv]; var UV = new Vector2[nv]; var C = cor ? new Color[nv] : null;
                for (int i = 0, p = 0; i < nv; i++, p += st) {
                    V[i] = new Vector3(System.BitConverter.ToSingle(buf, p), System.BitConverter.ToSingle(buf, p + 4), System.BitConverter.ToSingle(buf, p + 8));
                    N[i] = new Vector3(System.BitConverter.ToSingle(buf, p + 12), System.BitConverter.ToSingle(buf, p + 16), System.BitConverter.ToSingle(buf, p + 20));
                    UV[i] = new Vector2(System.BitConverter.ToSingle(buf, p + 24), System.BitConverter.ToSingle(buf, p + 28));
                    if (cor) C[i] = new Color(System.BitConverter.ToSingle(buf, p + 32), System.BitConverter.ToSingle(buf, p + 36), System.BitConverter.ToSingle(buf, p + 40), 1f);
                }
                var tb = br.ReadBytes(nt * 12); var T = new int[nt * 3]; System.Buffer.BlockCopy(tb, 0, T, 0, tb.Length);
                var m = new Mesh { name = kv.Key, indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(V); m.SetNormals(N); if (uv) m.SetUVs(0, UV); if (cor) m.SetColors(C);
                m.SetTriangles(T, 0, true); if (uv) m.RecalculateTangents();
                malhas[kv.Key] = m; matDe[kv.Key] = (string)kv.Value["mat"];
            }
        }
        string arq = "Assets/PipaVerse/Cenario/ReeloCity/Malhas/FundoLago.asset";
        if (AssetDatabase.LoadAssetAtPath<Object>(arq) != null) AssetDatabase.DeleteAsset(arq);
        var lista = malhas.Values.ToList(); AssetDatabase.CreateAsset(lista[0], arq); for (int i = 1; i < lista.Count; i++) AssetDatabase.AddObjectToAsset(lista[i], arq);
        AssetDatabase.SaveAssets();
        // cena
        var cena = EditorSceneManager.GetActiveScene();
        var chao = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Chao_lago");
        if (chao == null) return "ERRO: Chao_lago não está na cena aberta (" + cena.name + ")";
        var paiLago = chao.parent;
        foreach (var velho in paiLago.Cast<Transform>().Where(x => x.name == "Fundo_lago").ToList()) { Object.DestroyImmediate(velho.gameObject); log.Append("Fundo_lago antigo apagado; "); }
        var raiz = new GameObject("Fundo_lago"); raiz.transform.SetParent(paiLago, false);
        var grupos = new Dictionary<string, Transform>();
        int nCol = 0, nPl = 0, nPe = 0;
        foreach (JObject o in (JArray)js["objetos"]) {
            string col = (string)o["col"];
            if (!grupos.TryGetValue(col, out var g)) { var gg = new GameObject(col); gg.transform.SetParent(raiz.transform, false); grupos[col] = g = gg.transform; }
            var go = new GameObject((string)o["n"]); go.transform.SetParent(g, false);
            var p = (JArray)o["p"]; var r = (JArray)o["r"]; var s = (JArray)o["s"];
            go.transform.position = new Vector3((float)p[0], (float)p[1], (float)p[2]);
            go.transform.rotation = new Quaternion((float)r[0], (float)r[1], (float)r[2], (float)r[3]);
            go.transform.localScale = new Vector3((float)s[0], (float)s[1], (float)s[2]);
            var me = malhas[(string)o["me"]]; bool planta = matDe[(string)o["me"]] == "Folha_aquatica";
            go.AddComponent<MeshFilter>().sharedMesh = me;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = planta ? folha : pedra;
            if (planta) {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                var lg = go.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(0.012f, new Renderer[] { mr }) }); lg.RecalculateBounds();
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic); nPl++;
            } else {
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ContributeGI);
                if (go.name.StartsWith("Pedra_fundo") && go.transform.lossyScale.x > 0.2f) { go.AddComponent<MeshCollider>().sharedMesh = me; nCol++; }
                else { var lg = go.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(0.006f, new Renderer[] { mr }) }); lg.RecalculateBounds(); }
                nPe++;
            }
        }
        EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        log.Append($"Fundo_lago em {paiLago.name}: {nPe} pedras/seixos ({nCol} com colisor), {nPl} plantas, {malhas.Count} malhas; cena {cena.name} salva");
        return log.ToString();
    }
}
