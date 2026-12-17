// G1 (20/10/2026): gera as malhas de lâminas do capim alto e da grama baixa (assets, não mexe na cena).
// Cada lâmina = fita curva (arco por gravidade), afinando até a ponta, torcida; capim A tem hastes com panícula (cacho de sementes).
// Formato de vértice para PipaVerse/CapimVento: POSITION = linha central, TANGENT.xyz = meia largura, UV = (lado, s), COLOR = (altura, fase, secura).
using UnityEngine; using UnityEditor; using System.Collections.Generic;
public static class Script {
  const string DIR = "Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/Malhas/";
  class M { public List<Vector3> v = new(), n = new(); public List<Vector4> t = new(); public List<Vector2> uv = new(); public List<Color> c = new(); public List<int> i = new(); }
  static System.Random R;
  static float U(float a, float b) => a + (float)R.NextDouble() * (b - a);

  // uma lâmina partindo de p0, inclinada "lean" para fora na direção az, arqueando "bend" a mais até a ponta
  static Vector3 Lamina(M m, Vector3 p0, float az, float lean, float bend, float L, float hw, int S, float twist, float fase, float seco, float perfilBase = 0.75f) {
    var o = new Vector3(Mathf.Cos(az), 0, Mathf.Sin(az)); var side0 = new Vector3(-Mathf.Sin(az), 0, Mathf.Cos(az));
    int b0 = m.v.Count; var p = p0; Vector3 dir = Vector3.up;
    for (int r = 0; r <= S; r++) {
      float s = (float)r / S;
      if (r > 0) { float sm = (r - 0.5f) / S; float ang = lean + bend * Mathf.Pow(sm, 1.6f); var dm = Vector3.up * Mathf.Cos(ang) + o * Mathf.Sin(ang); p += dm * (L / S); if (p.y < 0.008f) p.y = 0.008f; }
      float ag = lean + bend * Mathf.Pow(s, 1.6f); dir = (Vector3.up * Mathf.Cos(ag) + o * Mathf.Sin(ag)).normalized;
      float w = hw * Mathf.Pow(1f - s, 0.85f) * (perfilBase + (1.6f - perfilBase) * s * (1f - s));
      var side = Quaternion.AngleAxis(twist * s * Mathf.Rad2Deg, dir) * side0;
      var nn = Vector3.Cross(dir, side).normalized;
      for (int k = 0; k < 2; k++) { m.v.Add(p); m.n.Add(nn); m.t.Add(new Vector4(side.x * w, side.y * w, side.z * w, 1)); m.uv.Add(new Vector2(k == 0 ? -1 : 1, s)); m.c.Add(new Color(0, fase, seco, 1)); }
      if (r > 0) { int a = b0 + (r - 1) * 2; m.i.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
    }
    return p;
  }

  static Mesh Fechar(M m, string nome, float alturaRef, float balancoExtra) {
    float ymax = 0; foreach (var p in m.v) ymax = Mathf.Max(ymax, p.y);
    float k = alturaRef / ymax;
    for (int j = 0; j < m.v.Count; j++) { m.v[j] *= k; var t = m.t[j]; m.t[j] = new Vector4(t.x * k, t.y * k, t.z * k, 1); var c = m.c[j]; c.r = Mathf.Clamp01(m.v[j].y / alturaRef); m.c[j] = c; }
    var me = new Mesh { name = nome }; me.SetVertices(m.v); me.SetNormals(m.n); me.SetTangents(m.t); me.SetUVs(0, m.uv); me.SetColors(m.c); me.SetTriangles(m.i, 0);
    var b = me.bounds; b.Expand(new Vector3(balancoExtra, 0.05f, balancoExtra)); me.bounds = b;
    me.UploadMeshData(false);
    var cam = DIR + nome + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(cam)) AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(me, cam);
    return me;
  }

