// 19/10/2026 — TESTE FINAL DA CHUVA (etapas 1–5), EM PLAY depois de rodas_entrar.cs. Fotos pela câmera do jogo (ScreenCapture;
// nas fotos de zoom a MESMA câmera é posta no lugar só na hora de renderizar, como no ceu_fotos.cs) e números em
// tools/chuva/teste_final2/relatorio.txt (gravado a cada passo). Mexe no estado SÓ em memória (save copiado antes, devolvido depois).
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Rendering;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/chuva/teste_final2/";
  const string CHAVE = "chuva_teste_final_cb";
  static object G(object o, string n) { if (o == null) return null; var f = o.GetType().GetField(n, F); if (f != null) return f.GetValue(o); var p = o.GetType().GetProperty(n, F); return p != null ? p.GetValue(o) : null; }
  static void S(object o, string n, object v) { var f = o.GetType().GetField(n, F); if (f != null) f.SetValue(o, v); }
  static object M(object o, string n, params object[] a) { var m = o.GetType().GetMethod(n, F); return m != null ? m.Invoke(o, a) : null; }
  static object rig; static PipaVerse.Jogador jog; static PipaVerse.Jogo jogo; static StringBuilder rel; static List<string> erros = new List<string>();
  static Vector3 camPos; static Quaternion camRot; static bool camFixa;
  static void Log(string s) { rel.AppendLine(s); System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString()); }
  static void AoLog(string msg, string pilha, LogType t) { if ((t == LogType.Error || t == LogType.Exception || t == LogType.Assert) && erros.Count < 60) erros.Add($"{t}: {msg} | {pilha?.Split('\n').FirstOrDefault()}"); }
  static void Cb(ScriptableRenderContext c, Camera cam) { if (camFixa && cam == Camera.main) cam.transform.SetPositionAndRotation(camPos, camRot); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(D); foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    Application.logMessageReceived -= AoLog; Application.logMessageReceived += AoLog;
    var ant = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>; if (ant != null) RenderPipelineManager.beginCameraRendering -= ant;
    System.Action<ScriptableRenderContext, Camera> cb = Cb; RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    jogo.StartCoroutine(Rot()); return "teste final começou (~9 min)";
  }
  static void Fim() { camFixa = false; Application.logMessageReceived -= AoLog; var v = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>; if (v != null) RenderPipelineManager.beginCameraRendering -= v; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
  static void Cam(float yaw, float pitch, float dist) { var t = rig.GetType(); t.GetField("yaw").SetValue(rig, yaw); t.GetField("pitch").SetValue(rig, pitch); t.GetField("distancia").SetValue(rig, dist); }
  static IEnumerator Segurar(float s, float yaw, float pitch, float dist) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) { Cam(yaw, pitch, dist); yield return null; } }
  static IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
  static IEnumerator Foto(string nome) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
  static IEnumerator FotoDe(string nome, System.Func<(Vector3 p, Vector3 alvo)> onde, float espera = 0.25f) {
    camFixa = true; for (float t = 0; t < espera; t += Time.unscaledDeltaTime) { var o = onde(); camPos = o.p; camRot = Quaternion.LookRotation(o.alvo - o.p); yield return null; }
    var o2 = onde(); camPos = o2.p; camRot = Quaternion.LookRotation(o2.alvo - o2.p);
    yield return Foto(nome); camFixa = false; }
  static void Ja(PipaVerse.GTA4.ChuvaClima.Teste t) {
    PipaVerse.GTA4.ChuvaClima.Forcar(t); var c = PipaVerse.GTA4.ChuvaClima.Instancia;
    S(c, "nublado", G(c, "alvoTesteN")); S(c, "chuva", G(c, "alvoTesteC")); }
  static IEnumerator Umid(float u) { PipaVerse.GTA4.ChuvaChao.UmidadeForcada = u; for (int i = 0; i < 400 && Mathf.Abs(PipaVerse.GTA4.ChuvaChao.Umidade - u) > 0.01f; i++) yield return null; }
  static void Ir(Vector3 p) {
    float y = p.y; foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + 1.6f, p.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore)) if (!h.collider.isTrigger) { y = Mathf.Max(h.point.y, y); }
    jog.Teleportar(new Vector3(p.x, y + 0.05f, p.z)); }
  static float YawPara(Vector3 de, Vector3 para) { var d = para - de; return Mathf.Atan2(d.x, -d.z); }
  static float Chao(Vector3 p) { return Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN; }
  static bool NaRua(PipaVerse.AgendaNpc a) => a != null && a.isActiveAndEnabled && a.GetComponent<PipaVerse.GTA4.ControleMorador.Recolhido>() == null && !a.Escondido;
  static int MoradoresNaRua(Vector3 c, float r) { int n = 0; foreach (var a in PipaVerse.GTA4.ControleMorador.Todos()) if (a != null && NaRua(a) && (a.transform.position - c).sqrMagnitude < r * r) n++; return n; }

  // ------------------------------------------------ guarda-chuva: medidas do corpo e do objeto
  static string MedirNpc(PipaVerse.GTA4.ChuvaNoNpc c, out Animator an) {
    an = null; var av = c.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null) return "sem avatar";
    an = av.AnimatorVisivel; if (an == null) return "sem animator";
    var cab = an.GetBoneTransform(HumanBodyBones.Head); var pe = an.GetBoneTransform(HumanBodyBones.LeftFoot); var mao = an.GetBoneTransform(HumanBodyBones.RightHand);
    float alt = cab.position.y - Mathf.Min(pe.position.y, an.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
    var g = c.transform.Find("GuardaChuva_npc"); string sg = "sem guarda-chuva";
    if (g != null && g.gameObject.activeInHierarchy) {
      var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      float ang = Vector3.Angle(g.up, Vector3.up);
      float topoCabeca = cab.position.y + 0.14f * (alt / 1.45f);
      // cúpula = renderer mais largo; cabo = ponto mais baixo do objeto
      Renderer cup = rs.OrderByDescending(r => r.bounds.size.x * r.bounds.size.z).First();
      float folga = cup.bounds.min.y - topoCabeca;
      // cabeça dentro da cúpula na horizontal?
      var cabXZ = new Vector2(cab.position.x, cab.position.z); var cupXZ = new Vector2(cup.bounds.center.x, cup.bounds.center.z);
      float desvio = Vector2.Distance(cabXZ, cupXZ);
      // mão × cabo: distância da palma (mão + 6 cm para o médio) ao eixo da haste
      var med = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
      var palma = Vector3.Lerp(mao.position, med.position, 0.6f);
      var eixoP = g.position; var eixoD = g.up; var v = palma - eixoP; var perp = v - eixoD * Vector3.Dot(v, eixoD);
      sg = $"haste {ang:0.0}° da vertical | folga cúpula×topo da cabeça {folga * 100f:0} cm | centro da cúpula a {desvio * 100f:0} cm da cabeça | palma→eixo do cabo {perp.magnitude * 100f:0.0} cm | objeto {b.size.y:0.00} m alt";
    }
    return $"altura corpo {alt:0.00} m | {sg}";
  }
  static IEnumerator Pes(PipaVerse.GTA4.ChuvaNoNpc c, Animator an, float s, List<string> saida) {
    if (an == null) yield break;
    var pe = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot) };
    var toe = new[] { an.GetBoneTransform(HumanBodyBones.LeftToes) ?? pe[0], an.GetBoneTransform(HumanBodyBones.RightToes) ?? pe[1] };
    var ant = new Vector3[2]; bool primeiro = true; var alturasApoio = new List<float>(); var desliza = new List<float>(); float voo = 0;
    for (float t = 0; t < s; t += Time.deltaTime) {
      yield return new WaitForEndOfFrame();
      for (int i = 0; i < 2; i++) {
        float ch = Chao(pe[i].position); if (float.IsNaN(ch)) continue;
        float h = Mathf.Min(pe[i].position.y, toe[i].position.y) - ch;
        if (!primeiro) {
          var dv = pe[i].position - ant[i]; dv.y = 0;
          float vh = dv.magnitude / Mathf.Max(1e-3f, Time.deltaTime);
          if (h < 0.06f) { alturasApoio.Add(h); desliza.Add(vh); }
        }
        ant[i] = pe[i].position;
      }
      float minH = Mathf.Min(pe[0].position.y, pe[1].position.y) - Chao(c.transform.position);
      voo = Mathf.Max(voo, minH);
      primeiro = false;
    }
    alturasApoio.Sort(); desliza.Sort();
    string q(List<float> l, float p) => l.Count == 0 ? "-" : (l[Mathf.Clamp((int)(l.Count * p), 0, l.Count - 1)]).ToString("0.000");
    saida.Add($"pés: apoio altura mediana {q(alturasApoio, 0.5f)} m (mín {q(alturasApoio, 0f)}) | pé de apoio deslizando mediana {q(desliza, 0.5f)} m/s (p20 {q(desliza, 0.2f)}) | pé mais baixo acima do chão no máx {voo:0.000} m | amostras {alturasApoio.Count}");
  }

  static IEnumerator Rot() {
    rel = new StringBuilder(); rig = G(jogo, "rig"); jog = (PipaVerse.Jogador)G(jogo, "jogador");
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    float hora0 = PipaVerse.CicloDiaNoite.Hora;
    var missao = G(jogo, "missao"); var praca = G(missao, "praca_") as IList;
    Vector3 rua = new Vector3(14f, 0.2f, 62f);
    if (praca == null || praca.Count == 0) { M(missao, "IniciarLivre"); yield return Esperar(4f); praca = G(missao, "praca_") as IList; }
    Log($"início {System.DateTime.Now:HH:mm:ss} | missão fase={G(missao, "fase")} bloqueia={jogo.BloqueiaChuva} empinadores={praca?.Count}");

    // ================= base: dia, limpo, seco
    PipaVerse.CicloDiaNoite.DefinirHora(12f); Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Umid(0f);
    Ir(rua); yield return Segurar(3f, Mathf.PI, 0.05f, 5f);
    int ruaBase = MoradoresNaRua(rua, 70f);
    int pipasNoAr0 = 0; if (praca != null) foreach (var e in praca) { var k = G(e, "kite") as PipaVerse.Pipa; if (k != null && k.Active) pipasNoAr0++; }
    Log($"BASE limpo: moradores na rua (70 m)={ruaBase} | pipas de empinadores no ar={pipasNoAr0} | bichos sumidos={PipaVerse.GTA4.ChuvaAnimais.BichosSumidos} aves sumidas={PipaVerse.GTA4.ChuvaAnimais.AvesSumidas}");
    yield return Foto("00_base_limpo");

    // ================= 1. guarda-chuva nos moradores — no lugar mais cheio (célula de 40 m com mais moradores na rua)
    var celulas = new Dictionary<Vector2Int, (int n, Vector3 soma)>();
    foreach (var a in PipaVerse.GTA4.ControleMorador.Todos()) { if (a == null || !NaRua(a)) continue; var p0 = a.transform.position; var k = new Vector2Int(Mathf.FloorToInt(p0.x / 40f), Mathf.FloorToInt(p0.z / 40f));
      celulas.TryGetValue(k, out var v0); celulas[k] = (v0.n + 1, v0.soma + p0); }
    Vector3 cheio = rua; int nCheio = 0; foreach (var kv in celulas) if (kv.Value.n > nCheio) { nCheio = kv.Value.n; cheio = kv.Value.soma / kv.Value.n; }
    Log($"1. lugar mais cheio: {cheio} com {nCheio} moradores na célula de 40 m");
    Ir(cheio + new Vector3(2f, 0f, 2f)); yield return Segurar(5f, 0f, 0.05f, 5f);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f); yield return Segurar(4f, 0f, 0.05f, 5f);
    var cands = new List<PipaVerse.GTA4.ChuvaNoNpc>();
    foreach (var a in PipaVerse.GTA4.ControleMorador.Todos()) {
      if (a == null || !NaRua(a) || (a.transform.position - jog.Posicao).sqrMagnitude > 45f * 45f) continue;
      var c = a.GetComponent<PipaVerse.GTA4.ChuvaNoNpc>(); var nav = a.GetComponent<PipaVerse.NavegacaoNpc>();
      if (c == null || nav == null || !nav.Ativa || a.GetComponent<PipaVerse.GrupoNpc>() != null) continue;
      cands.Add(c); }
    // alturas diferentes: mede e escolhe o mais baixo, o do meio e o mais alto
    var alturas = new List<(float h, PipaVerse.GTA4.ChuvaNoNpc c)>();
    foreach (var c in cands) { var av = c.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var an = av != null ? av.AnimatorVisivel : null; if (an == null || !an.isHuman) continue;
      alturas.Add((an.GetBoneTransform(HumanBodyBones.Head).position.y - an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, c)); }
    alturas.Sort((x, y) => x.h.CompareTo(y.h));
    var escolhidos = new List<PipaVerse.GTA4.ChuvaNoNpc>();
    if (alturas.Count > 0) escolhidos.Add(alturas[0].c); if (alturas.Count > 2) escolhidos.Add(alturas[alturas.Count / 2].c); if (alturas.Count > 1) escolhidos.Add(alturas[alturas.Count - 1].c);
    Log($"1. candidatos com ChuvaNoNpc perto={cands.Count} (guarda-chuva={PipaVerse.GTA4.ChuvaPedestres.ComGuardaChuva} gola={PipaVerse.GTA4.ChuvaPedestres.ComGola} apressados={PipaVerse.GTA4.ChuvaPedestres.Apressados}) | Pronto={PipaVerse.GTA4.ChuvaNoNpc.Pronto}");
    var trocar = typeof(PipaVerse.GTA4.ChuvaNoNpc).GetMethod("Trocar", F);
    foreach (var c in escolhidos) { c.pedido = PipaVerse.GTA4.ChuvaNoNpc.Modo.GuardaChuva; trocar.Invoke(c, new object[] { PipaVerse.GTA4.ChuvaNoNpc.Modo.GuardaChuva }); }
    yield return Esperar(2.5f);
    int idx = 0;
    foreach (var c in escolhidos) {
      if (c == null) continue; idx++;
      string med = MedirNpc(c, out var an);
      var lst = new List<string>(); yield return Pes(c, an, 2.5f, lst);
      Log($"1. NPC{idx} '{c.name}' modo={c.Atual} vel={(c.GetComponent<PipaVerse.NavegacaoNpc>()?.Velocidade.magnitude ?? 0):0.00} m/s | {med} | {string.Join(" ", lst)}");
      var cc = c; var a2 = an;
      if (a2 != null) {
        yield return FotoDe($"01_npc{idx}_corpo", () => { var f = cc.transform.forward; var r = cc.transform.right; var p = cc.transform.position; return (p + f * 2.6f + r * 1.2f + Vector3.up * 1.5f, p + Vector3.up * 1.2f); });
        yield return FotoDe($"01_npc{idx}_mao_zoom", () => { var h = a2.GetBoneTransform(HumanBodyBones.RightHand).position; var f = cc.transform.forward; var r = cc.transform.right; return (h + r * 0.55f + f * 0.45f + Vector3.up * 0.1f, h); });
        yield return FotoDe($"01_npc{idx}_cupula_cabeca", () => { var h = a2.GetBoneTransform(HumanBodyBones.Head).position; var f = cc.transform.forward; var r = cc.transform.right; return (h + f * 1.2f + r * 0.4f + Vector3.up * 0.05f, h + Vector3.up * 0.25f); });
        yield return FotoDe($"01_npc{idx}_pes", () => { var p = cc.transform.position; var r = cc.transform.right; return (p + r * 1.6f + Vector3.up * 0.25f, p + Vector3.up * 0.15f); });
      }
    }
    // parado com guarda-chuva: pausa o primeiro
    if (escolhidos.Count > 0 && escolhidos[0] != null) {
      var c = escolhidos[0]; var nav = c.GetComponent<PipaVerse.NavegacaoNpc>(); nav.Pausar(true); yield return Esperar(2.5f);
      string med = MedirNpc(c, out var an); var lst = new List<string>(); yield return Pes(c, an, 1.5f, lst);
      Log($"1. PARADO '{c.name}' modo={c.Atual} vel={nav.Velocidade.magnitude:0.00} | {med} | {string.Join(" ", lst)}");
      var cc = c; if (an != null) { var a2 = an;
        yield return FotoDe("01_parado_corpo", () => { var f = cc.transform.forward; var r = cc.transform.right; var p = cc.transform.position; return (p + f * 2.4f + r * 1.0f + Vector3.up * 1.4f, p + Vector3.up * 1.1f); });
        yield return FotoDe("01_parado_mao_zoom", () => { var h = a2.GetBoneTransform(HumanBodyBones.RightHand).position; var f = cc.transform.forward; var r = cc.transform.right; return (h + r * 0.5f + f * 0.45f, h); }); }
      nav.Pausar(false);
    }
    // gola: um outro morador
    var gola = cands.FirstOrDefault(x => x != null && !escolhidos.Contains(x));
    if (gola != null) { gola.pedido = PipaVerse.GTA4.ChuvaNoNpc.Modo.Gola; trocar.Invoke(gola, new object[] { PipaVerse.GTA4.ChuvaNoNpc.Modo.Gola }); yield return Esperar(2.5f);
      string med = MedirNpc(gola, out var an); var lst = new List<string>(); yield return Pes(gola, an, 2f, lst);
      Log($"1. GOLA '{gola.name}' modo={gola.Atual} | {med} | {string.Join(" ", lst)}");
      var cc = gola; yield return FotoDe("01_gola_corpo", () => { var f = cc.transform.forward; var r = cc.transform.right; var p = cc.transform.position; return (p + f * 2.2f + r * 0.8f + Vector3.up * 1.5f, p + Vector3.up * 1.3f); }); }

    // ================= 2/3/4/5. tempestade: rua, abrigos, empinadores, trânsito, bichos
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade); Ir(rua); yield return Segurar(2f, Mathf.PI, 0.05f, 5f);
    int pops = 0; var vistos = new Dictionary<GameObject, bool>();
    var vel = new List<float>(); int parados = 0, amostras = 0, sobrepostos = 0; var pares = new List<string>();
    { var tc0 = PipaVerse.TrafegoCidade.Instancia; int s0 = 0; var l0 = new List<string>();
      if (tc0 != null) { var ms0 = tc0.Motoristas.Where(m => m != null && m.isActiveAndEnabled).ToList();
        for (int i = 0; i < ms0.Count; i++) for (int j = i + 1; j < ms0.Count; j++) if ((ms0[i].transform.position - ms0[j].transform.position).sqrMagnitude < 1.8f * 1.8f) { s0++; if (l0.Count < 6) l0.Add($"{ms0[i].name}×{ms0[j].name} {Vector3.Distance(ms0[i].transform.position, ms0[j].transform.position):0.00} m v={(float)(G(ms0[i], "v") ?? 0f):0.0}/{(float)(G(ms0[j], "v") ?? 0f):0.0}"); } }
      Log($"4. pares de carros a <1,8 m ANTES da tempestade (limpo, 1 amostra): {s0} | {string.Join(" ; ", l0)}"); }
    var tc = PipaVerse.TrafegoCidade.Instancia;
    for (float t = 0; t < 30f; t += 0.5f) {
      yield return Esperar(0.5f);
      foreach (var c in Object.FindObjectsByType<PipaVerse.GTA4.ChuvaNoNpc>(FindObjectsSortMode.None)) {
        if (escolhidos.Contains(c) || c == gola) continue;
        var g = c.transform.Find("GuardaChuva_npc"); bool ativo = g != null && g.gameObject.activeInHierarchy;
        if (vistos.TryGetValue(c.gameObject, out var antes) && !antes && ativo && !PipaVerse.GTA4.VistaCamera.Escondido(c.transform.position, 30f)) pops++;
        vistos[c.gameObject] = ativo; }
      if (tc != null) { var ms = tc.Motoristas.Where(m => m != null && m.isActiveAndEnabled).ToList();
        foreach (var m in ms) { float v = (float)(G(m, "v") ?? 0f); vel.Add(v); amostras++; if (v < 0.2f) parados++; }
        for (int i = 0; i < ms.Count; i++) for (int j = i + 1; j < ms.Count; j++) if ((ms[i].transform.position - ms[j].transform.position).sqrMagnitude < 1.8f * 1.8f) { sobrepostos++;
          if (pares.Count < 12) pares.Add($"{ms[i].name}({(float)(G(ms[i], "v") ?? 0f):0.0} m/s)×{ms[j].name}({(float)(G(ms[j], "v") ?? 0f):0.0} m/s) a {Vector3.Distance(ms[i].transform.position, ms[j].transform.position):0.00} m em {ms[i].transform.position} ângulo {Vector3.Angle(ms[i].transform.forward, ms[j].transform.forward):0}°"); } }
    }
    int ruaTemp = MoradoresNaRua(rua, 70f);
    Log($"2. TEMPESTADE 30 s: moradores na rua {ruaBase} → {ruaTemp} (FatorRua={PipaVerse.GTA4.ChuvaPopulacao.FatorRua:0.00}) | guarda-chuva surgindo à vista (pop)={pops}");
    var ab = PipaVerse.GTA4.AbrigosChuva.Instancia; var vagas = G(ab, "vagas") as IList; int ocupadas = 0, naParede = 0, naRua = 0; Vector3? umaVaga = null;
    if (vagas != null) foreach (var vg in vagas) { if (G(vg, "dono") == null) continue; ocupadas++; var p = (Vector3)G(vg, "pos");
      if (Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.5f, 0.2f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) naParede++;
      if (Physics.Raycast(p + Vector3.up, Vector3.down, out var h, 2f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { var r = h.collider.GetComponent<Renderer>(); if (r != null && r.sharedMaterials.Any(m => m != null && m.name.ToLower().Contains("asfalt"))) naRua++; }
      if (umaVaga == null) umaVaga = p; }
    Log($"2. ABRIGOS: ligados={PipaVerse.GTA4.AbrigosChuva.Ligadas} vagas={PipaVerse.GTA4.AbrigosChuva.Vagas} ocupadas={ocupadas} | dentro de parede={naParede} | no asfalto={naRua}");
    int[] est = new int[5]; if (praca != null) foreach (var e in praca) { int s = (int)G(e, "chuva"); if (s >= 0 && s < 5) est[s]++; }
    var digo = G(missao, "digo") as Component;
    Log($"3. EMPINADORES na tempestade (30 s): empinando={est[0]} recolhendo={est[1]} abrigo/parado={est[2]} sumidos={est[3]} voltando={est[4]} | Digo ativo={(digo != null && digo.gameObject.activeInHierarchy)} digoChuva={G(missao, "digoChuva")}");
    float vmed = vel.Count > 0 ? vel.Average() : 0;
    var spray = GameObject.Find("SprayRodas_Chuva")?.GetComponent<ParticleSystem>();
    int farois = 0; foreach (var l in Object.FindObjectsByType<PipaVerse.GTA4.LuzesVeiculo>(FindObjectsSortMode.None)) if (l.forcarFarol == true) farois++;
    Log($"4. TRÂNSITO tempestade: FatorVelocidade={PipaVerse.TrafegoCidade.FatorVelocidadeClima:0.00} FatorDistância={PipaVerse.TrafegoCidade.FatorDistanciaClima:0.00} | velocidade média {vmed:0.0} m/s | parados {parados}/{amostras} amostras | pares de carros a <1,8 m: {sobrepostos} | faróis forçados={farois} | spray partículas={(spray != null ? spray.particleCount : -1)}");
    foreach (var pr in pares) Log("   par: " + pr);
    Log($"5. BICHOS tempestade: sumidos={PipaVerse.GTA4.ChuvaAnimais.BichosSumidos} aves sumidas={PipaVerse.GTA4.ChuvaAnimais.AvesSumidas}");
    yield return Foto("02_tempestade_rua");
    if (umaVaga.HasValue) { var v = umaVaga.Value; yield return FotoDe("02_abrigo_ocupado", () => (v + new Vector3(0f, 1.8f, 4.5f), v + Vector3.up * 1f)); }
    // carro com spray
    if (tc != null) { var mc = tc.Motoristas.Where(m => m != null && m.isActiveAndEnabled && (float)(G(m, "v") ?? 0f) > 4f).OrderBy(m => (m.transform.position - jog.Posicao).sqrMagnitude).FirstOrDefault();
      if (mc != null) { var mm = mc; yield return FotoDe("04_carro_spray", () => { var p = mm.transform.position; return (p - mm.transform.forward * 6.5f + Vector3.up * 2.4f, p + mm.transform.forward * 2f); }, 0.6f); } }
    if (praca != null) foreach (var e in praca) { if ((int)G(e, "chuva") == 2 && (bool)G(e, "chuvaAbrigo")) { var go = (GameObject)G(e, "go"); yield return FotoDe("03_empinador_abrigado", () => (go.transform.position + go.transform.forward * 3f + Vector3.up * 1.6f, go.transform.position + Vector3.up * 1f)); break; } }

    // ================= 6. chão e poças à noite + poste de perto (espera11)
    PipaVerse.CicloDiaNoite.DefinirHora(22f); Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); Ir(rua); yield return Segurar(2f, Mathf.PI, -0.1f, 4f);
    Transform poca = null; { float md = 1e9f; var raiz = GameObject.Find("Pocas"); if (raiz) foreach (Transform t in raiz.transform) { if (!t.GetComponent<Renderer>().enabled) continue; float d = (t.position - jog.Posicao).sqrMagnitude; if (d < md) { md = d; poca = t; } } }
    if (poca != null) { Ir(poca.position + new Vector3(0f, 0f, 2.6f)); float y2 = YawPara(jog.Posicao, poca.position); yield return Segurar(2.5f, y2, -0.35f, 2.8f); yield return Foto("06_poca_noite_perto"); }
    Log($"6. noite chuva: umidade={PipaVerse.GTA4.ChuvaChao.Umidade:0.00} poças={PipaVerse.GTA4.ChuvaPocas.Ativas}");
    // desempenho noite: tempestade com tudo × limpo seco
    Ir(rua); Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade); yield return Segurar(2f, Mathf.PI, -0.05f, 5f); yield return Ms("noite tempestade (tudo)", 5f);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Umid(0f); yield return Segurar(2f, Mathf.PI, -0.05f, 5f); yield return Ms("noite limpo", 5f);

    // ================= volta a secar (dia): empinadores voltam, bichos voltam, chão seca
    PipaVerse.CicloDiaNoite.DefinirHora(12f); yield return Umid(0.35f); yield return Segurar(1.5f, Mathf.PI, -0.18f, 5f); yield return Foto("06_dia_secando");
    yield return Umid(0f); yield return Segurar(20f, Mathf.PI, 0.05f, 5f);
    est = new int[5]; int pipasNoAr1 = 0; if (praca != null) foreach (var e in praca) { int s = (int)G(e, "chuva"); if (s >= 0 && s < 5) est[s]++; var k = G(e, "kite") as PipaVerse.Pipa; if (k != null && k.Active) pipasNoAr1++; }
    Log($"3. EMPINADORES 25 s depois de secar: empinando={est[0]} recolhendo={est[1]} abrigo={est[2]} sumidos={est[3]} voltando={est[4]} | pipas no ar {pipasNoAr0} antes → {pipasNoAr1} | Digo ativo={(digo != null && digo.gameObject.activeInHierarchy)} digoChuva={G(missao, "digoChuva")}");
    Log($"5. BICHOS depois de secar: sumidos={PipaVerse.GTA4.ChuvaAnimais.BichosSumidos} aves sumidas={PipaVerse.GTA4.ChuvaAnimais.AvesSumidas} | 2. moradores na rua={MoradoresNaRua(rua, 70f)} (base {ruaBase})");
    yield return Ms("dia limpo", 5f);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade); yield return Umid(1f); yield return Segurar(3f, Mathf.PI, 0.05f, 5f); yield return Ms("dia tempestade (tudo)", 5f);

    // ================= 8. interiores e som
    var est2 = G(jogo, "estado"); var fi = est2.GetType().GetField("introConcluida"); bool intro0 = (bool)fi.GetValue(est2); fi.SetValue(est2, true);
    M(jogo, "EntrarInterior", "roupas"); yield return Esperar(3.5f);
    if (jogo.DentroDeLoja) { Log($"8. DENTRO da Reelo Wear (tempestade): gotas perto={((ParticleSystem)G(Object.FindFirstObjectByType<PipaVerse.GTA4.ChuvaGotas>(), "perto")).particleCount} longe={((ParticleSystem)G(Object.FindFirstObjectByType<PipaVerse.GTA4.ChuvaGotas>(), "longe")).particleCount} | sons: {Sons()}");
      yield return Foto("08_dentro_loja_tempestade"); M(jogo, "SairInterior"); yield return Esperar(3f); }
    else Log("8. não entrou na loja");
    fi.SetValue(est2, intro0);
    Ir(new Vector3(46.76f, 0.2f, 55.6f)); yield return Segurar(2.5f, Mathf.PI, 0.25f, 0.6f);
    Log($"8. debaixo do toldo com colisor (G124 .001): coberto={PipaVerse.GTA4.ChuvaClima.Coberto} metal={PipaVerse.GTA4.ChuvaClima.CobertoMetal} lona={PipaVerse.GTA4.ChuvaClima.CobertoLona} | sons: {Sons()}");
    yield return Foto("08_debaixo_toldo");

    // ================= 7. pipa — na Praça do Vento (aberta, sem fiação)
    Vector3 pracaV = G(jogo, "praca") is Vector3 pv ? pv : new Vector3(775f, 0.4f, 36f);
    Ir(pracaV + Vector3.up * 0.3f); yield return Segurar(1.5f, Mathf.PI, 0.1f, 5f);
    var pipa = (PipaVerse.Pipa)G(jogo, "pipa"); var estado = (PipaVerse.Demo.EstadoDemo)est2; var item = PipaVerse.Demo.Equip.PipaEquipada(estado.equip);
    string skin0 = item?.skin; var mat0 = item != null ? item.material : PipaVerse.MaterialPipa.Papel;
    System.Action<string, PipaVerse.MaterialPipa> equipar = (sk, mt) => { if (item == null) return; item.skin = sk; item.material = mt; M(jogo, "AplicarPipaEquipada"); };
    System.Func<IEnumerator> guardar = null;
    if (pipa.InWorld) { pipa.Guardar(); S(jogo, "empinando", false); }
    equipar(skin0, PipaVerse.MaterialPipa.Papel);
    bool ok = (bool)M(jogo, "PodeSoltarPipa"); yield return Esperar(0.3f); yield return Foto("07_papel_recusada_tempestade");
    Log($"7a. papel na tempestade: soltar permitido={ok} (esperado false + aviso)");
    // papel no ar e começa a chover (F4)
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Umid(0f); yield return Esperar(1f);
    yield return Lancar(pipa); float alt0 = pipa.AlturaAcimaDaMao();
    PipaVerse.GTA4.ChuvaClima.Forcar(PipaVerse.GTA4.ChuvaClima.Teste.Chuva);   // F4 (transição de 8 s)
    var alts = new StringBuilder(); for (int i = 0; i < 16; i++) { yield return Esperar(2.5f); alts.Append($"{pipa.AlturaAcimaDaMao():0.0}/{pipa.state} "); }
    Log($"7b. papel no ar e começou a chover (F4): altura {alt0:0.0} m → {alts}");
    yield return Foto("07_papel_caiu_na_chuva");
    // impermeável na chuva e na tempestade
    if (pipa.InWorld) { pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f); }
    var plast = PipaVerse.Demo.Catalogo.De("pipa_plastico_azul");
    equipar("pipa_plastico_azul", plast != null ? plast.material : PipaVerse.MaterialPipa.Plastico);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Esperar(1f);
    ok = (bool)M(jogo, "PodeSoltarPipa");
    yield return Lancar(pipa);
    var alts2 = new StringBuilder(); for (int i = 0; i < 6; i++) { yield return Esperar(2f); alts2.Append($"{pipa.AlturaAcimaDaMao():0.0}/{pipa.state} "); }
    Log($"7c. impermeável ({pipa.MaterialAtual}) na chuva: soltar permitido={ok} | altura: {alts2}");
    yield return Foto("07_impermeavel_voando_chuva");
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade);
    var alts3 = new StringBuilder(); var ctl = G(jogo, "controles");
    for (int i = 0; i < 10; i++) { PipaVerse.Jogo.SoltarTeste = i % 3 == 0 ? true : (bool?)null; yield return Esperar(2f); alts3.Append($"{pipa.AlturaAcimaDaMao():0.0}/{pipa.state} "); }
    PipaVerse.Jogo.SoltarTeste = null;
    Log($"7d. impermeável na tempestade (vento {Vento(hud)}): altura {alts3}");
    yield return Foto("07_impermeavel_tempestade");
    if (pipa.InWorld) { pipa.Guardar(); S(jogo, "empinando", false); }
    equipar(skin0, mat0);

    // ================= 10. erros do console
    Log($"10. CONSOLE: {erros.Count} erros/exceções durante o teste");
    foreach (var e in erros.Distinct().Take(25)) Log("   " + e);
    PipaVerse.GTA4.ChuvaChao.UmidadeForcada = -1f;
    PipaVerse.GTA4.ChuvaClima.VoltarAoSorteio(); PipaVerse.CicloDiaNoite.DefinirHora(hora0);
    if (hud) hud.EsconderInicio = false;
    Log("FIM " + System.DateTime.Now.ToString("HH:mm:ss"));
    Fim();
  }
  static IEnumerator Lancar(PipaVerse.Pipa pipa) {
    var j = jog;
    for (int tent = 0; tent < 3; tent++) {   // se a rajada derrubar, relança (como o jogador faria)
      if (pipa.state != PipaVerse.EstadoPipa.Voando) { pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f); pipa.Lancar(j.PosicaoMao()); S(jogo, "empinando", true); }
      for (int k = 0; k < 3 && pipa.state == PipaVerse.EstadoPipa.Voando; k++) { PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(0.4f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.2f); }
      yield return Esperar(1f);
      if (pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() > 5f) break; }
  }
  static string Vento(PipaVerse.UI.HudUI hud) { var t = G(hud, "windText") as UnityEngine.UI.Text; return t != null ? t.text : "?"; }
  static string Sons() { var sc = Object.FindFirstObjectByType<PipaVerse.Audio.SonsCidade>(); var sb = new StringBuilder();
    if (sc) foreach (var a in sc.GetComponentsInChildren<AudioSource>()) if (a.clip != null && (a.gameObject.name.Contains("Rain") || a.gameObject.name.Contains("Thunder"))) { var lp = a.GetComponent<AudioLowPassFilter>(); sb.Append($"[{a.gameObject.name} v={a.volume:0.00}{(lp ? $" corte={lp.cutoffFrequency:0}" : "")}] "); }
    return sb.ToString(); }
  static IEnumerator Ms(string nome, float s) {
    float soma = 0; int n = 0; float max = 0;
    for (float t = 0; t < s; t += Time.unscaledDeltaTime) { yield return null; soma += Time.unscaledDeltaTime; n++; max = Mathf.Max(max, Time.unscaledDeltaTime); }
    Log($"9. DESEMPENHO {nome}: {soma / n * 1000f:0.0} ms/quadro (média de {n}), pior {max * 1000f:0} ms | gotas {PipaVerse.GTA4.ChuvaGotas.Vivas} poças {PipaVerse.GTA4.ChuvaPocas.Ativas}"); }
}
