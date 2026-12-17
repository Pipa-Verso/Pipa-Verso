// t05 PROVA 2 (rodada 2, 12/11): igual à t05_prova.cs + fala do Digo desligada durante as fotos (na fase B as 10 fotos saíram
// com o rosto do Digo) + conferência da câmera em cada foto. Saída prova2.txt e fotos/t05_r2_*.png.
// t05 (12/11/2026) PROVA no Play já aberto com a cidade carregada (não entra/sai do Play, não grava .cs, não troca o save).
// Muro do patamar 13 da Vila (face z=-110 fechada por t05_muro_apl.cs). Roda sozinho ~70 s (corrotina) e escreve
// tools/agentes_12-11/t05_muro/prova.txt (linha "FIM" no final) + fotos em tools/agentes_12-11/t05_muro/fotos/:
//  1) raios de física (Physics.Raycast, todas as camadas) da avenida do norte contra o muro: x -39,5..39,5, y 0,5..12,5 → têm que parar
//     em z=-110 no colisor inst24_1_tri_pedra (ou num objeto antes dele, que é listado);
//  2) cápsula do tamanho do jogador (raio 0,3, 1,8 m) lançada contra o muro em 9 pontos → tem que ser barrada em z=-110;
//  3) fotos: a mesma vista do Eduardo (avenida do norte, noite) + dia de frente + volta em volta do bloco e da Vila.
// Hora: guarda a hora/estado e devolve no fim.
using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  const string OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t05_muro/";
  const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  // ---- 12/11 rodada 2: a fala aberta do Digo ("Esse é o Marreco...") toma a câmera no Dialogo.LateUpdate e estragou TODAS as fotos
  // da fase B (todas saíram com o rosto do Digo). Desliga o Dialogo e esconde o cartão SÓ durante a prova; devolve no fim
  // (não mexe na fila de falas nem no fim da missão).
  static readonly System.Collections.Generic.List<(Behaviour d, bool en, GameObject[] o, bool[] at)> dlg = new System.Collections.Generic.List<(Behaviour, bool, GameObject[], bool[])>();
  static string DialogoFora() {
    dlg.Clear(); int abertos = 0; var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var objs = new System.Collections.Generic.List<GameObject>();
      foreach (var campo in new[] { "painel", "canto" }) { var rt = typeof(PipaVerse.Demo.Dialogo).GetField(campo, BF)?.GetValue(d) as RectTransform; if (rt) objs.Add(rt.gameObject); }
      if (d.Ativo) throw new System.Exception("ABORTADO: a fala do Digo continua aberta — rode db_modo_livre.cs e fechar_dialogo.cs antes desta prova");
      var at = new bool[objs.Count]; for (int i = 0; i < at.Length; i++) at[i] = objs[i].activeSelf;
      dlg.Add((d, d.enabled, objs.ToArray(), at));
      d.enabled = false; foreach (var o in objs) o.SetActive(false); }
    return $"fala aberta desligada durante a prova: {abertos} (Dialogo na cena: {dlg.Count})";
  }
  static void DialogoVolta() { foreach (var x in dlg) { if (!x.d) continue; for (int i = 0; i < x.o.Length; i++) if (x.o[i]) x.o[i].SetActive(x.at[i]); x.d.enabled = x.en; } dlg.Clear(); }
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
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo (cidade não carregada)";
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", B).GetValue(j);
    var olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", B); var fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", B);
    var sb = new StringBuilder(); sb.AppendLine($"t05_prova2 {System.DateTime.Now:HH:mm:ss}"); sb.AppendLine(DialogoFora());
    System.IO.Directory.CreateDirectory(OUT + "fotos");
    // 1) raios contra o muro
    int ok = 0, tot = 0; var outros = new Dictionary<string, int>(); var furos = new List<string>();
    for (float x = -39.5f; x <= 39.6f; x += 1f) for (float y = 0.5f; y <= 12.6f; y += 1f) {
      tot++; var o = new Vector3(x, y, -125f);
      if (Physics.Raycast(o, Vector3.forward, out var h, 60f, ~0, QueryTriggerInteraction.Ignore)) {
        if (h.collider.name.StartsWith("inst24_1_tri_pedra") && Mathf.Abs(h.point.z + 110f) < 0.05f) ok++;
        else if (h.point.z < -110.05f) { var n = h.collider.name; outros[n] = outros.TryGetValue(n, out var c) ? c + 1 : 1; ok++; }   // algo na frente do muro (poste etc.)
        else furos.Add($"({x},{y}) bateu {h.collider.name} z={h.point.z:F2}");
      } else furos.Add($"({x},{y}) não bateu");
    }
    sb.AppendLine($"RAIOS avenida→muro z=-110: {ok}/{tot} param no muro ou antes; furos {furos.Count} {string.Join(" | ", furos.GetRange(0, Mathf.Min(5, furos.Count)))}");
    foreach (var kv in outros) sb.AppendLine($"   objeto na frente do muro: {kv.Key} ({kv.Value} raios)");
    // 2) cápsula do tamanho do jogador empurrada contra o muro (0,3 m de raio, 1,8 m) em 9 pontos da frente
    int caps = 0; for (float x = -36f; x <= 36.1f; x += 9f) {
      var p = new Vector3(x, 0.4f, -112f);
      if (Physics.CapsuleCast(p, p + Vector3.up * 1.1f, 0.3f, Vector3.forward, out var h, 10f, ~0, QueryTriggerInteraction.Ignore) && h.point.z <= -109.95f) caps++;
      else sb.AppendLine($"   cápsula em x={x} passou");
    }
    sb.AppendLine($"CÁPSULA do jogador contra o muro: barrada em {caps}/9");
    var ci = PipaVerse.CicloDiaNoite.Instancia; float hora0 = PipaVerse.CicloDiaNoite.Hora;
    var fForc = typeof(PipaVerse.CicloDiaNoite).GetField("horaForcada", B); object forc0 = ci != null ? fForc?.GetValue(ci) : null;
    var pos0 = jog.Posicao;
    // 3) fotos: (x, z do jogador; alvo; distância da câmera; hora; nome)
    var fotos = new (float x, float z, Vector3 alvo, float dist, float hora, string nome)[] {
      (62f, -121f, new Vector3(-5f, 6f, -110f), 6f, 21f, "t05_r2_depois_vista_eduardo_noite"),
      (62f, -121f, new Vector3(-5f, 6f, -110f), 6f, 13f, "t05_r2_depois_vista_eduardo_dia"),
      (0f, -124f, new Vector3(0f, 6f, -110f), 6f, 13f, "t05_r2_depois_frente"),
      (-62f, -121f, new Vector3(5f, 6f, -110f), 6f, 13f, "t05_r2_depois_avenida_outro_lado"),
      (60f, -96f, new Vector3(40f, 6f, -96f), 6f, 13f, "t05_r2_volta_bloco_lado_x+40"),
      (-60f, -96f, new Vector3(-40f, 6f, -96f), 6f, 13f, "t05_r2_volta_bloco_lado_x-40"),
      (62f, -70f, new Vector3(20f, 10f, -82f), 6f, 13f, "t05_r2_volta_bloco_fundo_sobre_patamar9"),
      (100f, -30f, new Vector3(85f, 4f, -30f), 6f, 13f, "t05_r2_volta_vila_lado_x+85"),
      (-100f, -30f, new Vector3(-85f, 4f, -30f), 6f, 13f, "t05_r2_volta_vila_lado_x-85"),
      (0f, 62f, new Vector3(0f, 3f, 43f), 6f, 13f, "t05_r2_volta_vila_sul"),
    };
    IEnumerator R() {
      foreach (var f in fotos) {
        PipaVerse.CicloDiaNoite.DefinirHora(f.hora);
        float y = 0f; if (Physics.Raycast(new Vector3(f.x, 30f, f.z), Vector3.down, out var hc, 60f, ~0, QueryTriggerInteraction.Ignore)) y = hc.point.y;
        jog.Teleportar(new Vector3(f.x, y + 0.05f, f.z));
        for (float t = 0; t < 3.5f; t += Time.unscaledDeltaTime) { olhar.Invoke(j, new object[] { f.alvo, false, f.dist }); yield return null; }
        olhar.Invoke(j, new object[] { f.alvo, false, f.dist }); yield return new WaitForEndOfFrame();
        var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(OUT + "fotos/" + f.nome + ".png", tx.EncodeToPNG());
        sb.AppendLine($"FOTO {OUT}fotos/{f.nome}.png ({tx.width}x{tx.height}) jogador ({f.x};{y:F2};{f.z}) hora {f.hora} | {Cam(f.alvo)}"); Object.Destroy(tx);
      }
      fim.Invoke(j, null); DialogoVolta();
      ChaoSeco(jog, pos0);
      PipaVerse.CicloDiaNoite.DefinirHora(hora0); if (ci != null && forc0 != null) fForc.SetValue(ci, forc0);
      sb.AppendLine($"hora devolvida {hora0:F2} (forçada={forc0}); jogador devolvido a {pos0}");
      sb.AppendLine("FIM");
      System.IO.File.WriteAllText(OUT + "prova2.txt", sb.ToString());
    }
    System.IO.File.WriteAllText(OUT + "prova2.txt", sb.ToString() + "(fotos em andamento, ~45 s)\n");
    j.StartCoroutine(R());
    return $"raios {ok}/{tot}, cápsula {caps}/9; fotos em andamento (~45 s) → {OUT}prova2.txt (espere a linha FIM)";
  }
}
