// t17 rodada18: colisor separado do visual (ColisorSetor / "_colisor") conta como malha visível — é a mesma malha; 3 exemplos de perfil recusado.
// t17 rodada17: tolerância do perfil do degrau 3 cm (colisor separado do meio-fio) e diagnóstico do 'degrau sem malha visível' (o que o raio
// acha em todas as camadas). Base: t17 rodada16 (16/11/2026) — degraus da rodada 14 + a pergunta do coordenador: a escada (pé 171 mm dentro descendo, 65 mm subindo, na
// "pose da escada") é REGRESSÃO do t17 ou já era assim? Cada trecho de ESCADA roda 2 vezes no mesmo lance: COM o ExtraSola da rodada 15
// (PesNoChao.SolaBlender = o aplicado) e SEM (SolaBlender = 1 por reflexão → ExtraSola = 0 → a PoseCalculadaGenies e o IK relativo como
// antes da rodada 14; no lance o PesNoChao fica desligado pela pose, então "SEM" = o estado de antes do t17 na pose da escada). Nada é
// gravado; o valor volta no fim. E o PERFIL DO LANCE: topo visível de cada degrau × o escadas_novas.json (se o desenho do lance estiver
// deslocado da escada que se vê, a pose do json põe a ponta dentro do espelho — "real", mas de dado do lance, não do IK).
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
using System.Collections.Generic; using System.Linq; using System.Text; using System.Reflection;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada22/degraus/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const int MASK = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));   // procura de lugar (mesma máscara da prova 8)
  const float CAM_ALT = 0.6f, CAM_DIST = 2.8f, RAIO_BUSCA = 150f;
  const float TOL_DENTRO = 0.001f, TOL_APOIO = 0.008f, TOL_DESLIZE = 0.010f, TOL_QUADRIL = 0.03f;
  static readonly System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;

  class Trecho { public string nome, tipo, info; public Vector3 S, dir, lado; public float L, quina = -1f, dur; public bool temCam, semExtra, semSalto; }
  static FieldInfo fSola; static float solaOrig = float.NaN;
  static readonly List<Trecho> TR = new List<Trecho>();
  static Transform jogT; static StringBuilder res = new StringBuilder(), med = new StringBuilder();
  static int idx, fase, nFoto, kq; static float t0, ultT, pausaAte, pararAte, yaw0, pitch0, dist0, ultProg, tProg; static bool pp0, encerrar;
  static Key[] teclas = new Key[0];
  static readonly List<bool> veredito = new List<bool>(); static readonly List<string> faltou = new List<string>();

  static PipaVerse.CameraRig Rig() { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); return jg == null ? null : typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jg) as PipaVerse.CameraRig; }
  static void Cartao(bool esconder) { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("revisaoFotos", F); if (f != null && j != null) f.SetValue(j, esconder); }
  static bool DoJogador(Collider c) => jogT != null && c.transform.IsChildOf(jogT);

  // ---------------------------------------------------------------- chão para a procura (qualquer colisor) e chão VISÍVEL (medida)
  static bool Chao(Vector3 p, float sobe, float desce, out RaycastHit h) {
    h = default; bool ok = false; float best = float.MaxValue;
    foreach (var x in Physics.RaycastAll(p + Vector3.up * sobe, Vector3.down, sobe + desce, MASK, QueryTriggerInteraction.Ignore))
      if (!DoJogador(x.collider) && x.distance < best) { best = x.distance; h = x; ok = true; }
    return ok;
  }
  static readonly Dictionary<Collider, bool> cacheVis = new Dictionary<Collider, bool>();
  static bool Visivel(Collider c) {
    if (cacheVis.TryGetValue(c, out bool v)) return v;
    var r = c.GetComponent<Renderer>(); v = r != null && r.enabled;
    // r18: colisor separado do visual pela cidade por partes ("<nome>_colisor" com ColisorSetor; o visual foi para outro objeto/cena,
    // com a MESMA malha no colisor) = malha que se vê. Era por isso que nem a escada de ferro (piso.022_colisor) nem o meio-fio
    // (…_Calcada_colisor) contavam como "visível" (rodada 17: 7631 perfis recusados; escada "sem malha visível 5 de 5").
    if (!v) { var cs = PipaVerse.Mundo.ColisorSetor.De(c); if ((cs != null && cs.materiais != null && cs.materiais.Length > 0) || c.name.EndsWith("_colisor")) v = true; }
    if (!v && c is MeshCollider mc && mc.sharedMesh != null) {
      foreach (var mf in c.transform.parent != null ? c.transform.parent.GetComponentsInChildren<MeshFilter>() : c.GetComponents<MeshFilter>())
        if (mf.sharedMesh == mc.sharedMesh) { var rr = mf.GetComponent<Renderer>(); if (rr != null && rr.enabled) { v = true; break; } }
    }
    cacheVis[c] = v; return v;
  }
  static readonly RaycastHit[] hits = new RaycastHit[12];
  static int mascaraMalha;
  // topo da malha visível do chão na coluna do ponto (o mais alto até 30 cm acima dele); NaN se não há malha visível
  static float Cf(object o, string n) { var f = o?.GetType().GetField(n, F); return f != null && f.GetValue(o) is float x ? x : float.NaN; }
  static float TopoVisivel(Vector3 p) {
    int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.30f, Vector3.down, hits, 0.75f, mascaraMalha, QueryTriggerInteraction.Ignore);
    float y = float.NaN;
    for (int i = 0; i < n; i++) {
      var hc = hits[i].collider; if (hc == null || DoJogador(hc) || hits[i].normal.y < 0.3f || !Visivel(hc)) continue;
      if (float.IsNaN(y) || hits[i].point.y > y) { y = hits[i].point.y; ultimoTopo = hc.name; }
    }
    return y;
  }
  static string ultimoTopo = "", piorTopoE = "", piorTopoD = "";   // r21: em que malha o vértice mais fundo entrou
  static bool Livre(Vector3 o, float raio, Vector3 d, float L) {
    foreach (var x in Physics.SphereCastAll(o, raio, d, L, MASK, QueryTriggerInteraction.Ignore)) if (!DoJogador(x.collider)) return false;
    return true;
  }
  static bool Seco(Vector3 p) { return !(PipaVerse.GTA4.ObjetoDeRua.NivelAgua(p, out float nv) && nv > p.y - 0.05f); }
  static bool PorCamera(Trecho t) {
    var perp = new Vector3(-t.dir.z, 0f, t.dir.x);
    float meioS = t.quina >= 0 ? t.quina : t.L * 0.5f;
    var m0 = t.S + t.dir * meioS; Chao(m0, 1.5f, 3f, out var hm); var m = (hm.collider != null ? hm.point : m0) + Vector3.up * CAM_ALT;
    foreach (var sg in new[] { 1f, -1f }) {
      var lv = perp * sg; var c = m + lv * CAM_DIST;
      if (!Livre(m, 0.15f, lv, CAM_DIST + 0.3f) || Physics.CheckSphere(c, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
      t.lado = lv; t.temCam = true; return true;
    }
    t.temCam = false; return false;
  }

  // ---------------------------------------------------------------- procura
  static List<Vector3> Pontos(Vector3 seed) {
    var cand = new List<(Vector3 p, float d)>();
    for (float dx = -RAIO_BUSCA; dx <= RAIO_BUSCA; dx += 3f) for (float dz = -RAIO_BUSCA; dz <= RAIO_BUSCA; dz += 3f) {
      float dd = Mathf.Sqrt(dx * dx + dz * dz); if (dd > RAIO_BUSCA) continue;
      var hs = Physics.RaycastAll(new Vector3(seed.x + dx, seed.y + 15f, seed.z + dz), Vector3.down, 30f, MASK, QueryTriggerInteraction.Ignore).Where(x => !DoJogador(x.collider)).OrderBy(x => x.distance).ToArray();
      for (int i = 0; i < hs.Length; i++) {
        if (i > 0 && hs[i - 1].point.y - hs[i].point.y < 2.2f) continue;
        if (Mathf.Abs(hs[i].point.y - seed.y) > 4f) break;
        if (!(hs[i].collider is TerrainCollider) && hs[i].normal.y > 0.95f) cand.Add((hs[i].point, dd)); break;
      }
    }
    return cand.OrderBy(x => x.d).Select(x => x.p).ToList();
  }
  // ---------------------------------------------------------------- (rodada12) chão VISÍVEL na coluna, nomes proibidos, candidatas longe
  static bool ChaoVis(Vector3 p, float sobe, float desce, out float y, out Collider col) {
    y = float.NaN; col = null;
    int n = Physics.RaycastNonAlloc(p + Vector3.up * sobe, Vector3.down, hits, sobe + desce, mascaraMalha, QueryTriggerInteraction.Ignore);
    for (int i = 0; i < n; i++) {
      var hc = hits[i].collider; if (hc == null || DoJogador(hc) || hits[i].normal.y < 0.3f || !Visivel(hc)) continue;
      if (float.IsNaN(y) || hits[i].point.y > y) { y = hits[i].point.y; col = hc; }
    }
    return !float.IsNaN(y);
  }
  static readonly string[] PROIBIDO = { "canteiro", "grama", "grass", "terra", "jardim", "vaso", "floreira", "agua", "água", "banco", "mureta", "telha", "muro" };
  static string NomeL(Collider c) => c == null ? "" : (c.name + " " + (c.transform.parent != null ? c.transform.parent.name : "")).ToLowerInvariant();
  static bool Proibido(Collider c) { var n = NomeL(c); return PROIBIDO.Any(x => n.Contains(x) && !(x == "terra" && n.Contains("terrac"))); }
  static bool EhRua(Collider c) { var n = NomeL(c); return n.Contains("rua") || n.Contains("asfalt") || n.Contains("avenida") || n.Contains("estrada"); }
  static readonly Dictionary<string, int> recusas = new Dictionary<string, int>();
  static readonly List<string> exemplosRecusa = new List<string>();
  static void Conta(string k) { if (k.StartsWith("nome proibido")) k = k.Length > 40 ? k.Substring(0, 40) : k; recusas[k] = recusas.TryGetValue(k, out var v) ? v + 1 : 1; }
  const float ESC_ANTES = 1.0f, ESC_DEPOIS = 0.8f, ESC_TOL = 0.20f;
  class Longe { public string tipo, nome; public Vector3 p; public PipaVerse.EscadaDef e; }
  static readonly List<Longe> longe = new List<Longe>(); static readonly HashSet<string> achado = new HashSet<string>();
  static readonly Dictionary<string, List<string>> motivos = new Dictionary<string, List<string>>();
  static int iLonge; static float tLonge, tTentar; static bool emLonge; static Vector3 seedOrig; static float facingOrig;

  static float DistEscada(PipaVerse.EscadaDef e) { var pe = e.Ponto(e.sIni - ESC_ANTES, 0f, e.baseY); return new Vector3(pe.x - seedOrig.x, 0f, pe.z - seedOrig.z).magnitude; }
  static bool EscadaServe(PipaVerse.EscadaDef e, out string porque) {
    var pe = e.Ponto(e.sIni - ESC_ANTES, 0f, e.baseY); var pt = e.Ponto(e.sFim + ESC_DEPOIS, 0f, e.Topo);
    if (!Chao(pe, 0.4f, 0.4f, out var h0)) { porque = $"sem chão {ESC_ANTES:F1} m antes do 1º degrau"; return false; }
    if (Mathf.Abs(h0.point.y - e.baseY) > ESC_TOL) { porque = $"chão do pé a {h0.point.y:F2} m (lance {e.baseY:F2})"; return false; }
    if (!Chao(pt, 0.4f, 0.4f, out var h1)) { porque = $"sem chão {ESC_DEPOIS:F1} m depois do topo"; return false; }
    if (Mathf.Abs(h1.point.y - e.Topo) > ESC_TOL) { porque = $"chão do topo a {h1.point.y:F2} m (lance {e.Topo:F2})"; return false; }
    if (!Seco(pe) || !Seco(pt)) { porque = "molhado"; return false; }
    porque = ""; return true;
  }
  static void PorEscada(PipaVerse.EscadaDef e2) {
    float L = (e2.sFim + ESC_DEPOIS) - (e2.sIni - ESC_ANTES);
    string info = $"lance id {e2.id}: {e2.degraus} degraus, espelho {e2.espelho * 100:F1} cm, piso {e2.piso * 100:F1} cm, base {e2.baseY:F2} topo {e2.Topo:F2}, a {DistEscada(e2):F0} m do início da prova";
    var up = new Trecho { nome = "escada_sobe", tipo = "ESCADA", info = info, S = e2.Ponto(e2.sIni - ESC_ANTES, 0f, e2.baseY), dir = e2.Dir, L = L, quina = ESC_ANTES + (e2.sFim - e2.sIni) * 0.5f, dur = 16f };
    var dn = new Trecho { nome = "escada_desce", tipo = "ESCADA", info = info, S = e2.Ponto(e2.sFim + ESC_DEPOIS, 0f, e2.Topo), dir = -e2.Dir, L = L, quina = ESC_DEPOIS + (e2.sFim - e2.sIni) * 0.5f, dur = 16f };
    PorCamera(up); PorCamera(dn); TR.Add(up); TR.Add(dn);
    // rodada16: perfil do lance (topo visível de cada degrau × json) e as mesmas duas passadas SEM o ExtraSola (estado de antes do t17)
    float piorD = 0f; int piorK = -1, semVis = 0; var difs = new List<string>();
    for (int k = 0; k < e2.degraus; k++) {
      float sk = e2.sIni + (k + 0.5f) * e2.piso, topo = e2.baseY + (k + 1) * e2.espelho;
      if (!ChaoVis(e2.Ponto(sk, 0f, topo), 0.10f, 0.15f, out float yv, out _)) {
        semVis++;
        // r17: o que o raio acha ali em TODAS as camadas (a escada que se vê é Vila_Mapa_Escadas*: grade vazada? outra camada? renderizador?)
        if (semVis <= 2) {
          var hs = Physics.RaycastAll(e2.Ponto(sk, 0f, topo) + Vector3.up * 0.3f, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore).Where(x => !DoJogador(x.collider)).OrderBy(x => x.distance).Take(3)
            .Select(x => $"{x.collider.name}[{LayerMask.LayerToName(x.collider.gameObject.layer)}, renderer {(x.collider.GetComponent<Renderer>() != null ? (x.collider.GetComponent<Renderer>().enabled ? "ligado" : "DESLIGADO") : "não")}, na máscara da câmera {((mascaraMalha >> x.collider.gameObject.layer) & 1) == 1}] y {x.point.y - topo:+0.000;-0.000}");
          difs.Add($"{k + 1}:sem visível (raio em todas as camadas: {string.Join(" | ", hs)})");
        }
        continue;
      }
      float d = yv - topo; if (Mathf.Abs(d) > Mathf.Abs(piorD)) { piorD = d; piorK = k; }
      if (k < 4 || k == e2.degraus - 1) difs.Add($"{k + 1}:{d * 1000:+0;-0}");
    }
    // a quina de cada degrau: onde o topo visível muda (procura de 1 cm ao longo do lance no degrau 2)
    float quinaVis = float.NaN; { float topo2 = e2.baseY + 2 * e2.espelho; for (float sx = e2.sIni + e2.piso * 0.5f; sx < e2.sIni + e2.piso * 2.5f; sx += 0.01f) { if (ChaoVis(e2.Ponto(sx, 0f, topo2), 0.05f, 0.05f, out float yq, out _) && Mathf.Abs(yq - topo2) < 0.03f) { quinaVis = sx; break; } } }
    string perfil = $" | PERFIL do lance (topo visível − json, mm, por degrau): {string.Join(" ", difs)}; pior {piorD * 1000:+0;-0} mm no degrau {piorK + 1}; degraus sem malha visível {semVis} de {e2.degraus}; início do 2º degrau visível em s={quinaVis:F3} m × json {e2.sIni + e2.piso:F3} m (diferença {(quinaVis - (e2.sIni + e2.piso)) * 1000:+0;-0} mm)";
    up.info += perfil; dn.info += perfil;
    foreach (var t0x in new[] { up, dn }) { var c = new Trecho { nome = t0x.nome + "_SEM_t17", tipo = "ESCADA", info = t0x.info + " | SEM o ExtraSola (como antes do t17)", S = t0x.S, dir = t0x.dir, L = t0x.L, quina = t0x.quina, dur = t0x.dur, lado = t0x.lado, temCam = t0x.temCam, semExtra = true }; TR.Add(c); }
  }
  // todas as escadas, da mais perto para a mais longe: a 1ª já carregada que serve; senão as 8 mais perto viram candidatas "longe"
  static void AcharEscada(Vector3 seed) {
    var lista = PipaVerse.Escadas.Todas.Where(e => e.degraus >= 3).OrderBy(DistEscada).ToList();
    if (lista.Count == 0) { faltou.Add("ESCADA: Escadas.Todas vazio"); return; }
    foreach (var e in lista.Take(8)) if (EscadaServe(e, out _)) { PorEscada(e); achado.Add("ESCADA"); return; }
    foreach (var e in lista) longe.Add(new Longe { tipo = "ESCADA", nome = $"lance {e.id} ({DistEscada(e):F0} m)", p = e.Ponto(e.sIni - ESC_ANTES, 0f, e.baseY), e = e });
  }
  static void AcharDegrau(List<Vector3> cand) {
    int testados = 0;
    // 1ª volta: só meio-fio de verdade (lado de baixo = rua/asfalto, de cima não); 2ª: qualquer degrau com colisor = malha visível
    foreach (bool soMeioFio in new[] { true, false })
    foreach (var p in cand.Take(3000)) {
      for (int a = 0; a < 24; a++) {
        var d = Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward;
        if (!Chao(p, 0.6f, 0.6f, out var ha) || !Chao(p + d * 5.5f, 0.6f, 0.6f, out var hb)) { Conta("sem chão numa ponta"); continue; }
        float dh = hb.point.y - ha.point.y; if (Mathf.Abs(dh) < 0.08f || Mathf.Abs(dh) > 0.25f) continue;
        if (Proibido(ha.collider) || Proibido(hb.collider)) { Conta("nome proibido: " + (Proibido(ha.collider) ? ha.collider.name : hb.collider.name)); continue; }
        var cBaixo = dh > 0 ? ha.collider : hb.collider; var cAlto = dh > 0 ? hb.collider : ha.collider;
        if (soMeioFio && !(EhRua(cBaixo) && !EhRua(cAlto))) { Conta("1ª volta: não é rua→calçada"); continue; }
        testados++;
        // perfil a cada 5 cm: colisor e malha VISÍVEL iguais (±1 cm), nada proibido
        var ys = new List<float>(); bool ok = true;
        for (float x = 0f; x <= 5.5f + 1e-3f; x += 0.05f) {
          var q = p + d * x + Vector3.up * (dh > 0 ? Mathf.Max(0f, dh) : 0f);
          if (!Chao(q, 0.6f, 0.9f, out var h) || Proibido(h.collider)) { ok = false; break; }
          if (!ChaoVis(q, 0.6f, 0.9f, out float yv, out var cv) || Proibido(cv) || Mathf.Abs(yv - h.point.y) > 0.03f) {
            if (exemplosRecusa.Count < 3) exemplosRecusa.Add($"ponto {p.ToString("F2")} dir {d.ToString("F2")} em x={x:F2} m: colisor {h.collider.name} y {h.point.y:F3}; visível {(float.IsNaN(yv) ? "NENHUM" : $"{cv?.name} y {yv:F3}")}; diferença {(float.IsNaN(yv) ? float.NaN : (yv - h.point.y) * 1000):F0} mm");
            ok = false; break; }   // r17: 3 cm
          ys.Add(h.point.y);
        }
        if (!ok) { Conta("perfil: colisor ≠ malha visível ou proibido"); continue; }
        float y0 = ys[0], y1 = ys[ys.Count - 1];
        int iq = ys.FindIndex(y => Mathf.Abs(y - y0) > 0.015f); if (iq < 0) continue;
        int fq = ys.FindLastIndex(y => Mathf.Abs(y - y1) > 0.015f); if (fq < 0) fq = iq;
        if ((fq - iq) * 0.05f > 0.15f) continue;                                  // salto em ≤ 15 cm
        float xq = iq * 0.05f; if (xq < 2.5f || 5.5f - xq < 2.0f) continue;      // plano 2,5 m antes e 2 m depois
        if (ys.Take(iq).Any(y => Mathf.Abs(y - y0) > 0.015f) || ys.Skip(fq + 1).Any(y => Mathf.Abs(y - y1) > 0.015f)) continue;
        var quina = p + d * xq;
        if (PipaVerse.Escadas.Achar(new Vector3(quina.x, Mathf.Min(y0, y1), quina.z), out _, out _) != null) continue;
        if (!Seco(p) || !Seco(p + d * 5.5f)) continue;
        var baixo = dh > 0 ? p : p + d * 5.5f; var dirSobe = dh > 0 ? d : -d; float sQ = dh > 0 ? xq : 5.5f - xq;
        var alto = baixo + dirSobe * 5.5f; alto.y = Mathf.Max(y0, y1); baixo.y = Mathf.Min(y0, y1);
        if (!Livre(baixo + Vector3.up * 0.95f, 0.3f, dirSobe, 5.5f) || !Livre(alto + Vector3.up * 0.95f, 0.3f, -dirSobe, 5.5f)) { Conta("caminho com obstáculo"); continue; }
        string info = $"{(soMeioFio ? "MEIO-FIO rua→calçada" : "degrau")}: desnível {Mathf.Abs(dh) * 100:F1} cm, quina em {quina.ToString("F2")}, direção de subida {dirSobe.ToString("F2")}, superfícies {cBaixo.name} → {cAlto.name} (colisor × malha visível ≤ 3 cm em todo o perfil)";
        var up = new Trecho { nome = "degrau_sobe", tipo = "DEGRAU", info = info, S = baixo, dir = dirSobe, L = 5.0f, quina = sQ, dur = 6f };
        var dn = new Trecho { nome = "degrau_desce", tipo = "DEGRAU", info = info, S = alto, dir = -dirSobe, L = 5.0f, quina = 5.5f - sQ, dur = 6f };
        PorCamera(up); PorCamera(dn); TR.Add(up); TR.Add(dn); foreach (var t0x in new[] { up, dn }) TR.Add(new Trecho { nome = t0x.nome + "_SEM_t17", tipo = t0x.tipo, info = t0x.info + " | SEM o ExtraSola", S = t0x.S, dir = t0x.dir, L = t0x.L, quina = t0x.quina, dur = t0x.dur, lado = t0x.lado, temCam = t0x.temCam, semExtra = true }); foreach (var t0x in new[] { up, dn }) TR.Add(new Trecho { nome = t0x.nome + "_SEM_SALTO", tipo = t0x.tipo, info = t0x.info + " | SEM a compensação do salto da cápsula (PesNoChao.T17CompensaSalto = false)", S = t0x.S, dir = t0x.dir, L = t0x.L, quina = t0x.quina, dur = t0x.dur, lado = t0x.lado, temCam = t0x.temCam, semSalto = true }); return;
      }
    }
    foreach (var ex in exemplosRecusa) res.AppendLine("  perfil recusado (exemplo): " + ex);
    faltou.Add($"DEGRAU: nenhum meio-fio/degrau de 8–25 cm reto, livre e com malha visível = colisor até {RAIO_BUSCA:F0} m ({cand.Count} pontos, {testados} perfis testados; recusas: {string.Join(", ", recusas.OrderByDescending(k => k.Value).Take(8).Select(k => $"{k.Key} ×{k.Value}"))})");
  }
  // rampa reta 3–12° de ≥ 3 m (6 / 4,5 / 3 m), colisor = malha visível; entrada e saída planas de 1 m quando houver
  static bool AcharRampa(Vector3 seed, float raio, float passo, out string porque) {
    var incl = new List<RaycastHit>();
    for (float dx = -raio; dx <= raio; dx += passo) for (float dz = -raio; dz <= raio; dz += passo) {
      if (dx * dx + dz * dz > raio * raio) continue;
      if (!Chao(new Vector3(seed.x + dx, seed.y + 4f, seed.z + dz), 0f, 8f, out var h)) {
        // rodada14: a rampa pode estar só na camada da câmera (fora da MASK da procura): olha a malha visível também
        if (!Physics.Raycast(new Vector3(seed.x + dx, seed.y + 4f, seed.z + dz), Vector3.down, out h, 8f, mascaraMalha, QueryTriggerInteraction.Ignore) || DoJogador(h.collider)) continue;
      }
      float ang = Mathf.Acos(Mathf.Clamp(h.normal.y, -1f, 1f)) * Mathf.Rad2Deg; if (ang < 3f || ang > 12f || h.collider is TerrainCollider) continue;
      if (Proibido(h.collider)) continue;
      incl.Add(h);
    }
    int testados = 0;
    foreach (float L in new[] { 6f, 4.5f, 3f })
    foreach (var h in incl.OrderBy(x => (x.point - seed).sqrMagnitude)) {
      float ang = Mathf.Acos(Mathf.Clamp(h.normal.y, -1f, 1f)) * Mathf.Rad2Deg;
      var sobe = new Vector3(-h.normal.x, 0f, -h.normal.z).normalized; testados++;
      var ini = h.point - sobe * (L * 0.5f); bool ok = true; float tg = Mathf.Tan(ang * Mathf.Deg2Rad);
      var lat = new Vector3(-sobe.z, 0f, sobe.x);
      foreach (float l in new[] { -0.3f, 0f, 0.3f }) {
        for (float x = 0f; x <= L + 1e-3f && ok; x += 0.25f) {
          var esperado = h.point.y + (x - L * 0.5f) * tg; var q = ini + sobe * x + lat * l + Vector3.up * (esperado - ini.y);
          if (!ChaoVis(q, 0.5f, 0.5f, out float yv, out var cv) || Proibido(cv) || Mathf.Abs(yv - esperado) > 0.01f) ok = false;   // r14: a malha visível manda
          else if (Chao(q, 0.5f, 0.5f, out var hx) && Mathf.Abs(hx.point.y - esperado) > 0.03f) ok = false;   // e nenhum colisor de outra altura
        }
        if (!ok) break;
      }
      if (!ok) continue;
      var baixo = ini; baixo.y = h.point.y - L * 0.5f * tg; var alto = h.point + sobe * (L * 0.5f);
      if (!Seco(baixo) || !Seco(alto)) continue;
      if (PipaVerse.Escadas.Achar(h.point, out _, out _) != null) continue;
      bool livre = true;
      for (float x = 0f; x <= L && livre; x += 1f) { var c = baixo + sobe * x + Vector3.up * (x * tg + 0.95f); if (Physics.CheckSphere(c, 0.3f, MASK, QueryTriggerInteraction.Ignore)) livre = false; }
      if (!livre) continue;
      float pre = 0f;
      if (Chao(baixo - sobe * 1f, 0.3f, 0.3f, out var hp) && Mathf.Abs(hp.point.y - baixo.y) < 0.04f && Chao(alto + sobe * 1f, 0.3f, 0.3f, out var hq) && Mathf.Abs(hq.point.y - alto.y) < 0.04f &&
          !Physics.CheckSphere(baixo - sobe * 0.5f + Vector3.up * 0.95f, 0.3f, MASK, QueryTriggerInteraction.Ignore) && !Physics.CheckSphere(alto + sobe * 0.5f + Vector3.up * 0.95f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) pre = 1f;
      string info = $"inclinação {ang:F1}° por {L:F1} m retos (+{pre:F0} m plano antes e depois), meio em {h.point.ToString("F2")}, subida {sobe.ToString("F2")}, superfície {h.collider.name}";
      var up = new Trecho { nome = "rampa_sobe", tipo = "RAMPA", info = info, S = baixo - sobe * pre, dir = sobe, L = L + 2f * pre, quina = pre + L * 0.5f, dur = 8f };
      var dn = new Trecho { nome = "rampa_desce", tipo = "RAMPA", info = info, S = alto + sobe * pre, dir = -sobe, L = L + 2f * pre, quina = pre + L * 0.5f, dur = 8f };
      PorCamera(up); PorCamera(dn); TR.Add(up); TR.Add(dn); foreach (var t0x in new[] { up, dn }) TR.Add(new Trecho { nome = t0x.nome + "_SEM_t17", tipo = t0x.tipo, info = t0x.info + " | SEM o ExtraSola", S = t0x.S, dir = t0x.dir, L = t0x.L, quina = t0x.quina, dur = t0x.dur, lado = t0x.lado, temCam = t0x.temCam, semExtra = true }); porque = ""; return true;
    }
    porque = $"nenhum chão reto inclinado 3–12° de ≥ 3 m, livre, com malha visível = colisor, até {raio:F0} m de {seed.ToString("F0")} ({incl.Count} pontos inclinados, {testados} perfis)";
    return false;
  }
  // rampas da cena pelo nome (Rampas_LajeNova, Entrada_Rampa_L/O, Palco_rampa…; corrimão/guarda fora): as 8 mais perto viram candidatas
  static void RampasPorNome() {
    var vistos = new List<Vector3>(); var lista = new List<Longe>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (mf == null || mf.sharedMesh == null) continue; var n = mf.name.ToLowerInvariant();
      if (!n.Contains("rampa") || n.Contains("guarda") || n.Contains("corrimao") || n.Contains("corrimão")) continue;
      var b = mf.sharedMesh.bounds; var c = mf.transform.TransformPoint(b.center); var topo = mf.transform.TransformPoint(b.center + Vector3.up * b.extents.y);
      var p = new Vector3(c.x, Mathf.Max(c.y, topo.y), c.z);
      if (vistos.Any(v => (v - p).sqrMagnitude < 25f)) continue; vistos.Add(p);
      lista.Add(new Longe { tipo = "RAMPA", nome = $"{mf.name} ({(p - seedOrig).magnitude:F0} m)", p = p });
    }
    // rampas conhecidas pelas coordenadas do rampas_criar.cs (Rampas_LajeNova) — servem mesmo se o objeto não existe agora no Play
    lista.Add(new Longe { tipo = "RAMPA", nome = "Rampa_LN_Sul (coordenada)", p = new Vector3(-60f, 0.15f, 170.3f) });
    lista.Add(new Longe { tipo = "RAMPA", nome = "Rampa_LN_Leste (coordenada)", p = new Vector3(165f, 0.15f, 231.2f) });
    longe.AddRange(lista.OrderBy(x => (x.p - seedOrig).sqrMagnitude).Take(8));
  }
  // leva o jogador a cada candidata longe, segura no lugar até o chão carregar e confere de novo (até 12 s cada)
  static bool BuscarLonge(PipaVerse.Jogador jog) {
    var rg = Rig();
    while (true) {
      if (!emLonge) {
        iLonge++;
        while (iLonge < longe.Count && achado.Contains(longe[iLonge].tipo)) iLonge++;
        if (iLonge >= longe.Count) {
          foreach (var tp in longe.Select(x => x.tipo).Distinct().ToList())
            if (!achado.Contains(tp) && !faltou.Any(f => f.StartsWith(tp))) faltou.Add($"{tp}: nenhuma candidata serviu ({string.Join("; ", motivos.TryGetValue(tp, out var ms) ? ms : new List<string>())})");
          return false;
        }
        var L0 = longe[iLonge]; teclas = new Key[0];
        if (rg != null) rg.retrato = null;
        Time.captureDeltaTime = 0f;   // esperando a cidade carregar: relógio real (o 1/60 volta no Iniciar do trecho)
        jog.Teleportar(L0.p + Vector3.up * 0.3f); Physics.SyncTransforms();
        tLonge = Time.time; tTentar = Time.time + 1.5f; emLonge = true;
        return true;
      }
      var c = longe[iLonge];
      if (!Chao(c.p, 1.0f, 3f, out _)) { jog.Teleportar(c.p + Vector3.up * 0.3f); Physics.SyncTransforms(); }   // chão ainda não carregou: segura
      if (Time.time < tTentar) return true;
      string porque; bool ok;
      if (c.tipo == "ESCADA") { ok = EscadaServe(c.e, out porque); if (ok) PorEscada(c.e); }
      else ok = AcharRampa(c.p, 12f, 1f, out porque);
      if (ok) {
        achado.Add(c.tipo); emLonge = false; cacheVis.Clear();
        res.AppendLine($"  {c.tipo} (longe, depois de levar o jogador até lá e esperar {Time.time - tLonge:F1} s): {c.nome}; {TR[TR.Count - 1].info}; câmera de lado {(TR[TR.Count - 1].temCam ? "sim" : "não")}");
        Gravar(); Iniciar(jog); return true;
      }
      bool carregou = Chao(c.p, 1.0f, 3f, out _) || (c.tipo == "ESCADA" && Chao(c.e.Ponto((c.e.sIni + c.e.sFim) * 0.5f, 0f, c.e.baseY + 3f), 1f, 4f, out _));
      if (Time.time - tLonge > 12f || (carregou && Time.time - tLonge > 2.5f)) {
        if (!motivos.ContainsKey(c.tipo)) motivos[c.tipo] = new List<string>();
        motivos[c.tipo].Add($"{c.nome}: {porque}"); emLonge = false; continue;
      }
      tTentar = Time.time + 0.5f; return true;
    }
  }

  // ---------------------------------------------------------------- teclas reais (mesmo método do a9_zb.cs / prova8)
  static void B() {
    var kb = Keyboard.current; if (kb == null) return;
    if (!Application.isPlaying || encerrar) { InputSystem.onBeforeUpdate -= B; InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, teclas.Length > 0 ? new KeyboardState(teclas) : new KeyboardState(), InputUpdateType.Dynamic);
  }

  // ---------------------------------------------------------------- vértices dos pés
  static SkinnedMeshRenderer[] smrs; static List<int>[] idxE, idxD; static Mesh malha;
  static void EscolherVertices(Animator an) {
    smrs = an.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.sharedMesh != null && s.gameObject.activeInHierarchy).ToArray();
    idxE = new List<int>[smrs.Length]; idxD = new List<int>[smrs.Length];
    var pE = an.GetBoneTransform(HumanBodyBones.LeftFoot).position; var pD = an.GetBoneTransform(HumanBodyBones.RightFoot).position;
    var bE = new HashSet<Vector3Int>(); var bD = new HashSet<Vector3Int>();
    for (int s = 0; s < smrs.Length; s++) {
      idxE[s] = new List<int>(); idxD[s] = new List<int>();
      smrs[s].BakeMesh(malha, true); var mt = smrs[s].transform.localToWorldMatrix; var vs = malha.vertices;
      for (int i = 0; i < vs.Length; i++) {
        var v = mt.MultiplyPoint3x4(vs[i]);
        float ex = v.x - pE.x, ez = v.z - pE.z, dx = v.x - pD.x, dz = v.z - pD.z; float e2 = ex * ex + ez * ez, d2 = dx * dx + dz * dz;
        // só a parte do pé/calçado: perto do osso do pé (no plano), abaixo do tornozelo + 2 cm, do lado deste pé; 1 vértice por cm³
        if (e2 < 0.18f * 0.18f && e2 < d2 && v.y < pE.y + 0.02f && bE.Add(Vector3Int.FloorToInt(v * 100f))) idxE[s].Add(i);
        if (d2 < 0.18f * 0.18f && d2 < e2 && v.y < pD.y + 0.02f && bD.Add(Vector3Int.FloorToInt(v * 100f))) idxD[s].Add(i);
      }
    }
    // no máximo ~700 por pé (amostra uniforme)
    foreach (var L in new[] { idxE, idxD }) { int tot = L.Sum(x => x.Count); if (tot <= 700) continue; int passo = Mathf.CeilToInt(tot / 700f); for (int s = 0; s < L.Length; s++) L[s] = L[s].Where((x, k) => k % passo == 0).ToList(); }
  }
  // por pé: (mais dentro do chão (+) / sola mais baixa sobre o chão, nº de vértices com malha embaixo, nº total)
  static void MedirPes(out float dentroE, out float gapE, out float dentroD, out float gapD, out int semE, out int semD, out Vector3 ondeE, out Vector3 ondeD) {
    dentroE = dentroD = float.NegativeInfinity; gapE = gapD = float.PositiveInfinity; semE = semD = 0; ondeE = ondeD = Vector3.zero;
    for (int s = 0; s < smrs.Length; s++) {
      if (smrs[s] == null) continue;
      smrs[s].BakeMesh(malha, true); var mt = smrs[s].transform.localToWorldMatrix; var vs = malha.vertices;
      for (int k = 0; k < 2; k++) {
        var L = k == 0 ? idxE[s] : idxD[s];
        foreach (var i in L) {
          if (i >= vs.Length) continue;
          var v = mt.MultiplyPoint3x4(vs[i]); float y = TopoVisivel(v);
          if (float.IsNaN(y)) { if (k == 0) semE++; else semD++; continue; }
          float dentro = y - v.y, gap = v.y - y;
          if (k == 0) { if (dentro > dentroE) { dentroE = dentro; ondeE = v; piorTopoE = ultimoTopo; } gapE = Mathf.Min(gapE, gap); }
          else { if (dentro > dentroD) { dentroD = dentro; ondeD = v; piorTopoD = ultimoTopo; } gapD = Mathf.Min(gapD, gap); }
        }
      }
    }
  }

  // ---------------------------------------------------------------- prova
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    var rg = Rig(); if (rg == null) return "sem CameraRig";
    var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); if (dlg != null && dlg.Ativo) return "ABORTADO: diálogo aberto — rode db_modo_livre.cs e fechar_dialogo.cs antes";
    jogT = jog.transform; cacheVis.Clear(); TR.Clear(); veredito.Clear(); faltou.Clear(); mascaraMalha = PipaVerse.Tri.MascaraCamera;
    if (malha == null) malha = new Mesh();
    System.IO.Directory.CreateDirectory(PASTA + "fotos");
    foreach (var f in System.IO.Directory.GetFiles(PASTA + "fotos", "t17r22_*.png")) System.IO.File.Delete(f);
    res.Clear(); res.AppendLine($"t17 rodada22 prova DEGRAUS {System.DateTime.Now:HH:mm:ss}; jogador em {jog.transform.position.ToString("F2")}; andar {jog.andar:F1} m/s");
    var seed = jog.transform.position; seedOrig = seed; facingOrig = jog.facing;
    longe.Clear(); achado.Clear(); motivos.Clear(); recusas.Clear(); exemplosRecusa.Clear(); iLonge = -1; emLonge = false;
    AcharEscada(seed);
    var cand = Pontos(seed);
    AcharDegrau(cand);
    if (AcharRampa(seed, RAIO_BUSCA, 2f, out string porqueR)) achado.Add("RAMPA"); else RampasPorNome();
    res.AppendLine($"  procura até {RAIO_BUSCA:F0} m: {cand.Count} pontos de chão; trechos: {string.Join(", ", TR.Select(t => t.nome))}");
    foreach (var t in TR.Where((x, i) => i % 2 == 0)) res.AppendLine($"  {t.tipo}: {t.info}; câmera de lado {(t.temCam ? "sim" : "não (sem lugar livre: fica a câmera de seguir)")}");
    foreach (var f in faltou) res.AppendLine("  NÃO ACHADO — " + f);
    foreach (var tp in longe.Select(x => x.tipo).Distinct()) res.AppendLine($"  {tp}: nenhuma já carregada perto; depois dos trechos daqui o jogador vai até as candidatas: {string.Join(", ", longe.Where(x => x.tipo == tp).Select(x => x.nome))}");
    if (TR.Count == 0 && longe.Count == 0) { res.AppendLine("T17_DEGRAUS=FALHOU (nenhum trecho achado; jogador não foi movido)"); res.AppendLine("FIM"); Gravar(); return res.ToString(); }
    yaw0 = rg.yaw; pitch0 = rg.pitch; dist0 = rg.distancia; pp0 = rg.primeiraPessoa; rg.primeiraPessoa = false;
    Time.captureDeltaTime = 1f / 60f;
    encerrar = false; teclas = new Key[0]; InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    idx = -1; Proximo(jog);
    EditorApplication.update -= Q; EditorApplication.update += Q;
    Gravar();
    return "prova DEGRAUS t17 começou (relógio 1/60, até ~70 s de jogo): " + string.Join(", ", TR.Select(t => t.nome)) + " — resultado em " + PASTA + "prova_degraus_resumo.txt";
  }
  static void Segurar() {
    var rg = Rig(); if (rg == null || idx < 0 || idx >= TR.Count) return;
    var t = TR[idx];
    rg.primeiraPessoa = false; rg.yaw = Mathf.Atan2(-t.dir.z, -t.dir.x);   // Direita() = (−cos yaw, 0, −sin yaw) = dir → a tecla D anda pelo caminho
    if (t.temCam) { float m = t.quina >= 0 ? t.quina : t.L * 0.5f; var c = t.S + t.dir * m; Chao(c, 1.5f, 3f, out var h); rg.retrato = ((h.collider != null ? h.point : c) + Vector3.up * CAM_ALT, t.lado, CAM_DIST); }
    else rg.retrato = null;
    Cartao(true);
  }
  static void Proximo(PipaVerse.Jogador jog) { idx++; Iniciar(jog); }
  static void Iniciar(PipaVerse.Jogador jog) {
    Time.captureDeltaTime = 1f / 60f;
    if (fSola == null) { fSola = typeof(PipaVerse.PesNoChao).GetField("SolaBlender", F); if (fSola != null && float.IsNaN(solaOrig)) solaOrig = (float)fSola.GetValue(null); }
    if (fSola != null && idx >= 0 && idx < TR.Count) fSola.SetValue(null, TR[idx].semExtra ? 1f : solaOrig);
    { var fs = typeof(PipaVerse.PesNoChao).GetField("T17CompensaSalto", F); if (fs != null && idx >= 0 && idx < TR.Count) fs.SetValue(null, !TR[idx].semSalto); }   // r22
    fase = 0; nFoto = 0; kq = 0; t0 = -1f; ultT = -1f; med.Clear(); teclas = new Key[0]; linhas.Clear();
    if (idx >= TR.Count) return;
    var t = TR[idx];
    jog.Teleportar(t.S + Vector3.up * 0.05f); Physics.SyncTransforms();
    jog.facing = PipaVerse.Tri.YawDe(t.dir); jog.transform.rotation = PipaVerse.Tri.Rot(jog.facing);
    Segurar();
    pausaAte = Time.time + 1.0f; ultProg = 0f; tProg = 0f;
  }
  struct Amostra { public float t, dE, gE, dD, gD, hq, prog; public Vector3 tE, tD, oE, oD; public int sE, sD; public string anim, topoE, topoD; public bool pose, rel, tecla; }
  static readonly List<Amostra> linhas = new List<Amostra>();
  static void Q() {
    var jog = PipaVerse.Jogador.Atual;
    if (!Application.isPlaying || jog == null) { Encerrar(null, "ABORTADO: Play parou no meio"); return; }
    float t = Time.time; if (t == ultT) return; ultT = t;
    if (idx >= TR.Count) { if (BuscarLonge(jog)) return; Encerrar(jog, null); return; }
    var tr = TR[idx]; Segurar();
    var an = jog.personagem != null ? jog.personagem.Animator : null;
    // o avatar visível do Genies (onde estão os ossos que o PesNoChao mexe)
    // rodada14: o avatar VISÍVEL (há dois PesNoChao com raiz = jogador: o do motor escondido e o do Genies) — Animator humano com mais
    // malha ligada que a câmera vê; o PesNoChao é o desse Animator
    Animator anV = null; { int melhor = -1; foreach (var an0 in jog.GetComponentsInChildren<Animator>()) { if (!an0.isHuman || !an0.gameObject.activeInHierarchy) continue;
      int nv = an0.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.isVisible && s.sharedMesh != null).Sum(s => s.sharedMesh.vertexCount); if (nv > melhor) { melhor = nv; anV = an0; } } }
    var pes = Object.FindObjectsByType<PipaVerse.PesNoChao>(FindObjectsSortMode.None).FirstOrDefault(p => p.raiz == jog.transform && anV != null && (anV.transform.IsChildOf(p.transform) || p.transform.IsChildOf(anV.transform)));
    if (anV == null) anV = an;
    if (fase == 0) { if (t >= pausaAte) { fase = 1; t0 = t; EscolherVertices(anV); teclas = new[] { Key.D }; } return; }
    float tt = t - t0;
    MedirPes(out float dE, out float gE, out float dD, out float gD, out int sE, out int sD, out var oE, out var oD);
    var a = new Amostra { t = tt, dE = dE, gE = gE, dD = dD, gD = gD, sE = sE, sD = sD, oE = oE, oD = oD,
      tE = anV.GetBoneTransform(HumanBodyBones.LeftFoot).position, tD = anV.GetBoneTransform(HumanBodyBones.RightFoot).position,
      hq = anV.GetBoneTransform(HumanBodyBones.Hips).position.y, prog = Vector3.Dot(jog.transform.position - tr.S, tr.dir),
      topoE = piorTopoE, topoD = piorTopoD, anim = jog.personagem != null ? jog.personagem.Animacao : "?", pose = jog.PoseAtiva, rel = jog.personagem != null && jog.personagem.Animacao == "andar_jogador", tecla = teclas.Length > 0 };
    linhas.Add(a);
    med.AppendLine(string.Format(ci, "{0:F4} q {1} prog {2:F3} pos {3:F4} {4:F4} {5:F4} dentroE {6:F4} gapE {7:F4} semE {8} dentroD {9:F4} gapD {10:F4} semD {11} tor_e {12:F4} {13:F4} {14:F4} tor_d {15:F4} {16:F4} {17:F4} quadril {18:F4} anim {19} pose {20} rel {21} tecla {22}",
      tt, Time.frameCount, a.prog, jog.transform.position.x, jog.transform.position.y, jog.transform.position.z, dE, gE, sE, dD, gD, sD, a.tE.x, a.tE.y, a.tE.z, a.tD.x, a.tD.y, a.tD.z, a.hq, a.anim, a.pose ? 1 : 0, a.rel ? 1 : 0, a.tecla ? 1 : 0) + (pes != null ? string.Format(ci, " ik chaoE {0:F4} chaoD {1:F4} apoioE {2:F2} apoioD {3:F2} offQ {4:F4} | {5}", Cf(pes, "chaoE"), Cf(pes, "chaoD"), Cf(pes, "apoioE"), Cf(pes, "apoioD"), Cf(pes, "offQuadril"), pes.depuracao) : ""));
    if (fase == 1) {
      // fotos perto da quina / no meio do lance (a cada 8 quadros, até 6)
      float alvoF = tr.quina >= 0 ? tr.quina : tr.L * 0.5f;
      if (Mathf.Abs(a.prog - alvoF) < (tr.tipo == "ESCADA" ? 1.5f : 0.9f) && nFoto < 6 && kq % 8 == 0) { nFoto++; ScreenCapture.CaptureScreenshot(PASTA + $"fotos/t17r22_{tr.nome}_{nFoto:00}.png"); }
      kq++;
      if (a.prog > ultProg + 0.05f) { ultProg = a.prog; tProg = tt; }
      if (a.prog >= tr.L || tt >= tr.dur || tt - tProg > 2.5f) { teclas = new Key[0]; fase = 2; pararAte = t + 0.8f; if (a.prog < tr.L - 0.3f) tr.info += $" | PAROU em {a.prog:F2} de {tr.L:F1} m"; }
      return;
    }
    if (fase == 2 && t >= pararAte) { Resumo(tr); Proximo(jog); }
  }
  static void Resumo(Trecho tr) {
    System.IO.File.WriteAllText(PASTA + "med_" + tr.nome + ".txt", med.ToString());
    var A = linhas; bool ok = true; var sb = new StringBuilder();
    float chegou = A.Count > 0 ? A.Max(x => x.prog) : 0f;
    sb.AppendLine($"== {tr.nome} ({tr.tipo}): {A.Count} quadros a 60 Hz, andou {chegou:F2} de {tr.L:F1} m; animações {string.Join(",", A.Select(x => x.anim).Distinct())}; " +
      $"quadros com pose calculada da escada {A.Count(x => x.pose)}, com IK relativo (andar_jogador) {A.Count(x => x.rel)}; fotos {nFoto}");
    if (chegou < tr.L - 0.3f) { ok = false; sb.AppendLine($"   FALHA: não chegou ao fim do trecho ({tr.info})"); }
    // r19: quadros PARADOS (antes de andar / depois de soltar a tecla) à parte: em que chão o jogador parou (plano ±1 cm num círculo de
    // 0,4 m em volta de cada pé?) e quanto entra ali — o critério de passar é o dos quadros andando
    {
      var par = A.Where(x => !x.tecla || x.anim.StartsWith("idle")).ToList();
      if (par.Count > 0) {
        float pd = par.Max(x => Mathf.Max(float.IsInfinity(x.dE) ? 0f : x.dE, float.IsInfinity(x.dD) ? 0f : x.dD));
        var jg = PipaVerse.Jogador.Atual; bool plano = true; float dmax = 0f;
        if (jg != null) { var b = jg.transform.position; for (int k = 0; k < 12; k++) { var q = b + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * 0.4f; float y = TopoVisivel(q + Vector3.up * 0.05f); if (float.IsNaN(y)) continue; dmax = Mathf.Max(dmax, Mathf.Abs(y - b.y)); } plano = dmax <= 0.01f; }
        sb.AppendLine($"   PARADO ({par.Count} quadros: antes de andar e depois de soltar): mais dentro {pd * 1000:F1} mm; chão onde parou {(plano ? "plano" : $"NÃO plano (desnível {dmax * 1000:F0} mm a 0,4 m: borda/quina)")} — não conta para o veredito do trecho");
      }
    }
    A = A.Where(x => x.tecla && !x.anim.StartsWith("idle")).ToList();
    // (1) nada dentro
    foreach (var (nome, dentro, sem, onde) in new[] { ("esq", (System.Func<Amostra, float>)(x => x.dE), (System.Func<Amostra, int>)(x => x.sE), (System.Func<Amostra, Vector3>)(x => x.oE)),
                                                       ("dir", (System.Func<Amostra, float>)(x => x.dD), (System.Func<Amostra, int>)(x => x.sD), (System.Func<Amostra, Vector3>)(x => x.oD)) }) {
      var val = A.Where(x => !float.IsInfinity(dentro(x))).ToList();
      if (val.Count == 0) { ok = false; sb.AppendLine($"   pé {nome}: SEM MALHA VISÍVEL do chão sob o pé — não medido"); continue; }
      var pior = val.OrderByDescending(x => dentro(x)).First(); int ruins = val.Count(x => dentro(x) > TOL_DENTRO);
      bool okd = ruins == 0; ok = ok && okd;
      sb.AppendLine($"   pé {nome}: mais dentro do chão {Mathf.Max(0f, dentro(pior)) * 1000:F1} mm (t {pior.t:F2} s, prog {pior.prog:F2} m, anim {pior.anim}{(pior.pose ? ", pose da escada" : "")}, vértice {onde(pior).ToString("F3")} dentro de \"{(nome == "esq" ? pior.topoE : pior.topoD)}\"); " +
        $"quadros com algo dentro > 1 mm: {ruins} {(okd ? "OK" : "FALHA")}; vértices sem malha visível embaixo: até {A.Max(x => sem(x))}");
    }
    // (2) apoio: sola ≤ 8 mm e deslize ≤ 1 cm
    foreach (var (nome, tor, gap) in new[] { ("esq", (System.Func<Amostra, Vector3>)(x => x.tE), (System.Func<Amostra, float>)(x => x.gE)), ("dir", (System.Func<Amostra, Vector3>)(x => x.tD), (System.Func<Amostra, float>)(x => x.gD)) }) {
      var par = new bool[A.Count];
      for (int i = 1; i < A.Count; i++) { var d = tor(A[i]) - tor(A[i - 1]); d.y = 0f; par[i] = d.magnitude * 60f < 0.25f && gap(A[i]) < 0.03f; }
      var aps = new List<string>(); bool okA = true; int i0 = 1, n = 0;
      while (i0 < A.Count) {
        if (!par[i0]) { i0++; continue; }
        int j = i0; while (j < A.Count && par[j]) j++;
        if (j - i0 >= 4 && A.Skip(i0).Take(j - i0).Any(x => x.tecla)) {
          var w = A.Skip(i0).Take(j - i0).ToList(); var p0 = tor(w[0]); float desl = w.Max(x => { var d = tor(x) - p0; d.y = 0f; return d.magnitude; });
          float gmin = w.Min(x => gap(x)), gmax = w.Max(x => gap(x));
          bool okw = desl <= TOL_DESLIZE && gmin >= -TOL_DENTRO && gmax <= TOL_APOIO; okA = okA && okw; n++;
          if (!okw || aps.Count < 6) aps.Add($"{(okw ? "" : "FORA ")}{w[0].t:F2}–{w[w.Count - 1].t:F2} s prog {w[0].prog:F2} m: deslize {desl * 100:F1} cm, sola {gmin * 1000:F1}…{gmax * 1000:F1} mm{(w[0].pose ? " (pose escada)" : w[0].rel ? " (IK relativo)" : "")}");
        }
        i0 = j;
      }
      if (n < 2) { okA = false; aps.Add($"só {n} apoio(s) achado(s)"); }
      ok = ok && okA;
      sb.AppendLine($"   pé {nome} — apoios andando ({n}): {string.Join("; ", aps)} {(okA ? "OK" : "FALHA")}");
    }
    // (3) quadril sem pulo
    float dq = 0f; int iq = 0; for (int i = 1; i < A.Count; i++) { float d = Mathf.Abs(A[i].hq - A[i - 1].hq); if (d > dq) { dq = d; iq = i; } }
    bool okq = dq <= TOL_QUADRIL; ok = ok && okq;
    if (A.Count > 1) sb.AppendLine($"   quadril: maior Δy entre quadros {dq * 100:F1} cm (t {A[iq].t:F2} s, prog {A[iq].prog:F2} m, anim {A[iq].anim}) {(okq ? "OK" : "FALHA")}");
    sb.AppendLine($"   => {tr.nome} {(ok ? "PASSOU" : "FALHOU")}");
    res.Append(sb); veredito.Add(ok); Gravar();
  }
  static void Encerrar(PipaVerse.Jogador jog, string motivo) {
    EditorApplication.update -= Q;
    Time.captureDeltaTime = 0f; teclas = new Key[0]; encerrar = true;
    if (fSola != null && !float.IsNaN(solaOrig)) fSola.SetValue(null, solaOrig);   // rodada16: ExtraSola de volta
    { var fs = typeof(PipaVerse.PesNoChao).GetField("T17CompensaSalto", F); if (fs != null) fs.SetValue(null, true); }   // r22: como sempre
    var rg = Rig(); if (rg != null) { rg.retrato = null; rg.yaw = yaw0; rg.pitch = pitch0; rg.distancia = dist0; rg.primeiraPessoa = pp0; }
    Cartao(false);
    if (jog != null) { jog.Teleportar(seedOrig + Vector3.up * 0.05f); jog.facing = facingOrig; jog.transform.rotation = PipaVerse.Tri.Rot(facingOrig); Physics.SyncTransforms(); }
    foreach (var f in faltou.Where(f => !res.ToString().Contains(f))) res.AppendLine("  NÃO ACHADO — " + f);
    if (motivo != null) res.AppendLine(motivo);
    bool tudo = motivo == null && faltou.Count == 0 && veredito.Count == TR.Count && veredito.All(x => x);
    var tipos = new[] { "ESCADA", "DEGRAU", "RAMPA" }.Select(k => { var ts = TR.Select((t, i) => (t, i)).Where(x => x.t.tipo == k).ToList(); return ts.Count == 0 ? $"{k} não achado" : $"{k} {(ts.All(x => x.i < veredito.Count && veredito[x.i]) ? "PASSOU" : "FALHOU")}"; });
    res.AppendLine($"T17_DEGRAUS={(tudo ? "PASSOU" : "FALHOU")} ({string.Join("; ", tipos)})");
    // rodada16: escada COM × SEM o t17 (pior dentro de cada passada, das linhas do resumo)
    var txt = res.ToString(); var cmp = new List<string>();
    foreach (var nm in new[] { "escada_sobe", "escada_desce", "degrau_sobe", "degrau_desce", "rampa_sobe", "rampa_desce" }) {
      foreach (var suf in new[] { "_SEM_SALTO" }) { float Pr(string n) { float p = float.NaN; bool dentro = false; foreach (var ln in txt.Split('\n')) { if (ln.StartsWith("== " + n + " ")) dentro = true; else if (ln.StartsWith("== ")) dentro = false; if (!dentro) continue; var m = System.Text.RegularExpressions.Regex.Match(ln, @"mais dentro do chão ([0-9.,]+) mm"); if (m.Success) { float v = float.Parse(m.Groups[1].Value.Replace(',', '.'), ci); p = float.IsNaN(p) ? v : Mathf.Max(p, v); } } return p; } float a0 = Pr(nm), a1 = Pr(nm + suf); if (!float.IsNaN(a1)) cmp.Add($"{nm}: COM a compensação do salto {a0:F1} mm × SEM {a1:F1} mm"); }
      float Pior(string n) { float p = float.NaN; bool dentro = false; foreach (var ln in txt.Split('\n')) { if (ln.StartsWith("== " + n + " ")) dentro = true; else if (ln.StartsWith("== ")) dentro = false; if (!dentro) continue; var m = System.Text.RegularExpressions.Regex.Match(ln, @"mais dentro do chão ([0-9.,]+) mm"); if (m.Success) { float v = float.Parse(m.Groups[1].Value.Replace(',', '.'), ci); p = float.IsNaN(p) ? v : Mathf.Max(p, v); } } return p; }
      float com = Pior(nm), sem = Pior(nm + "_SEM_t17");
      if (!float.IsNaN(com) && !float.IsNaN(sem)) cmp.Add($"{nm}: COM t17 {com:F1} mm × SEM {sem:F1} mm → {(com > sem + 3f ? "REGRESSÃO do t17" : com + 3f < sem ? "o t17 MELHOROU" : "IGUAL (já era assim)")}");
    }
    res.AppendLine("T17_COMPARA_SEM_T17=" + (cmp.Count > 0 ? string.Join("; ", cmp) : "escada não medida"));
    res.AppendLine($"FIM {System.DateTime.Now:HH:mm:ss}: teclas soltas, relógio do jogo devolvido, câmera/cartão devolvidos; jogador devolvido ao início da prova {seedOrig.ToString("F2")}.");
    Gravar();
  }
  static void Gravar() { System.IO.File.WriteAllText(PASTA + "prova_degraus_resumo.txt", res.ToString()); }
}
