// t25 PROVA4 (rodada4 13/11 03:00): a prova3 (Fase D, 01:50) rodou com a TELA DE CARREGAMENTO da cidade ainda na frente (87%, 'Chamando os
// moradores') — câmera parada em (-2;9;73), fotos inválidas. Agora espera a câmera do jogo seguir o jogador (a ≤ 15 m dele por 3 s seguidos,
// até 240 s) antes de começar; se não seguir, ABORTA sem foto.
// t25 PROVA3 (rodada3 13/11 02:10): as fotos prova2_antes + a lista de prédios na tela mostram que o print do Eduardo é a avenida central
// no sentido +Z (minimapa com o N atrás), saindo do cruzamento z≈270: à direita Predio_Q9_013 (venezianas + vitrine da loja = t12) e Q9_014
// (Reais: caixilho branco + ar-condicionado), ao fundo T31_B116 (faixas de laje brancas, ~100 m = LOD1 do t07) e as torres de faixa lisa (t22).
// Esta prova repete o enquadramento do print (pista da esquerda, x 372–376, câmera do jogo) para conferir depois das correções t12/t07.
// t25 PROVA2 (rodada2, 12/11 23:40) — roda DENTRO de um Play já aberto com a cidade (não entra/sai do Play, não grava nada no projeto).
// Corrige a prova 1 (21:53): o diálogo do Digo estava aberto e a câmera do diálogo cobriu as 20 fotos; a "foto de raio" pegava só o 1º
// objeto com o nome do prédio e pulava malhas sem leitura (Reais com 406 triângulos). Agora:
//  - fecha qualquer diálogo a cada quadro (Dialogo.Cancelar) e ABORTA se ele continuar aberto; esconde o cartão "Clique para jogar";
//  - em cada ponto, além da foto, IDENTIFICA os prédios na tela (área de tela de cada prédio da lista, lado esquerdo/direito);
//  - raio: junta TODOS os objetos com o nome e conta as peças puladas (malha sem leitura);
//  - no fim põe o jogador em chão seco (avenida x=372 z=300), nunca no lago.
// ARG: antes | depois. Saída: t25_predios/fotos/prova4_<ARG>_<ponto>.png, fotos/prova4_<ARG>.txt (FIM = acabou), fotos/raio/<ARG>2_*.png
using UnityEngine; using System.Linq; using System.Text; using System.Collections; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string ARG = "depois";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/fotos/";
  const string NOMES = "Predio_Q15_044,Predio_Q21_045,Predio_Q21_115,Predio_Q22_056,Predio_Q22_074,Predio_Q4_015,Predio_Q9_013,Torre_T11_SO_torre_leste,Torre_T12_SE_torre_av,Torre_T3_NE_torre_vidro_escura,Torre_T5_NE_torre_baixa,Torre_T7_SO_torre_azul,Predio_sanzio_-_predio,Predio_T31_B116,Predio_T31_53,Predio_15_nine_story_building_of_the_post_soviet,Predio_55_textured_3_story_plaster_building,Predio_T31_131,Predio_137_pr_dio_para_sketchfab,Predio_Q4_036,Predio_Q21_065,Predio_Q21_046,Predio_Q4_038,Predio_Q15_102,Predio_Q10_103,Predio_Q21_048,Predio_Q22_073,Predio_Q22_067,Predio_Q9_014,Predio_Q21_047,Predio_Q21_023,Predio_93_mega_moduler_apartment_building";
  static readonly string[] PONTOS = {
    "374;250;180;0.10;print_z250", "374;258;180;0.10;print_z258", "374;266;180;0.10;print_z266", "376;262;170;0.12;print_z262_dir",
    "372;240;175;0.10;print_z240", "374;280;185;0.10;print_z280" };
  static StringBuilder sb = new StringBuilder();
  static void Log(string s) { sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} {s}"); System.IO.File.WriteAllText(PASTA + "prova4_" + ARG + ".txt", sb.ToString()); }
  static bool FecharDialogos() { bool aberto = false;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { if (d.Ativo) d.Cancelar(); if (d.Ativo) aberto = true; }
    return aberto; }
  static void SemCartao() { var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return;
    var f = typeof(PipaVerse.UI.HudUI).GetField("start", BindingFlags.Instance | BindingFlags.NonPublic); var st = f?.GetValue(hud) as Component; if (st) st.gameObject.SetActive(false); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo (cidade não carregada)";
    sb.Clear(); System.IO.Directory.CreateDirectory(PASTA + "raio");
    if (FecharDialogos()) { Log("ABORTADO: diálogo continua aberto"); return "ABORTADO: diálogo aberto"; }
    var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
    var nomes = NOMES.Split(',');
    var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    var predios = nomes.Select(n => (n, rs: todos.Where(t => t.name == n).SelectMany(t => t.GetComponentsInChildren<Renderer>(false)).Where(r => r.enabled).ToArray())).Where(x => x.rs.Length > 0).ToList();
    Log($"prova4 '{ARG}': {predios.Count}/{nomes.Length} prédios achados; início jogador {jog.Posicao}; hora {PipaVerse.CicloDiaNoite.Hora:F2}");
    IEnumerator R() {
      { var p0 = new Vector3(374f, 0.3f, 250f); if (Physics.Raycast(p0 + Vector3.up * 3f, Vector3.down, out var h0, 8f)) p0.y = h0.point.y; jog.Teleportar(p0);
        float seguido = 0f, total = 0f;
        while (seguido < 3f) { total += Time.unscaledDeltaTime; if (total > 240f) { Log("ABORTADO: a câmera do jogo não seguiu o jogador em 240 s (cidade ainda carregando?)"); yield break; }
          var cm = Camera.main; seguido = cm && Vector3.Distance(cm.transform.position, jog.Posicao) < 15f ? seguido + Time.unscaledDeltaTime : 0f; FecharDialogos(); yield return null; }
        Log($"câmera seguindo o jogador (esperei {total:F0} s)"); }
      var ci = System.Globalization.CultureInfo.InvariantCulture; PipaVerse.CicloDiaNoite.DefinirHora(16.3f);
      foreach (var p in PONTOS) {
        var a = p.Split(';'); var pos = new Vector3(float.Parse(a[0], ci), 0.1f, float.Parse(a[1], ci));
        if (Physics.Raycast(pos + Vector3.up * 2.5f, Vector3.down, out var h, 6f)) pos.y = h.point.y;
        jog.Teleportar(pos); float yaw = float.Parse(a[2], ci) * Mathf.Deg2Rad, pit = float.Parse(a[3], ci);
        for (float t = 0; t < 3.5f; t += Time.unscaledDeltaTime) { if (FecharDialogos()) { Log("ABORTADO: diálogo reabriu em " + a[4]); yield break; } rig.yaw = yaw; rig.pitch = pit; SemCartao(); yield return null; }
        rig.yaw = yaw; rig.pitch = pit; SemCartao(); yield return new WaitForEndOfFrame();
        var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(PASTA + "prova4_" + ARG + "_" + a[4] + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
        // quem aparece: área de tela (fração) da caixa de cada prédio, cortada pela tela, e o lado (E/D)
        var cam = Camera.main; var vis = new List<(string n, float area, string lado, float dist)>();
        foreach (var (n, rs) in predios) {
          var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
          float x0 = 1, x1 = 0, y0 = 1, y1 = 0; bool frente = false;
          for (int k = 0; k < 8; k++) { var c = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z);
            var v = cam.WorldToViewportPoint(c); if (v.z <= 0.1f) continue; frente = true; x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y); }
          if (!frente) continue; x0 = Mathf.Clamp01(x0); x1 = Mathf.Clamp01(x1); y0 = Mathf.Clamp01(y0); y1 = Mathf.Clamp01(y1);
          float ar = (x1 - x0) * (y1 - y0); if (ar < 0.01f) continue;
          vis.Add((n, ar, (x0 + x1) * 0.5f < 0.5f ? "E" : "D", Vector3.Distance(cam.transform.position, b.ClosestPoint(cam.transform.position)))); }
        Log($"{a[4]}: jogador {jog.Posicao:F0} cam {cam.transform.position:F0} | na tela: " + string.Join(", ", vis.OrderByDescending(v => v.area).Take(6).Select(v => $"{v.n}[{v.lado} {v.area:P0} {v.dist:F0}m]")));
        for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime) { rig.yaw = yaw; rig.pitch = pit; yield return null; }
      }
      var seco = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 10f)) seco.y = hs.point.y + 0.05f;
      jog.Teleportar(seco); yield return null;
      Log($"FIM — jogador em chão seco {jog.Posicao:F1}");
    }
    j.StartCoroutine(R()); return "prova4 t25 rodando (" + PONTOS.Length + " pontos + raio, ~2,5 min); fim = linha FIM em fotos/prova4_" + ARG + ".txt";
  }
}
public static class Raio {
  public static string Fazer(string ARG, string PRE) {
    var sb = new StringBuilder(); var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    foreach (var nome in ARG.Split(',')) {
      var ts = todos.Where(x => x.name == nome).ToArray(); if (ts.Length == 0) { sb.Append(nome + ":nao achei; "); continue; } int pulados = 0;
      var V = new List<Vector3>(); var cull = new List<int>();
      foreach (var r in ts.SelectMany(t => t.GetComponentsInChildren<MeshRenderer>(false))) {
        if (!r.enabled || r.name.EndsWith("_LOD1")) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
        var m = mf.sharedMesh; Vector3[] vs; try { vs = m.vertices; } catch { pulados++; continue; } if (vs.Length == 0) { pulados++; continue; }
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
      sb.Append($"{nome} objetos={ts.Length} pulados={pulados} tri={nt} caixa={b.min:F0}..{b.max:F0}: ");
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
