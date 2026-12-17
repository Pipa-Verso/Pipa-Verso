// 13/11/2026 (t03 — RODADA 4 da prova). A prova3 (Fase D, 02:10) ficou 53 s presa em "montar" e foi cortada (o Play caiu por falta
// de memória): o critério "pé mais perto ≤ 8 cm" media do osso do TORNOZELO ao centro do pedal — com o pé certo no pedal isso dá
// ~16 cm (a t02 mediu 159 mm), então nunca passava. Agora: montado = fase Andando (Pedalar.Animando = false); o contato pé×pedal é
// medido NA MALHA (sapato assado × caixa da malha do pedal, mm) e só REGISTRADO (é o t02 quem julga o contato); as curvas de
// arrancada/freio/ré não dependem dele. Saída: log_A4_*/log_B4_*, rodada4/prova4_estado.txt.
// 13/11/2026 (t03 — RODADA 3 da prova). A prova2 (00:48) saiu "PROVA INVÁLIDA: A2_antes montado mas pé×pedal 38,1 cm" — erro DA
// PROVA: montado a bike fica na pose parada (Pedalar.cs:242, pose_parado_bmx) com UM pé no chão, e a prova exigia os dois no pedal
// antes do W. Agora: montado = fase Andando + o pé mais perto no pedal (≤ 8 cm); com W há 1 s, os dois pés no pedal (≤ 8 cm).
// 12/11/2026 23:xx (t03 — "Ré da bike", RODADA 2). A prova 1 (21:56) foi INVÁLIDA: escolheu a BMX da oficina (4,0;67), que fica no
// gatilho da missão do Cap. 1 — a fala do Marreco abriu (fotos/t03_A_depois_2.png) e o jogador não andou (v=0,00 nos 4 logs; o
// "pé→pedal" de 174 m mostra que o Animator lido não era o do corpo na bike). Esta versão:
//  • usa a reta do campo do parque (770,75; 0,50; 38,08), 80 m livres medidos pelo t17 (sem fala), direção escolhida ali;
//  • fecha qualquer fala aberta (Dialogo.Cancelar) a cada quadro e anota;
//  • monta com repetição até 8 s e só começa montado de verdade (Ativo, fase Andando, pé×pedal ≤ 8 cm); senão "PROVA INVÁLIDA";
//  • pé×pedal com o Animator humano do jogador (o mesmo que o t02 usa) e pedais por "Pedal*" em qualquer nível;
//  • relógio fixo 1/60 s (Time.captureDeltaTime): com o editor a ~13 fps cada quadro tinha ~0,07 s e a curva de v saía com 1 ponto
//    a cada 0,3 m/s; com o relógio fixo a curva tem 60 pontos/s de jogo e o tempo do log = tempo de jogo (igual a um PC a 60 fps);
//  • W 3,5 s → S 5 s (A) e Shift+W 4,5 s → S 3 s (B), antes (3 / 1,5 / 6 por reflexão) e depois (padrões novos), como a prova 1.
// Logs: tools/agentes_12-11/t03_re_bike/log_A3_antes.txt … log_B3_depois.txt (mesmo formato; o curvas.py lê), fotos/t03_A3_*.png,
// estado em rodada3/prova3_estado.txt ("FIM: 4 provas prontas"). Roda DENTRO do Play aberto com a cidade; não entra/sai do Play,
// não grava .cs, não troca o save. ~50 s.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Reflection; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t03_re_bike/";
  static readonly Vector3 PONTO = new Vector3(770.75f, 0.50f, 38.08f);
  class Prova { public string rot, modo; public float dur; public (Key k, float a, float b)[] jan; public float[] fotos; }
  static readonly Prova[] provas = {
    new Prova { rot = "A4_antes",  modo = "antes",  dur = 8.5f, jan = new[] { (Key.W, 0f, 3.5f), (Key.S, 3.5f, 8.5f) }, fotos = new[] { 0.6f, 3.8f, 7.5f } },
    new Prova { rot = "A4_depois", modo = "depois", dur = 8.5f, jan = new[] { (Key.W, 0f, 3.5f), (Key.S, 3.5f, 8.5f) }, fotos = new[] { 0.6f, 3.8f, 7.5f } },
    new Prova { rot = "B4_antes",  modo = "antes",  dur = 7.5f, jan = new[] { (Key.W, 0f, 4.5f), (Key.LeftShift, 0f, 4.5f), (Key.S, 4.5f, 7.5f) }, fotos = new[] { 1.5f, 4.9f } },
    new Prova { rot = "B4_depois", modo = "depois", dur = 7.5f, jan = new[] { (Key.W, 0f, 4.5f), (Key.LeftShift, 0f, 4.5f), (Key.S, 4.5f, 7.5f) }, fotos = new[] { 1.5f, 4.9f } },
  };
  static readonly string[] CAMPOS = { "aceleraArrancada", "aceleraAlta", "velRe", "aceleraRe", "freia" };
  static bool conferiuV; static int ip, fase, nFoto, ultQ, tentativas; static float tF, t0, tAnt; static Vector3 pAnt, ponto, dirPonto; static float livrePonto;
  static System.Text.StringBuilder log = new System.Text.StringBuilder(), est = new System.Text.StringBuilder();
  static PipaVerse.Jogador jog; static PipaVerse.Pedalar ped; static Animator an; static Key[] teclas = new Key[0];
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, float x) { var f = o.GetType().GetField(n, F); if (f != null) f.SetValue(o, x); }
  static void Est(string s) { est.AppendLine($"{System.DateTime.Now:HH:mm:ss} {s}"); System.IO.Directory.CreateDirectory(D + "rodada4"); System.IO.File.WriteAllText(D + "rodada4/prova4_estado.txt", est.ToString()); }

  public static string Run() {
    if (ARG == "ler") return System.IO.File.Exists(D + "rodada4/prova4_estado.txt") ? System.IO.File.ReadAllText(D + "rodada4/prova4_estado.txt") : "sem estado";
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    jog = PipaVerse.Jogador.Atual ?? Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (jog == null) return "ERRO: sem jogador (cidade carregada?)";
    ped = jog.GetComponent<PipaVerse.Pedalar>(); if (ped == null) return "ERRO: sem Pedalar";
    if (ped.aj == null || ped.aj.GetType().GetField("aceleraArrancada") == null) return "ERRO: código do t03 não compilado (AjustesBike sem aceleraArrancada)";
    Application.runInBackground = true; est.Clear();
    ponto = PONTO; if (PipaVerse.Bicicleta.ChaoY(PONTO + Vector3.up, out float y0)) ponto.y = y0;
    livrePonto = Melhor(ponto, out dirPonto);
    Est($"ponto {ponto:F2} dir {dirPonto:F2} rua livre {livrePonto:F0} m (campo do parque; prova 1 tinha ido para a oficina com fala aberta)");
    if (livrePonto < 45f) Est("AVISO: menos de 45 m livres — o B (11 m/s) pode bater; ver log");
    ip = 0; fase = 0; ultQ = -1; tentativas = 0;
    Time.captureDeltaTime = 1f / 60f;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B; EditorApplication.update -= Q; EditorApplication.update += Q;
    return $"rodando t03_prova4 (~50 s de jogo, relógio 1/60); ponto {ponto:F1} livre {livrePonto:F0} m — estado em {D}rodada4/prova4_estado.txt";
  }

  static float Melhor(Vector3 p0, out Vector3 dirM) {
    float melhor = -1f; dirM = Vector3.forward;
    for (int i = 0; i < 36; i++) {
      float g = i * 10f * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); float livre = 0f;
      float lim = Physics.SphereCast(p0 + Vector3.up * 0.8f, 0.6f, dir, out var h, 80f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 80f;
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
    teclas = new Key[0]; Time.captureDeltaTime = 0f; try { Ajustes("depois"); } catch { }
    var kb = Keyboard.current; if (kb != null) InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic);
    InputSystem.onBeforeUpdate -= B; EditorApplication.update -= Q;
    try { if (ped != null && ped.Ativo) ped.Desmontar(); } catch { }
    Est(s);
  }

  static float Pe(HumanBodyBones b) {
    if (an == null || ped.Bike == null) return -1f; var m = an.GetBoneTransform(b); if (m == null) return -1f; float best = 999f;
    foreach (var r in ped.Bike.GetComponentsInChildren<Renderer>()) { if (!r.name.StartsWith("Pedal")) continue; best = Mathf.Min(best, Vector3.Distance(m.position, r.bounds.center)); }
    return best * 100f;
  }

  static Mesh assada;
  static float ContatoMalha(bool esq, out float pen) {
    pen = 0f; if (an == null || ped.Bike == null) return -1f; var osso = an.GetBoneTransform(esq ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); if (osso == null) return -1f;
    var pedais = ped.Bike.GetComponentsInChildren<MeshFilter>().Where(m => m.name.StartsWith("Pedal") && m.sharedMesh != null).ToArray(); if (pedais.Length == 0) return -1f;
    if (assada == null) assada = new Mesh(); float melhor = 9.99f; int n = 0;
    for (int modo = 0; modo < 2 && n == 0; modo++)
      foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>()) {
        if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
        smr.BakeMesh(assada, modo == 0); var vs = assada.vertices; var tr = smr.transform; var mt = tr.localToWorldMatrix;
        for (int i = 0; i < vs.Length; i++) {
          var w = modo == 0 ? tr.position + tr.rotation * vs[i] : mt.MultiplyPoint3x4(vs[i]);
          if ((w - osso.position).sqrMagnitude > 0.0625f) continue; n++;
          foreach (var pf in pedais) {
            var lp = pf.transform.InverseTransformPoint(w); var b = pf.sharedMesh.bounds;
            var c = new Vector3(Mathf.Clamp(lp.x, b.min.x, b.max.x), Mathf.Clamp(lp.y, b.min.y, b.max.y), Mathf.Clamp(lp.z, b.min.z, b.max.z));
            float d = (w - pf.transform.TransformPoint(c)).magnitude;
            if (d < 1e-6f) { var sc = pf.transform.lossyScale; pen = Mathf.Max(pen, Mathf.Min(Mathf.Min((lp.x - b.min.x) * sc.x, (b.max.x - lp.x) * sc.x), Mathf.Min(Mathf.Min((lp.y - b.min.y) * sc.y, (b.max.y - lp.y) * sc.y), Mathf.Min((lp.z - b.min.z) * sc.z, (b.max.z - lp.z) * sc.z)))); }
            melhor = Mathf.Min(melhor, d);
          }
        }
      }
    pen *= 1000f; return n == 0 ? -1f : melhor * 1000f;
  }
  static string ContatoTxt() { float e = ContatoMalha(true, out float pe_), d = ContatoMalha(false, out float pd_); return $"MALHA pé×pedal esq {e:F1} mm (dentro {pe_:F1}) | dir {d:F1} mm (dentro {pd_:F1})"; }
  static float PeOu(HumanBodyBones b) { float x = Pe(b); return x < 0f ? 999f : x; }
  static void FecharFala() {
    var dl = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
    if (dl != null && dl.Ativo) { dl.Cancelar(); Est($"fala aberta fechada (Dialogo.Cancelar) em {provas[Mathf.Min(ip, provas.Length - 1)].rot}"); }
  }

  static void Q() {
    if (!Application.isPlaying) { Fim("ERRO: o Play parou no meio"); return; }
    if (Time.frameCount == ultQ) return; ultQ = Time.frameCount;
    FecharFala();
    var pr = provas[ip]; float t = Time.time;
    if (fase == 0) {   // preparar: desmonta, põe no ponto, estaciona a BMX livre mais perto ali
      teclas = new Key[0];
      if (ped.Ativo) { ped.Desmontar(); return; }
      jog.Teleportar(ponto - Vector3.Cross(Vector3.up, dirPonto) * 0.6f); jog.Virar(PipaVerse.Tri.YawDe(dirPonto)); Physics.SyncTransforms();
      var b = PipaVerse.Bicicleta.Todos.Where(x => x != null && !x.Montada && x.gameObject.activeInHierarchy).OrderBy(x => (x.transform.position - ponto).sqrMagnitude).FirstOrDefault();
      if (b == null) { Fim("PROVA INVÁLIDA: sem BMX livre"); return; }
      b.Estacionar(ponto, PipaVerse.Tri.YawDe(dirPonto)); Physics.SyncTransforms();
      Est($"{pr.rot}: BMX {b.name} estacionada no ponto");
      fase = 1; tF = t; tentativas = 0; return;
    }
    if (fase == 1) {   // monta com repetição; só segue montado de verdade
      an = jog.GetComponentsInChildren<Animator>().FirstOrDefault(x => x.isHuman && x.isActiveAndEnabled);
      if (ped.Ativo && !ped.Animando && t - tF > 1.2f) {
        if (an == null) { if (t - tF > 8f) Fim($"PROVA INVÁLIDA: {pr.rot} sem Animator"); return; }
        float pe = Mathf.Min(PeOu(HumanBodyBones.LeftFoot), PeOu(HumanBodyBones.RightFoot));
        Est($"{pr.rot}: montado (fase Andando, pose parada) — {ContatoTxt()} | osso tornozelo×centro do pedal {pe:F1} cm (só referência)");
        Est($"{pr.rot}: montado de verdade em {t - tF:F1} s (tentativas {tentativas}), pé×pedal {pe:F1} cm");
        Ajustes(pr.modo); var aj = ped.aj;
        log.Clear();
        log.AppendLine($"# {pr.rot} modo={pr.modo} bike={ped.Bike.name} ponto={ponto:F2} dir={dirPonto:F2} livre={livrePonto:F0}m relogio=1/60 aceleraArrancada={aj.aceleraArrancada} aceleraAlta={aj.aceleraAlta} velRe={aj.velRe} aceleraRe={aj.aceleraRe} freia={aj.freia} solta={ped.solta} velNormal={ped.velNormal} velRapida={ped.velRapida}");
        log.AppendLine("t\tdt\tteclas\tv\tv_medida\ttheta\temPe\tsprint\tpeE_cm\tpeD_cm\tx\tz");
        t0 = t; tAnt = -1f; pAnt = jog.transform.position; nFoto = 0; conferiuV = false; fase = 2; return;
      }
      if (!ped.Ativo && t - tF > 0.5f + tentativas * 1.0f) { tentativas++; bool ok = ped.AlternarMontar(true); Est($"{pr.rot}: montar tentativa {tentativas} -> {ok} (congelado={jog.congelado} noChão={jog.grounded})"); }
      if (t - tF > 8f) Fim($"PROVA INVÁLIDA: {pr.rot} não montou em 8 s");
      return;
    }
    // fase 2: prova
    if (!ped.Ativo) { Fim($"PROVA INVÁLIDA: {pr.rot} desmontou no meio (t={t - t0:F2})"); return; }
    float tt = t - t0;
    teclas = pr.jan.Where(w => tt >= w.a && tt < w.b).Select(w => w.k).Distinct().ToArray();
    var pos = jog.transform.position; float dt = tAnt < 0f ? 0f : tt - tAnt; var d = pos - pAnt; d.y = 0f; tAnt = tt; pAnt = pos;
    float yaw = (float)G(ped, "yaw"); float vm = dt > 1e-4f ? Vector3.Dot(d, PipaVerse.Tri.Frente(yaw)) / dt : 0f;
    log.AppendLine($"{tt:F3}\t{dt:F3}\t{string.Join("", teclas.Select(k => k.ToString()))}\t{(float)G(ped, "v"):F2}\t{vm:F2}\t{(float)G(ped, "theta"):F2}\t{(float)G(ped, "emPe"):F2}\t{(float)G(ped, "sprint"):F2}\t{Pe(HumanBodyBones.LeftFoot):F1}\t{Pe(HumanBodyBones.RightFoot):F1}\t{pos.x:F2}\t{pos.z:F2}");
    if (nFoto < pr.fotos.Length && tt >= pr.fotos[nFoto]) { nFoto++; ScreenCapture.CaptureScreenshot(D + "fotos/t03_" + pr.rot + "_" + nFoto + ".png"); log.AppendLine($"  [foto t03_{pr.rot}_{nFoto}]"); }
    if (!conferiuV && tt >= 1.0f) { string cm = ContatoTxt(); log.AppendLine($"  W há 1 s: {cm}"); Est($"{pr.rot}: W há 1 s — {cm}"); }
    if (!conferiuV && tt >= 1.0f && (conferiuV = true) && (float)G(ped, "v") < 1f) { Fim($"PROVA INVÁLIDA: {pr.rot} com W há 1 s e v={(float)G(ped, "v"):F2}"); return; }
    if (tt >= pr.dur + 0.4f) {
      System.IO.File.WriteAllText(D + "log_" + pr.rot + ".txt", log.ToString()); Est($"{pr.rot}: pronto ({log.Length} bytes)");
      ip++; fase = 0;
      if (ip >= provas.Length) Fim("FIM: 4 provas prontas — rodar python curvas.py com A4_/B4_");
    }
  }
}
