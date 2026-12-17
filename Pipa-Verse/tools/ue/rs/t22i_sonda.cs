// T22 integração 22/10 — SÓ LÊ: hierarquia/colisores da barbearia + ilhas das malhas juntadas SM_Interior_* contra as caixas
// das peças antigas que FICARAM no blend aprovado (paredes, teto, piso, janela). Ilha fora de todas = peça trocada (sai).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.IO; using System.Globalization; using System.Text;
public static class Script {
  const string T22 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T22_barbearia_lowpoly/integracao/";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    var CI = CultureInfo.InvariantCulture; var s = new StringBuilder();
    var caixas = File.ReadAllLines(T22 + "caixas_manter_unity.txt").Select(l => l.Split(';')).Select(p => (p[0], new Bounds())).ToList();
    var cx = new List<(string n, Vector3 a, Vector3 b)>();
    foreach (var l in File.ReadAllLines(T22 + "caixas_manter_unity.txt")) { var p = l.Split(';'); var f = p.Skip(1).Select(x => float.Parse(x, CI)).ToArray(); cx.Add((p[0], new Vector3(f[0], f[1], f[2]), new Vector3(f[3], f[4], f[5]))); }
    var shop = GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada"); if (!shop) return "sem shop";
    s.Append("prefab=" + PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(shop) + " flags=" + GameObjectUtility.GetStaticEditorFlags(shop) + "\n");
    foreach (var t in shop.GetComponentsInChildren<Transform>(true)) {
      var comps = string.Join(",", t.GetComponents<Component>().Where(c => !(c is Transform)).Select(c => c.GetType().Name));
      var mf = t.GetComponent<MeshFilter>(); var mc = t.GetComponent<MeshCollider>();
      s.Append(Cam(t, shop.transform) + " act=" + t.gameObject.activeSelf + " [" + comps + "] flags=" + GameObjectUtility.GetStaticEditorFlags(t.gameObject) + " pos=" + t.position.ToString("F3") + " rot=" + t.eulerAngles.ToString("F1") + " esc=" + t.lossyScale.ToString("F3") +
        (mf && mf.sharedMesh ? " mesh=" + mf.sharedMesh.name + " @" + AssetDatabase.GetAssetPath(mf.sharedMesh) : "") + (mc && mc.sharedMesh ? " colMesh=" + mc.sharedMesh.name : "") + "\n"); }
    foreach (var nome in new[] { "SM_Interior_Detalhes_BarbeariaDaQuebrada", "SM_Interior_Estrutura_BarbeariaDaQuebrada" }) {
      var go = shop.GetComponentsInChildren<Transform>(true).First(t => t.name == nome).gameObject; var me = go.GetComponent<MeshFilter>().sharedMesh; var tr = go.transform;
      var mats = go.GetComponent<MeshRenderer>().sharedMaterials; var v = me.vertices.Select(x => tr.TransformPoint(x)).ToArray();
      // soldar por posição (1 mm) e unir triângulos por vértice
      var id = new Dictionary<Vector3Int, int>(); var rep = new int[v.Length];
      for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 1000f); if (!id.TryGetValue(k, out var j)) id[k] = j = id.Count; rep[i] = j; }
      var pai = Enumerable.Range(0, id.Count).ToArray(); int F(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
      for (int sm = 0; sm < me.subMeshCount; sm++) { var tri = me.GetTriangles(sm); for (int i = 0; i < tri.Length; i += 3) { int a = F(rep[tri[i]]), b = F(rep[tri[i + 1]]), c = F(rep[tri[i + 2]]); pai[a] = b; pai[F(c)] = F(b); } }
      var ilhas = new Dictionary<int, (Bounds b, int tris, HashSet<int> sm)>();
      for (int sm = 0; sm < me.subMeshCount; sm++) { var tri = me.GetTriangles(sm); for (int i = 0; i < tri.Length; i += 3) { int r = F(rep[tri[i]]);
          if (!ilhas.TryGetValue(r, out var il)) il = (new Bounds(v[tri[i]], Vector3.zero), 0, new HashSet<int>());
          var bb = il.b; bb.Encapsulate(v[tri[i]]); bb.Encapsulate(v[tri[i + 1]]); bb.Encapsulate(v[tri[i + 2]]); il.sm.Add(sm); ilhas[r] = (bb, il.tris + 1, il.sm); } }
      int fica = 0, sai = 0, triSai = 0; var sb2 = new StringBuilder();
      foreach (var il in ilhas.Values.OrderBy(x => x.b.center.x)) {
        var dono = cx.FirstOrDefault(c => il.b.min.x >= c.a.x - 0.015f && il.b.min.y >= c.a.y - 0.015f && il.b.min.z >= c.a.z - 0.015f && il.b.max.x <= c.b.x + 0.015f && il.b.max.y <= c.b.y + 0.015f && il.b.max.z <= c.b.z + 0.015f);
        bool mantem = dono.n != null; if (mantem) fica++; else { sai++; triSai += il.tris; }
        if (!mantem && (il.tris > 500 || il.b.size.magnitude > 3f)) {   // ilha grande soldada (paredes+teto): decide por triângulo
          var porMat = new Dictionary<string, (int fica, int sai, Bounds bs)>();
          for (int sm = 0; sm < me.subMeshCount; sm++) { var tri = me.GetTriangles(sm); for (int i = 0; i < tri.Length; i += 3) { if (F(rep[tri[i]]) != F(rep[tri[i]])) continue;
              var tb = new Bounds(v[tri[i]], Vector3.zero); tb.Encapsulate(v[tri[i + 1]]); tb.Encapsulate(v[tri[i + 2]]);
              if (!il.b.Contains(tb.center) || !Dentro(il.b, tb)) continue;
              bool ok = cx.Any(c => tb.min.x >= c.a.x - 0.015f && tb.min.y >= c.a.y - 0.015f && tb.min.z >= c.a.z - 0.015f && tb.max.x <= c.b.x + 0.015f && tb.max.y <= c.b.y + 0.015f && tb.max.z <= c.b.z + 0.015f);
              var mn = (mats[sm] ? mats[sm].name : "?"); porMat.TryGetValue(mn, out var q); var bs = q.sai == 0 && !ok ? tb : q.bs; if (!ok && q.sai > 0) bs.Encapsulate(tb);
              porMat[mn] = (q.fica + (ok ? 1 : 0), q.sai + (ok ? 0 : 1), bs); } }
          sb2.Append("GRANDE por triangulo: " + string.Join(" | ", porMat.Select(k => k.Key + " fica=" + k.Value.fica + " sai=" + k.Value.sai + (k.Value.sai > 0 ? " saiBox c=" + k.Value.bs.center.ToString("F2") + " s=" + k.Value.bs.size.ToString("F2") : ""))) + "
"); }
        sb2.Append((mantem ? "FICA " + dono.n : "SAI ") + " tris=" + il.tris + " c=" + il.b.center.ToString("F2") + " s=" + il.b.size.ToString("F2") + " mats=" + string.Join(",", il.sm.Select(k => mats[k] ? mats[k].name : "?")) + "\n"); }
      s.Append("\n== " + nome + " v=" + me.vertexCount + " sub=" + me.subMeshCount + " ilhas=" + ilhas.Count + " fica=" + fica + " sai=" + sai + " trisSai=" + triSai + "\n" + sb2);
    }
    var sala = GameObject.Find("/Interiores");
    File.WriteAllText(T22 + "sonda_unity.txt", s.ToString());
    return s.ToString().Substring(0, Mathf.Min(3000, s.Length));
  }
  static bool Dentro(Bounds a, Bounds b) => a.Contains(b.min) && a.Contains(b.max);
  static string Cam(Transform t, Transform raiz) { var l = new List<string>(); for (; t && t != raiz; t = t.parent) l.Insert(0, t.name); return string.Join("/", l); }
}
