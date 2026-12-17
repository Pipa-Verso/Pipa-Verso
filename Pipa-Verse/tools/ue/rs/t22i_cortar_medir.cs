// T22 integração 22/10 — recorte das malhas juntadas SM_Interior_Detalhes / SM_Interior_Estrutura da Barbearia da Quebrada.
// Fica só o triângulo que está DENTRO da caixa de uma peça antiga que continua no blend aprovado (paredes, teto, piso, janela)
// E com o MESMO material dela; todo o resto (sofá, mesinha, planta, TV, cadeiras-caixa, bancadas, espelhos, expositor, prateleiras,
// produtos, potes, poste, neon, painéis, friso) sai — foi trocado pelos modelos novos (coleção T22_Novos).
// ARG: "medir" = só conta (não grava nada) | "aplicar" = grava malhas novas em Shared/MalhasCortadas (*_T22.asset), liga no
// MeshFilter (e MeshCollider, se usar a mesma malha) e SALVA a cena. A malha original continua intacta no FBX (cópia em antes_integracao/).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO; using System.Globalization; using System.Text;
public static class Script {
  const string ARG = "medir";
  const string T22 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T22_barbearia_lowpoly/integracao/";
  const string SAIDA = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    var CI = CultureInfo.InvariantCulture; var s = new StringBuilder();
    var cx = new List<(string n, string[] mats, Vector3 a, Vector3 b)>();
    foreach (var l in File.ReadAllLines(T22 + "caixas_manter_unity.txt")) { var p = l.Split(';'); var f = p.Skip(2).Select(x => float.Parse(x, CI)).ToArray(); cx.Add((p[0], p[1].Split('|'), new Vector3(f[0], f[1], f[2]), new Vector3(f[3], f[4], f[5]))); }
    var shop = GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada"); if (!shop) return "sem shop";
    const float TOL = 0.015f;
    foreach (var nome in new[] { "SM_Interior_Detalhes_BarbeariaDaQuebrada", "SM_Interior_Estrutura_BarbeariaDaQuebrada" }) {
      var go = shop.GetComponentsInChildren<Transform>(true).First(t => t.name == nome).gameObject; var mf = go.GetComponent<MeshFilter>(); var me = mf.sharedMesh; var tr = go.transform;
      var mr = go.GetComponent<MeshRenderer>(); var mats = mr.sharedMaterials; var v = me.vertices; var vw = v.Select(x => tr.TransformPoint(x)).ToArray();
      var novasTri = new List<int[]>(); var resumo = new Dictionary<string, (int fica, int sai, Bounds bs)>();
      for (int sm = 0; sm < me.subMeshCount; sm++) {
        var tri = me.GetTriangles(sm); var fica = new List<int>(); var mn = mats[sm] ? mats[sm].name : "?";
        for (int i = 0; i < tri.Length; i += 3) {
          var tb = new Bounds(vw[tri[i]], Vector3.zero); tb.Encapsulate(vw[tri[i + 1]]); tb.Encapsulate(vw[tri[i + 2]]);
          bool ok = cx.Any(c => c.mats.Any(m => mn.StartsWith(m)) && tb.min.x >= c.a.x - TOL && tb.min.y >= c.a.y - TOL && tb.min.z >= c.a.z - TOL && tb.max.x <= c.b.x + TOL && tb.max.y <= c.b.y + TOL && tb.max.z <= c.b.z + TOL);
          if (ok) fica.AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] });
          resumo.TryGetValue(mn, out var q); var bs = q.bs; if (!ok) { if (q.sai == 0) bs = tb; else bs.Encapsulate(tb); }
          resumo[mn] = (q.fica + (ok ? 1 : 0), q.sai + (ok ? 0 : 1), bs); }
        novasTri.Add(fica.ToArray()); }
      s.Append("== " + nome + " (" + AssetDatabase.GetAssetPath(me) + ") tris=" + me.triangles.Length / 3 + " fica=" + novasTri.Sum(x => x.Length) / 3 + "\n   " +
        string.Join("\n   ", resumo.Select(k => k.Key + " fica=" + k.Value.fica + " sai=" + k.Value.sai + (k.Value.sai > 0 ? " [saem em c=" + k.Value.bs.center.ToString("F2") + " s=" + k.Value.bs.size.ToString("F2") + "]" : ""))) + "\n");
      if (ARG != "aplicar") continue;
      // malha nova só com os submeshes que sobraram (material junto); vértices compactados
      var usados = new List<int>(); var mapa = new Dictionary<int, int>(); var subs = new List<int[]>(); var matsNovos = new List<Material>();
      for (int sm = 0; sm < novasTri.Count; sm++) { if (novasTri[sm].Length == 0) continue;
        subs.Add(novasTri[sm].Select(ix => { if (!mapa.TryGetValue(ix, out var j)) { j = usados.Count; mapa[ix] = j; usados.Add(ix); } return j; }).ToArray()); matsNovos.Add(mats[sm]); }
      var nm = new Mesh { name = nome + "_T22" }; nm.indexFormat = usados.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
      nm.SetVertices(usados.Select(i => v[i]).ToList());
      if (me.normals.Length == v.Length) nm.SetNormals(usados.Select(i => me.normals[i]).ToList());
      if (me.tangents.Length == v.Length) nm.SetTangents(usados.Select(i => me.tangents[i]).ToList());
      if (me.colors.Length == v.Length) nm.SetColors(usados.Select(i => me.colors[i]).ToList());
      for (int ch = 0; ch < 4; ch++) { var uv = new List<Vector2>(); me.GetUVs(ch, uv); if (uv.Count == v.Length) nm.SetUVs(ch, usados.Select(i => uv[i]).ToList()); }
      nm.subMeshCount = subs.Count; for (int k = 0; k < subs.Count; k++) nm.SetTriangles(subs[k], k, false);
      nm.RecalculateBounds(); nm.UploadMeshData(false);
      var ap = SAIDA + nome + "_T22.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(ap)) AssetDatabase.DeleteAsset(ap); AssetDatabase.CreateAsset(nm, ap);
      var mc = go.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == me) mc.sharedMesh = nm;
      Undo.RecordObject(mf, "t22"); mf.sharedMesh = nm; Undo.RecordObject(mr, "t22"); mr.sharedMaterials = matsNovos.ToArray();
      PrefabUtility.RecordPrefabInstancePropertyModifications(mf); PrefabUtility.RecordPrefabInstancePropertyModifications(mr);
      s.Append("   -> " + ap + " tris=" + nm.triangles.Length / 3 + " sub=" + nm.subMeshCount + "\n");
    }
    if (ARG == "aplicar") { AssetDatabase.SaveAssets(); var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); s.Append("salvo=" + EditorSceneManager.SaveScene(cena)); }
    File.WriteAllText(T22 + "corte_" + ARG + ".txt", s.ToString());
    return s.ToString();
  }
}
