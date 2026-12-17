// t16 (12/11/2026, Eduardo: "Os cara em pé em cima do banco") — PROVA dentro de um Play JÁ aberto com a cidade carregada.
// Não entra/sai do Play, não grava nada além do relatório e das fotos em tools/agentes_12-11/t16_npc_banco/fotos/.
// Roda sozinho ~4–6 min (corrotina no Jogo): DIA (15h) e NOITE (21h30) —
//   1) mede a cidade inteira: NavMesh em cima de assento de banco, moradores com o pé/corpo em cima de banco/mesa/lixeira;
//   2) foto do banco ao lado da lixeira (Banco_036 + Lixeira_016, praça da imagem) e de outro banco (Banco_passeio_006);
//   3) acha um morador SENTADO, põe o jogador 3 m à frente dele, mede quadril×assento e pés×chão e tira foto de frente e de lado.
// Resultado: tools/agentes_12-11/t16_npc_banco/prova_resultado.txt (linha "FIM" quando acabou).
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Text; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t16_npc_banco/";
  static object G(object o, string n) { if (o == null) return null; for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static bool Movel(Transform t) { for (int i = 0; i < 3 && t != null; i++, t = t.parent) { var n = t.name.ToLowerInvariant(); if (n.StartsWith("banco") || n.Contains("_banco") || n.Contains("mesa") || n.Contains("lixeira")) return true; } return false; }
  static StringBuilder log = new StringBuilder();
  static void L(string s) { log.AppendLine($"{System.DateTime.Now:HH:mm:ss} {s}"); System.IO.File.WriteAllText(PASTA + "prova_resultado.txt", log.ToString()); }
  static PipaVerse.Jogo jogo; static PipaVerse.Jogador jog; static MethodInfo olhar, fim;

  public static string Run() {
    return "compila ok"; if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo (cidade não carregada)";
    jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(jogo);
    olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", F); fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", F);
    System.IO.Directory.CreateDirectory(PASTA + "fotos"); log.Clear();
    jogo.StartCoroutine(Prova());
    return "prova t16 iniciada (~5 min); resultado em " + PASTA + "prova_resultado.txt";
  }

  static IEnumerator Prova() {
    float h0 = PipaVerse.CicloDiaNoite.Hora;
    foreach (var (hora, nome) in new[] { (15f, "dia"), (21.5f, "noite") }) {
      PipaVerse.CicloDiaNoite.DefinirHora(hora); L($"== {nome.ToUpper()} hora={hora}");
      Censo(nome);
      yield return Banco("Banco_036", nome + "_banco_lixeira");
      yield return Banco("Banco_passeio_006", nome + "_outro_banco");
      yield return Sentado(nome);
      Censo(nome + " (depois das fotos)");
    }
    PipaVerse.CicloDiaNoite.DefinirHora(h0); fim.Invoke(jogo, null);
    L("FIM");
  }

  /// <summary>Cidade inteira: NavMesh no assento e morador com pé/corpo em cima de móvel.</summary>
  static void Censo(string fase) {
    var Lc = PipaVerse.LugaresCidade.Instancia; int nb = 0, nav = 0;
    if (Lc != null) foreach (var l in Lc.lugares) { if (l.tipo != PipaVerse.LugaresCidade.Tipo.Banco) continue; nb++;
      if (UnityEngine.AI.NavMesh.SamplePosition(l.pos + Vector3.up * 0.05f, out var h, 0.2f, UnityEngine.AI.NavMesh.AllAreas) && Mathf.Abs(h.position.y - l.pos.y) < 0.12f) nav++; }
    int tot = 0, sent = 0, emCima = 0; var sb = new StringBuilder();
    foreach (var ag in Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None)) {
      var an = ag.GetComponent<PipaVerse.Avatares.AvatarJogador>()?.AnimatorVisivel; if (an == null || !an.isHuman || !an.gameObject.activeInHierarchy) continue;
      tot++; var oc = ag.GetComponent<PipaVerse.GTA4.OcupanteCenario>(); bool s = ag.Sentado || (oc != null && G(oc, "sentou") is bool b && b); if (s) sent++;
      float baseY = ag.transform.position.y; bool ruim = false; string det = "";
      foreach (var bb in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }) {
        var t = an.GetBoneTransform(bb); if (t == null) continue;
        // sola acima de um móvel, a mais de 0,2 m do chão do morador = em pé/apoiado em cima do móvel
        if (Physics.Raycast(t.position + Vector3.up * 0.3f, Vector3.down, out var hh, 0.6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && Movel(hh.collider.transform) && hh.point.y - baseY > 0.2f && t.position.y - hh.point.y < 0.25f)
        { ruim = true; det += $" {bb} {t.position.y - baseY:F2} m sobre {hh.collider.name}"; }
      }
      if (ruim) { emCima++; if (emCima <= 8) sb.AppendLine($"   EM CIMA: {ag.name} anim={ag.GetComponent<PipaVerse.Personagem>()?.Animacao}{det}"); }
    }
    L($"CENSO {fase}: navmesh no assento {nav}/{nb} lugares | moradores visíveis {tot}, sentados {sent}, em cima de banco/mesa/lixeira {emCima}");
    if (sb.Length > 0) L(sb.ToString().TrimEnd());
  }

  static Collider Achar(string nome) {
    foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) if (c.name == nome || c.name == nome + "_colisor") return c;
    return null;
  }

  /// <summary>Foto de um banco a 4 m pela frente (lado da calçada) e lista quem está sobre/perto dele.</summary>
  static IEnumerator Banco(string nome, string foto) {
    var c = Achar(nome); if (c == null) { L($"banco {nome}: não achei"); yield break; }
    var b = c.bounds; var fr = b.size.x < b.size.z ? Vector3.right : Vector3.forward;
    var Lc = PipaVerse.LugaresCidade.Instancia; var lg = Lc?.lugares.FirstOrDefault(l => l.nome == nome); if (lg != null) fr = lg.olhar;
    yield return Olhar(b.center + Vector3.up * 0.2f, b.center + fr * 4f, foto, 6f);
    var perto = new List<string>();
    foreach (var ag in Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None))
      if ((ag.transform.position - b.center).sqrMagnitude < 4f) perto.Add($"{ag.name} y={ag.transform.position.y - (b.center.y - b.extents.y):F2} sentado={ag.Sentado}");
    L($"banco {nome} ({b.center.x:F1};{b.center.z:F1}) assento={(lg != null ? lg.pos.y - lg.chegada.y : -1):F2} m; perto: {(perto.Count == 0 ? "ninguém" : string.Join(" | ", perto))}");
  }

  /// <summary>Acha um morador sentado (espera até 150 s), vai até ele, mede e fotografa de frente e de lado.</summary>
  static IEnumerator Sentado(string fase) {
    Component alvo = null; Vector3 assento = Vector3.zero, frente = Vector3.forward;
    for (float t = 0; t < 150f && alvo == null; t += 3f) {
      float melhor = float.MaxValue;
      foreach (var ag in Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None)) {
        var oc = ag.GetComponent<PipaVerse.GTA4.OcupanteCenario>();
        bool s = ag.Sentado || (oc != null && G(oc, "sentou") is bool b && b); if (!s) continue;
        var an = ag.GetComponent<PipaVerse.Avatares.AvatarJogador>()?.AnimatorVisivel; if (an == null || !an.gameObject.activeInHierarchy) continue;
        float d = (ag.transform.position - jog.Posicao).sqrMagnitude; if (d < melhor) { melhor = d; alvo = ag; }
      }
      if (alvo == null) yield return new WaitForSecondsRealtime(3f);
    }
    if (alvo == null) { L($"sentado ({fase}): nenhum morador sentou em 150 s"); yield break; }
    frente = alvo.transform.forward; var p0 = alvo.transform.position;
    yield return Olhar(p0 + Vector3.up * 0.6f, p0 + frente * 3f, fase + "_sentado_frente", 5f);
    Medir(alvo, fase + " frente");
    var lado = Vector3.Cross(Vector3.up, frente);
    yield return Olhar(p0 + Vector3.up * 0.6f, p0 + lado * 3f + frente * 0.6f, fase + "_sentado_lado", 2.5f);
    Medir(alvo, fase + " lado");
  }

  static void Medir(Component ag, string quando) {
    var an = ag.GetComponent<PipaVerse.Avatares.AvatarJogador>()?.AnimatorVisivel; if (an == null) { L($"  medir {quando}: sem avatar"); return; }
    var pos = ag.transform.position; var q = an.GetBoneTransform(HumanBodyBones.Hips);
    // assento: topo do banco embaixo do quadril
    float assento = float.NaN; string banco = "-";
    if (q != null && Physics.Raycast(q.position, Vector3.down, out var h, 1.5f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { assento = h.point.y; banco = h.collider.name; }
    var s = new StringBuilder($"  medir {quando}: {ag.name} anim={ag.GetComponent<PipaVerse.Personagem>()?.Animacao} quadril-assento={(q != null ? q.position.y - assento : float.NaN):F3} m sobre {banco}");
    foreach (var bb in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes }) {
      var t = an.GetBoneTransform(bb); if (t == null) continue;
      string chao = "-"; float gy = float.NaN;
      if (Physics.Raycast(t.position + Vector3.up * 0.3f, Vector3.down, out var hh, 1f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { gy = hh.point.y; chao = hh.collider.name; }
      bool dentro = Physics.CheckSphere(t.position, 0.03f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
      s.Append($" | {bb} osso-chão={t.position.y - gy:F3} ({chao}){(dentro ? " TOCA COLISOR" : "")}");
    }
    var pes = ag.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); s.Append($" | ajusteQuadril={(pes != null ? pes.Ajuste : 0):F3} residuo={(pes != null ? pes.Residuo : float.NaN):F3}");
    L(s.ToString());
  }

  /// <summary>Jogador em <paramref name="de"/> (no chão), câmera em 1ª pessoa olhando <paramref name="alvo"/> por <paramref name="seg"/> s; foto no fim.</summary>
  static IEnumerator Olhar(Vector3 alvo, Vector3 de, string foto, float seg) {
    if (Physics.Raycast(de + Vector3.up * 3f, Vector3.down, out var h, 8f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) de.y = h.point.y + 0.05f;
    jog.Teleportar(de);
    for (float t = 0; t < seg; t += Time.unscaledDeltaTime) { olhar.Invoke(jogo, new object[] { alvo, false, 0f }); yield return null; }
    yield return new WaitForEndOfFrame();
    ScreenCapture.CaptureScreenshot(PASTA + "fotos/t16_" + foto + ".png");
    for (int i = 0; i < 3; i++) { olhar.Invoke(jogo, new object[] { alvo, false, 0f }); yield return null; }
    L($"foto fotos/t16_{foto}.png (jogador em {de.x:F1};{de.y:F2};{de.z:F1})");
  }
}
