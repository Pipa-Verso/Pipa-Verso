using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Text; using System.Reflection;
// P04_PELE_BRACO (25/11): mede, SEM mudar nada, a pele do braço do JOGADOR dentro do tronco enquanto ele empina (a pipa dele é
// lançada como o a9_soltar: Pipa.Lancar + Jogo.empinando). Mesmo teste do p07_medir (malhas sem WardrobeGear, número de voltas
// contra os triângulos do tronco, sem a costura + 1 aresta). Arg "segundos". Grava medidas/JOG8_resumo.txt.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string MED = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/medidas/";
  static double t0, dur; static Transform raiz; static PipaVerse.Pipa pipa; static Animator an; static Mesh tmp;
  static int quadros, comPele; static float pior; static int abdMin = 999, abdMax = -999; static StringBuilder log = new StringBuilder();
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "PARAR_MEMORIA";
    dur = double.Parse("@ARG@", System.Globalization.CultureInfo.InvariantCulture);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t = typeof(PipaVerse.Jogo);
    pipa = (PipaVerse.Pipa)t.GetField("pipa", F).GetValue(j); var jog = (PipaVerse.Jogador)t.GetField("jogador", F).GetValue(j);
    if (!pipa.InWorld) { pipa.Lancar(jog.PosicaoMao()); t.GetField("empinando", F).SetValue(j, true); }
    raiz = jog.transform; an = null; foreach (var a in raiz.GetComponentsInChildren<Animator>()) if (a.isHuman) { an = a; break; }
    quadros = comPele = 0; pior = 0f; abdMin = 999; abdMax = -999; log.Clear(); t0 = EditorApplication.timeSinceStartup;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return $"rodando {dur} s; pipa {pipa.state}; animator humano {(an != null ? an.name : "NÃO ACHADO")}";
  }
  static bool Braco(string n) => (n.Contains("Arm") || n.Contains("Hand")) && !n.Contains("Shoulder");
  static bool Tronco(string n) => n.Contains("Spine") || n.Contains("Hips") || n.Contains("Chest") || n.Contains("Neck");
  static double Ang(Vector3 a, Vector3 b, Vector3 c) { double la = a.magnitude, lb = b.magnitude, lc = c.magnitude;
    return 2.0 * System.Math.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(a, c) * lb + Vector3.Dot(b, c) * la); }
  static void Passo() {
    if (!Application.isPlaying || EditorApplication.timeSinceStartup - t0 > dur) { EditorApplication.update -= Passo; Fim(); return; }
    if (pipa.state != PipaVerse.EstadoPipa.Voando) return;
    int dentroQ = 0; float piorQ = 0f;
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null || smr.name.StartsWith("WardrobeGear")) continue;
      if (tmp == null) tmp = new Mesh(); smr.BakeMesh(tmp, false); var v = tmp.vertices; var bw = smr.sharedMesh.boneWeights; var bs = smr.bones; var tri = smr.sharedMesh.triangles;
      var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
      int nv = Mathf.Min(v.Length, bw.Length); var cls = new byte[nv]; var w = new Vector3[nv];
      for (int i = 0; i < nv; i++) { w[i] = m.MultiplyPoint3x4(v[i]); var b = bs[bw[i].boneIndex0]; if (b == null) continue; cls[i] = Braco(b.name) ? (byte)1 : Tronco(b.name) ? (byte)2 : (byte)0; }
      var cost = new bool[nv];
      for (int q = 0; q + 2 < tri.Length; q += 3) { int a = tri[q], b = tri[q + 1], c = tri[q + 2]; if (a >= nv || b >= nv || c >= nv) continue;
        bool tb = cls[a] == 1 || cls[b] == 1 || cls[c] == 1, tt = cls[a] == 2 || cls[b] == 2 || cls[c] == 2; if (tb && tt) cost[a] = cost[b] = cost[c] = true; }
      var viz = (bool[])cost.Clone();
      for (int q = 0; q + 2 < tri.Length; q += 3) { int a = tri[q], b = tri[q + 1], c = tri[q + 2]; if (a >= nv || b >= nv || c >= nv) continue; if (cost[a] || cost[b] || cost[c]) viz[a] = viz[b] = viz[c] = true; }
      var grade = new Dictionary<Vector3Int, List<int>>(); const float C = 0.15f; var tv = new List<Vector3>();
      for (int q = 0; q + 2 < tri.Length; q += 3) { int a = tri[q], b = tri[q + 1], c = tri[q + 2]; if (a >= nv || b >= nv || c >= nv) continue;
        if (cls[a] != 2 || cls[b] != 2 || cls[c] != 2) continue; var k = Vector3Int.FloorToInt((w[a] + w[b] + w[c]) / 3f / C); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(q); }
      for (int i = 0; i < nv; i++) if (cls[i] == 2) tv.Add(w[i]);
      for (int i = 0; i < nv; i++) {
        if (cls[i] != 1 || viz[i]) continue; var p = w[i]; var k = Vector3Int.FloorToInt(p / C); double wn = 0; bool perto = false;
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
          if (grade.TryGetValue(k + new Vector3Int(x, y, z), out var l)) { perto = true; foreach (int q in l) wn += Ang(w[tri[q]] - p, w[tri[q + 1]] - p, w[tri[q + 2]] - p); }
        if (!perto || System.Math.Abs(wn / (4.0 * System.Math.PI)) <= 0.5) continue;
        float dmin = float.MaxValue; foreach (var qv in tv) { float d = (qv - p).sqrMagnitude; if (d < dmin) dmin = d; }
        dentroQ++; piorQ = Mathf.Max(piorQ, Mathf.Sqrt(dmin)); }
    }
    quadros++; if (dentroQ > 0) comPele++; pior = Mathf.Max(pior, piorQ);
    if (an != null) { var la = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var lf = an.GetBoneTransform(HumanBodyBones.LeftLowerArm); var hips = an.GetBoneTransform(HumanBodyBones.Hips); var neck = an.GetBoneTransform(HumanBodyBones.Neck); var ra = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
      if (la && lf && hips && neck && ra) { var up = (neck.position - hips.position).normalized; var right = ra.position - la.position; right = (right - up * Vector3.Dot(right, up)).normalized;
        var sup = (lf.position - la.position).normalized; int abd = Mathf.RoundToInt(Mathf.Atan2(-Vector3.Dot(sup, right), -Vector3.Dot(sup, up)) * Mathf.Rad2Deg); abdMin = Mathf.Min(abdMin, abd); abdMax = Mathf.Max(abdMax, abd); } }
    if (dentroQ > 0 && log.Length < 4000) log.AppendLine($"  {EditorApplication.timeSinceStartup - t0:F1}s pele {dentroQ} v dentro, prof {piorQ * 1000f:F1} mm");
  }
  static void Fim() {
    System.IO.File.WriteAllText(MED + "JOG8_resumo.txt", $"== P04_PELE_BRACO: JOGADOR empinando (nada mudado), {dur} s\nquadros medidos (pipa voando): {quadros}; quadros com pele do braço dentro do tronco: {comPele}; pior {pior * 1000f:F1} mm; abd do ombro esquerdo {abdMin}…{abdMax}°\n" + log);
  }
}
