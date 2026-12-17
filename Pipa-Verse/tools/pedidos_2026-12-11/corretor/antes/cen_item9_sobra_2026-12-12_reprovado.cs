// Pedido 11/12 item 9 (CORRETOR, 2ª volta, autoconferência): ainda havia pontinhos escuros na guia da Calcada_quadra_21 (x 281,1 z 472,1 e
// x 277,3 z 471,4): a malha velha MalhaViaria/Calcadas tem ali uma segunda guia, 0,3 m na frente da guia da quadra (não é o mesmo triângulo,
// por isso o cen_dedup_calcadas não pegou). As calçadas do Centro são as Calcada_quadra_* (Bairro_Centro); o que a MalhaViaria/Calcadas tem
// por cima delas é sobra da malha antiga. Regra (Centro inteiro): sai da MalhaViaria/Calcadas a GUIA (submalha 4, Meio_fio) que fica a menos de
// 0,5 m do piso de alguma Calcada_quadra_* E onde a quadra já tem guia própria a menos de 0,75 m (guia dobrada). Onde a quadra não tem guia, a da
// malha velha fica (é a única). Grade de 0,25 m. ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  const float C = 0.25f;
  static long K(int i, int k) => ((long)i << 32) ^ (uint)k;
  public static string Run() {
    var mv = GameObject.Find("MalhaViaria/Calcadas"); var cen = GameObject.Find("ReeloCityBairros/Bairro_Centro"); if (!mv || !cen) return "sem objetos";
    var cel = new HashSet<long>(); int nq = 0;
    foreach (Transform t in cen.transform) { if (!t.name.StartsWith("Calcada_quadra_")) continue; var mf = t.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; nq++;
      var m = mf.sharedMesh; var W = t.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { var a = v[tr[i]]; var b = v[tr[i+1]]; var c = v[tr[i+2]]; if (Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y) < 0.5f) continue;
        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / C), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / C), z0 = Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / C), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / C);
        for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { float px = (x + 0.5f) * C, pz = (z + 0.5f) * C; if (Dist(a, b, c, px, pz) <= C) cel.Add(K(x, z)); } } } }
    var guia = new HashSet<long>();
    foreach (Transform t in cen.transform) { if (!t.name.StartsWith("Calcada_quadra_")) continue; var mf = t.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh; var W = t.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { var a = v[tr[i]]; var b = v[tr[i+1]]; var c = v[tr[i+2]]; if (Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y) > 0.5f) continue; var q = (a + b + c) / 3f; int x = Mathf.FloorToInt(q.x / C), z = Mathf.FloorToInt(q.z / C); for (int dx = -3; dx <= 3; dx++) for (int dz = -3; dz <= 3; dz++) guia.Add(K(x + dx, z + dz)); } } }
    // dilata 0,5 m
    var dil = new HashSet<long>(); foreach (var k in cel) { int x = (int)(k >> 32), z = (int)(uint)(k & 0xffffffff); for (int dx = -2; dx <= 2; dx++) for (int dz = -2; dz <= 2; dz++) dil.Add(K(x + dx, z + dz)); }
    var mm = mv.GetComponent<MeshFilter>().sharedMesh; var MW = mv.transform.localToWorldMatrix; var mvv = mm.vertices.Select(p => MW.MultiplyPoint3x4(p)).ToArray();
    int tira = 0, total = 0, semGuia = 0; var subs = new List<int>[mm.subMeshCount]; var porSub = new int[mm.subMeshCount];
    for (int s = 0; s < mm.subMeshCount; s++) { subs[s] = new List<int>(); var tr = mm.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { total++; var c = (mvv[tr[i]] + mvv[tr[i+1]] + mvv[tr[i+2]]) / 3f;
      long kc = K(Mathf.FloorToInt(c.x / C), Mathf.FloorToInt(c.z / C));
      if (s == 4 && dil.Contains(kc)) { if (!guia.Contains(kc)) semGuia++; else { tira++; porSub[s]++; continue; } }   /* só a guia que DUPLICA a guia da quadra */ subs[s].Add(tr[i]); subs[s].Add(tr[i+1]); subs[s].Add(tr[i+2]); } }
    string r = $"quadras {nq}, células {cel.Count}; MalhaViaria/Calcadas: {tira} de {total} triângulos saem (por submalha {string.Join(",", porSub)}); guias da malha velha junto da quadra mas sem guia própria da quadra (ficam): {semGuia}";
    if ("@ARG@" != "APLICAR") return r;
    for (int s = 0; s < mm.subMeshCount; s++) mm.SetTriangles(subs[s], s); mm.RecalculateBounds(); EditorUtility.SetDirty(mm); AssetDatabase.SaveAssets();
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mv.scene); return r + "; aplicado em " + AssetDatabase.GetAssetPath(mm); }
  static float Dist(Vector3 a, Vector3 b, Vector3 c, float x, float z) {
    var p = new Vector2(x, z); var A = new Vector2(a.x, a.z); var B = new Vector2(b.x, b.z); var Cc = new Vector2(c.x, c.z);
    float d1 = (p.x - B.x) * (A.y - B.y) - (A.x - B.x) * (p.y - B.y), d2 = (p.x - Cc.x) * (B.y - Cc.y) - (B.x - Cc.x) * (p.y - Cc.y), d3 = (p.x - A.x) * (Cc.y - A.y) - (Cc.x - A.x) * (p.y - A.y);
    if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0))) return 0f;
    return Mathf.Min(Seg(p, A, B), Seg(p, B, Cc), Seg(p, Cc, A)); }
  static float Seg(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude)); return Vector2.Distance(p, a + ab * t); } }
