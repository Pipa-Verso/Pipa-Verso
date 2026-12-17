// 17/10/2026 (aprovado pelo Eduardo): pipas realistas na Reelo Pipas + LEI "apagar o antigo".
// 1) recorta do modelo da loja os triângulos das pipas lisas antigas (vértices exportados do Blender), malhas novas em Models/Cortadas;
// 2) placa sem LOD1/LOD2 (as dizimadas ainda tinham a pipa antiga): apaga e deixa só a LOD0;
// 3) põe as 25 pipas realistas (PipaDecorativa) nos lugares aprovados no Blender;
// 4) APAGA as pipas de cenário antigas que estavam só desligadas (Hall, oficina, quartos). Fora do Play.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string F = "D:/Pipa Verse/Pipa-Verse/tools/fachadas/unity/";
  static long K(Vector3 p, int dx = 0, int dy = 0, int dz = 0) { long x = Mathf.RoundToInt(p.x * 1000) + dx, y = Mathf.RoundToInt(p.y * 1000) + dy, z = Mathf.RoundToInt(p.z * 1000) + dz; return (x * 73856093L) ^ (y * 19349663L) ^ (z * 83492791L); }
  static HashSet<long> chaves = new HashSet<long>();
  static bool Tem(Vector3 p) { for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) for (int c = -2; c <= 2; c++) if (chaves.Contains(K(p, a, b, c))) return true; return false; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não mexo";
    var sb = new StringBuilder();
    foreach (JArray t in JArray.Parse(System.IO.File.ReadAllText(F + "pipas_antigas_vertices.json"))) foreach (JArray v in t) chaves.Add(K(new Vector3((float)v[0], (float)v[1], (float)v[2])));
    var loja = GameObject.Find("PF_Shop_ReeloPipas"); if (!loja) return "sem PF_Shop_ReeloPipas";
    if (PrefabUtility.IsPartOfPrefabInstance(loja)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(loja), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    // 2) placa: só a LOD0
    foreach (var lg in loja.GetComponentsInChildren<LODGroup>(true)) {
      var lods = lg.GetLODs(); if (lods.Length < 2) continue;
      foreach (var l in lods.Skip(1)) foreach (var r in l.renderers) if (r && !lods[0].renderers.Contains(r)) { sb.AppendLine("apagada " + r.name); Object.DestroyImmediate(r.gameObject); }
      lg.SetLODs(new[] { new LOD(0.004f, lods[0].renderers) }); lg.RecalculateBounds(); }
    // 1) recorte
    var pasta = "Assets/PipaVerse/Environment/Shops/ReeloPipas/Models/Cortadas"; if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder("Assets/PipaVerse/Environment/Shops/ReeloPipas/Models", "Cortadas");
    foreach (var mf in loja.GetComponentsInChildren<MeshFilter>(true)) {
      var m = mf.sharedMesh; if (!m) continue; var vs = m.vertices; var w = mf.transform.localToWorldMatrix;
      var dentro = new bool[vs.Length]; for (int i = 0; i < vs.Length; i++) dentro[i] = Tem(w.MultiplyPoint3x4(vs[i]));
      int tirados = 0; var subs = new List<int[]>();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); var fica = new List<int>(tr.Length);
        for (int i = 0; i < tr.Length; i += 3) { if (dentro[tr[i]] && dentro[tr[i + 1]] && dentro[tr[i + 2]]) { tirados++; continue; } fica.Add(tr[i]); fica.Add(tr[i + 1]); fica.Add(tr[i + 2]); }
        subs.Add(fica.ToArray()); }
      if (tirados == 0) continue;
      var nm = Object.Instantiate(m); nm.name = m.name + "_semPipasAntigas";
      for (int s = 0; s < subs.Count; s++) nm.SetTriangles(subs[s], s);
      nm.RecalculateBounds();
      var cam = $"{pasta}/{nm.name}.asset"; AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(nm, cam);
      mf.sharedMesh = nm; var mc = mf.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == m) mc.sharedMesh = nm;
      sb.AppendLine($"{mf.name}: {tirados} triângulos das pipas antigas recortados"); }
    // 3) pipas realistas aprovadas
    var velho = loja.transform.Find("Pipas_Realistas"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var grupo = new GameObject("Pipas_Realistas"); grupo.transform.SetParent(loja.transform, true);
    int n = 0;
    foreach (JObject p in JArray.Parse(System.IO.File.ReadAllText(F + "pipas_loja_realista.json"))) {
      var pos = new Vector3((float)p["pos"][0], (float)p["pos"][2], (float)p["pos"][1]);
      var fr = new Vector3((float)p["frente"][0], (float)p["frente"][2], (float)p["frente"][1]);
      var g = new GameObject("PipaRealista_" + (string)p["nome"]); g.transform.SetParent(grupo.transform, true);
      g.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(fr, Vector3.up));
      var d = g.AddComponent<PipaVerse.PipaDecorativa>();
      Color C(JToken a) => new Color((float)a[0], (float)a[1], (float)a[2]).gamma;   // Blender guarda cor linear
      d.cima = C(p["cima"]); d.baixo = C(p["baixo"]); d.altura = (float)p["altura"];
      float rab = (float)p["rabiola"]; d.comRabiola = rab > 0.01f;
      if (d.comRabiola) { d.escalaRabiola = Mathf.Clamp(rab / (2f * d.altura / 0.608f), 0.05f, 1f); d.coresRabiola = ((JArray)p["cores_rabiola"]).Select(C).ToArray(); }
      n++; }
    sb.AppendLine($"pipas realistas na loja: {n}");
    // 4) apagar as pipas de cenário antigas (estavam desligadas)
    var nomes = new System.Text.RegularExpressions.Regex(@"^(Pipa_(Leste|Oeste)_\d+|OF_pipa_parede_\d|OF_rabiola_\d|Pipa_Parede)$");
    int ap = 0;
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t && nomes.IsMatch(t.name) && !t.gameObject.activeSelf).ToList()) {
      if (!t) continue;
      if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
      Object.DestroyImmediate(t.gameObject); ap++; }
    sb.AppendLine($"pipas de cenário antigas apagadas: {ap}");
    AssetDatabase.SaveAssets();
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    return sb.ToString(); } }
