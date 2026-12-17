// 29/10/2026 T29 (carros derrubando o avatar sem encostar): teste MEDIDO no Play, pela fila (bash rs.sh), sem .cs em Assets.
// Um callback por quadro (Application.onBeforeRender) roda uma fila de casos. Em cada caso:
//  - escolhe um carro do trânsito numa reta livre, põe o jogador ao lado da trajetória com o vão pedido entre a MALHA do corpo e a
//    lateral do carro (ou na frente, para o atropelamento de verdade);
//  - modo "ctrl": desliga só o Update do Motorista (a decisão de velocidade/freio/desvio) e chama o MESMO Andar() do carro a cada
//    quadro com a velocidade do caso (TocaGente/Atropelar/Bate do próprio Andar e o AtropelamentoTrafego do carro rodam como no jogo);
//    depois de um atropelamento o carro freia a 7,5 m/s² (como o freio de emergência). Modo "nat": o carro dirige sozinho (freia/desvia).
//  - mede a cada quadro a distância mínima: malha do corpo (SkinnedMesh assada) × triângulos da malha do carro, corpo × caixa (BoxCollider)
//    e esferas do ContatoCorpo × caixa (o que o código usa); registra o estado do corpo (caiu?), brace e atropelamento registrado.
//  - fotos: vista de frente pelo vão e de cima, no quadro do mínimo (e 0,4 s depois do contato).
// ARG: "ini" | "rodar caso1;caso2;..." (caso = nome,modo,gap_cm,kmh,ori(lado|frente|frontal),anda(0|1)) | "ler" | "fim"
using UnityEngine; using System; using System.Linq; using System.Reflection; using System.Collections.Generic; using PipaVerse; using PipaVerse.GTA4;
public static class Script {
  const string K = "t29v";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/T29_carros/";
  static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static Dictionary<string, object> D() { var d = AppDomain.CurrentDomain.GetData(K) as Dictionary<string, object>; if (d == null) { d = new Dictionary<string, object>(); AppDomain.CurrentDomain.SetData(K, d); } return d; }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@"; var d = D();
    if (arg == "ini" || arg == "fim") {
      if (d.TryGetValue("cb", out var velho) && velho is UnityEngine.Events.UnityAction a) Application.onBeforeRender -= a;
      if (d.TryGetValue("parar", out var p) && p is Action pa) pa();
      d.Remove("cb"); d.Remove("parar");
      if (arg == "fim") { Jogo.DirTeste = null; return "callback tirado"; }
      var e = new Est(); UnityEngine.Events.UnityAction cb = () => { try { e.Tick(); } catch (Exception ex) { e.Log("ERRO " + ex.GetType().Name + ": " + ex.Message + " @ " + (ex.StackTrace ?? "").Split('\n')[0]); e.fila.Clear(); e.fase = 0; e.Restaurar(); } };
      Application.onBeforeRender += cb; d["cb"] = cb; d["parar"] = (Action)(() => e.Restaurar()); d["log"] = e.log; d["fila"] = e.fila; d["fase"] = (Func<string>)(() => e.fase + " fila=" + e.fila.Count + " caso=" + e.nomeCaso);
      return "callback instalado";
    }
    if (arg.StartsWith("rodar ")) {
      var fila = d["fila"] as List<string>; foreach (var c in arg.Substring(6).Split(';')) if (c.Trim().Length > 0) fila.Add(c.Trim());
      return "fila com " + fila.Count;
    }
    if (arg.StartsWith("ler")) {
      var log = d["log"] as List<string>; var f = d["fase"] as Func<string>;
      int ini = 0; if (arg.Length > 4) int.TryParse(arg.Substring(4), out ini);
      return "fase=" + f() + "\n" + string.Join("\n", log.Skip(ini));
    }
    return "arg?";
  }

  class Est {
    public readonly List<string> log = new List<string>(), fila = new List<string>();
    public int fase; public string nomeCaso = "-";
    // caso
    string modo, ori; float gap, vCaso; bool anda;
    Motorista mot; BoxCollider bc; CharacterController j; CorpoAtivo corpo; Animator an;
    Vector3 f, r, P; float t0, tMin, tFim, vAtual; bool contato; float tContato = -1f; int fotos; bool fotoMinFeita, fotoDepoisFeita;
    float regPasso0; int atrPasso0; float apoio0;
    float minMalha, minCaixa, minEsf; string ondeMin = "-", ladoMin = "-"; float vNoMin; float minMalhaAnt = 999f; int subindo;
    EstadoCorpo pior; float tPior = -1f; bool brace;
    float derivaJ, derivaC, minCap = 999f; int rasp0; bool raspou; float mmAgora = 999f, capAgora = 999f;
    string estAnt = ""; Action<EventoUrbano> ouvinte; float[] perfil;
    bool assentando; float tAssento; int ajustes; Vector3 C0; float carroMaxX = 0.9f, carroMinY, carroMaxY = 1.5f; string ajusteInfo = "";
    float tEspera; const bool DBG = false; float proxDbg;
    // malha do carro (triângulos no referencial do carro)
    Vector3[] triA, triB, triC; Vector3[] triMin, triMax; int nTri; string malhaInfo = "";
    readonly List<SkinnedMeshRenderer> smrs = new List<SkinnedMeshRenderer>(); readonly List<Mesh> assadas = new List<Mesh>();
    readonly List<Vector3> corpoV = new List<Vector3>(); readonly List<Vector3> tmpV = new List<Vector3>();
    static readonly Vector3[] escC = new Vector3[ContatoCorpo.MAX]; static readonly float[] escR = new float[ContatoCorpo.MAX];
    MethodInfo mAndar, mPontoD; FieldInfo fGente, fDesvioAlvo, fMeioEixos, fMeioComp, fPlano, fOnibus;

    public void Log(string s) { log.Add("[" + DateTime.Now.ToString("HH:mm:ss") + " t=" + Time.time.ToString("0.0") + "] " + s); }

    CharacterController Jog() => UnityEngine.Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).FirstOrDefault(c => c.gameObject.layer == Tri.CamadaJogador);

    public void Restaurar() {
      Desligar();
      if (mot != null && !mot.enabled) { mot.enabled = true; }
      Jogo.DirTeste = null;
    }

    public void Tick() {
      if (!Application.isPlaying) return;
      if (mAndar == null) {
        var T = typeof(Motorista);
        mAndar = T.GetMethod("Andar", BF); mPontoD = T.GetMethod("PontoD", BF); fGente = T.GetField("gentePerto", BF); fDesvioAlvo = T.GetField("desvioAlvo", BF);
        fMeioEixos = T.GetField("meioEntreEixos", BF); fMeioComp = T.GetField("meioComprimento", BF); fPlano = T.GetField("plano", BF); fOnibus = T.GetField("onibus", BF);
      }
      if (fase == 0) {
        if (fila.Count == 0) return;
        j = Jog(); if (j == null) return;
        corpo = CorpoAtivo.De(j.gameObject, false);
        // espera o corpo estar de pé (caso anterior pode ter derrubado)
        if (corpo != null && corpo.Estado != EstadoCorpo.Animado) { tEspera = Time.time; return; }
        if (Time.time - tEspera < 1.2f) return;
        var c = fila[0]; fila.RemoveAt(0);
        if (!Preparar(c)) { Log(nomeCaso + ": NÃO PREPAROU (" + malhaInfo + ")"); return; }
        fase = 1; return;
      }
      if (fase == 1) { Rodar(); return; }
    }

    // ---------- preparação ----------
    bool Preparar(string c) {
      var p = c.Split(','); var I = System.Globalization.CultureInfo.InvariantCulture;
      nomeCaso = p[0]; modo = p[1]; gap = float.Parse(p[2], I) / 100f; vCaso = float.Parse(p[3], I) / 3.6f; ori = p[4]; anda = p.Length > 5 && p[5] == "1";
      bool grande = p.Length > 6 && p[6] == "g";
      an = null; foreach (var x in j.GetComponentsInChildren<Animator>()) if (x.isActiveAndEnabled && x.isHuman && x.avatar != null) { an = x; break; }
      smrs.Clear(); foreach (var s in j.GetComponentsInChildren<SkinnedMeshRenderer>()) if (s.enabled && s.gameObject.activeInHierarchy && s.sharedMesh != null) smrs.Add(s);
      while (assadas.Count < smrs.Count) assadas.Add(new Mesh());
      var todos = UnityEngine.Object.FindObjectsByType<Motorista>(FindObjectsSortMode.None);
      var jp = j.transform.position;
      int rA = 0, rB = 0, rC = 0, rD = 0, rE = 0, rF = 0;
      Motorista melhor = null; float melhorD = float.MaxValue; Vector3 bestC = default, bestF = default; float bestDist = 0f;
      foreach (var m in todos.OrderBy(m => (m.pos - jp).sqrMagnitude).Take(60)) {
        if (!m.enabled || m.GetComponent<BoxCollider>() == null || m.Quebrado) { rA++; continue; }
        bool on = (bool)fOnibus.GetValue(m); if (grande != on) { rB++; continue; }
        if ((m.pos - jp).sqrMagnitude > 140f * 140f) { rC++; continue; }
        var plano = fPlano.GetValue(m) as System.Collections.IList; float L = 0f; foreach (var t in plano) L += ((TrafegoCidade.Trecho)t).L;
        float dist = Mathf.Max(16f, vCaso * 2.4f);
        if (L - m.s < dist + 14f) { rD++; continue; }
        float me = (float)fMeioEixos.GetValue(m);
        // reta: pontos da trajetória do eixo, de 0 a dist+10 m, a menos de 6 cm da reta e quase sem rampa
        var a0 = PD(m, m.s - 2f); var a1 = PD(m, m.s + dist + 10f); var lin = a1 - a0; lin.y = 0f; float Ll = lin.magnitude; if (Ll < 5f) continue; lin /= Ll;
        bool reta = true;
        for (float k = -2f; k <= dist + 10f; k += 1.5f) { var q = PD(m, m.s + k) - a0; float lat = Mathf.Abs(q.x * lin.z - q.z * lin.x); if (lat > 0.06f || Mathf.Abs(q.y - (a1.y - a0.y) * (k + 2f) / (dist + 12f)) > 0.25f) { reta = false; break; } }
        if (!reta) { rE++; continue; }
        var ca = PD(m, m.s + dist - me); var cb2 = PD(m, m.s + dist + me); var C = (ca + cb2) * 0.5f; var ff = cb2 - ca; ff.y = 0f; ff.Normalize();
        // nenhum outro carro no corredor (de 8 m atrás a 14 m à frente do ponto, até 3,5 m de lado), nem parado nem vindo
        bool livre = true;
        foreach (var o in todos) {
          if (o == m) continue; var q = o.pos - C; q.y = 0f; float fr = Vector3.Dot(q, ff), la = Mathf.Abs(q.x * ff.z - q.z * ff.x);
          if (la < 4.5f && fr > -dist - 6f && fr < 16f) { livre = false; break; }
          if (la < 4.5f && Vector3.Dot(o.frenteV, ff) < -0.5f && fr > 0f && fr < 16f + o.v * (dist / Mathf.Max(vCaso, 1f) + 4f)) { livre = false; break; }
        }
        if (!livre) { rF++; continue; }
        float dd = (m.pos - jp).sqrMagnitude;
        if (dd < melhorD) { melhorD = dd; melhor = m; bestC = C; bestF = ff; bestDist = dist; }
      }
      if (melhor == null) { malhaInfo = "sem carro numa reta livre: desligado " + rA + ", tipo " + rB + ", longe " + rC + ", plano curto " + rD + ", curva " + rE + ", corredor ocupado " + rF + " (de " + todos.Length + "), jogador em " + jp.ToString("0"); return false; }
      mot = melhor; bc = mot.GetComponent<BoxCollider>(); f = bestF; r = Vector3.Cross(Vector3.up, f);
      var ls = bc.transform.lossyScale; float meiaX = Mathf.Abs(bc.size.x * ls.x) * 0.5f; float cx = bc.center.x * ls.x;
      // orientação do jogador: lado = olhando para o carro que vem (o lado do corpo fica para a pista); frente = olhando para a pista
      var rot = ori == "lado" ? Quaternion.LookRotation(-f) : Quaternion.LookRotation(-r);
      // o lado do corpo virado para o carro: o carro fica em −r a partir do jogador
      Vector3 Pt(float lateral) { var q = bestC + r * (cx + lateral); if (Physics.Raycast(q + Vector3.up * 3f, Vector3.down, out var h, 6f, Tri.MascaraCenario & ~(1 << mot.gameObject.layer), QueryTriggerInteraction.Ignore)) q.y = h.point.y; return q; }
      if (ori == "frontal") {
        P = Pt(gap); // gap = deslocamento lateral do centro (0 = de frente no meio)
      } else {
        var Pprov = Pt(meiaX + 0.6f);
        Mover(Pprov, rot);
        float ext = Extensao(-r, Pprov);
        P = Pt(meiaX + gap + ext);
      }
      if (Physics.CheckCapsule(P + Vector3.up * (j.radius + 0.05f), P + Vector3.up * (j.height - j.radius), j.radius * 0.9f, Tri.MascaraCenario & ~(1 << mot.gameObject.layer) & ~(1 << 13), QueryTriggerInteraction.Ignore)) {
        // algo sólido no lugar (poste, muro): tenta o outro lado? não — só avisa
        Log(nomeCaso + ": aviso — lugar do jogador encosta em cenário (" + P.ToString("0.00") + ")");
      }
      Mover(P, rot);
      // malha do carro
      PrepararMalha();
      // o carro espera parado 1,2 s enquanto o vão é acertado na MALHA (corpo assado × lado mais largo da malha do carro)
      C0 = bestC; mot.enabled = false; fDesvioAlvo.SetValue(mot, mot.desvio); mot.v = 0f; vAtual = vCaso;
      assentando = true; tAssento = Time.time; ajustes = 0; Jogo.DirTeste = null;
      t0 = Time.time; tFim = -1f; contato = false; tContato = -1f; fotoMinFeita = fotoDepoisFeita = false; fotos = 0;
      minMalha = minCaixa = minEsf = minCap = 999f; minMalhaAnt = 999f; subindo = 0; ondeMin = ladoMin = "-"; vNoMin = 0f; pior = EstadoCorpo.Animado; tPior = -1f; brace = false;
      rasp0 = RegistroAtropelamento.Raspoes; raspou = false;
      regPasso0 = RegistroAtropelamento.PassoContato; atrPasso0 = Motorista.AtropelamentosPasso; apoio0 = corpo != null ? corpo.UltimoApoio : -1f;
      Log(nomeCaso + ": " + mot.name + " (caixa " + (meiaX * 2f).ToString("0.00") + " m de largura, " + malhaInfo + ") a " + (vCaso * 3.6f).ToString("0") + " km/h, modo " + modo + ", " + ori + (anda ? " andando" : " parado") + ", vão pedido " + (gap * 100f).ToString("0") + " cm, jogador em " + P.ToString("0.00") + ", carro a " + bestDist.ToString("0") + " m");
      if (ouvinte == null) { ouvinte = ev => { try { if (fase != 1 || j == null) return; bool comigo = ev.vitima != null && (ev.vitima == j.gameObject || ev.vitima.transform.IsChildOf(j.transform) || j.transform.IsChildOf(ev.vitima.transform)); if (!comigo) return; Log(nomeCaso + ": EVENTO " + ev.tipo + " autor=" + (ev.autor ? ev.autor.name : "-") + " | malha " + Cm(mmAgora) + " cápsula×caixa " + Cm(capAgora) + " | pilha: " + Pilha()); } catch { } }; EventosUrbanos.AoAnunciar += ouvinte; }
      estAnt = "";
      return true;
    }
    static string Pilha() { var st = new System.Diagnostics.StackTrace(2, false); var sb = new System.Text.StringBuilder(); for (int i = 0; i < Mathf.Min(st.FrameCount, 7); i++) { var m = st.GetFrame(i).GetMethod(); if (m == null) continue; sb.Append(m.DeclaringType?.Name + "." + m.Name + " < "); } return sb.ToString(); }
    public void Desligar() { if (ouvinte != null) EventosUrbanos.AoAnunciar -= ouvinte; ouvinte = null; }

    Vector3 PD(Motorista m, float d) => (Vector3)mPontoD.Invoke(m, new object[] { d, m.desvio });

    void Mover(Vector3 p, Quaternion q) { j.enabled = false; j.transform.SetPositionAndRotation(p, q); j.enabled = true; Physics.SyncTransforms(); }

    // quanto a malha do corpo vai além do eixo do jogador na direção dir
    float Extensao(Vector3 dir, Vector3 p) { Assar(); float mx = 0f; foreach (var v in corpoV) mx = Mathf.Max(mx, Vector3.Dot(v - p, dir)); return mx; }

    void Assar() {
      corpoV.Clear();
      for (int i = 0; i < smrs.Count; i++) {
        var s = smrs[i]; if (s == null || !s.enabled || !s.gameObject.activeInHierarchy) continue;
        s.BakeMesh(assadas[i], true); assadas[i].GetVertices(tmpV);
        var M = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one);
        foreach (var v in tmpV) corpoV.Add(M.MultiplyPoint3x4(v));
      }
    }

    void PrepararMalha() {
      var A = new List<Vector3>(); var B = new List<Vector3>(); var Cc = new List<Vector3>(); int ilegivel = 0, nMf = 0;
      var t = mot.transform;
      var lod = mot.GetComponentInChildren<LODGroup>(); HashSet<Renderer> lod0 = null;
      if (lod != null) { var ls = lod.GetLODs(); if (ls.Length > 0) lod0 = new HashSet<Renderer>(ls[0].renderers.Where(x => x != null)); }
      var outrosLod = new HashSet<Renderer>(); if (lod != null) foreach (var l in lod.GetLODs().Skip(1)) foreach (var x in l.renderers) if (x != null && (lod0 == null || !lod0.Contains(x))) outrosLod.Add(x);
      foreach (var mf in mot.GetComponentsInChildren<MeshFilter>()) {
        var rd = mf.GetComponent<MeshRenderer>(); if (rd == null || !rd.enabled || !mf.gameObject.activeInHierarchy || outrosLod.Contains(rd)) continue;
        var ms = mf.sharedMesh; if (ms == null) continue; if (!ms.isReadable) { ilegivel++; continue; }
        nMf++;
        var vs = ms.vertices; var tr = ms.triangles; var M = t.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        var lv = new Vector3[vs.Length]; for (int i = 0; i < vs.Length; i++) lv[i] = M.MultiplyPoint3x4(vs[i]);
        for (int i = 0; i + 2 < tr.Length; i += 3) { A.Add(lv[tr[i]]); B.Add(lv[tr[i + 1]]); Cc.Add(lv[tr[i + 2]]); }
      }
      nTri = A.Count; triA = A.ToArray(); triB = B.ToArray(); triC = Cc.ToArray(); triMin = new Vector3[nTri]; triMax = new Vector3[nTri];
      for (int i = 0; i < nTri; i++) { triMin[i] = Vector3.Min(triA[i], Vector3.Min(triB[i], triC[i])); triMax[i] = Vector3.Max(triA[i], Vector3.Max(triB[i], triC[i])); }
      carroMaxX = -9f; carroMinY = 9f; carroMaxY = -9f;
      for (int i = 0; i < nTri; i++) { carroMaxX = Mathf.Max(carroMaxX, triMax[i].x); carroMinY = Mathf.Min(carroMinY, triMin[i].y); carroMaxY = Mathf.Max(carroMaxY, triMax[i].y); }
      if (nTri == 0) { var ls2 = bc.transform.lossyScale; carroMaxX = bc.center.x + bc.size.x * 0.5f; carroMinY = bc.center.y - bc.size.y * 0.5f; carroMaxY = bc.center.y + bc.size.y * 0.5f; }
      int nb = Mathf.Max(1, Mathf.CeilToInt((carroMaxY - carroMinY) / 0.02f) + 1); perfil = new float[nb]; for (int b = 0; b < nb; b++) perfil[b] = -9f;
      // largura da malha por faixa de altura (2 cm): pontos amostrados em cada triângulo (a cada ~1 cm)
      for (int i = 0; i < nTri; i++) {
        var A0 = triA[i]; var B0 = triB[i]; var C1 = triC[i];
        int k = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((B0 - A0).magnitude, (C1 - A0).magnitude) / 0.01f), 1, 40);
        for (int u = 0; u <= k; u++) for (int w = 0; w <= k - u; w++) {
          var q = A0 + (B0 - A0) * (u / (float)k) + (C1 - A0) * (w / (float)k);
          int b = Mathf.Clamp((int)((q.y - carroMinY) / 0.02f), 0, nb - 1); if (q.x > perfil[b]) perfil[b] = q.x;
        }
      }
      malhaInfo = "malha " + nTri + " triângulos em " + nMf + " peças" + (ilegivel > 0 ? ", " + ilegivel + " peças ilegíveis" : "");
    }

    // ---------- cada quadro do caso ----------
    void Rodar() {
      float dt = Time.deltaTime; if (dt <= 0f) return;
      if (mot == null || j == null) { Log(nomeCaso + ": carro/jogador sumiu"); fase = 0; Restaurar(); return; }
      if (assentando) {
        mot.v = 0f;
        if (ori != "frontal" && Time.time - tAssento > 0.15f * (ajustes + 1)) {
          float erro = Ajustar();
          ajustes++; ajusteInfo = "vão acertado na malha (último erro " + (erro * 100f).ToString("0.0") + " cm)";
        }
        if (Time.time - tAssento < 1.2f) return;
        assentando = false; t0 = Time.time;
        if (modo == "nat") mot.enabled = true;
        mot.v = vCaso; vAtual = vCaso;
        Jogo.DirTeste = anda ? -f : (Vector3?)null;
        Log(nomeCaso + ": partiu (" + ajusteInfo + ", lateral máx. da malha do carro " + (carroMaxX * 100f).ToString("0") + " cm do eixo)");
        return;
      }
      // atropelamento registrado (TocaGente do Andar ou AtropelamentoTrafego)
      bool reg = (RegistroAtropelamento.PassoContato != regPasso0 && RegistroAtropelamento.Pessoa != null && (RegistroAtropelamento.Pessoa == j.gameObject || j.transform.IsChildOf(RegistroAtropelamento.Pessoa.transform) || RegistroAtropelamento.Pessoa.transform.IsChildOf(j.transform)));
      if (reg && !contato) { contato = true; tContato = Time.time; Log(nomeCaso + ": ATROPELAMENTO REGISTRADO pelo carro " + (RegistroAtropelamento.Carro ? RegistroAtropelamento.Carro.name : "-") + " a " + (RegistroAtropelamento.VelocidadeCarro * 3.6f).ToString("0") + " km/h, folga no passo " + (RegistroAtropelamento.FolgaNoPasso * 100f).ToString("0.0") + " cm (TocaGente: " + (Motorista.AtropelamentosPasso != atrPasso0) + ") — malha corpo×carro neste quadro " + (MedirAgora(out _, out _, out _) * 100f).ToString("0.0") + " cm"); }
      if (!raspou && RegistroAtropelamento.Raspoes != rasp0 && RegistroAtropelamento.UltimoRaspao > t0) { raspou = true; Log(nomeCaso + ": RASPÃO do braço (empurrão) | malha " + Cm(mmAgora) + " | cápsula×caixa " + Cm(capAgora)); if (!fotoMinFeita) { Foto("raspao"); fotoMinFeita = true; } }
      if (modo == "ctrl") {
        if (contato) vAtual = Mathf.Max(0f, vAtual - 7.5f * dt);
        mot.v = vAtual; fGente.SetValue(mot, true); fDesvioAlvo.SetValue(mot, mot.desvio);
        if (vAtual > 0f) mAndar.Invoke(mot, new object[] { dt, false });
      }
      // estado do corpo
      if (corpo == null) corpo = CorpoAtivo.De(j.gameObject, false);
      if (corpo != null) {
        var e = corpo.Estado; if (Sev(e) > Sev(pior)) { pior = e; tPior = Time.time; }
        if (corpo.UltimoApoio != apoio0 && corpo.UltimoApoio > t0) brace = true;
        string est = corpo.Estado + "/" + corpo.TarefaAtual + "/" + corpo.TipoQuedaAtual + " imp=" + corpo.UltimoImpacto.ToString("0.00");
        if (est != estAnt) { if (estAnt != "") Log(nomeCaso + ": CORPO " + estAnt + " -> " + est + " | malha " + Cm(mmAgora) + " cápsula×caixa " + Cm(capAgora) + " | cc.en=" + j.enabled); estAnt = est; }
      }
      // medição
      var q = j.transform.position - mot.pos; q.y = 0f; float frRel = Vector3.Dot(q, f);   // > 0: jogador à frente do carro
      if (!anda && ori != "frontal" && !contato && frRel > (float)fMeioComp.GetValue(mot) + 8f && Time.time - tAj > 0.1f) Ajustar();
      float mm = MedirAgora(out float mc, out float me, out string onde); mmAgora = mm;
      if (DBG && Time.time > proxDbg) { proxDbg = Time.time + 0.25f; Log("dbg " + nomeCaso + " carro=" + mot.transform.position.ToString("0.00") + " v=" + mot.v.ToString("0.0") + " en=" + mot.enabled + " jog=" + j.transform.position.ToString("0.00") + " frRel=" + frRel.ToString("0.00") + " mm=" + mm.ToString("0.000") + " mc=" + mc.ToString("0.000") + " me=" + me.ToString("0.000")); }
      if (mm < 900f) {
        if (mm < minMalha) { minMalha = mm; vNoMin = mot.v; ondeMin = onde; derivaJ = Vector3.Dot(j.transform.position - P, r); derivaC = Vector3.Dot(mot.pos - C0, r); }
        minCaixa = Mathf.Min(minCaixa, mc); minEsf = Mathf.Min(minEsf, me);
      }
      // câmera e fotos
      Camera(frRel);
      if (!fotoMinFeita && minMalha < 1.0f && mm > minMalhaAnt + 0.002f && !contato) { subindo++; if (subindo >= 1) { Foto("rente"); fotoMinFeita = true; } }
      if (contato && !fotoMinFeita) { Foto("contato"); fotoMinFeita = true; }
      if (contato && !fotoDepoisFeita && Time.time - tContato > 0.45f) { Foto("depois"); fotoDepoisFeita = true; }
      if (mm < 900f) minMalhaAnt = mm;
      // fim: carro passou 6 m do jogador, ou parou, ou tempo esgotado; + 3 s olhando se cai
      bool passou = frRel < -(float)fMeioComp.GetValue(mot) - 6f || (contato && vAtual <= 0f && modo == "ctrl") || Time.time - t0 > 14f;
      if (passou && tFim < 0f) tFim = Time.time;
      if (tFim > 0f && Time.time - tFim > 3f) Fechar();
    }

    float tAj;
    float Ajustar() {
      tAj = Time.time;
      Assar(); float y0 = mot.transform.position.y; float minU = 999f;
      foreach (var v in corpoV) {
        int b = (int)((v.y - y0 - carroMinY) / 0.02f); if (perfil == null || b < 0 || b >= perfil.Length || perfil[b] < -5f) continue;
        minU = Mathf.Min(minU, Vector3.Dot(v - C0, r) - perfil[b]);
      }
      float erro = gap - minU;
      if (minU < 900f && Mathf.Abs(erro) > 0.003f) { var np = j.transform.position + r * erro; Mover(np, j.transform.rotation); P = np; }
      return erro;
    }

    static int Sev(EstadoCorpo e) => e == EstadoCorpo.Animado ? 0 : e == EstadoCorpo.Cambaleando ? 1 : e == EstadoCorpo.Levantando ? 2 : 3;

    void Fechar() {
      bool caiu = pior == EstadoCorpo.Caido || pior == EstadoCorpo.QuedaAlta || pior == EstadoCorpo.Levantando;
      Log("RESULTADO " + nomeCaso + " | " + ori + (anda ? " andando" : " parado") + " | " + (vCaso * 3.6f).ToString("0") + " km/h (no mínimo " + (vNoMin * 3.6f).ToString("0") + ") | vão pedido " + (gap * 100f).ToString("0") + " cm"
        + " | MÍN malha corpo×malha carro = " + Cm(minMalha) + " | corpo×caixa = " + Cm(minCaixa) + " | esferas do código×caixa = " + Cm(minEsf) + " | ponto: " + ondeMin
        + " | cápsula do CharacterController (r " + (j.radius * 100f).ToString("0") + " cm, pele " + (j.skinWidth * 100f).ToString("0") + " cm)×caixa = " + Cm(minCap) + " | no mínimo: jogador saiu " + (derivaJ * 100f).ToString("0.0") + " cm do lugar (+ = longe da pista), carro " + (derivaC * 100f).ToString("0.0") + " cm do eixo previsto"
        + " | raspão do braço: " + (raspou ? "SIM (empurrão)" : "não") + " | atropelamento registrado: " + (contato ? "SIM" : "não") + " | brace: " + (brace ? "sim" : "não") + " | pior estado: " + pior + " | CAIU: " + (caiu ? "SIM" : "NÃO") + " | fotos " + fotos);
      if (mot != null) { mot.enabled = true; mot.v = vAtual; }
      Jogo.DirTeste = null; fase = 0; tEspera = Time.time; nomeCaso = "-";
    }
    static string Cm(float x) => x > 900f ? "-" : (x * 100f).ToString("0.0") + " cm";

    // distância mínima (m) malha do corpo × triângulos do carro; mc = corpo × caixa; me = esferas do ContatoCorpo × caixa (gap = −penetração)
    float MedirAgora(out float mc, out float me, out string onde) {
      mc = me = 999f; onde = "-";
      var t = bc.transform; var ls = t.lossyScale; var meia = new Vector3(Mathf.Abs(bc.size.x * ls.x), Mathf.Abs(bc.size.y * ls.y), Mathf.Abs(bc.size.z * ls.z)) * 0.5f;
      var centro = t.TransformPoint(bc.center); var inv = Quaternion.Inverse(t.rotation);
      // corte rápido pela cápsula
      var lj = inv * (j.transform.position + Vector3.up * 1f - centro);
      float dx = Mathf.Max(0f, Mathf.Abs(lj.x) - meia.x), dz = Mathf.Max(0f, Mathf.Abs(lj.z) - meia.z);
      if (Mathf.Sqrt(dx * dx + dz * dz) > 1.6f) return 999f;
      { var lc = inv * (j.transform.position + j.center - centro); float cxx = Mathf.Max(0f, Mathf.Abs(lc.x) - meia.x), czz = Mathf.Max(0f, Mathf.Abs(lc.z) - meia.z); float dcap = Mathf.Sqrt(cxx * cxx + czz * czz) - j.radius; if (dcap < minCap) { minCap = dcap; } }
      int ne = ContatoCorpo.Esferas(j.gameObject, escC, escR);
      for (int i = 0; i < ne; i++) me = Mathf.Min(me, -ContatoCorpo.Penetracao(inv * (escC[i] - centro), meia, escR[i]));
      Assar();
      // corpo × caixa; e os vértices mais perto da caixa (para a malha)
      var perto = new List<Vector3>(); var pertoD = new List<float>(); Vector3 vMinC = Vector3.zero;
      foreach (var v in corpoV) {
        var l = inv * (v - centro);
        float ax = Mathf.Abs(l.x) - meia.x, ay = Mathf.Abs(l.y) - meia.y, az = Mathf.Abs(l.z) - meia.z;
        float fora = new Vector3(Mathf.Max(ax, 0f), Mathf.Max(ay, 0f), Mathf.Max(az, 0f)).magnitude;
        float dd = fora > 0f ? fora : Mathf.Max(ax, Mathf.Max(ay, az));
        if (dd < mc) { mc = dd; vMinC = v; }
        if (dd < 0.35f) { perto.Add(t.InverseTransformPoint(v)); pertoD.Add(dd); }
      }
      if (nTri == 0) { onde = Onde(vMinC, inv * (vMinC - centro), meia) + " (sem malha do carro: medido na caixa)"; return mc; }
      if (perto.Count == 0) { onde = Onde(vMinC, inv * (vMinC - centro), meia); return Mathf.Max(mc, 0.35f); }
      // os 120 vértices mais perto da caixa
      var idx = Enumerable.Range(0, perto.Count).OrderBy(i => pertoD[i]).Take(120).ToArray();
      var mn = perto[idx[0]]; var mx = mn; foreach (int i in idx) { mn = Vector3.Min(mn, perto[i]); mx = Vector3.Max(mx, perto[i]); }
      float pad = 0.4f; mn -= Vector3.one * pad; mx += Vector3.one * pad;
      var regiao = new List<int>();
      for (int k = 0; k < nTri; k++) { var a = triMin[k]; var b = triMax[k]; if (b.x < mn.x || a.x > mx.x || b.y < mn.y || a.y > mx.y || b.z < mn.z || a.z > mx.z) continue; regiao.Add(k); }
      float best = 999f; Vector3 bv = Vector3.zero;
      foreach (int i in idx) {
        var p = perto[i];
        foreach (int k in regiao) {
          var a = triMin[k]; var b = triMax[k];
          float ex = Mathf.Max(0f, Mathf.Max(a.x - p.x, p.x - b.x)), ey = Mathf.Max(0f, Mathf.Max(a.y - p.y, p.y - b.y)), ez = Mathf.Max(0f, Mathf.Max(a.z - p.z, p.z - b.z));
          if (ex * ex + ey * ey + ez * ez >= best * best) continue;
          float dd = (PontoTri(p, triA[k], triB[k], triC[k]) - p).magnitude;
          if (dd < best) { best = dd; bv = p; }
        }
      }
      // dentro do carro? (ponto do corpo dentro da caixa e a malha mais perto a poucos mm): sinal negativo se o vértice está dentro da caixa
      var bw = t.TransformPoint(bv);
      onde = Onde(bw, inv * (bw - centro), meia);
      return best;
    }

    string Onde(Vector3 w, Vector3 l, Vector3 meia) {
      string parte = "?"; float bd = 999f;
      if (an != null) for (int b = 0; b < (int)HumanBodyBones.LastBone; b++) { var o = an.GetBoneTransform((HumanBodyBones)b); if (o == null) continue; float dd = (o.position - w).sqrMagnitude; if (dd < bd) { bd = dd; parte = ((HumanBodyBones)b).ToString(); } }
      string lado = Mathf.Abs(l.z) <= meia.z ? "lateral do carro" : (l.z > 0f ? "frente do carro" : "traseira do carro");
      return parte + " × " + lado + " a " + (w.y - j.transform.position.y).ToString("0.00") + " m do chão";
    }

    // ponto do triângulo abc mais perto de p (Ericson)
    static Vector3 PontoTri(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
      Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0f && d2 <= 0f) return a;
      Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0f && d4 <= d3) return b;
      float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
      Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0f && d5 <= d6) return c;
      float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
      float va = d3 * d6 - d5 * d4; if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
      float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
    }

    void Camera(float frRel) {
      var cam = UnityEngine.Camera.main; if (cam == null) return;
      var pj = j.transform.position; var ladoFora = r; // o carro fica em −r
      Vector3 pos, alvo;
      bool cima = pendCima != null;
      if (cima) { pos = pj + Vector3.up * 3.6f + ladoFora * 0.05f - f * 0.01f; alvo = pj + Vector3.up * 0.2f - r * 0.35f; }
      else if (ori == "frontal") { pos = pj + r * 5.5f + Vector3.up * 1.6f - f * 1.0f; alvo = pj + Vector3.up * 0.9f; }
      else { pos = pj + f * 4.2f + ladoFora * 0.45f + Vector3.up * 1.35f; alvo = pj + Vector3.up * 1.0f - r * 0.1f; }
      cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(alvo - pos, cima ? f : Vector3.up));
      if (cima) { ScreenCapture.CaptureScreenshot(pendCima); fotos++; pendCima = null; }
    }
    void Foto(string tipo) {
      // quadro atual: vista de frente; o próximo quadro: de cima (agendado)
      string n = PASTA + nomeCaso + "_" + tipo;
      ScreenCapture.CaptureScreenshot(n + "_frente.png"); fotos++;
      pendCima = n + "_cima.png";
    }
    string pendCima;
  }
}
