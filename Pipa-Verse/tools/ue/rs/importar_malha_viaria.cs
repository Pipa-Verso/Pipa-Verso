// [07/10/2026] Importa a malha viária APROVADA (tools/malha/unity/malha_viaria.bin/json, de exportar_malha_unity.py) na cena:
// raiz ReeloCityBairros/MalhaViaria, um objeto por malha, MeshCollider (o carro e o jogador andam nela), materiais únicos para
// TODAS as ruas (mesmo asfalto, mesma calçada, mesmo meio-fio, mesma grama). Assets em Cenario/ReeloCity/MalhaViaria/.
// Só fora do Play. Reexecutar substitui (apaga a raiz MalhaViaria e os assets antigos).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/";
    const string ASSETS = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/";
    const string MATS = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/";
    if (!AssetDatabase.IsValidFolder(ASSETS.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity", "MalhaViaria");
    var J = JObject.Parse(System.IO.File.ReadAllText(PASTA + "malha_viaria.json"));
    Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>(MATS + n + ".mat");
    var principal = new Dictionary<string, Material> {
        { "asfalto", M("Asfalto.002") }, { "calcada", M("calcada") }, { "grama_canteiro", M("Grama_canteiro.001") },
        { "tinta_branca", M("faixa_branca") }, { "tinta_amarela", M("Faixa_amarela") }, { "lote", M("calcada") }, { "muro", M("LN_muro") } };   // 08/10: muro de arrimo das rampas do paredão
    var meiofio = M("Meio_fio.002");
    var faltando = principal.Where(k => k.Value == null).Select(k => k.Key).ToList(); if (meiofio == null) faltando.Add("Meio_fio.002");
    if (faltando.Count > 0) return "ERRO: materiais não encontrados: " + string.Join(", ", faltando);
    var raizCidade = GameObject.Find("ReeloCityBairros"); if (!raizCidade) return "ERRO: sem ReeloCityBairros";
    var velha = raizCidade.transform.Find("MalhaViaria"); if (velha) Object.DestroyImmediate(velha.gameObject);
    var raiz = new GameObject("MalhaViaria"); raiz.transform.SetParent(raizCidade.transform, false);
    var log = new System.Text.StringBuilder(); int nObj = 0; long nTri = 0;
    using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(PASTA + "malha_viaria.bin"))) {
        foreach (var kv in (JObject)J["malhas"]) {
            var info = (JObject)kv.Value; br.BaseStream.Seek((long)info["pos"], System.IO.SeekOrigin.Begin);
            int nv = br.ReadInt32(), ntopo = br.ReadInt32(), npar = br.ReadInt32();
            var vb = br.ReadBytes(nv * 12); var ub = br.ReadBytes(nv * 8);
            var V = new Vector3[nv]; var UV = new Vector2[nv];
            for (int i = 0; i < nv; i++) {
                V[i] = new Vector3(System.BitConverter.ToSingle(vb, i * 12), System.BitConverter.ToSingle(vb, i * 12 + 4), System.BitConverter.ToSingle(vb, i * 12 + 8));
                UV[i] = new Vector2(System.BitConverter.ToSingle(ub, i * 8), System.BitConverter.ToSingle(ub, i * 8 + 4));
            }
            // centro do objeto = centro da caixa (precisão de float longe da origem não é problema aqui: < 1 km)
            var mesh = new Mesh { name = kv.Key, indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(V); mesh.SetUVs(0, UV); mesh.subMeshCount = 2;
            mesh.SetTriangles(Enumerable.Range(0, ntopo * 3).ToArray(), 0, false);
            mesh.SetTriangles(Enumerable.Range(ntopo * 3, npar * 3).ToArray(), 1, false);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
            string caminho = ASSETS + kv.Key + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
            AssetDatabase.CreateAsset(mesh, caminho);
            var go = new GameObject(kv.Key); go.transform.SetParent(raiz.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            string mat = (string)info["mat"]; var mp = principal.ContainsKey(mat) ? principal[mat] : principal["calcada"];
            bool pinta = mat.StartsWith("tinta") || mat == "asfalto";
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { mp, pinta ? mp : meiofio };
            if (mat.StartsWith("tinta")) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            else go.AddComponent<MeshCollider>().sharedMesh = mesh;            // tinta não precisa de colisor (fica 6 mm acima)
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ContributeGI);
            nObj++; nTri += (ntopo + npar);
            log.Append($"{kv.Key} {ntopo + npar} tri; ");
        }
    }
    AssetDatabase.SaveAssets();
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(raizCidade.scene);
    return $"MalhaViaria: {nObj} objetos, {nTri} triângulos. " + log;
} }
