// 19/10/2026 — TESTE FINAL, conferência das correções (EM PLAY depois de rodas_entrar.cs): guarda-chuva em 3 moradores
// diferentes (vai até cada um), parado e gola; abrigos (nenhum no asfalto); pares de carros perto (visíveis ou não); pipa
// impermeável na tempestade num ponto aberto da Praça (sem nada no caminho do vento). Grava tools/chuva/teste_final3.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Rendering;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/chuva/teste_final4/";
  const string CHAVE = "chuva_teste_final_cb";
  static object G(object o, string n) { if (o == null) return null; var f = o.GetType().GetField(n, F); if (f != null) return f.GetValue(o); var p = o.GetType().GetProperty(n, F); return p != null ? p.GetValue(o) : null; }
  static void S(object o, string n, object v) { var f = o.GetType().GetField(n, F); if (f != null) f.SetValue(o, v); }
  static object M(object o, string n, params object[] a) { var m = o.GetType().GetMethod(n, F); return m != null ? m.Invoke(o, a) : null; }
  static object rig; static PipaVerse.Jogador jog; static PipaVerse.Jogo jogo; static StringBuilder rel; static List<string> erros = new List<string>();
  static Vector3 camPos; static Quaternion camRot; static bool camFixa;
  static void Log(string s) { rel.AppendLine(s); System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString()); }
  static void AoLog(string msg, string pilha, LogType t) { if ((t == LogType.Error || t == LogType.Exception) && !msg.Contains("_Tattoos") && erros.Count < 60) erros.Add($"{t}: {msg} | {pilha?.Split('\n').FirstOrDefault()}"); }
  static void Cb(ScriptableRenderContext c, Camera cam) { if (camFixa && cam == Camera.main) cam.transform.SetPositionAndRotation(camPos, camRot); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(D); foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    Application.logMessageReceived -= AoLog; Application.logMessageReceived += AoLog;
    var ant = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>; if (ant != null) RenderPipelineManager.beginCameraRendering -= ant;
    System.Action<ScriptableRenderContext, Camera> cb = Cb; RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    jogo.StartCoroutine(Rot()); return "conferência começou (~5 min)";
  }
  static void Fim() { camFixa = false; Application.logMessageReceived -= AoLog; var v = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>; if (v != null) RenderPipelineManager.beginCameraRendering -= v; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
  static void Cam(float yaw, float pitch, float dist) { var t = rig.GetType(); t.GetField("yaw").SetValue(rig, yaw); t.GetField("pitch").SetValue(rig, pitch); t.GetField("distancia").SetValue(rig, dist); }
  static IEnumerator Segurar(float s, float yaw, float pitch, float dist) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) { Cam(yaw, pitch, dist); yield return null; } }
  static IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
  static IEnumerator Foto(string nome) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
  static IEnumerator FotoDe(string nome, System.Func<(Vector3 p, Vector3 alvo)> onde, float espera = 0.25f) {
    camFixa = true; for (float t = 0; t < espera; t += Time.unscaledDeltaTime) { var o = onde(); camPos = o.p; camRot = Quaternion.LookRotation(o.alvo - o.p); yield return null; }
    var o2 = onde(); camPos = o2.p; camRot = Quaternion.LookRotation(o2.alvo - o2.p); yield return Foto(nome); camFixa = false; }
  static void Ja(PipaVerse.GTA4.ChuvaClima.Teste t) { PipaVerse.GTA4.ChuvaClima.Forcar(t); var c = PipaVerse.GTA4.ChuvaClima.Instancia; S(c, "nublado", G(c, "alvoTesteN")); S(c, "chuva", G(c, "alvoTesteC")); }
  static void Ir(Vector3 p) { float y = p.y; foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + 1.6f, p.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore)) if (!h.collider.isTrigger) { y = Mathf.Max(h.point.y, y); } jog.Teleportar(new Vector3(p.x, y + 0.05f, p.z)); }
  static float Chao(Vector3 p) { return Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN; }
  static bool NaRua(PipaVerse.AgendaNpc a) => a != null && a.isActiveAndEnabled && a.GetComponent<PipaVerse.GTA4.ControleMorador.Recolhido>() == null && !a.Escondido;

  static string MedirNpc(PipaVerse.GTA4.ChuvaNoNpc c, out Animator an) {
    an = null; var av = c.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null) return "sem avatar";
    an = av.AnimatorVisivel; if (an == null) return "sem animator";
    var cab = an.GetBoneTransform(HumanBodyBones.Head); var mao = an.GetBoneTransform(HumanBodyBones.RightHand); var ombro = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
    float pes = Mathf.Min(an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, an.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
    float alt = cab.position.y - pes;
    var g = c.transform.Find("GuardaChuva_npc"); string sg = "guarda-chuva NÃO aparece";
    if (g != null && g.gameObject.activeInHierarchy) {
      var rs = g.GetComponentsInChildren<Renderer>();
      Renderer cup = rs.OrderByDescending(r => r.bounds.size.x * r.bounds.size.z).First();
      float topoCabeca = cab.position.y + 0.12f;
      float folga = cup.bounds.min.y - topoCabeca;
      float desvio = Vector2.Distance(new Vector2(cab.position.x, cab.position.z), new Vector2(cup.bounds.center.x, cup.bounds.center.z));
      var med = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal); var palma = Vector3.Lerp(mao.position, med.position, 0.6f);
      var v = palma - g.position; var perp = v - g.up * Vector3.Dot(v, g.up);
      sg = $"haste {Vector3.Angle(g.up, Vector3.up):0}° da vertical | cúpula (borda baixa) {folga * 100f:0} cm acima do topo da cabeça | centro da cúpula a {desvio * 100f:0} cm da cabeça | palma→eixo do cabo {perp.magnitude * 100f:0.0} cm";
    }
    var fonte = typeof(PipaVerse.PoseCalculadaGenies).GetField("jogador", F);
    var pose = c.GetComponentInChildren<PipaVerse.PoseCalculadaGenies>();
    string diag = $" [peso={(float)G(c, "peso"):0.00} corpoVisivel={M(c, "CorpoVisivel")} fonteMinha={G(c, "FonteMinha")} objeto={(g != null)}]";
    return diag + $"altura {alt:0.00} m | mão {mao.position.y - pes:0.00} m (ombro {ombro.position.y - pes:0.00}) | pose ativa={c.PoseAtiva} fonte={(pose != null && fonte != null ? fonte.GetValue(pose)?.GetType().Name : "?")} | {sg}";
  }
  static IEnumerator Pes(PipaVerse.GTA4.ChuvaNoNpc c, Animator an, float s, List<string> saida) {
    if (an == null) yield break;
    var pe = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot) };
    var toe = new[] { an.GetBoneTransform(HumanBodyBones.LeftToes) ?? pe[0], an.GetBoneTransform(HumanBodyBones.RightToes) ?? pe[1] };
    int antI = -1; Vector3 antP = default; var alt = new List<float>(); var des = new List<float>(); float maxBaixo = -9f, minBaixo = 9f;
    for (float t = 0; t < s; t += Time.deltaTime) {
      yield return new WaitForEndOfFrame();
      float ch = c.transform.position.y;                          // chão = agente no NavMesh
      int i = (Mathf.Min(pe[0].position.y, toe[0].position.y) <= Mathf.Min(pe[1].position.y, toe[1].position.y)) ? 0 : 1;
      float h = Mathf.Min(pe[i].position.y, toe[i].position.y) - ch;
      maxBaixo = Mathf.Max(maxBaixo, h); minBaixo = Mathf.Min(minBaixo, h); alt.Add(h);
      if (antI == i) { var dv = pe[i].position - antP; dv.y = 0; des.Add(dv.magnitude / Mathf.Max(1e-3f, Time.deltaTime)); }
      antI = i; antP = pe[i].position; }
    alt.Sort(); des.Sort();
    string q(List<float> l, float p) => l.Count == 0 ? "-" : l[Mathf.Clamp((int)(l.Count * p), 0, l.Count - 1)].ToString("0.000");
    saida.Add($"pé mais baixo × chão do agente: mediana {q(alt, 0.5f)} m (mín {minBaixo:0.000}, máx {maxBaixo:0.000}) | deslize do pé de apoio mediana {q(des, 0.5f)} m/s (p80 {q(des, 0.8f)}) | amostras {des.Count}");
  }
  static IEnumerator Zoom(PipaVerse.GTA4.ChuvaNoNpc c, string nome) {
    var av = c.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var an = av != null ? av.AnimatorVisivel : null; if (an == null) yield break; var cc = c;
    yield return FotoDe(nome + "_corpo", () => { var f = cc.transform.forward; var r = cc.transform.right; var p = cc.transform.position; return (p + f * 2.8f + r * 1.0f + Vector3.up * 1.7f, p + Vector3.up * 1.3f); });
    yield return FotoDe(nome + "_mao", () => { var h = an.GetBoneTransform(HumanBodyBones.RightHand).position; var f = cc.transform.forward; var r = cc.transform.right; return (h + r * 0.5f + f * 0.5f + Vector3.up * 0.05f, h); });
    yield return FotoDe(nome + "_cabeca_cupula", () => { var h = an.GetBoneTransform(HumanBodyBones.Head).position; var f = cc.transform.forward; var r = cc.transform.right; return (h + f * 1.3f + r * 0.5f - Vector3.up * 0.1f, h + Vector3.up * 0.3f); });
    yield return FotoDe(nome + "_pes", () => { var p = cc.transform.position; var r = cc.transform.right; return (p + r * 1.5f + Vector3.up * 0.2f, p + Vector3.up * 0.12f); });
  }

  static IEnumerator Rot() {
    rel = new StringBuilder(); rig = G(jogo, "rig"); jog = (PipaVerse.Jogador)G(jogo, "jogador");
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    float hora0 = PipaVerse.CicloDiaNoite.Hora;
    PipaVerse.CicloDiaNoite.DefinirHora(12f); Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Esperar(2f);
    // ---------- 1. três moradores de alturas diferentes, um de cada vez
    var todos = PipaVerse.GTA4.ControleMorador.Todos().Where(a => NaRua(a) && a.GetComponent<PipaVerse.GrupoNpc>() == null && a.GetComponent<PipaVerse.NavegacaoNpc>() != null).ToList();
    var comAlt = new List<(float h, PipaVerse.AgendaNpc a)>();
    foreach (var a in todos) { var av = a.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var an = av != null ? av.AnimatorVisivel : null; if (an == null || !an.isHuman) continue;
      comAlt.Add((an.GetBoneTransform(HumanBodyBones.Head).position.y - an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, a)); }
    comAlt.Sort((x, y) => x.h.CompareTo(y.h));
    var alvo = new List<PipaVerse.AgendaNpc>(); if (comAlt.Count > 0) alvo.Add(comAlt[0].a); if (comAlt.Count > 2) alvo.Add(comAlt[comAlt.Count / 2].a); if (comAlt.Count > 1) alvo.Add(comAlt[comAlt.Count - 1].a);
    Log($"1. moradores na rua no mapa todo: {todos.Count} (com corpo medido {comAlt.Count}); alturas escolhidas: {string.Join(", ", alvo.Select(a => comAlt.First(x => x.a == a).h.ToString("0.00")))}");
    var trocar = typeof(PipaVerse.GTA4.ChuvaNoNpc).GetMethod("Trocar", F);
    int idx = 0;
    foreach (var a in alvo) {
      idx++; if (a == null) continue;
      Ir(a.transform.position + a.transform.right * 6f); yield return Esperar(2.5f);
      var c = a.GetComponent<PipaVerse.GTA4.ChuvaNoNpc>(); if (c == null) c = a.gameObject.AddComponent<PipaVerse.GTA4.ChuvaNoNpc>();
      c.enabled = true; c.pedido = PipaVerse.GTA4.ChuvaNoNpc.Modo.GuardaChuva; trocar.Invoke(c, new object[] { PipaVerse.GTA4.ChuvaNoNpc.Modo.GuardaChuva });
      yield return Esperar(2.5f);
      string med = MedirNpc(c, out var an); var l = new List<string>(); yield return Pes(c, an, 2.5f, l);
      Log($"1. NPC{idx} '{a.name}' andando {(a.GetComponent<PipaVerse.NavegacaoNpc>().Velocidade.magnitude):0.00} m/s modo={c.Atual} | {med} | {string.Join(" ", l)}");
      yield return Zoom(c, $"01_npc{idx}");
      if (idx == 1) {
        var nav = a.GetComponent<PipaVerse.NavegacaoNpc>(); nav.Pausar(true); yield return Esperar(2.5f);
        med = MedirNpc(c, out an); l.Clear(); yield return Pes(c, an, 1.5f, l);
        Log($"1. PARADO NPC1 | {med} | {string.Join(" ", l)}"); yield return Zoom(c, "01_parado"); nav.Pausar(false);
        c.pedido = PipaVerse.GTA4.ChuvaNoNpc.Modo.Gola; trocar.Invoke(c, new object[] { PipaVerse.GTA4.ChuvaNoNpc.Modo.Gola }); yield return Esperar(2.5f);
        med = MedirNpc(c, out an); Log($"1. GOLA NPC1 | {med}"); yield return Zoom(c, "01_gola");
        c.pedido = PipaVerse.GTA4.ChuvaNoNpc.Modo.GuardaChuva;
      }
    }
    // ---------- 2. abrigos: nenhuma vaga no asfalto
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade); yield return Esperar(3f);
    var ab = PipaVerse.GTA4.AbrigosChuva.Instancia; var vagas = G(ab, "vagas") as IList; int asf = 0, total = 0, parede = 0;
    if (vagas != null) foreach (var vg in vagas) { total++; var p = (Vector3)G(vg, "pos");
      if (Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.5f, 0.2f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) parede++;
      if (Physics.Raycast(p + Vector3.up, Vector3.down, out var h, 2f, ~0, QueryTriggerInteraction.Ignore)) { var r = h.collider.GetComponent<Renderer>(); if (r != null && r.sharedMaterials.Any(m => m != null && m.name.ToLower().Contains("asfalt"))) asf++; } }
    Log($"2. abrigos: vagas={total} no asfalto={asf} dentro de parede={parede}");
    // ---------- 4. pares de carros perto (visíveis?)
    var tc = PipaVerse.TrafegoCidade.Instancia; int pv = 0, pi = 0; var lp = new List<string>();
    for (int k = 0; k < 20; k++) { yield return Esperar(0.5f);
      var ms = tc.Motoristas.Where(m => m != null && m.isActiveAndEnabled).ToList();
      for (int i = 0; i < ms.Count; i++) for (int j = i + 1; j < ms.Count; j++) if ((ms[i].transform.position - ms[j].transform.position).sqrMagnitude < 1.8f * 1.8f) {
        bool vis = (bool)M(ms[i], "Visivel") || (bool)M(ms[j], "Visivel"); if (vis) pv++; else pi++;
        if (vis && lp.Count < 8) lp.Add($"{ms[i].name}×{ms[j].name} {Vector3.Distance(ms[i].transform.position, ms[j].transform.position):0.00} m em {ms[i].transform.position}"); } }
    Log($"4. pares de carros a <1,8 m em 10 s de tempestade: À VISTA={pv} fora da vista={pi} | {string.Join(" ; ", lp)}");
    if (lp.Count > 0) { var ms = tc.Motoristas.Where(m => m != null && m.isActiveAndEnabled).ToList(); }
    // ---------- 7d. pipa impermeável na tempestade, num ponto aberto da Praça
    Vector3 praca = new Vector3(775f, 0.4f, 36f);   // Praça do Vento (Missao.PRACA_VENTO)
    var vento = G(jogo, "vento") as PipaVerse.Vento; float dir = vento != null ? vento.direcao * Mathf.Deg2Rad : 0f;
    var aJusante = vento != null ? vento.Amostra(praca + Vector3.up * 10f) : Vector3.forward; aJusante.y = 0f; aJusante.Normalize();
    Vector3 melhor = praca; float melhorLivre = -1f;
    for (int gx = -4; gx <= 4; gx++) for (int gz = -4; gz <= 4; gz++) {
      var p = praca + new Vector3(gx * 10f, 0f, gz * 10f); float livre = 0f; bool chao = Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hc, 40f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && hc.normal.y > 0.9f;
      if (!chao) continue; p = hc.point;
      for (float alt2 = 4f; alt2 <= 28f; alt2 += 6f) { if (Physics.Raycast(p + Vector3.up * alt2, aJusante, out var hh, 60f, ~0, QueryTriggerInteraction.Ignore)) livre += hh.distance; else livre += 60f; }
      if (livre > melhorLivre) { melhorLivre = livre; melhor = p; } }
    Log($"7. ponto aberto na Praça: {melhor} (livre a jusante {melhorLivre / 5f:0} m em média) vento para {aJusante}");
    Ir(melhor); yield return Segurar(1.5f, Mathf.Atan2(aJusante.x, -aJusante.z), 0.2f, 5f);
    var pipa = (PipaVerse.Pipa)G(jogo, "pipa"); var estado = (PipaVerse.Demo.EstadoDemo)G(jogo, "estado"); var item = PipaVerse.Demo.Equip.PipaEquipada(estado.equip);
    string skin0 = item?.skin; var mat0 = item != null ? item.material : PipaVerse.MaterialPipa.Papel;
    if (pipa.InWorld) { pipa.Guardar(); S(jogo, "empinando", false); }
    var plast = PipaVerse.Demo.Catalogo.De("pipa_plastico_azul");
    if (item != null) { item.skin = "pipa_plastico_azul"; item.material = plast != null ? plast.material : PipaVerse.MaterialPipa.Plastico; M(jogo, "AplicarPipaEquipada"); }
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Esperar(1f);
    yield return Lancar(pipa);
    var s1 = new StringBuilder(); for (int i = 0; i < 4; i++) { yield return Segurar(2f, Mathf.Atan2(aJusante.x, -aJusante.z), 0.25f, 5f); s1.Append($"{pipa.AlturaAcimaDaMao():0.0}/{pipa.state} "); }
    Log($"7c. impermeável na chuva: {s1}");
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade);
    var s2 = new StringBuilder(); int caiu = 0;
    for (int i = 0; i < 12; i++) { yield return Segurar(2f, Mathf.Atan2(aJusante.x, -aJusante.z), 0.25f, 5f); s2.Append($"{pipa.AlturaAcimaDaMao():0.0}/{pipa.state} "); if (pipa.state != PipaVerse.EstadoPipa.Voando) caiu++; }
    Log($"7d. impermeável na tempestade (vento {G(G(hud, "windText"), "text")}): {s2} | quadros fora de 'Voando': {caiu}/12");
    yield return Foto("07_impermeavel_tempestade_aberto");
    if (pipa.InWorld) { pipa.Guardar(); S(jogo, "empinando", false); }
    if (item != null) { item.skin = skin0; item.material = mat0; M(jogo, "AplicarPipaEquipada"); }
    Log($"10. CONSOLE (sem o _Tattoos do Genies, que já existia): {erros.Count}"); foreach (var e in erros.Distinct().Take(20)) Log("   " + e);
    PipaVerse.GTA4.ChuvaClima.VoltarAoSorteio(); PipaVerse.CicloDiaNoite.DefinirHora(hora0); if (hud) hud.EsconderInicio = false;
    Log("FIM " + System.DateTime.Now.ToString("HH:mm:ss")); Fim();
  }
  static IEnumerator Lancar(PipaVerse.Pipa pipa) {
    for (int tent = 0; tent < 3; tent++) {
      if (pipa.state != PipaVerse.EstadoPipa.Voando) { pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f); pipa.Lancar(jog.PosicaoMao()); S(jogo, "empinando", true); }
      for (int k = 0; k < 3 && pipa.state == PipaVerse.EstadoPipa.Voando; k++) { PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(0.4f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.2f); }
      yield return Esperar(1f);
      if (pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() > 5f) break; }
  }
}
