using UnityEngine; using System.Collections.Generic;
// T21 (21/10/2026) — SÓ FOTO, fora do Play. Corpo vestido real do jogador (exportado do jogo em 20/10, tools/barbearia/dados/
// teste_q10/q30.bin) + capa AJUSTADA pela classe do jogo (PipaVerse.Demo.CapaAjusteCorpo, já com a grade nova), em 2 quadros do
// laço sentado e 3 ângulos. Tudo HideAndDontSave, longe do mapa (y=+400), apagado no fim. A cena não é alterada nem salva.
// Mede também: vértices do pano DENTRO do corpo (raio pela normal do triângulo mais perto) e folga mínima.
public static class Script {
  static Vector3[] LerV(System.IO.BinaryReader r) { int n = r.ReadInt32(); var v = new Vector3[n]; for (int i = 0; i < n; i++) v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return v; }
  static int[] LerI(System.IO.BinaryReader r) { int n = r.ReadInt32(); var v = new int[n]; for (int i = 0; i < n; i++) v[i] = r.ReadInt32(); return v; }
  static int[] Arestas(int[] tri) {
    var s = new HashSet<long>();
    for (int i = 0; i < tri.Length; i += 3) for (int e = 0; e < 3; e++) { int a = tri[i + e], b = tri[i + (e + 1) % 3]; if (a > b) { var x = a; a = b; b = x; } s.Add(((long)a << 32) | (uint)b); }
    var r = new int[s.Count * 2]; int k = 0; foreach (var x in s) { r[k++] = (int)(x >> 32); r[k++] = (int)(x & 0xffffffff); } return r; }
  static GameObject Parte(string n, Vector3[] v, int[] t, Material m, Transform pai) {
    var go = new GameObject(n); go.hideFlags = HideFlags.HideAndDontSave; go.transform.SetParent(pai, false);
    var me = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; me.vertices = v; me.triangles = t; me.RecalculateNormals(); me.RecalculateBounds();
    go.AddComponent<MeshFilter>().sharedMesh = me; go.AddComponent<MeshRenderer>().sharedMaterial = m; return go; }
  public static string Run() {
    string D = "D:/Pipa Verse/Pipa-Verse/tools/barbearia/dados/";
    string P = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T21_barbearia_quadro_toalha/provas/";
    var pele = PipaVerse.Pipa.MaterialLit(new Color(0.55f, 0.42f, 0.36f), 0.3f);
    var pano = PipaVerse.Pipa.MaterialLit(new Color(0.025f, 0.025f, 0.03f), 0.45f); pano.SetFloat("_Cull", 0f);
    var gola = PipaVerse.Pipa.MaterialLit(new Color(0.012f, 0.012f, 0.014f), 0.2f); gola.SetFloat("_Cull", 0f);
    var cg = new GameObject("t21_cam_tmp"); cg.hideFlags = HideFlags.HideAndDontSave; var cam = cg.AddComponent<Camera>();
    cam.fieldOfView = 30; cam.nearClipPlane = 0.05f; cam.farClipPlane = 50; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.82f, 0.84f, 0.86f);
    var lg = new GameObject("t21_luz_tmp"); lg.hideFlags = HideFlags.HideAndDontSave; var luz = lg.AddComponent<Light>(); luz.type = LightType.Directional; luz.intensity = 1.6f; lg.transform.rotation = Quaternion.Euler(35, 150, 0);
    string res = "";
    foreach (var k in new[] { 10, 30 }) {
      Vector3[] V, capa, golaV; int[] F, TC, TG; bool[] po; Vector3 pesc;
      using (var r = new System.IO.BinaryReader(System.IO.File.OpenRead(D + "teste_q" + k + ".bin"))) {
        V = LerV(r); F = LerI(r); po = new bool[V.Length]; for (int i = 0; i < V.Length; i++) po[i] = r.ReadByte() != 0;
        capa = LerV(r); golaV = LerV(r); TC = LerI(r); TG = LerI(r); pesc = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
      var aj = new PipaVerse.Demo.CapaAjusteCorpo(V, F, po);
      var g2 = aj.Liso(golaV, TG, Arestas(TG), PipaVerse.Demo.CapaAjusteCorpo.FOLGA_GOLA, false, 6, 4, 0.5f, pesc);
      var c2 = aj.Liso(capa, TC, Arestas(TC), PipaVerse.Demo.CapaAjusteCorpo.FOLGA, true, 12, 8, 0.6f, pesc);
      // medição independente: ponto mais perto do corpo por força bruta (amostra de 1 em 3 vértices) e lado pela normal
      int dentro = 0; float folgaMin = 1f;
      for (int i = 0; i < c2.Length; i += 3) {
        float best = 1e9f; Vector3 bc = default, bn = default;
        for (int f = 0; f < F.Length; f += 3) {
          Vector3 a = V[F[f]], b = V[F[f + 1]], c = V[F[f + 2]];
          var cen = (a + b + c) / 3f; if ((cen - c2[i]).sqrMagnitude > 0.0064f) continue;
          var q = Mais(c2[i], a, b, c); float d = (q - c2[i]).sqrMagnitude;
          if (d < best) { best = d; bc = q; bn = Vector3.Cross(b - a, c - a).normalized; } }
        if (best > 1e8f) continue;
        float s = Vector3.Dot(c2[i] - bc, bn); if (s < 0f) dentro++; if (s < folgaMin) folgaMin = s; }
      res += $"q{k}: pano {c2.Length} vért (medidos {c2.Length / 3 + 1}) dentro do corpo={dentro}, folga mínima {folgaMin * 1000f:0.0} mm\n";
      var raiz = new GameObject("t21_capa_tmp"); raiz.hideFlags = HideFlags.HideAndDontSave; raiz.transform.position = new Vector3(0, 400, 0);
      Parte("corpo", V, F, pele, raiz.transform); Parte("pano", c2, TC, pano, raiz.transform); Parte("gola", g2, TG, gola, raiz.transform);
      var centro = raiz.transform.position + pesc + new Vector3(0, -0.35f, 0);
      var vistas = new (string, Vector3, float)[] { ("frente", new Vector3(0, 0.15f, 1f), 2.6f), ("lado", new Vector3(1f, 0.1f, 0.25f), 2.6f), ("pescoco_zoom", new Vector3(0.35f, 0.35f, 1f), 0.9f) };
      foreach (var (n, dir, dist) in vistas) {
        var alvo = n == "pescoco_zoom" ? raiz.transform.position + pesc : centro;
        cg.transform.position = alvo + dir.normalized * dist; cg.transform.LookAt(alvo);
        var rt = RenderTexture.GetTemporary(900, 900, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var t = new Texture2D(900, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); t.Apply();
        var f = P + $"capa_q{k:000}_{n}.png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); res += f + "\n";
        RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); }
      foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>()) Object.DestroyImmediate(mf.sharedMesh);
      Object.DestroyImmediate(raiz);
    }
    Object.DestroyImmediate(cg); Object.DestroyImmediate(lg); Object.DestroyImmediate(pele); Object.DestroyImmediate(pano); Object.DestroyImmediate(gola);
    return res; }
  static Vector3 Mais(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
    Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0f && d2 <= 0f) return a;
    Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0f && d4 <= d3) return b;
    float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
    Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0f && d5 <= d6) return c;
    float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
    float va = d3 * d6 - d5 * d4; if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
    float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den); }
}
