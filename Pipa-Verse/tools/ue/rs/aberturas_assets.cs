// [07/10/2026] Troca janelas/portas PROCEDURAIS dos prédios pelas dos assets (Eduardo: "usar esses assets para as casas e
// prédios, somente os prédios com janelas espelhadas e as torres mais altas não"). Bairro em tools/malha/unity/aberturas_bairro.txt.
// Em cada malha do bairro: submalhas de vidro (Vidro*, Vidro_janela) e caixilho (Esquadria*) e de porta (Porta_*) são separadas em
// peças (triângulos ligados); cada peça vira um asset no mesmo lugar e tamanho (janela AbGLB_janela_casa, porta AbGLB_porta_predio,
// porta de enrolar/loja AbGLB_porta_loja) e os triângulos procedurais saem da malha. Vasos dos assets ao lado das portas de casa.
// Fora: torres (Torre_*), vidro espelhado (Vidro_torre*), vitrines. Desfazer: aberturas_desfazer_<bairro>.json. Só fora do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string P = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/";
    var bairro = System.IO.File.ReadAllText(P + "aberturas_bairro.txt").Trim();
    var cidade = GameObject.Find("ReeloCityBairros"); var raizB = cidade.transform.Find(bairro); if (!raizB) return "sem " + bairro;
    var vila = cidade.transform.Find("Bairro_Vila");
    (Mesh m, Material[] mats) Peca(string mesh) {
        var f = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.sharedMesh && x.sharedMesh.name == mesh);
        if (f) return (f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterials);
        foreach (var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(c => c.GetType().Name == "AberturasInstanciadas")) {
            var so = new SerializedObject(comp); var pp = so.FindProperty("Pecas");
            for (int i = 0; i < pp.arraySize; i++) { var e = pp.GetArrayElementAtIndex(i); var m = e.FindPropertyRelative("Perto").objectReferenceValue as Mesh;
                if (m && m.name == mesh) { var mm = e.FindPropertyRelative("Materiais"); return (m, Enumerable.Range(0, mm.arraySize).Select(k => mm.GetArrayElementAtIndex(k).objectReferenceValue as Material).ToArray()); } } }
        throw new System.Exception("peça não encontrada: " + mesh);
    }
    var JAN = Peca("AbGLB_janela_casa"); var PORTA = Peca("AbGLB_porta_predio"); var LOJA = Peca("AbGLB_porta_loja");
    var VASOS = new[] { Peca("PlantaGLB_dypsis"), Peca("PlantaGLB_yucca_lite"), Peca("PlantaGLB_monstera_lite") }; var escVaso = new[] { 0.95f, 1.3f, 2.3f };
    bool EVidro(string n) => n.StartsWith("Vidro") && !n.StartsWith("Vidro_torre") && !n.StartsWith("Vidro_vitrine");
    bool ECaixilho(string n) => n.StartsWith("Esquadria");
    bool EPorta(string n) => n.StartsWith("Porta_");
    const string A = "Assets/PipaVerse/Cenario/ReeloCity/Aberturas";
    if (!AssetDatabase.IsValidFolder(A)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity", "Aberturas");
    var desfazer = new JObject(); var criados = new JArray(); int nJ = 0, nP = 0, nV = 0, nMalhas = 0;
    var rnd = new System.Random(5);
    GameObject Poe(string nome, Transform pai, (Mesh m, Material[] mats) pc, Vector3 alvo, Quaternion rot, Vector3 esc, bool base_) {
        var g = new GameObject(nome); g.transform.SetParent(pai, true); g.AddComponent<MeshFilter>().sharedMesh = pc.m; g.AddComponent<MeshRenderer>().sharedMaterials = pc.mats;
        g.transform.rotation = rot; g.transform.localScale = esc;
        var b = pc.m.bounds; var off = base_ ? new Vector3(b.center.x, b.min.y, b.center.z) : b.center;
        g.transform.position = alvo - rot * Vector3.Scale(off, esc);
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic); criados.Add(Cam(g.transform)); return g;
    }
    AssetDatabase.StartAssetEditing();
    try {
        foreach (var mr in raizB.GetComponentsInChildren<MeshRenderer>(true).ToList()) {
            if (Cam(mr.transform).Contains("/Torre_")) continue;
            var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
            var mats = mr.sharedMaterials; var mesh = mf.sharedMesh; if (mats.Length != mesh.subMeshCount) continue;
            var alvo = Enumerable.Range(0, mats.Length).Where(s => mats[s] && (EVidro(mats[s].name) || ECaixilho(mats[s].name) || EPorta(mats[s].name))).ToList();
            if (alvo.Count == 0 || mats.Any(m => m && m.name.StartsWith("Vidro_torre"))) continue;
            var W = mr.transform.localToWorldMatrix; var V = mesh.vertices; var Vw = V.Select(v => W.MultiplyPoint3x4(v)).ToArray();
            var centroPredio = mr.bounds.center;
            // peças: vidro+caixilho juntos (janela), porta à parte
            foreach (var grupo in new[] { "janela", "porta" }) {
                var subs = alvo.Where(s => grupo == "porta" ? EPorta(mats[s].name) : !EPorta(mats[s].name)).ToList(); if (subs.Count == 0) continue;
                var tris = new List<int>(); var subDe = new List<int>(); foreach (var s in subs) { var T = mesh.GetTriangles(s); tris.AddRange(T); for (int q = 0; q < T.Length / 3; q++) subDe.Add(s); }
                // solda por posição + união
                var chave = new Dictionary<Vector3Int, int>(); var id = new int[V.Length];
                for (int i = 0; i < V.Length; i++) { var k = Vector3Int.RoundToInt(Vw[i] * 50f); if (!chave.TryGetValue(k, out var c)) { c = chave.Count; chave[k] = c; } id[i] = c; }
                var pai = Enumerable.Range(0, chave.Count).ToArray(); int Raiz(int a) { while (pai[a] != a) a = pai[a] = pai[pai[a]]; return a; }
                for (int k = 0; k < tris.Count; k += 3) { int a = Raiz(id[tris[k]]); pai[Raiz(id[tris[k + 1]])] = a; pai[Raiz(id[tris[k + 2]])] = a; }
                foreach (var comp in Enumerable.Range(0, tris.Count / 3).GroupBy(t => Raiz(id[tris[t * 3]]))) {
                    var pts = comp.SelectMany(t => new[] { Vw[tris[t * 3]], Vw[tris[t * 3 + 1]], Vw[tris[t * 3 + 2]] }).ToList();
                    var bb = new Bounds(pts[0], Vector3.zero); foreach (var p in pts) bb.Encapsulate(p);
                    // normal: eixo horizontal de maior área, sentido para fora do prédio
                    float ax = 0, az = 0;
                    foreach (var t in comp) { var n = Vector3.Cross(Vw[tris[t * 3 + 1]] - Vw[tris[t * 3]], Vw[tris[t * 3 + 2]] - Vw[tris[t * 3]]); ax += Mathf.Abs(n.x); az += Mathf.Abs(n.z); }
                    Vector3 nrm = ax > az ? new Vector3(Mathf.Sign(bb.center.x - centroPredio.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(bb.center.z - centroPredio.z));
                    float larg = ax > az ? bb.size.z : bb.size.x, alt = bb.size.y;
                    if (larg < 0.4f || alt < 0.4f || larg > 6f) continue;
                    var face = bb.center + nrm * (Vector3.Dot(bb.extents, new Vector3(Mathf.Abs(nrm.x), 0, Mathf.Abs(nrm.z))) + 0.02f);
                    var rot = Quaternion.LookRotation(-nrm);
                    if (grupo == "janela") {
                        var b = JAN.m.bounds; float sx = larg / b.size.x, sy = alt / b.size.y;
                        Poe("Janela_asset", mr.transform, JAN, face, rot, new Vector3(sx, sy, Mathf.Min(sx, sy)), false); nJ++;
                    } else {
                        bool loja = comp.Any(t => mats[subDe[t]].name.Contains("enrolar")) || bb.size.x > 2.4f || bb.size.z > 2.4f || mr.name.Contains("lojas");
                        var pc = loja ? LOJA : PORTA; var b = pc.m.bounds; float sx = Mathf.Max(larg, 1.1f) / b.size.x, sy = Mathf.Max(alt, 2.1f) / b.size.y;
                        var piso = new Vector3(face.x, bb.min.y, face.z);
                        Poe("Porta_asset", mr.transform, pc, piso, rot, new Vector3(sx, sy, Mathf.Min(sx, sy)), true); nP++;
                        if (!loja && bairro != "Bairro_Centro") for (int v = -1; v <= 1; v += 2) if (rnd.NextDouble() < 0.7) {
                            int q = rnd.Next(VASOS.Length); var lado = Vector3.Cross(Vector3.up, nrm);
                            Poe("Vaso_asset", mr.transform, VASOS[q], piso + nrm * 0.55f + lado * v * (larg / 2 + 0.6f), Quaternion.Euler(0, rnd.Next(360), 0), Vector3.one * escVaso[q], true); nV++; }
                    }
                }
            }
            // tira as submalhas procedurais (vidro, caixilho e porta) da malha
            var nova = Object.Instantiate(mesh); nova.name = mesh.name + "_semAbert";
            foreach (var s in alvo) nova.SetTriangles(new int[0], s);
            var arq = A + "/" + System.Text.RegularExpressions.Regex.Replace(Cam(mr.transform).Replace("ReeloCityBairros/", ""), @"[^\w\-]", "_") + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nova, arq);
            desfazer[Cam(mr.transform)] = AssetDatabase.GetAssetPath(mesh) + "#" + mesh.name;
            mf.sharedMesh = nova; var mc = mr.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = nova; nMalhas++;
        }
    } finally { AssetDatabase.StopAssetEditing(); }
    System.IO.File.WriteAllText(P + "aberturas_desfazer_" + bairro + ".json", new JObject { ["malhas"] = desfazer, ["criados"] = criados }.ToString());
    AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cidade.scene);
    return $"{bairro}: malhas {nMalhas}, janelas {nJ}, portas {nP}, vasos {nV}";
}
static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
