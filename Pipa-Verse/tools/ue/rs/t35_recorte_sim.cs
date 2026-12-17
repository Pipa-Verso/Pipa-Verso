// t35 (12/11/2026) — Coordenador: "Pontas de pilar sobrando sobre o desnível: recorte a cerca até a quina do muro. Cerca não pode ficar no ar."
// Para Guarda_corpos e Guarda_corpos_T15_bordas (Laje Nova): apaga os triângulos cuja coluna (centro xz, com folga de 6 cm em 5 pontos)
// não tem chão até 0,5 m abaixo do FUNDO local da cerca (menor y em 0,5 m em volta), ignorando a própria cerca. Ou seja, a parte da cerca
// que passa da quina do muro sobre o vazio sai; a que está apoiada fica. ARG: simular | aplicar. Backup em t35_cerca/antes/.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  const string ARG = "simular";
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play";
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity");
    if (!cena.isLoaded) cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive);
    Physics.SyncTransforms(); bool aplicar = ARG == "aplicar"; var rel = new List<string>();
    foreach (var nome in new[] { "Guarda_corpos", "Guarda_corpos_T15_bordas" }) {
      var go = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/" + nome); if (!go) { rel.Add("sem " + nome); continue; }
      var t = go.transform; var m = go.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var W = V.Select(v => t.TransformPoint(v)).ToArray();
      var meus = new HashSet<Collider>(go.GetComponentsInChildren<Collider>());
      var cel = new Dictionary<long, float>(); System.Func<int, int, long> K = (a, b) => ((long)a << 32) ^ (uint)b;
      foreach (var w in W) { var k = K(Mathf.FloorToInt(w.x / 0.25f), Mathf.FloorToInt(w.z / 0.25f)); if (!cel.TryGetValue(k, out var y0) || w.y < y0) cel[k] = w.y; }
      System.Func<Vector3, float> Fundo = p => { float mn = 1e9f; int cx = Mathf.FloorToInt(p.x / 0.25f), cz = Mathf.FloorToInt(p.z / 0.25f);
        for (int a = -2; a <= 2; a++) for (int c = -2; c <= 2; c++) if (cel.TryGetValue(K(cx + a, cz + c), out var yy)) mn = Mathf.Min(mn, yy); return mn; };
      var cache = new Dictionary<long, bool>();
      System.Func<Vector3, bool> Apoiado = p => { var k = K(Mathf.RoundToInt(p.x * 20), Mathf.RoundToInt(p.z * 20)); if (cache.TryGetValue(k, out var r)) return r;
        float f = Fundo(p); r = false;
        foreach (var o in new[] { Vector3.zero, new Vector3(0.06f, 0, 0), new Vector3(-0.06f, 0, 0), new Vector3(0, 0, 0.06f), new Vector3(0, 0, -0.06f) }) {
          var q = new Vector3(p.x, f + 0.3f, p.z) + o;
          var hs = Physics.RaycastAll(q, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore).Where(h => !meus.Contains(h.collider)).ToArray();
          if (hs.Length > 0) { r = true; break; } }
        cache[k] = r; return r; };
      int tirados = 0; var grupos = new List<Bounds>(); var subs = new List<List<int>>();
      for (int s = 0; s < m.subMeshCount; s++) { var tri = m.GetTriangles(s); var fica = new List<int>(tri.Length);
        for (int i = 0; i < tri.Length; i += 3) { var c = (W[tri[i]] + W[tri[i + 1]] + W[tri[i + 2]]) / 3f;
          if (!Apoiado(c)) { tirados++; var g = grupos.FindIndex(b => b.SqrDistance(c) < 1f); if (g < 0) grupos.Add(new Bounds(c, Vector3.zero)); else { var b = grupos[g]; b.Encapsulate(c); grupos[g] = b; } continue; }
          fica.Add(tri[i]); fica.Add(tri[i + 1]); fica.Add(tri[i + 2]); }
        subs.Add(fica); }
      rel.Add($"{nome}: {m.triangles.Length / 3} triângulos, sem apoio (saem) {tirados} em {grupos.Count} trechos");
      foreach (var b in grupos.OrderByDescending(b => b.size.x + b.size.z).Take(40)) rel.Add($"   trecho {b.min:F1}..{b.max:F1}");
      if (aplicar && tirados > 0) { for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s, false); m.RecalculateBounds(); EditorUtility.SetDirty(m);
        var mc = go.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; EditorUtility.SetDirty(mc); } }
    }
    if (aplicar) { AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); rel.Add("salvo"); }
    var txt = string.Join("\n", rel); File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/recorte_" + ARG + ".txt", txt);
    return txt.Replace("\n", " | ");
  }
}
