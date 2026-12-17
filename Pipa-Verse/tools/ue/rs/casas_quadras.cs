// [07/10/2026] Casas nas quadras novas COM AS ABERTURAS DOS ASSETS (Eduardo: "usar esses assets [Elementos Cenario/Janelas,
// Portas, Vasos de plantas] para as casas e prédios ... nas vilas em todos"). Cada lote (malha_viaria.json "_casas": centro,
// frente para a rua, largura, profundidade) vira: paredes lisas (cor de uma casa da Praça do Vento), janelas AbGLB_janela_casa
// na frente e nos fundos (e nas laterais de sobrados), porta AbGLB_porta_predio ou de loja AbGLB_porta_loja no térreo, vasos
// PlantaGLB_* ao lado da porta, telhado de telha (molde Casa_###_telhado da Praça) ou laje com caixa d'água.
// Feito em lotes (arquivo tools/malha/unity/casas_ini.txt = primeira casa do lote; 0 apaga a raiz). Só fora do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string P = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/"; const int LOTE = 100;
    int ini = int.Parse(System.IO.File.ReadAllText(P + "casas_ini.txt").Trim());
    var J = JObject.Parse(System.IO.File.ReadAllText(P + "malha_viaria.json")); var lotes = (JArray)J["_casas"];
    var cidade = GameObject.Find("ReeloCityBairros");
    var raizT = cidade.transform.Find("CasasQuadrasNovas");
    if (ini == 0 && raizT) { Object.DestroyImmediate(raizT.gameObject); raizT = null; }
    if (!raizT) { raizT = new GameObject("CasasQuadrasNovas").transform; raizT.SetParent(cidade.transform, false); }
    // ---- peças dos assets (pegas de instâncias da Vila)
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
    var VASOS = new[] { Peca("PlantaGLB_dypsis"), Peca("PlantaGLB_yucca_lite"), Peca("PlantaGLB_monstera_lite"), Peca("PlantaGLB_strelitzia_lite") };
    var escVaso = new[] { 0.95f, 1.3f, 2.3f, 0.7f };
    // ---- moldes da Praça: cor das paredes, telhado de telha, caixa d'água
    var praca = cidade.transform.Find("Bairro_Praca");
    var cores = new List<Material>(); var telhados = new List<(Transform t, Vector3 tam)>(); var caixas = new List<Transform>();
    foreach (Transform c in praca) {
        if (!System.Text.RegularExpressions.Regex.IsMatch(c.name, @"^Casa_\d+$")) continue;
        var par = c.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.EndsWith("_paredes")); if (!par) continue;
        if (!cores.Contains(par.sharedMaterials[0])) cores.Add(par.sharedMaterials[0]);
        var tel = c.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.EndsWith("_telhado")); if (tel) telhados.Add((tel.transform, par.bounds.size));
        var cx = c.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.EndsWith("_caixa_dagua")); if (cx) caixas.Add(cx.transform);
    }
    var cubo = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Casa_caixa.asset");
    if (!cubo) { var t = GameObject.CreatePrimitive(PrimitiveType.Cube); cubo = Object.Instantiate(t.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(t);
        var V = cubo.vertices; for (int i = 0; i < V.Length; i++) V[i] += new Vector3(0, 0.5f, 0); cubo.vertices = V; cubo.RecalculateBounds(); cubo.name = "Casa_caixa";
        AssetDatabase.CreateAsset(cubo, "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Casa_caixa.asset"); }
    var laje = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/calcada.mat");
    var rnd = new System.Random(31 + ini);
    float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
    GameObject Poe(string nome, Transform pai, (Mesh m, Material[] mats) pc, Vector3 alvo, Quaternion rot, float esc, bool base_) {
        var g = new GameObject(nome); g.transform.SetParent(pai, true); g.AddComponent<MeshFilter>().sharedMesh = pc.m; g.AddComponent<MeshRenderer>().sharedMaterials = pc.mats;
        g.transform.rotation = rot; g.transform.localScale = Vector3.one * esc;
        var b = pc.m.bounds; var off = base_ ? new Vector3(b.center.x, b.min.y, b.center.z) : b.center;
        g.transform.position = alvo - rot * (off * esc);
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        return g;
    }
    Physics.SyncTransforms();
    int fim = Mathf.Min(lotes.Count, ini + LOTE), nJan = 0, nPor = 0, nVas = 0;
    for (int i = ini; i < fim; i++) {
        var s = (JArray)lotes[i];
        float x = (float)s[0], z = (float)s[1]; var f = new Vector3((float)s[2], 0, (float)s[3]).normalized; float w = (float)s[4], d = (float)s[5];
        var dir = Vector3.Cross(Vector3.up, f);                          // direita de quem olha a fachada de fora... (eixo da largura)
        float y0 = 0.13f; if (Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 120f, ~0, QueryTriggerInteraction.Ignore)) y0 = h.point.y;
        int andares = rnd.NextDouble() < 0.55 ? 1 : rnd.NextDouble() < 0.75 ? 2 : 3; float alt = andares * 3.0f;
        var casa = new GameObject($"Casa_Nova_{i:000}"); casa.transform.SetParent(raizT, false);
        casa.transform.position = new Vector3(x, y0, z); casa.transform.rotation = Quaternion.LookRotation(f);
        // paredes
        var par = new GameObject("Paredes"); par.transform.SetParent(casa.transform, false); par.transform.localScale = new Vector3(w, alt, d);
        par.AddComponent<MeshFilter>().sharedMesh = cubo; par.AddComponent<MeshRenderer>().sharedMaterial = cores[rnd.Next(cores.Count)];
        par.AddComponent<BoxCollider>(); GameObjectUtility.SetStaticEditorFlags(par, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
        var rotFrente = Quaternion.LookRotation(-f); var rotFundo = Quaternion.LookRotation(f);   // a face do asset olha para −Z local
        bool loja = rnd.NextDouble() < 0.3;
        int nj = Mathf.Max(1, Mathf.FloorToInt(w / 2.8f)); float passo = w / nj; int jPorta = nj / 2;
        var c0 = casa.transform.position;
        for (int k = 0; k < andares; k++)
            for (int j = 0; j < nj; j++) {
                float sx = -w / 2 + passo * (j + 0.5f);
                var frente = c0 + f * (d / 2 + 0.03f) + dir * sx; var fundo = c0 - f * (d / 2 + 0.03f) + dir * sx;
                if (k == 0 && j == jPorta) {
                    Poe("Porta", casa.transform, loja ? LOJA : PORTA, frente + Vector3.up * 0.0f, rotFrente, 1.0f, true); nPor++;
                    for (int v = -1; v <= 1; v += 2) if (rnd.NextDouble() < 0.7) { int q = rnd.Next(VASOS.Length); Poe("Vaso", casa.transform, VASOS[q], frente + f * 0.55f + dir * v * 1.1f, Quaternion.Euler(0, R(0, 360), 0), escVaso[q], true); nVas++; }
                } else { Poe("Janela", casa.transform, JAN, frente + Vector3.up * (k * 3f + 1.55f), rotFrente, 1.2f, false); nJan++; }
                Poe("Janela", casa.transform, JAN, fundo + Vector3.up * (k * 3f + 1.55f), rotFundo, 1.2f, false); nJan++;
            }
        if (andares >= 2 && d > 7f)                                       // laterais de sobrado
            for (int k = 0; k < andares; k++) foreach (int sg in new[] { -1, 1 }) {
                var lat = c0 + dir * sg * (w / 2 + 0.03f) + Vector3.up * (k * 3f + 1.55f);
                Poe("Janela", casa.transform, JAN, lat, Quaternion.LookRotation(-dir * sg), 1.2f, false); nJan++;
            }
        // telhado
        if (telhados.Count > 0 && rnd.NextDouble() < 0.6) {
            var mol = telhados[rnd.Next(telhados.Count)];
            var tel = Object.Instantiate(mol.t.gameObject, casa.transform); tel.name = "Telhado";
            tel.transform.localRotation = Quaternion.identity; tel.transform.localScale = new Vector3(w / mol.tam.x, 1, d / mol.tam.z);
            tel.transform.localPosition = Vector3.up * alt; var bt = tel.GetComponent<Renderer>().bounds; tel.transform.position += Vector3.up * (y0 + alt - bt.min.y + 0.0f - 0.02f);
            var mc = tel.GetComponent<MeshCollider>(); if (mc) Object.DestroyImmediate(mc);
        } else {
            var lj = new GameObject("Laje"); lj.transform.SetParent(casa.transform, false); lj.transform.localPosition = Vector3.up * alt; lj.transform.localScale = new Vector3(w + 0.2f, 0.15f, d + 0.2f);
            lj.AddComponent<MeshFilter>().sharedMesh = cubo; lj.AddComponent<MeshRenderer>().sharedMaterial = laje; lj.AddComponent<BoxCollider>();
            if (caixas.Count > 0) { var cx = Object.Instantiate(caixas[rnd.Next(caixas.Count)].gameObject, casa.transform); cx.name = "Caixa_dagua";
                cx.transform.localRotation = Quaternion.identity; cx.transform.localPosition = new Vector3(R(-w / 4, w / 4), alt + 0.15f, R(-d / 4, d / 4)); }
        }
    }
    System.IO.File.WriteAllText(P + "casas_ini.txt", fim < lotes.Count ? fim.ToString() : "FIM");
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cidade.scene);
    return $"casas {ini}..{fim - 1} de {lotes.Count}: janelas {nJan}, portas {nPor}, vasos {nVas}; cores {cores.Count}, telhados {telhados.Count}, caixas {caixas.Count}";
} }