  // capim alto: folhas compridas arqueadas; "hastes" com panícula (capim com semente)
  static Mesh Capim(string nome, int seed, float raioBase, int folhas, int S, float hwMin, float hwMax, float bendMin, float bendMax, int hastes, int Sh, int espig, float largura) {
    R = new System.Random(seed); var m = new M();
    for (int f = 0; f < folhas; f++) {
      float az = U(0, Mathf.PI * 2), rr = Mathf.Pow(U(0, 1), 1.6f) * raioBase;   // v8: lâminas concentradas no centro
      var p0 = new Vector3(Mathf.Cos(az) * rr, 0, Mathf.Sin(az) * rr);
      float L = U(0.42f, 0.82f), lean = U(0.06f, 0.55f) * (0.6f + rr * 3f);
      float bend = U(bendMin, bendMax) * (0.5f + L);
      Lamina(m, p0, az + U(-0.35f, 0.35f), lean, bend, L, U(hwMin, hwMax) * largura, S, U(-0.9f, 0.9f), U(0, 1), U(0, 1));
    }
    for (int h = 0; h < hastes; h++) {
      float az = U(0, Mathf.PI * 2); var p0 = new Vector3(Mathf.Cos(az) * 0.02f, 0, Mathf.Sin(az) * 0.02f);
      float fase = U(0, 1);
      var topo = Lamina(m, p0, az, U(0.04f, 0.22f), U(0.05f, 0.25f), U(0.80f, 1.0f), 0.0016f * largura, Sh, 0, fase, 0.95f, 1.0f);
      for (int e = 0; e < espig; e++) {
        float a2 = U(0, Mathf.PI * 2); float y = -U(0.0f, 0.14f);
        Lamina(m, topo + new Vector3(0, y, 0), a2, U(0.5f, 1.1f), U(0.3f, 0.7f), U(0.05f, 0.10f), 0.0024f * largura, 2, 0, fase, 1.0f, 0.9f);
      }
    }
    return Fechar(m, nome, 0.65f, 0.15f);
  }

  static Mesh Grama(string nome, int seed, int folhas, int S, float raio, float leanMin, float leanMax, float hwMin, float hwMax, float largura) {
    R = new System.Random(seed); var m = new M();
    for (int f = 0; f < folhas; f++) {
      float az = U(0, Mathf.PI * 2), rr = Mathf.Sqrt(U(0, 1)) * raio;
      var p0 = new Vector3(Mathf.Cos(az) * rr, 0, Mathf.Sin(az) * rr);
      float L = U(0.08f, 0.17f);
      Lamina(m, p0, az + U(-0.6f, 0.6f), U(leanMin, leanMax), U(0.15f, 0.7f), L, U(hwMin, hwMax) * largura, S, U(-0.6f, 0.6f), U(0, 1), U(0, 1), 0.8f);
    }
    return Fechar(m, nome, 0.10f, 0.03f);
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    System.IO.Directory.CreateDirectory(DIR);
    var ms = new[] {
      Capim("G1_CapimA_perto", 11, 0.16f, 16, 6, 0.0055f, 0.0100f, 0.35f, 1.30f, 2, 6, 5, 1.0f),
      Capim("G1_CapimA_longe", 11, 0.16f, 12, 3, 0.0055f, 0.0100f, 0.35f, 1.30f, 1, 3, 2, 1.8f),
      Capim("G1_CapimB_perto", 23, 0.14f, 12, 6, 0.0080f, 0.0130f, 0.70f, 1.75f, 0, 0, 0, 1.0f),
      Capim("G1_CapimB_longe", 23, 0.14f, 10, 3, 0.0080f, 0.0130f, 0.70f, 1.75f, 0, 0, 0, 1.5f),
      Capim("G1_CapimBaixo_perto", 53, 0.22f, 14, 5, 0.0070f, 0.0110f, 0.50f, 1.40f, 0, 0, 0, 1.0f),
      Capim("G1_CapimBaixo_longe", 53, 0.22f, 7, 3, 0.0070f, 0.0110f, 0.50f, 1.40f, 0, 0, 0, 1.5f),
      Grama("G1_GramaC_perto", 37, 38, 3, 0.15f, 0.08f, 0.70f, 0.0040f, 0.0065f, 1.0f),
      Grama("G1_GramaC_longe", 37, 14, 2, 0.15f, 0.08f, 0.70f, 0.0040f, 0.0065f, 1.5f),
      Grama("G1_GramaD_perto", 41, 28, 3, 0.18f, 0.35f, 1.05f, 0.0040f, 0.0065f, 1.0f),
      Grama("G1_GramaD_longe", 41, 10, 2, 0.18f, 0.35f, 1.05f, 0.0040f, 0.0065f, 1.5f),
    };
    AssetDatabase.SaveAssets();
    var s = ""; foreach (var me in ms) s += $"{me.name}={me.GetIndexCount(0) / 3}t/{me.vertexCount}v ";
    return s;
  }
}
