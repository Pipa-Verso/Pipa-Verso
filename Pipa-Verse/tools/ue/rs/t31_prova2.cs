// 12/11/2026 23:xx (t31 — RODADA 2 da prova, só o que a prova 1 não mediu). Prova 1 (22:36, 23 voltas): guiar na manobra, velocidade
// e saída para a frente MEDIDOS (todas OK); mas as MÃOS saíram "antes=-1,0 entrada=0,0 manobra=0,0" em todas = NÃO MEDIU: o Mao()
// procurava filhos "Grip"/"Grip.001", e a BMX usada (BMX_Vermelha_*) tem "Grip.002"/"Grip.003" (Objetos/BMX/BMX_Vermelha.prefab;
// só a BMX_Azul tem "Grip"/"Grip.001") e o Animator vinha de AvatarJogador.AnimatorVisivel. Esta versão:
//  • manoplas = filhos cujo nome COMEÇA com "Grip" (esq./dir. pelo x local); Animator humano do jogador (o mesmo do t02);
//  • diagnóstico do GuidaoBike (quantas peças achou de 9; temE/temD) — se 0, o guidão não esterça e as mãos não seguem a manopla
//    nesta bike (os nomes "Bars/Grip/Front Wheel" do GuidaoBike.cs:18-19 e dos clipes de barspin só existem na BMX_Azul);
//  • 9 voltas (as do vídeo + amostra), não 23, para caber na vez; ARG troca a lista;
//  • teleporta antes para a reta do campo do parque (770,75; 0,50; 38,08) — a prova 1 achou a reta onde o jogador estava.
// Saída: tools/agentes_12-11/t31_manobras_bike2/prova2/ (resumo.txt, log_<id>.txt, fotos). Não entra/sai do Play, não grava nada.
// 12/11/2026 (t31, vídeo "Manobras bike 2"): PROVA no Play já aberto com a cidade carregada (não entra/sai do Play, não grava nada).
// Monta a BMX livre mais perto (tecla E de verdade) numa reta plana achada em volta do jogador e, para CADA manobra BMX do catálogo,
// volta ao começo da reta, pedala com W de verdade (Input System), aperta J de verdade (manobra na vaga J; as de laço segurando),
// segura D durante a manobra (guiar) e segue com W depois. Registra quadro a quadro (v, yaw, manobra, quadro, mãos × manoplas) e
// mede: velocidade na entrada / mínima na manobra, quanto virou DURANTE a manobra, velocidade na saída, tempo até andar para a
// frente e até 90% da velocidade, e a distância das mãos às manoplas (antes / pior na entrada / pior na manobra / 1 s depois).
// Uma volta extra do hop_180 com o SemPenetracao desligado (diagnóstico do braço). Fotos com ScreenCapture (câmera do jogo).
// ARG: "" (todas) ou lista "hop_180,endo" · "ler" devolve o resumo.
// Saída: tools/agentes_12-11/t31_manobras_bike2/prova/ (resumo.txt, log_<id>.txt, t31_<id>_<n>.png)
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Reflection; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t31_manobras_bike2/prova2/";
  static readonly string[] TODAS = { "hop_180", "half_cab", "hop_360", "one_hander", "one_footer", "no_footer", "endo", "track_stand", "manual",
    "nose_manual", "fakie", "wheelie", "tabletop", "hop_barspin", "double_barspin", "truckdriver", "backflip", "hang_five", "hitchhiker",
    "peg_wheelie", "seat_grab", "superman_seat_grab", "hop_180#semPen" };
  static readonly string[] AMOSTRA = { "hop_180", "half_cab", "one_hander", "endo", "track_stand", "fakie", "hop_barspin", "superman_seat_grab", "hop_180#semPen" };
  static Transform gripE, gripD;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void S(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);

  static PipaVerse.Jogador jog; static PipaVerse.Pedalar ped; static Animator an; static Behaviour pen; static PipaVerse.Demo.EstadoDemo est;
  static List<string> fila; static int idx; static string id; static bool laco, semPen; static float durClipe, tRun0, tFimRun; static int etapa;
  static Vector3 inicio; static float yaw0; static StringBuilder log = new StringBuilder(), res = new StringBuilder();
  static List<(Key k, float a, float b)> jan = new List<(Key, float, float)>(); static float tKeys0;
  // medições da volta
  static float vEntra, vMin, yawIni, yawUlt, tIni, tFim, vSai, tFrente, t90, mAntes, mEntrada, mManobra, mDepois; static int nAntes, fotos; static bool comecou, acabou;
  static float yawGiro, giroMax; static string clipeAtual;

  public static string Run() {
    if (ARG == "ler") return System.IO.File.Exists(D + "resumo.txt") ? System.IO.File.ReadAllText(D + "resumo.txt") : "sem resumo";
    if (!Application.isPlaying) return "fora do Play";
    jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (jog == null) return "sem jogador"; ped = jog.GetComponent<PipaVerse.Pedalar>();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); est = jogo != null ? G(jogo, "estado") as PipaVerse.Demo.EstadoDemo : null; if (est == null) return "sem estado";
    an = jog.GetComponentsInChildren<Animator>().FirstOrDefault(x => x.isHuman && x.isActiveAndEnabled); if (an == null) { var av = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>(); an = av != null ? av.AnimatorVisivel : null; }
    pen = an != null ? (Behaviour)(an.GetComponentInParent<PipaVerse.Avatares.SemPenetracao>() ?? an.GetComponentInChildren<PipaVerse.Avatares.SemPenetracao>()) : null;
    System.IO.Directory.CreateDirectory(D); foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    fila = (string.IsNullOrEmpty(ARG.Trim()) || ARG.StartsWith("@")) ? AMOSTRA.ToList() : ARG == "todas" ? TODAS.ToList() : ARG.Split(',').Select(x => x.Trim()).ToList();
    Application.runInBackground = true; EditorApplication.isPaused = false;
    // reta plana: a direção (de 16 em volta do jogador) com mais metros de chão a ±12 cm e nada a 0,4–1,4 m de altura
    if (ped.Ativo) ped.Desmontar();
    { var pp = new Vector3(770.75f, 0.50f, 38.08f); if (PipaVerse.Bicicleta.ChaoY(pp + Vector3.up, out float yp)) pp.y = yp; jog.Teleportar(pp); Physics.SyncTransforms(); }
    var p0 = jog.transform.position; float melhor = -1f, melhorYaw = 0f;
    for (int k = 0; k < 16; k++) {
      float y = k * Mathf.PI / 8f; var fr = PipaVerse.Tri.Frente(y); float livre = 0f;
      if (!PipaVerse.Bicicleta.ChaoY(p0 + Vector3.up, out float y0)) continue;
      for (float x = 0.5f; x <= 45f; x += 0.5f) {
        if (!PipaVerse.Bicicleta.ChaoY(p0 + fr * x + Vector3.up, out float yy) || Mathf.Abs(yy - y0) > 0.12f) break;
        if (Physics.Raycast(new Vector3(p0.x, y0 + 0.9f, p0.z) + fr * (x - 0.5f), fr, 0.5f, ~0, QueryTriggerInteraction.Ignore)) break;
        livre = x;
      }
      if (livre > melhor) { melhor = livre; melhorYaw = y; }
    }
    res.Clear(); res.AppendLine($"# t31 prova {System.DateTime.Now:HH:mm:ss}  reta livre {melhor:F1} m a partir de {p0:F2} yaw {melhorYaw * Mathf.Rad2Deg:F0}°  semPenetracao={(pen != null ? "achado" : "NAO ACHADO")}");
    // GuidaoBike em CADA BMX do mapa (as 4 cores): o mesmo Capturar que o montar usa, numa instância nova (só lê as peças)
    foreach (var bb in PipaVerse.Bicicleta.Todos.Where(x => x != null).OrderBy(x => x.name)) {
      try { var gb = new PipaVerse.GuidaoBike(); gb.Capturar(bb); var ts = typeof(PipaVerse.GuidaoBike).GetField("ts", F).GetValue(gb) as Transform[];
        res.AppendLine($"  {bb.name}: GuidaoBike achou {(ts == null ? 0 : ts.Length)} de 9 (temE={typeof(PipaVerse.GuidaoBike).GetField("temE", F).GetValue(gb)} temD={typeof(PipaVerse.GuidaoBike).GetField("temD", F).GetValue(gb)}) | Grip→{PecaNome(bb, "Grip")} Grip.001→{PecaNome(bb, "Grip.001")}"); }
      catch (System.Exception e) { res.AppendLine($"  {bb.name}: GuidaoBike erro {e.Message}"); }
    }
    if (melhor < 25f) res.AppendLine("AVISO: reta curta (<25 m) — teleporte o jogador para uma rua larga e rode de novo");
    // bike livre mais perto estacionada ao lado, montar com E de verdade
    if (ped.Ativo) ped.Desmontar();
    var bike = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(b => !b.Montada).OrderBy(b => (b.transform.position - p0).sqrMagnitude).FirstOrDefault();
    if (bike == null) return "sem BMX";
    PipaVerse.Bicicleta.ChaoY(p0 + Vector3.up, out float yc);
    bike.Estacionar(new Vector3(p0.x, yc + 0.03f, p0.z), melhorYaw);
    jog.Teleportar(bike.transform.position - (PipaVerse.Tri.Rot(melhorYaw) * Vector3.right) * 0.6f + Vector3.up * 0.05f); jog.facing = melhorYaw;
    idx = -1; etapa = 0; tRun0 = Time.time; jan.Clear(); jan.Add((Key.E, 0.6f, 0.75f)); tKeys0 = Time.time;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B; EditorApplication.update -= Q; EditorApplication.update += Q;
    System.IO.File.WriteAllText(D + "resumo.txt", res.ToString() + "(rodando)");
    return $"rodando {fila.Count} voltas (~{fila.Count * 9} s); reta {melhor:F1} m; 'ler' para o resumo";
  }

  static void B() {
    var kb = Keyboard.current; if (kb == null) return;
    if (!Application.isPlaying || fila == null) { InputSystem.onBeforeUpdate -= B; if (kb != null) InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); return; }
    float t = Time.time - tKeys0; var ks = jan.Where(w => t >= w.a && t < w.b).Select(w => w.k).Distinct().ToArray();
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, new KeyboardState(ks), InputUpdateType.Dynamic);
  }

  static string PecaNome(PipaVerse.Bicicleta b, string n) {   // funciona antes e depois do patch (PecaPorNome só existe depois)
    var m = typeof(PipaVerse.Bicicleta).GetMethod("PecaPorNome", F);
    var t = m != null ? m.Invoke(b, new object[] { n }) as Transform : b.transform.Find(n);
    return (t != null ? t.name : "nada") + (m == null ? " (sem patch)" : "");
  }
  static Vector3 Cg(Transform g) { var r = g.GetComponent<Renderer>(); return r != null ? r.bounds.center : g.position; }
  static PipaVerse.Bicicleta bikeGrips;
  static float Mao(HumanBodyBones b, string grip) {
    if (an == null || ped.Bike == null) return -1f;
    if (bikeGrips != ped.Bike) {
      bikeGrips = ped.Bike; var bt = ped.Bike.transform;
      var gs = ped.Bike.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Grip")).OrderBy(t => bt.InverseTransformPoint(Cg(t)).x).ToList();
      gripE = gs.Count > 0 ? gs[0] : null; gripD = gs.Count > 1 ? gs[gs.Count - 1] : null;
      string diag = "?";
      try { var gb = typeof(PipaVerse.Pedalar).GetField("guidaoBike", F).GetValue(ped); var ts = gb.GetType().GetField("ts", F).GetValue(gb) as Transform[];
        diag = $"GuidaoBike achou {(ts == null ? 0 : ts.Length)} de 9 peças (temE={gb.GetType().GetField("temE", F).GetValue(gb)} temD={gb.GetType().GetField("temD", F).GetValue(gb)})"; } catch (System.Exception e) { diag = "GuidaoBike: " + e.Message; }
      res.AppendLine($"bike {ped.Bike.name}: manoplas {string.Join(",", gs.Select(x => x.name))} (E={gripE?.name} D={gripD?.name}) | {diag} | animator={an.name}");
    }
    var m = an.GetBoneTransform(b); var g = grip == "Grip" ? gripE : gripD; if (m == null || g == null) return -1f;
    return Vector3.Distance(m.position, Cg(g)) * 100f;
  }

  static void Proxima() {
    idx++; fila = fila ?? new List<string>();
    if (idx >= fila.Count) { Fim(); return; }
    var nome = fila[idx]; semPen = nome.EndsWith("#semPen"); id = nome.Replace("#semPen", "");
    string clipe = PipaVerse.ManobraBmx.IdClipe(id); var c = PipaVerse.ManobraBmx.De(clipe); clipeAtual = clipe;
    if (c == null) { res.AppendLine($"{nome}: SEM CLIPE"); Proxima(); return; }
    laco = c.laco; durClipe = c.quadros / c.fps; yawGiro = c.giroFinal;
    if (pen != null) pen.enabled = !semPen;
    for (int i = 0; i < 4; i++) { while (est.bike.equipadas.Count <= i) est.bike.equipadas.Add(""); est.bike.equipadas[i] = i == 0 ? id : ""; }
    est.bike.colecao ??= new List<string>(); if (!est.bike.colecao.Contains(id)) est.bike.colecao.Add(id);
    M(ped, "MoverJogador", inicio); S(ped, "yaw", yaw0); S(ped, "v", 0f); S(ped, "retomaV", 0f);
    // W o tempo todo; J na vaga (laço: segura 2,5 s); guia D e depois A durante a manobra; depois anda 3 s com W
    float tJ = 2.2f, fimJ = laco ? tJ + 2.5f : tJ + 0.12f; tFimRun = (laco ? fimJ : tJ + durClipe + 0.4f) + 3.0f;
    jan.Clear(); jan.Add((Key.W, 0.05f, tFimRun)); jan.Add((Key.J, tJ, fimJ)); jan.Add((Key.D, tJ + 0.1f, tJ + 0.65f)); jan.Add((Key.A, tJ + 0.65f, tJ + 1.2f)); tKeys0 = Time.time; tRun0 = Time.time;
    vEntra = 0f; vMin = 99f; tIni = tFim = -1f; vSai = 0f; tFrente = t90 = -1f; mAntes = 0f; nAntes = 0; mEntrada = mManobra = mDepois = 0f; comecou = acabou = false; fotos = 0; giroMax = 0f;
    log.Clear(); log.AppendLine($"# {nome} laco={laco} clipe={durClipe:F2}s giroClipe={yawGiro}°  t fr teclas v yaw manobra q pulando dMaoE dMaoD x z");
  }

  static void Q() {
    if (!Application.isPlaying) { EditorApplication.update -= Q; return; }
    float t = Time.time - tRun0;
    if (etapa == 0) {   // montando
      if (ped.Ativo && !ped.Animando && t > 1.5f) { if (idx < 0) { inicio = jog.transform.position; yaw0 = (float)G(ped, "yaw"); } res.AppendLine($"montou com E: {ped.Bike.name} em {inicio:F2}"); etapa = 1; Proxima(); }
      else if (t > 6f) { if (!ped.Ativo) { res.AppendLine("E nao montou em 6 s -> AlternarMontar"); ped.AlternarMontar(true); } tRun0 = Time.time - 1.6f; }
      return;
    }
    if (etapa != 1) return;
    if (!ped.Ativo) { res.AppendLine($"{id}: DESMONTOU (queda?) em t={t:F2}"); System.IO.File.WriteAllText(D + "log_" + fila[idx].Replace("#", "_") + ".txt", log.ToString()); ped.AlternarMontar(true); etapa = 0; tRun0 = Time.time; return; }
    float v = (float)G(ped, "v"), yaw = (float)G(ped, "yaw") * Mathf.Rad2Deg, q = (float)G(ped, "qMan"); string man = ped.ManobraAtual;
    float mE = Mao(HumanBodyBones.LeftHand, "Grip"), mD = Mao(HumanBodyBones.RightHand, "Grip.001"), mm = Mathf.Max(mE, mD);
    var tk = Time.time - tKeys0; var ks = string.Join("", jan.Where(w => tk >= w.a && tk < w.b).Select(w => w.k.ToString()));
    var p = jog.transform.position;
    log.AppendLine($"{t:F2} {Time.frameCount} {ks,-4} {v,6:F2} {yaw,8:F1} {man ?? "-",-14} {q,5:F1} {(bool)G(ped, "pulando"),-5} {mE,5:F1} {mD,5:F1} {p.x:F2} {p.z:F2}");
    if (!comecou && man == clipeAtual) { comecou = true; tIni = t; vEntra = v; yawIni = yaw; Foto(); }
    if (!comecou && t > 1.0f && t < 2.2f) { mAntes += mm; nAntes++; }
    if (comecou && !acabou) {
      if (man == clipeAtual) { vMin = Mathf.Min(vMin, v); yawUlt = yaw; giroMax = Mathf.Max(giroMax, Mathf.Abs(Mathf.DeltaAngle(yawIni, yaw))); float dt = t - tIni; if (dt < 0.25f) mEntrada = Mathf.Max(mEntrada, mm); else mManobra = Mathf.Max(mManobra, mm);
        if (fotos == 1 && dt > 0.45f) Foto(); }
      else { acabou = true; tFim = t; vSai = v; Foto(); }
    }
    if (acabou) {
      if (tFrente < 0f && v > 0.05f) tFrente = t - tFim;
      if (t90 < 0f && v >= 0.9f * Mathf.Max(vEntra, 0.5f)) t90 = t - tFim;
      if (t - tFim > 0.9f && t - tFim < 1.3f) mDepois = Mathf.Max(mDepois, mm);
      if (fotos == 3 && t - tFim > 1.0f) Foto();
    }
    if (t >= tFimRun || (!comecou && t > 6f)) {
      float giro = giroMax;
      res.AppendLine($"{fila[idx],-22} {(comecou ? "OK" : "NAO COMECOU"),-11} laco={laco,-5} vEntra={vEntra:F2} vMinManobra={(comecou ? vMin : 0):F2} guiouNaManobra(max |Δyaw|)={giro:F1}° vSaida={vSai:F2} " +
        $"tAteFrente={(tFrente < 0 ? "nunca" : tFrente.ToString("F2"))}s tAte90%={(t90 < 0 ? "nunca" : t90.ToString("F2"))}s maos(cm): antes={(nAntes > 0 ? mAntes / nAntes : 0):F1} entrada={mEntrada:F1} manobra={mManobra:F1} 1s_depois={mDepois:F1}  motivo={ped.MotivoManobra}");
      System.IO.File.WriteAllText(D + "log_" + fila[idx].Replace("#", "_") + ".txt", log.ToString());
      System.IO.File.WriteAllText(D + "resumo.txt", res.ToString() + "(rodando)");
      Proxima();
    }
  }

  static void Foto() { fotos++; ScreenCapture.CaptureScreenshot(D + "t31_" + fila[idx].Replace("#", "_") + "_" + fotos + ".png"); log.AppendLine($"  [foto {fotos}]"); }

  static void Fim() {
    EditorApplication.update -= Q; if (pen != null) pen.enabled = true; jan.Clear(); fila = null;
    est.bike.equipadas[0] = "wheelie";   // estado em memória (sem gravar); o coordenador não grava o save
    res.AppendLine("FIM " + System.DateTime.Now.ToString("HH:mm:ss"));
    System.IO.File.WriteAllText(D + "resumo.txt", res.ToString());
  }
}
