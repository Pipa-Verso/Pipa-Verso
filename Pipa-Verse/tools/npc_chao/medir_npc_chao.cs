// 19/10/2026 — bug do Eduardo (15:55): NPC Genies com as pernas enterradas ~45 cm num piso de pedra.
// EM PLAY (depois de rodas_entrar.cs): mede TODOS os NPCs humanos ativos (todo Animator humanoide que não é do jogador/telas):
// sola do pé (ossos: tornozelo − 11 % da perna, dedos − 3,5 %, a mesma anatomia do PesNoChaoNpc) × chão REAL embaixo de cada pé
// (raio para baixo a partir do quadril + 1 m, ignorando o próprio NPC). Chão "visível" = qualquer colisor (inclui a camada 12,
// a malha visível da cidade); chão "físico" = só Tri.MascaraCenario (o que o PesNoChaoNpc enxerga). 40 amostras em ~2 s por clima;
// por NPC vale a MEDIANA do pé mais baixo (andando, um pé sempre apoia). Lista quem fica > 5 cm abaixo ou acima.
// Climas: céu limpo e tempestade forçada (ChuvaClima.Forcar = F4), com a tempestade medida 2× (abrigos ligam, gente anda até eles).
// Grava tools/npc_chao/medicao_<hhmmss>/relatorio.txt (+ csv). Não cria câmera, não salva cena, não mexe no save.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string BASE = "D:/Pipa Verse/Pipa-Verse/tools/npc_chao/";
  const float LIMITE = 0.05f;
  static string D; static StringBuilder rel; static PipaVerse.Jogo jogo;
  static object G(object o, string n) { if (o == null) return null; var t = o.GetType(); while (t != null) { var f = t.GetField(n, F | BindingFlags.DeclaredOnly); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F | BindingFlags.DeclaredOnly); if (p != null) return p.GetValue(o); t = t.BaseType; } return null; }
  static void S(object o, string n, object v) { var f = o.GetType().GetField(n, F); if (f != null) f.SetValue(o, v); }
  static void Log(string s) { rel.AppendLine(s); System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString()); }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    D = BASE + "medicao_" + System.DateTime.Now.ToString("HHmmss") + "/"; System.IO.Directory.CreateDirectory(D);
    rel = new StringBuilder();
    jogo.StartCoroutine(Rot()); return "medição começou (~2 min) em " + D;
  }

  // ------------------------------------------------------------------ quem é NPC humano
  class Npc {
    public Animator an; public Transform raiz; public string nome; public float perna;
    public Transform qd, pe0, pe1, de0, de1;
    public List<float> fol = new List<float>(), folFis = new List<float>(), navDif = new List<float>();
    public string chaoVis = "-", chaoFis = "-"; public float difVisFis = float.NaN;
  }
  static bool DoJogador(Transform t) {
    if (t.GetComponentInParent<PipaVerse.Jogador>() != null) return true;
    var r = t.root.name; return r == "Jogador" || r.Contains("Criacao") || r.Contains("CameraPrincipal") || r.Contains("Vitrine") || r.Contains("Previa");
  }
  static bool EmVeiculo(Transform t) {
    for (var p = t; p != null; p = p.parent) foreach (var c in p.GetComponents<MonoBehaviour>()) { if (c == null) continue; var n = c.GetType().Name; if (n == "VeiculoRodas" || n == "MotoristaVeiculo" || n == "Bicicleta" || n == "Skateboard") return true; }
    return false;
  }
  static List<Npc> Listar() {
    var l = new List<Npc>();
    foreach (var an in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) {
      if (an == null || !an.isActiveAndEnabled || !an.isHuman || an.avatar == null || DoJogador(an.transform)) continue;
      var qd = an.GetBoneTransform(HumanBodyBones.Hips); var p0 = an.GetBoneTransform(HumanBodyBones.LeftFoot); var p1 = an.GetBoneTransform(HumanBodyBones.RightFoot);
      if (qd == null || p0 == null || p1 == null) continue;
      bool temCorpo = false; foreach (var s in an.GetComponentsInChildren<SkinnedMeshRenderer>()) if (s.enabled) { temCorpo = true; break; }
      if (!temCorpo) continue;                                               // grupo da multidão guardado (renderers desligados)
      Transform raiz = null;
      var av = an.GetComponentInParent<PipaVerse.Avatares.AvatarJogador>(); if (av != null) raiz = av.transform;
      if (raiz == null) { var p = an.GetComponentInParent<PipaVerse.Personagem>(); if (p != null) raiz = p.transform; }
      if (raiz == null) raiz = an.transform;
      if (l.Any(x => x.raiz == raiz)) continue;
      if (EmVeiculo(an.transform)) continue;                                // motorista/passageiro sentado no carro (chão = banco)                              // motor antigo + Genies do mesmo morador: um só
      var c = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var j = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
      float perna = c != null && j != null ? Vector3.Distance(c.position, j.position) + Vector3.Distance(j.position, p0.position) + Mathf.Abs(qd.position.y - c.position.y) : 0.85f;
      l.Add(new Npc { an = an, raiz = raiz, nome = raiz.name, perna = perna, qd = qd, pe0 = p0, pe1 = p1, de0 = an.GetBoneTransform(HumanBodyBones.LeftToes), de1 = an.GetBoneTransform(HumanBodyBones.RightToes) });
    }
    return l;
  }

  // ------------------------------------------------------------------ chão embaixo de um ponto (ignorando o próprio NPC)
  static readonly RaycastHit[] hits = new RaycastHit[32];
  static int MascaraVisivel => ~((1 << PipaVerse.Tri.CamadaMoradores) | (1 << PipaVerse.Tri.CamadaJogador) | (1 << PipaVerse.Tri.CamadaPipa));
  // teto do "chão": nada acima de (quadril − 25 % da perna) conta como chão (tampo de balcão, assento de banco por cima do pé)
  static float tetoChao = float.MaxValue;
  static bool Chao(Vector3 xz, float deY, Transform eu, int mascara, out RaycastHit h) {
    h = default; int n = Physics.RaycastNonAlloc(new Vector3(xz.x, deY, xz.z), Vector3.down, hits, 8f, mascara, QueryTriggerInteraction.Ignore);
    float melhor = float.MaxValue; bool achou = false;
    for (int i = 0; i < n; i++) {
      var c = hits[i].collider; if (c == null || c.transform.IsChildOf(eu)) continue;
      if (hits[i].point.y > tetoChao) continue;
      if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) continue;   // guarda-chuva caído, objetos soltos
      if (hits[i].distance < melhor) { melhor = hits[i].distance; h = hits[i]; achou = true; }
    }
    return achou;
  }
  static float Sola(Npc n, int lado) {
    var pe = lado == 0 ? n.pe0 : n.pe1; var de = lado == 0 ? n.de0 : n.de1;
    float s = pe.position.y - 0.11f * n.perna; if (de != null) s = Mathf.Min(s, de.position.y - 0.035f * n.perna); return s;
  }
  static string Caminho(Transform t) { var s = t.name; for (var p = t.parent; p != null && s.Length < 120; p = p.parent) s = p.name + "/" + s; return s; }

  static void Amostrar(List<Npc> l) {
    foreach (var n in l) {
      if (n.an == null || n.qd == null) continue;
      tetoChao = n.qd.position.y - 0.25f * n.perna;
      float melhorV = float.MaxValue, melhorF = float.MaxValue; RaycastHit hv0 = default, hf0 = default;
      for (int lado = 0; lado < 2; lado++) {
        var pe = lado == 0 ? n.pe0 : n.pe1; float sola = Sola(n, lado); float de = n.qd.position.y + 1f;
        if (Chao(pe.position, de, n.raiz, MascaraVisivel, out var hv)) { float f = sola - hv.point.y; if (f < melhorV) { melhorV = f; hv0 = hv; } }
        if (Chao(pe.position, de, n.raiz, PipaVerse.Tri.MascaraCenario, out var hf)) { float f = sola - hf.point.y; if (f < melhorF) { melhorF = f; hf0 = hf; } }
      }
      if (melhorV < float.MaxValue) { n.fol.Add(melhorV); n.chaoVis = $"{Caminho(hv0.collider.transform)} [camada {hv0.collider.gameObject.layer}, y {hv0.point.y:0.00}]"; }
      if (melhorF < float.MaxValue) { n.folFis.Add(melhorF); n.chaoFis = $"{Caminho(hf0.collider.transform)} [camada {hf0.collider.gameObject.layer}, y {hf0.point.y:0.00}]"; }
      if (melhorV < float.MaxValue && melhorF < float.MaxValue) n.difVisFis = hv0.point.y - hf0.point.y;
      n.navDif.Add(Mathf.Min(Sola(n, 0), Sola(n, 1)) - n.raiz.position.y);
    }
  }
  static float Med(List<float> l) { if (l.Count == 0) return float.NaN; var c = new List<float>(l); c.Sort(); return c[c.Count / 2]; }

  // ------------------------------------------------------------------ quem controla
  static string Estado(Npc n) {
    var g = n.raiz.gameObject; var sb = new StringBuilder();
    if (g.name.StartsWith("PedestreGenies_") || n.raiz.GetComponentInParent<PipaVerse.MultidaoCidade>() != null) sb.Append("MULTIDAO ");
    if (g.name.Contains("Empinador") || g.name.Contains("Missao")) sb.Append("MISSAO/EMPINADOR ");
    var nav = g.GetComponent<PipaVerse.NavegacaoNpc>(); if (nav != null) sb.Append($"nav(ativa={nav.Ativa} v={nav.Velocidade.magnitude:0.00} agendaAnima={nav.AgendaAnima}) ");
    var ag = g.GetComponent<PipaVerse.AgendaNpc>(); if (ag != null) sb.Append($"agenda({ag.Descricao}) ");
    if (g.GetComponent<PipaVerse.GrupoNpc>() != null) sb.Append("GRUPO ");
    var oc = g.GetComponent<PipaVerse.GTA4.OcupanteCenario>(); if (oc != null) sb.Append($"cenario({(oc.tipo != null ? oc.tipo.nome : "?")} fazendo={oc.Fazendo}) ");
    var ch = g.GetComponent<PipaVerse.GTA4.ChuvaNoNpc>(); if (ch != null && ch.enabled) sb.Append($"chuva({ch.Atual} pose={ch.PoseAtiva} pesoPernas={ch.PosePesoPernas:0.00}) ");
    var ge = g.GetComponent<PipaVerse.GestosNpc>(); if (ge != null && ge.Atual != PipaVerse.GestosNpc.Gesto.Nenhum) sb.Append($"gesto({ge.Atual}) ");
    var pc = n.an.GetComponentInParent<PipaVerse.PoseCalculadaGenies>() ?? g.GetComponentInChildren<PipaVerse.PoseCalculadaGenies>();
    if (pc != null && pc.enabled) { var f = G(pc, "jogador") as PipaVerse.IFontePose; if (f != null && f.PoseAtiva) sb.Append($"POSE({f.GetType().Name} {f.PoseClipe} peso={f.PosePeso:0.00} pernas={(f is PipaVerse.IFontePosePernas fp ? fp.PosePesoPernas : 1f):0.00}) "); }
    var pn = g.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
    sb.Append(pn == null ? "SEM PesNoChaoNpc " : $"pesNoChao(on={pn.isActiveAndEnabled} ajuste={pn.Ajuste:0.00} residuo={pn.Residuo:0.00} anim={(G(pn, "anim") as Animator == n.an ? "ok" : "OUTRO")}) ");
    var re = g.GetComponent<PipaVerse.ReacaoNpc>(); if (re != null && re.Ativo) sb.Append("REACAO ");
    var rv = g.GetComponent<PipaVerse.RevideNpc>(); if (rv != null && rv.Ativo) sb.Append("REVIDE ");
    if (g.GetComponent<PipaVerse.GTA4.ControleMorador.Recolhido>() != null) sb.Append("RECOLHIDO ");
    sb.Append($"animator(cull={n.an.cullingMode} {(n.an.enabled ? "on" : "OFF")}) ");
    // abrigo de chuva: perto (1 m) de um PontoCenario do tipo Abrigo ligado
    foreach (var p in Object.FindObjectsByType<PipaVerse.GTA4.PontoCenario>(FindObjectsSortMode.None))
      if (p.tipo == PipaVerse.GTA4.PontoCenario.Tipo.Abrigo && (p.transform.position - n.raiz.position).sqrMagnitude < 1f) { sb.Append($"EM_ABRIGO({p.name}) "); break; }
    return sb.ToString();
  }
  static bool Visivel(Npc n) { foreach (var s in n.an.GetComponentsInChildren<SkinnedMeshRenderer>()) if (s.enabled && s.isVisible) return true; return false; }

  // malha do pé (só para os da lista): vértice mais baixo da pele perto dos pés × chão visível
  static string Malha(Npc n) {
    tetoChao = n.qd.position.y - 0.25f * n.perna;
    var m = new Mesh(); float menor = float.MaxValue;
    var xz0 = new Vector2(n.pe0.position.x, n.pe0.position.z); var xz1 = new Vector2(n.pe1.position.x, n.pe1.position.z);
    foreach (var s in n.an.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!s.enabled || s.sharedMesh == null) continue; s.BakeMesh(m, true); var v = m.vertices; var M = s.transform.localToWorldMatrix;
      for (int i = 0; i < v.Length; i += 3) { var w = M.MultiplyPoint3x4(v[i]); var q = new Vector2(w.x, w.z);
        if ((q - xz0).sqrMagnitude < 0.2f * 0.2f || (q - xz1).sqrMagnitude < 0.2f * 0.2f) menor = Mathf.Min(menor, w.y); } }
    Object.Destroy(m);
    if (menor == float.MaxValue) return "malha: -";
    if (!Chao(n.pe0.position, n.qd.position.y + 1f, n.raiz, MascaraVisivel, out var h)) return $"malha: menor y {menor:0.00}";
    return $"malha do pé (vértice mais baixo) − chão visível = {(menor - h.point.y) * 100f:0} cm";
  }

  static string RaioPes(Npc n) {
    var sb = new StringBuilder();
    foreach (var pe in new[] { n.pe0, n.pe1 }) {
      if (Physics.Raycast(pe.position + Vector3.up * 1.2f, Vector3.down, out var h, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
        sb.Append($"[{Caminho(h.collider.transform)} camada {h.collider.gameObject.layer} y {h.point.y:0.00}{(h.collider.transform.IsChildOf(n.raiz) ? " PRÓPRIO NPC" : "")}] ");
      else sb.Append("[nada] ");
    }
    return sb.ToString();
  }
  static IEnumerator Medir(string rotulo) {
    var l = Listar();
    for (int k = 0; k < 40; k++) { yield return new WaitForEndOfFrame(); Amostrar(l); yield return null; }
    var olho = PipaVerse.GTA4.VistaCamera.Olho;
    int vis = 0; var ruins = new List<(Npc n, float m, float mf, float mn, bool v)>();
    var csv = new StringBuilder("nome;visivel;dist_cam;mediana_visivel_cm;minimo_cm;mediana_fisico_cm;sola_menos_agente_cm;chao_vis_menos_fis_cm;estado\n");
    foreach (var n in l) {
      if (n.an == null) continue; bool v = Visivel(n); if (v) vis++;
      float m = Med(n.fol), mf = Med(n.folFis), mn = n.fol.Count > 0 ? n.fol.Min() : float.NaN, nd = Med(n.navDif);
      float d = Vector3.Distance(olho, n.raiz.position);
      csv.AppendLine($"{n.nome};{v};{d:0};{m * 100f:0.0};{mn * 100f:0.0};{mf * 100f:0.0};{nd * 100f:0.0};{n.difVisFis * 100f:0.0};{Estado(n)}");
      if (!float.IsNaN(m) && Mathf.Abs(m) > LIMITE) ruins.Add((n, m, mf, nd, v));
    }
    System.IO.File.WriteAllText(D + rotulo + ".csv", csv.ToString());
    int enterr = ruins.Count(r => r.m < -LIMITE), flut = ruins.Count(r => r.m > LIMITE);
    Log($"===== {rotulo}: chuva={PipaVerse.GTA4.ChuvaPopulacao.Chuva:0.00} abrigos ligados={PipaVerse.GTA4.AbrigosChuva.Ligadas} ({PipaVerse.GTA4.AbrigosChuva.Vagas} vagas) | NPCs humanos medidos {l.Count} (visíveis {vis}) | ENTERRADOS > 5 cm: {enterr} | FLUTUANDO > 5 cm: {flut}");
    foreach (var r in ruins.OrderBy(x => x.m)) {
      var n = r.n;
      Log($"  {(r.m < 0 ? "ENTERRADO" : "FLUTUANDO")} {r.m * 100f:0} cm (mín {n.fol.Min() * 100f:0}) | {n.nome} | pos {n.raiz.position.x:0.0},{n.raiz.position.y:0.00},{n.raiz.position.z:0.0} | visível={r.v} dist {Vector3.Distance(olho, n.raiz.position):0} m");
      Log($"      sola−chão FÍSICO (o que o PesNoChaoNpc vê) {r.mf * 100f:0} cm | sola−agente(NavMesh) {r.mn * 100f:0} cm | chão visível−físico {n.difVisFis * 100f:0} cm");
      Log($"      chão visível: {n.chaoVis}");
      Log($"      chão físico : {n.chaoFis}");
      Log($"      {Estado(n)}");
      Log($"      {Malha(n)}");
      Log($"      raio do PesNoChaoNpc (pé+1,2 m, MascaraCenario): {RaioPes(n)}");
    }
  }

  static void Clima(PipaVerse.GTA4.ChuvaClima.Teste t) {
    PipaVerse.GTA4.ChuvaClima.Forcar(t); var c = PipaVerse.GTA4.ChuvaClima.Instancia;
    if (c != null) { S(c, "nublado", G(c, "alvoTesteN")); S(c, "chuva", G(c, "alvoTesteC")); }
  }
  static IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

  static readonly string[] PISOS = { "Praca_piso", "Alameda_piso", "Praca_Piso", "Calcada_quadra_3", "Anel_passeio" };
  static List<(string nome, Vector3 p)> Lugares() {
    var l = new List<(string, Vector3)>();
    foreach (var nm in PISOS) {
      var g = GameObject.Find(nm); if (g == null) { foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == nm) { g = t.gameObject; break; } }
      if (g == null) continue; var r = g.GetComponentInChildren<Renderer>(); if (r == null) continue;
      var c = r.bounds.center;
      if (Physics.Raycast(new Vector3(c.x, r.bounds.max.y + 3f, c.z), Vector3.down, out var h, r.bounds.size.y + 10f, MascaraVisivel, QueryTriggerInteraction.Ignore)) c = h.point;
      l.Add((nm, c));
    }
    return l;
  }
  // vigia: TODO quadro, todos os NPCs; evento quando o pé mais baixo fica > 5 cm abaixo (ou acima) do chão visível por ≥ 4 quadros
  public static int Eventos;
  static IEnumerator Vigiar(float seg, string rotulo) {
    var l = Listar(); var seq = new Dictionary<Npc, int>(); var ja = new HashSet<string>(); float t0 = Time.unscaledTime; float proxLista = t0 + 5f;
    while (Time.unscaledTime - t0 < seg) {
      yield return new WaitForEndOfFrame();
      if (Time.unscaledTime > proxLista) { proxLista = Time.unscaledTime + 5f; var nova = Listar(); foreach (var n in nova) if (!l.Any(x => x.raiz == n.raiz)) l.Add(n); }
      foreach (var n in l) {
        if (n.an == null || n.raiz == null || !n.an.isActiveAndEnabled) continue;
        tetoChao = n.qd.position.y - 0.25f * n.perna;
        float melhor = float.MaxValue; float de = n.qd.position.y + 1f; RaycastHit hPior = default; Transform pePior = null;
        for (int lado = 0; lado < 2; lado++) { var pe = lado == 0 ? n.pe0 : n.pe1; if (Chao(pe.position, de, n.raiz, MascaraVisivel, out var hv)) { float f = Sola(n, lado) - hv.point.y; if (f < melhor) { melhor = f; hPior = hv; pePior = pe; } } }
        if (melhor == float.MaxValue) continue;
        bool ruim = melhor < -LIMITE || melhor > 0.12f;
        seq[n] = ruim ? (seq.TryGetValue(n, out var c) ? c + 1 : 1) : 0;
        string chave = n.nome + (melhor < 0 ? "-" : "+");
        if (seq[n] == 4 && !ja.Contains(chave)) {
          ja.Add(chave); Eventos++;
          var p = n.raiz.GetComponent<PipaVerse.Personagem>();
          Log($"  VIGIA [{rotulo} t={Time.unscaledTime - t0:0.0}s] {(melhor < 0 ? "ENTERRADO" : "FLUTUANDO")} {melhor * 100f:0} cm | {n.nome} | pos {n.raiz.position.x:0.0},{n.raiz.position.y:0.00},{n.raiz.position.z:0.0} | visível={Visivel(n)} dist {Vector3.Distance(PipaVerse.GTA4.VistaCamera.Olho, n.raiz.position):0} m | sola−agente {(Mathf.Min(Sola(n, 0), Sola(n, 1)) - n.raiz.position.y) * 100f:0} cm | clipe {(p != null ? (G(p, "nomeReal") ?? "?") : "-")}");
          Log($"      {Estado(n)}");
          Log($"      chão visível (do quadril+1 m) sob o pé {pePior.name}: {Caminho(hPior.collider.transform)} [camada {hPior.collider.gameObject.layer}, {hPior.collider.GetType().Name}, y {hPior.point.y:0.00}, normal y {hPior.normal.y:0.00}]");
          Log($"      raio do PesNoChaoNpc: {RaioPes(n)}");
        }
      }
    }
  }
  static IEnumerator Volta(string clima, List<(string nome, Vector3 p)> lugares) {
    var jog = (PipaVerse.Jogador)G(jogo, "jogador");
    foreach (var (nome, p) in lugares) {
      if (jog != null) jog.Teleportar(p + Vector3.up * 0.05f);
      yield return Vigiar(20f, $"{clima}_{nome}");
      yield return Medir($"{clima}_{nome}");
    }
  }
  static IEnumerator Rot() {
    Log("medir_npc_chao " + System.DateTime.Now.ToString("dd/MM HH:mm:ss") + $" | limite ±{LIMITE * 100f:0} cm | 40 amostras (mediana do pé mais baixo) | volta pelos pisos de pedra ao meio-dia");
    float hora0 = PipaVerse.CicloDiaNoite.Hora; PipaVerse.CicloDiaNoite.DefinirHora(12f);
    var jog = (PipaVerse.Jogador)G(jogo, "jogador"); var volta0 = jog != null ? jog.Posicao : Vector3.zero;
    var lugares = Lugares(); Log("lugares: " + string.Join(" | ", lugares.Select(x => $"{x.nome} ({x.p.x:0},{x.p.y:0.0},{x.p.z:0})")));
    Clima(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Esperar(3f);
    yield return Volta("limpo", lugares);
    Clima(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade);
    yield return Volta("tempestade", lugares);
    PipaVerse.GTA4.ChuvaClima.VoltarAoSorteio(); PipaVerse.CicloDiaNoite.DefinirHora(hora0);
    if (jog != null) jog.Teleportar(volta0);
    Log("FIM " + System.DateTime.Now.ToString("HH:mm:ss"));
  }
}
