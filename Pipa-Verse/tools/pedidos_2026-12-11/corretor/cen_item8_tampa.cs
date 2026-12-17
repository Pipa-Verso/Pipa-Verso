// Pedido 11/12 item 8 (CORRETOR, causa achada): a ponta sem saída da LN_R1_Q2_4 foi gerada desencontrada — o asfalto e pedaços de guia passam
// para fora do anel de calçada e uma parede reta de concreto (0,20–0,52) fecha a ponta: são as "abas escuras tortas" (com chifres nos cantos).
// Correção por regra (LOD0/1/2): corta a rua num plano perpendicular ao eixo (23,2°) e refaz a TAMPA REDONDA com a mesma seção do trecho reto:
// asfalto 7,04 m abaulado (0,26 na sarjeta, 0,32 no eixo, UV mundo/6), face da guia 0,26→0,40, calçada 3,01 m (lado sul) / 2,65 m (lado norte)
// 0,40→0,46 (UV mundo/2) e saia de concreto da borda até 0,20 (enterrada no chão 0,25). Emenda: a tampa começa 0,5 m antes do corte, 3 mm acima.
// 12/12/2026: + sarjeta de 0,36 m (Meio_fio) entre o asfalto e a guia, igual ao trecho reto. Reaplicar só sobre as malhas de antes da tampa
// (git HEAD: LN_R1_Q2_4_LOD*_2026-12-11.asset).
// ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static Vector3 D = new Vector3(Mathf.Cos(23.2f * Mathf.Deg2Rad), 0, Mathf.Sin(23.2f * Mathf.Deg2Rad)), Wd = new Vector3(-Mathf.Sin(23.2f * Mathf.Deg2Rad), 0, Mathf.Cos(23.2f * Mathf.Deg2Rad));
  static Vector3 O = new Vector3(146.46f, 0, 263.63f) + D * 4f; const float SJ = 0.36f, RA = 3.52f, WL = 3.01f, WR = 2.65f, E = 0.003f, U0 = -0.5f; const int N = 32;
  // ponto da borda a raio r no "ângulo" t (−1..1 ao longo do contorno: u<0 reto, u>=0 meio círculo): devolvemos uma lista de estações do contorno
  static List<(Vector3 dirOut, Vector3 baseP, float lado)> Contorno() { var l = new List<(Vector3, Vector3, float)>();
    l.Add((-Wd, O + D * U0, -1)); for (int i = 0; i <= N; i++) { float a = -90f + 180f * i / N; var d = Quaternion.AngleAxis(-a, Vector3.up) * D; l.Add((d, O, a / 90f)); } l.Add((Wd, O + D * U0, 1)); return l; }
  public static string Run() { bool ap = "@ARG@" == "APLICAR"; string r = "";
    for (int L = 0; L < 3; L++) { var go = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(x => x.name == "LN_R1_Q2_4_LOD" + L);
      var W = go.transform.localToWorldMatrix; var I = W.inverse; var m = go.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices.ToList(); var uv = m.uv.ToList(); var w = v.Select(p => W.MultiplyPoint3x4(p)).ToArray();
      var subs = new List<List<int>>(); int tirados = 0;
      for (int k = 0; k < m.subMeshCount; k++) { var t = m.GetTriangles(k); var keep = new List<int>(); for (int i = 0; i < t.Length; i += 3) { var c = (w[t[i]] + w[t[i+1]] + w[t[i+2]]) / 3f; var d = c - O; d.y = 0;
          if (Vector3.Dot(d, D) > 0 && d.magnitude < 14f) { tirados++; continue; } keep.AddRange(new[]{ t[i], t[i+1], t[i+2] }); } subs.Add(keep); }
      // geração
      int Add(Vector3 p, Vector2 u) { v.Add(I.MultiplyPoint3x4(p)); uv.Add(u); return v.Count - 1; }
      var C = Contorno(); var S0 = subs[0]; var S1 = subs[1]; var S2 = subs[2]; var S3 = subs[3];
      // asfalto: leque — centro de cada estação (no eixo, 0,32) até a sarjeta (0,26)
      for (int i = 0; i + 1 < C.Count; i++) { var a = C[i]; var b = C[i + 1];
        Vector3 Pa(float rr, float y, (Vector3 dirOut, Vector3 baseP, float lado) s) { var p = s.baseP + s.dirOut * rr; p.y = y; return p; }
        var ca = a.baseP; ca.y = 0.32f + E; var cb = b.baseP; cb.y = 0.32f + E; var ea = Pa(RA - SJ, 0.26f + E, a); var eb = Pa(RA - SJ, 0.26f + E, b);   // 12/12: o asfalto vai até a sarjeta
        int i0 = Add(ca, new Vector2(ca.x / 6, ca.z / 6)), i1 = Add(ea, new Vector2(ea.x / 6, ea.z / 6)), i2 = Add(eb, new Vector2(eb.x / 6, eb.z / 6)), i3 = Add(cb, new Vector2(cb.x / 6, cb.z / 6));
        S0.AddRange(new[]{ i0, i2, i1 }); if ((ca - cb).sqrMagnitude > 1e-6f) S0.AddRange(new[]{ i0, i3, i2 });
        float wa = Mathf.Lerp(WL, WR, (a.lado + 1) / 2), wb = Mathf.Lerp(WL, WR, (b.lado + 1) / 2);
        // 12/12/2026 (2ª volta, CQ/autoconferência: emenda visível com o trecho reto): a sarjeta de concreto (Meio_fio, 0,36 m a 0,26) entre o
        // asfalto e a guia, como no trecho reto da rua (medido: asfalto até 3,14 do centro, sarjeta 3,14–3,46, guia, calçada de 3,61 a 6,6)
        { var sa0 = Pa(RA - SJ, 0.26f + E, a); var sa1 = Pa(RA, 0.26f + E, a); var sb1 = Pa(RA, 0.26f + E, b); var sb0 = Pa(RA - SJ, 0.26f + E, b);
          int j0 = Add(sa0, new Vector2(sa0.x / 2, sa0.z / 2)), j1 = Add(sa1, new Vector2(sa1.x / 2, sa1.z / 2)), j2 = Add(sb1, new Vector2(sb1.x / 2, sb1.z / 2)), j3 = Add(sb0, new Vector2(sb0.x / 2, sb0.z / 2));
          S1.AddRange(new[]{ j0, j2, j1, j0, j3, j2 }); }
        // face da guia (de frente para o asfalto)
        var ga0 = Pa(RA, 0.26f + E, a); var ga1 = Pa(RA, 0.40f + E, a); var gb0 = Pa(RA, 0.26f + E, b); var gb1 = Pa(RA, 0.40f + E, b); float sa = i * 0.3f, sb = (i + 1) * 0.3f;
        int g0 = Add(ga0, new Vector2(sa, 0)), g1 = Add(ga1, new Vector2(sa, 0.3f)), g2 = Add(gb1, new Vector2(sb, 0.3f)), g3 = Add(gb0, new Vector2(sb, 0));
        S1.AddRange(new[]{ g0, g2, g1, g0, g3, g2 });
        // calçada
        var k0 = Pa(RA, 0.40f + E, a); var k1 = Pa(RA + wa, 0.46f + E, a); var k2 = Pa(RA + wb, 0.46f + E, b); var k3 = Pa(RA, 0.40f + E, b);
        int c0 = Add(k0, new Vector2(k0.x / 2, k0.z / 2)), c1 = Add(k1, new Vector2(k1.x / 2, k1.z / 2)), c2 = Add(k2, new Vector2(k2.x / 2, k2.z / 2)), c3 = Add(k3, new Vector2(k3.x / 2, k3.z / 2));
        S2.AddRange(new[]{ c0, c2, c1, c0, c3, c2 });
        // saia de concreto (de frente para fora)
        var s0 = Pa(RA + wa, 0.46f + E, a); var s1 = Pa(RA + wa, 0.20f, a); var s2 = Pa(RA + wb, 0.20f, b); var s3 = Pa(RA + wb, 0.46f + E, b);
        int q0 = Add(s0, new Vector2(sa / 4, 0.065f)), q1 = Add(s1, new Vector2(sa / 4, 0)), q2 = Add(s2, new Vector2(sb / 4, 0)), q3 = Add(s3, new Vector2(sb / 4, 0.065f));
        S3.AddRange(new[]{ q0, q1, q2, q0, q2, q3 }); }
      // conferir lado das faces pela normal (cima para pisos; para fora/dentro nas faces) e inverter se preciso
      int Fix(List<int> S, int from, System.Func<Vector3, Vector3, bool> ok) { int n = 0; var wv = v.Select(p => W.MultiplyPoint3x4(p)).ToList(); for (int i = from; i < S.Count; i += 3) { var A = wv[S[i]]; var B = wv[S[i+1]]; var Cc = wv[S[i+2]]; var nn = Vector3.Cross(B - A, Cc - A); if (!ok(nn, (A + B + Cc) / 3f)) { int tmp = S[i+1]; S[i+1] = S[i+2]; S[i+2] = tmp; n++; } } return n; }
      r += $"LOD{L}: tirados {tirados}; ";
      if (ap) { var cnt = new int[4]; // contar só os novos: pela posição na lista não dá; conferimos todos os triângulos novos de novo pelos índices >= vertexCount antigo
        int vOld = m.vertexCount; int inv = 0;
        foreach (var (S, kind) in new[]{ (S0, 0), (S1, 1), (S2, 2), (S3, 3) }) { var wv = v.Select(p => W.MultiplyPoint3x4(p)).ToList(); for (int i = 0; i < S.Count; i += 3) { if (S[i] < vOld) continue; var A = wv[S[i]]; var B = wv[S[i+1]]; var Cc = wv[S[i+2]]; var nn = Vector3.Cross(B - A, Cc - A); var ce = (A + B + Cc) / 3f; var o = ce - O; o.y = 0;
            bool ok = kind == 0 || kind == 2 || (kind == 1 && Mathf.Abs(nn.normalized.y) > 0.7f) ? nn.y > 0 : kind == 1 ? Vector3.Dot(nn, o) < 0 : Vector3.Dot(nn, o) > 0; if (!ok) { int tmp = S[i+1]; S[i+1] = S[i+2]; S[i+2] = tmp; inv++; } } }
        m.SetVertices(v); m.SetUVs(0, uv); for (int k = 0; k < subs.Count; k++) m.SetTriangles(subs[k], k); m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents(); EditorUtility.SetDirty(m); r += $"invertidos {inv}; "; } }
    if (ap) AssetDatabase.SaveAssets(); return r; } }
