using UnityEngine; using UnityEditor; using System.Reflection; using System.Text;
// T25 (22/11/2026), em Play (cidade por setores, sem gravar, mundo livre): duas pipas a 3 m de diferença de altura (devem cortar)
// e duas a 10 m (não podem cortar), com as linhas se cruzando exatamente num ponto à frente do jogador.
// 1) medida em passo fixo (0,02 s, 20 s) com os ajustes do jogo (Resources/ajustes_corte_linha.json);
// 2) as mesmas pipas visíveis no céu, o combate rodando quadro a quadro no Play, fotos antes / cruzadas / depois.
public static class Script {
    // ---- comum aos testes T25: pipas sintéticas paradas (linha reta mão → pipa), a mesma técnica do t4_corte_novo.cs de 11/11
    const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    static readonly System.Collections.Generic.List<PipaVerse.Pipa> criadas = new System.Collections.Generic.List<PipaVerse.Pipa>();
    static PipaVerse.Pipa K(string nome, Vector3 a, Vector3 b, bool corta, bool cortavel, bool leve, bool visivel)
    {
        var p = new PipaVerse.Pipa(null, Color.white) { state = PipaVerse.EstadoPipa.Voando, position = b, slack = false, taut = 1f, owner = nome, leve = leve, canCutLines = corta, canBeCut = cortavel };
        p.requiresActivePull = false;
        Linha(p, a, b);
        if (visivel) typeof(PipaVerse.Pipa).GetMethod("SetVisible", F, null, new[] { typeof(bool) }, null).Invoke(p, new object[] { true });
        criadas.Add(p); return p;
    }
    static void Linha(PipaVerse.Pipa p, Vector3 a, Vector3 b)
    {
        var pts = (Vector3[])typeof(PipaVerse.Pipa).GetField("linePts", F).GetValue(p);
        for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(a, b, i / (float)(pts.Length - 1));
        p.position = b; typeof(PipaVerse.Pipa).GetField("anchor", F).SetValue(p, a);
        p.lineLength = Vector3.Distance(a, b);
        var lr = p.Linha; if (lr != null) { lr.positionCount = pts.Length; lr.SetPositions(pts); }
        var km = typeof(PipaVerse.Pipa).GetField("kiteMesh", F).GetValue(p) as Transform;
        if (km != null) { km.position = b; km.rotation = Quaternion.LookRotation((b - a).normalized, Vector3.up) * Quaternion.Euler(-60f, 0f, 0f); }
    }
    static void Limpar()
    {
        foreach (var p in criadas) { try { p.Destruir(); } catch { } var r = typeof(PipaVerse.Pipa).GetField("raiz", F).GetValue(p) as GameObject; if (r != null) Object.DestroyImmediate(r); }
        criadas.Clear();
    }
    // Duas linhas que se cruzam exatamente no ponto C: A vem do oeste e sobe 15 m até a pipa A (C + (20, 15, 0));
    // B vem do sul e a pipa B fica <dif> m mais alta que a A (C + (0, 15 + dif, 20)). As duas linhas passam por C.
    static PipaVerse.Pipa[] Par(Vector3 C, float dif, string na, string nb, bool visivel, bool jogadorXcrianca)
    {
        var a = K(na, C - new Vector3(20f, 15f, 0f), C + new Vector3(20f, 15f, 0f), true, true, !jogadorXcrianca, visivel);
        var hb = new Vector3(0f, 15f + dif, 20f);
        var b = K(nb, C - hb, C + hb, true, true, true, visivel);
        return new[] { a, b };
    }
    // roda o combate <seg> s (passo fixo 0,02 s, como o jogo) e mede
    static string Rodar(string nome, PipaVerse.Pipa[] ks, float seg, PipaVerse.AjustesCorteLinha aj, System.Action<int> passo = null)
    {
        var c = new PipaVerse.CombateLinha { ajustes = aj };
        const float dt = 0.02f;
        int n = Mathf.RoundToInt(seg / dt), cortes = 0, contatos = 0; float primeiro = -1f; string quem = "";
        int pedidos0 = PipaVerse.Audio.SomLinhaCortando.Pedidos;
        float dif0 = PipaVerse.CombateLinha.DifAltura(ks[0], ks[1]);
        for (int i = 0; i < n; i++)
        {
            passo?.Invoke(i);
            foreach (var ev in c.Update(dt, ks))
            {
                if (!ev.corte || ev.loser == null) continue;
                cortes++;
                if (primeiro < 0f) primeiro = (i + 1) * dt;
                quem += $" [{(i + 1) * dt:F2}s cortada={ev.loser.owner} por={ev.winner.owner} forcado={ev.forcado} dif_no_corte={PipaVerse.CombateLinha.DifAltura(ks[0], ks[1]):F2}m]";
            }
            if (c.EmContato(ks[0])) contatos++;
        }
        int vivas = 0; foreach (var k in ks) if (k.Active) vivas++;
        return $"{nome}: pipaA.y={ks[0].position.y:F2} pipaB.y={ks[1].position.y:F2} dif_inicio={dif0:F2}m limite={aj.difAlturaCorte:F1}m | "
             + $"cortes={cortes} 1o_corte={(primeiro < 0 ? "NUNCA" : primeiro.ToString("F2") + "s")} quadros_em_contato={contatos}/{n} vivas={vivas}/2 "
             + $"saidas_por_altura={c.SaidasAltura} sons_pedidos={PipaVerse.Audio.SomLinhaCortando.Pedidos - pedidos0}{quem}\n";
    }
  const string EV = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t25_altura_corte/";
  static object G(object o, string n) => o.GetType().GetField(n, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(o);
  static PipaVerse.CameraRig rig; static PipaVerse.UI.MetrosPipa metros; static Vector3 C3, C10, Cm;
  static PipaVerse.Pipa[] p3, p10; static PipaVerse.CombateLinha c3, c10; static double t0, tAnt; static int fase; static StringBuilder log = new StringBuilder();
  static float corte3 = -1f, corte10 = -1f; static int sons0;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (J == null) return "sem Jogo";
    var jog = (PipaVerse.Jogador)G(J, "jogador"); rig = (PipaVerse.CameraRig)G(J, "rig"); metros = (PipaVerse.UI.MetrosPipa)G(J, "metrosPipa");
    EditorApplication.update -= Passo; Limpar(); log.Clear();
    var aj = PipaVerse.AjustesCorteLinha.Atual;
    log.AppendLine($"Play={Application.isPlaying}  ajustes do jogo: difAlturaCorte={aj.difAlturaCorte} m  tempoMaxCruzado={aj.tempoMaxCruzado} s");
    var f = rig.camera.transform.forward; f.y = 0; f.Normalize(); var r = Vector3.Cross(Vector3.up, f);
    var p = jog.Posicao;
    var ct = rig.camera.transform; Vector3 soma = Vector3.zero; int nn = 0; var tt = PipaVerse.Pipa.Todas;
    for (int i = 0; i < tt.Count; i++) if (tt[i].state == PipaVerse.EstadoPipa.Voando && (tt[i].position - p).magnitude < 130f) { soma += tt[i].position; nn++; }
    var dirC = nn > 0 ? soma / nn - ct.position : f; dirC.y = 0; dirC.Normalize(); f = dirC; r = Vector3.Cross(Vector3.up, f);
    Cm = ct.position + f * 60f + Vector3.up * 30f; C3 = Cm - r * 22f; C10 = Cm + r * 22f;
    // 1) passo fixo
    log.Append(Rodar("PASSO FIXO dif 3 m ", Par(C3, 3f, "Leo", "Bia", false, false), 20f, aj)); Limpar();
    log.Append(Rodar("PASSO FIXO dif 10 m", Par(C10, 10f, "Caio", "Duda", false, false), 20f, aj)); Limpar();
    log.Append(Rodar("PASSO FIXO jogador x criança dif 3 m ", Par(C3, 3f, "Voce", "Luna", false, true), 20f, aj)); Limpar();
    log.Append(Rodar("PASSO FIXO jogador x criança dif 10 m", Par(C10, 10f, "Voce", "Luna", false, true), 20f, aj)); Limpar();
    // 2) no céu, quadro a quadro
    p3 = Par(C3, 3f, "Leo", "Bia", true, false); p10 = Par(C10, 10f, "Caio", "Duda", true, false);
    c3 = new PipaVerse.CombateLinha(); c10 = new PipaVerse.CombateLinha();   // ajustes nulos = os do jogo (json)
    corte3 = corte10 = -1f; sons0 = PipaVerse.Audio.SomLinhaCortando.Pedidos;
    t0 = tAnt = EditorApplication.timeSinceStartup; fase = 0;
    EditorApplication.update += Passo;
    return log.ToString();
  }
  static void Mirar() {
    var cam = rig.camera.transform.position; var d = (Cm + Vector3.up * 8f) - cam; var dh = new Vector3(d.x, 0, d.z);
    rig.yaw = Mathf.Atan2(dh.x, -dh.z); rig.pitch = Mathf.Clamp(Mathf.Atan2(d.y, dh.magnitude) * 0.9f, -0.75f, 1.2f);
  }
  static string Estado(string nome, PipaVerse.Pipa[] ks) => $"{nome}: {ks[0].owner} y={ks[0].position.y:F1} {ks[0].state} rótulo={Mathf.RoundToInt(ks[0].lineLength)} m | {ks[1].owner} y={ks[1].position.y:F1} {ks[1].state} rótulo={Mathf.RoundToInt(ks[1].lineLength)} m | dif={PipaVerse.CombateLinha.DifAltura(ks[0], ks[1]):F1} m";
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; return; }
    double agora = EditorApplication.timeSinceStartup, t = agora - t0; float dt = Mathf.Min(0.1f, (float)(agora - tAnt)); tAnt = agora;
    try {
      Mirar();
      if (fase == 0 && t > 2) { fase = 1; log.AppendLine($"--- foto antes (t={t:F1}s) rótulos à mostra={metros?.Visiveis}"); log.AppendLine(Estado("par 3 m ", p3)); log.AppendLine(Estado("par 10 m", p10)); ScreenCapture.CaptureScreenshot(EV + "corte_1_antes.png", 1); t0 = agora; t = 0; }
      if (fase >= 1 && fase < 4) {
        float tc = (float)t;
        foreach (var ev in c3.Update(dt, p3)) if (ev.corte && corte3 < 0f) { corte3 = tc; log.AppendLine($"par 3 m : CORTE em {tc:F2}s no Play — cortada={ev.loser.owner} por={ev.winner.owner} forcado={ev.forcado} dif={PipaVerse.CombateLinha.DifAltura(p3[0], p3[1]):F2} m"); }
        foreach (var ev in c10.Update(dt, p10)) if (ev.corte && corte10 < 0f) { corte10 = tc; log.AppendLine($"par 10 m: CORTE em {tc:F2}s no Play — ERRO (não podia)"); }
      }
      if (fase == 1 && t > 1.5) { fase = 2; log.AppendLine($"--- foto cruzadas (t={t:F1}s): par 3 m em contato={c3.EmContato(p3[0])} cruzamentos={c3.Cruzamentos} | par 10 m em contato={c10.EmContato(p10[0])} cruzamentos={c10.Cruzamentos}"); ScreenCapture.CaptureScreenshot(EV + "corte_2_cruzadas.png", 1); }
      if (fase == 2 && t > 12) { fase = 3; log.AppendLine($"--- foto depois (t={t:F1}s) rótulos à mostra={metros?.Visiveis}"); log.AppendLine(Estado("par 3 m ", p3)); log.AppendLine(Estado("par 10 m", p10)); ScreenCapture.CaptureScreenshot(EV + "corte_3_depois.png", 1); }
      if (fase == 3 && t > 14) { fase = 4;
        log.AppendLine($"RESULTADO NO PLAY: par 3 m cortou={(corte3 >= 0)} ({corte3:F2}s) | par 10 m cortou={(corte10 >= 0)} | saídas por altura 10 m={c10.SaidasAltura} | sons do corte pedidos={PipaVerse.Audio.SomLinhaCortando.Pedidos - sons0}");
        System.IO.File.WriteAllText(EV + "corte_medidas.txt", log.ToString());
        Limpar(); EditorApplication.update -= Passo; }
    } catch (System.Exception e) { System.IO.File.WriteAllText(EV + "corte_erro.txt", e.ToString() + "\n" + log); Limpar(); EditorApplication.update -= Passo; }
  }
}
