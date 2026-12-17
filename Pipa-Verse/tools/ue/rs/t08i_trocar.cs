// T08 integração 22/10 (aprovado pelo Eduardo 08h) — PASSO 2: troca as 1172 plantas low poly pelos prefabs novos e SALVA a cena.
// Mesmo pai, mesmo nome, mesma ordem, mesmo giro e escala; pé no chão medido por raio (ignorando plantas/árvores);
// mesmas flags de static e layer das antigas (não eram BatchingStatic, nem tinham colisor -> idem nas novas).
// Substituído = APAGADO: o GameObject antigo é destruído.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const string RAIZ = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/";
  const string DEST = "Assets/PipaVerse/Cenario/PlantasPraca";
  static readonly Dictionary<string, string> NOVO = new Dictionary<string, string> {
    { "LIB_Flores_2", "Vinca_vermelha" }, { "Vegetacao", "Vinca_rosa" }, { "LIB_Flores_3", "Vinca_branca" },
    { "LIB_Arbusto_A", "Arbusto_A" }, { "LIB_Arbusto_B", "Arbusto_A" }, { "LIB_Arbusto_B.001", "Arbusto_B" }, { "Bosque", "Arbusto_B" } };
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    var CI = CultureInfo.InvariantCulture;
    var prefabs = NOVO.Values.Distinct().ToDictionary(n => n, n => AssetDatabase.LoadAssetAtPath<GameObject>(DEST + "/" + n + ".prefab"));
    if (prefabs.Values.Any(p => p == null)) return "ERRO: prefab faltando";
    var linhas = File.ReadAllLines(RAIZ + "antes/plantas_lowpoly_posicoes.csv").Skip(1).Select(l => l.Split(';')).ToList();
    var porCaminho = new Dictionary<string, GameObject>();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var c = Cam(t); if (!porCaminho.ContainsKey(c)) porCaminho[c] = t.gameObject; }
    // fase 1: medir tudo antes de mexer (os raios não podem ver as plantas já trocadas)
    var plano = new List<(GameObject go, string tipo, float chao, string caso)>(); int falta = 0; var erros = new List<string>();
    var offs = new[] { new Vector3(0.12f, 0, 0), new Vector3(-0.12f, 0, 0), new Vector3(0, 0, 0.12f), new Vector3(0, 0, -0.12f) };
    foreach (var c in linhas) {
      if (!porCaminho.TryGetValue(c[7], out var go)) { falta++; erros.Add("nao achei " + c[7]); continue; }
      var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>();
      if (!mf || !mr || !mf.sharedMesh || mf.sharedMesh.name != c[0]) { falta++; erros.Add("malha diferente " + c[7]); continue; }
      var extras = go.GetComponents<Component>().Where(k => !(k is Transform) && !(k is MeshFilter) && !(k is MeshRenderer)).ToList();
      if (extras.Count > 0 || go.transform.childCount > 0) { falta++; erros.Add("tem componente/filho " + c[7]); continue; }
      float baseAnt = mr.bounds.min.y; var p = go.transform.position;
      float? H(Vector3 off) {
        var o = new Vector3(p.x, baseAnt + 1.0f, p.z) + off;
        foreach (var h in Physics.RaycastAll(o, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
          if (!Planta(h.collider.transform)) return h.point.y;
        return null; }
      var c0 = H(Vector3.zero); var lados = offs.Select(H).Where(v => v.HasValue).Select(v => v.Value).ToList();
      if (!c0.HasValue) { plano.Add((go, c[0], baseAnt, "sem_chao_mantido")); continue; }
      float chao = c0.Value; string caso = "plano";
      if (lados.Count > 0 && lados.Max() - chao > 0.03f) { chao = lados.Max(); caso = "borda_degrau"; }
      plano.Add((go, c[0], chao, caso)); }
    // fase 2: trocar
    var cont = new Dictionary<string, int>(); var casos = new Dictionary<string, int>(); var dif = new List<float>(); int ok = 0;
    foreach (var (go, tipo, chao, caso) in plano) {
      var tr = go.transform; var pai = tr.parent; int idx = tr.GetSiblingIndex(); var flags = GameObjectUtility.GetStaticEditorFlags(go);
      float baseAnt = go.GetComponent<MeshRenderer>().bounds.min.y;
      var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[NOVO[tipo]], go.scene);
      inst.transform.SetParent(pai, false); inst.transform.SetSiblingIndex(idx); inst.name = go.name; inst.layer = go.layer; inst.SetActive(go.activeSelf);
      inst.transform.localScale = tr.localScale; inst.transform.rotation = tr.rotation;
      inst.transform.position = new Vector3(tr.position.x, chao - 0.005f, tr.position.z);
      foreach (var t in inst.GetComponentsInChildren<Transform>(true)) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags); t.gameObject.layer = go.layer; }
      Object.DestroyImmediate(go);
      ok++; cont.TryGetValue(tipo + "->" + NOVO[tipo], out var q); cont[tipo + "->" + NOVO[tipo]] = q + 1;
      casos.TryGetValue(caso, out var q2); casos[caso] = q2 + 1; dif.Add(chao - baseAnt); }
    // conferência: nenhuma malha antiga sobrou na cena
    var antigas = new HashSet<string>(NOVO.Keys); int sobra = 0;
    foreach (var m in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (m.sharedMesh && antigas.Contains(m.sharedMesh.name)) sobra++;
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    dif.Sort();
    return "trocados=" + ok + " falta=" + falta + " sobraAntigas=" + sobra + " salvo=" + salvo + " cena=" + cena.path + "\n" + string.Join(" | ", cont.Select(k => k.Key + "=" + k.Value)) +
      "\ncasos: " + string.Join(" | ", casos.Select(k => k.Key + "=" + k.Value)) +
      "\n(chão novo - base antiga) m: min=" + dif.First().ToString("F3", CI) + " p5=" + dif[dif.Count / 20].ToString("F3", CI) + " med=" + dif[dif.Count / 2].ToString("F3", CI) + " p95=" + dif[dif.Count * 19 / 20].ToString("F3", CI) + " max=" + dif.Last().ToString("F3", CI) +
      "\n" + string.Join("\n", erros.Take(20));
  }
  static bool Planta(Transform t) { for (; t; t = t.parent) { var n = t.name; if (n.StartsWith("Arbusto") || n.StartsWith("Jardineira_planta") || n.Contains("Arvore") || n.Contains("Palmeira") || n.StartsWith("LIB_") || n.StartsWith("Vinca_")) return true; } return false; }
  static string Cam(Transform t) { var l = new List<string>(); for (; t; t = t.parent) l.Insert(0, t.name); return string.Join("/", l); }
}
