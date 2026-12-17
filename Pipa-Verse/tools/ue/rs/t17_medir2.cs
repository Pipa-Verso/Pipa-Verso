using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.AI; using PipaVerse; using PipaVerse.Demo;
// T17 v2 (21/10/2026) — pipas espalhadas, 2ª entrega. MODO DE EDIÇÃO, não grava a cena. Tudo que cria é apagado no fim.
// Monta os postos com o MESMO sorteio do Missao, cria as pipas de verdade (PipaVerse.Pipa) e simula com a regra do Rival:
//   ANTES  = Rival/Missao do backup (linha 50 m, firmeza 6, fase aleatória, sem escolha de lugar)
//   DEPOIS = EspacoPipas (a cópia em teste fica no namespace T17v2 quando o arquivo é gerado por medir2.sh) + Afastar com nova conferência.
// ARG = "modo;firmeza;segundos"  modo: diag | tudo | mov
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T17_pipas_espalhadas/v2/provas/";
  class E { public Vector3 posto, mao; public int grupo, i; public float al, at, de, fase; public Pipa k; public ControlesPipa c = new ControlesPipa(); public int fase0; public Vector3 afastar;
    public Vector3 soma; public Vector3 soma2; public int nAm; public float somaHead, somaHead2, somaVel; }
  static readonly Vector3 PRACA_VENTO = new Vector3(775f, 0.4f, 36f), PRACINHA_VILA = new Vector3(-26f, 6f, -26f);
  static readonly Vector3[] LUGARES = { PRACINHA_VILA, new Vector3(371f, 0f, 49f), new Vector3(-33.5f, 0.3f, 233f) };
  static int seed; static float Rand() { seed = (int)((seed * 16807L) % 2147483647L); return seed / 2147483647f; }
  static bool SEP = true; static List<E> postos; static Vento vento; static bool fraca; static string diag = "";
  static int PorLugar() { int min = fraca ? 10 : 20, max = fraca ? 14 : 30; return min + Mathf.Min(max - min, (int)(Rand() * (max - min + 1))); }
  static void Criar(int i, Vector3 pos, int grupo, float? alcance = null, float? altura = null, float? desvio = null) {
    Rand(); if (i % 3 != 0) Rand();
    float al = 16f + Rand() * 18f, at = 12f + Rand() * 15f, de = (Rand() - 0.5f) * 16f;
    postos.Add(new E { posto = pos, mao = pos + Vector3.up * 1.3f, grupo = grupo, i = i, al = alcance ?? al, at = altura ?? at, de = desvio ?? de });
  }
  static void MontarPostos() {
    postos = new List<E>(); diag = "";
    var contraVento = -vento.DirecaoBase(); var lado = new Vector3(-contraVento.z, 0f, contraVento.x);
    seed = 11; int n = PorLugar();
    for (int i = 0; i < n; i++) {
      float u = n > 1 ? (i - (n - 1) * 0.5f) / ((n - 1) * 0.5f) : 0f;
      var pos = PRACA_VENTO + contraVento * (6f + (i % 2) * 4.5f + Rand() * 2f) + lado * (u * 26f + (Rand() - 0.5f) * 1.5f);
      if (NavMesh.SamplePosition(pos, out var hit, 4f, NavMesh.AllAreas)) pos = hit.position;
      Criar(i, pos, 0, desvio: u * 22f + (Rand() - 0.5f) * 6f);
    }
    seed = 29; int idx = postos.Count;
    int naVila = 0, querVila = PorLugar();
    for (int i = 0; i < 400 && naVila < querVila; i++) {
      float abre = 1f + i / 80f;
      var pos = PRACINHA_VILA + contraVento * (4f + Rand() * 7f * abre) + lado * ((Rand() - 0.5f) * 20f * abre);
      if (!NavMesh.SamplePosition(pos, out var hv, 4f, NavMesh.AllAreas)) continue;
      pos = hv.position;
      if (postos.Exists(e => e.grupo == 1 && (e.posto - pos).sqrMagnitude < 2.2f * 2.2f)) continue;
      Criar(idx, pos, 1, desvio: Vector3.Dot(pos - PRACINHA_VILA, lado) * 1.2f + (Rand() - 0.5f) * 8f); idx++; naVila++;
    }
    for (int g = 1; g < LUGARES.Length; g++) {
      int ps = 0, quer = PorLugar(); int semRaio = 0, semNav = 0, inclinado = 0, rua = 0, perto = 0; var bateu = new Dictionary<string, int>();
      for (int tent = 0; tent < 400 && ps < quer; tent++) {
        float abre = 1f + tent / 80f;
        var pos = LUGARES[g] + contraVento * (3f + Rand() * 9f * abre) + lado * ((Rand() - 0.5f) * 30f * abre);
        if (!Physics.Raycast(new Vector3(pos.x, 80f, pos.z), Vector3.down, out var chao, 120f, ~0, QueryTriggerInteraction.Ignore)) { semRaio++; continue; }
        var cn = chao.collider.name; bateu[cn] = bateu.TryGetValue(cn, out var q) ? q + 1 : 1;
        if (!NavMesh.SamplePosition(chao.point, out var hit, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - chao.point.y) > 0.6f) { semNav++; continue; }
        pos = hit.position;
        if (chao.normal.y < 0.8f) { inclinado++; continue; }
        var nc = chao.collider.name.ToLowerInvariant();
        if (nc.Contains("asfalto") || nc.Contains("rua") || nc.Contains("calcada") || nc.Contains("calçada") || nc.Contains("guia") || nc.Contains("estrada") || nc.Contains("pista")) { rua++; continue; }
        if (postos.Exists(e => e.grupo == g + 1 && (e.posto - pos).sqrMagnitude < 2.5f * 2.5f)) { perto++; continue; }
        Criar(idx, pos, g + 1, desvio: Vector3.Dot(pos - LUGARES[g], lado) * 1.2f + (Rand() - 0.5f) * 8f); idx++; ps++;
      }
      diag += $"lugar g{g + 1} {LUGARES[g]}: postos={ps}/{quer} semRaio={semRaio} semNavMesh={semNav} inclinado={inclinado} rua={rua} perto={perto} | raio de cima bateu em: " +
        string.Join(", ", bateu.OrderByDescending(kv => kv.Value).Take(6).Select(kv => kv.Key + "=" + kv.Value)) + "\n";
    }
    var bairros = new[] { (new Vector3(0f, 0f, -50f), new Vector2(150f, 180f)), (new Vector3(-10f, 0f, 323f), new Vector2(165f, 125f)), (new Vector3(771f, 0f, 40f), new Vector2(184f, 124f)) };
    var aFavor = vento.DirecaoBase();
    for (int b = 0; b < bairros.Length; b++) {
      var (c, meia) = bairros[b]; int grupo = 4 + b, ps = 0; int r1 = 0, r2 = 0, r3 = 0, r4 = 0, r5 = 0, r6 = 0;
      for (int tent = 0; tent < 600 && ps < (fraca ? 4 : 10); tent++) {
        var pos = new Vector3(c.x + (Rand() * 2f - 1f) * meia.x * 0.9f, 0f, c.z + (Rand() * 2f - 1f) * meia.y * 0.9f);
        if (!Physics.Raycast(new Vector3(pos.x, 120f, pos.z), Vector3.down, out var chao, 200f, ~0, QueryTriggerInteraction.Ignore)) { r1++; continue; }
        if (chao.normal.y < 0.8f) { r2++; continue; }
        var nc = chao.collider.name.ToLowerInvariant();
        if (nc.Contains("asfalto") || nc.Contains("estrada") || nc.Contains("pista") || nc.Contains("agua") || nc.Contains("água") || nc.Contains("lago")) { r3++; continue; }
        if (!NavMesh.SamplePosition(chao.point, out var hit, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - chao.point.y) > 0.6f) { r4++; continue; }
        var p = hit.position;
        if (postos.Exists(e => (e.posto - p).sqrMagnitude < (e.grupo >= 4 ? 25f * 25f : 30f * 30f))) { r5++; continue; }
        float alcance = 14f + Rand() * 10f, altura = 10f + Rand() * 8f;
        var mao = p + Vector3.up * 1.4f; var ate = aFavor * alcance + Vector3.up * altura;
        if (Physics.Raycast(mao, ate.normalized, ate.magnitude, ~0, QueryTriggerInteraction.Ignore)) { r6++; continue; }
        if (Physics.Raycast(mao, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore)) { r6++; continue; }
        Criar(idx, p, grupo, alcance, altura, (Rand() - 0.5f) * 6f); idx++; ps++;
      }
      diag += $"soltos g{grupo}: postos={ps} semRaio={r1} inclinado={r2} asfalto/agua={r3} semNavMesh={r4} perto={r5} caminhoBloqueado={r6}\n";
    }
  }
  // regra do Rival (empinando, sem caçar): depois = relógio único + afastar + firmeza nova
  static void Passo(E e, float onda, float dt, float firm) {
    var k = e.k; var c = e.c; c.pull = false; c.release = false; c.steer = 0f;
    if (!k.InWorld || k.state == EstadoPipa.Cortada || k.state == EstadoPipa.Perdida) return;
    var hand = e.mao; float height = k.AlturaAcimaDaMao(); var windDir = vento.DirecaoBase();
    if (e.fase0 == 0) {
      k.assistActive = false; c.release = Mathf.Sin(onda * 3f) > 0.2f;
      if (k.state == EstadoPipa.Caida) { c.pull = true; c.release = false; }
      if (k.lineLength > 24f && height > 12f) e.fase0 = 1;
    } else {
      var lado = Tri.Cruz(Vector3.up, windDir).normalized;
      float vai = Mathf.Sin(onda * 0.23f + e.fase) * 3.5f;
      var target = hand + windDir * e.al + lado * (e.de + vai) + e.afastar;
      target.y = hand.y + e.at + Mathf.Sin(onda * 0.31f + e.fase * 1.7f) * 2f + e.afastar.y;
      k.assistActive = true; k.assistTarget = target; k.assistSpeed = 9f; k.assistStrength = firm;
      float need = Vector3.Distance(target, hand);
      if (k.lineLength < need - 1f) c.release = true; else if (k.lineLength > need + (k.maxLine > 60f ? T17v2.EspacoPipas.SOBRA_LINHA : 3f)) c.pull = true;
      if (k.lineLength < 10f) { c.pull = false; c.release = true; }
      if (k.lineLength > k.maxLine - 1f) c.release = false;
      if (k.state == EstadoPipa.Caida) c.pull = true;
      var lineDir = (k.position - hand).normalized; var up = (Vector3.up - lineDir * lineDir.y).normalized; var side = Tri.Cruz(lineDir, up).normalized;
      float want = Mathf.Atan2(Vector3.Dot(k.velocity, side), Vector3.Dot(k.velocity, up)); float diff = want - k.heading;
      diff = Mathf.Atan2(Mathf.Sin(diff), Mathf.Cos(diff)); c.steer = Mathf.Clamp(diff * 1.5f, -1f, 1f);
    }
    k.Update(dt, hand, c);
  }
  static readonly Vector3[] pa = new Vector3[33], pb = new Vector3[33];
  // linha de verdade (os 33 pontos com barriga do Pipa): "longe" = trechos a mais de 8 m das duas mãos; "perto" = algum trecho nos 8 m da mão
  static float MinLinhas(Pipa a, Vector3 maoA, Pipa b, Vector3 maoB, out Vector3 onde, out float perto) {
    int na = a.PontosLinha(pa), nb = b.PontosLinha(pb); float m = 1e9f; onde = Vector3.zero; perto = 1e9f;
    float lim = T17v2.EspacoPipas.LINHA_PERTO_MAO * T17v2.EspacoPipas.LINHA_PERTO_MAO;
    for (int i = 0; i < na - 1; i++) {
      bool pA = (pa[i] - maoA).sqrMagnitude < lim;
      for (int j = 0; j < nb - 1; j++) {
        bool pB = (pb[j] - maoB).sqrMagnitude < lim;
        float d = T17v2.EspacoPipas.DistSegSeg(pa[i], pa[i + 1], pb[j], pb[j + 1]);
        if (pA || pB) perto = Mathf.Min(perto, d); else if (d < m) { m = d; onde = pa[i]; }
      }
    }
    return m;
  }
  static float PipaNaLinha(Vector3 p, Pipa b) {
    int nb = b.PontosLinha(pb); float m = 1e9f;
    for (int j = 0; j < nb - 1; j++) m = Mathf.Min(m, T17v2.EspacoPipas.DistPontoSeg(p, pb[j], pb[j + 1]));
    return m;
  }
  static string Medir(string nome, List<E> es, bool depois, float firm, float T, out List<GameObject> objs, string fotoSeq) {
    objs = new List<GameObject>();
    var wd = vento.DirecaoBase();
    foreach (var e in es) {
      var cor = Color.HSVToRGB((e.i * 0.137f) % 1f, 0.75f, 0.95f);
      e.k = new Pipa(vento, cor) { owner = "T17", tail = true, leve = true }; e.k.stability = 1.4f; e.k.slackSpin = 1.6f;
      e.k.maxLine = depois ? T17v2.EspacoPipas.LINHA_NPC : 50f;
      e.k.Lancar(e.mao); e.fase0 = 0; e.afastar = Vector3.zero; e.soma = e.soma2 = Vector3.zero; e.nAm = 0; e.somaHead = e.somaHead2 = e.somaVel = 0f;
      objs.Add(e.k.Linha.transform.parent.gameObject);
    }
    float dt = 1f / 20f, t0 = 40f; float minK = 1e9f, minL = 1e9f, minPL = 1e9f; var k12 = new HashSet<long>(); var k15 = new HashSet<long>(); var cruz = new HashSet<long>(); var l3 = new HashSet<long>(); var pertoRuim = new HashSet<long>(); var detal = new List<string>(); float minPertoRazao = 1e9f;
    string piorK = "", piorL = ""; int presoCarretel = 0, ceuBloq = 0; float onda = 0f; var todas = new List<Vector3>(); int fotoN = 0;
    for (int s = 0; s * dt < T; s++) {
      onda += dt; vento.Update(dt);
      if (depois && SEP && s % 4 == 0) {
        todas.Clear(); foreach (var o in es) if (o.k.state == EstadoPipa.Voando) todas.Add(o.k.position);
        foreach (var e in es) e.afastar = e.k.state == EstadoPipa.Voando
          ? T17v2.EspacoPipas.Afastar(e.k.position, e.afastar, todas, e.mao, T17v2.EspacoPipas.Alvo(e.mao, wd, e.al, e.at, e.de)) : Vector3.zero;
      }
      foreach (var e in es) Passo(e, onda, dt, firm);
      if (fotoSeq != null && onda >= 70f && s % 10 == 0 && fotoN < 10) { Foto(fotoSeq + "_" + fotoN.ToString("00"), PRACA_VENTO, es.Where(x => x.grupo == 0).ToList(), true); fotoN++; }
      if (onda < t0) continue;
      foreach (var e in es) if (e.k.state == EstadoPipa.Voando) { var p = e.k.position; e.soma += p; e.soma2 += Vector3.Scale(p, p); e.nAm++; float hh = Mathf.Atan2(Mathf.Sin(e.k.heading), Mathf.Cos(e.k.heading)); e.somaHead += hh; e.somaHead2 += hh * hh; e.somaVel += e.k.velocity.magnitude; }
      if (s % 10 != 0) continue;
      for (int a = 0; a < es.Count; a++) {
        var A = es[a]; if (A.k.state != EstadoPipa.Voando) continue;
        for (int b = a + 1; b < es.Count; b++) {
          var B = es[b]; if (B.k.state != EstadoPipa.Voando) continue;
          if ((A.mao - B.mao).sqrMagnitude > 260f * 260f) continue;
          long key = a * 1000L + b; float d = Vector3.Distance(A.k.position, B.k.position);
          if (d < minK) { minK = d; piorK = $"{a}(g{A.grupo})-{b}(g{B.grupo}) t={onda:0.0}"; }
          if (d < 12f) k12.Add(key); if (d < 15f) k15.Add(key);
          if (T17v2.EspacoPipas.DistSegSeg(A.mao, A.k.position, B.mao, B.k.position) > 26f) continue;
          float dl = MinLinhas(A.k, A.mao, B.k, B.mao, out var onde, out float dPerto);
          float exige = T17v2.EspacoPipas.PERTO_MAO_FRACAO * Mathf.Min(T17v2.EspacoPipas.LINHAS_MIN, Vector3.Distance(A.mao, B.mao));
          if (dPerto < exige) pertoRuim.Add(key); minPertoRazao = Mathf.Min(minPertoRazao, dPerto / Vector3.Distance(A.mao, B.mao));
          if (dPerto < 0.5f) cruz.Add(key);
          if ((dl < 0.5f || dPerto < 0.5f) && detal.Count < 40) detal.Add($"t={onda:0.0} {a}(g{A.grupo}) erro={Vector3.Distance(A.k.position, T17v2.EspacoPipas.Alvo(A.mao, wd, A.al, A.at, A.de)):0.0} afastar={A.afastar.magnitude:0.0} linha={A.k.lineLength:0.0}/dist={Vector3.Distance(A.k.position, A.mao):0.0} x {b}(g{B.grupo}) erro={Vector3.Distance(B.k.position, T17v2.EspacoPipas.Alvo(B.mao, wd, B.al, B.at, B.de)):0.0} afastar={B.afastar.magnitude:0.0} linha={B.k.lineLength:0.0}/dist={Vector3.Distance(B.k.position, B.mao):0.0} longe={dl:0.00} perto={dPerto:0.00} planejado={T17v2.EspacoPipas.DistCurvas(A.mao, T17v2.EspacoPipas.Alvo(A.mao, wd, A.al, A.at, A.de), B.mao, T17v2.EspacoPipas.Alvo(B.mao, wd, B.al, B.at, B.de), 1.2f, out float pp0):0.00}/{pp0:0.00}");
          if (dl < minL) { minL = dl; piorL = $"{a}(g{A.grupo})-{b}(g{B.grupo}) mãos a {Vector3.Distance(A.mao, B.mao):0.0} m t={onda:0.0} em {onde}"; }
          if (dl < 0.5f) cruz.Add(key); if (dl < T17v2.EspacoPipas.LINHAS_MIN) l3.Add(key);
          minPL = Mathf.Min(minPL, PipaNaLinha(A.k.position, B.k), PipaNaLinha(B.k.position, A.k));
        }
      }
    }
    System.IO.File.WriteAllText(PASTA + nome + "_cruzamentos.txt", string.Join("\n", detal));
    foreach (var e in es) {
      if (e.k.lineLength >= e.k.maxLine - 1.5f) presoCarretel++;
      if (e.k.state == EstadoPipa.Voando && !T17v2.EspacoPipas.CeuLivre(e.mao, e.k.position)) ceuBloq++;
    }
    // movimento: balanço (desvio padrão da posição em volta da média), giro (desvio padrão do heading), velocidade média
    { var wdd = vento.DirecaoBase(); var ldd = T17v2.EspacoPipas.Lado(wdd); var cs = new List<string>(); float somaE = 0, maxE = 0;
      foreach (var e in es) { if (e.nAm == 0) continue; var med = e.soma / e.nAm; var alvo = T17v2.EspacoPipas.Alvo(e.mao, wdd, e.al, e.at, e.de);
        var r = med - e.mao; var ra = alvo - e.mao; float err = Vector3.Distance(med, alvo); somaE += err; maxE = Mathf.Max(maxE, err);
        float El(Vector3 v) => Mathf.Atan2(v.y, new Vector2(Vector3.Dot(v, wdd), Vector3.Dot(v, ldd)).magnitude) * Mathf.Rad2Deg;
        float Az(Vector3 v) => Mathf.Atan2(Vector3.Dot(v, ldd), Vector3.Dot(v, wdd)) * Mathf.Rad2Deg;
        cs.Add($"{e.i};g{e.grupo};erroMedio={err:0.0};elev alvo={El(ra):0}/real={El(r):0};lado alvo={Az(ra):0}/real={Az(r):0};L alvo={ra.magnitude:0.0}/real={r.magnitude:0.0}/linha={e.k.lineLength:0.0}"); }
      System.IO.File.WriteAllText(PASTA + nome + "_erros.csv", string.Join("\n", cs));
      nome += $" erro posição média-alvo: médio={somaE / Mathf.Max(1, cs.Count):0.0} m máx={maxE:0.0} m"; }
    var vivos = es.Where(e => e.nAm > 10).ToList();
    float bal = vivos.Count > 0 ? vivos.Average(e => { var m = e.soma / e.nAm; var v = e.soma2 / e.nAm - Vector3.Scale(m, m); return Mathf.Sqrt(Mathf.Max(0f, v.x + v.y + v.z)); }) : 0f;
    float gir = vivos.Count > 0 ? vivos.Average(e => { float m = e.somaHead / e.nAm; return Mathf.Sqrt(Mathf.Max(0f, e.somaHead2 / e.nAm - m * m)) * Mathf.Rad2Deg; }) : 0f;
    float vel = vivos.Count > 0 ? vivos.Average(e => e.somaVel / e.nAm) : 0f;
    int voando = es.Count(e => e.k.state == EstadoPipa.Voando);
    float altMed = es.Where(e => e.k.state == EstadoPipa.Voando).Select(e => e.k.position.y - e.mao.y).DefaultIfEmpty(0).Average();
    var porGrupo = string.Join(" ", es.GroupBy(e => e.grupo).Select(g => $"g{g.Key}:{g.Count(e => e.k.state == EstadoPipa.Voando)}/{g.Count()}"));
    return $"[{nome} firmeza={firm}] pipas={es.Count} voando={voando} ({porGrupo}) | {t0:0}–{T:0} s: menor pipa-pipa={minK:0.0} m ({piorK}), pares<12m={k12.Count}, pares<15m={k15.Count} | " +
      $"menor linha-linha COM BARRIGA (a mais de 8 m das mãos)={minL:0.00} m ({piorL}), pares<3m={l3.Count}; nos 8 m da mão: pares abaixo de 0,8×dist. das mãos={pertoRuim.Count}, menor razão dist/dist.mãos={minPertoRazao:0.00}; pares cruzando(<0,5m em qualquer ponto)={cruz.Count} | menor pipa-linha de outra={minPL:0.0} m | " +
      $"linha no fim do carretel={presoCarretel}, linha/pipa batendo em cenário={ceuBloq} | altura média={altMed:0.0} m, linha média={es.Average(e => e.k.lineLength):0.0} m (máx {es.Max(e => e.k.lineLength):0.0}) | " +
      $"MOVIMENTO: balanço médio={bal:0.00} m, giro médio={gir:0.0}°, velocidade média={vel:0.00} m/s\n";
  }
  static Camera cam; static GameObject camGo;
  static void Foto(string nome, Vector3 centro, List<E> grupo, bool baixo) {
    if (camGo == null) { camGo = new GameObject("t17_cam_tmp"); camGo.hideFlags = HideFlags.HideAndDontSave; cam = camGo.AddComponent<Camera>(); cam.nearClipPlane = 0.2f; cam.farClipPlane = 1500; }
    var aFavor = vento.DirecaoBase();
    if (baixo && grupo.Count > 0) {
      // como no print do Eduardo: do chão, perto, no meio da molecada, olhando para cima a favor do vento (3ª pessoa: 1,7 m)
      var m = grupo.OrderBy(e => Vector3.Dot(e.posto - centro, EspacoPipas.Lado(aFavor))).ElementAt(grupo.Count / 2);
      var p = m.posto - aFavor * 4f + Vector3.up * 1.7f;
      cam.fieldOfView = 60f; camGo.transform.position = p; camGo.transform.rotation = Quaternion.LookRotation(aFavor * 1f + Vector3.up * 1.05f);
    } else {
      float yChao = Physics.Raycast(centro + Vector3.up * 60f - aFavor * 22f, Vector3.down, out var h, 120f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : centro.y;
      var p = centro - aFavor * 30f; p.y = yChao + 1.7f;
      cam.fieldOfView = 75f; camGo.transform.position = p; camGo.transform.rotation = Quaternion.LookRotation(aFavor * 40f + Vector3.up * 30f);
    }
    int W = 1486, H = 750;
    var rt = RenderTexture.GetTemporary(W, H, 24); cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
    System.IO.File.WriteAllBytes(PASTA + nome + ".png", t.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  static void Fotos(string pref, List<E> es) {
    var vistas = new (string, Vector3, int)[] { ("praca_vento", PRACA_VENTO, 0), ("pracinha_vila", PRACINHA_VILA, 1), ("arena", LUGARES[1], 2), ("laje_nova", LUGARES[2], 3) };
    foreach (var (n, c, g) in vistas) {
      var gr = es.Where(e => e.grupo == g).ToList();
      if (gr.Count == 0) continue;
      Foto(pref + "_" + n + "_de_baixo", c, gr, true);
      Foto(pref + "_" + n + "_aberta", c, gr, false);
    }
  }
  // o MESMO caminho do Missao novo: turmas (g0..g3) entram como "vazia" e são planejadas juntas (Planejar) quando a turma fica
  // completa; soltos (g4+) escolhem um a um (Escolher). Ordem de criação = ordem de es.
  static void Escolher(List<E> es, out int ruins, out float folgaMin) {
    var ocup = new List<T17v2.EspacoPipas.Ocupada>(); var aFavor = vento.DirecaoBase(); ruins = 0; folgaMin = 9f; diagF.Clear();
    int i = 0;
    while (i < es.Count) {
      int g = es[i].grupo;
      if (g < 4) {
        int ini = i; while (i < es.Count && es[i].grupo == g) { ocup.Add(new T17v2.EspacoPipas.Ocupada { mao = es[i].mao, alvo = es[i].mao, vazia = true }); i++; }
        int n = i - ini; var maos = new List<Vector3>(); var idx = new List<int>(); var al = new float[n]; var at = new float[n]; var de = new float[n];
        for (int k = 0; k < n; k++) { maos.Add(es[ini + k].mao); idx.Add(ini + k); }
        T17v2.EspacoPipas.Planejar(maos, idx, aFavor, ocup, g * 31 + 5, al, at, de);
        for (int k = 0; k < n; k++) { var e = es[ini + k]; e.al = al[k]; e.at = at[k]; e.de = de[k]; }
      } else {
        var e = es[i]; float al = e.al, at = e.at, de = e.de;
        T17v2.EspacoPipas.Escolher(e.mao, aFavor, ocup, e.i, ref al, ref at, ref de);
        e.al = al; e.at = at; e.de = de; i++;
      }
    }
    // folga final de cada pipa contra TODAS as outras (depois de todas escolhidas)
    for (int k = 0; k < es.Count; k++) {
      var e = es[k]; var outras = new List<T17v2.EspacoPipas.Ocupada>(ocup); outras.RemoveAt(k);
      float f = T17v2.EspacoPipas.Folga(e.mao, ocup[k].alvo, outras.Where(o => (o.mao - e.mao).sqrMagnitude < 250f * 250f).ToList());
      if (f < 1f) ruins++; folgaMin = Mathf.Min(folgaMin, f);
      e.fase = T17v2.EspacoPipas.FaseOnda(ocup[k].alvo, aFavor);
      // diagnóstico por regra
      float pp = 9, pl = 9, ll = 9, pm = 9;
      for (int j = 0; j < es.Count; j++) { if (j == k || (ocup[j].mao - e.mao).sqrMagnitude > 250f * 250f) continue; var o = ocup[j]; var a = ocup[k];
        pp = Mathf.Min(pp, Vector3.Distance(a.alvo, o.alvo) / T17v2.EspacoPipas.DIST_MIN);
        pl = Mathf.Min(pl, Mathf.Min(T17v2.EspacoPipas.DistPontoCurva(a.alvo, o.mao, o.alvo), T17v2.EspacoPipas.DistPontoCurva(o.alvo, a.mao, a.alvo)) / T17v2.EspacoPipas.PIPA_LINHA_MIN);
        float lo = T17v2.EspacoPipas.DistCurvas(a.mao, a.alvo, o.mao, o.alvo, 2.5f, out float pmao);
        ll = Mathf.Min(ll, lo / T17v2.EspacoPipas.LINHAS_MIN);
        pm = Mathf.Min(pm, pmao / (T17v2.EspacoPipas.PERTO_MAO_FRACAO * Mathf.Min(T17v2.EspacoPipas.LINHAS_MIN, Vector3.Distance(a.mao, o.mao)) + 0.01f)); }
      var r = ocup[k].alvo - e.mao;
      diagF.Add($"{k};g{e.grupo};folga={f:0.00};pipa-pipa={pp:0.00};pipa-linha={pl:0.00};linha-linha={ll:0.00};perto-mão={pm:0.00};L={r.magnitude:0.0}");
    }
    System.IO.File.WriteAllText(PASTA + "folgas_por_regra.csv", string.Join("\n", diagF));
    ruinsTxt = string.Join(" ", es.Select((x, k) => (x, k)).GroupBy(t => t.x.grupo).Select(g => $"g{g.Key}:{g.Count(t => diagF[t.k].Contains("folga=0"))}/{g.Count()}"));
  }
  static List<string> diagF = new List<string>(); static string ruinsTxt = "";
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "EM PLAY — abortado";
    System.IO.Directory.CreateDirectory(PASTA);
    vento = new Vento(); fraca = PipaVerse.Demo.MenuInicial.MaquinaFraca;
    Physics.SyncTransforms();
    var arg = "plan".Split(';'); string modo = arg[0].StartsWith("@") ? "diag" : arg[0];
    float firm = arg.Length > 1 ? float.Parse(arg[1], System.Globalization.CultureInfo.InvariantCulture) : T17v2.EspacoPipas.FIRMEZA;
    float T = arg.Length > 2 ? float.Parse(arg[2], System.Globalization.CultureInfo.InvariantCulture) : 100f;
    SEP = !(arg.Length > 3 && arg[3] == "sem");
    string saida = $"maquinaFraca={fraca} modo={modo} afastar={SEP}\n";
    var todos = new List<GameObject>(); var sw = System.Diagnostics.Stopwatch.StartNew();
    // como no Play (PovoarCidade.CarregarNavMesh): NavMesh dos bairros (Arena, Laje Nova...) vem de Resources/NavMeshBairros
    var navs = new List<NavMeshDataInstance>(); foreach (var d in Resources.LoadAll<NavMeshData>("NavMeshBairros")) navs.Add(NavMesh.AddNavMeshData(d));
    saida += $"NavMeshBairros carregados: {navs.Count}" + "\n";
    try {
      MontarPostos();
      saida += diag + "postos por grupo: " + string.Join(", ", postos.GroupBy(e => e.grupo).Select(g => $"g{g.Key}={g.Count()}")) + "\n";
      if (modo == "diag") return saida;
      if (modo == "tudo") {
        Random.InitState(1234); foreach (var e in postos) e.fase = Random.value * 10f;
        vento = new Vento();
        saida += Medir("ANTES", postos, false, 6f, T, out var o1, null); Fotos("antes", postos);
        foreach (var g in o1) Object.DestroyImmediate(g);
        MontarPostos();
      }
      vento = new Vento();
      var sw2 = System.Diagnostics.Stopwatch.StartNew();
      Escolher(postos, out int ruins, out float folgaMin);
      saida += $"[DEPOIS] escolha de {postos.Count} lugares em {sw2.ElapsedMilliseconds} ms: pipas sem lugar 100% livre={ruins}, menor folga={folgaMin:0.00} por turma(ruins/total): {ruinsTxt}\n";
      if (modo == "plan") return saida;
      saida += Medir("DEPOIS", postos, true, firm, T, out var o2, modo == "seq" ? "seq_f" + firm : null); todos.AddRange(o2);
      if (modo == "tudo") Fotos("depois", postos);
      var linhas = string.Join("\n", postos.Select(e => $"{e.i};g{e.grupo};{e.posto.x:0.0};{e.posto.y:0.0};{e.posto.z:0.0};al={e.al:0.0};at={e.at:0.0};de={e.de:0.0};L={(EspacoPipas.Alvo(e.mao, vento.DirecaoBase(), e.al, e.at, e.de) - e.mao).magnitude:0.0}"));
      System.IO.File.WriteAllText(PASTA + "depois_parametros_" + modo + ".csv", linhas);
    } finally { foreach (var g in todos) if (g != null) Object.DestroyImmediate(g); if (camGo != null) Object.DestroyImmediate(camGo); foreach (var n in navs) n.Remove(); }
    saida += $"tempo total {sw.ElapsedMilliseconds / 1000f:0.0} s\n";
    System.IO.File.AppendAllText(PASTA + "medicoes.txt", saida + "\n");
    return saida;
  }
}

namespace T17v2
{
    /// <summary>
    /// 21/10/2026 (Eduardo: "Precisa espalhar mais essas pipas pelo céu, elas não podem ficar muito perto umas das outras."):
    /// escolhe onde cada pipa da molecada fica no céu (alcance a favor do vento, altura e desvio de lado do Rival) com distância
    /// mínima entre as pipas, nenhuma pipa em cima da linha de outra, linhas sem se cruzar (medidas com a barriga) e o caminho da
    /// linha livre de prédio/árvore. Classe estática (não é MonoBehaviour). Usada pelo Missao (CriarEmpinador e PassoFixo).
    /// </summary>
    public static class EspacoPipas
    {
        /// <summary>Distância mínima (m) entre os pontos de duas pipas no céu (no ar, com vaivém e rajada, ficam ≥ 15 m).</summary>
        public const float DIST_MIN = 18f;
        /// <summary>assistStrength da pipa da molecada empinando (o Rival usava 6: a pipa escorregava até 30 m do lugar dela e
        /// encostava na do vizinho; caçando continua 25). Escolhido pela medição de movimento (tools/ue/rs/t17_movimento.cs).</summary>
        public const float FIRMEZA = 14f;
        /// <summary>Uma pipa nunca fica a menos disto (m) da linha de outra.</summary>
        public const float PIPA_LINHA_MIN = 6f;
        /// <summary>Duas linhas nunca passam a menos disto (m) uma da outra, medido na curva com barriga a partir de
        /// LINHA_PERTO_MAO m de cada mão. Nos primeiros LINHA_PERTO_MAO m as linhas de duas crianças lado a lado (≥ 2,2 m entre
        /// elas) só podem estar à distância das mãos: ali a regra é ≥ PERTO_MAO_FRACAO × distância das mãos (até LINHAS_MIN).</summary>
        public const float LINHAS_MIN = 2f, LINHA_PERTO_MAO = 8f, PERTO_MAO_FRACAO = 0.6f;
        /// <summary>Folga a mais no planejamento das linhas: no ar a pipa anda até ~5 m do lugar (vaivém + rajada), e a linha junto;
        /// planejando LINHAS_MIN + MARGEM_VOO longe da mão e PERTO_MAO_PLANO perto dela, no voo elas continuam sem se cruzar.</summary>
        const float MARGEM_VOO = 3f, PERTO_MAO_PLANO = 0.85f;
        /// <summary>Linha usada (m) no lugar escolhido.</summary>
        public const float LINHA_USO_MIN = 24f, LINHA_USO_MAX = 100f;
        /// <summary>Afastamento em voo (m): no máximo isto além do lugar escolhido.</summary>
        public const float AFASTA_MAX = 8f;
        /// <summary>Linha no carretel das crianças (m): o lugar mais longe (100) + afastar (8) + a folga do Rival (need + 3) + 1
        /// = 112 &lt; 120 — a pipa nunca fica presa no fim do carretel.</summary>
        public const float LINHA_NPC = 120f;
        /// <summary>Ângulo da linha com o chão (graus): pipa de verdade fica entre 26° e 65°; para o lado até 60°, dentro da janela do vento.</summary>
        const float ELEV_MIN = 26f, ELEV_MAX = 65f, LADO_MAX = 60f;
        const int TENTATIVAS = 700;
        /// <summary>Folga a partir da qual a escolha para de procurar (1 = todas as distâncias no mínimo exato).</summary>
        const float FOLGA_BOA = 1.25f;
        /// <summary>Linha sobrando (m) que a molecada deixa no ar (Rival.sobraMax; o padrão do Rival é 3 m): pipa empinando puxa e a
        /// linha fica esticada, só com a barriguinha do peso — com 3 m sobrando a linha de 90 m caía 9 m no meio e cruzava a do vizinho.</summary>
        public const float SOBRA_LINHA = 0.8f;
        /// <summary>Barriga usada no planejamento (m de linha sobrando).</summary>
        const float SOBRA_PLANO = 1.2f;

        /// <summary>Lugar de uma pipa no céu. <c>vazia</c> = criança da turma ainda sem lugar (Planejar preenche); é ignorada.</summary>
        public struct Ocupada { public Vector3 mao, alvo; public bool vazia; }

        /// <summary>O mesmo "lado" do Rival (Tri.Cruz(up, vento)).</summary>
        public static Vector3 Lado(Vector3 aFavor) => Tri.Cruz(Vector3.up, aFavor).normalized;

        /// <summary>Ponto do céu onde o Rival segura a pipa (sem o vaivém).</summary>
        public static Vector3 Alvo(Vector3 mao, Vector3 aFavor, float alcance, float altura, float desvio)
            => mao + aFavor * alcance + Lado(aFavor) * desvio + Vector3.up * altura;

        /// <summary>Fase do vaivém do Rival: uma onda de vento passando pelo céu (pipas vizinhas balançam quase juntas).</summary>
        public static float FaseOnda(Vector3 alvo, Vector3 aFavor) => Vector3.Dot(alvo, aFavor) * 0.025f + Vector3.Dot(alvo, Lado(aFavor)) * 0.02f;

        /// <summary>
        /// Ajusta alcance/altura/desvio desta pipa: fica com o jeito pedido se o lugar estiver livre; senão sorteia (linha 24–100 m,
        /// 26°–65° do chão, até 60° para o lado) e fica com a posição mais folgada (para de procurar com folga ≥ 1,25).
        /// Com <paramref name="substituir"/> ≥ 0 troca aquela entrada (re-escolha em voo) e a ignora; senão acrescenta.
        /// Devolve a folga (≥ 1 = todas as distâncias respeitadas).
        /// </summary>
        public static float Escolher(Vector3 mao, Vector3 aFavor, List<Ocupada> ocupadas, int semente, ref float alcance, ref float altura, ref float desvio,
            float distMin = DIST_MIN, int substituir = -1)
        {
            var perto = new List<Ocupada>();
            for (int i = 0; i < ocupadas.Count; i++)
                if (i != substituir && !ocupadas[i].vazia && (ocupadas[i].mao - mao).sqrMagnitude < 250f * 250f) perto.Add(ocupadas[i]);
            var rnd = new System.Random(semente * 7919 + 17);
            float R() => (float)rnd.NextDouble();
            float melhor = -1f, bAl = alcance, bAt = altura, bDe = desvio;
            for (int t = 0; t <= TENTATIVAS; t++)
            {
                float al = alcance, at = altura, de = desvio;
                if (t > 0)
                {
                    float L = Mathf.Lerp(LINHA_USO_MIN, LINHA_USO_MAX, Mathf.Sqrt(R()));
                    float el = Mathf.Lerp(ELEV_MIN, ELEV_MAX, R()) * Mathf.Deg2Rad, az = (R() * 2f - 1f) * LADO_MAX * Mathf.Deg2Rad;
                    al = L * Mathf.Cos(el) * Mathf.Cos(az); de = L * Mathf.Cos(el) * Mathf.Sin(az); at = L * Mathf.Sin(el);
                }
                else if ((Alvo(mao, aFavor, al, at, de) - mao).magnitude > LINHA_USO_MAX) continue;
                var alvo = Alvo(mao, aFavor, al, at, de);
                float f = Folga(mao, alvo, perto, distMin, melhor);
                if (f > melhor && CeuLivre(mao, alvo)) { melhor = f; bAl = al; bAt = at; bDe = de; if (f >= FOLGA_BOA || (t == 0 && f >= 1f)) break; }
            }
            if (melhor < 0f) melhor = Folga(mao, Alvo(mao, aFavor, bAl, bAt, bDe), perto, distMin);   // nenhuma com céu livre: fica a pedida
            alcance = bAl; altura = bAt; desvio = bDe;
            var nova = new Ocupada { mao = mao, alvo = Alvo(mao, aFavor, bAl, bAt, bDe) };
            if (substituir >= 0 && substituir < ocupadas.Count) ocupadas[substituir] = nova; else ocupadas.Add(nova);
            return melhor;
        }

        /// <summary>
        /// Lugares de uma TURMA inteira (crianças juntas num lugar de empinar), como a molecada faz de verdade: quem está mais à
        /// esquerda solta para a esquerda, quem está mais atrás (contra o vento) sobe mais alto — assim as linhas abrem em leque e
        /// não se cruzam. O céu da turma vira uma grade em zigue-zague (colunas = lado, fileiras = altura) com a menor linha que dá
        /// <paramref name="distMin"/> entre vizinhas; cada pipa ganha um pouco de variação (não fica em fila). Depois cada lugar é
        /// conferido com as regras de sempre (Escolher, que aceita o lugar planejado se estiver livre e sorteia outro se não estiver).
        /// Grava em <paramref name="ocupadas"/>[<paramref name="indices"/>[k]]. Devolve quantas ficaram com folga &lt; 1.
        /// </summary>
        public static int Planejar(IList<Vector3> maos, IList<int> indices, Vector3 aFavor, List<Ocupada> ocupadas, int semente,
            float[] alcance, float[] altura, float[] desvio, float distMin = DIST_MIN)
        {
            int n = maos.Count; if (n == 0) return 0;
            var lado = Lado(aFavor); var centro = Vector3.zero; foreach (var m in maos) centro += m; centro /= n;
            // grade: escolhe fileiras R e colunas C com a menor linha que dá a distância mínima
            int bR = 1, bC = n; float bL = float.MaxValue, bFolga = -1f;
            for (int R = 1; R <= 6; R++)
            {
                int C = Mathf.CeilToInt(n / (float)R);
                float lo = LINHA_USO_MIN, hi = LINHA_USO_MAX, dm = MenorNaGrade(R, C, hi);
                if (dm < distMin) { if (bL >= float.MaxValue && dm > bFolga) { bFolga = dm; bR = R; bC = C; } continue; }
                for (int it = 0; it < 18; it++) { float mid = (lo + hi) * 0.5f; if (MenorNaGrade(R, C, mid) >= distMin) hi = mid; else lo = mid; }
                if (hi < bL) { bL = hi; bR = R; bC = C; }
            }
            float L0 = bL < float.MaxValue ? Mathf.Min(LINHA_USO_MAX, bL + 4f) : LINHA_USO_MAX;
            // quem vai para cada casa: colunas por lado (u), dentro da coluna fileira por profundidade (mais atrás = mais alto)
            var ordem = new List<int>(); for (int k = 0; k < n; k++) ordem.Add(k);
            ordem.Sort((a, b) => Vector3.Dot(maos[a], lado).CompareTo(Vector3.Dot(maos[b], lado)));
            var rnd = new System.Random(semente * 104729 + 7);
            float Rr() => (float)rnd.NextDouble() - 0.5f;
            float dAz = 2f * LADO_MAX / bC, dEl = (ELEV_MAX - ELEV_MIN) / bR;
            int ruins = 0; var folgas = new float[n];
            for (int c = 0; c * bR < n; c++)
            {
                var col = ordem.GetRange(c * bR, Mathf.Min(bR, n - c * bR));
                col.Sort((a, b) => (-Vector3.Dot(maos[a], aFavor)).CompareTo(-Vector3.Dot(maos[b], aFavor)));   // mais à frente primeiro (mais baixo)
                for (int r = 0; r < col.Count; r++)
                {
                    int k = col[r];
                    // casa da grade com variação de ±10% (não fica em fila) e linha ±3 m
                    float az = (CasaAz(r, c, bC) + Rr() * 0.2f * dAz) * Mathf.Deg2Rad;
                    float el = (ELEV_MIN + (r + 0.5f) * dEl + Rr() * 0.2f * dEl) * Mathf.Deg2Rad;
                    float L = Mathf.Clamp(L0 + Rr() * 6f, LINHA_USO_MIN, LINHA_USO_MAX);
                    float al = L * Mathf.Cos(el) * Mathf.Cos(az), de = L * Mathf.Cos(el) * Mathf.Sin(az), at = L * Mathf.Sin(el);
                    folgas[k] = Escolher(maos[k], aFavor, ocupadas, semente + k, ref al, ref at, ref de, distMin, indices[k]);
                    alcance[k] = al; altura[k] = at; desvio[k] = de;
                }
            }
            // mais quatro voltas: quem ficou apertado procura de novo, agora com a turma toda no céu (nunca piora: o lugar atual entra
            // como primeira opção e fica o mais folgado)
            for (int volta = 1; volta <= 4; volta++)
                for (int k = 0; k < n; k++)
                {
                    if (folgas[k] >= 1f) continue;
                    float al = alcance[k], at = altura[k], de = desvio[k];
                    folgas[k] = Escolher(maos[k], aFavor, ocupadas, semente + k + 7919 * volta, ref al, ref at, ref de, distMin, indices[k]);
                    alcance[k] = al; altura[k] = at; desvio[k] = de;
                }
            for (int k = 0; k < n; k++) if (folgas[k] < 1f) ruins++;
            return ruins;
        }

        /// <summary>Ângulo para o lado (graus) da casa (fileira r, coluna c): fileiras ímpares deslocadas ¼ de coluna (zigue-zague).</summary>
        static float CasaAz(int r, int c, int C) => -LADO_MAX + (c + 0.5f + ((r & 1) == 1 ? 0.25f : -0.25f)) * (2f * LADO_MAX / C);

        /// <summary>Menor distância entre as casas da grade R×C com linha L (mão única na origem).</summary>
        static float MenorNaGrade(int R, int C, float L)
        {
            float m = float.MaxValue, dEl = (ELEV_MAX - ELEV_MIN) / R;
            for (int r1 = 0; r1 < R; r1++) for (int c1 = 0; c1 < C; c1++)
            {
                var p1 = DirCeu(CasaAz(r1, c1, C), ELEV_MIN + (r1 + 0.5f) * dEl) * L;
                for (int r2 = r1; r2 < R; r2++) for (int c2 = 0; c2 < C; c2++)
                {
                    if (r2 == r1 && c2 <= c1) continue;
                    m = Mathf.Min(m, Vector3.Distance(p1, DirCeu(CasaAz(r2, c2, C), ELEV_MIN + (r2 + 0.5f) * dEl) * L));
                }
            }
            return m;
        }

        static Vector3 DirCeu(float azGraus, float elGraus)
        {
            float az = azGraus * Mathf.Deg2Rad, el = elGraus * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(el) * Mathf.Sin(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Cos(az));
        }

        /// <summary>Raio (m) em que uma pipa no ar se afasta da outra (rajada/vento de lado jogou uma para perto da outra).</summary>
        public const float AFASTA_RAIO = 17f;
        const float AFASTA_GANHO = 0.8f, AFASTA_SUAVE = 0.35f;
        /// <summary>De quanto tempo em tempo (s) o Missao recalcula o afastamento.</summary>
        public const float AFASTA_PASSO = 0.2f;

        /// <summary>
        /// Deslocamento do ponto do Rival (Rival.afastar) para longe das pipas a menos de AFASTA_RAIO: quem empina dá um toque para
        /// o lado. Suave (a cada AFASTA_PASSO s anda 35% para o novo), no máximo AFASTA_MAX, quase nada para baixo. O ponto final
        /// (<paramref name="lugar"/> + deslocamento) é conferido de novo: nunca passa da linha usada máxima (sobra carretel) e a
        /// linha até ele tem de estar livre de prédio/fio/árvore (CeuLivre) — senão o deslocamento volta para zero.
        /// <paramref name="todas"/> pode conter a própria pipa (ignorada pela distância zero).
        /// </summary>
        public static Vector3 Afastar(Vector3 minha, Vector3 atual, List<Vector3> todas, Vector3 mao, Vector3 lugar)
        {
            var alvo = Vector3.zero;
            foreach (var o in todas)
            {
                var d = minha - o; float m = d.magnitude;
                if (m >= AFASTA_RAIO || m < 1e-3f) continue;
                alvo += d / m * ((AFASTA_RAIO - m) * AFASTA_GANHO);
            }
            alvo.y = Mathf.Max(alvo.y, -3f);
            if (alvo.magnitude > AFASTA_MAX) alvo = alvo.normalized * AFASTA_MAX;
            var novo = Vector3.Lerp(atual, alvo, AFASTA_SUAVE);
            if (novo.sqrMagnitude < 0.25f) return novo;
            // nova conferência do ponto deslocado: linha máxima e céu livre
            var p = lugar + novo; var r = p - mao; float L = r.magnitude, lim = LINHA_USO_MAX + AFASTA_MAX;
            if (L > lim) { p = mao + r * (lim / L); novo = p - lugar; }
            if (!CeuLivre(mao, p)) return Vector3.Lerp(atual, Vector3.zero, 0.5f);
            return novo;
        }

        /// <summary>Menor razão distância/mínimo contra as outras pipas (≥ 1 = livre). Para cedo quando já ficou ≤ <paramref name="corte"/>.</summary>
        public static float Folga(Vector3 mao, Vector3 alvo, List<Ocupada> outras, float distMin = DIST_MIN, float corte = -1f)
        {
            float f = float.MaxValue;
            foreach (var o in outras)
            {
                f = Mathf.Min(f, Vector3.Distance(alvo, o.alvo) / distMin);
                if (f <= corte) return f;
                if (DistSegSeg(mao, alvo, o.mao, o.alvo) > 24f) continue;   // linhas retas a mais de 24 m: a barriga (≤ 8 m) não aproxima
                f = Mathf.Min(f, DistPontoCurva(alvo, o.mao, o.alvo) / PIPA_LINHA_MIN);
                f = Mathf.Min(f, DistPontoCurva(o.alvo, mao, alvo) / PIPA_LINHA_MIN);
                if (f <= corte) return f;
                float longe = DistCurvas(mao, alvo, o.mao, o.alvo, SOBRA_PLANO, out float pertoMao);
                f = Mathf.Min(f, longe / (LINHAS_MIN + MARGEM_VOO));
                f = Mathf.Min(f, pertoMao / (PERTO_MAO_PLANO * Mathf.Min(LINHAS_MIN + 1f, Vector3.Distance(mao, o.mao)) + 0.01f));
                if (f <= corte) return f;
            }
            return f;
        }

        /// <summary>Barriga (m) do meio da linha, a mesma conta do Pipa.Update (folga = linha que sobra).</summary>
        public static float Barriga(float dist, float sobra) => Mathf.Min(dist * 0.35f, Mathf.Sqrt(Mathf.Max(0f, sobra) * dist) * 0.5f) + dist * 0.01f;

        /// <summary>Ponto da linha com barriga em t (0 = mão, 1 = pipa).</summary>
        public static Vector3 PontoCurva(Vector3 mao, Vector3 pipa, float t, float barriga)
        {
            var p = Vector3.Lerp(mao, pipa, t); p.y -= barriga * 4f * t * (1f - t); return p;
        }

        const int SEG_CURVA = 8;
        static readonly Vector3[] ca = new Vector3[SEG_CURVA + 2], cb = new Vector3[SEG_CURVA + 2];

        /// <summary>Pontos da linha: [0] mão, [1] a LINHA_PERTO_MAO m dela, depois SEG_CURVA trechos até a pipa.</summary>
        static void Curva(Vector3 mao, Vector3 pipa, float sobra, Vector3[] o)
        {
            float d = Vector3.Distance(mao, pipa), b = Barriga(d, sobra), t0 = Mathf.Min(0.5f, LINHA_PERTO_MAO / Mathf.Max(d, 0.01f));
            o[0] = mao;
            for (int i = 0; i <= SEG_CURVA; i++) o[i + 1] = PontoCurva(mao, pipa, Mathf.Lerp(t0, 1f, i / (float)SEG_CURVA), b);
        }

        /// <summary>Menor distância entre duas linhas com barriga a partir de LINHA_PERTO_MAO m de cada mão; em
        /// <paramref name="pertoMao"/> a menor envolvendo o trecho junto da mão.</summary>
        public static float DistCurvas(Vector3 maoA, Vector3 pipaA, Vector3 maoB, Vector3 pipaB, float sobra, out float pertoMao)
        {
            Curva(maoA, pipaA, sobra, ca); Curva(maoB, pipaB, sobra, cb);
            float m = float.MaxValue; pertoMao = float.MaxValue;
            for (int i = 0; i <= SEG_CURVA; i++) for (int j = 0; j <= SEG_CURVA; j++)
            {
                float d = DistSegSeg(ca[i], ca[i + 1], cb[j], cb[j + 1]);
                if (i == 0 || j == 0) pertoMao = Mathf.Min(pertoMao, d); else m = Mathf.Min(m, d);
            }
            return m;
        }

        /// <summary>Distância de um ponto à linha com barriga (planejamento).</summary>
        public static float DistPontoCurva(Vector3 p, Vector3 mao, Vector3 pipa)
        {
            float d = Vector3.Distance(mao, pipa), b = Barriga(d, SOBRA_PLANO), m = float.MaxValue;
            var ant = mao;
            for (int i = 1; i <= SEG_CURVA; i++) { var q = PontoCurva(mao, pipa, i / (float)SEG_CURVA, b); m = Mathf.Min(m, DistPontoSeg(p, ant, q)); ant = q; }
            return m;
        }

        /// <summary>A linha da mão até a pipa (e 3 m além) e a pipa (raio de 3 m) sem prédio, fio, laje ou árvore.</summary>
        public static bool CeuLivre(Vector3 mao, Vector3 alvo)
        {
            var d = alvo - mao; float L = d.magnitude;
            if (L < 2f) return false;
            d /= L;
            if (Physics.Raycast(mao + d * 1.5f, d, L + 1.5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
            return !Physics.CheckSphere(alvo, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
        }

        public static float DistPontoSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a; float l2 = ab.sqrMagnitude;
            float t = l2 > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2) : 0f;
            return Vector3.Distance(p, a + ab * t);
        }

        /// <summary>Menor distância entre os segmentos p1–q1 e p2–q2.</summary>
        public static float DistSegSeg(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
        {
            var d1 = q1 - p1; var d2 = q2 - p2; var r = p1 - p2;
            float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r);
            float s, t;
            if (a <= 1e-8f && e <= 1e-8f) return r.magnitude;
            if (a <= 1e-8f) { s = 0f; t = Mathf.Clamp01(f / e); }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e <= 1e-8f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                else
                {
                    float b = Vector3.Dot(d1, d2), den = a * e - b * b;
                    s = den > 1e-8f ? Mathf.Clamp01((b * f - c * e) / den) : 0f;
                    t = (b * s + f) / e;
                    if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                    else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
                }
            }
            return Vector3.Distance(p1 + d1 * s, p2 + d2 * t);
        }
    }
}
