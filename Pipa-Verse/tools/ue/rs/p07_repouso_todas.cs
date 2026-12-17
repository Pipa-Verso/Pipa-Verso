using UnityEngine; using System.Text; using System.Collections.Generic;
// P07 / BUG-ROUPA-NPC-AXILA (25/11), em Play: varredura de TODAS as peças de roupa (WardrobeGear_*) carregadas, em repouso (malha
// da peça em bind pose, com a forma do corpo), mesmo teste de voltas sem a costura. Diz quantos corpos usam cada peça e se o
// AxilaRoupa mexeu nos pesos dela. Grava medidas/repouso_todas.txt.
public static class Script {
  static bool Braco(string n) => (n.Contains("Arm") || n.Contains("Hand")) && !n.Contains("Shoulder");
  static bool Tronco(string n) => n.Contains("Spine") || n.Contains("Hips") || n.Contains("Chest") || n.Contains("Neck");
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var vistas = new Dictionary<Mesh, int>(); var exemplo = new Dictionary<Mesh, SkinnedMeshRenderer>();
    foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) { var me = smr.sharedMesh; if (me == null || !smr.name.StartsWith("WardrobeGear")) continue; vistas[me] = (vistas.TryGetValue(me, out var c) ? c : 0) + 1; exemplo[me] = smr; }
    var sb = new StringBuilder(); int comDentro = 0;
    foreach (var kv in vistas) { var me = kv.Key; var smr = exemplo[me];
      if (!me.isReadable) { sb.AppendLine($"  {me.name}: não legível ({kv.Value} corpos)"); continue; }
      var v = me.vertices; var bw = me.boneWeights; var bs = smr.bones; var tri = me.triangles; int nv = Mathf.Min(v.Length, bw.Length); var cls = new byte[nv]; int nb = 0, nt = 0;
      for (int i = 0; i < nv; i++) { var b = bs[bw[i].boneIndex0]; if (b == null) continue; cls[i] = Braco(b.name) ? (byte)1 : Tronco(b.name) ? (byte)2 : (byte)0; if (cls[i] == 1) nb++; else if (cls[i] == 2) nt++; }
      if (nb == 0 || nt == 0) continue;   // só peças de tronco com manga
      var idx = new List<int>(); float prof = Voltas(v, cls, tri, nv, idx); if (idx.Count > 0) comDentro++;
      sb.AppendLine($"  {me.name} ({kv.Value} corpos, {nv} v): {idx.Count} dentro em repouso, prof {prof * 1000f:F1} mm");
    }
    var t = System.Type.GetType("PipaVerse.AvatarProprio.AxilaRoupa, Assembly-CSharp");
    string ax = t == null ? "AxilaRoupa ausente" : $"AxilaRoupa: malhas {t.GetField("Malhas").GetValue(null)}, vértices {t.GetField("Vertices").GetValue(null)}";
    var res = $"--- {System.DateTime.Now:HH:mm:ss} peças de tronco com manga: {vistas.Count} malhas de roupa vistas; {comDentro} com vértice dentro em repouso; {ax}" + System.Environment.NewLine + sb;
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/medidas/repouso_todas.txt", res);
    return res;
  }
  static float Voltas(Vector3[] w, byte[] cls, int[] tri, int nv, List<int> dentro) {
    var costura = new bool[nv];
    for (int t = 0; t + 2 < tri.Length; t += 3) { int a = tri[t], b = tri[t + 1], c = tri[t + 2]; if (a >= nv || b >= nv || c >= nv) continue;
      bool temB = cls[a] == 1 || cls[b] == 1 || cls[c] == 1, temT = cls[a] == 2 || cls[b] == 2 || cls[c] == 2; if (temB && temT) { costura[a] = costura[b] = costura[c] = true; } }
    var viz = (bool[])costura.Clone();
    for (int t = 0; t + 2 < tri.Length; t += 3) { int a = tri[t], b = tri[t + 1], c = tri[t + 2]; if (a >= nv || b >= nv || c >= nv) continue; if (costura[a] || costura[b] || costura[c]) { viz[a] = viz[b] = viz[c] = true; } }
    var grade = new Dictionary<Vector3Int, List<int>>(); const float C = 0.15f; var tv = new List<Vector3>();
    for (int t = 0; t + 2 < tri.Length; t += 3) { int a = tri[t], b = tri[t + 1], c = tri[t + 2]; if (a >= nv || b >= nv || c >= nv) continue;
      if (cls[a] != 2 || cls[b] != 2 || cls[c] != 2) continue; var k = Vector3Int.FloorToInt((w[a] + w[b] + w[c]) / 3f / C); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(t); }
    for (int i = 0; i < nv; i++) if (cls[i] == 2) tv.Add(w[i]);
    float pior = 0f;
    for (int i = 0; i < nv; i++) {
      if (cls[i] != 1 || viz[i]) continue; var p = w[i]; var k = Vector3Int.FloorToInt(p / C); double wn = 0; bool perto = false;
      for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
        if (grade.TryGetValue(k + new Vector3Int(x, y, z), out var l)) { perto = true; foreach (int t in l) wn += AnguloSolido(w[tri[t]] - p, w[tri[t + 1]] - p, w[tri[t + 2]] - p); }
      if (!perto || System.Math.Abs(wn / (4.0 * System.Math.PI)) <= 0.5) continue;
      float dmin = float.MaxValue; foreach (var q in tv) { float d = (q - p).sqrMagnitude; if (d < dmin) dmin = d; }
      dentro?.Add(i); dmin = Mathf.Sqrt(dmin); if (dmin > pior) pior = dmin;
    }
    return pior;
  }  static double AnguloSolido(Vector3 a, Vector3 b, Vector3 c) {
    double la = a.magnitude, lb = b.magnitude, lc = c.magnitude;
    double num = Vector3.Dot(a, Vector3.Cross(b, c));
    double den = la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(a, c) * lb + Vector3.Dot(b, c) * la;
    return 2.0 * System.Math.Atan2(num, den);
  }}
