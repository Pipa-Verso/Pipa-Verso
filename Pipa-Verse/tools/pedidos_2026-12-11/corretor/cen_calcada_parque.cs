// Pedido 11/12 itens 12 (img10), 13 (img11), 16 (img14): calçadas da borda do Parque bugadas.
// Causas medidas nas duas malhas de calçada do parque (Recortes/Bairro_Parque_Calcada_beirarua e _anel_rua):
//  (1) borda em dente de serra: o recorte tirou só METADE de células de 4 m (triângulo da diagonal), a borda fica em zigue-zague;
//  (2) faces de meio-fio soltas, de 23 cm, atravessando o asfalto das saídas (ex.: x 684–692 em z 210 e 234 na saída S1) = a "linha preta";
//      e no anel um retângulo de meio-fio (628..928 × 254..454) solto na grama;
//  (3) a borda da calçada junto da rua do anel (Rua da Brisa Leve, junto da cerca) e boa parte da beirarua SEM guia (piso a 0,16 sem face).
// Correção coerente (a malha inteira é refeita por regra, não remendo): tira as meias-células da serra (borda fica reta na linha da grade),
// apaga TODO o meio-fio antigo e gera a guia (face vertical Meio_fio.001, do piso até −0,10) em TODA a borda do piso que sobrou.
// Visual = colisor. Malhas novas em Recortes/*_2026-12-11.asset. ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const float BASE = -0.10f;
  static string K(Vector3 p) => Mathf.RoundToInt(p.x * 100) + ";" + Mathf.RoundToInt(p.z * 100);
  static bool Eixo(Vector3 a, Vector3 b) => Mathf.Abs(a.x - b.x) < 0.02f || Mathf.Abs(a.z - b.z) < 0.02f;
  public static string Run() { bool ap = "@ARG@" == "APLICAR"; var sb = new StringBuilder();
    var origem = new Dictionary<string, string> { { "ReeloCityBairros/Bairro_Parque/Calcadas_Parque_beirarua", "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_beirarua.asset" }, { "ReeloCityBairros/Bairro_Parque/Calcadas_Parque_anel_rua", "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_anel_rua.asset" } };
    foreach (var kv0 in origem) { var g = GameObject.Find(kv0.Key); var mf = g.GetComponent<MeshFilter>(); var m = AssetDatabase.LoadAssetAtPath<Mesh>(kv0.Value); if (!m) return "faltou " + kv0.Value;
      var W = g.transform.localToWorldMatrix; var I = g.transform.worldToLocalMatrix; var v = m.vertices; var nrm = m.normals; var uv = m.uv;
      var top = m.GetTriangles(0).ToList(); int velhoMuro = m.subMeshCount > 1 ? m.GetTriangles(1).Length / 3 : 0;
      int tiradosSerra = 0;
      for (int passe = 0; passe < 3; passe++) {
        var cont = new Dictionary<string, int>(); string E(int i, int j) { string a = K(W.MultiplyPoint3x4(v[i])), b = K(W.MultiplyPoint3x4(v[j])); return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a; }
        for (int i = 0; i < top.Count; i += 3) for (int e = 0; e < 3; e++) { var k = E(top[i + e], top[i + (e + 1) % 3]); cont[k] = cont.TryGetValue(k, out int c) ? c + 1 : 1; }
        var novo = new List<int>(); int tir = 0;
        for (int i = 0; i < top.Count; i += 3) { bool meia = false;
          for (int e = 0; e < 3 && !meia; e++) { int a = top[i + e], b = top[i + (e + 1) % 3], c = top[i + (e + 2) % 3]; var A = W.MultiplyPoint3x4(v[a]); var B = W.MultiplyPoint3x4(v[b]); var C = W.MultiplyPoint3x4(v[c]);
            // hipotenusa (diagonal) na borda, os outros dois lados alinhados aos eixos, célula ≥ 1 m
            if (cont[E(a, b)] == 1 && !Eixo(A, B) && Vector3.Distance(A, B) > 1.0f && Eixo(B, C) && Eixo(C, A)) meia = true; }
          if (meia) tir++; else { novo.Add(top[i]); novo.Add(top[i + 1]); novo.Add(top[i + 2]); } }
        top = novo; tiradosSerra += tir; if (tir == 0) break; }
      // borda do piso que sobrou
      var cnt = new Dictionary<string, int>(); var ar = new Dictionary<string, (int a, int b, int c)>();
      for (int i = 0; i < top.Count; i += 3) for (int e = 0; e < 3; e++) { int a = top[i + e], b = top[i + (e + 1) % 3], c = top[i + (e + 2) % 3]; string ka = K(W.MultiplyPoint3x4(v[a])), kb = K(W.MultiplyPoint3x4(v[b])); string k = string.CompareOrdinal(ka, kb) < 0 ? ka + "|" + kb : kb + "|" + ka; cnt[k] = cnt.TryGetValue(k, out int q) ? q + 1 : 1; ar[k] = (a, b, c); }
      var nv = v.ToList(); var nn = (nrm.Length == v.Length ? nrm : v.Select(_ => Vector3.up).ToArray()).ToList(); var nuv = (uv.Length == v.Length ? uv : v.Select(_ => Vector2.zero).ToArray()).ToList();
      var muro = new List<int>(); float lg = 0;
      foreach (var kv in cnt) { if (kv.Value != 1) continue; var (ia, ib, ic) = ar[kv.Key]; var A = W.MultiplyPoint3x4(v[ia]); var B = W.MultiplyPoint3x4(v[ib]); var C = W.MultiplyPoint3x4(v[ic]);
        float L = Vector2.Distance(new Vector2(A.x, A.z), new Vector2(B.x, B.z)); if (L < 0.005f) continue; lg += L;
        var d = B - A; d.y = 0; var fora = Vector3.Cross(Vector3.up, d).normalized; var oc = C - (A + B) * 0.5f; oc.y = 0; if (Vector3.Dot(fora, oc) > 0) fora = -fora;
        var a0 = new Vector3(A.x, BASE, A.z); var b0 = new Vector3(B.x, BASE, B.z); int i0 = nv.Count;
        foreach (var (p, u) in new[] { (A, new Vector2(A.x + A.z, A.y)), (B, new Vector2(B.x + B.z, B.y)), (b0, new Vector2(B.x + B.z, BASE)), (a0, new Vector2(A.x + A.z, BASE)) }) { nv.Add(I.MultiplyPoint3x4(p)); nn.Add(I.MultiplyVector(fora).normalized); nuv.Add(u); }
        var w = Vector3.Cross(B - A, b0 - A); if (Vector3.Dot(w, fora) > 0) muro.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 }); else muro.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 }); }
      sb.Append($"{g.name}: meias-células da serra tiradas={tiradosSerra}, piso {m.GetTriangles(0).Length / 3}→{top.Count / 3} tris; meio-fio velho {velhoMuro} tris apagado; guia nova {lg:F0} m ({muro.Count / 3} tris) || ");
      if (!ap) continue;
      var nm = new Mesh { name = m.name + "_2026-12-11", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
      nm.SetVertices(nv); nm.SetNormals(nn); nm.SetUVs(0, nuv); nm.subMeshCount = 2; nm.SetTriangles(top, 0); nm.SetTriangles(muro, 1); nm.RecalculateBounds(); nm.RecalculateTangents();
      string arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + m.name + "_2026-12-11.asset"; AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nm, arq);
      Undo.RecordObject(mf, "calcada"); mf.sharedMesh = nm; var mc = g.GetComponent<MeshCollider>(); if (mc) { Undo.RecordObject(mc, "calcada"); mc.sharedMesh = nm; } }
    if (ap) { AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); sb.Append("APLICADO"); }
    return sb.ToString(); } }
