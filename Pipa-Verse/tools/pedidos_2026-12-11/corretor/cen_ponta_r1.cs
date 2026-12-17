// Pedido 11/12 item 8 (img06): ponta sem saída da rua R1 da Laje Nova (LN_R1_Q2_4, x 127–158, z 256–272) com bordas tortas.
// Causa medida: a rua segue o platô (sarjeta a 0,283) mas, nos últimos ~20 m até a ponta arredondada (x≈157), a malha DESCE até 0,02–0,06
// (rampa para encontrar a cidade, que ali não existe: a ponta é fechada e o chão em volta, Chao_Nivel_Baixo, fica a 0,25). A ponta afunda
// abaixo do chão vizinho e a guia/calçada/concreto da volta ficam inclinados e "tortos".
// Correção (regra única, as 3 LODs e o colisor): sarjeta = vértices do asfalto que coincidem com a guia; cada vértice da malha sobe
// d = REF − y(sarjeta mais próxima) (só onde d > 5 mm), REF = sarjeta no platô. A ponta fica no mesmo perfil do resto da rua. ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  public static string Run() { bool ap = "@ARG@" == "APLICAR"; var sb = new StringBuilder(); string dir = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/";
    var g0 = GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas/LN_R1_Q2_4/LN_R1_Q2_4_LOD0"); var W = g0.transform.localToWorldMatrix;
    var m0 = AssetDatabase.LoadAssetAtPath<Mesh>(dir + "LN_R1_Q2_4_LOD0.asset"); var v0 = m0.vertices;
    var mats = g0.GetComponent<Renderer>().sharedMaterials; int sA = System.Array.FindIndex(mats, x => x && x.name.StartsWith("Rua_Asfalto")); int sM = System.Array.FindIndex(mats, x => x && x.name.StartsWith("Meio_fio"));
    var curb = new HashSet<long>(); long K(Vector3 p) => ((long)Mathf.RoundToInt(p.x * 50)) * 1000003L + Mathf.RoundToInt(p.z * 50);
    foreach (var i in m0.GetTriangles(sM)) curb.Add(K(W.MultiplyPoint3x4(v0[i])));
    var gut = new List<Vector3>(); var vistos = new HashSet<long>();
    foreach (var i in m0.GetTriangles(sA)) { var p = W.MultiplyPoint3x4(v0[i]); long k = K(p); if (curb.Contains(k) && vistos.Add(k)) gut.Add(p); }
    var plato = gut.Where(p => p.x < 134).Select(p => p.y).OrderBy(y => y).ToList(); float REF = plato[plato.Count / 2];
    sb.Append($"sarjeta: {gut.Count} pontos, REF platô (x<134) mediana={REF:F3} min={plato.First():F3} max={plato.Last():F3}; ");
    float D(Vector3 p) { float best = 1e9f, y = REF; foreach (var q in gut) { float dd = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z); if (dd < best) { best = dd; y = q.y; } } float d = REF - y; return d > 0.005f ? d : 0f; }
    // perfil da sarjeta por x
    sb.Append("sarjeta por x: " + string.Join(" ", gut.GroupBy(p => Mathf.Floor(p.x / 3) * 3).OrderBy(gr => gr.Key).Select(gr => $"{gr.Key:F0}:{gr.Min(p => p.y):F2}"))) ; sb.Append(" || ");
    foreach (var lod in new[] { "LOD0", "LOD1", "LOD2" }) { var go = GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas/LN_R1_Q2_4/LN_R1_Q2_4_" + lod); var mf = go.GetComponent<MeshFilter>(); var m = AssetDatabase.LoadAssetAtPath<Mesh>(dir + "LN_R1_Q2_4_" + lod + ".asset");
      var Wl = go.transform.localToWorldMatrix; var Il = go.transform.worldToLocalMatrix; var v = m.vertices; int n = 0; float dmax = 0;
      for (int i = 0; i < v.Length; i++) { var p = Wl.MultiplyPoint3x4(v[i]); float d = D(p); if (d > 0) { n++; dmax = Mathf.Max(dmax, d); v[i] = Il.MultiplyPoint3x4(p + Vector3.up * d); } }
      sb.Append($"{lod}: {n}/{v.Length} vértices subiram, máx {dmax:F3} m; ");
      if (!ap) continue;
      var nm = Object.Instantiate(m); nm.name = m.name + "_2026-12-11"; nm.vertices = v; nm.RecalculateBounds(); nm.RecalculateNormals(); nm.RecalculateTangents();
      string arq = dir + "LN_R1_Q2_4_" + lod + "_2026-12-11.asset"; AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nm, arq);
      Undo.RecordObject(mf, "ponta"); mf.sharedMesh = nm;
      if (lod == "LOD0") { var mc = go.transform.parent.GetComponent<MeshCollider>(); if (mc) { Undo.RecordObject(mc, "ponta"); mc.sharedMesh = nm; sb.Append("colisor do pai = LOD0 novo; "); } } }
    if (ap) { AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); sb.Append("APLICADO"); }
    return sb.ToString(); } }
