// T13 v2: procura ilhas de malha soltas (flutuando) em cada avatar, na pose idle usada nas fotos. Só leitura. ARG = lista de fichas
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO";
    var sb = new System.Text.StringBuilder();
    var idle = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies").FirstOrDefault(c => c.name == "idle");
    foreach (var nome in "adolescente_no_topo_da_escadaria,morador_da_cidade_21,adolescente_do_campinho,jovem_descolado,malandro_da_praca,morador_da_cidade_22".Split(',')) {
      var ta = Resources.Load<TextAsset>("GeniesNpcs/" + nome); if (!ta) { sb.Append(nome + " sem ficha\n"); continue; }
      var g = MontadorAvatar.Montar(ta.text, "t13_diag", null, false);
      foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
      var an = g.GetComponentInChildren<Animator>(true);
      if (idle) idle.SampleAnimation(an.gameObject, idle.length * 0.37f);
      sb.Append(Ilhas(g, nome));
      Object.DestroyImmediate(g);
    }
    return sb.ToString();
  }
  public static string Ilhas(GameObject g, string nome) {
    var sb = new System.Text.StringBuilder();
    var rs = g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.enabled && r.sharedMesh).ToList();
    var todos = new List<Vector3>(); var dono = new List<int>(); // id de ilha global
    var ilhaInfo = new List<string>(); int idIlha = 0;
    foreach (var r in rs) {
      var m = new Mesh(); r.BakeMesh(m, true); var M = r.transform.localToWorldMatrix; var vs = m.vertices.Select(v => M.MultiplyPoint3x4(v)).ToArray();
      var tri = m.triangles; int n = vs.Length; var pai = Enumerable.Range(0, n).ToArray();
      System.Func<int, int> F = null; F = x => { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; };
      for (int k = 0; k < tri.Length; k += 3) { int a = F(tri[k]), b = F(tri[k + 1]), c = F(tri[k + 2]); pai[b] = a; pai[F(c)] = a; }
      // vértices coincidentes (costuras) também ligam
      var pos = new Dictionary<Vector3Int, int>();
      for (int i = 0; i < n; i++) { var key = Vector3Int.RoundToInt(vs[i] * 10000f); if (pos.TryGetValue(key, out var j)) pai[F(i)] = F(j); else pos[key] = i; }
      var mapa = new Dictionary<int, int>();
      for (int i = 0; i < n; i++) { int raiz = F(i); if (!mapa.TryGetValue(raiz, out var id)) { id = idIlha++; mapa[raiz] = id; ilhaInfo.Add(r.name); } todos.Add(vs[i]); dono.Add(id); }
      Object.DestroyImmediate(m);
    }
    // grade 2 cm
    const float C = 0.02f; var grade = new Dictionary<Vector3Int, List<int>>();
    for (int i = 0; i < todos.Count; i++) { var k = Vector3Int.FloorToInt(todos[i] / C); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(i); }
    var porIlha = new Dictionary<int, List<int>>(); for (int i = 0; i < todos.Count; i++) { if (!porIlha.TryGetValue(dono[i], out var l)) porIlha[dono[i]] = l = new List<int>(); l.Add(i); }
    int soltas = 0;
    foreach (var kv in porIlha) {
      if (kv.Value.Count > 2000) continue; // corpo/roupa grande: não é "bolinha"
      float dmin = 9f;
      foreach (var i in kv.Value) {
        var k0 = Vector3Int.FloorToInt(todos[i] / C);
        for (int dx = -2; dx <= 2; dx++) for (int dy = -2; dy <= 2; dy++) for (int dz = -2; dz <= 2; dz++)
          if (grade.TryGetValue(k0 + new Vector3Int(dx, dy, dz), out var l)) foreach (var j in l) if (dono[j] != kv.Key) { float d = (todos[j] - todos[i]).magnitude; if (d < dmin) dmin = d; }
      }
      if (dmin > 0.005f) { soltas++; var c = kv.Value.Aggregate(Vector3.zero, (s, i) => s + todos[i]) / kv.Value.Count; sb.Append($"   SOLTA {ilhaInfo[kv.Key]} ilha {kv.Key} v={kv.Value.Count} centro={c.ToString("F3")} vão={(dmin > 8 ? ">4cm" : (dmin * 1000).ToString("F0") + " mm")}\n"); }
    }
    return $"{nome}: ilhas={idIlha} soltas={soltas}\n" + sb;
  }
}
