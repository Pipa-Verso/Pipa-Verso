// 13/11/2026 (o12a, prova combinada): ARG = tomadas "nome,px,pz,tx,tz,altAlvo" separadas por '|'. Para cada uma: teleporta o
// jogador (chão real), olha para o alvo com a câmera do jogo (Jogo.ConferirOlhar), meio-dia, espera os setores (35 s), mede 3 s
// (quadro médio/p95, UnityStats tris/batches/setPass, memória total/alocada) e tira a foto production/qa/evidence/o12prova_<nome>.png
// com o "Bem-vindo de volta" fechado e o "Clique para jogar" escondido. Andamento e medidas em o12a/prova_tour.txt.
// Sem câmera nova, sem RenderTexture (mesmo método do o12h_medir.cs).
using UnityEngine; using UnityEditor; using System.Collections; using System.Reflection; using UnityEngine.Profiling;
public static class Script {
  const BindingFlags T = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var tomadas = "@ARG@".Split('|');
    string saida = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/prova_tour.txt", ev = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/";
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", T);
    System.IO.File.AppendAllText(saida, "inicio " + System.DateTime.Now + "\n");
    void FecharMenu() {
      var mn = typeof(PipaVerse.Jogo).GetField("menu", T)?.GetValue(j) as PipaVerse.Demo.MenuInicial;
      if (mn != null && mn.Aberto) (typeof(PipaVerse.Demo.MenuInicial).GetField("aoVoltar", T)?.GetValue(mn) as System.Action)?.Invoke(); }
    float Chao(float x, float z) {
      float best = float.NaN;
      foreach (var hh in Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) {
        var tr = hh.collider.transform; if (tr.parent != null && tr.parent.name.StartsWith("FlorestaColisores")) continue;
        if (float.IsNaN(best) || hh.point.y > best) best = hh.point.y; }
      return float.IsNaN(best) ? 0f : best; }
    void EsconderCartao() {
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
      var st = hud != null ? typeof(PipaVerse.UI.HudUI).GetField("start", T)?.GetValue(hud) as Component : null;
      if (st != null) st.gameObject.SetActive(false); }
    void Olhar(Vector3 alvo) { FecharMenu(); mi?.Invoke(j, new object[] { alvo, false, 0f }); }
    IEnumerator R() {
      foreach (var tom in tomadas) {
        var a = tom.Split(','); string nome = a[0]; float F(int i) => float.Parse(a[i], ci);
        jog.Teleportar(new Vector3(F(1), Chao(F(1), F(2)) + 0.05f, F(2)));
        var alvo = new Vector3(F(3), Chao(F(3), F(4)) + F(5), F(4));
        PipaVerse.CicloDiaNoite.DefinirHora(12f);
        for (float t = 0; t < 32f; t += Time.unscaledDeltaTime) { Olhar(alvo); yield return null; }
        jog.Teleportar(new Vector3(F(1), Chao(F(1), F(2)) + 0.05f, F(2)));     // de novo: o chão do setor pode ter chegado depois
        alvo = new Vector3(F(3), Chao(F(3), F(4)) + F(5), F(4));
        for (float t = 0; t < 3f; t += Time.unscaledDeltaTime) { Olhar(alvo); yield return null; }
        int n = 0; float soma = 0; var dts = new System.Collections.Generic.List<float>(); long tri = 0, bat = 0, sp = 0;
        for (float t = 0; t < 3f; t += Time.unscaledDeltaTime) {
          Olhar(alvo); yield return null;
          n++; soma += Time.unscaledDeltaTime; dts.Add(Time.unscaledDeltaTime);
          tri += UnityStats.triangles; bat += UnityStats.batches; sp += UnityStats.setPassCalls; }
        dts.Sort(); int N = Mathf.Max(1, n);
        var p = jog.Posicao;
        string txt = $"{nome} jogador=({p.x:F1},{p.y:F2},{p.z:F1}) chao={jog.grounded} | quadro medio={soma / N * 1000:F1} ms p95={(dts.Count > 0 ? dts[(int)(dts.Count * 0.95f)] * 1000 : 0):F1} ms | " +
          $"tris={tri / N:N0} batches={bat / N} setPass={sp / N} | memoria alocada={Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB reservada={Profiler.GetTotalReservedMemoryLong() / 1048576} MB processo={System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576} MB\n";
        Olhar(alvo); yield return null; EsconderCartao();
        yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(ev + "o12prova_" + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
        System.IO.File.AppendAllText(saida, txt);
      }
      typeof(PipaVerse.Jogo).GetMethod("ConferirFim", T)?.Invoke(j, null);
      System.IO.File.AppendAllText(saida, "fim\n");
    }
    j.StartCoroutine(R()); return $"indo {tomadas.Length} tomadas";
  }
}
