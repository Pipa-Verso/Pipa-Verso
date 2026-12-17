// t35 PROVA 4 (rodada 4, 13/11): roda DEPOIS do t35_base4_apl.cs (base sob a cerca), num Play NOVO. Igual à t35_prova3.cs + o cartão "Clique para jogar" fica transparente durante as fotos (na fase C ele
// cobria o centro de todas as fotos). Roda DEPOIS do t35_frente3_apl.cs (Play novo). Saída prova4.txt e fotos/r4_*.png.
// t35 PROVA 2 (rodada 2, 12/11): igual à t35_prova.cs + (a) fala do Digo desligada durante as fotos (na fase B as 4 fotos saíram com o
// rosto do Digo); (b) os pontos da base da cerca SEM APOIO (116 na fase B) são listados por trecho, e cada um é medido de novo 6 cm para
// DENTRO da laje: se lá tem apoio é só a quina (a balaustrada passa 1-5 cm da borda do muro, não aparece), se não tem é VÃO DE VERDADE;
// (c) conferência da câmera. Saída prova4.txt e fotos/r4_*.png.
// t35 (12/11/2026) — PROVA dentro de um Play JÁ ABERTO com a cidade carregada (não entra/sai do Play, não grava nada, não troca save).
// Laje de terra da Laje Nova: balaustrada no ar (bloco da laje tinha sido jogado a 4,8 km pelo r1_trocar.cs) -> bloco restaurado.
// Roda em corrotina (~45 s): fotos ANTES (bloco desligado SÓ neste Play) e DEPOIS, de baixo e de cima do degrau, + medições.
// Resultado: tools/agentes_12-11/t35_cerca/prova.txt e fotos em tools/agentes_12-11/t35_cerca/fotos/play_*.png
using UnityEngine; using System.Collections; using System.Linq; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  // ---- 12/11 rodada 2: a fala aberta do Digo ("Esse é o Marreco...") toma a câmera no Dialogo.LateUpdate e estragou TODAS as fotos
  // da fase B (todas saíram com o rosto do Digo). Desliga o Dialogo e esconde o cartão SÓ durante a prova; devolve no fim
  // (não mexe na fila de falas nem no fim da missão).
  static readonly System.Collections.Generic.List<(Behaviour d, bool en, GameObject[] o, bool[] at)> dlg = new System.Collections.Generic.List<(Behaviour, bool, GameObject[], bool[])>();
  static string DialogoFora() {
    InicioFora(); dlg.Clear(); int abertos = 0; var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var objs = new System.Collections.Generic.List<GameObject>();
      foreach (var campo in new[] { "painel", "canto" }) { var rt = typeof(PipaVerse.Demo.Dialogo).GetField(campo, BF)?.GetValue(d) as RectTransform; if (rt) objs.Add(rt.gameObject); }
      if (d.Ativo) throw new System.Exception("ABORTADO: a fala do Digo continua aberta — rode db_modo_livre.cs e fechar_dialogo.cs antes desta prova");
      var at = new bool[objs.Count]; for (int i = 0; i < at.Length; i++) at[i] = objs[i].activeSelf;
      dlg.Add((d, d.enabled, objs.ToArray(), at));
      d.enabled = false; foreach (var o in objs) o.SetActive(false); }
    return $"fala aberta desligada durante a prova: {abertos} (Dialogo na cena: {dlg.Count})";
  }
  static void DialogoVolta() { InicioVolta(); foreach (var x in dlg) { if (!x.d) continue; for (int i = 0; i < x.o.Length; i++) if (x.o[i]) x.o[i].SetActive(x.at[i]); x.d.enabled = x.en; } dlg.Clear(); }
  // a câmera ficou onde a prova mandou? (alvo no centro da tela = ninguém tomou a câmera)
  static string Cam(Vector3 alvo) { var c = Camera.main; if (!c) return "sem câmera"; var v = alvo - c.transform.position; float ang = Vector3.Angle(c.transform.forward, v);
    return $"câmera em {c.transform.position.ToString("F1")}, alvo a {v.magnitude:F1} m e {ang:F0}° do centro{(ang > 25f ? " — FORA DO QUADRO, foto não vale" : "")}"; }
  // devolve o jogador num chão SECO (na fase B ele acabou dentro do lago depois do t04): se p0 está na água, vai para a calçada do Centro
  static readonly Vector3 SECO = new Vector3(318.33f, 0.04f, 404.54f);
  static void ChaoSeco(PipaVerse.Jogador jog, Vector3 p0) {
    var alvo = PipaVerse.AguaMundo.Nivel(p0) == null ? p0 : SECO;
    if (Physics.Raycast(alvo + Vector3.up * 3f, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore)) alvo.y = h.point.y + 0.05f;
    jog.Teleportar(alvo);
  }
  // 13/11 rodada 3: o cartão "Clique para jogar" (HudUI.start, aparece quando o editor perde o foco) cobria o CENTRO de todas as fotos
  // da fase C. A HudUI liga/desliga o objeto todo quadro, então ele fica só transparente (CanvasGroup alpha 0) durante a prova.
  static CanvasGroup cgInicio; static bool cgNovo; static float cgAlfa;
  static void InicioFora() {
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return;
    var rt = typeof(PipaVerse.UI.HudUI).GetField("start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(hud) as RectTransform; if (!rt) return;
    cgInicio = rt.GetComponent<CanvasGroup>(); cgNovo = !cgInicio; if (cgNovo) cgInicio = rt.gameObject.AddComponent<CanvasGroup>(); cgAlfa = cgInicio.alpha; cgInicio.alpha = 0f;
  }
  static void InicioVolta() { if (!cgInicio) return; if (cgNovo) Object.Destroy(cgInicio); else cgInicio.alpha = cgAlfa; cgInicio = null; }
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/";
  static GameObject[] Laje() => Resources.FindObjectsOfTypeAll<Transform>().Where(x => (x.name == "Laje_Principal_Base" || x.name == "Laje_Caixa_e_Floreiras" || x.name == "T35_Base_Cerca")
      && x.parent && x.parent.name == "Bairro_LajeNova" && x.gameObject.scene.IsValid()).Select(x => x.gameObject).ToArray();
  static float Chao(float x, float z, float de = 40f) => Physics.Raycast(new Vector3(x, de, z), Vector3.down, out var h, 80f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!j) return "sem Jogo (cidade não carregada)";
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) if (d.Ativo) return "ABORTADO: a fala do Digo continua aberta — rode db_modo_livre.cs e fechar_dialogo.cs antes";
    System.IO.File.WriteAllText(D + "prova4.txt", "rodando " + System.DateTime.Now + "\n");
    j.StartCoroutine(Rodar(j)); return "prova t35 iniciada (~45 s) -> " + D + "prova4.txt";
  }
  static string Medir(StringBuilder sb, string rot) {
    // fundo da balaustrada na laje: menor y por célula de 0,25 m; raio 4 cm por dentro, ignorando a própria cerca
    var g = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Guarda_corpos"); var mf = g.GetComponent<MeshFilter>(); var t = g.transform; var col = g.GetComponent<Collider>();
    var cel = new Dictionary<(int, int), Vector3>();
    foreach (var lv in mf.sharedMesh.vertices) { var w = t.TransformPoint(lv); if (w.x < -110 || w.x > -49.5f || w.z < 368 || w.z > 396 || w.y < 14.9f) continue;
      var k = (Mathf.FloorToInt(w.x / 0.25f), Mathf.FloorToInt(w.z / 0.25f)); if (!cel.TryGetValue(k, out var o) || w.y < o.y) cel[k] = w; }
    int n = 0, vao = 0, vaoReal = 0; float mx = 0, mxReal = 0; var trechos = new Dictionary<(int, int), (int, int, float)>();
    foreach (var kv in cel) { float mloc = 1e9f; for (int a = -2; a <= 2; a++) for (int c = -2; c <= 2; c++) if (cel.TryGetValue((kv.Key.Item1 + a, kv.Key.Item2 + c), out var q)) mloc = Mathf.Min(mloc, q.y);
      var p = kv.Value; if (p.y > mloc + 0.01f) continue; n++;
      var hs = Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider != col).OrderBy(h => h.distance).ToArray();
      float gap = hs.Length > 0 ? hs[0].distance - 0.3f : 30f; if (gap > 0.05f) { vao++; mx = Mathf.Max(mx, gap);
        var dentro = new Vector3(-79.8f, p.y, 382.6f) - p; dentro.y = 0; var p2 = p + dentro.normalized * 0.06f;
        var h2 = Physics.RaycastAll(p2 + Vector3.up * 0.3f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider != col).OrderBy(h => h.distance).ToArray();
        float gap2 = h2.Length > 0 ? h2[0].distance - 0.3f : 30f; if (gap2 > 0.05f) { vaoReal++; mxReal = Mathf.Max(mxReal, gap2); }
        var kk = (Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)); if (!trechos.TryGetValue(kk, out var tr)) tr = (0, 0, 0f); trechos[kk] = (tr.Item1 + 1, tr.Item2 + (gap2 > 0.05f ? 1 : 0), Mathf.Max(tr.Item3, gap2)); } }
    var r = $"{rot}: base da cerca da laje {n} pontos, sem apoio (>5 cm) {vao}, maior vão {mx:F2} m | 6 cm para dentro: VÃO DE VERDADE {vaoReal} (maior {mxReal:F2} m), só quina {vao - vaoReal}";
    var reais = trechos.Where(kv => kv.Value.Item2 > 0).OrderByDescending(kv => kv.Value.Item2).ToList();
    r += $" || trechos de 1 m com vão de verdade: {reais.Count}: " + string.Join(" ; ", reais.Take(15).Select(kv => $"x{kv.Key.Item1}..{kv.Key.Item1 + 1} z{kv.Key.Item2}..{kv.Key.Item2 + 1}: {kv.Value.Item2} pts, {kv.Value.Item3:F2} m"));
    // raio horizontal de baixo (rua, 1 m acima) contra a frente da laje
    foreach (var x in new[] { -85f, -75.7f, -65f }) { float y0 = Chao(x, 362f, 14f); var o = new Vector3(x, y0 + 1f, 362f);
      r += Physics.Raycast(o, Vector3.forward, out var hh, 20f, ~0, QueryTriggerInteraction.Ignore) ? $" | raio x{x} -> {hh.collider.name} z{hh.point.z:F2}" : $" | raio x{x} -> nada (passa por baixo da cerca)"; }
    sb.AppendLine(r); return r;
  }
  static IEnumerator Rodar(PipaVerse.Jogo j) {
    var sb = new StringBuilder(); sb.AppendLine("t35_prova4 " + System.DateTime.Now.ToString("HH:mm:ss") + " | " + DialogoFora()); var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p0 = jog.Posicao;
    var olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    var nova = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/T35_Base_Cerca"); sb.AppendLine(nova ? $"base nova T35_Base_Cerca: {nova.GetComponent<Renderer>().bounds.min:F2}..{nova.GetComponent<Renderer>().bounds.max:F2}, colisor {(nova.GetComponent<Collider>() ? "sim" : "NÃO")}" : "base nova T35_Base_Cerca NÃO ACHADA (cena carregada antes da aplicação?)");
    var laje = Laje(); sb.AppendLine($"objetos da laje: {laje.Length} " + string.Join(", ", laje.Select(l => $"{l.name} {l.GetComponent<Renderer>().bounds.min:F1}..{l.GetComponent<Renderer>().bounds.max:F1}")));
    IEnumerator Foto(Vector3 alvo, float seg, string nome) { for (float t = 0; t < seg; t += Time.unscaledDeltaTime) { olhar.Invoke(j, new object[] { alvo, false, 0f }); yield return null; }
      ScreenCapture.CaptureScreenshot(D + "fotos/r4_" + nome + ".png"); for (int i = 0; i < 3; i++) { olhar.Invoke(j, new object[] { alvo, false, 0f }); yield return null; } sb.AppendLine("foto " + D + "fotos/r4_" + nome + ".png | " + Cam(alvo)); }
    void Ir(float x, float z) { float y = Chao(x, z); jog.Teleportar(new Vector3(x, y + 0.05f, z)); }
    // DEPOIS (como ficou)
    Medir(sb, "DEPOIS");
    Ir(-71f, 361f); yield return new WaitForSecondsRealtime(1.5f);
    yield return Foto(new Vector3(-76f, 14.6f, 370f), 1.5f, "play_depois_baixo");
    Ir(-75f, 362f); yield return new WaitForSecondsRealtime(1f);
    yield return Foto(new Vector3(-84f, 15.2f, 370f), 1.5f, "play_depois_baixo_trecho_x-84");
    Ir(-74f, 362f); yield return new WaitForSecondsRealtime(1f);
    yield return Foto(new Vector3(-73.3f, 15.4f, 368.9f), 1.5f, "play_depois_mureta_x-73");
    Ir(-62f, 362f); yield return new WaitForSecondsRealtime(1f);
    yield return Foto(new Vector3(-67f, 15.2f, 370f), 1.5f, "play_depois_baixo_trecho_x-67");
    Ir(-92f, 381f); yield return new WaitForSecondsRealtime(2f);
    sb.AppendLine($"jogador posto em cima da laje (-92;381): pés y {jog.Posicao.y:F2} depois de 2 s (topo da laje 15,25 = está em pé nela)");
    yield return Foto(new Vector3(-101f, 15.8f, 375.5f), 1.5f, "play_depois_cima_oeste");
    yield return Foto(new Vector3(-75.7f, 15.8f, 370f), 1.5f, "play_depois_cima_ponta");
    // ANTES (bloco desligado só neste Play = como estava desde 21/10)
    Ir(-71f, 361f); yield return new WaitForSecondsRealtime(1f);
    foreach (var l in laje) l.SetActive(false); yield return new WaitForSecondsRealtime(0.5f);
    Medir(sb, "ANTES (bloco desligado)");
    yield return Foto(new Vector3(-76f, 14.6f, 370f), 1.5f, "play_antes_baixo");
    foreach (var l in laje) l.SetActive(true); yield return new WaitForSecondsRealtime(0.5f);
    ChaoSeco(jog, p0); DialogoVolta(); sb.AppendLine("jogador devolvido a " + p0 + "; bloco religado: " + string.Join(",", laje.Select(l => l.activeSelf)));
    sb.AppendLine("FIM " + System.DateTime.Now);
    System.IO.File.WriteAllText(D + "prova4.txt", sb.ToString());
  }
}
