// T9 20/10/2026 — frente da mecânica (G129, Vila):
//  1) SM_Rampa_ReeloMecanica (rampas da sarjeta, guia rebaixada) veio do Blender com TODAS as faces do concreto viradas para dentro
//     (fachada_mecanica.py: FS montado como se os 4 primeiros vértices fossem o fundo). No Unity a face de cima sumia (backface culling),
//     o colisor só batia por baixo e as abas laterais apareciam como triângulos pretos. Aqui: cópia da malha com o enrolamento e as
//     normais do concreto invertidos (manchas de óleo intactas) -> MeshFilter + MeshCollider (cena e prefab).
//  2) Objeto_4_Pedras (pedrinhas do meio-fio): o corte da integração tirou TRIÂNGULOS soltos pelo centro -> pedras abertas pela metade nas
//     pontas das rampas. Refeito da malha original cortando PEDRAS INTEIRAS (ilhas) cujo centro cai no trecho das rampas.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ANTES = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T9/antes/";
  const string DIR = "Assets/PipaVerse/Environment/Shops/ReeloMecanica/Models/";
  static int[] par;
  static int Raiz(int a) { while (par[a] != a) a = par[a] = par[par[a]]; return a; }
  static void Une(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) par[a] = b; }
  public static string Run(){
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: Play/compilando";
    var sb = new StringBuilder(); var cena = EditorSceneManager.GetActiveScene(); if (cena.name != "ReeloCity") return "ABORTADO cena " + cena.name;
    if (!File.Exists(ANTES + "ReeloCity.unity")) File.Copy(Path.GetFullPath(cena.path), ANTES + "ReeloCity.unity");
    foreach (var a in new[]{"Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Objeto_4_Pedras_mecanica.asset","Assets/PipaVerse/Environment/Shops/ReeloMecanica/Prefabs/PF_Shop_ReeloMecanica.prefab"})
      if (!File.Exists(ANTES + Path.GetFileName(a))) File.Copy(Path.GetFullPath(a), ANTES + Path.GetFileName(a));

    // ---------- 1) rampa
    var rt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/SM_Rampa_ReeloMecanica");
    var mf = rt.GetComponent<MeshFilter>(); var mc = rt.GetComponent<MeshCollider>(); var mr = rt.GetComponent<MeshRenderer>();
    int sc = -1; for (int s = 0; s < mr.sharedMaterials.Length; s++) if (mr.sharedMaterials[s].name.Contains("Concreto")) sc = s;
    if (sc < 0) return "ABORTADO: submalha de concreto não achada";
    Mesh orig = mf.sharedMesh; string cam = DIR + "SM_Rampa_ReeloMecanica_faces.asset";
    if (orig.name.EndsWith("_faces")) sb.AppendLine("rampa já corrigida");
    else {
      var m = Object.Instantiate(orig); m.name = orig.name + "_faces";
      var tri = m.GetTriangles(sc); for (int i = 0; i < tri.Length; i += 3) { int t = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = t; }
      var usados = new HashSet<int>(tri); var outros = new HashSet<int>(); for (int s = 0; s < m.subMeshCount; s++) if (s != sc) foreach (var i in m.GetTriangles(s)) outros.Add(i);
      if (usados.Overlaps(outros)) return "ABORTADO: vértices compartilhados entre submalhas";
      var n = m.normals; var tg = m.tangents; foreach (var i in usados) { n[i] = -n[i]; if (tg.Length > 0) tg[i] = new Vector4(-tg[i].x, -tg[i].y, -tg[i].z, tg[i].w); }
      m.normals = n; if (tg.Length > 0) m.tangents = tg; m.SetTriangles(tri, sc); m.RecalculateBounds();
      AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(m, cam);
      mf.sharedMesh = m; mc.sharedMesh = null; mc.sharedMesh = m;
      sb.AppendLine($"rampa: {tri.Length / 3} triângulos do concreto virados para fora ({usados.Count} normais), asset {cam}");
    }
    string pfPath = "Assets/PipaVerse/Environment/Shops/ReeloMecanica/Prefabs/PF_Shop_ReeloMecanica.prefab";
    try { PrefabUtility.ApplyObjectOverride(mf, pfPath, InteractionMode.AutomatedAction); PrefabUtility.ApplyObjectOverride(mc, pfPath, InteractionMode.AutomatedAction); sb.AppendLine("prefab atualizado"); }
    catch (System.Exception e) { sb.AppendLine("prefab (fica como override na cena): " + e.Message); }

    // ---------- 2) pedras do meio-fio: pedras inteiras
    var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras");
    var pmf = pt.GetComponent<MeshFilter>(); var pmc = pt.GetComponent<MeshCollider>();
    var cortada = pmf.sharedMesh;
    Mesh po = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Rua.asset").OfType<Mesh>().FirstOrDefault(x => x.name == "Objeto_4_Pedras");
    if (!po) return sb + "ABORTADO: malha original Objeto_4_Pedras não achada";
    if (po.vertexCount != cortada.vertexCount) return sb + $"ABORTADO: original {po.vertexCount} v != cortada {cortada.vertexCount} v";
    var rm = mf.sharedMesh; var RM = rt.transform.localToWorldMatrix; var rv = rm.vertices;
    var xs = rm.GetTriangles(sc).Select(i => RM.MultiplyPoint3x4(rv[i]).x).Distinct().OrderBy(x => x).ToList();
    // 2 rampas (uma por portão), separadas no pilar do meio (x -6,0)
    var trechos = new List<Vector2> { new Vector2(xs.Where(x => x < -6f).Min(), xs.Where(x => x < -6f).Max()), new Vector2(xs.Where(x => x > -6f).Min(), xs.Where(x => x > -6f).Max()) };
    if (trechos.Count != 2) return sb + "ABORTADO: esperava 2 rampas, achei " + trechos.Count;
    sb.AppendLine("trechos das rampas (x): " + string.Join(" ", trechos.Select(t => $"{t.x:F2}..{t.y:F2}")));
    var v = po.vertices; var M = pt.transform.localToWorldMatrix;
    par = Enumerable.Range(0, v.Length).ToArray();
    var pos = new Dictionary<Vector3Int, int>(); for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 1000f); if (pos.TryGetValue(k, out var j)) Une(i, j); else pos[k] = i; }
    for (int s = 0; s < po.subMeshCount; s++) { var t = po.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { Une(t[i], t[i + 1]); Une(t[i], t[i + 2]); } }
    var soma = new Dictionary<int, Vector3>(); var cnt = new Dictionary<int, int>();
    for (int i = 0; i < v.Length; i++) { int r = Raiz(i); var w = M.MultiplyPoint3x4(v[i]); soma[r] = (soma.TryGetValue(r, out var q) ? q : Vector3.zero) + w; cnt[r] = (cnt.TryGetValue(r, out var c) ? c : 0) + 1; }
    var sai = new HashSet<int>(); foreach (var r in soma.Keys) { var c = soma[r] / cnt[r]; if (c.z > 57.4f && c.z < 58.6f && trechos.Any(t => c.x > t.x - 0.05f && c.x < t.y + 0.05f)) sai.Add(r); }
    var nova = Object.Instantiate(po); nova.name = "Objeto_4_Pedras_mecanica"; int tirados = 0, total = 0;
    for (int s = 0; s < nova.subMeshCount; s++) { var t = nova.GetTriangles(s); var fica = new List<int>(); total += t.Length / 3;
      for (int i = 0; i < t.Length; i += 3) { if (sai.Contains(Raiz(t[i]))) { tirados++; continue; } fica.Add(t[i]); fica.Add(t[i + 1]); fica.Add(t[i + 2]); } nova.SetTriangles(fica, s); }
    nova.RecalculateBounds();
    var t2 = new List<int>(); for (int s = 0; s < nova.subMeshCount; s++) t2.AddRange(nova.GetTriangles(s));
    int parciais = new HashSet<int>(t2.Select(i => Raiz(i))).Count(r => sai.Contains(r));
    string pc = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Objeto_4_Pedras_mecanica.asset";
    var velha = AssetDatabase.LoadAssetAtPath<Mesh>(pc);
    if (velha) { EditorUtility.CopySerialized(nova, velha); velha.name = "Objeto_4_Pedras_mecanica"; EditorUtility.SetDirty(velha); nova = velha; } else AssetDatabase.CreateAsset(nova, pc);
    pmf.sharedMesh = nova; if (pmc) { pmc.sharedMesh = null; pmc.sharedMesh = nova; }
    sb.AppendLine($"pedras do meio-fio: {soma.Count} ilhas, {sai.Count} pedras inteiras tiradas ({tirados}/{total} triângulos), pedras parcialmente cortadas restantes = {parciais}");
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    sb.AppendLine("cena salva; backup em " + ANTES);
    return sb.ToString();
  }
}
