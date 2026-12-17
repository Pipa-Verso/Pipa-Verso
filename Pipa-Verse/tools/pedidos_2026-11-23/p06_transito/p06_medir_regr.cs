// P06 (24/11/2026, regressão à prova de queda: CSV gravado a cada 1 s e cada foto na hora). Base: p06_medir.cs (23/11). Medição do trânsito no Play, como o jogador vê. ARG = "<rotulo>;<segundos>;<tomadas>", tomadas por '|',
// cada uma "nome,px,pz,tx,tz" — teleporta o jogador para (px,pz), câmera do jogo atrás dele (6 m) olhando para (tx,tz) e, durante
// <segundos>, a câmera GIRA em volta do jogador (6°/s) e a cada 20 s vira 180° de uma vez (o pior caso para "surgir à vista").
// A 10 Hz mede, independente do código do trânsito (pelos Renderers e colisores de verdade):
//   vista  = carros (trânsito + estacionados com modelo + carro_* das cenas) com algum Renderer ligado dentro do frustum da Camera.main
//   folga  = menor distância em planta (SAT entre as caixas BoxCollider/medidas) entre dois carros ligados a até 15 m um do outro
//   pen    = maior penetração (Physics.ComputePenetration) entre o colisor de um carro do trânsito e os colisores de outro carro
//   parado = maior tempo parado (Motorista.Parado) entre os carros do trânsito na vista; e quantos na vista parados > 10 s
// Saída: tools/pedidos_2026-11-23/p06_transito/medida_<rotulo>_<nome>.csv + resumo em andamento_p06.txt; fotos em
// production/qa/evidence/pedidos_2026-11-23/p06_transito/<rotulo>_<nome>_<t>s.png (t = 10, 60, 110 s).
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Linq;
public static class Script {
  const BindingFlags T = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var partes = "@ARG@".Split(';'); string rotulo = partes[0]; float SEG = float.Parse(partes[1], ci); var tomadas = partes[2].Split('|');
    string dirF = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p06_transito/"; System.IO.Directory.CreateDirectory(dirF);
    string dirM = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p06_transito/";
    string and = dirM + "andamento_p06.txt";
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", T);
    var tOrc = System.Type.GetType("PipaVerse.OrcamentoVistaCarros, Assembly-CSharp");
    System.IO.File.WriteAllText(and, "inicio " + System.DateTime.Now + " orcamento=" + (tOrc != null) + "\n");
    void FecharMenu() {
      var mn = typeof(PipaVerse.Jogo).GetField("menu", T)?.GetValue(j) as PipaVerse.Demo.MenuInicial;
      if (mn != null && mn.Aberto) (typeof(PipaVerse.Demo.MenuInicial).GetField("aoVoltar", T)?.GetValue(mn) as System.Action)?.Invoke(); }
    float Chao(float x, float z) {
      float best = float.NaN;
      foreach (var hh in Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore)) {
        var tr = hh.collider.transform; if (tr.parent != null && tr.parent.name.StartsWith("FlorestaColisores")) continue;
        if (hh.collider.attachedRigidbody != null && !hh.collider.attachedRigidbody.isKinematic) continue;
        if (hh.collider.GetComponentInParent<PipaVerse.Motorista>() != null) continue;
        if (hh.collider.bounds.size.y > 1.5f && Mathf.Max(hh.collider.bounds.size.x, hh.collider.bounds.size.z) < 1.6f) continue;
        if (float.IsNaN(best) || hh.point.y > best) best = hh.point.y; }
      return float.IsNaN(best) ? 0f : best; }
    void EsconderCartao() {
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
      var st = hud != null ? typeof(PipaVerse.UI.HudUI).GetField("start", T)?.GetValue(hud) as Component : null;
      if (st != null) st.gameObject.SetActive(false); }
    // carros: raiz + caixa 2D (centro, eixo, meio-comprimento, meia-largura)
    List<GameObject> Carros() {
      var l = new List<GameObject>();
      foreach (var m in Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None)) if (m.gameObject.activeInHierarchy) l.Add(m.gameObject);
      foreach (var c in Object.FindObjectsByType<PipaVerse.CarroEstacionado>(FindObjectsSortMode.None)) if (c.visual != null && c.visual.activeInHierarchy) l.Add(c.visual);
      for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        foreach (var t in PipaVerse.TrafegoCidade.CarrosParadosDe(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i)))
          if (t != null && t.gameObject.activeInHierarchy && t.GetComponent<PipaVerse.CarroEstacionado>() == null) l.Add(t.gameObject);
      return l; }
    bool Caixa2(GameObject g, out Vector2 c, out Vector2 u, out float hl, out float hw) {
      c = default; u = Vector2.up; hl = hw = 0f;
      var m = g.GetComponent<PipaVerse.Motorista>(); var bc = g.GetComponent<BoxCollider>();
      if (m != null && bc != null) {
        var t = g.transform; var cen = t.TransformPoint(bc.center); var f = t.forward; var sz = Vector3.Scale(bc.size, t.lossyScale);
        c = new Vector2(cen.x, cen.z); u = new Vector2(f.x, f.z).normalized; hl = Mathf.Abs(sz.z) / 2f; hw = Mathf.Abs(sz.x) / 2f; return true; }
      var lugar = g.transform.parent != null && g.transform.parent.GetComponent<PipaVerse.CarroEstacionado>() != null ? g.transform.parent : g.transform;
      if (PipaVerse.VagasEstacionados.CaixaDe(lugar, out var cx)) { c = cx.c; u = cx.u; hl = cx.hl; hw = cx.hw; return true; }
      return false; }
    float Folga(GameObject a, GameObject b) {   // > 0: separados por pelo menos isto; < 0: caixas em planta se cruzam
      if (!Caixa2(a, out var ca, out var ua, out var la, out var wa) || !Caixa2(b, out var cb, out var ub, out var lb, out var wb)) return 99f;
      var va = new Vector2(-ua.y, ua.x); var vb = new Vector2(-ub.y, ub.x); var d = cb - ca; float best = float.MinValue;
      foreach (var ax in new[] { ua, va, ub, vb }) {
        float ra = la * Mathf.Abs(Vector2.Dot(ua, ax)) + wa * Mathf.Abs(Vector2.Dot(va, ax));
        float rb = lb * Mathf.Abs(Vector2.Dot(ub, ax)) + wb * Mathf.Abs(Vector2.Dot(vb, ax));
        best = Mathf.Max(best, Mathf.Abs(Vector2.Dot(d, ax)) - ra - rb); }
      return best; }
    float Pen(GameObject a, GameObject b) {
      var bc = a.GetComponent<BoxCollider>(); if (bc == null || !bc.enabled) return 0f; float pior = 0f;
      foreach (var k in b.GetComponentsInChildren<Collider>()) {
        if (!k.enabled || k.isTrigger) continue;
        if (Physics.ComputePenetration(bc, bc.transform.position, bc.transform.rotation, k, k.transform.position, k.transform.rotation, out _, out var dist))
          pior = Mathf.Max(pior, dist); }
      return pior; }
    var fRev = typeof(PipaVerse.Jogo).GetField("revisaoFotos", T);
    // 25/11 (pedido 6): vértices da MALHA de A (MeshFilter legível, até ~300 por peça) dentro de algum colisor de B (caixa/convexo)
    int VertsDentro(GameObject a, GameObject b, ref int pecasSemLeitura) {
      var cols = b.GetComponentsInChildren<Collider>(); int n = 0;
      foreach (var mf in a.GetComponentsInChildren<MeshFilter>()) {
        var mesh = mf.sharedMesh; if (mesh == null) continue; if (!mesh.isReadable) { pecasSemLeitura++; continue; }
        var vs = mesh.vertices; int passo = Mathf.Max(1, vs.Length / 300); var M = mf.transform.localToWorldMatrix;
        for (int i = 0; i < vs.Length; i += passo) { var w = M.MultiplyPoint3x4(vs[i]);
          foreach (var k in cols) { if (!k.enabled || k.isTrigger) continue; if (k is MeshCollider mc && !mc.convex) continue; if (!k.bounds.Contains(w)) continue;
            var cp = Physics.ClosestPoint(w, k, k.transform.position, k.transform.rotation); if ((cp - w).sqrMagnitude < 1e-8f) { n++; break; } } } }
      return n; }
    bool EhPoste(Transform t) { for (int i = 0; i < 4 && t != null; i++, t = t.parent) if (t.name.ToLowerInvariant().Contains("poste")) return true; return false; }
    // carro do trânsito (BoxCollider) entrando em gente (camadas 8/9) ou poste: maior penetração (m) e quem
    float Atravessa(GameObject car, out string quem) {
      quem = ""; var bc = car.GetComponent<BoxCollider>(); if (bc == null || !bc.enabled) return 0f; float pior = 0f;
      var t = car.transform; var meia = Vector3.Scale(bc.size * 0.5f, t.lossyScale); meia = new Vector3(Mathf.Abs(meia.x), Mathf.Abs(meia.y), Mathf.Abs(meia.z));
      foreach (var k in Physics.OverlapBox(t.TransformPoint(bc.center), meia + Vector3.one * 0.05f, t.rotation, ~0, QueryTriggerInteraction.Ignore)) {
        if (k == bc || k.transform.IsChildOf(t)) continue;
        bool gente = k.gameObject.layer == PipaVerse.Tri.CamadaMoradores || k.gameObject.layer == PipaVerse.Tri.CamadaJogador;
        if (!gente && !EhPoste(k.transform)) continue;
        try { if (Physics.ComputePenetration(bc, t.position, t.rotation, k, k.transform.position, k.transform.rotation, out _, out var d) && d > pior) { pior = d; quem = (gente ? "gente:" : "poste:") + k.name; } } catch { }
      }
      return pior; }
    IEnumerator R() {
      var dono = new object(); var planos = new Plane[6]; fRev?.SetValue(j, true);   // só esconde o cartão "Clique para jogar" nas fotos
      foreach (var tom in tomadas) {
        var a = tom.Split(','); string nome = a[0]; float F(int i) => float.Parse(a[i], ci);
        bool essencial = nome.EndsWith("A");   // 25/11: tomada "...A" mede só o essencial (vista e carro x carro), mais leve
        float SEGT = a.Length > 5 ? F(5) : SEG;   // 25/11: segundos desta tomada (6º campo), senão o geral
        var pe = new Vector3(F(1), 0, F(2));
        PipaVerse.CicloDiaNoite.DefinirHora(12f);
        jog.Teleportar(new Vector3(F(1), Chao(F(1), F(2)) + 0.05f, F(2)));
        float ang0 = Mathf.Atan2(F(3) - F(1), F(4) - F(2));
        Vector3 Alvo(float ang) => new Vector3(F(1) + Mathf.Sin(ang) * 40f, Chao(F(1), F(2)) + 1.5f, F(2) + Mathf.Cos(ang) * 40f);
        for (float t = 0; t < 5f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, pe, 120f, 2f); FecharMenu(); mi.Invoke(j, new object[] { Alvo(ang0), false, 6f }); yield return null; }
        jog.Teleportar(new Vector3(F(1), Chao(F(1), F(2)) + 0.05f, F(2)));
        EsconderCartao();
        var csv = new System.Text.StringBuilder("t;vista;orc_vista;ativos_transito;folga_min;par_folga;pen_max;par_pen;parado_max_vista;vista_parados10;parado_max_todos;rodas_na_vista;roda_pior_m;roda_quem;rodas_flutuando;rodas_enterradas\n");
        int nAm = 0, maxV = 0, somaV = 0, am7 = 0, nPen = 0, amPar10 = 0; float minF = 99f, maxP = 0f, maxParV = 0f; string pf = "", pp = "";
        var hist = new int[20]; float tNext = 0f, t0 = Time.unscaledTime; var fotos = new HashSet<int>();
        int[] orc0 = new int[4];
        if (tOrc != null) { orc0[0] = (int)tOrc.GetField("OcultosVaga").GetValue(null); orc0[1] = (int)tOrc.GetField("OcultosSurgiu").GetValue(null); orc0[2] = (int)tOrc.GetField("OcultosSobreposto").GetValue(null); orc0[3] = (int)tOrc.GetField("Religados").GetValue(null); }
        int rec0 = PipaVerse.TrafegoCidade.Reciclagens; var motivos = new Dictionary<string, int>(); int foraDoPonto = 0; float maxSemMotivo = 0f; string motivoMaior = ""; float maiorParado = 0f; int totRodas = 0, totFlut = 0, totEnt = 0, totPares = 0, totSemLeitura = 0, amMalha = 0, malhaMax = 0, amAtr = 0; float atMax = 0f; string malhaQuemG = "", atQuemG = ""; float rodaPiorG = 0f; string rodaQuemG = ""; double somaDt = 0; int nDt = 0;
        while (Time.unscaledTime - t0 < SEGT) {
          float tt = Time.unscaledTime - t0;
          float ang = ang0 + tt * 6f * Mathf.Deg2Rad + Mathf.Floor(tt / 20f) * Mathf.PI;
          PipaVerse.Mundo.StreamingSetores.Fixar(dono, pe, 120f, 2f); FecharMenu(); EsconderCartao(); mi.Invoke(j, new object[] { Alvo(ang), false, 6f });
          yield return new WaitForEndOfFrame();
          foreach (int s in new[] { 10, (int)(SEGT / 2f), (int)SEGT - 10 }) if (tt >= s && !fotos.Contains(s) && s < SEGT) {
            fotos.Add(s); var tx = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(dirF + rotulo + "_" + nome + "_" + s + "s.png", tx.EncodeToPNG()); Object.Destroy(tx); }
          somaDt += Time.unscaledDeltaTime; nDt++; if (tt < tNext) continue; tNext += 0.1f; if (tt - tNext > 0.5f) tNext = tt + 0.1f;
          if ((jog.transform.position - new Vector3(pe.x, jog.transform.position.y, pe.z)).sqrMagnitude > 40f * 40f) {   // fora do ponto: volta e não mede
            jog.Teleportar(new Vector3(pe.x, Chao(pe.x, pe.z) + 0.05f, pe.z)); foraDoPonto++; continue; }
          var cam = Camera.main; if (cam == null) continue;
          GeometryUtility.CalculateFrustumPlanes(cam, planos); float far2 = cam.farClipPlane * cam.farClipPlane; var olho = cam.transform.position;
          int paresMalha = 0, semLeitura = 0, malhaAm = 0; string malhaQuem = ""; float atAm = 0f; string atQuem = "";
          var carros = Carros(); int vista = 0, vPar = 0, ativosT = 0, nRodas = 0, rodaFlut = 0, rodaEnt = 0; float parV = 0f, parT = 0f, rodaPior = 0f; string rodaQuem = "";
          foreach (var g in carros) {
            var m = g.GetComponent<PipaVerse.Motorista>();
            if (m != null) { ativosT++; parT = Mathf.Max(parT, m.Parado);
              if (m.Parado > 5f && (m.pos - olho).sqrMagnitude < 200f * 200f) { var k = m.MotivoParada.ToString() + "@" + Mathf.RoundToInt(m.pos.x / 10f) * 10 + "," + Mathf.RoundToInt(m.pos.z / 10f) * 10; motivos[k] = (motivos.TryGetValue(k, out var nk) ? nk : 0) + 1; } }
            bool v = false;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) {
              if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer) continue;
              if ((r.bounds.center - olho).sqrMagnitude < far2 && GeometryUtility.TestPlanesAABB(planos, r.bounds)) { v = true; break; } }
            if (!v) continue; vista++;
            if (m != null) { parV = Mathf.Max(parV, m.Parado); if (m.Parado > 10f) vPar++;
              { var mot = m.MotivoParada; bool legit = mot == PipaVerse.Motorista.Motivo.Regra || mot == PipaVerse.Motorista.Motivo.Caixa || mot == PipaVerse.Motorista.Motivo.Gente || (mot == PipaVerse.Motorista.Motivo.Fila && m.EsperaLegitima());
                if (m.Parado > maiorParado) { maiorParado = m.Parado; motivoMaior = $"{m.name} {mot}{(legit ? "(legítima)" : "(SEM MOTIVO)")} em ({m.pos.x:F0},{m.pos.z:F0})"; }
                if (!legit && m.Parado > maxSemMotivo) maxSemMotivo = m.Parado; }
              // 24/11 (item 9, física única): base de cada roda (centro - raio) x chão real do ChaoMundo, sem o próprio carro
              var vr = essencial ? null : g.GetComponent<PipaVerse.VeiculoRodas>();
              if (vr != null && vr.rodas != null) foreach (var rd in vr.rodas) {
                if (rd == null || rd.roda == null) continue; var cR = rd.roda.position;
                if (!PipaVerse.ChaoMundo.Medir(new Vector3(cR.x, cR.y - rd.raio, cR.z), g.transform, out var yC, out _, out _, rd.raio + 0.3f)) continue;
                float fo = cR.y - rd.raio - yC; nRodas++;
                if (Mathf.Abs(fo) > Mathf.Abs(rodaPior)) { rodaPior = fo; rodaQuem = g.name + "/" + rd.roda.name; }
                if (fo > 0.008f) rodaFlut++; else if (fo < -0.008f) rodaEnt++; } } }
          float fMin = 99f, pMax = 0f; string pF = "", pP = "";
          for (int x = 0; x < carros.Count; x++) for (int y = x + 1; y < carros.Count; y++) {
            var A = carros[x]; var B = carros[y];
            if ((A.transform.position - B.transform.position).sqrMagnitude > 15f * 15f) continue;
            float fo = Folga(A, B); if (fo < fMin) { fMin = fo; pF = A.name + "/" + B.name; }
            float p1 = Mathf.Max(Pen(A, B), Pen(B, A)); if (p1 > pMax) { pMax = p1; pP = A.name + "/" + B.name; }
            if (!essencial && fo < 0.5f) { int sl = 0; int vd = VertsDentro(A, B, ref sl) + VertsDentro(B, A, ref sl); paresMalha++; semLeitura += sl; if (vd > malhaAm) { malhaAm = vd; malhaQuem = A.name + "/" + B.name; } } }
          if (!essencial) foreach (var g in carros) { if (g.GetComponent<PipaVerse.Motorista>() == null) continue; float at = Atravessa(g, out var qa); if (at > atAm) { atAm = at; atQuem = g.name + "/" + qa; } }
          int orcV = tOrc != null ? (int)tOrc.GetField("NaVista").GetValue(null) : -1;
          if (nAm % 10 == 0) System.IO.File.WriteAllText(dirM + "medida_" + rotulo + "_" + nome + ".csv", csv.ToString());   // em disco a cada 1 s
          csv.AppendLine(string.Format(ci, "{0:F1};{1};{2};{3};{4:F2};{5};{6:F3};{7};{8:F1};{9};{10:F1};{11};{12:F3};{13};{14};{15}", tt, vista, orcV, ativosT, fMin, pF, pMax, pP, parV, vPar, parT, nRodas, rodaPior, rodaQuem, rodaFlut, rodaEnt));
          totPares += paresMalha; totSemLeitura += semLeitura; if (malhaAm > 0) amMalha++; if (malhaAm > malhaMax) { malhaMax = malhaAm; malhaQuemG = malhaQuem; }
          if (atAm > 0.01f) amAtr++; if (atAm > atMax) { atMax = atAm; atQuemG = atQuem; }
          totRodas += nRodas; totFlut += rodaFlut; totEnt += rodaEnt; if (Mathf.Abs(rodaPior) > Mathf.Abs(rodaPiorG)) { rodaPiorG = rodaPior; rodaQuemG = rodaQuem; }
          nAm++; somaV += vista; maxV = Mathf.Max(maxV, vista); if (vista > 6) am7++; hist[Mathf.Min(19, vista)]++;
          if (fMin < minF) { minF = fMin; pf = pF; } if (pMax > 0.01f) nPen++; if (pMax > maxP) { maxP = pMax; pp = pP; }
          maxParV = Mathf.Max(maxParV, parV); if (vPar > 0) amPar10++;
        }
        System.IO.File.WriteAllText(dirM + "medida_" + rotulo + "_" + nome + ".csv", csv.ToString());
        string orc = "";
        if (tOrc != null) orc = $" orc: escondidos_vaga={(int)tOrc.GetField("OcultosVaga").GetValue(null) - orc0[0]} surgiu={(int)tOrc.GetField("OcultosSurgiu").GetValue(null) - orc0[1]} sobreposto={(int)tOrc.GetField("OcultosSobreposto").GetValue(null) - orc0[2]} religados={(int)tOrc.GetField("Religados").GetValue(null) - orc0[3]}";
        var mv = string.Join(" ", motivos.OrderByDescending(kv => kv.Value).Take(12).Select(kv => kv.Key + "=" + kv.Value));
        System.IO.File.AppendAllText(and, rotulo + "_" + nome + " parados>5s a <200 m (motivo@x,z = amostras): " + mv + System.Environment.NewLine);
        var hs = string.Join(" ", Enumerable.Range(0, 20).Where(k => hist[k] > 0).Select(k => k + ":" + hist[k]));
        System.IO.File.AppendAllText(and, string.Format(ci, "{0}_{1}: quadro_medio_ms=" + (nDt > 0 ? (somaDt / nDt * 1000.0).ToString("F1", ci) : "-") + " amostras={2} ({3:F0} s) vista_max={4} vista_media={5:F2} amostras>6={6} hist[{7}] folga_min={8:F2} m ({9}) amostras_pen>1cm={10} pen_max={11:F3} m ({12}) parado_max_na_vista={13:F1} s amostras_com_parado>10s_na_vista={14} reciclagens={15}{16}\n",
          rotulo, nome, nAm, SEGT, maxV, nAm > 0 ? (float)somaV / nAm : 0f, am7, hs, minF, pf, nPen, maxP, pp, maxParV, amPar10, PipaVerse.TrafegoCidade.Reciclagens - rec0, orc + string.Format(ci, " parado_sem_motivo_max_na_vista=" + maxSemMotivo.ToString("F1", ci) + " s maior_parado_na_vista=" + maiorParado.ToString("F1", ci) + " s [" + motivoMaior + "] fora_do_ponto=" + foraDoPonto + " duracao_s=" + SEGT.ToString("F0", ci) + " rodas_medidas={0} roda_pior_cm={1:F1} ({2}) rodas_flutuando={3} rodas_enterradas={4} pares_malha_medidos={5} pecas_sem_leitura={6} amostras_malha_dentro={7} malha_max_vertices={8} ({9}) amostras_atravessa_gente_poste={10} atravessa_max={11:F3} m ({12})", totRodas, rodaPiorG * 100f, rodaQuemG, totFlut, totEnt, totPares, totSemLeitura, amMalha, malhaMax, malhaQuemG, amAtr, atMax, atQuemG)));
      }
      {
        var trf = PipaVerse.TrafegoCidade.Instancia; int feitas = 0; var usados = new HashSet<int>(); float tf = Time.unscaledTime;
        var pe0 = jog.transform.position;
        while (trf != null && feitas < 2 && Time.unscaledTime - tf < 60f) {
          PipaVerse.Mundo.StreamingSetores.Fixar(dono, pe0, 120f, 2f); FecharMenu();
          PipaVerse.Motorista esc = null; float best = 250f * 250f;
          foreach (var m in trf.Motoristas) if (m != null && m.isActiveAndEnabled && m.v < 0.3f && m.Parado > 1f && !usados.Contains(m.GetInstanceID())) { float d = (m.pos - pe0).sqrMagnitude; if (d < best) { best = d; esc = m; } }
          if (esc == null) { yield return null; continue; }
          usados.Add(esc.GetInstanceID()); var vrf = esc.GetComponent<PipaVerse.VeiculoRodas>();
          if (vrf == null || vrf.rodas == null) continue;
          foreach (var rd in vrf.rodas) {
            if (rd == null || rd.roda == null) continue;
            var cR = rd.roda.position; float lado = Mathf.Sign(Vector3.Dot(cR - esc.pos, esc.direitaV)); if (lado == 0f) lado = 1f;
            var pj = cR + esc.direitaV * lado * 2.2f - esc.frenteV * 0.6f;
            jog.Teleportar(new Vector3(pj.x, Chao(pj.x, pj.z) + 0.05f, pj.z));
            var alvoR = cR - Vector3.up * rd.raio * 0.85f;
            for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, pj, 120f, 2f); FecharMenu(); mi.Invoke(j, new object[] { alvoR, false, 1.0f }); yield return null; }
            float folgaR = float.NaN; if (PipaVerse.ChaoMundo.Medir(new Vector3(cR.x, cR.y - rd.raio, cR.z), esc.transform, out var yC, out _, out _, rd.raio + 0.3f)) folgaR = cR.y - rd.raio - yC;
            yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(dirF + rotulo + "_roda_carro" + (feitas + 1) + "_" + rd.roda.name + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
            System.IO.File.AppendAllText(and, $"foto da roda: carro {feitas + 1} {esc.name} {rd.roda.name} folga {(float.IsNaN(folgaR) ? "sem chão" : (folgaR * 1000f).ToString("F1", ci) + " mm")} (parado {esc.Parado:F1} s, {esc.MotivoParada})" + System.Environment.NewLine);
          }
          feitas++;
        }
        if (feitas < 2) System.IO.File.AppendAllText(and, $"fotos de perto: só {feitas} (nenhum carro parado a até 250 m em 60 s)" + System.Environment.NewLine);
        var pc = new Vector3(392f, 0f, -108f); jog.Teleportar(new Vector3(pc.x, Chao(pc.x, pc.z) + 0.05f, pc.z));
        for (float t = 0; t < 3f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, pc, 120f, 2f); FecharMenu(); mi.Invoke(j, new object[] { new Vector3(370f, Chao(pc.x, pc.z) + 1f, -130f), false, 4f }); yield return null; }
        yield return new WaitForEndOfFrame(); var tc = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(dirF + rotulo + "_cruzamento_semaforo10.png", tc.EncodeToPNG()); Object.Destroy(tc);
        System.IO.File.AppendAllText(and, "foto do cruzamento (semáforo 10) ok" + System.Environment.NewLine);
      }
      fRev?.SetValue(j, false); typeof(PipaVerse.Jogo).GetMethod("ConferirFim", T)?.Invoke(j, null);
      System.IO.File.AppendAllText(and, "fim\n");
    }
    j.StartCoroutine(R()); return $"indo {tomadas.Length} tomadas, {SEG} s cada";
  }
}
