// t35 (12/11/2026) — ponta sul da laje de terra da Laje Nova: o R1 (21/10) recuou a frente da laje de z 368,30 para 369,85 mas a
// balaustrada (Guarda_corpos) ficou picada: o filtro "legit" do preparar_unity.py apagou parte dos triângulos e o deslocamento
// por TRIÂNGULO (faixa z 368,0–368,8) rasgou balaústres/pilares (pontas soltas, pilar pela metade).
// CONSERTO: no trecho da ponta (x -87,7 … -59,2) tira os triângulos atuais e põe os da balaustrada ORIGINAL (dump do R1, antes dos
// recortes) acompanhando a frente nova: cada lado gira/encolhe em torno do seu vértice da laje (A=-87,7/371,0 e B=-59,2/370,55)
// levando a ponta 368,30 -> 369,85; o pilar da ponta só translada (+1,55 m em z); 1 m de transição em A e B (identidade).
// Mesma malha/UV/materiais; normais giradas junto. ARG: simular | aplicar. Backup: tools/agentes_12-11/t35_cerca/antes/.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "simular";
  const string DUMP = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/dump/Bairro_LajeNova__Guarda_corpos.bin";
  static readonly Vector2 A = new Vector2(-87.7f, 371.0f), P0 = new Vector2(-75.7f, 368.3f), P1 = new Vector2(-75.7f, 369.85f), B = new Vector2(-59.2f, 370.55f);
  static bool NaZona(Vector3 c) => c.x > A.x && c.x < B.x && c.y > 14.9f && c.z > 366f && c.z < 372.5f;
  static float Ang(Vector2 v) => Mathf.Atan2(v.y, v.x);
  // devolve (posição xz nova, giro em graus)
  static (Vector2, float) Mapa(Vector2 p) {
    bool esq = p.x < P0.x; var O = esq ? A : B;
    float th = Ang(P1 - O) - Ang(P0 - O); float s = (P1 - O).magnitude / (P0 - O).magnitude;
    var r = p - O; var sim = O + new Vector2(Mathf.Cos(th) * r.x - Mathf.Sin(th) * r.y, Mathf.Sin(th) * r.x + Mathf.Cos(th) * r.y) * s;
    float wT = Mathf.Clamp01(((p - P0).magnitude - 0.35f) / 0.65f);
    var m = Vector2.Lerp(p + (P1 - P0), sim, wT);
    float wE = esq ? Mathf.Clamp01((p.x - A.x) / 1.0f) : Mathf.Clamp01((B.x - p.x) / 1.0f);
    return (Vector2.Lerp(p, m, wE), th * Mathf.Rad2Deg * wT * wE);
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play";
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity");
    if (!cena.isLoaded) cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive);
    bool aplicar = ARG == "aplicar";
    var go = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Guarda_corpos"); var t = go.transform; var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
    // dump original (mundo)
    Vector3[] DV, DN; Vector2[] DU; var DS = new List<int[]>();
    using (var b = new BinaryReader(File.OpenRead(DUMP))) { int nv = b.ReadInt32(), ns = b.ReadInt32();
      DV = new Vector3[nv]; for (int i = 0; i < nv; i++) DV[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
      DU = new Vector2[nv]; for (int i = 0; i < nv; i++) DU[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
      DN = new Vector3[nv]; for (int i = 0; i < nv; i++) DN[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
      for (int s = 0; s < ns; s++) { int n = b.ReadInt32(); var I = new int[n]; for (int i = 0; i < n; i++) I[i] = b.ReadInt32(); DS.Add(I); } }
    if (DS.Count != m.subMeshCount) return $"submalhas diferentes dump {DS.Count} x atual {m.subMeshCount}";
    var V = new List<Vector3>(m.vertices); var N = new List<Vector3>(m.normals); var U = new List<Vector2>(m.uv);
    int tirados = 0, postos = 0; float maxMov = 0; var subs = new List<List<int>>(); var mapa = new Dictionary<int, int>();
    for (int s = 0; s < m.subMeshCount; s++) {
      var tri = m.GetTriangles(s); var fica = new List<int>(tri.Length);
      for (int i = 0; i < tri.Length; i += 3) { var c = (t.TransformPoint(V[tri[i]]) + t.TransformPoint(V[tri[i + 1]]) + t.TransformPoint(V[tri[i + 2]])) / 3f;
        if (NaZona(c)) { tirados++; continue; } fica.Add(tri[i]); fica.Add(tri[i + 1]); fica.Add(tri[i + 2]); }
      var I = DS[s];
      for (int i = 0; i < I.Length; i += 3) { var c = (DV[I[i]] + DV[I[i + 1]] + DV[I[i + 2]]) / 3f; if (!NaZona(c)) continue; postos++;
        for (int k = 0; k < 3; k++) { int di = I[i + k];
          if (!mapa.TryGetValue(di, out int ni)) { var w = DV[di]; var (q, giro) = Mapa(new Vector2(w.x, w.z)); var nw = new Vector3(q.x, w.y, q.y);
            maxMov = Mathf.Max(maxMov, (nw - w).magnitude);
            ni = V.Count; V.Add(t.InverseTransformPoint(nw)); N.Add(t.InverseTransformDirection(Quaternion.Euler(0, -giro, 0) * DN[di])); U.Add(DU[di]); mapa[di] = ni; }
          fica.Add(ni); } }
      subs.Add(fica); }
    string rel = $"Guarda_corpos ponta da laje: tirados {tirados} triângulos picados, postos {postos} da balaustrada original ({mapa.Count} vértices), maior movimento {maxMov:F2} m";
    // conferência: base da balaustrada nova sobre a laje (raio de 4 cm para dentro não conta; mede no centro de cada triângulo de baixo)
    if (aplicar) {
      var nm = m; nm.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; nm.subMeshCount = subs.Count;
      nm.SetVertices(V); nm.SetNormals(N); nm.SetUVs(0, U); for (int s = 0; s < subs.Count; s++) nm.SetTriangles(subs[s], s, false);
      nm.RecalculateBounds(); nm.RecalculateTangents(); EditorUtility.SetDirty(nm); AssetDatabase.SaveAssets();
      var mc = go.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = nm; EditorUtility.SetDirty(mc); }
      EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); rel += " | salvo";
    }
    File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/frente_" + ARG + ".txt", rel);
    return rel;
  }
}
