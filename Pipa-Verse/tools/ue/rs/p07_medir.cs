using UnityEngine; using UnityEditor; using System.Reflection; using System.Text; using System.Collections.Generic;
// P07 (23/11/2026), em Play (cidade por setores, sem gravar, mundo livre): pipas de NPC presas nos fios ao longo do tempo.
// Arg "@ARG@" = "<rotulo>|<segundos>" (rotulo antes/depois). Escolhe (antes) ou relê (depois) o ponto: a turma com mais linhas
// planejadas perto de fio; põe o jogador ali, a pipa dele guardada, e por <segundos> amostra a cada 10 s:
// presas no fio (todas / de NPC / maior maço no mesmo ponto), enroscos e solturas por NPC, ms do quadro e ms da PipasEnroscadas.
// Cada enrosco: dono, onde prendeu, o que fazia (passeando, fase, corte), distância do gancho à linha planejada. Fotos como o
// jogador vê (câmera do jogo mirada): o maço/o fio e, depois, o NPC puxando a pipa do fio e ela voltando a voar.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  const string EV = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/";
  const string MED = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/medidas/";
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static object GS(System.Type t, string n) { var f = t.GetField(n, F); if (f != null) return f.GetValue(null); var p = t.GetProperty(n, F); return p?.GetValue(null); }
  static int GI(object o, string n) { var v = o == null ? null : G(o, n); return v is int i ? i : -1; }
  static PipaVerse.Jogo J; static PipaVerse.Jogador jog; static PipaVerse.CameraRig rig; static PipaVerse.Pipa minha; static PipaVerse.Demo.Missao mis;
  static System.Collections.IList praca; static string rot; static float dur; static double t0, ultAm; static int fase;
  static StringBuilder log = new StringBuilder(), csv = new StringBuilder(), ev = new StringBuilder();
  static Dictionary<string, int> enrPorDono = new Dictionary<string, int>(); static Dictionary<string, Vector3> ultGancho = new Dictionary<string, Vector3>();
  static int totalEnr, mesmoFio; static float somaDt; static int nDt; static List<float> dts = new List<float>();
  static Unity.Profiling.ProfilerRecorder recPipas, recEnr; static Vector3 ponto; static bool pontoDado; static float picoGB; static int maiorMaco, maiorPresas; static Vector3 ondeMaco;
  static float distRig = -1f; static double baseAte = -1; static bool emBase, modoBase, modoCru, modoFoto; static string vigiar; static string faseAnt; static double ultFase; static Dictionary<string, (double t, object e)> enrPendente = new Dictionary<string, (double, object)>(); static Dictionary<string, (double t, object e)> noAr = new Dictionary<string, (double, object)>(); static Dictionary<string, double> noArMax = new Dictionary<string, double>(); static Dictionary<string, int> porGancho = new Dictionary<string, int>(); static Dictionary<string, double> semArDesde = new Dictionary<string, double>(), semArMax = new Dictionary<string, double>(); static double ultSemAr; static HashSet<string> corposLog = new HashSet<string>(); static List<Vector3> candsFoto = new List<Vector3>(); static int candFoto; static double tFoto2; static Dictionary<string, float> piorObjPeca = new Dictionary<string, float>(); static List<string> piorNovo = new List<string>(); static List<Behaviour> desligados = new List<Behaviour>(); static string so; static int zBase; static float piorBaseRoupa; static string fotoPuxando; static object rivalFoto; static double tFoto; static int fotosPuxando;
  static double ultPose; static bool pularDt; static StringBuilder pose = new StringBuilder(); static int nPose, nPoseFora;
  static Dictionary<string, float> piorJunta = new Dictionary<string, float>(); static float piorBracoTronco, piorMaoCarretel;

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "PARAR_MEMORIA existe: não rodo";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    piorObjPeca.Clear(); piorNovo.Clear(); corposLog.Clear(); enrPendente.Clear(); faseAnt = null; ultFase = 0; noAr.Clear(); noArMax.Clear(); porGancho.Clear(); semArDesde.Clear(); semArMax.Clear(); ultSemAr = 0; pegadaProf = 0f; pegadaAjuste = Vector3.zero; folgaMin = float.MaxValue; pegadaQuadros = 0;
    pontoDado = false; var a = "@ARG@".Split('|'); rot = a[0]; dur = a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 300f;
    if (a.Length > 2 && a[2] == "baixa") { PipaVerse.Mundo.StreamingSetores.Nivel = 0; log.AppendLine("streaming na Baixa (um setor por vez)"); }
    if (a.Length > 3) { var pp = a[3].Split(','); ponto = new Vector3(float.Parse(pp[0], System.Globalization.CultureInfo.InvariantCulture), 0f, float.Parse(pp[1], System.Globalization.CultureInfo.InvariantCulture)); pontoDado = true; }
    J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (J == null) return "sem Jogo";
    jog = (PipaVerse.Jogador)G(J, "jogador"); rig = (PipaVerse.CameraRig)G(J, "rig"); minha = (PipaVerse.Pipa)G(J, "pipa"); mis = (PipaVerse.Demo.Missao)G(J, "missao");
    if (mis == null) return "sem Missao";
    if ((bool)G(mis, "planejandoCeu")) return "céu ainda sendo planejado: tente de novo";
    praca = (System.Collections.IList)G(mis, "praca_");
    System.IO.Directory.CreateDirectory(EV); System.IO.Directory.CreateDirectory(MED);
    picoGB = 0f; minLivre = 99f; ultMem = 0; rivalFoto = null; zBase = 0; log.Clear(); csv.Clear(); ev.Clear(); pose.Clear(); piorJunta.Clear(); nPose = nPoseFora = 0; braçoAlto = 0f; fotosErguido = 0; deslVisPior = 0f; deslVisN = 0; piorPeleTudo = 0f; pelePiorTudo = 0f; peleQuadrosDentro = 0; peleObjGravado = false; diagCont = 0; piorVoltas = 0f; totDentroV = totV = 0; piorBaseRoupa = 0f; baseAte = -1; distRig = -1f; piorBracoTronco = piorMaoCarretel = 0f; ultPose = 0; enrPorDono.Clear(); ultGancho.Clear(); totalEnr = mesmoFio = 0; maiorMaco = maiorPresas = 0; fotosPuxando = 0; fotoPuxando = null; dts.Clear();
    var aFavor = mis.vento.DirecaoBase();
    string arqPonto = MED + "ponto.txt";
    if (pontoDado) { log.AppendLine($"ponto dado {ponto:F1}"); }
    else if (rot != "antes" && System.IO.File.Exists(arqPonto)) {
      var p = System.IO.File.ReadAllText(arqPonto).Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture;
      ponto = new Vector3(float.Parse(p[0], ci), float.Parse(p[1], ci), float.Parse(p[2], ci)); log.AppendLine($"ponto relido {ponto:F1}");
    } else {
      // a turma com mais linhas planejadas a menos de 3 m de poste/fio (onde a pipa prende)
      var risco = new List<Vector3>();
      foreach (var e in praca) { var b = (PipaVerse.Rival)G(e, "bot"); if (b.esperarCeu) continue; var mao = (Vector3)G(e, "posto") + Vector3.up * 1.3f;
        var lugar = PipaVerse.Demo.EspacoPipas.Alvo(b.ancoraCeu ?? mao, aFavor, b.alcance, b.altura, b.desvio);
        if (PipaVerse.Demo.EspacoPipas.FioNoCaminho(mao, lugar, 2.7f)) risco.Add((Vector3)G(e, "posto")); }
      int melhor = -1; foreach (var r in risco) { int c = 0; foreach (var q in risco) if ((q - r).sqrMagnitude < 100f * 100f) c++; if (c > melhor) { melhor = c; ponto = r; } }
      log.AppendLine($"{praca.Count} empinadores; {risco.Count} com a linha planejada a < 3 m de fio; ponto = turma com {melhor} delas em 100 m: {ponto:F1}");
      System.IO.File.WriteAllText(arqPonto, $"{ponto.x.ToString(System.Globalization.CultureInfo.InvariantCulture)};{ponto.y.ToString(System.Globalization.CultureInfo.InvariantCulture)};{ponto.z.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
    }
    var alvo = ponto - aFavor * 14f;
    if (Physics.Raycast(alvo + Vector3.up * 40f, Vector3.down, out var h, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) alvo = h.point + Vector3.up * 0.05f;
    if (minha != null && minha.InWorld) minha.Guardar();
    jog.Teleportar(alvo); log.AppendLine($"jogador -> {alvo:F1}");
    recPipas = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts, "PV.Missao.Pipas");
    recEnr = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts, "PV.PipasEnroscadas");
    PipaVerse.Pipa.AoEnroscar -= AoEnr; PipaVerse.Pipa.AoEnroscar += AoEnr;
    so = a.Length > 4 ? a[4] : null; vigiar = a.Length > 5 ? a[5] : null;   // 25/11 (P07, laço): criança vigiada desde o início (volta e tempo no ar)
    modoBase = rot.StartsWith("BASE") || rot.StartsWith("CRU"); modoCru = rot.StartsWith("CRU"); modoFoto = rot.StartsWith("FOTO"); desligados.Clear(); if (modoBase) { float md = so != null ? 9999f : 40f; foreach (var e in praca) { var k = (PipaVerse.Pipa)G(e, "kite"); var go = (GameObject)G(e, "go"); if (so != null && (string)G(e, "nome") != so) continue;
        float d = Vector3.Distance(go.transform.position, alvo); if (k.state == PipaVerse.EstadoPipa.Voando && d < md) { md = d; rivalFoto = e; } }
      log.AppendLine(rivalFoto != null ? $"LINHA DE BASE: {G(rivalFoto, "nome")} empinando a {md:F1} m, sem enrosco" : "LINHA DE BASE: nenhuma criança empinando a 40 m"); }
    csv.AppendLine("unity_GB;t_s;presas;presas_npc;maior_maco;enroscos;soltas;desist;fora;desvios;voando;ms_quadro;ms_quadro_p95;ms_PipasEnroscadas_upd;ms_Missao_Pipas");
    t0 = EditorApplication.timeSinceStartup; ultAm = 0; fase = 0; somaDt = 0; nDt = 0;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return log.ToString() + $"rodando '{rot}' por {dur} s";
  }

  [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct MEM { public uint len, load; public ulong tot, livre, tp, ap, tv, av, ae; }
  [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
  static float LivreGB() { var m = new MEM { len = 64 }; return GlobalMemoryStatusEx(ref m) ? m.livre / 1073741824f : 99f; }
  static double ultMem; static float minLivre = 99f;
  static object EmpinadorDe(PipaVerse.Pipa k) { foreach (var e in praca) if ((PipaVerse.Pipa)G(e, "kite") == k) return e; return null; }

  static void AoEnr(PipaVerse.Pipa dono, PipaVerse.Pipa presa) {
    try {
      totalEnr++; var e = EmpinadorDe(dono); string n = e != null ? (string)G(e, "nome") : dono.owner; enrPorDono[n] = (enrPorDono.TryGetValue(n, out var c) ? c : 0) + 1;
      if (e != null && !enrPendente.ContainsKey(n)) enrPendente[n] = (EditorApplication.timeSinceStartup - t0, e);
      if (e != null) { var gg = presa.PontoPreso ?? presa.position; string ch = $"{n}@{Mathf.RoundToInt(gg.x / 2f)},{Mathf.RoundToInt(gg.y / 2f)},{Mathf.RoundToInt(gg.z / 2f)}"; porGancho[ch] = (porGancho.TryGetValue(ch, out var pc) ? pc : 0) + 1;
        if (noAr.TryGetValue(n, out var na)) { double dur = EditorApplication.timeSinceStartup - t0 - na.t; if (!noArMax.ContainsKey(n) || dur > noArMax[n]) noArMax[n] = dur; noAr.Remove(n); } }
      var g = presa.PontoPreso ?? presa.position; bool pl = (bool)G(presa, "enroscadaPelaLinha");
      string extra = "";
      if (e != null) {
        var b = (PipaVerse.Rival)G(e, "bot"); var aFavor = mis.vento.DirecaoBase(); var maoP = (Vector3)G(e, "posto") + Vector3.up * 1.3f;
        var lugar = PipaVerse.Demo.EspacoPipas.Alvo(b.ancoraCeu ?? maoP, aFavor, b.alcance, b.altura, b.desvio);
        float dPlan = PipaVerse.Demo.EspacoPipas.DistPontoCurva(g, maoP, lugar);
        var ab = dono.position - b.hand; float t = ab.sqrMagnitude > 1e-3f ? Vector3.Dot(g - b.hand, ab) / ab.sqrMagnitude : 0f;
        var corte = G(mis, "corte"); bool emCorte = corte != null && !(bool)G(corte, "feito") && (G(corte, "cortador") == e || G(corte, "vitima") == e);
        float desvMao = Vector3.Distance(new Vector3(b.hand.x, 0, b.hand.z), new Vector3(maoP.x, 0, maoP.z));
        extra = $" grupo={G(e, "grupo")} fase={G(b, "phase")} andando={b.andando} passeando={G(e, "passeando")} mao_fora_do_posto={desvMao:F2}m corte={emCorte}"
              + $" linha={dono.lineLength:F1} t_na_linha={t:F2} gancho_acima_mao={g.y - b.hand.y:F1}m dist_gancho_linha_planejada={dPlan:F2}m ceuLivre_planejado={PipaVerse.Demo.EspacoPipas.CeuLivre(maoP, lugar)}";
      }
      if (ultGancho.TryGetValue(n, out var ug) && (ug - g).magnitude < 6f) mesmoFio++;
      ultGancho[n] = g;
      var aj = G(presa, "AjusteAoFio"); ev.AppendLine($"{EditorApplication.timeSinceStartup - t0,6:F1}s ENROSCOU {n} pela_{(pl ? "linha" : "pipa")} ajuste_ao_fio_desenhado={(aj is float af ? af * 100f : -1f):F1}cm gancho={g:F1} pipa_id={dono.GetHashCode()} copia_no_fio_id={presa.GetHashCode()}{extra}");
    } catch (System.Exception x) { ev.AppendLine("erro AoEnr " + x.Message); }
  }

  static void Mirar(Vector3 alvoMundo) {
    var cam = rig.camera.transform.position; var d = alvoMundo - cam; var dh = new Vector3(d.x, 0, d.z);
    rig.yaw = Mathf.Atan2(dh.x, -dh.z);
    rig.pitch = Mathf.Clamp(Mathf.Atan2(d.y, dh.magnitude) * 0.9f, -0.75f, 1.2f);
    typeof(PipaVerse.CameraRig).GetField("idleTime", F)?.SetValue(rig, 0f);   // a assistência (que puxa para a pipa) não entra na foto
  }

  static List<PipaVerse.Pipa> Presas() { var l = new List<PipaVerse.Pipa>(); foreach (var p in PipaVerse.PipasEnroscadas.Todas) if (p != null && p.Enroscada) l.Add(p); return l; }
  static int Maco(List<PipaVerse.Pipa> l, out Vector3 onde) {
    int m = 0; onde = Vector3.zero;
    foreach (var a in l) { int c = 0; var pa = a.PontoPreso ?? a.position; foreach (var b in l) if (((b.PontoPreso ?? b.position) - pa).sqrMagnitude < 9f) c++; if (c > m) { m = c; onde = pa; } }
    return m;
  }
  static int Soma(string campo) { int s = 0; foreach (var e in praca) { int v = GI(G(e, "bot"), campo); if (v > 0) s += v; } return s; }

  static double MsEnroscadas() {
    // custo de UMA atualização da PipasEnroscadas (a mesma conta do quadro), medido com o relógio
    var go = GameObject.Find("PipasEnroscadas"); if (go == null) return 0;
    var c = go.GetComponent<PipaVerse.PipasEnroscadas>(); var m = typeof(PipaVerse.PipasEnroscadas).GetMethod("Update", F);
    var sw = System.Diagnostics.Stopwatch.StartNew(); m.Invoke(c, null); return sw.Elapsed.TotalMilliseconds;
  }

  /// Nada de cenário entre o olho e o alvo, ignorando o que está a menos de 'perto' m do alvo (o próprio cabo/poste do gancho,
  /// o corpo/carretel da criança): o teste antigo (Linecast até 0,6 m do gancho) achava o cabo do gancho e dava tudo como tapado.
  static bool Livre(Vector3 de, Vector3 alvo, float perto) {
    var d = alvo - de; float L = d.magnitude; if (L < 0.01f) return true;
    foreach (var h in Physics.RaycastAll(de, d / L, L, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) if (h.distance < L - perto) return false;
    return true; }
  static Vector3 MaoDe(GameObject go) {
    var ec = go.GetComponent<PipaVerse.EmpinarComoJogador>(); var rz = ec != null ? typeof(PipaVerse.EmpinarComoJogador).GetMethod("RaizVisivel", F).Invoke(ec, null) as Transform : null;
    var h = rz != null ? Osso(rz, "RightHand") : null; return h != null ? h.position : go.transform.position + Vector3.up * 1.2f; }
  /// Pontos de lado da linha criança → gancho, a 6–10 m da criança, no chão de verdade, olho a 1,6 m; ficam só os que (pela conta)
  /// põem a mão e o gancho dentro do campo de visão com folga e sem cenário no caminho (raio do olho até cada um).
  // 25/11 (2ª versão): a foto do pedido 7 tem de mostrar a criança e a pipa presa GRANDES: cada ponto ganha o seu campo de visão
  // (20–60°, o menor que cabe os dois com folga = "teleobjetiva"), e só fica o ponto em que a criança ocupa ≥ 15% da altura do
  // quadro e a pipa ≥ 3%; os pontos são ordenados pela pior das duas razões (melhor vista primeiro).
  static List<float> fovFoto = new List<float>(); static float fovOrig = -1f;
  const float ALT_CRIANCA = 1.3f, ALT_PIPA = 0.7f;
  static float Ang(Vector3 o, Vector3 a, Vector3 b) => Vector3.Angle(a - o, b - o);
  static void PontosFoto(GameObject go, PipaVerse.Pipa pn) {
    candsFoto.Clear(); fovFoto.Clear(); var K = go.transform.position; var H = pn.position; var mao = MaoDe(go);
    var d = H - K; d.y = 0; float dh = d.magnitude; d = dh > 0.01f ? d / dh : go.transform.forward; var lado = Vector3.Cross(Vector3.up, d);
    var cam = rig.camera; float asp = cam.aspect; var lista = new List<(float nota, Vector3 p, float fov)>();
    var alvos = new[] { K, K + Vector3.up * ALT_CRIANCA, H + Vector3.up * ALT_PIPA * 0.5f, H - Vector3.up * ALT_PIPA * 0.5f };
    foreach (float D in new[] { 6f, 8f, 10f, 12f, 15f, 18f, 21f, 25f, 30f }) foreach (float a in new[] { 0.5f, 0.3f, 0f, 0.8f, -0.3f, -0.8f, 1.2f }) foreach (float sd in new[] { 1f, -1f }) {
      var P = K + d * (a * Mathf.Min(dh, 12f)) + lado * sd * D;
      if (!Physics.Raycast(P + Vector3.up * 40f, Vector3.down, out var hc, 80f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      if (hc.point.y < K.y - 2.5f || hc.point.y > K.y + 12f || Vector3.Dot(hc.normal, Vector3.up) < 0.8f) continue;
      var olho = hc.point + Vector3.up * 1.6f; var c = Vector3.zero; foreach (var x in alvos) c += x; c /= alvos.Length; var v = (c - olho).normalized;
      float pmax = 0f, ymax = 0f;
      foreach (var x in alvos) { var w = (x - olho).normalized;
        ymax = Mathf.Max(ymax, Mathf.Abs(Vector3.SignedAngle(Vector3.ProjectOnPlane(v, Vector3.up), Vector3.ProjectOnPlane(w, Vector3.up), Vector3.up)));
        pmax = Mathf.Max(pmax, Mathf.Abs(Mathf.Asin(Mathf.Clamp(w.y, -1f, 1f)) - Mathf.Asin(Mathf.Clamp(v.y, -1f, 1f))) * Mathf.Rad2Deg); }
      float vNeed = 2f * pmax, hNeed = 2f * Mathf.Atan(Mathf.Tan(ymax * Mathf.Deg2Rad) / asp) * Mathf.Rad2Deg;
      float fov = Mathf.Clamp(Mathf.Max(vNeed, hNeed) * 1.3f + 2f, 20f, 60f);
      if (Mathf.Max(vNeed, hNeed) * 1.1f > fov) continue;
      float fk = Ang(olho, alvos[0], alvos[1]) / fov, fp = Ang(olho, alvos[2], alvos[3]) / fov;
      if (fk < 0.15f || fp < 0.03f) continue;
      if (!Livre(olho, mao, 0.6f) || !Livre(olho, K + Vector3.up * 1.0f, 0.6f) || !Livre(olho, H, 2f)) continue;
      lista.Add((Mathf.Min(fk / 0.15f, fp / 0.03f), hc.point + Vector3.up * 0.05f, fov)); }
    lista.Sort((x, y) => y.nota.CompareTo(x.nota));
    foreach (var x in lista) { candsFoto.Add(x.p); fovFoto.Add(x.fov); }
  }
  static void IrPontoFoto(GameObject go) { if (candFoto < candsFoto.Count) { jog.Teleportar(candsFoto[candFoto]); rig.primeiraPessoa = true;
      if (fovOrig < 0f) fovOrig = rig.camera.fieldOfView;
      log.AppendLine($"   ponto de foto {candFoto}: jogador em {candsFoto[candFoto]:F1}, {Vector3.Distance(candsFoto[candFoto], go.transform.position):F1} m da criança, campo de visão {fovFoto[candFoto]:F0}°"); } }
  /// Confere na câmera de verdade: criança (pés e cabeça) e pipa presa projetadas dentro do quadro (4% de margem), criança ≥ 15% da
  /// altura do quadro, pipa ≥ 3%, e nenhum cenário entre a câmera e a mão/o gancho.
  static bool Enquadra(GameObject go, Vector3 mao, Vector3 gancho, out string info) {
    var cam = rig.camera; var c = cam.transform.position; var K = go.transform.position;
    var pts = new[] { K, K + Vector3.up * ALT_CRIANCA, gancho + Vector3.up * ALT_PIPA * 0.5f, gancho - Vector3.up * ALT_PIPA * 0.5f, mao };
    bool dentro = true; var vp = new Vector3[pts.Length];
    for (int i = 0; i < pts.Length; i++) { vp[i] = cam.WorldToViewportPoint(pts[i]); if (vp[i].z <= 0 || vp[i].x < 0.04f || vp[i].x > 0.96f || vp[i].y < 0.04f || vp[i].y > 0.96f) dentro = false; }
    float fk = Mathf.Abs(vp[1].y - vp[0].y), fp = Mathf.Abs(vp[2].y - vp[3].y);
    bool livreA = Livre(c, mao, 0.6f), livreB = Livre(c, gancho, 2f);
    info = $"campo {cam.fieldOfView:F0}°, criança {fk * 100f:F0}% da altura (mín. 15), pipa {fp * 100f:F0}% (mín. 3), mão na tela ({vp[4].x:F2},{vp[4].y:F2}) a {vp[4].z:F1} m, gancho ({(vp[2].x + vp[3].x) * 0.5f:F2},{(vp[2].y + vp[3].y) * 0.5f:F2}) a {vp[2].z:F1} m, raio até a mão {(livreA ? "livre" : "TAPADO")}, até o gancho {(livreB ? "livre" : "TAPADO")}";
    return dentro && fk >= 0.15f && fp >= 0.03f && livreA && livreB; }
  static void Ir3m(GameObject go, float sentido) {
    if (fovOrig < 0f) fovOrig = rig.camera.fieldOfView;
    var alvo = go.transform.position + Vector3.up * 0.9f; var fr = go.transform.forward; fr.y = 0; fr.Normalize(); var lado = Vector3.Cross(Vector3.up, fr);
    foreach (float off in new[] { 0f, 0.8f, -0.8f, 1.5f, -1.5f }) {
      var P = go.transform.position + fr * (3f * sentido) + lado * off;
      if (!Physics.Raycast(P + Vector3.up * 3f, Vector3.down, out var hc, 6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      var olho = hc.point + Vector3.up * 1.6f; if (!Livre(olho, alvo, 0.4f)) continue;
      bool outra = false; foreach (var e in praca) { var g2 = (GameObject)G(e, "go"); if (g2 == go || g2 == null) continue;
        var q = g2.transform.position + Vector3.up * 0.9f; var ab = alvo - olho; float tt = Mathf.Clamp01(Vector3.Dot(q - olho, ab) / ab.sqrMagnitude);
        if (Vector3.Distance(olho + ab * tt, q) < 0.5f) { outra = true; break; } }
      if (outra) continue;
      jog.Teleportar(hc.point + Vector3.up * 0.05f); log.AppendLine($"   3 m {(sentido > 0 ? "de frente" : "de costas")}: jogador a {Vector3.Distance(hc.point, go.transform.position):F1} m, deslocado {off:F1} m de lado"); return; }
    jog.Teleportar(go.transform.position + fr * (3f * sentido)); log.AppendLine("   3 m: nenhum ponto livre, foto vai sem conferir a vista");
  }
  static void Foto3m(GameObject go, string nome) {
    // pés e cabeça pelos OSSOS do corpo visível (o go do NPC pode não estar no chão do corpo)
    var ecF = go.GetComponent<PipaVerse.EmpinarComoJogador>(); var rzF = ecF != null ? typeof(PipaVerse.EmpinarComoJogador).GetMethod("RaizVisivel", F).Invoke(ecF, null) as Transform : null;
    var cab = rzF != null ? Osso(rzF, "Head") : null; var pe = rzF != null ? (Osso(rzF, "LeftToeBase") ?? Osso(rzF, "LeftFoot")) : null;
    var pPe = pe != null ? pe.position : go.transform.position; var pCab = cab != null ? cab.position + Vector3.up * 0.12f : go.transform.position + Vector3.up * ALT_CRIANCA;
    var cam = rig.camera; var a = cam.WorldToViewportPoint(pPe); var b = cam.WorldToViewportPoint(pCab);
    float fr = Mathf.Abs(b.y - a.y); bool dentro = a.z > 0 && b.z > 0 && a.x > 0.05f && a.x < 0.95f && a.y > 0.02f && b.y < 0.98f;
    bool livre = Livre(cam.transform.position, go.transform.position + Vector3.up * 0.9f, 0.4f);
    if (dentro && fr >= 0.40f && livre) { Foto(nome); log.AppendLine($"   {nome}: criança certa no quadro (pés e cabeça pelos ossos), {fr * 100f:F0}% da altura, campo {cam.fieldOfView:F0}°"); }
    else log.AppendLine($"   {nome}: NÃO salva (criança {fr * 100f:F0}% da altura, dentro={dentro}, vista livre={livre})");
  }
  static void Foto(string nome) {
    var dlg = G(J, "dialogo") as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar(); ScreenCapture.CaptureScreenshot(EV + rot + "_" + nome + ".png", 1); log.AppendLine($"foto {rot}_{nome}.png em {EditorApplication.timeSinceStartup - t0:F0}s"); }

  static void Fim() {
    { int nLongo = 0; var sbS = new StringBuilder(); foreach (var kv in semArMax) if (kv.Value > 120) { nLongo++; sbS.Append($"{kv.Key} {kv.Value:F0} s; "); }
      ev.AppendLine($"   VARREDURA (crianças a ≤ 80 m do jogador) sem pipa no ar > 120 s seguidos: {nLongo} criança(s) {sbS}(de {semArMax.Count} que ficaram sem pipa no ar em algum momento)"); }
    { double tf = EditorApplication.timeSinceStartup - t0; foreach (var kv in noAr) { double dur = tf - kv.Value.t; if (!noArMax.ContainsKey(kv.Key) || dur > noArMax[kv.Key]) noArMax[kv.Key] = dur; ev.AppendLine($"   AINDA NO AR {kv.Key} há {dur:F0} s no fim da medida"); }
      foreach (var kv in noArMax) ev.AppendLine($"   NO AR depois da volta: {kv.Key} ficou {kv.Value:F0} s seguidos (maior)");
      foreach (var kv in porGancho) ev.AppendLine($"   MESMO GANCHO {kv.Key}: {kv.Value} enrosco(s)"); }
    foreach (var kv in enrPendente) ev.AppendLine($"   SEM VOLTA {kv.Key} pipa_id={((PipaVerse.Pipa)G(kv.Value.e, "kite"))?.GetHashCode()} observada {(EditorApplication.timeSinceStartup - t0) - kv.Value.t:F0} s depois do 1º enrosco");
    foreach (var d in desligados) if (d != null) d.enabled = true; desligados.Clear(); if (fovOrig > 0f && rig != null) { rig.camera.fieldOfView = fovOrig; fovOrig = -1f; }
    EditorApplication.update -= Passo; PipaVerse.Pipa.AoEnroscar -= AoEnr; Cartao(false); if (rig != null) rig.primeiraPessoa = false; if (distRig > 0f) { rig.distancia = distRig; distRig = -1f; }
    var sb = new StringBuilder();
    sb.AppendLine($"== P07 {rot}: {dur:F0} s, ponto {ponto:F1}, pico do editor {picoGB:F2} GB, menor memória livre {minLivre:F1} GB"); sb.Append(log);
    sb.AppendLine($"enroscos no período: {totalEnr} (no mesmo fio, < 6 m do anterior do mesmo NPC: {mesmoFio}); maior número de presas ao mesmo tempo: {maiorPresas}; maior maço num ponto: {maiorMaco}");
    sb.AppendLine($"PipasEnroscadas (estático): Total={GS(typeof(PipaVerse.PipasEnroscadas), "TotalPresas") ?? "n/a"} Maior={GS(typeof(PipaVerse.PipasEnroscadas), "MaiorNumero") ?? "n/a"} PeloLimite={GS(typeof(PipaVerse.PipasEnroscadas), "TiradasPeloLimite") ?? "n/a"} Abandonadas={GS(typeof(PipaVerse.PipasEnroscadas), "TiradasAbandonadas") ?? "n/a"} SemCeuDepoisDoFio={G(mis, "SemCeuDepoisDoFio") ?? "n/a"}");
    sb.AppendLine("-- por NPC (enroscos no período, e os contadores do Rival quando existem):");
    foreach (var e in praca) { var b = G(e, "bot"); string n = (string)G(e, "nome"); int en = enrPorDono.TryGetValue(n, out var c) ? c : 0; int re = GI(b, "Enroscos");
      if (en > 0 || re > 0 || GI(b, "DesviosDeFio") > 0) sb.AppendLine($"  {n,-10} enroscou={en} | Rival: Enroscos={re} Soltas={GI(b, "Soltas")} SoltasCaindo={GI(b, "SoltasCaindo")} Desistencias={GI(b, "Desistencias")} TiradasPorFora={GI(b, "TiradasPorFora")} DesviosDeFio={GI(b, "DesviosDeFio")} esperarCeu={((PipaVerse.Rival)b).esperarCeu}"); }
    var ord = new List<float>(dts); ord.Sort();
    sb.AppendLine($"quadro: média {(nDt > 0 ? somaDt / nDt * 1000f : 0):F1} ms, p95 {(ord.Count > 0 ? ord[(int)(ord.Count * 0.95f)] * 1000f : 0):F1} ms em {nDt} quadros (editor)");
    sb.AppendLine(pegadaQuadros == 0 ? "PEGADA (mão × carretel): SEM MEDIDA (carretel de punho não esteve ativo em nenhum quadro)" : $"PEGADA (mão × carretel): {pegadaQuadros} quadros; folga mínima {folgaMin * 1000f:F1} mm (− = dentro); pior dentro {pegadaProf * 1000f:F1} mm; o carretel tem de andar, em unidades locais do piv: AJUSTE={pegadaAjuste.x.ToString("F5", System.Globalization.CultureInfo.InvariantCulture)}|{pegadaAjuste.y.ToString("F5", System.Globalization.CultureInfo.InvariantCulture)}|{pegadaAjuste.z.ToString("F5", System.Globalization.CultureInfo.InvariantCulture)}");
    sb.AppendLine($"-- pose de quem puxa a pipa do fio (geometria dos ossos, limites de tools/animacao/biomecanica.py): {nPose} amostras, {nPoseFora} com algo fora");
    foreach (var kv in piorJunta) sb.AppendLine($"   pior {kv.Key} = {kv.Value:F1}");
    sb.AppendLine($"   braço dentro do tronco (malha, pior camada) = {piorBracoTronco * 1000f:F1} mm; só pele×pele (corpo) = {piorPeleTudo * 1000f:F1} mm; mão dentro do carretel (malha, pior) = {piorMaoCarretel * 1000f:F1} mm");
    if (rivalFoto != null) { var goR = (GameObject)G(rivalFoto, "go"); var ecR = goR.GetComponent<PipaVerse.EmpinarComoJogador>(); var rzR = ecR != null ? typeof(PipaVerse.EmpinarComoJogador).GetMethod("RaizVisivel", F).Invoke(ecR, null) as Transform : null;
      if (rzR != null) { sb.AppendLine("   ROUPA EM REPOUSO (bind pose da peça, mesmo teste):"); sb.Append(RepousoRoupa(rzR)); }
      var conta = new Dictionary<string, int>(); foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) if (smr.sharedMesh != null && smr.name.StartsWith("WardrobeGear")) { var k = smr.sharedMesh.name; conta[k] = (conta.TryGetValue(k, out var c0) ? c0 : 0) + 1; }
      foreach (var kv in conta) if (kv.Key.Contains(windOndeMalha)) sb.AppendLine($"   a peça {kv.Key} está em {kv.Value} corpos carregados"); }
    sb.AppendLine($"   DESLOCAMENTO VISÍVEL pelo AxilaRoupa (vértice corrigido a > 2 cm do tronco): máx. {deslVisPior * 1000f:F1} mm; até {deslVisN} vértices visíveis com > 1 mm");
    sb.AppendLine($"   PELE (corpo, malhas sem WardrobeGear) por número de voltas, sem a costura: {peleQuadrosDentro} de {nPose} quadros com vértice dentro; pior profundidade {pelePiorTudo * 1000f:F1} mm");
    sb.AppendLine($"   ROUPA por número de voltas, sem a costura da axila (vértices de costura + 1 aresta fora): {totDentroV} de {totV} vértices-quadro dentro; pior profundidade {piorVoltas * 1000f:F1} mm");
    sb.AppendLine($"   BASE: a mesma criança empinando (pose de empinar aprovada), pior roupa braço×tronco = {piorBaseRoupa * 1000f:F1} mm"); sb.Append(pose);
    sb.AppendLine("-- eventos:"); sb.Append(ev);
    System.IO.File.WriteAllText(MED + rot + "_resumo.txt", sb.ToString());
    System.IO.File.WriteAllText(MED + rot + "_serie.csv", csv.ToString());
    recPipas.Dispose(); recEnr.Dispose();
  }

  static void Cartao(bool esconder) { typeof(PipaVerse.Jogo).GetField("revisaoFotos", F)?.SetValue(J, esconder); var hud = G(J, "hud"); if (hud != null) hud.GetType().GetField("EsconderInicio", F)?.SetValue(hud, esconder); }
  static void Passo() {
    if (Application.isPlaying && J != null) Cartao(true);   // a foto sem o cartão "Clique para jogar" do editor
    if (!Application.isPlaying) { EditorApplication.update -= Passo; PipaVerse.Pipa.AoEnroscar -= AoEnr; try { Fim(); } catch { } return; }
    double t = EditorApplication.timeSinceStartup - t0;
    try {
      float dt = Time.unscaledDeltaTime; if (pularDt) pularDt = false; else if (t > 5) { somaDt += dt; nDt++; if (dts.Count < 200000) dts.Add(dt); }
      if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) { log.AppendLine($"PARAR_MEMORIA em {t:F0}s: parei"); Fim(); return; }
      if (t - ultMem >= 5) { ultMem = t; float lv = LivreGB(); if (lv < minLivre) minLivre = lv; if (lv <= 6.5f) { log.AppendLine($"{t:F0}s memória livre {lv:F1} GB (≤ 6,5): gravei e parei"); Fim(); return; } }
      if (enrPendente.Count > 0) { List<string> ok = null; foreach (var kv in enrPendente) { var kk = (PipaVerse.Pipa)G(kv.Value.e, "kite"); var bb = G(kv.Value.e, "bot");
          if (kk != null && kk.state == PipaVerse.EstadoPipa.Voando && kk.lineLength > 15f && G(bb, "PipaNoFio") == null) {
            ev.AppendLine($"{t,6:F1}s VOLTOU A EMPINAR {kv.Key} pipa_id={kk.GetHashCode()} (todas) depois de {t - kv.Value.t:F0} s"); (ok ??= new List<string>()).Add(kv.Key); noAr[kv.Key] = (t, kv.Value.e); } }
        if (ok != null) foreach (var x in ok) enrPendente.Remove(x); }
      if (noAr.Count > 0) { List<string> caiu = null; foreach (var kv in noAr) { var kk = (PipaVerse.Pipa)G(kv.Value.e, "kite"); if (kk == null || kk.state != PipaVerse.EstadoPipa.Voando) (caiu ??= new List<string>()).Add(kv.Key); }
        if (caiu != null) foreach (var x in caiu) { double dur = t - noAr[x].t; if (!noArMax.ContainsKey(x) || dur > noArMax[x]) noArMax[x] = dur; noAr.Remove(x); } }
      // 25/11 (P07): varredura — quanto tempo cada criança da praça fica SEM a pipa no ar (máximo seguido)
      if (t - ultSemAr >= 1.0) { ultSemAr = t; foreach (var ex in praca) { var kx = (PipaVerse.Pipa)G(ex, "kite"); string nx = (string)G(ex, "nome"); var gx = (GameObject)G(ex, "go"); if (kx == null || nx == null || gx == null || (gx.transform.position - jog.Posicao).sqrMagnitude > 6400f) continue;   // o setor: 80 m em volta do jogador
          if (kx.state != PipaVerse.EstadoPipa.Voando) { if (!semArDesde.ContainsKey(nx)) semArDesde[nx] = t; double dd = t - semArDesde[nx]; if (!semArMax.ContainsKey(nx) || dd > semArMax[nx]) semArMax[nx] = dd; }
          else semArDesde.Remove(nx); } }
      // 25/11 (P07): FASES da criança vigiada (para decompor a volta): andando, esperarCeu, estado da pipa, linha, distância ao posto
      if (vigiar != null && t - ultFase >= 0.5) { ultFase = t; foreach (var ex in praca) if ((string)G(ex, "nome") == vigiar) {
          var bx = G(ex, "bot"); var kx = (PipaVerse.Pipa)G(ex, "kite"); var mx = G(ex, "movel"); var gx = (GameObject)G(ex, "go");
          float dp = Vector3.Distance(gx.transform.position, (Vector3)G(ex, "posto"));
          string fs = $"andando={G(mx, "Andando")} esperarCeu={G(bx, "esperarCeu")} pipa={kx.state} linha>15={(kx.lineLength > 15f)} correndo={G(ex, "correndo")} voltando={G(ex, "voltando")} levando={G(ex, "levando")}";
          if (fs != faseAnt) { faseAnt = fs; ev.AppendLine($"{t,6:F1}s FASE {vigiar}: {fs} a {dp:F1} m do posto"); } } }
      var pres = Presas(); int maco = Maco(pres, out var onde); if (maco > maiorMaco) { maiorMaco = maco; ondeMaco = onde; } if (pres.Count > maiorPresas) maiorPresas = pres.Count;
      if (t - ultAm >= 10 || (fase == 0 && t > 1)) {
        ultAm = t; if (fase == 0) { fase = 1; if (vigiar != null) foreach (var ev0 in praca) if ((string)G(ev0, "nome") == vigiar) { enrPendente[vigiar] = (t, ev0); ev.AppendLine($"{t,6:F1}s VIGIANDO {vigiar} (pipa_id={((PipaVerse.Pipa)G(ev0, "kite")).GetHashCode()})"); } }
        int npc = 0; foreach (var p in pres) if (p.owner != "Você") npc++;
        int voando = 0; foreach (var e in praca) if (((PipaVerse.Pipa)G(e, "kite")).state == PipaVerse.EstadoPipa.Voando) voando++;
        double msE = MsEnroscadas();
        var ord = new List<float>(dts.Count > 600 ? dts.GetRange(dts.Count - 600, 600) : dts); ord.Sort();
        float gb = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1073741824f; if (gb > picoGB) picoGB = gb;
        csv.AppendLine($"{gb:F2};{t:F0};{pres.Count};{npc};{maco};{totalEnr};{Soma("Soltas") + System.Math.Max(0, Soma("SoltasCaindo"))};{Soma("Desistencias")};{Soma("TiradasPorFora")};{Soma("DesviosDeFio")};{voando};{dt * 1000f:F1};{(ord.Count > 0 ? ord[(int)(ord.Count * 0.95f)] * 1000f : 0):F1};{msE:F3};{recPipas.LastValue / 1e6:F3}");
        System.IO.File.WriteAllText(MED + rot + "_serie.csv", csv.ToString());
      }
      // fotos de quem puxa a pipa do fio (depois): a 1ª e a 2ª puxada perto do jogador
      if (modoCru && rivalFoto != null && fase == 1) { var goC = (GameObject)G(rivalFoto, "go"); var ecC = goC.GetComponent<PipaVerse.EmpinarComoJogador>();
        var rzC = ecC != null ? typeof(PipaVerse.EmpinarComoJogador).GetMethod("RaizVisivel", F).Invoke(ecC, null) as Transform : null;
        if (ecC != null && ecC.enabled) { ecC.enabled = false; desligados.Add(ecC); }
        if (rzC != null) foreach (var pc in rzC.GetComponentsInChildren<PipaVerse.PoseCalculadaGenies>()) if (pc.enabled) { pc.enabled = false; desligados.Add(pc); } }
      if (modoBase) { if (rivalFoto != null && fase == 1) { var goB = (GameObject)G(rivalFoto, "go"); var rzB = typeof(PipaVerse.EmpinarComoJogador).GetMethod("RaizVisivel", F).Invoke(goB.GetComponent<PipaVerse.EmpinarComoJogador>(), null) as Transform; var axB = rzB != null ? Osso(rzB, "LeftArm") : null;
          if (zBase == 0 && t > 10) { zBase = 1; jog.Teleportar(goB.transform.position - goB.transform.right * 0.9f); rig.primeiraPessoa = true; }
          if (zBase == 2 && t > 15) { zBase = 3; jog.Teleportar(goB.transform.position + goB.transform.forward * 0.9f); }
          if (zBase >= 1) rig.primeiraPessoa = true;
          { var sp = rzB != null ? Osso(rzB, "Spine1") : null; Mirar(axB != null && zBase >= 1 && zBase < 5 ? axB.position : sp != null ? sp.position : goB.transform.position + Vector3.up * 0.8f); }
          if (zBase == 1 && t > 13) { zBase = 2; Foto("zoom_axila_LADO_" + G(rivalFoto, "nome")); }
          if (zBase == 3 && t > 18) { zBase = 4; Foto("zoom_axila_FRENTE_" + G(rivalFoto, "nome")); }
          // 25/11 (P04_PELE_BRACO): o mesmo NPC de frente e de costas a 3 m (conferir "braço de asa" antes × depois)
          // 25/11 (2ª): mesma câmera (1ª pessoa, campo de visão 45°) nas duas; ponto a 3 m sem outra criança nem cenário na frente;
          // antes de salvar confere a criança CERTA (o nome) ocupando ≥ 40% da altura do quadro
          if (zBase == 4 && t > 18.5) { zBase = 5; Ir3m(goB, 1f); }
          if (zBase == 5 && t > 20.5) { zBase = 6; Foto3m(goB, "frente_3m_" + G(rivalFoto, "nome")); Ir3m(goB, -1f); }
          if (zBase == 6 && t > 22.5) { zBase = 7; Foto3m(goB, "costas_3m_" + G(rivalFoto, "nome")); if (fovOrig > 0f) { rig.camera.fieldOfView = fovOrig; fovOrig = -1f; } }
          if (zBase >= 5 && zBase < 7) rig.camera.fieldOfView = 45f;
          MedirPose(rivalFoto, t); pularDt = true; } }
      else if (fotoPuxando == null && fotosPuxando < 2) {
        foreach (var e in praca) { var b = G(e, "bot"); var pux = G(b, "PuxandoDoFio"); if (pux is bool pb && pb) {
          var pn = (PipaVerse.Pipa)G(b, "PipaNoFio"); if (pn == null) continue; var go = (GameObject)G(e, "go");
          if ((go.transform.position - jog.Posicao).magnitude > 120f) continue;
          rivalFoto = e; fotoPuxando = "a"; tFoto = t; fotosPuxando++;
          if (modoFoto) { fotoPuxando = "fa"; distRig = rig.distancia; PontosFoto(go, pn); candFoto = 0; IrPontoFoto(go); log.AppendLine($"{t:F0}s {G(e, "nome")} puxando a pipa do fio; {candsFoto.Count} pontos de foto de lado (6–10 m) com a criança e o gancho no quadro e sem nada na frente"); break; }
          var dpz = pn.position - go.transform.position; dpz.y = 0; dpz = dpz.sqrMagnitude > 0.01f ? dpz.normalized : go.transform.forward;
          var lado = Vector3.Cross(Vector3.up, dpz); var ond = go.transform.position;
          foreach (var cand in new[] { go.transform.position + lado * 2.5f - dpz * 1.0f, go.transform.position - lado * 2.5f - dpz * 1.0f, go.transform.position - dpz * 3f }) {
            if (!Physics.Raycast(cand + Vector3.up * 3f, Vector3.down, out var hc, 6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
            var olhoC = hc.point + Vector3.up * 1.6f; var camC = olhoC + (olhoC - (go.transform.position + Vector3.up * 1.2f)).normalized * 2f;
            if (Physics.Linecast(camC, go.transform.position + Vector3.up * 1.2f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
            ond = hc.point + Vector3.up * 0.05f; break; }
          distRig = rig.distancia; rig.distancia = 2f; log.AppendLine($"foto de perto: jogador em {ond:F1}, {Vector3.Distance(ond, go.transform.position):F1} m da criança, câmera a 2 m");
          jog.Teleportar(ond); log.AppendLine($"{t:F0}s {G(e, "nome")} puxando a pipa do fio; jogador ao lado dele"); break; } }
      }
      if (fotoPuxando != null) {
        var b = G(rivalFoto, "bot"); var pn = (PipaVerse.Pipa)G(b, "PipaNoFio"); var go = (GameObject)G(rivalFoto, "go"); var k = (PipaVerse.Pipa)G(rivalFoto, "kite");
        if (fotoPuxando != "z1" && fotoPuxando != "z2" && fotoPuxando != "z3" && !(modoFoto && fotoPuxando.StartsWith("f"))) Mirar(pn != null ? Vector3.Lerp(go.transform.position + Vector3.up * 1.1f, pn.position, fotoPuxando == "b" ? 0.08f : 0.0f) : (k.InWorld ? k.position : go.transform.position + Vector3.up * 1.5f));
        string nm = (string)G(rivalFoto, "nome") + "_" + fotosPuxando;
        if (t < baseAte && k.state == PipaVerse.EstadoPipa.Voando) { emBase = true; MedirPose(rivalFoto, t); emBase = false; pularDt = true; }
        var pux2 = G(b, "PuxandoDoFio"); if (pux2 is bool pb2 && pb2) { ultPose = t; MedirPose(rivalFoto, t); pularDt = true; }
        if (modoFoto && fotoPuxando.StartsWith("f")) {
          var mao = MaoDe(go); rig.primeiraPessoa = true;
          if (candFoto < fovFoto.Count) rig.camera.fieldOfView = fovFoto[candFoto];
          if (pn != null) Mirar((go.transform.position + go.transform.position + Vector3.up * ALT_CRIANCA + pn.position * 2f) * 0.25f);
          if (fotoPuxando == "fa" && t - tFoto > 1.5) {
            string info = "pipa já saiu do fio";
            if (pn != null && Enquadra(go, mao, pn.position, out info)) { Foto("puxando_perto_" + nm + "_1"); log.AppendLine("   enquadramento: " + info); fotoPuxando = "fb"; tFoto2 = t; }
            else if (pn != null && candFoto + 1 < candsFoto.Count) { log.AppendLine("   ponto " + candFoto + " não enquadra (" + info + "): próximo"); candFoto++; IrPontoFoto(go); tFoto = t; }
            else { log.AppendLine("   nenhum ponto enquadrou a criança e a pipa presa (" + info + ")"); fotoPuxando = "fs"; } }
          else if (fotoPuxando == "fb" && t - tFoto2 > 2.5) {
            if (pn != null && Enquadra(go, mao, pn.position, out var info2)) { Foto("puxando_perto_" + nm + "_2"); log.AppendLine("   enquadramento: " + info2); }
            fotoPuxando = "fs"; }
          else if (fotoPuxando == "fs" && pn == null) { if (fovOrig > 0f) rig.camera.fieldOfView = fovOrig; Mirar(k.InWorld ? k.position : mao); Foto("soltou_" + nm); log.AppendLine($"   soltou do fio em {t:F1}s; pipa {k.state} em {k.position:F1}"); fotoPuxando = "c"; }
        }
        else if (fotoPuxando == "a" && t - tFoto > 1.5) { fotoPuxando = "b"; Foto("puxando_" + nm + "_1"); }
        else if (fotoPuxando == "b" && t - tFoto > 4.5) { fotoPuxando = "z1"; Foto("puxando_" + nm + "_2");
          var refZ = pn != null ? pn.position : (k.InWorld ? k.position : go.transform.position + go.transform.forward * 5f);
          var dz = refZ - go.transform.position; dz.y = 0; dz = dz.sqrMagnitude > 0.01f ? dz.normalized : go.transform.forward;
          var esq = -Vector3.Cross(Vector3.up, dz);   // lado esquerdo da criança (manga medida)
          jog.Teleportar(go.transform.position + esq * 0.9f + Vector3.up * 0.02f); rig.primeiraPessoa = true;
          log.AppendLine($"zoom: jogador a {Vector3.Distance(jog.Posicao, go.transform.position):F2} m da criança, primeira pessoa"); }
        // zoom (CLAUDE.md: olhar cada junta): axila/ombro e punho/cotovelo do lado de fora, a ~2 m, ainda puxando
        else if (fotoPuxando == "z1" || fotoPuxando == "z2" || fotoPuxando == "z3") {
          rig.primeiraPessoa = true;
          var rz = typeof(PipaVerse.EmpinarComoJogador).GetMethod("RaizVisivel", F).Invoke(go.GetComponent<PipaVerse.EmpinarComoJogador>(), null) as Transform;
          var alvoZ = rz != null ? Osso(rz, fotoPuxando == "z3" ? "LeftHand" : "LeftArm") : null;
          if (alvoZ != null) Mirar(alvoZ.position);
          if (fotoPuxando == "z1" && t - tFoto > 5.5) { fotoPuxando = "z2"; Foto("zoom_axila_" + nm); }
          else if (fotoPuxando == "z2" && t - tFoto > 6.5) { fotoPuxando = "z3"; }
          else if (fotoPuxando == "z3" && t - tFoto > 7.5) { fotoPuxando = "c"; Foto("zoom_punho_cotovelo_" + nm); rig.primeiraPessoa = false; rig.distancia = 2f; }
        }
        else if (fotoPuxando == "c" && pn == null && k.state == PipaVerse.EstadoPipa.Voando && k.lineLength > 15f) { fotoPuxando = "d"; tFoto = t; }
        else if (fotoPuxando == "d" && t - tFoto > 2) { if (distRig > 0f) { rig.distancia = distRig; distRig = -1f; } baseAte = t + 12; Foto("voltou_" + nm); ev.AppendLine($"{t,6:F1}s VOLTOU A EMPINAR {G(rivalFoto, "nome")} pipa_id={k.GetHashCode()} estado={k.state} linha={k.lineLength:F1} presas_no_fio={PipaVerse.PipasEnroscadas.Quantas}"); fotoPuxando = null; }
        else if (t - tFoto > 90) { log.AppendLine("foto da volta não saiu em 90 s"); fotoPuxando = null; }
      }
      if (fase == 1 && t > dur) {
        fase = 2; tFoto = t;
        // o maço (antes) ou o ponto do fio em que mais prendeu (depois), como o jogador vê
        var alvoF = maiorMaco > 0 ? ondeMaco : ponto + Vector3.up * 8f;
        var ond = PontoDaRua(alvoF, null, alvoF, 6f, 22f, 50f);
        jog.Teleportar(ond); log.AppendLine($"fim: jogador na rua embaixo do {(maiorMaco > 0 ? "maior maço" : "ponto")} {alvoF:F1}; presas agora {pres.Count}");
      }
      if (fase == 2) { Mirar(maiorMaco > 0 ? ondeMaco : ponto + Vector3.up * 8f); if (t - tFoto > 3) { fase = 3; Foto("fio_fim"); tFoto = t; } }
      if (fase == 3 && t - tFoto > 1.5) { fase = 4; Fim(); }
    } catch (System.Exception x) { System.IO.File.WriteAllText(MED + rot + "_erro.txt", x.ToString()); EditorApplication.update -= Passo; PipaVerse.Pipa.AoEnroscar -= AoEnr; }
  }

  // ======================================================================== enquadramento (foto do Eduardo: da rua, olhando o fio de baixo)
  /// Ponto no chão da RUA/calçada a rMin–rMax m (horizontal) de <centro>, de onde se vê <alvo> (e <tambem>) sem nada na frente,
  /// com o olhar subindo ~50° (como a foto dele). Sem rua livre, o melhor chão livre.
  static Vector3 PontoDaRua(Vector3 alvo, Vector3? tambem, Vector3 centro, float rMin, float rMax, float elAlvo = 50f) {
    float ySolo = Physics.Raycast(centro + Vector3.up * 2f, Vector3.down, out var hs, 80f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? hs.point.y : centro.y;
    Vector3 melhor = jog.Posicao; float nota = -1e9f; string chao = "-";
    for (int a = 0; a < 24; a++) for (int k = 0; k < 4; k++) {
      float r = Mathf.Lerp(rMin, rMax, k / 3f), ang = a * 15f * Mathf.Deg2Rad;
      var c = new Vector3(centro.x + Mathf.Cos(ang) * r, 0, centro.z + Mathf.Sin(ang) * r);
      if (!Physics.Raycast(c + Vector3.up * 60f, Vector3.down, out var h, 120f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      if (h.normal.y < 0.85f || Mathf.Abs(h.point.y - ySolo) > 1.2f) continue;   // mesmo nível (nada de laje/telhado)
      var olho = h.point + Vector3.up * 1.6f;
      if (Physics.Linecast(olho, alvo, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      if (tambem.HasValue && Physics.Linecast(olho, tambem.Value, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      { var tr0 = alvo - olho; tr0.y = 0; var cam0 = olho - tr0.normalized * 4f + Vector3.up * 1.5f; if (Physics.Linecast(cam0, tambem ?? alvo, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue; }
      var tras = alvo - olho; tras.y = 0; tras = -tras.normalized;
      if (Physics.Linecast(olho, olho + tras * 6f + Vector3.up * 1.5f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      if (Physics.CheckSphere(olho + tras * 4f + Vector3.up * 1f, 0.6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      var nm = h.collider.name.ToLowerInvariant();
      bool rua = nm.Contains("asfalt") || nm.Contains("rua") || nm.Contains("estrada") || nm.Contains("calcad") || nm.Contains("viaria") || nm.Contains("faixa");
      var dv = alvo - olho; float el = Mathf.Atan2(dv.y, new Vector2(dv.x, dv.z).magnitude) * Mathf.Rad2Deg;
      float n = (rua ? 100f : 0f) - Mathf.Abs(el - elAlvo);
      if (n > nota) { nota = n; melhor = h.point + Vector3.up * 0.05f; chao = h.collider.name + $" olhar {el:F0}°"; }
    }
    log.AppendLine($"ponto da rua p/ foto: {melhor:F1} chão={chao} (nota {nota:F0})");
    return melhor;
  }

  // ======================================================================== pose de quem puxa (LEI do CLAUDE.md: nada torcido, nada dentro de nada)
  static readonly Dictionary<string, Vector2> LIM = new Dictionary<string, Vector2> {   // = LIMITES de tools/animacao/biomecanica.py
    { "ombro_flex", new Vector2(-55, 180) }, { "ombro_abd", new Vector2(-30, 180) }, { "cotovelo_flex", new Vector2(0, 145) },
    { "punho", new Vector2(-80, 80) }, { "torcao_twist", new Vector2(-36, 36) } };
  static Transform Osso(Transform raiz, string nome) {
    foreach (var tr in raiz.GetComponentsInChildren<Transform>()) if (tr.name == nome || tr.name.EndsWith(":" + nome) || tr.name.EndsWith("_" + nome)) return tr;
    return null;
  }
  static void Junta(string lado, string nome, float v, StringBuilder linha, ref bool fora) {
    var l = LIM[nome]; string k = nome + "_" + lado;
    if (!piorJunta.TryGetValue(k, out var p) || Mathf.Abs(v) > Mathf.Abs(p)) piorJunta[k] = v;
    bool f = v < l.x - 0.5f || v > l.y + 0.5f; if (f) fora = true;
    linha.Append($" {k}={v:F0}{(f ? "(FORA)" : "")}");
  }
  static void MedirPose(object e, double t) {
    var go = (GameObject)G(e, "go"); var ecj = go.GetComponent<PipaVerse.EmpinarComoJogador>();
    var raiz = ecj != null ? (Transform)typeof(PipaVerse.EmpinarComoJogador).GetMethod("RaizVisivel", F).Invoke(ecj, null) : null;
    if (raiz == null) { pose.AppendLine($"  {t:F1}s sem corpo visível (Genies não montado): pose não medida"); return; }
    var perto = (bool)typeof(PipaVerse.EmpinarComoJogador).GetMethod("Perto", F).Invoke(ecj, null);
    if (!perto && !modoCru) { pose.AppendLine($"  {t:F1}s longe/fora da tela (pose calculada desligada): não medida"); return; }
    var mdl = G(G(e, "bot"), "model"); string clipeA = mdl != null ? G(mdl, "Animacao") as string : "?";
    { string nmC = G(e, "nome") as string ?? "?"; if (corposLog.Add(nmC)) { var cs = new List<string>(); foreach (var sk in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) if (sk.sharedMesh != null && !sk.name.StartsWith("WardrobeGear") && sk.sharedMesh.name.Contains("_6")) cs.Add(sk.sharedMesh.name);
        pose.AppendLine($"  CORPO {nmC}: {string.Join(", ", cs)}"); } }
    var ln = new StringBuilder($"  {t:F1}s clipe={clipeA} peso_pose={(ecj.enabled ? ecj.PosePeso : 0f):F2}"); bool fora = false; nPose++;
    var hips = Osso(raiz, "Hips"); var neck = Osso(raiz, "Neck"); var ra = Osso(raiz, "RightArm"); var la = Osso(raiz, "LeftArm");
    if (hips == null || neck == null || ra == null || la == null) { pose.AppendLine("  ossos não achados"); return; }
    var up = (neck.position - hips.position).normalized; var right = ra.position - la.position; right = (right - up * Vector3.Dot(right, up)).normalized;
    var fwd = Vector3.Cross(right, up).normalized; if (Vector3.Dot(fwd, go.transform.forward) < 0) fwd = -fwd;
    foreach (var lado in new[] { "Right", "Left" }) {
      var arm = Osso(raiz, lado + "Arm"); var fa = Osso(raiz, lado + "ForeArm"); var hand = Osso(raiz, lado + "Hand"); var mid = Osso(raiz, lado + "HandMiddle1");
      if (arm == null || fa == null || hand == null) continue;
      var sup = (fa.position - arm.position).normalized; var ant = (hand.position - fa.position).normalized;
      float sideS = lado == "Right" ? 1f : -1f;
      float flexO = Mathf.Atan2(Vector3.Dot(sup, fwd), -Vector3.Dot(sup, up)) * Mathf.Rad2Deg; Junta(lado, "ombro_flex", flexO, ln, ref fora);
      if (lado == "Left" && flexO > 25f && flexO > braçoAlto + 3f && rig.primeiraPessoa && fotosErguido < 3) { braçoAlto = flexO; fotosErguido++; Foto($"zoom_axila_BRACO_ALTO_{flexO:F0}graus_" + G(e, "nome")); }
      // abd = asin(braço · lado de fora), a MESMA definição de tools/animacao/biomecanica.py (_asin(a.dot(outc))). Até 25/11 era
      // atan2 no plano frontal: com o braço erguido acima da cabeça (flex ≈ 115°) o ângulo dava a volta em ±180° (+177 ↔ −177 = 6° de
      // diferença real) e −177 saía "(FORA)" do limite −30…180 sem nenhuma junta fora (Samuel, BASE9, vaga B14, ombro DIREITO).
      Junta(lado, "ombro_abd", Mathf.Asin(Mathf.Clamp(Vector3.Dot(sup, right) * sideS, -1f, 1f)) * Mathf.Rad2Deg, ln, ref fora);
      Junta(lado, "cotovelo_flex", Vector3.Angle(sup, ant), ln, ref fora);
      if (mid != null) Junta(lado, "punho", Vector3.Angle(ant, (mid.position - hand.position).normalized), ln, ref fora);
    }
    // torção nos ossos *Twist*: giro em volta do próprio eixo em relação à pose de ligação (bindpose) da malha
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!smr.enabled || smr.sharedMesh == null) continue; var bs = smr.bones; var bp = smr.sharedMesh.bindposes;
      bool algum = false;
      for (int i = 0; i < bs.Length && i < bp.Length; i++) {
        var b = bs[i]; if (b == null || !b.name.Contains("Twist") || b.parent == null) continue;
        int pi = System.Array.IndexOf(bs, b.parent); if (pi < 0) continue;
        var restLocal = (bp[pi] * bp[i].inverse).rotation;                         // pai⁻¹ × osso, no repouso
        var d = Quaternion.Inverse(restLocal) * b.localRotation;
        var eixo = b.childCount > 0 ? b.GetChild(0).localPosition.normalized : Vector3.right;
        d.ToAngleAxis(out float ang, out var ax); if (ang > 180f) ang -= 360f;
        float tw = ang * Vector3.Dot(ax.normalized, eixo);
        Junta(b.name.Contains("Left") ? "Left" : "Right", "torcao_twist", tw, ln, ref fora); algum = true;
      }
      if (algum) break;   // uma malha com os ossos Twist basta: os ossos são os mesmos
    }
    // malha: braço × tronco e mão × carretel (vértice mais perto + normal; dentro = do lado de dentro da superfície)
    float bt = BracoNoTronco(raiz), mc = MaoNoCarretel(go, raiz);
    int nDv; float dv = DeslocVisivel(raiz, out nDv); if (dv > deslVisPior) deslVisPior = dv; deslVisN = Mathf.Max(deslVisN, nDv);
    float bv = BracoNoTroncoVoltas(raiz, !emBase && nPose == 1); if (!emBase && bv > piorVoltas) piorVoltas = bv; if (!emBase) { if (pelePiorQ > pelePiorTudo) pelePiorTudo = pelePiorQ; if (peleDentroQ > 0) peleQuadrosDentro++; } if (!emBase) { totDentroV += windDentro; totV += windTotal; }
    if (emBase) { if (bt > piorBaseRoupa) piorBaseRoupa = bt; pose.AppendLine($"  BASE (empinando, pose aprovada) {t:F1}s braço_dentro_tronco={bt * 1000f:F1}mm ({piorOnde}) pele×pele={piorPele * 1000f:F1}mm"); nPose--; return; }
    if (bt > piorBracoTronco) piorBracoTronco = bt; if (mc > piorMaoCarretel) piorMaoCarretel = mc;
    if (piorPele > piorPeleTudo) piorPeleTudo = piorPele;
    ln.Append($" | braço_dentro_tronco={bt * 1000f:F1}mm ({piorOnde}) pele×pele={piorPele * 1000f:F1}mm mão_dentro_carretel={mc * 1000f:F1}mm | VOLTAS sem costura: {windDentro}/{windTotal} vértices dentro, prof {bv * 1000f:F1}mm ({windOnde}) | PELE voltas: {peleDentroQ} dentro, prof {pelePiorQ * 1000f:F1}mm | DESLOC visível {dv * 1000f:F1}mm ({nDv} v)");
    if (bt > 0.008f || mc > 0.008f) fora = true;
    if (fora) nPoseFora++;
    pose.AppendLine(ln.ToString());
  }

  static bool Tronco(string n) => n.Contains("Spine") || n.Contains("Hips") || n.Contains("Chest") || n.Contains("Neck");
  static bool Braco(string n) => (n.Contains("Arm") || n.Contains("Hand")) && !n.Contains("Shoulder");
  static Mesh tmp;
  /// Vértices da malha visível no mundo, separados pelo osso de maior peso. BakeMesh(false) já devolve sem a escala (T26, 22/11):
  /// leva ao mundo com posição e rotação, sem escala.
  static void Vertices(Transform raiz, System.Func<string, bool> filtro, List<Vector3> pos, List<Vector3> nor) {
    if (tmp == null) tmp = new Mesh();
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
      smr.BakeMesh(tmp, false); var v = tmp.vertices; var n = tmp.normals; var bw = smr.sharedMesh.boneWeights; var bs = smr.bones;
      var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
      for (int i = 0; i < v.Length && i < bw.Length; i++) { var b = bs[bw[i].boneIndex0]; if (b == null || !filtro(b.name)) continue; pos.Add(m.MultiplyPoint3x4(v[i])); nor.Add(m.MultiplyVector(n.Length > i ? n[i] : Vector3.up).normalized); }
    }
  }
  /// Maior profundidade (m) de um ponto de <a> do lado de dentro da superfície <b> (vizinho mais perto em grade de 4 cm, a até 4 cm).
  static Vector3 piorNormal, folgaNormal; static Vector3 pegadaAjuste; static float pegadaProf, folgaQ, folgaMin = float.MaxValue; static int pegadaQuadros;
  static float Dentro(List<Vector3> a, List<Vector3> b, List<Vector3> bn) {
    var grade = new Dictionary<Vector3Int, List<int>>(); const float C = 0.04f;
    for (int i = 0; i < b.Count; i++) { var k = Vector3Int.FloorToInt(b[i] / C); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(i); }
    float pior = 0f; piorIdx = -1; folgaQ = float.MaxValue;
    for (int i = 0; i < a.Count; i += 2) {
      var k = Vector3Int.FloorToInt(a[i] / C); int bi = -1; float bd = C * C;
      for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
        if (grade.TryGetValue(k + new Vector3Int(x, y, z), out var l)) foreach (int j in l) { float d = (a[i] - b[j]).sqrMagnitude; if (d < bd) { bd = d; bi = j; } }
      if (bi < 0) continue;
      float prof = -Vector3.Dot(a[i] - b[bi], bn[bi]); if (prof > pior) { pior = prof; piorIdx = i; piorNormal = bn[bi]; }
      if (-prof < folgaQ) { folgaQ = -prof; folgaNormal = bn[bi]; }
    }
    return pior;
  }
  static int piorIdx; static float piorVoltas; static long totDentroV, totV; static float braçoAlto; static int fotosErguido; static string piorOnde = ""; static float piorPele, piorPeleTudo;
  /// Camada com camada: cada malha (pele, camiseta, moletom...) é medida contra ela mesma (braço da camiseta × tronco da camiseta),
  /// porque a roupa fica POR CIMA da pele por construção: a pele do braço "dentro" da camiseta do tronco não é membro dentro do corpo.
  static float BracoNoTronco(Transform raiz) {
    float pior = 0f; piorOnde = ""; piorPele = 0f;
    var ra0 = Osso(raiz, "RightArm"); var la0 = Osso(raiz, "LeftArm");
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
      if (tmp == null) tmp = new Mesh(); smr.BakeMesh(tmp, false); var v = tmp.vertices; var n = tmp.normals; var bw = smr.sharedMesh.boneWeights; var bs = smr.bones;
      var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
      var ap = new List<Vector3>(); var tp = new List<Vector3>(); var tn = new List<Vector3>(); var apOsso = new List<string>();
      for (int i = 0; i < v.Length && i < bw.Length; i++) { var b = bs[bw[i].boneIndex0]; if (b == null) continue; var w = m.MultiplyPoint3x4(v[i]);
        if (Braco(b.name)) { if ((ra0 != null && (w - ra0.position).sqrMagnitude < 0.0064f) || (la0 != null && (w - la0.position).sqrMagnitude < 0.0064f)) continue; ap.Add(w); apOsso.Add(b.name); }
        else if (Tronco(b.name)) { tp.Add(w); tn.Add(m.MultiplyVector(n.Length > i ? n[i] : Vector3.up).normalized); } }
      float d = Dentro(ap, tp, tn); if (d > pior) { pior = d; var lado = piorIdx >= 0 && apOsso[piorIdx].Contains("Left") ? "Left" : "Right"; var om = Osso(raiz, lado + "Arm"); var co = Osso(raiz, lado + "ForeArm");
        piorOnde = piorIdx >= 0 ? $"{smr.name} osso={apOsso[piorIdx]} a {(om != null ? Vector3.Distance(ap[piorIdx], om.position) * 100f : -1f):F0} cm do ombro, {(co != null ? Vector3.Distance(ap[piorIdx], co.position) * 100f : -1f):F0} cm do cotovelo" : smr.name; }
      if (!smr.name.StartsWith("WardrobeGear") && d > piorPele) piorPele = d;
    }
    return pior;
  }
  static float BracoNoTroncoTudoJunto(Transform raiz) {
    var ap = new List<Vector3>(); var an = new List<Vector3>(); var tp = new List<Vector3>(); var tn = new List<Vector3>();
    Vertices(raiz, Braco, ap, an); Vertices(raiz, Tronco, tp, tn);
    // a costura da axila (pele contínua braço–tronco) não conta: fora os pontos a menos de 8 cm da junta do ombro
    var ra = Osso(raiz, "RightArm"); var la = Osso(raiz, "LeftArm");
    for (int i = ap.Count - 1; i >= 0; i--) if ((ra != null && (ap[i] - ra.position).sqrMagnitude < 0.0064f) || (la != null && (ap[i] - la.position).sqrMagnitude < 0.0064f)) { ap.RemoveAt(i); an.RemoveAt(i); }
    return Dentro(ap, tp, tn);
  }
  static float MaoNoCarretel(GameObject go, Transform raiz) {
    var car = go.GetComponent<PipaVerse.CarretelNaMao>(); if (car == null) return 0f;
    var piv = (Transform)G(car, "piv"); if (piv == null || !piv.gameObject.activeInHierarchy) return 0f;
    var cp = new List<Vector3>(); var cn = new List<Vector3>();
    foreach (var mf in piv.GetComponentsInChildren<MeshFilter>()) { var me = mf.sharedMesh; if (me == null || !me.isReadable) continue; var v = me.vertices; var n = me.normals; var m = mf.transform.localToWorldMatrix;
      for (int i = 0; i < v.Length; i++) { cp.Add(m.MultiplyPoint3x4(v[i])); cn.Add(m.MultiplyVector(n.Length > i ? n[i] : Vector3.up).normalized); } }
    var hp = new List<Vector3>(); var hn = new List<Vector3>();
    Vertices(raiz, n => n.Contains("Hand"), hp, hn); float pr = Dentro(hp, cp, cn);
    // 25/11 (P04_PELE_BRACO_3): folga com sinal do vértice da mão mais perto da superfície do carretel (− = dentro). O AJUSTE leva
    // esse vértice a 3 mm FORA (alvo 2–4 mm): o carretel anda −n·(0,003 − folga) — afasta se está dentro/encostado, aproxima se longe.
    // Em unidades locais do piv (escala junto com a criança). Pior quadro = a menor folga.
    if (folgaQ < float.MaxValue) { pegadaQuadros++; if (folgaQ < folgaMin) { folgaMin = folgaQ; pegadaProf = Mathf.Max(0f, -folgaQ); pegadaAjuste = piv.InverseTransformVector(-folgaNormal * (0.003f - folgaQ)); } }
    return pr;
  }

  // ======================================================================== roupa: dentro/fora por NÚMERO DE VOLTAS (winding), sem a costura
  /// Para cada malha (pele e cada peça de roupa): braço × tronco da MESMA malha. Fora da conta: a costura da axila (vértices do braço
  /// que dividem triângulo com vértice do tronco) e os vizinhos de 1 aresta. Dentro = número de voltas generalizado da superfície do
  /// tronco (triângulos a até 15 cm) > 0,5; profundidade = distância até o vértice do tronco mais perto. Devolve a maior profundidade.
  static int diagCont; static float pelePiorQ, pelePiorTudo; static int peleDentroQ, peleQuadrosDentro; static bool peleObjGravado; static int windDentro, windTotal; static string windOnde = "", windOndeMalha = "§";
  /// REPOUSO: o mesmo teste (voltas, sem a costura) na malha da peça em bind pose (sharedMesh.vertices), para saber se o defeito é
  /// da roupa (já dentro em repouso) ou da pose. Devolve "peça: N dentro, prof X mm, índices ..." por peça.
  static string RepousoRoupa(Transform raiz) {
    var sb = new StringBuilder();
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
      var me = smr.sharedMesh; var v = me.vertices; var bw = me.boneWeights; var bs = smr.bones; var tri = me.triangles;
      int nv = Mathf.Min(v.Length, bw.Length); var cls = new byte[nv];
      for (int i = 0; i < nv; i++) { var b = bs[bw[i].boneIndex0]; if (b == null) continue; cls[i] = Braco(b.name) ? (byte)1 : Tronco(b.name) ? (byte)2 : (byte)0; }
      var idx = new List<int>(); float prof = Voltas(v, cls, tri, nv, idx);
      sb.AppendLine($"   {smr.name} (malha {me.name}, {nv} vértices): {idx.Count} dentro em REPOUSO, prof {prof * 1000f:F1} mm{(idx.Count > 0 ? ", índices " + string.Join(",", idx.GetRange(0, Mathf.Min(20, idx.Count))) : "")}");
    }
    return sb.ToString();
  }
  /// Núcleo: vértices do braço (sem costura + 1 aresta) dentro da superfície do tronco da MESMA malha (número de voltas > 0,5).
  static float Voltas(Vector3[] w, byte[] cls, int[] tri, int nv, List<int> dentro) {
    var costura = new bool[nv];
    for (int t = 0; t + 2 < tri.Length; t += 3) { int a = tri[t], b = tri[t + 1], c = tri[t + 2]; if (a >= nv || b >= nv || c >= nv) continue;
      bool temB = cls[a] == 1 || cls[b] == 1 || cls[c] == 1, temT = cls[a] == 2 || cls[b] == 2 || cls[c] == 2; if (temB && temT) { costura[a] = costura[b] = costura[c] = true; } }
    var viz = (bool[])costura.Clone();
    for (int t = 0; t + 2 < tri.Length; t += 3) { int a = tri[t], b = tri[t + 1], c = tri[t + 2]; if (a >= nv || b >= nv || c >= nv) continue; if (costura[a] || costura[b] || costura[c]) { viz[a] = viz[b] = viz[c] = true; } }
    var grade = new Dictionary<Vector3Int, List<int>>(); const float C = 0.15f; var tv = new List<Vector3>();
    for (int t = 0; t + 2 < tri.Length; t += 3) { int a = tri[t], b = tri[t + 1], c = tri[t + 2]; if (a >= nv || b >= nv || c >= nv) continue;
      if (cls[a] != 2 || cls[b] != 2 || cls[c] != 2) continue; var k = Vector3Int.FloorToInt((w[a] + w[b] + w[c]) / 3f / C); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(t); }
    for (int i = 0; i < nv; i++) if (cls[i] == 2) tv.Add(w[i]);
    float pior = 0f;
    for (int i = 0; i < nv; i++) {
      if (cls[i] != 1 || viz[i]) continue; var p = w[i]; var k = Vector3Int.FloorToInt(p / C); double wn = 0; bool perto = false;
      for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
        if (grade.TryGetValue(k + new Vector3Int(x, y, z), out var l)) { perto = true; foreach (int t in l) wn += AnguloSolido(w[tri[t]] - p, w[tri[t + 1]] - p, w[tri[t + 2]] - p); }
      if (!perto || System.Math.Abs(wn / (4.0 * System.Math.PI)) <= 0.5) continue;
      float dmin = float.MaxValue; foreach (var q in tv) { float d = (q - p).sqrMagnitude; if (d < dmin) dmin = d; }
      dentro?.Add(i); dmin = Mathf.Sqrt(dmin); if (dmin > pior) pior = dmin;
    }
    return pior;
  }
  static float BracoNoTroncoVoltas(Transform raiz, bool gravarObj) {
    float pior = 0f; windDentro = 0; windTotal = 0; windOnde = ""; pelePiorQ = 0f; peleDentroQ = 0;
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
      if (tmp == null) tmp = new Mesh(); smr.BakeMesh(tmp, false); var v = tmp.vertices; var bw = smr.sharedMesh.boneWeights; var bs = smr.bones; var tri = smr.sharedMesh.triangles;
      var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
      int nv = Mathf.Min(v.Length, bw.Length); var cls = new byte[nv]; var w = new Vector3[nv];   // 1 braço, 2 tronco
      for (int i = 0; i < nv; i++) { w[i] = m.MultiplyPoint3x4(v[i]); var b = bs[bw[i].boneIndex0]; if (b == null) continue; cls[i] = Braco(b.name) ? (byte)1 : Tronco(b.name) ? (byte)2 : (byte)0; }
      // costura: braço que divide triângulo com tronco + vizinhos de 1 aresta
      var costura = new bool[nv];
      for (int t = 0; t + 2 < tri.Length; t += 3) { int a = tri[t], b = tri[t + 1], c = tri[t + 2]; if (a >= nv || b >= nv || c >= nv) continue;
        bool temB = cls[a] == 1 || cls[b] == 1 || cls[c] == 1, temT = cls[a] == 2 || cls[b] == 2 || cls[c] == 2; if (temB && temT) { costura[a] = costura[b] = costura[c] = true; } }
      var viz = (bool[])costura.Clone();
      for (int t = 0; t + 2 < tri.Length; t += 3) { int a = tri[t], b = tri[t + 1], c = tri[t + 2]; if (a >= nv || b >= nv || c >= nv) continue;
        if (costura[a] || costura[b] || costura[c]) { viz[a] = viz[b] = viz[c] = true; } }
      // triângulos do tronco numa grade de 15 cm
      var grade = new Dictionary<Vector3Int, List<int>>(); const float C = 0.15f; var tvert = new List<Vector3>();
      for (int t = 0; t + 2 < tri.Length; t += 3) { int a = tri[t], b = tri[t + 1], c = tri[t + 2]; if (a >= nv || b >= nv || c >= nv) continue;
        if (cls[a] != 2 || cls[b] != 2 || cls[c] != 2) continue; var k = Vector3Int.FloorToInt((w[a] + w[b] + w[c]) / 3f / C); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(t); }
      for (int i = 0; i < nv; i++) if (cls[i] == 2) tvert.Add(w[i]);
      float piorM = 0f; int dentroM = 0;
      for (int i = 0; i < nv; i++) {
        if (cls[i] != 1 || viz[i]) continue; windTotal++;
        var p = w[i]; var k = Vector3Int.FloorToInt(p / C); double wn = 0; bool perto = false;
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
          if (grade.TryGetValue(k + new Vector3Int(x, y, z), out var l)) { perto = true; foreach (int t in l) wn += AnguloSolido(w[tri[t]] - p, w[tri[t + 1]] - p, w[tri[t + 2]] - p); }
        if (!perto) continue;
        wn /= 4.0 * System.Math.PI;
        if (System.Math.Abs(wn) <= 0.5) continue;
        float dmin = float.MaxValue; foreach (var q in tvert) { float d = (q - p).sqrMagnitude; if (d < dmin) dmin = d; } dmin = Mathf.Sqrt(dmin);
        dentroM++; if (dmin > piorM) piorM = dmin;
      }
      windDentro += dentroM;
      if (!smr.name.StartsWith("WardrobeGear")) { if (piorM > pelePiorQ) pelePiorQ = piorM; peleDentroQ += dentroM;
        if (dentroM > 0 && !peleObjGravado) { peleObjGravado = true; var sbo = new StringBuilder(); var ciO = System.Globalization.CultureInfo.InvariantCulture;
          for (int i = 0; i < nv; i++) sbo.AppendLine($"v {w[i].x.ToString(ciO)} {w[i].y.ToString(ciO)} {w[i].z.ToString(ciO)}");
          for (int q = 0; q + 2 < tri.Length; q += 3) sbo.AppendLine($"f {tri[q] + 1} {tri[q + 1] + 1} {tri[q + 2] + 1}");
          System.IO.File.WriteAllText(MED + rot + "_PELE_" + smr.name + "_quadro.obj", sbo.ToString()); } }
      if (dentroM > 0 && !emBase && (diagCont < 12 || !smr.name.StartsWith("WardrobeGear"))) { diagCont++;
        var la = Osso(raiz, "LeftArm"); var lf = Osso(raiz, "LeftForeArm"); float giro = 0f;
        if (la != null) { int bi = System.Array.IndexOf(bs, la); var bpL = smr.sharedMesh.bindposes; if (bi >= 0 && bi < bpL.Length && la.parent != null) { int pi = System.Array.IndexOf(bs, la.parent);
            if (pi >= 0) { var rest = (bpL[pi] * bpL[bi].inverse).rotation; var d = Quaternion.Inverse(rest) * la.localRotation; var eixoB = lf != null ? la.InverseTransformDirection((lf.position - la.position).normalized) : Vector3.right;
              d.ToAngleAxis(out float ang, out var ax); if (ang > 180f) ang -= 360f; giro = ang * Vector3.Dot(ax.normalized, eixoB.normalized); } } }
        var sbD = new StringBuilder($"DIAG {smr.name} (malha {smr.sharedMesh.name}) giro_do_braço_esq={giro:F0}° | ");
        int cont = 0; for (int i = 0; i < nv && cont < 6; i++) { if (cls[i] != 1 || viz[i]) continue; var p = w[i]; double wn = 0; var kk = Vector3Int.FloorToInt(p / C);
          for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (grade.TryGetValue(kk + new Vector3Int(x, y, z), out var l)) foreach (int tt in l) wn += AnguloSolido(w[tri[tt]] - p, w[tri[tt + 1]] - p, w[tri[tt + 2]] - p);
          if (System.Math.Abs(wn / (4.0 * System.Math.PI)) <= 0.5) continue; var b4 = bw[i]; cont++;
          sbD.Append($"v{i}: {bs[b4.boneIndex0]?.name}={b4.weight0:F2} {bs[b4.boneIndex1]?.name}={b4.weight1:F2} {bs[b4.boneIndex2]?.name}={b4.weight2:F2} {bs[b4.boneIndex3]?.name}={b4.weight3:F2}; "); }
        pose.AppendLine("  " + sbD); }
      if (piorM > pior) { pior = piorM; windOnde = smr.name; windOndeMalha = smr.sharedMesh.name; }
      // 25/11 (P07 → P11): grava o .obj do PIOR quadro de cada peça (maior profundidade), com a pele do mesmo quadro (abaixo)
      if (smr.name.StartsWith("WardrobeGear") && piorM > 0f && (!piorObjPeca.TryGetValue(smr.name, out var pAnt) || piorM > pAnt)) {
        piorObjPeca[smr.name] = piorM; piorNovo.Add(smr.name); var ciP = System.Globalization.CultureInfo.InvariantCulture; var sbP = new StringBuilder();
        sbP.AppendLine($"# {rot} {smr.name} malha {smr.sharedMesh.name} t={EditorApplication.timeSinceStartup - t0:F1}s prof={piorM * 1000f:F1}mm dentro={dentroM}");
        for (int i = 0; i < nv; i++) sbP.AppendLine($"v {w[i].x.ToString(ciP)} {w[i].y.ToString(ciP)} {w[i].z.ToString(ciP)}");
        for (int q = 0; q + 2 < tri.Length; q += 3) sbP.AppendLine($"f {tri[q] + 1} {tri[q + 1] + 1} {tri[q + 2] + 1}");
        System.IO.File.WriteAllText(MED + rot + "_PIOR_" + smr.name + "_quadro.obj", sbP.ToString()); }
      if (gravarObj && smr.name.StartsWith("WardrobeGear")) {
        var sb = new StringBuilder(); for (int i = 0; i < nv; i++) sb.AppendLine($"v {w[i].x.ToString(System.Globalization.CultureInfo.InvariantCulture)} {w[i].y.ToString(System.Globalization.CultureInfo.InvariantCulture)} {w[i].z.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        for (int t = 0; t + 2 < tri.Length; t += 3) sb.AppendLine($"f {tri[t] + 1} {tri[t + 1] + 1} {tri[t + 2] + 1}");
        System.IO.File.WriteAllText(MED + rot + "_" + smr.name + "_quadro.obj", sb.ToString());
      }
    }
    if (piorNovo.Count > 0) {
      foreach (var sk in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
        if (!sk.enabled || !sk.gameObject.activeInHierarchy || sk.sharedMesh == null || sk.name.StartsWith("WardrobeGear")) continue;
        if (tmp == null) tmp = new Mesh(); sk.BakeMesh(tmp, false); var vv = tmp.vertices; var tt = sk.sharedMesh.triangles;
        var mm = Matrix4x4.TRS(sk.transform.position, sk.transform.rotation, Vector3.one); var ciS = System.Globalization.CultureInfo.InvariantCulture; var sbS = new StringBuilder();
        for (int i = 0; i < vv.Length; i++) { var p = mm.MultiplyPoint3x4(vv[i]); sbS.AppendLine($"v {p.x.ToString(ciS)} {p.y.ToString(ciS)} {p.z.ToString(ciS)}"); }
        for (int q = 0; q + 2 < tt.Length; q += 3) sbS.AppendLine($"f {tt[q] + 1} {tt[q + 1] + 1} {tt[q + 2] + 1}");
        foreach (var pn in piorNovo) System.IO.File.WriteAllText(MED + rot + "_PIOR_" + pn + "_PELE_" + sk.name + ".obj", sbS.ToString()); }
      piorNovo.Clear(); }
    return pior;
  }
  /// Ângulo sólido (sinal pela orientação) do triângulo a,b,c visto da origem (Van Oosterom & Strackee).
  static double AnguloSolido(Vector3 a, Vector3 b, Vector3 c) {
    double la = a.magnitude, lb = b.magnitude, lc = c.magnitude;
    double num = Vector3.Dot(a, Vector3.Cross(b, c));
    double den = la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(a, c) * lb + Vector3.Dot(b, c) * la;
    return 2.0 * System.Math.Atan2(num, den);
  }

  // ======================================================================== roupa: deslocamento VISÍVEL causado pelo AxilaRoupa
  /// Para cada peça que o AxilaRoupa corrigiu: posição de cada vértice mudado com os pesos de antes e com os novos, nos ossos DESTE
  /// quadro. Visível = o vértice corrigido fica a mais de 2 cm da superfície do tronco da peça (fora da dobra interna da axila).
  /// Devolve o maior deslocamento visível (m) e quantos vértices visíveis se mexeram mais de 1 mm.
  static float deslVisPior; static int deslVisN;
  static float DeslocVisivel(Transform raiz, out int nVis) {
    nVis = 0; float pior = 0f;
    var tAx = System.Type.GetType("PipaVerse.AvatarProprio.AxilaRoupa, Assembly-CSharp"); if (tAx == null) return 0f;
    var mud = tAx.GetField("Mudancas").GetValue(null) as System.Collections.IDictionary; if (mud == null) return 0f;
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      var me = smr.sharedMesh; if (me == null || !mud.Contains(me) || !me.isReadable) continue;
      var par = mud[me]; var idx = (int[])par.GetType().GetProperty("Key").GetValue(par); var antes = (BoneWeight[])par.GetType().GetProperty("Value").GetValue(par);
      var bs = smr.bones; var bp = me.bindposes; var M = new Matrix4x4[bs.Length];
      for (int b = 0; b < bs.Length && b < bp.Length; b++) M[b] = bs[b] != null ? bs[b].localToWorldMatrix * bp[b] : Matrix4x4.identity;
      var v = me.vertices; var bwN = me.boneWeights;
      System.Func<BoneWeight, Vector3, Vector3> pele = (w, p) => M[w.boneIndex0].MultiplyPoint3x4(p) * w.weight0 + M[w.boneIndex1].MultiplyPoint3x4(p) * w.weight1 + M[w.boneIndex2].MultiplyPoint3x4(p) * w.weight2 + M[w.boneIndex3].MultiplyPoint3x4(p) * w.weight3;
      var tronco = new List<Vector3>(); for (int i = 0; i < v.Length && i < bwN.Length; i++) { var b = bs[bwN[i].boneIndex0]; if (b != null && Tronco(b.name)) tronco.Add(pele(bwN[i], v[i])); }
      for (int k = 0; k < idx.Length; k++) { int i = idx[k]; var pn = pele(bwN[i], v[i]); var pa = pele(antes[k], v[i]);
        float dmin = float.MaxValue; foreach (var q in tronco) { float d = (q - pn).sqrMagnitude; if (d < dmin) dmin = d; }
        if (Mathf.Sqrt(dmin) <= 0.02f) continue;   // na dobra interna: não se vê
        float dd = (pn - pa).magnitude; if (dd > 0.001f) nVis++; if (dd > pior) pior = dd; }
    }
    return pior;
  }
}
