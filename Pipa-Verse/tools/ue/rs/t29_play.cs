// 29/10/2026 — T05/T06/T12 (refazer): prova NO PLAY. ARG (separador ';'):
//  estado                      — tempo, jogador, câmera interior, crianças da amarelinha
//  tp x;y;z;dx;dz              — jogador em (x,y,z) virado para (dx,dz)
//  vista yawGraus;pitch;dist   — câmera do jogo (CameraRig): yaw em graus (180 = olha +Z), pitch (rad, <0 olha p/ baixo), distância
//  foto caminho.png            — print da tela do jogo (ScreenCapture, câmera do jogo)
//  medir_amarelinha            — malha ASSADA (pose do Play) dos pés das 2 crianças × retângulo do desenho; material; chão
//  correr_alvo nome;seg        — o jogador CORRE de verdade (Jogo.DirTeste + CorrerTeste) em cima do morador "nome", passa por ele
//  correr_pedestres n          — n esbarrões de verdade: escolhe n moradores que andam perto e corre em cima de cada um
//  antigo_crianca              — REPRODUZ o esbarrão ANTIGO (antes de 21/10) na criança 1: Empurrar + 60 % no peito / 40 % no quadril de 70×5,2×0,6
//  soco_alvo nome              — luta de verdade: jogador a 0,9 m de frente e um soco (Jogo.SocoTeste)
//  resultado                   — o que a última sequência mediu (também vai para APROVACAO_29-10/t29_log.txt)
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq; using System.Collections.Generic; using UnityEngine.AI;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/t29_log.txt";
  static readonly System.Globalization.CultureInfo IC = System.Globalization.CultureInfo.InvariantCulture;
  static object G(object o, string n) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); t = t.BaseType; } return null; }
  static void S(object o, string n, object v) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } t = t.BaseType; } }
  static float P(string s) => float.Parse(s.Trim(), IC);
  static void Log(string s) { System.IO.File.AppendAllText(LOG, $"[{System.DateTime.Now:HH:mm:ss} t={Time.time:F1}] {s}\n"); }
  static PipaVerse.Jogo J => Object.FindFirstObjectByType<PipaVerse.Jogo>();
  static PipaVerse.Jogador Jog => (PipaVerse.Jogador)G(J, "jogador");
  static Transform Achar(string nome) => Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Select(m => m.transform).FirstOrDefault(t => t.name == nome);
  static string Corpo(Transform t) { var c = t.GetComponent<PipaVerse.GTA4.CorpoAtivo>(); return c == null ? "sem corpo físico" : c.Estado.ToString(); }
  static string Tarefa(Transform t) { var c = t.GetComponent<PipaVerse.GTA4.CerebroNpc>(); return c == null ? "sem cérebro" : c.Atual == null ? "nenhuma" : c.Atual.GetType().Name; }
  static void Virar(Vector3 frente) { var j = J; Jog.Virar(PipaVerse.Tri.YawDe(frente)); var rig = G(j, "rig"); S(rig, "yaw", Mathf.Atan2(frente.x, -frente.z)); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = ARG.Split(new[]{' '}, 2); string cmd = a[0], resto = a.Length > 1 ? a[1] : "";
    var ps = resto.Split(';');
    var jog = Jog;
    switch (cmd) {
      case "tp": { var p = new Vector3(P(ps[0]), P(ps[1]), P(ps[2])); jog.Teleportar(p); var d = new Vector3(P(ps[3]), 0, P(ps[4])); if (d.sqrMagnitude > 0) Virar(d.normalized); return $"jogador em {jog.Posicao.ToString("F2")}"; }
      case "vista": { var rig = G(J, "rig"); S(rig, "yaw", P(ps[0]) * Mathf.Deg2Rad); S(rig, "pitch", P(ps[1])); S(rig, "distancia", P(ps[2])); return $"câmera yaw={P(ps[0])} pitch={P(ps[1])} dist={P(ps[2])}"; }
      case "foto": ScreenCapture.CaptureScreenshot(resto.Trim()); return "print " + resto;
      case "estado": return Estado();
      case "medir_amarelinha": { var s = MedirAmarelinha(); Log(s); return s; }
      case "correr_alvo": { var t = Achar(ps[0]); if (t == null) return "não achei " + ps[0]; fila.Clear(); fila.Add(t); IniciarSeq(ps.Length > 1 ? P(ps[1]) : 6f); return "correndo em cima de " + t.name; }
      case "correr_pedestres": {
        int n = int.Parse(ps[0]); var pj = jog.Posicao;
        var cand = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)
          .Where(m => !m.Parado && m.GetComponent<CharacterController>() != null && m.gameObject.activeInHierarchy && Mathf.Abs(m.transform.position.y - pj.y) < 2f)
          .OrderBy(m => Vector3.Distance(m.transform.position, pj)).Take(n).Select(m => m.transform).ToList();
        fila = cand; IniciarSeq(6f); return $"{cand.Count} pedestres na fila: " + string.Join(", ", cand.Select(c => $"{c.name}@{Vector3.Distance(c.position, pj):F0}m")); }
      case "antigo_crianca": return Antigo(ps.Length >= 2 && ps[0].Length > 0 ? new Vector3(P(ps[0]), 0, P(ps[1])) : (Vector3?)null);
      case "soco_alvo": { var t = Achar(ps[0]); if (t == null) return "não achei"; var fr = t.forward; fr.y = 0; fr.Normalize();
        jog.Teleportar(t.position + fr * 0.9f); Virar(-fr); alvoSoco = t; p0Soco = t.position; tSoco = EditorApplication.timeSinceStartup + 0.4; caiuSoco = false;
        EditorApplication.update -= PassoSoco; EditorApplication.update += PassoSoco; return "soco em " + t.name; }
      case "nocaute": { var t = Achar(ps[0]); if (t == null) return "não achei"; vFotoPref = ps.Length > 1 ? ps[1].Trim() : ""; Palco(t, ps, 2); IniciarVigia(t, "NOCAUTE (ReceberImpacto 150 N·s MELEE_KNOCK_DOWN na cabeça + Derrubar, os métodos que a luta chama)", 0, 0f); return "nocaute em " + t.name; }
      case "atropelar": { var t = Achar(ps[0]); if (t == null) return "não achei"; vFotoPref = ps.Length > 2 ? ps[2].Trim() : ""; Palco(t, ps, 3); IniciarVigia(t, $"ATROPELAMENTO (CorpoAtivo.Atropelar, o método que o trânsito chama, a {P(ps[1]) * 3.6f:F0} km/h)", 1, P(ps[1])); return "atropelamento em " + t.name; }
      case "carro": { var t = Achar(ps[0]); if (t == null) return "não achei"; vFotoPref = ps.Length > 2 ? ps[2].Trim() : ""; vSemFreio = ps.Length > 5 && ps[5].Trim() == "1"; Palco(t, ps, 3);
        IniciarVigia(t, $"ATROPELAMENTO COM CARRO DE VERDADE (caixa 1,8×1,44×4,3 m cinemática, a {P(ps[1]) * 3.6f:F0} km/h, freia a 7,5 m/s² depois do choque como o trânsito){(vSemFreio ? " — SEM o freio passivo novo (= código de antes)" : " — com o freio passivo novo")}", 2, P(ps[1])); return "carro em " + t.name; }
      case "resultado": return ultimo;
    }
    return "ARG?";
  }

  static string Estado() {
    var j = J; var jog = Jog; string s = $"t={Time.time:F1} jogador={jog.Posicao.ToString("F2")} ";
    foreach (var n in new[] { "Criança na amarelinha 1", "Criança na amarelinha 2" }) { var t = Achar(n); if (t != null) s += $"| {n}: {t.position.ToString("F2")} {Corpo(t)} "; }
    var am = GameObject.Find("amarelinha"); if (am != null) s += $"| desenho: {am.transform.position.ToString("F3")} rotY={am.transform.eulerAngles.y:F1}";
    return s;
  }

  // ---------------------------------------------------------------- T05: pés (malha na pose do Play) × desenho
  static string Pes(Transform k, Transform piv, string nome) {
    var pts = new List<Vector3>(); float sola = float.PositiveInfinity; string clipe = "";
    var pers = k.GetComponent<PipaVerse.Personagem>(); if (pers != null) clipe = (G(pers, "Animacao") as string) ?? "";
    foreach (var r in k.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!r.enabled || !r.gameObject.activeInHierarchy || r.sharedMesh == null) continue;
      var bm = new Mesh(); r.BakeMesh(bm, true); var vs = bm.vertices; var M = r.transform.localToWorldMatrix;
      foreach (var v in vs) { var w = M.MultiplyPoint3x4(v); pts.Add(w); sola = Mathf.Min(sola, w.y); }
      Object.Destroy(bm);
    }
    int n = 0, dentro = 0; float minD = 99f; Vector3 maisPerto = Vector3.zero;
    foreach (var w in pts) { if (w.y > sola + 0.25f) continue; n++;
      var l = piv.InverseTransformPoint(w); float dx = Mathf.Max(0f, Mathf.Abs(l.x) - 0.5f), dz = Mathf.Max(0f, Mathf.Abs(l.z) - 1.5f);
      if (dx == 0f && dz == 0f) dentro++; float d = Mathf.Sqrt(dx * dx + dz * dz); if (d < minD) { minD = d; maisPerto = l; } }
    return $"{nome} (animação no Play: '{clipe}'): vértices dos pés={n} DENTRO do desenho={dentro} · menor distância pé→borda={minD:F3} m (no desenho: x={maisPerto.x:F2} z={maisPerto.z:F2}; casa 1 em z=-1,5, CÉU em z=+1,5) · sola y={sola:F3}\n";
  }
  static string MedirAmarelinha() {
    var am = GameObject.Find("amarelinha"); if (am == null) return "sem desenho 'amarelinha' na cena";
    var piv = am.transform; string s = $"desenho: centro={piv.position.ToString("F3")} rotY={piv.eulerAngles.y:F1}\n";
    var mr = am.GetComponentInChildren<MeshRenderer>(); if (mr != null) s += $"material: shader={mr.sharedMaterial.shader.name} alphaClip={mr.sharedMaterial.GetFloat("_AlphaClip")} recebeSombra={mr.receiveShadows} renderQueue={mr.sharedMaterial.renderQueue}\n";
    foreach (var n in new[] { "Criança na amarelinha 1", "Criança na amarelinha 2" }) { var t = Achar(n); if (t != null) s += Pes(t, piv, n); }
    float maxDif = 0f; string tx = ""; int mask = PipaVerse.Tri.MascaraCenario;
    for (int i = -1; i <= 1; i++) for (int k = -2; k <= 2; k++) { var p = piv.TransformPoint(new Vector3(i * 0.48f, 0f, k * 0.73f));
      if (Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var h, 1.2f, mask, QueryTriggerInteraction.Ignore)) { float d = piv.position.y - h.point.y; maxDif = Mathf.Max(maxDif, Mathf.Abs(d)); tx += $"{d * 100f:F1} "; } else tx += "SEMCHAO "; }
    s += $"desenho − chão (cm) em 15 pontos: {tx}| maior |dif| {maxDif * 100f:F1} cm\n";
    return s;
  }

  // ---------------------------------------------------------------- T06: esbarrões de verdade
  static List<Transform> fila = new List<Transform>(); static int idx; static double tFim, tPassou; static int fase; static Transform alvo;
  static Vector3 alvoP0, dirCorrida; static float minDist, maxDesloc, vContato, yMin0; static string estadosVistos, tarefasVistas, ultimo = ""; static bool passou;
  static Dictionary<int, string> estadoGlobal = new Dictionary<int, string>(); static List<string> quedasGlobais = new List<string>();
  static float segAlvo, vChegada;
  static void IniciarSeq(float seg) {
    idx = 0; segAlvo = seg; ultimo = ""; quedasGlobais.Clear(); estadoGlobal.Clear();
    foreach (var c in Object.FindObjectsByType<PipaVerse.GTA4.CorpoAtivo>(FindObjectsSortMode.None)) estadoGlobal[c.GetInstanceID()] = c.Estado.ToString();
    Log($"=== sequência de {fila.Count} esbarrões (corpos físicos já existentes na cidade: {estadoGlobal.Count})");
    ProximoAlvo(); EditorApplication.update -= Passo; EditorApplication.update += Passo;
  }
  static void ProximoAlvo() {
    if (idx >= fila.Count) { Fim(); return; }
    alvo = fila[idx]; var jog = Jog;
    // jogador 7 m à frente do morador, de frente para ele (o morador vem andando na direção dele, como numa calçada)
    var fr = alvo.forward; fr.y = 0; fr.Normalize(); var ini = alvo.position + fr * 7f;
    if (Physics.Raycast(ini + Vector3.up * 2f, Vector3.down, out var h, 5f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) ini = h.point + Vector3.up * 0.05f;
    if (alvo.name.StartsWith("Criança na amarelinha")) { ini = alvo.position + Vector3.right * 6f + Vector3.up * 0.05f; }
    jog.Teleportar(ini); dirCorrida = (alvo.position - ini); dirCorrida.y = 0; dirCorrida.Normalize(); Virar(dirCorrida);
    alvoP0 = alvo.position; yMin0 = alvo.position.y; minDist = 99f; maxDesloc = 0f; vContato = 0f; vChegada = 0f; passou = false; estadosVistos = Corpo(alvo); tarefasVistas = Tarefa(alvo);
    fase = 0; tFim = EditorApplication.timeSinceStartup + segAlvo; tPassou = 0;
  }
  static Vector3 ant; static double tAnt;
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; return; }
    var jog = Jog; var p = jog.Posicao; double agora = EditorApplication.timeSinceStartup;
    float v = tAnt > 0 && agora > tAnt ? Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(ant.x, 0, ant.z)) / (float)(agora - tAnt) : 0f; ant = p; tAnt = agora;
    // quedas em qualquer lugar da cidade durante o teste
    foreach (var c in Object.FindObjectsByType<PipaVerse.GTA4.CorpoAtivo>(FindObjectsSortMode.None)) {
      string e = c.Estado.ToString(); int id = c.GetInstanceID();
      if (!estadoGlobal.TryGetValue(id, out var e0)) { estadoGlobal[id] = e; if (c.GetComponent<PipaVerse.Jogador>() == null) quedasGlobais.Add($"corpo físico CRIADO em {c.name} ({e})"); }
      else if (e != e0) { estadoGlobal[id] = e; if (c.GetComponent<PipaVerse.Jogador>() == null) quedasGlobais.Add($"{c.name}: {e0}→{e}"); }
    }
    if (alvo == null) { idx++; ProximoAlvo(); return; }
    var pa = alvo.position; var dd = pa - p; dd.y = 0; float dist = dd.magnitude;
    if (dist < minDist) { minDist = dist; vContato = v; }
    if (fase == 0 && dist > 0.75f && dist < 2.5f && !passou) vChegada = Mathf.Max(vChegada, v);
    maxDesloc = Mathf.Max(maxDesloc, Vector3.Distance(new Vector3(pa.x, 0, pa.z), new Vector3(alvoP0.x, 0, alvoP0.z)));
    string ec = Corpo(alvo); if (!estadosVistos.Contains(ec)) estadosVistos += "," + ec;
    string tf = Tarefa(alvo); if (!tarefasVistas.Contains(tf)) tarefasVistas += "," + tf;
    if (fase == 0) {
      // corre na direção do morador (mira o corpo dele) até passar por ele
      if (!passou && dist > 0.5f && Vector3.Dot(dd, dirCorrida) > 0f) dirCorrida = Vector3.Slerp(dirCorrida, dd.normalized, 0.5f).normalized;
      if (Vector3.Dot(dd, dirCorrida) < -0.3f && !passou) { passou = true; tPassou = agora + 1.0; }
      PipaVerse.Jogo.DirTeste = dirCorrida; PipaVerse.Jogo.CorrerTeste = true;
      if ((passou && agora > tPassou) || agora > tFim) { fase = 1; PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; tFim = agora + 3.0; }
    } else if (agora > tFim) {
      var linha = $"esbarrão {idx + 1}: '{alvo.name}' · jogador CORRENDO a {vChegada:F1} m/s ao chegar nele (2,5→0,75 m), {vContato:F1} m/s no ponto mais perto · menor distância centro×centro {minDist:F2} m · morador saiu {maxDesloc:F2} m do lugar (3 s depois) · altura {alvoP0.y:F2}→{alvo.position.y:F2} · corpo: {estadosVistos} · tarefas: {tarefasVistas}";
      Log(linha); ultimo += linha + "\n"; idx++; ProximoAlvo();
    }
  }
  static void Fim() {
    EditorApplication.update -= Passo; PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false;
    var q = quedasGlobais.Count == 0 ? "nenhuma queda/corpo físico em NPC na cidade durante o teste" : "MUDANÇAS DE CORPO: " + string.Join("; ", quedasGlobais);
    Log(q); ultimo += q + "\nFIM\n";
  }

  // ---------------------------------------------------------------- T05/T06: reprodução do esbarrão ANTIGO (código de antes de 21/10)
  static Transform crianca; static Vector3 cri0; static double tCri; static string trilha;
  static string Antigo(Vector3? dirFixa) {
    crianca = Achar("Criança na amarelinha 1"); if (crianca == null) return "sem criança";
    var jog = Jog; var dir = (crianca.position - jog.Posicao); dir.y = 0; if (dir.sqrMagnitude < 0.01f) dir = Vector3.left; dir.Normalize(); if (dirFixa.HasValue) dir = dirFixa.Value.normalized;
    var c = PipaVerse.GTA4.CorpoAtivo.De(crianca.gameObject, true); if (c == null) return "CorpoAtivo.De = null";
    var paraEle = dir; var imp = (dir * 0.8f + paraEle * 0.2f).normalized * 70f * 5.2f * 0.6f;   // antes: MASSA × vRel × esbarraoFator (vRel = 5,2 do jogador; a criança parada)
    bool ok = c.Empurrar(imp * 0.001f, PipaVerse.GTA4.VarianteNM.DEFAULT);   // mesmo Admitir/Acordar/Cambalear do código antigo
    var partes = (System.Array)G(c, "partes");
    var rbPeito = (Rigidbody)G(partes.GetValue(2), "rb"); var rbQuadril = (Rigidbody)G(partes.GetValue(0), "rb");
    rbPeito.AddForce(imp * 0.6f, ForceMode.Impulse); rbQuadril.AddForce(imp * 0.4f, ForceMode.Impulse);   // CorpoAtivo.Quedas.cs antigo, linhas 634-635
    cri0 = crianca.position; tCri = EditorApplication.timeSinceStartup + 6; trilha = "";
    EditorApplication.update -= PassoAntigo; EditorApplication.update += PassoAntigo;
    var s = $"ANTIGO: Empurrar aceito={ok} impulso={imp.magnitude:F0} N·s ({imp.ToString("F0")}) peito {rbPeito.mass:F1} kg → Δv peito ≈ {imp.magnitude * 0.6f / rbPeito.mass:F1} m/s";
    Log(s); return s;
  }
  static double tTrilha;
  static void PassoAntigo() {
    if (!Application.isPlaying || crianca == null) { EditorApplication.update -= PassoAntigo; return; }
    double ag = EditorApplication.timeSinceStartup;
    var c = crianca.GetComponent<PipaVerse.GTA4.CorpoAtivo>(); var partes = (System.Array)G(c, "partes"); var q = ((Rigidbody)G(partes.GetValue(0), "rb")).position;
    if (ag > tTrilha) { tTrilha = ag + 0.5; trilha += $"({q.x:F1};{q.y:F2};{q.z:F1}) "; }
    if (ag < tCri) return;
    EditorApplication.update -= PassoAntigo;
    var am = GameObject.Find("amarelinha");
    var s = $"ANTIGO, 6 s depois: quadril em {q.ToString("F2")} (saiu {Vector3.Distance(new Vector3(q.x,0,q.z), new Vector3(cri0.x,0,cri0.z)):F2} m; altura {cri0.y:F2}→{q.y:F2}) · estado {c.Estado} · raiz do morador {crianca.position.ToString("F2")} · trilha do quadril a cada 0,5 s: {trilha} · desenho continua em {(am != null ? am.transform.position.ToString("F2") : "-")}";
    Log(s); ultimo = s;
  }

  // ---------------------------------------------------------------- luta: um soco de verdade
  static Transform alvoSoco; static Vector3 p0Soco; static double tSoco; static bool caiuSoco, socou; static string estSoco;
  static void PassoSoco() {
    if (!Application.isPlaying || alvoSoco == null) { EditorApplication.update -= PassoSoco; return; }
    double ag = EditorApplication.timeSinceStartup;
    if (!socou && ag > tSoco) { PipaVerse.Jogo.SocoTeste = true; socou = true; tSoco = ag + 5; estSoco = Corpo(alvoSoco); return; }
    if (!socou) return;
    string e = Corpo(alvoSoco); if (!estSoco.Contains(e)) estSoco += "," + e;
    if (ag < tSoco) return;
    EditorApplication.update -= PassoSoco; socou = false;
    var c = alvoSoco.GetComponent<PipaVerse.GTA4.CorpoAtivo>(); Vector3 q = alvoSoco.position;
    if (c != null) { var partes = (System.Array)G(c, "partes"); q = ((Rigidbody)G(partes.GetValue(0), "rb")).position; }
    var s = $"SOCO em '{alvoSoco.name}': corpo {estSoco} · quadril/raiz saiu {Vector3.Distance(new Vector3(q.x,0,q.z), new Vector3(p0Soco.x,0,p0Soco.z)):F2} m em 5 s";
    Log(s); ultimo = s;
  }

  // ---------------------------------------------------------------- 29/10: chicote dos membros (velocidade máx. de cada parte do corpo físico)
  static Transform vAlvo; static PipaVerse.GTA4.CorpoAtivo vCorpo; static int vTipo, vFase; static float vVel, vMax, vCmMax; static double vT; static string vNome, vParte, vEst; static Vector3 vCm0, vCmFim; static string vFotoPref = ""; static bool vSemFreio; static GameObject vCarro; static PipaVerse.GTA4.CarroDeTeste vCarroC; static Vector3 vDirCarro; static double vT0; static System.Text.StringBuilder vTraj = new System.Text.StringBuilder(); static double vTrajT; static int vFotoN; static double vFotoT;
  // palco aberto: a vítima vai para (x; z) olhando +X, parada (navegação suspensa); o jogador fica 4,5 m ao sul olhando para ela
  static bool palco; static Vector3 palcoJog; static double vInicio;
  static void Palco(Transform t, string[] ps, int i) {
    palco = false; if (ps.Length < i + 2) return;
    var p = new Vector3(P(ps[i]), 5f, P(ps[i + 1])); if (Physics.Raycast(p, Vector3.down, out var h, 10f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p = h.point;
    var nav = t.GetComponent<PipaVerse.NavegacaoNpc>(); if (nav != null) { nav.Suspender(true); nav.enabled = false; }
    var ag = t.GetComponent<PipaVerse.AgendaNpc>(); if (ag != null) ag.enabled = false;
    var na = t.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (na != null && na.isOnNavMesh) { na.Warp(p); na.isStopped = true; }
    var m = t.GetComponent<PipaVerse.Morador>(); if (m != null) m.Reposicionar(p, PipaVerse.Tri.YawDe(Vector3.right)); else t.position = p;
    palco = true; palcoJog = ps[0].Length > 0 && i == 3 && ARG.StartsWith("carro") ? p + Vector3.back * 8f + Vector3.left * 5f : p + Vector3.back * 4.5f; }
  static void IniciarVigia(Transform t, string nome, int tipo, float vel) {
    { // lugar livre para o jogador e para a câmera ver a vítima de corpo inteiro: anel de 5,5 m, de 20 em 20°, preferindo o lado
      var alvoV = t.position + Vector3.up * 1.0f; Vector3 melhor = Vector3.zero; float nota = -1f; var fr0 = t.forward; fr0.y = 0; fr0.Normalize();
      for (int a = 0; a < 18; a++) { float ang = a * 20f * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang));
        var pj = t.position + dir * 3.8f;
        if (!Physics.Raycast(pj + Vector3.up * 2f, Vector3.down, out var hc, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue; pj = hc.point;
        if (Physics.CheckCapsule(pj + Vector3.up * 0.4f, pj + Vector3.up * 1.7f, 0.35f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
        var cam = pj + dir * 2.8f + Vector3.up * 1.8f; bool livre = true;
        foreach (var de in new[] { pj + Vector3.up * 1.6f, cam }) { var v = alvoV - de; if (Physics.Raycast(de, v.normalized, v.magnitude - 0.6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) livre = false; }
        if (Physics.CheckSphere(cam, 0.4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) livre = false;
        if (!livre) continue;
        float n = 1f - Mathf.Abs(Vector3.Dot(dir, fr0)); if (n > nota) { nota = n; melhor = pj; } }
      if (nota < 0f) melhor = t.position + t.right * 5.5f;
      if (palco) melhor = palcoJog;
      Jog.Teleportar(melhor + Vector3.up * 0.05f); var dv = t.position - melhor; dv.y = 0; dv.Normalize(); Virar(dv);
      var rig = G(J, "rig"); S(rig, "yaw", Mathf.Atan2(dv.x, -dv.z)); S(rig, "pitch", -0.12f); S(rig, "distancia", 2.8f); if (palco) { S(rig, "yaw", Mathf.PI); S(rig, "pitch", -0.22f); S(rig, "distancia", 3.2f); } Log($"vigia: jogador em {melhor.ToString("F1")} (lugar livre={nota >= 0f})"); }
    vAlvo = t; vNome = nome; vTipo = tipo; vVel = vel; vFase = 0; vMax = 0f; vCmMax = 0f; vParte = "-"; vEst = "";
    vCorpo = PipaVerse.GTA4.CorpoAtivo.De(t.gameObject, true); if (vCorpo != null && !vCorpo.Montado) vCorpo.PedirMontagem(true);
    vInicio = EditorApplication.timeSinceStartup + 1.5; vT = EditorApplication.timeSinceStartup + 8; EditorApplication.update -= PassoVigia; EditorApplication.update += PassoVigia; }
  static Vector3 CmCorpo(System.Array partes, out Vector3 vcm) { Vector3 c = Vector3.zero, pv = Vector3.zero; float m = 0f; foreach (var o in partes) { var rb = o != null ? (Rigidbody)G(o, "rb") : null; if (rb == null || rb.isKinematic) continue; c += rb.worldCenterOfMass * rb.mass; pv += rb.linearVelocity * rb.mass; m += rb.mass; } vcm = m > 0 ? pv / m : Vector3.zero; return m > 0 ? c / m : Vector3.zero; }
  static Vector3 CmTodas(System.Array a) { Vector3 c = Vector3.zero; float m = 0f; foreach (var o in a) { var rb = o != null ? (Rigidbody)G(o, "rb") : null; if (rb == null) continue; c += rb.worldCenterOfMass * rb.mass; m += rb.mass; } return m > 0 ? c / m : Vector3.zero; }
  static bool TodasRb(System.Array a) { if (a == null) return false; foreach (var o in a) if (o == null || G(o, "rb") == null) return false; return true; }
  static void PassoVigia() {
    if (!Application.isPlaying || vAlvo == null || vCorpo == null) { EditorApplication.update -= PassoVigia; return; }
    try { PassoVigia2(); } catch (System.Exception ex) { EditorApplication.update -= PassoVigia; Log("vigia parou: " + ex.Message); } }
  static void PassoVigia2() {
    double ag = EditorApplication.timeSinceStartup;
    if (vFase == 0) {
      if (ag < vInicio) return;
      if (!vCorpo.Montado || !TodasRb((System.Array)G(vCorpo, "partes"))) { if (ag > vT) { EditorApplication.update -= PassoVigia; Log(vNome + ": corpo não montou"); } return; }
      var partes0 = (System.Array)G(vCorpo, "partes"); vCm0 = Vector3.zero;
      if (vTipo == 0) {
        var cab = ((Transform)G(partes0.GetValue(3), "osso")).position; var fr = vAlvo.forward; fr.y = 0; fr.Normalize();
        vCorpo.ReceberImpacto(cab + fr * 0.1f, -fr * 150f, "cabeca", PipaVerse.GTA4.TarefaNM.Tiro, PipaVerse.GTA4.VarianteNM.MELEE_KNOCK_DOWN); vCorpo.Derrubar();
      } else if (vTipo == 2) {
        if (vSemFreio) foreach (var o in partes0) { var f = o.GetType().GetField("amortPassivo", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic); if (f != null) f.SetValue(o, 1e-6f); }
        var fr = vAlvo.forward; fr.y = 0; fr.Normalize(); vDirCarro = -fr;
        vCarro = new GameObject("t29_carro_tmp"); vCarro.transform.SetPositionAndRotation(vAlvo.position + fr * (2.15f + 0.30f), Quaternion.LookRotation(-fr, Vector3.up));
        var bx = vCarro.AddComponent<BoxCollider>(); bx.center = new Vector3(0f, 0.72f, 0f); bx.size = new Vector3(1.8f, 1.44f, 4.3f);
        var rbc = vCarro.AddComponent<Rigidbody>(); rbc.isKinematic = true; vCarroC = vCarro.AddComponent<PipaVerse.GTA4.CarroDeTeste>(); vCarroC.velocidade = -fr * vVel;
        vCorpo.Atropelar(-fr * vVel, vAlvo.position + fr * 0.3f + Vector3.up * 0.5f, vCarro);
      } else { var fr = vAlvo.forward; fr.y = 0; fr.Normalize(); vCorpo.Atropelar(-fr * vVel, vAlvo.position + fr * 0.25f + Vector3.up * 0.5f, null); }
      vFase = 1; vT = ag + 5.0; vFotoN = 0; vFotoT = ag + 0.05; vT0 = ag; vTraj.Clear(); vTrajT = ag; return;
    }
    var partes = (System.Array)G(vCorpo, "partes"); var cm = CmCorpo(partes, out var vcm); vCmMax = Mathf.Max(vCmMax, vcm.magnitude);
    foreach (var o in partes) { var rb = o != null ? (Rigidbody)G(o, "rb") : null; if (rb == null || rb.isKinematic) continue; float sp = rb.linearVelocity.magnitude; if (sp > vMax) { vMax = sp; vParte = $"{G(o, "id")} ({rb.mass:F1} kg, {sp:F1} m/s; centro de massa {vcm.magnitude:F1} m/s)"; } }
    string e = vCorpo.Estado.ToString(); if (!vEst.Contains(e)) vEst += (vEst.Length > 0 ? "," : "") + e;
    if (vCarroC != null) { float vc = Mathf.Max(0f, vVel - 7.5f * (float)(ag - vT0)); vCarroC.velocidade = vDirCarro * vc; }
    if (ag >= vTrajT) { vTrajT = ag + 0.25; vTraj.Append($"{ag - vT0:F2}s:{(cm == Vector3.zero ? "cinem" : $"({cm.x:F1};{cm.y:F2};{cm.z:F1}) v={vcm.magnitude:F1}")} {vCorpo.Estado} | "); }
    if (vCm0 == Vector3.zero && cm != Vector3.zero) vCm0 = cm;   // 1º passo com o corpo dinâmico (antes, as partes cinemáticas podiam estar num lugar velho)
    if (cm != Vector3.zero) vCmFim = cm;
    if (!palco) { var jp = Jog.Posicao; var dd = vCmFim - jp; var rig = G(J, "rig"); S(rig, "yaw", Mathf.Atan2(dd.x, -dd.z)); S(rig, "pitch", -0.12f); S(rig, "distancia", 2.8f); }
    if (vFotoPref.Length > 0 && vFotoN < 8 && ag >= vFotoT) { vFotoN++; vFotoT = ag + 0.3; ScreenCapture.CaptureScreenshot($"{vFotoPref}_{vFotoN}.png"); }
    if (vFotoPref.Length > 0 && vFotoN < 8) return;
    if (ag < vT && e != "Levantando" && !(e == "Animado" && vEst.Contains("Caido"))) return;
    EditorApplication.update -= PassoVigia;
    var d = vCmFim - vCm0; d.y = 0;
    var s = $"{vNome} em '{vAlvo.name}': MEMBRO MAIS RÁPIDO {vMax:F1} m/s = {vParte} · centro de massa máx {vCmMax:F1} m/s · centro de massa andou {d.magnitude:F2} m até levantar · estados {vEst}";
    if (vCarro != null) { Object.Destroy(vCarro); vCarro = null; vCarroC = null; }
    s += " · TRAJETÓRIA: " + vTraj; Log(s); ultimo = s;
  }
}
