// t25 (12/11) PROVA — roda DENTRO de um Play já aberto com a cidade carregada (não entra/sai do Play, não grava nada no projeto).
// "Prédio do fundo bugado e o mais da frente mostrando por dentro" (foto t25_predios_fundo_dentro.png: avenida do Centro com canteiro).
// 1) percorre a avenida central do Centro (x≈379, canteiro com árvores) e o bulevar (z≈405) com a câmera do jogo (3ª pessoa),
//    tirando um print em cada ponto -> agentes_12-11/t25_predios/fotos/prova_<ARG>_<ponto>.png (ARG = antes/depois);
// 2) no fim, "foto de raio" das fachadas dos prédios da avenida (só leitura) -> fotos/raio/<ARG>_*.png e <ARG>.txt.
// Uso: sed "s#@ARG@#antes#" t25_prova.cs > t25_prova_r.cs; bash rs.sh t25_prova_r.cs 60  -> ~2 min; pronto quando existir fotos/raio/<ARG>.txt
using UnityEngine; using System.Linq; using System.Text; using System.Collections; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@";
  const string NOMES = "Predio_Q15_044,Predio_Q21_045,Predio_Q21_115,Predio_Q22_056,Predio_Q22_074,Predio_Q4_015,Predio_Q9_013,Torre_T11_SO_torre_leste,Torre_T12_SE_torre_av,Torre_T3_NE_torre_vidro_escura,Torre_T5_NE_torre_baixa,Torre_T7_SO_torre_azul,Predio_sanzio_-_predio,Predio_T31_B116,Predio_T31_53,Predio_15_nine_story_building_of_the_post_soviet,Predio_55_textured_3_story_plaster_building,Predio_T31_131,Predio_137_pr_dio_para_sketchfab,Predio_Q4_036,Predio_Q21_065,Predio_Q21_046,Predio_Q4_038,Predio_Q15_102,Predio_Q10_103,Predio_Q21_048,Predio_Q22_073,Predio_Q22_067,Predio_Q9_014,Predio_Q21_047,Predio_Q21_023,Predio_93_mega_moduler_apartment_building";
  // x; z; yaw (graus, 0 = norte −Z, 90 = leste +X); pitch; nome
  static readonly string[] PONTOS = {
    "386;240;180;0.18;av_sul_z240", "386;275;180;0.18;av_sul_z275", "386;315;180;0.18;av_sul_z315", "386;355;180;0.18;av_sul_z355",
    "386;395;180;0.18;av_sul_z395", "386;440;180;0.18;av_sul_z440", "386;480;180;0.18;av_sul_z480",
    "372;520;0;0.18;av_norte_z520", "372;480;0;0.18;av_norte_z480", "372;440;0;0.18;av_norte_z440", "372;400;0;0.18;av_norte_z400",
    "372;355;0;0.18;av_norte_z355", "372;315;0;0.18;av_norte_z315", "372;275;0;0.18;av_norte_z275",
    "225;397;90;0.18;bul_leste_x225", "300;397;90;0.18;bul_leste_x300", "430;397;90;0.18;bul_leste_x430",
    "520;414;270;0.18;bul_oeste_x520", "440;414;270;0.18;bul_oeste_x440", "330;414;270;0.18;bul_oeste_x330" };
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo (cidade não carregada)";
    var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
    var pasta = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/fotos/";
    var volta = jog.Posicao;
    IEnumerator R() {
      var ci = System.Globalization.CultureInfo.InvariantCulture;
      foreach (var p in PONTOS) {
        var a = p.Split(';'); var pos = new Vector3(float.Parse(a[0], ci), 0.1f, float.Parse(a[1], ci));
        if (Physics.Raycast(pos + Vector3.up * 2.5f, Vector3.down, out var h, 6f)) pos.y = h.point.y;
        jog.Teleportar(pos); float yaw = float.Parse(a[2], ci) * Mathf.Deg2Rad, pit = float.Parse(a[3], ci);
        for (float t = 0; t < 3.5f; t += Time.unscaledDeltaTime) { rig.yaw = yaw; rig.pitch = pit; yield return null; }
        ScreenCapture.CaptureScreenshot(pasta + "prova_" + ARG + "_" + a[4] + ".png");
        for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) { rig.yaw = yaw; rig.pitch = pit; yield return null; }
      }
      jog.Teleportar(volta); yield return null;
      Raio.Fazer(NOMES, ARG);
    }
    j.StartCoroutine(R()); return "prova t25 rodando (" + PONTOS.Length + " pontos, ~2 min); fim = fotos/raio/" + ARG + ".txt";
  }
}
public static class Raio {
  public static string Fazer(string ARG, string PRE) {
    var sb = new StringBuilder(); var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    foreach (var nome in ARG.Split(',')) {
      var t = todos.FirstOrDefault(x => x.name == nome); if (t == null) { sb.Append(nome + ":nao achei; "); continue; }
      var V = new List<Vector3>(); var cull = new List<int>();
      foreach (var r in t.GetComponentsInChildren<MeshRenderer>(false)) {
        if (!r.enabled || r.name.EndsWith("_LOD1")) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
        var m = mf.sharedMesh; Vector3[] vs; try { vs = m.vertices; } catch { continue; } if (vs.Length == 0) continue;
        var M = r.localToWorldMatrix; bool esp = M.determinant < 0;
        for (int s = 0; s < m.subMeshCount && s < r.sharedMaterials.Length; s++) {
          var mat = r.sharedMaterials[s]; if (!mat || mat.renderQueue >= 3000) continue;
          int c = 2; if (mat.HasProperty("_Cull")) c = (int)mat.GetFloat("_Cull");
          var ix = m.GetTriangles(s);
          for (int i = 0; i < ix.Length; i += 3) { V.Add(M.MultiplyPoint3x4(vs[ix[i]])); if (esp) { V.Add(M.MultiplyPoint3x4(vs[ix[i + 2]])); V.Add(M.MultiplyPoint3x4(vs[ix[i + 1]])); } else { V.Add(M.MultiplyPoint3x4(vs[ix[i + 1]])); V.Add(M.MultiplyPoint3x4(vs[ix[i + 2]])); } cull.Add(c); }
        }
      }
      int nt = cull.Count; if (nt == 0) { sb.Append(nome + ":sem malha; "); continue; }
      var b = new Bounds(V[0], Vector3.zero); foreach (var v in V) b.Encapsulate(v);
      sb.Append($"{nome} tri={nt} caixa={b.min:F0}..{b.max:F0}: ");
      // lados: 0 de -X olhando +X, 1 de +X, 2 de -Z, 3 de +Z
      string[] ln = { "deMenosX", "deMaisX", "deMenosZ", "deMaisZ" };
      for (int lado = 0; lado < 4; lado++) {
        int eixo = lado < 2 ? 0 : 2, outro = lado < 2 ? 2 : 0; float sin = (lado % 2 == 0) ? 1 : -1;
        var D = Vector3.zero; D[eixo] = sin; float passo = 0.25f;
        int W = Mathf.CeilToInt(b.size[outro] / passo), H = Mathf.CeilToInt(b.size.y / passo);
        // balde por célula de 1 m (y, w)
        int BW = Mathf.CeilToInt(b.size[outro]) + 1, BH = Mathf.CeilToInt(b.size.y) + 1; var bal = new List<int>[BW * BH];
        for (int k = 0; k < nt; k++) { Vector3 a = V[3 * k], bb = V[3 * k + 1], cc = V[3 * k + 2];
          int y0 = Mathf.Clamp((int)(Mathf.Min(a.y, bb.y, cc.y) - b.min.y), 0, BH - 1), y1 = Mathf.Clamp((int)(Mathf.Max(a.y, bb.y, cc.y) - b.min.y), 0, BH - 1);
          int w0 = Mathf.Clamp((int)(Mathf.Min(a[outro], bb[outro], cc[outro]) - b.min[outro]), 0, BW - 1), w1 = Mathf.Clamp((int)(Mathf.Max(a[outro], bb[outro], cc[outro]) - b.min[outro]), 0, BW - 1);
          for (int y = y0; y <= y1; y++) for (int w = w0; w <= w1; w++) { var l = bal[y * BW + w] ??= new List<int>(); l.Add(k); } }
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false); int ok = 0, dentro = 0, vaza = 0, furo = 0;
        for (int iy = 0; iy < H; iy++) for (int iw = 0; iw < W; iw++) {
          float y = b.min.y + (iy + 0.5f) * passo, w = b.min[outro] + (iw + 0.5f) * passo;
          var o = Vector3.zero; o.y = y; o[outro] = w; o[eixo] = sin > 0 ? b.min[eixo] - 1 : b.max[eixo] + 1;
          var l = bal[Mathf.Clamp((int)(y - b.min.y), 0, BH - 1) * BW + Mathf.Clamp((int)(w - b.min[outro]), 0, BW - 1)];
          float best = 1e9f; int bk = -1;
          if (l != null) foreach (var k in l) { Vector3 v0 = V[3 * k], e1 = V[3 * k + 1] - v0, e2 = V[3 * k + 2] - v0; var h = Vector3.Cross(D, e2); float det = Vector3.Dot(e1, h);
            if (Mathf.Abs(det) < 1e-9f) continue; float f = 1 / det; var s = o - v0; float u = f * Vector3.Dot(s, h); if (u < 0 || u > 1) continue;
            var q = Vector3.Cross(s, e1); float vv = f * Vector3.Dot(D, q); if (vv < 0 || u + vv > 1) continue; float tt = f * Vector3.Dot(e2, q); if (tt > 1e-4f && tt < best) { best = tt; bk = k; } }
          Color c; int px = sin > 0 ? iw : W - 1 - iw; if (lado >= 2) px = sin > 0 ? W - 1 - iw : iw;
          if (bk < 0) { c = new Color(0.16f, 0.35f, 0.9f); furo++; }
          else { var n = Vector3.Cross(V[3 * bk + 1] - V[3 * bk], V[3 * bk + 2] - V[3 * bk]).normalized; float d = Vector3.Dot(n, D);
            // Unity: frente = enrolamento horário visto pela câmera -> normal geométrica (Cross) aponta PARA a câmera = d < 0? (Unity usa mão esquerda)
            bool frente = d < 0.2f; // raspando (|d|<0,2: quina/laje fina) conta como parede
            if (frente) { float g = 0.35f + 0.55f * Mathf.Abs(d); c = new Color(g, g, g); ok++; }
            else if (cull[bk] == 0) { c = new Color(1f, 0.6f, 0f); dentro++; } else { c = new Color(0.9f, 0.1f, 0.1f); vaza++; } }
          tex.SetPixel(px, iy, c); }
        System.IO.File.WriteAllBytes($"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/fotos/raio/{PRE}_{nome}_{ln[lado]}.png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        sb.Append($"{ln[lado]} ok={ok} dentro={dentro} vaza={vaza} furo={furo}; ");
      }
      sb.Append(" | ");
    }
    System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/fotos/raio/{PRE}.txt", sb.ToString());
    return sb.ToString();
  }
}
