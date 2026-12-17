// 20/10/2026 (T2 — colisão com carro trava o avatar). Em Play: ARG = "ape" | "bike" | "skate" (+ "_lado" = bate na lateral).
// Põe o jogador na frente de um carro do trânsito andando (a pé, na BMX ou no skate), vai contra ele, registra o estado a cada
// 0,25 s (congelado/poseFixa/cc/CorpoAtivo/bike/skate) e, 10 s depois da batida, segura a direção 2 s e mede quanto andou.
// Saída: tools/agentes_20-10/T2_colisao_carro/<ARG>_<hora>.txt
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq; using System.Text;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T2_colisao_carro/";
  static int etapa; static double t0, tEt, tBate = -1, tLog; static StringBuilder sb; static PipaVerse.Jogador jog; static PipaVerse.Motorista carro;
  static Vector3 pAndar, dirAndar; static string modo; static bool lado; static float contatoAntes; static string arq; static float tgAndar; static bool fotoCaido, apoioFeito, impactoFeito, saltou; static float maxVQ, maxPen, maxVAnim; static Vector3 qImpacto; static bool temQ; static Transform veic;
  static object G(object o, string n) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); t = t.BaseType; } return null; }
  static void S(object o, string n, object v) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } t = t.BaseType; } }
  static void Mover(Vector3 p, float yaw) {
    var cc = jog.GetComponent<CharacterController>(); bool on = cc.enabled; cc.enabled = false; jog.transform.position = p; jog.facing = yaw; jog.transform.rotation = PipaVerse.Tri.Rot(yaw); cc.enabled = on;
  }
  static float Chao(Vector3 p) => Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore) && h.collider.attachedRigidbody == null ? h.point.y : p.y;
  static string Estado() {
    var cc = jog.GetComponent<CharacterController>(); var pd = jog.GetComponent<PipaVerse.Pedalar>(); var sk = jog.GetComponent<PipaVerse.Skate>();
    var c = jog.GetComponent<PipaVerse.GTA4.CorpoAtivo>();
    string corpo = c == null ? "sem" : $"{c.Estado}/pausado={G(c, "donoPausado")}/cAntes={G(c, "congeladoAntes")}/pfAntes={G(c, "poseFixaAntes") ?? "null"}/queda={c.TipoQuedaAtual}" + Caido(c);
    int n = 0; string sobre = "";
    if (cc != null) { var cen = jog.transform.TransformPoint(cc.center); float m = Mathf.Max(0, cc.height * 0.5f - cc.radius);
      var cols = Physics.OverlapCapsule(cen + Vector3.up * m, cen - Vector3.up * m, cc.radius * 0.95f, ~0, QueryTriggerInteraction.Ignore).Where(k => k != cc && !k.transform.IsChildOf(jog.transform)).ToArray();
      n = cols.Length; sobre = string.Join(",", cols.Take(3).Select(k => k.name)); }
    float dc = carro != null ? Vector3.Distance(carro.transform.position, jog.transform.position) : -1;
    return $"pos={jog.transform.position} congelado={jog.congelado} poseFixa={jog.poseFixa ?? "null"} cc={(cc ? cc.enabled.ToString() : "-")} grounded={jog.grounded} bike={(pd && pd.Ativo)} skate={(sk && sk.Ativo)} corpo={corpo} sobrepostos={n}[{sobre}] dCarro={dc:F1} vCarro={(carro ? carro.v : 0):F1}";
  }
  static string Caido(PipaVerse.GTA4.CorpoAtivo c) {
    if (c.Estado != PipaVerse.GTA4.EstadoCorpo.Caido) return "";
    var ps = G(c, "partes") as System.Array; var rb = ps != null && ps.Length > 0 ? G(ps.GetValue(0), "rb") as Rigidbody : null;
    return $" tParado={G(c, "tParado")} tDeitado={G(c, "tDeitado")}/{G(c, "tDeitadoAlvo")} tEstado={G(c, "tEstado")} vQ={(rb ? rb.linearVelocity.magnitude : -1):F2} wQ={(rb ? rb.angularVelocity.magnitude : -1):F2} rolando={G(c, "rolando")}";
  }
  static Rigidbody Quadril() { var c = jog.GetComponent<PipaVerse.GTA4.CorpoAtivo>(); var ps = c != null ? G(c, "partes") as System.Array : null; return ps != null && ps.Length > 0 ? G(ps.GetValue(0), "rb") as Rigidbody : null; }
  // quanto a bike/skate largado entra na caixa do carro (m; 0 = fora). AABB dos renderers nos eixos do carro.
  static float Penetracao() {
    if (veic == null || carro == null) return 0f; var bc = carro.GetComponent<BoxCollider>(); if (bc == null) return 0f;
    var rs = veic.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return 0f; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var t = bc.transform; var meia = Vector3.Scale(bc.size, t.lossyScale) * 0.5f; var cen = t.TransformPoint(bc.center);
    float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
    for (int i = 0; i < 8; i++) { var k = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
      var l = k - cen; float x = Vector3.Dot(l, t.right), z = Vector3.Dot(l, t.forward); minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minZ = Mathf.Min(minZ, z); maxZ = Mathf.Max(maxZ, z); }
    float px = Mathf.Min(maxX + meia.x, meia.x - minX), pz = Mathf.Min(maxZ + meia.z, meia.z - minZ);
    return px > 0 && pz > 0 ? Mathf.Min(px, pz) : 0f;
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (jog == null) return "sem jogador";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo != null) S(jogo, "vida", 100f);   // vida cheia: o teste mede a trava, não o "apagou"
    modo = ARG.Split('_')[0]; lado = ARG.Contains("_lado");
    sb = new StringBuilder(); arq = DIR + ARG + "_" + System.DateTime.Now.ToString("HHmmss") + ".txt";
    sb.AppendLine($"T2 {ARG} {System.DateTime.Now:HH:mm:ss}  inicio: {Estado()}");
    fotoCaido = false; apoioFeito = false; impactoFeito = false; saltou = false; maxVQ = 0; maxPen = 0; maxVAnim = 0; temQ = false; veic = null; System.IO.Directory.CreateDirectory(DIR + "fotos"); etapa = 0; t0 = tEt = EditorApplication.timeSinceStartup; tBate = -1; carro = null;
    contatoAntes = PipaVerse.GTA4.RegistroAtropelamento.PassoContato;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "teste " + ARG + " iniciado → " + arq;
  }
  static void Fim(string m) {
    PipaVerse.Jogo.DirTeste = null; PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Skate.FrenteTeste = null; PipaVerse.Jogo.CorrerTeste = false;
    EditorApplication.update -= Passo; sb.AppendLine(m); System.IO.File.WriteAllText(arq, sb.ToString());
  }
  static void Passo() {
    if (!Application.isPlaying) { Fim("saiu do Play"); return; }
    double ag = EditorApplication.timeSinceStartup, dt = ag - tEt;
    var pd = jog.GetComponent<PipaVerse.Pedalar>(); var sk = jog.GetComponent<PipaVerse.Skate>();
    if (etapa >= 2) { var rq = Quadril(); var c0 = jog.GetComponent<PipaVerse.GTA4.CorpoAtivo>();
      if (rq != null && !rq.isKinematic) { maxVQ = Mathf.Max(maxVQ, rq.linearVelocity.magnitude); if (!temQ) { temQ = true; qImpacto = rq.position; } }
      if (modo == "bike" && veic == null && pd != null && !pd.Ativo && etapa >= 3) veic = PipaVerse.Bicicleta.Todos.Where(x => x != null && !x.Montada).OrderBy(x => (x.transform.position - jog.transform.position).sqrMagnitude).Select(x => x.transform).FirstOrDefault();
      if (modo == "skate" && veic == null && sk != null && !sk.Ativo && etapa >= 3) veic = PipaVerse.Skateboard.Todos.Where(x => x != null && !x.Montado).OrderBy(x => (x.transform.position - jog.transform.position).sqrMagnitude).Select(x => x.transform).FirstOrDefault();
      maxPen = Mathf.Max(maxPen, Penetracao());
      if (c0 != null) { var ps = G(c0, "partes") as System.Array; if (ps != null && ps.Length > 0) { var p0 = ps.GetValue(0); var a = (Vector3)G(p0, "animPos"); var b = (Vector3)G(p0, "animPosAnt"); float dtA = (float)G(c0, "dtAnim");
        var dd = a - b; dd.y = 0; if (etapa == 2 && dt < 0.3) maxVAnim = 0; else maxVAnim = Mathf.Max(maxVAnim, dd.magnitude / Mathf.Max(dtA, 1e-3f)); } } }
    if (etapa == 0) {   // montar (bike/skate) onde está
      if (modo == "ape") { etapa = 1; tEt = ag; return; }
      var y = jog.facing; var p = jog.transform.position + PipaVerse.Tri.Rot(y) * Vector3.forward * 0.8f;
      if (modo == "bike") { var b = PipaVerse.Bicicleta.Todos.FirstOrDefault(x => x != null && !x.Montada); if (b == null) { Fim("sem bike"); return; } b.Estacionar(p, y); }
      else { var b = PipaVerse.Skateboard.Todos.FirstOrDefault(x => x != null && !x.Montado); if (b == null) { Fim("sem skate"); return; } b.Estacionar(p, y); }
      etapa = 10; tEt = ag; return;
    }
    if (etapa == 10) { if (dt < 0.3) return; bool ok = modo == "bike" ? pd.AlternarMontar(true) : sk.AlternarMontar(true); sb.AppendLine($"montar={ok}"); if (!ok) { Fim("não montou: " + Estado()); return; } etapa = 11; tEt = ag; return; }
    if (etapa == 11) { bool pronto = modo == "bike" ? pd.Ativo && !pd.Animando : sk.Ativo; if (!pronto && dt < 6) return; sb.AppendLine($"montado ({dt:F1}s): {Estado()}"); etapa = 1; tEt = ag; return; }
    if (etapa == 1) {   // escolhe o carro andando mais perto e põe o jogador na frente dele, de frente para ele
      var p0 = jog.transform.position;
      carro = Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None).Where(m => m.v > 6f && m.isActiveAndEnabled).OrderBy(m => (m.transform.position - p0).sqrMagnitude).FirstOrDefault();
      if (carro == null) { if (dt < 10) return; Fim("nenhum carro andando"); return; }
      var fw = carro.frenteV; fw.y = 0; fw.Normalize(); var dir = Vector3.Cross(Vector3.up, fw);
      Vector3 alvo; float yaw;
      if (!lado) { alvo = carro.transform.position + fw * (ARG.Contains("_perto") ? 4.5f : modo == "ape" ? 9f : modo == "skate" ? 6f : 11f); yaw = PipaVerse.Tri.YawDe(-fw); }
      else { alvo = carro.transform.position + fw * (carro.v * 0.9f) + dir * 4f; yaw = PipaVerse.Tri.YawDe(-dir); }
      alvo.y = Chao(alvo) + 0.05f;
      Mover(alvo, yaw); if (pd != null && pd.Ativo) S(pd, "yaw", yaw); if (sk != null && sk.Ativo) S(sk, "yaw", yaw);
      sb.AppendLine($"carro={carro.name} v={carro.v:F1} pos={carro.transform.position} jogador em {alvo} ({(lado ? "lado" : "frente")})");
      var frente = PipaVerse.Tri.Rot(yaw) * Vector3.forward;
      if (modo == "ape") { PipaVerse.Jogo.DirTeste = frente; PipaVerse.Jogo.CorrerTeste = true; }
      else if (modo == "bike") { PipaVerse.Pedalar.FrenteTeste = 1f; }
      else PipaVerse.Skate.FrenteTeste = 1f;
      etapa = 2; tEt = ag; tLog = 0; return;
    }
    if (ag - tLog >= 0.25) { tLog = ag; sb.AppendLine($"{ag - t0,6:F2}s e{etapa}: {Estado()}"); }
    if (etapa == 2) {   // indo contra o carro até a batida
      var c = jog.GetComponent<PipaVerse.GTA4.CorpoAtivo>();
      if (ARG.Contains("_forcar") && c != null) {
        // a mesma sequência do AtropelamentoTrafego (NMBrace com o carro a < 0,45 s, depois o impulso no contato), sem depender
        // do motorista frear/desviar: prova determinística do conserto
        if (ARG.Contains("_salto")) {   // simula o CharacterController empurrado 2 m num quadro (depenetração contra a caixa do carro) logo antes do impacto
          apoioFeito = true;
          if (!saltou && dt >= 0.4) { saltou = true; var dd = Vector3.Cross(Vector3.up, carro.frenteV).normalized * 2f; var cc2 = jog.GetComponent<CharacterController>(); cc2.enabled = false; jog.transform.position += dd; cc2.enabled = true; sb.AppendLine("SALTO de 2 m da raiz (como a depenetração do CharacterController)"); return; }
        }
        if (!apoioFeito && dt >= 0.2) { apoioFeito = true; sb.AppendLine($"Apoiar (NMBrace) → {c.Apoiar(carro.transform.position)}: {Estado()}"); }
        if (!impactoFeito && (ARG.Contains("_salto") ? saltou : dt >= 0.5)) { impactoFeito = true; var V = carro.frenteV.normalized * 9f;
          sb.AppendLine($"Atropelar 9 m/s → {PipaVerse.GTA4.GatilhosCorpo.Atropelar(jog.gameObject, carro.gameObject, jog.transform.position + Vector3.up * 0.5f, V)}: {Estado()}"); }
        if (!impactoFeito) return;
      }
      bool bateu = (PipaVerse.GTA4.RegistroAtropelamento.PassoContato != contatoAntes && PipaVerse.GTA4.RegistroAtropelamento.Pessoa == jog.gameObject) || (c != null && c.Estado != PipaVerse.GTA4.EstadoCorpo.Animado) || (modo != "ape" && !(pd.Ativo || sk.Ativo));
      if (bateu || dt > 5) { tBate = ag; sb.AppendLine($"BATIDA ({(bateu ? "detectada" : "sem detecção em 5 s")}) contato={PipaVerse.GTA4.RegistroAtropelamento.PassoContato:F2} v={PipaVerse.GTA4.RegistroAtropelamento.VelocidadeCarro:F1}");
        PipaVerse.Jogo.DirTeste = null; PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Skate.FrenteTeste = null; PipaVerse.Jogo.CorrerTeste = false; etapa = 3; tEt = ag; }
      return;
    }
    if (etapa == 3) {   // espera o corpo voltar (Animado e sem congelar) — até 25 s
      var c3 = jog.GetComponent<PipaVerse.GTA4.CorpoAtivo>();
      bool voltou = (c3 == null || c3.Estado == PipaVerse.GTA4.EstadoCorpo.Animado) && !jog.congelado && dt > 1.0;
      if (dt > 1.5 && !fotoCaido) { fotoCaido = true; ScreenCapture.CaptureScreenshot(DIR + "fotos/" + ARG + "_1_batida_" + System.DateTime.Now.ToString("HHmmss") + ".png"); }
      if (!voltou && dt < 25) return;
      { var rq2 = Quadril(); sb.AppendLine($"MEDIDA: velocidade máx. do quadril {maxVQ:F1} m/s · máx. velocidade 'animada' (pulo da raiz/quadro) {maxVAnim:F1} m/s (carro {(carro ? carro.v : 0):F1} m/s; teste forçado 9 m/s) · quadril andou {(rq2 && temQ ? Vector3.Distance(qImpacto, rq2.position) : -1):F2} m do impacto até parar · bike/skate dentro do carro: máx {maxPen:F2} m, agora {Penetracao():F2} m · teto de velocidade cortou {(jog.GetComponent<PipaVerse.GTA4.CorpoAtivo>()?.VelocidadeLimitada ?? -1)}× (acumulado)"); }
      sb.AppendLine(voltou ? $"VOLTOU ao controle {dt:F1} s depois da batida" : "NÃO VOLTOU em 25 s");
      PipaVerse.Pedalar.FrenteTeste = 1f; PipaVerse.Skate.FrenteTeste = 1f;   // se ainda estiver montado, tenta andar também
      var fw = carro != null ? Vector3.Cross(Vector3.up, carro.frenteV).normalized : jog.transform.forward;   // para a calçada (lado do carro)
      dirAndar = fw; pAndar = jog.transform.position; tgAndar = Time.time; PipaVerse.Jogo.DirTeste = dirAndar; sb.AppendLine($"ANDAR 2 s (W): {Estado()}"); etapa = 4; tEt = ag; return;
    }
    if (etapa == 4) {
      if (Time.time - tgAndar < 2f && dt < 15) return;   // 2 s DE JOGO (o editor roda abaixo do tempo real)
      var d = jog.transform.position - pAndar; d.y = 0;
      ScreenCapture.CaptureScreenshot(DIR + "fotos/" + ARG + "_2_andou_" + System.DateTime.Now.ToString("HHmmss") + ".png");
      Fim($"RESULTADO {ARG}: andou {d.magnitude:F2} m em {Time.time - tgAndar:F2} s de jogo ({dt:F1} s reais) depois da batida — {Estado()}");
    }
  }
}
