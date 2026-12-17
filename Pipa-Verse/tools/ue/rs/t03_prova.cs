// 12/11/2026 (t03 — "Ré da bike": arrancada, ré e freio). Roda DENTRO de um Play já aberto com a cidade carregada (não entra/sai
// do Play, não grava .cs, não troca o save). Escolhe, entre o jogador e as BMX livres do mapa, o ponto com mais rua reta livre
// (sem parede, chão no mesmo nível, sem água), estaciona a BMX ali e monta. Com TECLAS REAIS (Input System, como o a9_zb) roda 4
// provas e REGISTRA QUADRO A QUADRO (t, dt, teclas, v interna, velocidade medida pelo deslocamento, θ do pedivela, em pé, sprint,
// distância osso do pé → pedal mais perto):
//   A_antes / A_depois : W 3,5 s (arrancada até 4,5 m/s) → S 5 s (freio até parar e depois ré)
//   B_antes / B_depois : Shift+W 4,5 s (arrancada até 11 m/s) → S 3 s (freio de 11 m/s)
// "antes" = números de antes postos no AjustesBike por reflexão (acelera 3 m/s², ré 1,5 m/s, freio 6 m/s² — a conta antiga);
// "depois" = os padrões novos do AjustesBike. No fim volta os padrões novos.
// Logs: tools/agentes_12-11/t03_re_bike/log_<rot>.txt; fotos: .../fotos/t03_<rot>_<n>.png; resumo/estado: prova_estado.txt
// ARG "ler" (troque a constante) devolve o estado. Duração total ~50 s.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Reflection; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "rodar"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t03_re_bike/";
  class Prova { public string rot, modo; public float dur; public (Key k, float a, float b)[] jan; public float[] fotos; }
  static readonly Prova[] provas = {
    new Prova { rot = "A_antes",  modo = "antes",  dur = 8.5f, jan = new[] { (Key.W, 0f, 3.5f), (Key.S, 3.5f, 8.5f) }, fotos = new[] { 0.6f, 3.8f, 7.5f } },
    new Prova { rot = "A_depois", modo = "depois", dur = 8.5f, jan = new[] { (Key.W, 0f, 3.5f), (Key.S, 3.5f, 8.5f) }, fotos = new[] { 0.6f, 3.8f, 7.5f } },
    new Prova { rot = "B_antes",  modo = "antes",  dur = 7.5f, jan = new[] { (Key.W, 0f, 4.5f), (Key.LeftShift, 0f, 4.5f), (Key.S, 4.5f, 7.5f) }, fotos = new[] { 1.5f, 4.9f } },
    new Prova { rot = "B_depois", modo = "depois", dur = 7.5f, jan = new[] { (Key.W, 0f, 4.5f), (Key.LeftShift, 0f, 4.5f), (Key.S, 4.5f, 7.5f) }, fotos = new[] { 1.5f, 4.9f } },
  };
  static readonly string[] CAMPOS = { "aceleraArrancada", "aceleraAlta", "velRe", "aceleraRe", "freia" };
  static int ip, fase, nFoto, ultQ; static float tF, t0, tAnt; static Vector3 pAnt, ponto, dirPonto; static float livrePonto;
  static System.Text.StringBuilder log = new System.Text.StringBuilder(), est = new System.Text.StringBuilder();
  static PipaVerse.Jogador jog; static PipaVerse.Pedalar ped; static Animator an; static Key[] teclas = new Key[0];
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, float x) { var f = o.GetType().GetField(n, F); if (f != null) f.SetValue(o, x); }
  static void Est(string s) { est.AppendLine($"{System.DateTime.Now:HH:mm:ss} {s}"); System.IO.File.WriteAllText(D + "prova_estado.txt", est.ToString()); }

  public static string Run() {
    if (ARG == "ler") return System.IO.File.Exists(D + "prova_estado.txt") ? System.IO.File.ReadAllText(D + "prova_estado.txt") : "sem estado";
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (jog == null) return "ERRO: sem jogador (cidade carregada?)";
    ped = jog.GetComponent<PipaVerse.Pedalar>(); if (ped == null) return "ERRO: sem Pedalar";
    if (ped.aj == null || ped.aj.GetType().GetField("aceleraArrancada") == null) return "ERRO: código do t03 não compilado (AjustesBike sem aceleraArrancada)";
    var av = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>(); an = av != null ? av.AnimatorVisivel : null;
    Application.runInBackground = true;
    est.Clear();
    // ponto com mais rua livre: o jogador e cada BMX livre
    var cand = new List<Vector3> { jog.transform.position };
    cand.AddRange(PipaVerse.Bicicleta.Todos.Where(b => b != null && !b.Montada).Select(b => b.transform.position));
    livrePonto = -1f;
    foreach (var c in cand) { float l = Melhor(c, out var d); if (l > livrePonto) { livrePonto = l; ponto = c; dirPonto = d; } }
    Est($"ponto {ponto:F2} dir {dirPonto:F2} rua livre {livrePonto:F0} m (de {cand.Count} candidatos)");
    ip = 0; fase = 0; ultQ = -1;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B; EditorApplication.update -= Q; EditorApplication.update += Q;
    return $"rodando t03_prova (~50 s); ponto {ponto:F1} livre {livrePonto:F0} m — estado em {D}prova_estado.txt";
  }

  static float Melhor(Vector3 p0, out Vector3 dirM) {
    float melhor = -1f; dirM = Vector3.forward;
    for (int i = 0; i < 36; i++) {
      float g = i * 10f * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); float livre = 0f;
      // lado esquerdo também livre (o jogador monta pela esquerda)
      float lim = Physics.SphereCast(p0 + Vector3.up * 0.8f, 0.6f, dir, out var h, 60f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 60f;
      for (float s = 1f; s <= lim; s += 1f) {
        var q = p0 + dir * s;
        if (!Physics.Raycast(q + Vector3.up * 1.5f, Vector3.down, out var hc, 3f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hc.point.y - p0.y) > 0.25f) break;
        var nv = PipaVerse.AguaMundo.Nivel(q); if (nv.HasValue && nv.Value > hc.point.y) break;
        livre = s;
      }
      if (livre > melhor) { melhor = livre; dirM = dir; }
    }
    return melhor;
  }

  static void Ajustes(string modo) {
    var aj = ped.aj; var novo = new PipaVerse.AjustesBike();
    if (modo == "antes") { S(aj, "aceleraArrancada", 3f); S(aj, "aceleraAlta", 3f); S(aj, "velRe", 1.5f); S(aj, "aceleraRe", 6f); S(aj, "freia", 6f); }
    else foreach (var n in CAMPOS) S(aj, n, (float)G(novo, n));
  }

  static void B() {
    var kb = Keyboard.current; if (kb == null) return;
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, new KeyboardState(teclas), InputUpdateType.Dynamic);
  }

  static void Fim(string s) {
    teclas = new Key[0]; Ajustes("depois");
    var kb = Keyboard.current; if (kb != null) InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic);
    InputSystem.onBeforeUpdate -= B; EditorApplication.update -= Q; Est(s);
  }

  static float Pe(HumanBodyBones b) {
    if (an == null || ped.Bike == null) return -1f; var m = an.GetBoneTransform(b); if (m == null) return -1f; float best = 999f;
    foreach (Transform c in ped.Bike.transform) { if (!c.name.StartsWith("Pedal")) continue; var r = c.GetComponent<Renderer>(); var x = r != null ? r.bounds.center : c.position; best = Mathf.Min(best, Vector3.Distance(m.position, x)); }
    return best * 100f;
  }

  static void Q() {
    if (!Application.isPlaying) { Fim("ERRO: o Play parou no meio"); return; }
    if (Time.frameCount == ultQ) return; ultQ = Time.frameCount;
    var pr = provas[ip]; float t = Time.time;
    if (fase == 0) {   // preparar: desmonta, põe no ponto, estaciona a BMX livre mais perto ali, monta
      teclas = new Key[0];
      if (ped.Ativo) ped.Desmontar();
      jog.Teleportar(ponto - Vector3.Cross(Vector3.up, dirPonto) * 0.6f); Physics.SyncTransforms();
      var b = PipaVerse.Bicicleta.Todos.Where(x => x != null && !x.Montada).OrderBy(x => (x.transform.position - ponto).sqrMagnitude).FirstOrDefault();
      if (b == null) { Fim("ERRO: sem BMX livre"); return; }
      b.Estacionar(ponto, PipaVerse.Tri.YawDe(dirPonto)); Physics.SyncTransforms();
      bool ok = ped.AlternarMontar(true);
      Est($"{pr.rot}: montar={ok} bike={b.name}");
      fase = 1; tF = t; return;
    }
    if (fase == 1) {   // espera montar e assentar
      if (t - tF < 1.5f || ped.Animando) { if (t - tF > 8f) { Fim($"ERRO: {pr.rot} não montou"); } return; }
      if (!ped.Ativo) { Fim($"ERRO: {pr.rot} não montou"); return; }
      Ajustes(pr.modo); var aj = ped.aj;
      log.Clear();
      log.AppendLine($"# {pr.rot} modo={pr.modo} bike={ped.Bike.name} ponto={ponto:F2} dir={dirPonto:F2} livre={livrePonto:F0}m aceleraArrancada={aj.aceleraArrancada} aceleraAlta={aj.aceleraAlta} velRe={aj.velRe} aceleraRe={aj.aceleraRe} freia={aj.freia} solta={ped.solta} velNormal={ped.velNormal} velRapida={ped.velRapida}");
      log.AppendLine("t\tdt\tteclas\tv\tv_medida\ttheta\temPe\tsprint\tpeE_cm\tpeD_cm\tx\tz");
      t0 = t; tAnt = -1f; pAnt = jog.transform.position; nFoto = 0; fase = 2; return;
    }
    // fase 2: prova
    float tt = t - t0;
    teclas = pr.jan.Where(w => tt >= w.a && tt < w.b).Select(w => w.k).Distinct().ToArray();
    var pos = jog.transform.position; float dt = tAnt < 0f ? 0f : tt - tAnt; var d = pos - pAnt; d.y = 0f; tAnt = tt; pAnt = pos;
    float yaw = (float)G(ped, "yaw"); float vm = dt > 1e-4f ? Vector3.Dot(d, PipaVerse.Tri.Frente(yaw)) / dt : 0f;
    log.AppendLine($"{tt:F3}\t{dt:F3}\t{string.Join("", teclas.Select(k => k.ToString()))}\t{(float)G(ped, "v"):F2}\t{vm:F2}\t{(float)G(ped, "theta"):F2}\t{(float)G(ped, "emPe"):F2}\t{(float)G(ped, "sprint"):F2}\t{Pe(HumanBodyBones.LeftFoot):F1}\t{Pe(HumanBodyBones.RightFoot):F1}\t{pos.x:F2}\t{pos.z:F2}");
    if (nFoto < pr.fotos.Length && tt >= pr.fotos[nFoto]) { nFoto++; ScreenCapture.CaptureScreenshot(D + "fotos/t03_" + pr.rot + "_" + nFoto + ".png"); log.AppendLine($"  [foto t03_{pr.rot}_{nFoto}]"); }
    if (tt >= pr.dur + 0.4f) {
      System.IO.File.WriteAllText(D + "log_" + pr.rot + ".txt", log.ToString()); Est($"{pr.rot}: pronto ({log.Length} bytes)");
      ip++; fase = 0;
      if (ip >= provas.Length) Fim("FIM: 4 provas prontas — rodar python curvas.py");
    }
  }
}
