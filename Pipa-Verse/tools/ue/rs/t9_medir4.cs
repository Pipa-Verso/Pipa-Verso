// SÓ MEDE (cópia da parte D do t9_corrigir4.cs; na linha do meio-fio ±2 cm vale calçada ou rampa)
// T9 20/10/2026 (4ª passada, liberada pelo coordenador). Atômico, só fora do Play: aplica, salva a cena, mede.
//  A) Meio-fio da CIDADE TODA: faces verticais das submalhas Meio_fio* com a frente virada para dentro da calçada (material de duas faces →
//     aparecem escuras da rua) são viradas para a rua (vértices duplicados, normal invertida, tangente com w invertido; material/UV iguais).
//     Fora: nomes com _T14, LN_RuaCurva_*, e malhas criadas hoje por outros agentes (asset com data de criação 20/10), exceto a Calcadas.
//  B) Rampas da mecânica: as abas (laterais inclinadas) refeitas como superfície lisa (smoothstep, grade de 1,5 cm, normais contínuas, sem
//     vinco) e as duas abas do pilar UNIDAS num só rebaixo (x -6,50..-5,50) que passa por cima da faixa branca.
//  C) Pedras da guia: tirada a guia em todo o trecho rebaixado (x -10,45..-1,60); as 2 pedras das pontas cortadas com a ponta CHANFRADA
//     (guia descendo, sem face escura em pé); juntas de 3 cm entre pedras fechadas (as faces das juntas apareciam como riscos pretos).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ANTES = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T9/antes4/";
  const float YM1 = 58.95f, BASE = -0.05f, ASF = 0.03f, CH = 0.16f;
  static int[] par; static int Raiz(int a) { while (par[a] != a) a = par[a] = par[par[a]]; return a; } static void Une(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) par[a] = b; }
  static List<Vector2> linha;
  static float ZC(float x) { if (x <= linha[0].x) return linha[0].y; for (int i = 1; i < linha.Count; i++) if (x <= linha[i].x) return Mathf.Lerp(linha[i-1].y, linha[i].y, (x - linha[i-1].x) / (linha[i].x - linha[i-1].x)); return linha[linha.Count-1].y; }
  static float S(float s) { s = Mathf.Clamp01(s); return s * s * (3f - 2f * s); }
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static void Backup(string assetPath) { if (string.IsNullOrEmpty(assetPath)) return; var dst = ANTES + assetPath.Replace('/', '_'); if (!File.Exists(dst)) File.Copy(Path.GetFullPath(assetPath), dst); }

  // ------------------------------------------------ A) meio-fio
  static int Virar(Mesh cm, Matrix4x4 CM, int sMF, out int ja) {
    var v = new List<Vector3>(); cm.GetVertices(v); var n = new List<Vector3>(); cm.GetNormals(n); var tg = new List<Vector4>(); cm.GetTangents(tg);
    var uvs = new List<List<Vector2>>(); for (int c = 0; c < 8; c++) { var u = new List<Vector2>(); cm.GetUVs(c, u); uvs.Add(u); } var cor = new List<Color>(); cm.GetColors(cor);
    var t = cm.GetTriangles(sMF); int vir = 0; ja = 0;
    for (int i = 0; i < t.Length; i += 3) {
      Vector3 a = CM.MultiplyPoint3x4(v[t[i]]), b = CM.MultiplyPoint3x4(v[t[i+1]]), c = CM.MultiplyPoint3x4(v[t[i+2]]);
      var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-10f) continue; nn.Normalize(); if (Mathf.Abs(nn.y) > 0.3f) continue;
      var ce = (a + b + c) / 3f; float yt = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
      var p = ce + nn * 0.15f; p.y = yt + 1f; var q = ce - nn * 0.15f; q.y = yt + 1f;
      if (!Physics.Raycast(p, Vector3.down, out var h1, 3f) || !Physics.Raycast(q, Vector3.down, out var h2, 3f)) continue;
      if (!(h1.point.y > h2.point.y + 0.05f)) { ja++; continue; }
      int[] nv = new int[3];
      for (int k = 0; k < 3; k++) { int o = t[i + k]; nv[k] = v.Count; v.Add(v[o]); n.Add(n.Count > o ? -n[o] : -nn); if (tg.Count > 0) tg.Add(new Vector4(tg[o].x, tg[o].y, tg[o].z, -tg[o].w)); for (int u = 0; u < 8; u++) if (uvs[u].Count > 0) uvs[u].Add(uvs[u][o]); if (cor.Count > 0) cor.Add(cor[o]); }
      t[i] = nv[0]; t[i+1] = nv[2]; t[i+2] = nv[1]; vir++;
    }
    if (vir > 0) {
      if (v.Count > 65000) cm.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
      cm.SetVertices(v); if (n.Count == v.Count) cm.SetNormals(n); if (tg.Count == v.Count) cm.SetTangents(tg); for (int u = 0; u < 8; u++) if (uvs[u].Count == v.Count) cm.SetUVs(u, uvs[u]); if (cor.Count == v.Count) cm.SetColors(cor);
      cm.SetTriangles(t, sMF, false); EditorUtility.SetDirty(cm);
    }
    return vir;
  }

  // ------------------------------------------------ B) peça lisa (aba / rebaixo do pilar)
  class Constr { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int> t = new List<int>(); }
  static void Tri(Constr k, int a, int b, int c, Vector3 fora) { var cr = Vector3.Cross(k.v[b] - k.v[a], k.v[c] - k.v[a]); if (Vector3.Dot(cr, fora) >= 0) { k.t.Add(a); k.t.Add(b); k.t.Add(c); } else { k.t.Add(a); k.t.Add(c); k.t.Add(b); } }
  static int V(Constr k, Vector3 p, Vector3 n, Vector2 uv) { k.v.Add(p); k.n.Add(n); k.uv.Add(uv); return k.v.Count - 1; }
  static void Peca(Constr k, float xa, float xb, System.Func<float, float> hc) {
    System.Func<float, float, Vector3> Pt = (x, tt) => { float z0 = ZC(x); return new Vector3(x, ASF + (hc(x) - ASF) * (1f - tt), z0 + tt * (YM1 - z0)); };
    int nx = Mathf.CeilToInt((xb - xa) / 0.015f), nz = 16; var id = new int[nx + 1, nz + 1];
    for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) {
      float x = Mathf.Lerp(xa, xb, i / (float)nx), tt = j / (float)nz; const float e = 0.002f;
      var tx = Pt(x + e, tt) - Pt(x - e, tt); var tz = Pt(x, Mathf.Min(1, tt + e)) - Pt(x, Mathf.Max(0, tt - e));
      var nn = Vector3.Cross(tz, tx).normalized; if (nn.y < 0) nn = -nn; var p = Pt(x, tt); id[i, j] = V(k, p, nn, new Vector2(p.x, p.z));
    }
    for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { int a = id[i,j], b = id[i+1,j], c = id[i+1,j+1], d = id[i,j+1]; Tri(k, a, b, c, Vector3.up); Tri(k, a, c, d, Vector3.up); }
    // frente (t=1, +z), fundo (t=0, -z): faixas de x
    foreach (var lado in new[]{ 1f, 0f }) { var fora = lado > 0.5f ? Vector3.forward : Vector3.back; int ant0 = -1, ant1 = -1;
      for (int i = 0; i <= nx; i++) { float x = Mathf.Lerp(xa, xb, i / (float)nx); var top = Pt(x, lado); var bot = new Vector3(top.x, BASE, top.z);
        int a = V(k, top, fora, new Vector2(top.x, top.y)), b = V(k, bot, fora, new Vector2(bot.x, bot.y)); if (ant0 >= 0) { Tri(k, ant0, a, b, fora); Tri(k, ant0, b, ant1, fora); } ant0 = a; ant1 = b; } }
    // pontas (x=xa, -x) e (x=xb, +x)
    foreach (var (x, fora) in new[]{ (xa, Vector3.left), (xb, Vector3.right) }) { int ant0 = -1, ant1 = -1;
      for (int j = 0; j <= nz; j++) { var top = Pt(x, j / (float)nz); var bot = new Vector3(top.x, BASE, top.z);
        int a = V(k, top, fora, new Vector2(top.z, top.y)), b = V(k, bot, fora, new Vector2(bot.z, bot.y)); if (ant0 >= 0) { Tri(k, ant0, a, b, fora); Tri(k, ant0, b, ant1, fora); } ant0 = a; ant1 = b; } }
    // fundo (-y)
    { int ant0 = -1, ant1 = -1; for (int i = 0; i <= nx; i++) { float x = Mathf.Lerp(xa, xb, i / (float)nx); var p0 = new Vector3(x, BASE, ZC(x)); var p1 = new Vector3(x, BASE, YM1);
        int a = V(k, p0, Vector3.down, new Vector2(p0.x, p0.z)), b = V(k, p1, Vector3.down, new Vector2(p1.x, p1.z)); if (ant0 >= 0) { Tri(k, ant0, a, b, Vector3.down); Tri(k, ant0, b, ant1, Vector3.down); } ant0 = a; ant1 = b; } }
  }

  public static string Run(){
    
    var sb = new StringBuilder(); var cena = EditorSceneManager.GetActiveScene(); if (cena.name != "ReeloCity") return "ABORTADO cena " + cena.name;
    Directory.CreateDirectory(ANTES); 
    var hoje = System.DateTime.Now.Date;
    var cal = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas");
    // linha do meio-fio na frente da mecânica (antes de mexer em qualquer coisa)
    { var cm = cal.GetComponent<MeshFilter>().sharedMesh; var CM = cal.transform.localToWorldMatrix; int s = System.Array.FindIndex(cal.GetComponent<MeshRenderer>().sharedMaterials, m => m && m.name.StartsWith("Meio_fio"));
      var v = cm.vertices; var pts = new Dictionary<int, Vector2>(); foreach (var i in cm.GetTriangles(s)) { var p = CM.MultiplyPoint3x4(v[i]); if (p.x < -16 || p.x > 4 || p.z < 57.9f || p.z > 58.5f || Mathf.Abs(p.y - CH) > 0.01f) continue; pts[Mathf.RoundToInt(p.x * 100)] = new Vector2(p.x, p.z); }
      linha = pts.Values.OrderBy(p => p.x).ToList(); }

    Physics.SyncTransforms();
    { int raios = 0, furo = 0, fora = 0; var ex = new List<string>();
      for (float x = -12.5f; x <= 0.5f; x += 0.05f) for (float z = 57.6f; z <= 59.0f; z += 0.01f) { raios++;
        var hs = Physics.RaycastAll(new Vector3(x, 3, z), Vector3.down, 6).Where(h => h.collider.GetComponentInParent<Rigidbody>() == null && h.point.y < 0.5f).OrderBy(h => h.distance).ToArray();
        if (hs.Length == 0 || hs[0].point.y < 0.01f) { furo++; if (ex.Count < 8) ex.Add($"furo ({x:F2},{z:F2})"); continue; }
        float y = hs[0].point.y, zc = ZC(x), esp;
        if (Mathf.Abs(z - zc) < 0.02f) { if (y >= ASF - 0.005f && y <= 0.205f) continue; fora++; continue; }
        if (z < zc - 0.015f) { if (Mathf.Abs(y - CH) <= 0.02f || Mathf.Abs(y - 0.20f) <= 0.025f || (y > CH && y < 0.205f)) continue; fora++; if (ex.Count < 8) ex.Add($"calçada ({x:F2},{z:F2}) {hs[0].collider.name}@{y:F3}"); continue; }
        if (z > YM1 + 0.01f) { if (Mathf.Abs(y - ASF) > 0.02f) { fora++; if (ex.Count < 8) ex.Add($"asfalto ({x:F2},{z:F2}) {hs[0].collider.name}@{y:F3}"); } continue; }
        float tt = Mathf.InverseLerp(zc, YM1, z); float hc;
        if (x >= -10.45f && x <= -6.50f || x >= -5.50f && x <= -1.60f) hc = CH; else if (x > -10.80f && x < -10.45f) hc = ASF + (CH - ASF) * S((x + 10.80f) / 0.35f);
        else if (x > -6.50f && x < -5.50f) hc = -1; else if (x > -1.60f && x < -1.25f) hc = ASF + (CH - ASF) * S((-1.25f - x) / 0.35f); else hc = ASF;
        if (hc < 0) { if (y < ASF - 0.005f || y > CH + 0.01f) { fora++; if (ex.Count < 8) ex.Add($"pilar ({x:F2},{z:F2}) {y:F3}"); } continue; }
        esp = ASF + (hc - ASF) * (1f - tt); if (Mathf.Abs(y - esp) > 0.02f) { fora++; if (ex.Count < 8) ex.Add($"rampa ({x:F2},{z:F2}) {hs[0].collider.name}@{y:F3} esp {esp:F3}"); } }
      sb.AppendLine($"D) faixa da guia: {raios} raios; furos {furo}; fora do nível esperado (±2 cm) {fora}  {string.Join(" | ", ex)}"); }
    return sb.ToString();
  }
}
