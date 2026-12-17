// o12e 13/11/2026 — fotos ANTES/DEPOIS dos materiais (roda DENTRO do Play com a cidade; não grava cena, .cs nem save).
// Modo em tools/agentes_2026-11-12/o12e_materiais/modo.txt: "antes" (acha os alvos pelo MATERIAL, escolhe ponto livre olhando para o sol,
// grava pontos.txt e fotografa) | "depois" (lê pontos.txt e fotografa nos MESMOS pontos). Hora fixa 11h. Fecha menu "Bem-vindo de volta",
// diálogo e cartão "Clique para jogar" antes de cada foto; espera os setores (até 35 s) depois de teleportar. Base: t18_prova4.cs.
using UnityEngine; using UnityEditor; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.IO;
using System.Linq; using System.Reflection; using System.Text;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12e_materiais/";
  static readonly CultureInfo IC = CultureInfo.InvariantCulture;
  static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static StringBuilder log = new StringBuilder(); static string modo;
  static void L(string s) { log.AppendLine($"{System.DateTime.Now:HH:mm:ss} {s}"); File.WriteAllText(DIR + "prova_" + modo + ".txt", log.ToString()); }
  const int MASK = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));
  // (nome do ponto, material-alvo exato, distâncias)
  static readonly (string, string, float[], Vector3)[] ALVOS = {   // + ponto de partida (bairro) para os setores carregarem
    ("postes", "EN_Aco_Galvanizado_compr", new[] { 20f, 10f }, new Vector3(369f, 0f, 291f)),
    ("favela", "CF_Tijolo_compr", new[] { 35f, 15f }, new Vector3(-10f, 0f, 323f)),
    ("postes_vila", "EN_Aco_Galvanizado_compr", new[] { 18f, 9f }, new Vector3(0f, 0f, -50f)),
  };
  // vistas fixas (sem material-alvo: 203 e Praca_Casa1 não estão mais na cena — trocados pelo low poly o12g/o12i)
  static readonly (string, Vector3, Vector3)[] FIXOS = {
    ("centro_rua", new Vector3(371f, 0f, 300f), new Vector3(371f, 6f, 371f)),
    ("praca_vento", new Vector3(740f, 0f, 0f), new Vector3(771f, 3f, 40f)) };
  static Vector3 Chao(Vector3 p) { if (Physics.Raycast(new Vector3(p.x, 200f, p.z), Vector3.down, out var h, 400f, MASK, QueryTriggerInteraction.Ignore)) return h.point + Vector3.up * 0.1f; return p + Vector3.up * 2f; }
  static bool FecharTudo() {
    var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (m) m.Mostrar(false); if (j) { var ft = typeof(PipaVerse.Jogo).GetField("tela", BF); if (ft != null && (PipaVerse.TelaDemo)ft.GetValue(j) != PipaVerse.TelaDemo.Jogo) ft.SetValue(j, PipaVerse.TelaDemo.Jogo); }
    Time.timeScale = 1f; bool ab = false;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { if (d.Ativo) d.Cancelar(); if (d.Ativo) ab = true; }
    return ab; }
  static void SemCartao() { var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return;
    var st = typeof(PipaVerse.UI.HudUI).GetField("start", BF)?.GetValue(hud) as Component; if (st) st.gameObject.SetActive(false); }
  static Transform Raiz(Renderer r) { var t = r.transform; while (t.parent != null) { var rs = t.parent.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds); if (b.size.magnitude > 45f) break; t = t.parent; } return t; }
  static bool Lugar(Transform raiz, Bounds alvo, float dist, out Vector3 pe) {
    var dirC = Vector3.forward;
    var sol = RenderSettings.sun; if (!sol) foreach (var lz in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (lz.type == LightType.Directional && (!sol || lz.intensity > sol.intensity)) sol = lz;
    if (sol) { var f = sol.transform.forward; f.y = 0; if (f.sqrMagnitude > 0.001f) dirC = f.normalized; }   // câmera do lado de lá: olha PARA o sol (reflexo rasante)
    foreach (var ang in new[] { 0f, 25f, -25f, 50f, -50f, 75f, -75f, 100f, -100f, 140f, -140f, 180f }) {
      var d = Quaternion.Euler(0, ang, 0) * dirC; var q = alvo.center + d * dist;
      if (!Physics.Raycast(new Vector3(q.x, alvo.center.y + 80f, q.z), Vector3.down, out var h, 200f, MASK, QueryTriggerInteraction.Ignore)) continue;
      q = h.point; if (q.y > alvo.min.y + 4f || q.y < alvo.min.y - 8f) continue;
      if (Physics.CheckCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.6f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
      var olho = q + Vector3.up * 1.6f; var v = alvo.center - olho;
      if (Physics.Raycast(olho, v.normalized, out var hv, v.magnitude, MASK, QueryTriggerInteraction.Ignore) && !hv.collider.transform.IsChildOf(raiz) && hv.distance < v.magnitude - 2.5f) continue;
      pe = q + Vector3.up * 0.05f; return true; }
    pe = default; return false; }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    modo = File.ReadAllText(DIR + "modo.txt").Trim();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual; if (!jogo || !jog) return "ERRO: cidade não carregada";
    log.Clear(); Directory.CreateDirectory(DIR + "fotos");
    if (FecharTudo()) { L("ABORTADO: diálogo continua aberto"); return "ABORTADO: diálogo aberto"; }
    jogo.StartCoroutine(Tudo(jogo, jog));
    return "o12e prova " + modo + " rodando; fim = linha FIM em " + DIR + "prova_" + modo + ".txt";
  }
  static Vector3 V(string s) { var a = s.Split(';').Select(x => float.Parse(x, IC)).ToArray(); return new Vector3(a[0], a[1], a[2]); }
  static string S(Vector3 v) => string.Format(IC, "{0:F2};{1:F2};{2:F2}", v.x, v.y, v.z);
  static IEnumerator Tudo(PipaVerse.Jogo jogo, PipaVerse.Jogador jog) {
    var olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BF); var fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BF);
    PipaVerse.CicloDiaNoite.DefinirHora(11f); L("hora " + PipaVerse.CicloDiaNoite.Hora);
    var pontos = new List<(string n, Vector3 pe, Vector3 mira)>();
    if (modo == "antes") {
      foreach (var (rot, mat, dists, base0) in ALVOS) {
        // 1º: vai ao bairro (setores carregam), acha a peça mais perto do bairro
        jog.Teleportar(Chao(base0)); for (float t = 0; t < 15f; t += Time.unscaledDeltaTime) { FecharTudo(); yield return null; }
        var todos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        var cand = todos.Where(r => r.enabled && r.sharedMaterials.Any(m => m && m.name == mat) && (!rot.StartsWith("postes") || (r.transform.parent && r.transform.parent.name.StartsWith("Poste_RE")))).OrderBy(r => (r.bounds.center - base0).sqrMagnitude).ToList();
        if (cand.Count == 0) { L($"alvo {rot}: nenhum renderer carregado com {mat} perto de {base0}"); continue; }
        var r0 = cand[0]; var c0 = r0.bounds.center;
        // vai até perto da peça para os setores dela carregarem, e procura de novo (peça perto da câmera)
        jog.Teleportar(Chao(c0 + (base0 - c0).normalized * 8f)); for (float t = 0; t < 12f; t += Time.unscaledDeltaTime) { FecharTudo(); yield return null; }
        todos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        cand = todos.Where(r => r.enabled && r.sharedMaterials.Any(m => m && m.name == mat) && (!rot.StartsWith("postes") || (r.transform.parent && r.transform.parent.name.StartsWith("Poste_RE")))).OrderBy(r => (r.bounds.center - c0).sqrMagnitude).ToList();
        if (cand.Count > 0) r0 = cand[0];
        var raiz = Raiz(r0); L($"alvo {rot}: {r0.name} (raiz {raiz.name}) em {r0.bounds.center:F1}; {cand.Count} renderers com {mat}");
        foreach (var dist in dists) { if (Lugar(raiz, r0.bounds, dist, out var pe)) pontos.Add(($"{rot}_{dist:0}m", pe, r0.bounds.center)); else L($"  {rot}: sem lugar livre a {dist} m"); }
      }
      foreach (var (n, pe0, mira) in FIXOS) pontos.Add((n, Chao(pe0), mira));
      File.WriteAllLines(DIR + "pontos.txt", pontos.Select(p => p.n + "|" + S(p.pe) + "|" + S(p.mira)));
    } else {
      foreach (var l in File.ReadAllLines(DIR + "pontos.txt")) { var c = l.Split('|'); pontos.Add((c[0], V(c[1]), V(c[2]))); }
    }
    foreach (var (n, pe, mira) in pontos) {
      jog.Teleportar(pe);
      // espera os setores (até 35 s): para quando a contagem de renderers parar de subir por 4 s
      int ant = -1; float est = 0; for (float t = 0; t < 35f; t += Time.unscaledDeltaTime) {
        if (FecharTudo()) { L("ABORTADO: diálogo reabriu"); yield break; }
        olhar.Invoke(jogo, new object[] { mira, false, 3.2f }); jog.Teleportar(pe);
        if (Mathf.FloorToInt(t * 2) != Mathf.FloorToInt((t - Time.unscaledDeltaTime) * 2)) { int k = UnityStats.batches; if (Mathf.Abs(k - ant) < 15) est += 0.5f; else est = 0; ant = k; }
        if (t > 6f && est >= 4f) break; yield return null; }
      olhar.Invoke(jogo, new object[] { mira, false, 3.2f }); yield return null; FecharTudo(); SemCartao();
      yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); var arq = DIR + $"fotos/{modo}_{n}.png";
      File.WriteAllBytes(arq, tx.EncodeToPNG()); Object.Destroy(tx);
      L($"{modo} {n}: jogador {jog.Posicao:F1} mira {mira:F1} batches={UnityStats.batches} setpass={UnityStats.setPassCalls} tris={UnityStats.triangles} -> {arq}"); }
    fim?.Invoke(jogo, null);
    var seco = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 10f, MASK, QueryTriggerInteraction.Ignore)) seco.y = hs.point.y + 0.05f;
    jog.Teleportar(seco); L($"FIM — {pontos.Count} fotos; jogador em chão seco {jog.Posicao:F1}");
  }
}
