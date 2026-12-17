// t11_prova3 (13/11 Fase C, rodada 3): pipas dos empinadores a <= 35 m do jogador, sem limite de distância da pipa. Saída prova3.txt.
// t11_prova2 (12/11 Fase B, rodada 2: fecha o diálogo, espera >= 3 pipas com corpo à mostra, saída prova2.txt/t11_r2_*.png)
// t11_prova (12/11/2026): pipa da molecada "tremendo" (vídeo "Pipas Bugadas.mp4"). Roda DENTRO de um Play já aberto com a cidade
// carregada e o modo livre (molecada empinando). Não entra/sai do Play, não grava .cs nem o save.
// Escolhe o empinador com mais pipas no ar em volta (≤ 35 m), põe o jogador 9 m atrás dele (contra o vento), câmera nas pipas, 11 h.
// Mede quadro a quadro, nas pipas no ar a ≤ 60 m: giro do corpo da pipa (Quaternion.Angle entre quadros, °/s), tranco do giro
// (|Δ velocidade de giro| entre quadros, °/s), % do tempo com o bico além de ±90° (de cabeça para baixo) e tranco de posição.
// Fase ANTES = Rival.TremorAntigo = true (bico e linha como antes do patch t11), 20 s; fase DEPOIS = false, 20 s. 4 fotos de cada
// (0,5 s entre elas, como os quadros do vídeo). No fim: TremorAntigo = false, jogador/câmera/hora devolvidos.
// Saída: tools/agentes_12-11/t11_pipas_tremendo/fotos/ + prova.txt (linha FIM em ~55 s).
using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text;
using UnityEngine; using UnityEngine.AI; using PipaVerse;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t11_pipas_tremendo/fotos/";
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t11_pipas_tremendo/prova3.txt";
  const float MEDIR = 20f, ASSENTAR = 4f, RAIO = 200f, RAIO_EMP = 35f;
  static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static StringBuilder sb = new StringBuilder();
  static void Log(string s) { sb.AppendLine(s); File.WriteAllText(ARQ, sb.ToString()); }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (typeof(Rival).GetField("TremorAntigo", BindingFlags.Static | BindingFlags.Public) == null) return "Rival.TremorAntigo não existe: o patch t11 não está aplicado/compilado";
    Directory.CreateDirectory(D); sb = new StringBuilder();
    var j = Object.FindFirstObjectByType<Jogo>(); if (j == null) return "sem Jogo";
    j.StartCoroutine(Tudo(j));
    return "t11_prova iniciada (resultado em tools/agentes_12-11/t11_pipas_tremendo/prova3.txt, linha FIM em ~55 s)";
  }

  class Amostra { public float giro, tranco, posTranco; public bool cabecaBaixo; }
  class Rastro { public bool tem; public Quaternion r; public Vector3 p, v; public float w; }

  static void Olhar(Jogo j, Jogador jog, Vector3 alvo) {
    var rig = (CameraRig)typeof(Jogo).GetField("rig", F).GetValue(j);
    var pe = jog.Posicao; float dx = alvo.x - pe.x, dz = alvo.z - pe.z;
    rig.yaw = Mathf.Atan2(dx, -dz);
    rig.pitch = Mathf.Clamp(Mathf.Atan2(alvo.y - (pe.y + 1.62f), Mathf.Sqrt(dx * dx + dz * dz)) * 0.9f, -0.7f, 1.15f);
  }

  static IEnumerator Foto(string n) {
    yield return new WaitForEndOfFrame();
    var tx = ScreenCapture.CaptureScreenshotAsTexture();
    File.WriteAllBytes(D + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
    Log($"  foto {D}{n}.png");
  }

  static IEnumerator Tudo(Jogo j) {
    var jog = (Jogador)typeof(Jogo).GetField("jogador", F).GetValue(j);
    var dlg = typeof(Jogo).GetField("dialogo", F).GetValue(j) as PipaVerse.Demo.Dialogo; bool tinhaDlg = dlg != null && dlg.Ativo;
    if (tinhaDlg) dlg.Cancelar();
    if (dlg != null && dlg.Ativo) { Log("diálogo continua aberto: rode db_modo_livre.cs e fechar_dialogo.cs antes"); Log("FIM (erro)"); yield break; }
    var vento = (Vento)typeof(Jogo).GetField("vento", F).GetValue(j);
    var missao = typeof(Jogo).GetField("missao", F).GetValue(j);
    if (missao == null) { Log("sem Missao (modo livre não ligado: rode db_modo_livre.cs)"); Log("FIM (erro)"); yield break; }
    var lista = (IList)missao.GetType().GetField("praca_", F).GetValue(missao);
    var tEmp = lista.Count > 0 ? lista[0].GetType() : null;
    if (tEmp == null) { Log("sem empinadores"); Log("FIM (erro)"); yield break; }
    var fKite = tEmp.GetField("kite"); var fGo = tEmp.GetField("go"); var fPosto = tEmp.GetField("posto");
    var fMesh = typeof(Pipa).GetField("kiteMesh", F);
    var posAntes = jog.Posicao; var yawAntes = jog.facing; float horaAntes = CicloDiaNoite.Hora;
    Log($"t11 prova2 — diálogo aberto no início={tinhaDlg} (fechado), EmCena={PipaVerse.Historia.MotorHistoria.EmCena}");
    Log($"t11 — pipas da molecada tremendo, {System.DateTime.Now:dd/MM HH:mm:ss}; {lista.Count} empinadores; vento {vento.velocidade:F1} m/s dir {vento.direcao:F0}° rajadas {vento.rajadas:F2}");

    // empinador com mais pipas no ar em volta
    var kites = new List<Pipa>(); var postos = new List<Vector3>();
    foreach (var e in lista) { kites.Add((Pipa)fKite.GetValue(e)); postos.Add(((GameObject)fGo.GetValue(e)).transform.position); }
    int melhor = -1, nMelhor = 0;
    for (int i = 0; i < kites.Count; i++) {
      if (kites[i].state != EstadoPipa.Voando || kites[i].lineLength < 15f) continue;
      int n = 0; for (int k = 0; k < kites.Count; k++) if (kites[k].state == EstadoPipa.Voando && (postos[k] - postos[i]).sqrMagnitude < 35f * 35f) n++;
      if (n > nMelhor) { nMelhor = n; melhor = i; }
    }
    if (melhor < 0) { Log("nenhuma pipa da molecada no ar (esperar o céu ficar pronto ~45 s depois do modo livre)"); Log("FIM (erro)"); yield break; }
    var wd = vento.DirecaoBase();
    var lugar = postos[melhor] - wd * 9f + Vector3.Cross(Vector3.up, wd).normalized * 2f;
    if (NavMesh.SamplePosition(lugar, out var h, 8f, NavMesh.AllAreas)) lugar = h.position;
    jog.Teleportar(lugar + Vector3.up * 0.05f); jog.Virar(Tri.YawDe(new Vector3(wd.x, 0f, wd.z)));
    CicloDiaNoite.DefinirHora(11f);
    Log($"jogador em {lugar} (9 m contra o vento do empinador {melhor}, {nMelhor} pipas no ar a ≤ 35 m dele)");

    var sel = new HashSet<Pipa>();
    for (int i = 0; i < kites.Count; i++) if ((((GameObject)fGo.GetValue(lista[i])).transform.position - lugar).sqrMagnitude < RAIO_EMP * RAIO_EMP) sel.Add(kites[i]);
    Log($"pipas escolhidas: as dos {sel.Count} empinadores a <= {RAIO_EMP} m do jogador (calculadas a todo passo)");
    Vector3 Centro() {
      var pe = jog.Posicao; Vector3 s = Vector3.zero; int n = 0;
      foreach (var k in sel) if (k.state == EstadoPipa.Voando) { s += k.position; n++; }
      return n > 0 ? s / n : pe + wd * 20f + Vector3.up * 15f;
    }

    foreach (bool antigo in new[] { true, false }) {
      string nome = antigo ? "ANTES" : "DEPOIS";
      Rival.TremorAntigo = antigo;
      for (float t = 0; t < ASSENTAR; t += Time.deltaTime) { Olhar(j, jog, Centro()); yield return null; }
      int voando = 0, aMostra = 0;
      for (float t = 0; t < 20f; t += Time.deltaTime) {
        Olhar(j, jog, Centro()); voando = 0; aMostra = 0; var pe0 = jog.Posicao;
        foreach (var k in kites) { if (k.state != EstadoPipa.Voando || !sel.Contains(k)) continue; voando++;
          var tr0 = fMesh.GetValue(k) as Transform; if (tr0 != null && tr0.gameObject.activeInHierarchy) aMostra++; }
        if (aMostra >= 3) break; yield return null; }
      Log($"{nome}: pipas escolhidas voando = {voando}, com corpo à mostra = {aMostra}");
      var ras = new Dictionary<Pipa, Rastro>(); var am = new List<Amostra>(); int quadros = 0; float t0 = Time.time; int fotos = 0; float proxFoto = 2f;
      var perto = new HashSet<Pipa>(); float somaLinha = 0, somaAlt = 0, somaDist = 0; int nVoo = 0;
      while (Time.time - t0 < MEDIR) {
        Olhar(j, jog, Centro());
        yield return null;
        float dt = Time.deltaTime; if (dt <= 1e-4f) continue; quadros++;
        var pe = jog.Posicao;
        foreach (var k in kites) {
          if (k.state != EstadoPipa.Voando || !sel.Contains(k)) { ras.Remove(k); continue; }
          var tr = fMesh.GetValue(k) as Transform; if (tr == null || !tr.gameObject.activeInHierarchy) { ras.Remove(k); continue; }
          perto.Add(k); somaLinha += k.lineLength; somaAlt += k.position.y - pe.y; somaDist += (k.position - pe).magnitude; nVoo++;
          var rot = tr.rotation; var pos = tr.position;
          if (!ras.TryGetValue(k, out var r)) { ras[k] = new Rastro { tem = false, r = rot, p = pos }; continue; }
          float w = Quaternion.Angle(r.r, rot) / dt; var v = (pos - r.p) / dt;
          if (r.tem) am.Add(new Amostra { giro = w, tranco = Mathf.Abs(w - r.w), posTranco = (v - r.v).magnitude, cabecaBaixo = Mathf.Abs(k.heading) > Mathf.PI * 0.5f });
          r.tem = true; r.r = rot; r.p = pos; r.v = v; r.w = w;
        }
        if (fotos < 4 && Time.time - t0 >= proxFoto) { yield return Foto($"t11_r3_{nome.ToLower()}_{fotos + 1}"); fotos++; proxFoto += 0.5f; }
      }
      float fps = quadros / MEDIR;
      if (am.Count == 0) { Log($"{nome}: sem amostras (nenhuma pipa com corpo à mostra a ≤ {RAIO} m)"); continue; }
      float P(IEnumerable<float> xs, float q) { var a = xs.OrderBy(x => x).ToArray(); return a[Mathf.Clamp((int)(q * (a.Length - 1)), 0, a.Length - 1)]; }
      Log($"{nome} (Rival.TremorAntigo={antigo}): {MEDIR:F0} s, {quadros} quadros ({fps:F0} q/s), {perto.Count} pipas medidas, {am.Count} amostras; linha média {somaLinha / Mathf.Max(1, nVoo):F1} m, altura média {somaAlt / Mathf.Max(1, nVoo):F1} m, distância média {somaDist / Mathf.Max(1, nVoo):F1} m");
      Log($"  giro da pipa (°/s): média {am.Average(a => a.giro):F1}  p95 {P(am.Select(a => a.giro), .95f):F1}  máx {am.Max(a => a.giro):F0}");
      Log($"  tranco do giro |Δ(°/s)| por quadro: média {am.Average(a => a.tranco):F1}  p95 {P(am.Select(a => a.tranco), .95f):F1}  máx {am.Max(a => a.tranco):F0}");
      Log($"  bico de cabeça para baixo (|heading| > 90°): {am.Count(a => a.cabecaBaixo) * 100f / am.Count:F1}% do tempo");
      Log($"  tranco de posição |Δv| por quadro (m/s): média {am.Average(a => a.posTranco):F2}  p95 {P(am.Select(a => a.posTranco), .95f):F2}  máx {am.Max(a => a.posTranco):F1}");
    }
    Rival.TremorAntigo = false;
    jog.Teleportar(posAntes + Vector3.up * 0.05f); jog.Virar(yawAntes); CicloDiaNoite.DefinirHora(horaAntes);
    Log("FIM (Rival.TremorAntigo=false; jogador, câmera e hora devolvidos)");
  }
}
