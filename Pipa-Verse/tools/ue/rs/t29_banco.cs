// 22/11/2026 (T29 banco): prova no Play (cidade por setores) de NPCs sentando e levantando dos bancos. @ARG@ = "<tag> [n_bancos]" | "ler" | "fim" | "estado".
// Pega bancos livres perto do jogador, manda 1–2 moradores (AgendaNpc) sentarem em cada um, faz levantarem em seguida e mede a 10 Hz:
// fase da agenda, vértices da malha das PERNAS (coxa, canela, pé) dentro dos colisores do banco (0 = nada dentro) e folga sola × chão.
// Também força os cenários SentarBanco (OcupanteCenario) carregados por perto a levantarem. "estado" conta quem ficou travado em pé no banco.
// Fotos em production/qa/evidence/pedidos_2026-11-22/t29_banco_npc/<tag>_NN_<fase>.png. Log em tools/pedidos_2026-11-22/t29_banco_npc/medidas/.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  static string tag; static int nBancos = 3;
  static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t29_banco_npc/medidas/";
  static string fotosDir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t29_banco_npc/";
  static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string meuId; static double t0, gravado, ultAmostra;
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static System.Type tAg = typeof(PipaVerse.AgendaNpc);
  static FieldInfo fFase = tAg.GetField("fase", BF), fAtv = tAg.GetField("atv", BF), fTFim = tAg.GetField("tFim", BF), fTFase = tAg.GetField("tFase", BF), fLugar = tAg.GetField("lugar", BF);
  static System.Type tOc = typeof(PipaVerse.GTA4.OcupanteCenario);
  static FieldInfo oEstado = tOc.GetField("estado", BF), oTFim = tOc.GetField("tFim", BF), oSentou = tOc.GetField("sentou", BF);

  class Alvo {
    public PipaVerse.Morador m; public PipaVerse.AgendaNpc ag; public PipaVerse.GTA4.OcupanteCenario oc; public PipaVerse.LugaresCidade.Lugar lugar;
    public List<Collider> banco = new List<Collider>(); public Bounds caixa; public string nomeBanco;
    public bool mandouLevantar, sentou, levantou; public double tSentou = -1, tLevantou = -1, tTerminou = -1; public string faseAnt = "";
    public Dictionary<string, int> dentroMax = new Dictionary<string, int>(), corpoMax = new Dictionary<string, int>(); public Dictionary<string, float> fundoMax = new Dictionary<string, float>();
    public List<float> solasEmPe = new List<float>(); public float travadoT;
  }
  static List<Alvo> alvos = new List<Alvo>(); static int etapa, fotos; static Dictionary<string, int> fotoFeita = new Dictionary<string, int>();
  static Vector3 focoFoto; static Vector3 frenteFoto; static PipaVerse.LugaresCidade.Lugar bancoFoto;

  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var a = ARG.Split(' '); tag = a[0]; if (a.Length > 1) int.TryParse(a[1], out nBancos);
    if (tag == "fim") { SessionState.SetString("t29_vivo", ""); return "fim pedido"; }
    if (tag == "ler") return System.IO.File.Exists(pasta + "ultimo.txt") ? System.IO.File.ReadAllText(pasta + "ultimo.txt") : "nada";
    if (tag == "estado") return Estado();
    meuId = System.Guid.NewGuid().ToString(); SessionState.SetString("t29_vivo", meuId);
    System.IO.Directory.CreateDirectory(pasta); System.IO.Directory.CreateDirectory(fotosDir);
    t0 = EditorApplication.timeSinceStartup; etapa = 0; fotos = 0; alvos.Clear(); fotoFeita.Clear(); log.Clear(); bancoFoto = null;
    Application.runInBackground = true; Time.timeScale = 1f;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "t29 iniciado " + tag + " bancos " + nBancos;
  }

  static string Fase(PipaVerse.AgendaNpc ag) => ag == null ? "-" : fFase.GetValue(ag) + "/" + fAtv.GetValue(ag);

  static string Estado() {
    var sb = new System.Text.StringBuilder(); int sent = 0, saindo = 0, saindoParado = 0;
    foreach (var ag in Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None)) {
      var f = fFase.GetValue(ag).ToString(); var at = fAtv.GetValue(ag).ToString(); float tf = (float)fTFase.GetValue(ag);
      if (at != "Sentar") continue;
      if (f == "Fazendo") sent++;
      if (f == "Saindo") { saindo++; var nav = ag.GetComponent<PipaVerse.NavegacaoNpc>(); if (nav != null && !nav.Ativa) saindoParado++; sb.AppendLine($"  SAINDO {ag.name} tFase={tf:0.00} navAtiva={(nav != null && nav.Ativa)} pos={ag.transform.position:F2} enabled={ag.enabled}"); }
    }
    int ocS = 0, ocSaindo = 0;
    foreach (var o in PipaVerse.GTA4.OcupanteCenario.todos) if (o != null && o.tipo != null && o.tipo.tarefa == PipaVerse.GTA4.TarefaCenario.Sentado) { ocS++; if (oEstado.GetValue(o).ToString() == "Saindo") ocSaindo++; }
    // em pé em cima/dentro de um assento: morador que não está sentado (agenda, cenário, banquinho) com os pés a < 0,3 m de um assento
    int emPeNoBanco = 0; var lc = PipaVerse.LugaresCidade.Instancia;
    if (lc != null) {
      var assentos = lc.lugares.Where(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco).ToList();
      foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
        if (!m.gameObject.activeInHierarchy || m.NoBanco) continue;
        var ag = m.GetComponent<PipaVerse.AgendaNpc>(); if (ag != null && fFase.GetValue(ag).ToString() == "Fazendo" && fAtv.GetValue(ag).ToString() == "Sentar") continue;
        var oc = m.GetComponent<PipaVerse.GTA4.OcupanteCenario>(); if (oc != null && oc.tipo != null && oc.tipo.tarefa == PipaVerse.GTA4.TarefaCenario.Sentado && oEstado.GetValue(oc).ToString() == "Fazendo") continue;
        var an = PipaVerse.CorpoLuta.Anim(m); if (an != null && m.model != null && m.model.Animacao != null && m.model.Animacao.StartsWith("sentad")) continue;
        var p = m.transform.position;
        foreach (var l in assentos) { var d = p - l.pos; float dy = p.y - l.chegada.y; d.y = 0; if (d.sqrMagnitude < 0.3f * 0.3f && Mathf.Abs(dy) < 0.6f) { emPeNoBanco++; sb.AppendLine($"  EM PÉ NO BANCO {m.name} {l.nome} anim {(m.model != null ? m.model.Animacao : "-")} agenda {(ag != null ? Fase(ag) : "-")}"); break; } }
      }
    }
    return $"agenda: sentados {sent}, em 'Saindo' {saindo} (com navegação desligada {saindoParado}); cenários SentarBanco {ocS} (saindo {ocSaindo}); em pé no lugar do assento {emPeNoBanco}\n" + sb;
  }

  static void L(string s) { log.AppendLine(s); }
  static void Gravar() { gravado = EditorApplication.timeSinceStartup; try { System.IO.File.WriteAllText(pasta + tag + "_log.txt", log.ToString()); System.IO.File.WriteAllText(pasta + "ultimo.txt", log.ToString()); } catch { } }
  static void Fim() { EditorApplication.update -= Tick; SessionState.SetString("t29_vivo", ""); Gravar(); }
  static void Foto(string n) {
    if (fotoFeita.ContainsKey(n)) return; fotoFeita[n] = 1;
    var f = fotosDir + tag + "_" + (fotos++).ToString("00") + "_" + n + ".png"; ScreenCapture.CaptureScreenshot(f); L("   FOTO " + f);
  }

  static bool DeGente(Collider c) {
    if (c == null || c.isTrigger) return true;
    int l = c.gameObject.layer; if (l == 13 || l == PipaVerse.Tri.CamadaMoradores) return true;
    return c.GetComponentInParent<PipaVerse.Morador>() != null || c.GetComponentInParent<PipaVerse.Jogador>() != null || c.GetComponentInParent<Animator>() != null && c.GetComponentInParent<Animator>().isHuman;
  }
  static float Chao(Vector3 p, List<Collider> ignorar) {
    var hs = Physics.RaycastAll(p + Vector3.up * 1.0f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
    foreach (var h in hs) { if (DeGente(h.collider) || ignorar.Contains(h.collider)) continue; return h.point.y; }
    return float.NaN;
  }

  // colisores do banco: tudo que não é gente/chão e encosta na caixa do assento (do chão + 5 cm até 1,1 m)
  static void AcharBanco(Alvo a) {
    var l = a.lugar; var c = new Vector3(l.pos.x, l.chegada.y + 0.6f, l.pos.z);
    var cs = Physics.OverlapBox(c, new Vector3(0.9f, 0.55f, 0.9f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
    a.banco.Clear(); bool primeiro = true;
    var doJogo = PipaVerse.AssentoBanco.Colisores(l);
    foreach (var k in doJogo.ToList()) { a.banco.Add(k); if (primeiro) { a.caixa = k.bounds; primeiro = false; } else a.caixa.Encapsulate(k.bounds); }
    if (a.banco.Count > 0) cs = new Collider[0];
    foreach (var k in cs) {
      if (DeGente(k)) continue;
      var b = k.bounds; if (b.size.x > 7f || b.size.z > 7f || b.size.y > 2.5f) continue;   // chão / prédio
      if (b.max.y < l.chegada.y + 0.12f) continue;                                          // piso, calçada, meio-fio
      a.banco.Add(k); if (primeiro) { a.caixa = b; primeiro = false; } else a.caixa.Encapsulate(b);
    }
    a.nomeBanco = string.Join(",", a.banco.Select(k => k.name + "(" + k.GetType().Name + (k is MeshCollider mc && !mc.convex ? "" : "") + ")").Distinct());
  }

  static readonly Dictionary<int, int[]> pernasPorMalha = new Dictionary<int, int[]>();
  static int[] Pernas(SkinnedMeshRenderer r, Animator an) {
    int id = r.GetInstanceID(); if (pernasPorMalha.TryGetValue(id, out var v)) return v;
    var raizes = new[] { an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), an.GetBoneTransform(HumanBodyBones.RightUpperLeg) }.Where(x => x != null).ToArray();
    var bones = r.bones; var ehPerna = new bool[bones.Length];
    for (int i = 0; i < bones.Length; i++) ehPerna[i] = bones[i] != null && raizes.Any(z => bones[i] == z || bones[i].IsChildOf(z));
    var bw = r.sharedMesh.boneWeights; var lst = new List<int>();
    for (int i = 0; i < bw.Length; i++) { var w = bw[i]; if (w.weight0 >= 0.5f && w.boneIndex0 < ehPerna.Length && ehPerna[w.boneIndex0]) lst.Add(i); }
    v = lst.ToArray(); pernasPorMalha[id] = v; return v;
  }

  static readonly Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
  // dentro do colisor? fundo = distância até sair (m)
  static bool Dentro(Collider c, Vector3 p, out float fundo) {
    fundo = 0f;
    bool convexo = !(c is MeshCollider mc) || mc.convex;
    if (convexo) {
      if ((c.ClosestPoint(p) - p).sqrMagnitude > 1e-10f) return false;
      float best = float.MaxValue;
      foreach (var d in dirs) { var de = p + d * 3f; if (c.Raycast(new Ray(de, -d), out var h, 3f)) best = Mathf.Min(best, 3f - h.distance); }
      fundo = best == float.MaxValue ? 0f : best; return true;
    }
    int costas = 0; float min = float.MaxValue;
    foreach (var d in dirs) if (c.Raycast(new Ray(p, d), out var h, 2f) && Vector3.Dot(h.normal, d) > 0f) { costas++; min = Mathf.Min(min, h.distance); }
    if (costas >= 5) { fundo = min; return true; }
    return false;
  }

  static Mesh bake; static int corpoDentro;
  static void Medir(Alvo a, string fase, out int dentro, out float fundoMax, out float sola) {
    dentro = 0; fundoMax = 0f; sola = float.NaN; corpoDentro = 0;
    var an = PipaVerse.CorpoLuta.Anim(a.m); if (an == null) return;
    if (bake == null) bake = new Mesh();
    var cx = a.caixa; cx.Expand(0.04f);
    bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
    float menor = float.PositiveInfinity; Vector3 ondeMenor = Vector3.zero;
    try {
      foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
        if (!r.enabled || r.sharedMesh == null) continue;
        var idx = Pernas(r, an);
        r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;
        var ehPerna = new HashSet<int>(idx);
        for (int i = 0; i < vs.Length; i++) {
          var w = mt.MultiplyPoint3x4(vs[i]); bool perna = ehPerna.Contains(i);
          if (perna && w.y < menor) { menor = w.y; ondeMenor = w; }
          if (!cx.Contains(w)) continue;
          foreach (var c in a.banco) if (Dentro(c, w, out var f)) { if (perna) { dentro++; fundoMax = Mathf.Max(fundoMax, f); } else corpoDentro++; break; }
        }
      }
    } finally { Physics.queriesHitBackfaces = hb; }
    if (!float.IsInfinity(menor)) { float ch = Chao(ondeMenor, a.banco); sola = menor - ch; }
  }

  static void Camera(PipaVerse.Jogador j, Vector3 alvo, float dist) {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var rig = jogo.GetType().GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig;
    var d = alvo - j.transform.position; d.y = 0;
    if (rig != null && d.sqrMagnitude > 0.01f) { var dn = d.normalized; rig.yaw = Mathf.Atan2(dn.x, -dn.z); rig.distancia = dist; rig.pitch = -0.10f; }
    j.facing = PipaVerse.Tri.YawDe(d);
  }

  // banco fora da sombra de árvore/telhado: nada acima do assento até 30 m (e nem 1,5 m em volta)
  static bool AoSol(PipaVerse.LugaresCidade.Lugar l) {
    foreach (var o in new[] { Vector3.zero, l.olhar * 1.5f, -l.olhar * 1.0f, Vector3.Cross(Vector3.up, l.olhar) * 1.5f, -Vector3.Cross(Vector3.up, l.olhar) * 1.5f })
      if (Physics.Raycast(l.pos + o + Vector3.up * 1.3f, Vector3.up, 30f, ~((1 << PipaVerse.Tri.CamadaMoradores) | (1 << PipaVerse.Tri.CamadaJogador)), QueryTriggerInteraction.Ignore)) return false;
    return true;
  }
  static bool Livre(PipaVerse.AgendaNpc ag) {
    if (ag == null || !ag.enabled || !ag.isActiveAndEnabled) return false;
    var nav = ag.GetComponent<PipaVerse.NavegacaoNpc>(); if (nav == null || !nav.Ativa) return false;
    if (ag.GetComponent<PipaVerse.GTA4.OcupanteCenario>() != null || ag.GetComponent<PipaVerse.GrupoNpc>() != null) return false;
    var f = fFase.GetValue(ag).ToString(); var at = fAtv.GetValue(ag).ToString();
    if (at == "Casa" || at == "Sentar") return false;
    var av = ag.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null || av.Raiz == null) return false;
    return PipaVerse.CorpoLuta.Anim(ag.GetComponent<PipaVerse.Morador>()) != null;
  }

  static void Tick() {
    if (SessionState.GetString("t29_vivo", "") != meuId) { EditorApplication.update -= Tick; Gravar(); return; }
    if (!EditorApplication.isPlaying) { L("SAIU DO PLAY"); Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (EditorApplication.timeSinceStartup - gravado > 2) Gravar();
    Cursor.lockState = CursorLockMode.Locked;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var lc = PipaVerse.LugaresCidade.Instancia; if (lc == null || !lc.Pronto) { if (t > 30) { L("LugaresCidade não pronto"); Fim(); } return; }

    if (etapa == 0) {
      L("ANTES: " + Estado());
      // bancos livres com 2+ lugares, perto do jogador (até 250 m), um por objeto
      var porBanco = lc.lugares.Where(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco).GroupBy(l => l.nome)
        .Where(g => g.Count() >= 2 && g.All(l => l.ocupado == 0) && AoSol(g.First())).Select(g => g.ToList())
        .OrderBy(g => (g[0].chegada - j.transform.position).sqrMagnitude).Take(Mathf.Max(1, nBancos)).ToList();
      if (porBanco.Count == 0) { L("sem banco livre"); Fim(); return; }
      bancoFoto = porBanco[0][0];
      var usados = new HashSet<PipaVerse.AgendaNpc>();
      foreach (var g in porBanco) {
        var cands = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None).Where(x => Livre(x) && !usados.Contains(x))
          .OrderBy(x => (x.transform.position - g[0].chegada).sqrMagnitude).Take(2).ToList();
        for (int i = 0; i < cands.Count && i < g.Count; i++) {
          var ag = cands[i]; usados.Add(ag); var l = g[i];
          var nav = ag.GetComponent<PipaVerse.NavegacaoNpc>(); var m = ag.GetComponent<PipaVerse.Morador>();
          // traz para 4 m à frente do banco (anda até a chegada e senta: prova o sentar também)
          var perto = l.chegada + l.olhar * 4f + Vector3.Cross(Vector3.up, l.olhar) * (i == 0 ? -1f : 1f);
          if (UnityEngine.AI.NavMesh.SamplePosition(perto, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas)) perto = h.position;
          nav.Suspender(true); m.Reposicionar(perto, PipaVerse.Tri.YawDe(-l.olhar)); nav.Suspender(false);
          // agenda: Sentar indo para este lugar
          var fl = (PipaVerse.LugaresCidade.Lugar)fLugar.GetValue(ag); if (fl != null) fl.ocupado = Mathf.Max(0, fl.ocupado - 1);
          fLugar.SetValue(ag, l); l.ocupado++;
          fAtv.SetValue(ag, System.Enum.Parse(fAtv.FieldType, "Sentar")); fFase.SetValue(ag, System.Enum.Parse(fFase.FieldType, "Indo")); fTFase.SetValue(ag, 0f);
          nav.IrPara(l.chegada);
          var a = new Alvo { m = m, ag = ag, lugar = l }; AcharBanco(a); alvos.Add(a);
          L($"AGENDA {ag.name} -> {l.nome} assento {l.pos:F2} chegada {l.chegada:F2} olhar {l.olhar:F2} | banco: {a.nomeBanco} caixa {a.caixa.size:F2}");
        }
      }
      // cenários SentarBanco já carregados perto do jogador
      foreach (var o in PipaVerse.GTA4.OcupanteCenario.todos.ToList()) {
        if (o == null || o.tipo == null || o.tipo.tarefa != PipaVerse.GTA4.TarefaCenario.Sentado || o.ponto == null || o.ponto.lugar == null) continue;
        if ((o.transform.position - j.transform.position).sqrMagnitude > 250f * 250f) continue;
        var a = new Alvo { m = o.GetComponent<PipaVerse.Morador>(), oc = o, lugar = o.ponto.lugar }; AcharBanco(a); alvos.Add(a);
        L($"CENARIO {o.name} -> {a.lugar.nome} estado {oEstado.GetValue(o)} | banco: {a.nomeBanco}");
      }
      var lf = bancoFoto; frenteFoto = lf.olhar; focoFoto = new Vector3(lf.pos.x, lf.chegada.y, lf.pos.z);
      var jp = lf.chegada + lf.olhar * 2.6f + Vector3.Cross(Vector3.up, lf.olhar) * 1.1f;
      j.Teleportar(jp); j.facing = PipaVerse.Tri.YawDe(focoFoto - jp);
      L($"jogador em {jp:F2} olhando o banco {lf.nome}; alvos {alvos.Count}");
      etapa = 1; return;
    }

    if (bancoFoto != null) Camera(j, focoFoto + Vector3.up * 0.5f, 2.4f);
    if (etapa == 1 && t > 3 && !fotoFeita.ContainsKey("_cam")) { fotoFeita["_cam"] = 1; var cm = UnityEngine.Camera.main; L($"jogador {j.transform.position:F2} câmera {(cm != null ? cm.transform.position.ToString("F2") : "-")}"); Foto("enquadramento"); }
    if (t > 150) { L("FIM do tempo"); Resumo(); Fim(); return; }

    if (EditorApplication.timeSinceStartup - ultAmostra < 0.1) return;
    ultAmostra = EditorApplication.timeSinceStartup;
    bool todosAcabaram = alvos.Count > 0;
    foreach (var a in alvos) {
      if (a.m == null) continue;
      string fase;
      if (a.ag != null) {
        fase = Fase(a.ag);
        if (fase == "Fazendo/Sentar" && !a.sentou) { a.sentou = true; a.tSentou = t; }
        // senta, fica 5 s e levanta
        if (a.sentou && !a.mandouLevantar && t - a.tSentou > 7.0 + alvos.IndexOf(a) * 0.7) { fTFim.SetValue(a.ag, Time.time); a.mandouLevantar = true; L($"{t:0.0} {a.m.name} MANDA LEVANTAR"); }
        if (fase == "Saindo/Sentar" && !a.levantou) { a.levantou = true; a.tLevantou = t; }
        if (a.levantou && !fase.StartsWith("Saindo") && a.tTerminou < 0) { a.tTerminou = t; L($"{t:0.0} {a.m.name} TERMINOU de levantar ({t - a.tLevantou:0.00} s) pos {a.m.transform.position:F2}"); }
        if (fase == "Saindo/Sentar" && t - a.tLevantou > 4) a.travadoT = (float)(t - a.tLevantou);
      } else if (a.oc != null) {
        fase = "cen_" + oEstado.GetValue(a.oc);
        if (!a.sentou && (bool)oSentou.GetValue(a.oc)) { a.sentou = true; a.tSentou = t; }
        if (a.sentou && !a.mandouLevantar && t - a.tSentou > 3.0) { oTFim.SetValue(a.oc, Time.time); a.mandouLevantar = true; L($"{t:0.0} {a.m.name} (cenário) MANDA LEVANTAR"); }
        if (fase == "cen_Saindo" && !a.levantou) { a.levantou = true; a.tLevantou = t; }
      } else { fase = a.levantou ? "solto" : "cen_fim"; if (a.levantou && a.tTerminou < 0) { a.tTerminou = t; L($"{t:0.0} {a.m.name} cenário TERMINOU pos {a.m.transform.position:F2}"); } }
      if (a.oc == null && a.ag == null && !a.levantou) { }
      // fase de medida
      string fm = !a.sentou ? "indo" : !a.levantou ? "sentado" : a.tTerminou < 0 ? "levantando" : "andando";
      if (fm == "sentado" && a.ag != null && (float)fTFase.GetValue(a.ag) < (a.m.model != null ? a.m.model.Duracao("sentar") : 1.5f)) fm = "sentando";
      Medir(a, fm, out int dentro, out float fundo, out float sola);
      if (!a.dentroMax.ContainsKey(fm) || dentro > a.dentroMax[fm]) a.dentroMax[fm] = dentro;
      if (!a.fundoMax.ContainsKey(fm) || fundo > a.fundoMax[fm]) a.fundoMax[fm] = fundo;
      if (fm == "andando" && !float.IsNaN(sola) && t - a.tTerminou < 3) a.solasEmPe.Add(sola);
      var dChegada = a.m.transform.position - a.lugar.chegada; dChegada.y = 0;
      var dAssento = a.m.transform.position - a.lugar.pos; dAssento.y = 0;
      float frente = Vector3.Dot(dAssento, a.lugar.olhar);
      string sub = a.ag != null ? $" subida {(float)tAg.GetField("subirBanco", BF).GetValue(a.ag) * 1000f:0} mm frente {(float)tAg.GetField("frenteBanco", BF).GetValue(a.ag) * 1000f:0} mm" : a.oc != null ? $" subida {(float)tOc.GetField("subirBanco", BF).GetValue(a.oc) * 1000f:0} mm" : "";
      if (!a.corpoMax.ContainsKey(fm) || corpoDentro > a.corpoMax[fm]) a.corpoMax[fm] = corpoDentro;
      L($"{t:0.0} {a.m.name} {fase} [{fm}]{sub} corpo×banco {corpoDentro} vért | anim {(a.m.model != null ? a.m.model.Animacao : "-")} pernas×banco {dentro} vért (fundo {fundo * 1000f:0} mm) sola×chão {(float.IsNaN(sola) ? "?" : (sola * 1000f).ToString("0"))} mm | à frente do assento {frente:0.00} m");
      if (a.lugar == bancoFoto || (bancoFoto != null && a.lugar.nome == bancoFoto.nome)) {
        if (fm == "sentado" && t - a.tSentou > 4.0) Foto("sentados");
        if (fm == "levantando" && a.levantou && t - a.tLevantou > 0.7) Foto("levantando");
        if (fm == "andando" && t - a.tTerminou > 0.3) Foto("de_pe_fora_do_banco");
        if (fm == "andando" && t - a.tTerminou > 3.0) Foto("andando");
      }
      if (!(a.tTerminou > 0 && t - a.tTerminou > 5) && !(a.levantou && t - a.tLevantou > 20)) todosAcabaram = false;
    }
    if (todosAcabaram) { L("todos terminaram"); Resumo(); Fim(); }
  }

  static void Resumo() {
    L("\n==== RESUMO " + tag);
    foreach (var a in alvos) {
      if (a.m == null) continue;
      string d = string.Join("  ", a.dentroMax.Select(kv => $"{kv.Key}: pernas {kv.Value} / resto do corpo {(a.corpoMax.ContainsKey(kv.Key) ? a.corpoMax[kv.Key] : -1)} vért (fundo {a.fundoMax[kv.Key] * 1000f:0} mm)"));
      L($"{a.m.name} {(a.ag != null ? "agenda" : "cenário")} banco {a.lugar.nome}: sentou={a.sentou} levantou={a.levantou} terminou={(a.tTerminou > 0 ? (a.tTerminou - a.tLevantou).ToString("0.00") + " s" : "NÃO")}{(a.travadoT > 0 ? " TRAVADO EM PÉ NO BANCO " + a.travadoT.ToString("0") + " s" : "")} | {d} | sola em pé {(a.solasEmPe.Count > 0 ? (a.solasEmPe.Average() * 1000f).ToString("0") + " mm (" + (a.solasEmPe.Min() * 1000f).ToString("0") + "…" + (a.solasEmPe.Max() * 1000f).ToString("0") + ")" : "-")}");
    }
    L($"AssentoBanco: medidas {PipaVerse.AssentoBanco.Medidas}, última dentro antes {PipaVerse.AssentoBanco.UltimoDentroAntes} depois {PipaVerse.AssentoBanco.UltimoDentroDepois}");
    L("DEPOIS: " + Estado());
  }
}
