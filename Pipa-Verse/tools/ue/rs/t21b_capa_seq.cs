using UnityEngine; using System.Collections.Generic; using System.Reflection; using System.Linq;
// T21 (21/10/2026, 2ª tentativa) — SÓ FOTO/MEDIÇÃO em modo de edição (fora do Play). Nada é salvo na cena.
// Monta o avatar do Eduardo (ficha do save: corpo masculino, comfy pants, Black Spike Glasses, Chic Hair; cabelo pintado de
// laranja como no print), senta na cadeira REAL da Barbearia da Quebrada (Interiores/Interior_barbearia/cena) com a pose
// pose_cadeira_sentado e veste a capa com o código do jogo (CapaBarbeiroGravada: Preparar na entrada + Configurar ao sentar).
// MODO=@ARG@:
//   tempo  -> linha do tempo em tempo real (entrada na barbearia -> andar -> sentar -> capa), visível/sumida a cada quadro,
//             e a mesma linha do tempo com a regra ANTIGA (sem preparo, some/aparece conforme o trecho está pronto)
//   laco   -> os 120 quadros do laço sentado, um por um: vista da prévia, zoom no ombro/pescoço, vista de lado com a cadeira;
//             medição por quadro (pano dentro do corpo, folga, pano x gola, pano encostado na cadeira)
// Tudo HideAndDontSave e apagado no fim; a sala volta ao estado em que estava.
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T21_barbearia_quadro_toalha/provas2/";
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
  static readonly System.Type TC = typeof(PipaVerse.Demo.CapaBarbeiroGravada);
  [System.Serializable] class DadosPose { public int quadros; public string[] ossos; public float[] rot; public float[] quadril; }

  static Transform raizAv, pescoco, sala, cena, jogadorT; static PipaVerse.AvatarProprio.AvatarMontado montado;
  static Vector3 o; static Quaternion rot; static DadosPose pose; static Transform[] alvo; static Quaternion[] rep;
  static Camera cam; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static readonly List<Object> lixo = new List<Object>();

  public static string Run() {
    string modo = "@ARG@";
    bool salaAtiva = true, interioresAtivo = true; GameObject interiores = null;
    try {
      System.IO.Directory.CreateDirectory(P);
      foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == "Interiores") interiores = g;
      if (interiores == null) return "sem Interiores";
      sala = interiores.transform.Find("Interior_barbearia"); if (sala == null) return "sem Interior_barbearia";
      cena = sala.Find("cena"); var entrada = sala.Find("entrada");
      interioresAtivo = interiores.activeSelf; salaAtiva = sala.gameObject.activeSelf;
      interiores.SetActive(true); sala.gameObject.SetActive(true);
      var f = cena.forward; f.y = 0f; f.Normalize(); o = cena.position; rot = Quaternion.LookRotation(f, Vector3.up);
      log.AppendLine($"cadeira (cena) {o} frente {f}; entrada {(entrada ? entrada.position.ToString() : "-")}; sala ativa antes={salaAtiva} Interiores ativo antes={interioresAtivo}");
      // ---- avatar do Eduardo
      var save = System.IO.File.ReadAllText(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile) + "/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json");
      var ficha = Newtonsoft.Json.Linq.JObject.Parse(save)["avatarGenies"].ToString();
      var jf = Newtonsoft.Json.Linq.JObject.Parse(ficha);
      foreach (var k in new[] { "gear-hairBase", "gear-hairR", "gear-hairG", "gear-hairB" })
        jf["colors"][k] = Newtonsoft.Json.Linq.JObject.FromObject(new { r = 0.85f, g = 0.42f, b = 0.12f, a = 1f });   // laranja do print
      var av = PipaVerse.AvatarProprio.MontadorAvatar.Montar(jf.ToString(), "t21_avatar_tmp");
      raizAv = av.transform; lixo.Add(av);
      foreach (var t in av.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PipaVerse.Tri.CamadaJogador;
      montado = av.GetComponent<PipaVerse.AvatarProprio.AvatarMontado>();
      var an = av.GetComponentInChildren<Animator>(true);
      pescoco = an.GetBoneTransform(HumanBodyBones.Neck);
      log.AppendLine("peças: " + string.Join(", ", montado.pecas));
      // o jogador fica a 0,62 m da cadeira (SentarCalculado); a raiz do avatar segue o transform do jogador
      var jg = new GameObject("t21_jogador_tmp"); jg.hideFlags = HideFlags.HideAndDontSave; lixo.Add(jg); jogadorT = jg.transform;
      jogadorT.SetPositionAndRotation(o + f * 0.62f, rot); raizAv.SetPositionAndRotation(jogadorT.position, rot);
      // pose sentada (mesma conta do jogo)
      pose = JsonUtility.FromJson<DadosPose>(Resources.Load<TextAsset>("pose_cadeira_sentado").text);
      var repouso = (Dictionary<Transform, Quaternion>)TC.GetMethod("MedirRepouso", BF).Invoke(null, new object[] { raizAv });
      var mRep = TC.GetMethod("Repouso", BF);
      var porNome = new Dictionary<string, Transform>();
      foreach (var t in raizAv.GetComponentsInChildren<Transform>(true)) if (!porNome.ContainsKey(t.name)) porNome[t.name] = t;
      alvo = new Transform[pose.ossos.Length]; rep = new Quaternion[pose.ossos.Length];
      for (int i = 0; i < alvo.Length; i++) {
        porNome.TryGetValue(pose.ossos[i], out alvo[i]);
        if (alvo[i] != null) { var args = new object[] { raizAv, repouso, alvo[i], null }; if ((bool)mRep.Invoke(null, args)) rep[i] = (Quaternion)args[3]; else alvo[i] = null; }
      }
      // câmera da prévia (CriacaoGenies, modo barbearia) e luz de estúdio do jogo (LuzEstudio, sombra suave na principal)
      var cg = new GameObject("t21_cam_tmp"); cg.hideFlags = HideFlags.HideAndDontSave; lixo.Add(cg); cam = cg.AddComponent<Camera>();
      cam.fieldOfView = 35f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f; cam.cullingMask = ~(1 << PipaVerse.Tri.CamadaPipa);
      var ud = cg.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ud.renderPostProcessing = true;
      var lgo = new GameObject("t21_luz_tmp"); lgo.hideFlags = HideFlags.HideAndDontSave; lixo.Add(lgo);
      var luz = lgo.AddComponent<PipaVerse.GTA4.LuzEstudio>(); luz.Ligar(jogadorT);
      foreach (var l in lgo.GetComponentsInChildren<Light>(true)) l.gameObject.hideFlags = HideFlags.HideAndDontSave;
      Posar(0f);
      if (modo == "tempo") Tempo(entrada); else Laco();
    } catch (System.Exception e) { log.AppendLine("ERRO: " + e); }
    finally {
      for (int i = lixo.Count - 1; i >= 0; i--) if (lixo[i] != null) Object.DestroyImmediate(lixo[i]);
      foreach (var g in Object.FindObjectsByType<PipaVerse.Demo.CapaBarbeiroGravada>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(g.gameObject);
      if (sala != null) sala.gameObject.SetActive(salaAtiva);
      if (interiores != null) interiores.SetActive(interioresAtivo);
      System.IO.File.WriteAllText(P + "log_" + modo + ".txt", log.ToString());
    }
    return log.ToString();
  }

  // pose do quadro q (contínuo) = mesma conta de CapaBarbeiroGravada.LerCorpoNasPoses, com mistura entre os dois quadros
  static void Posar(float q) {
    int n = pose.quadros; q = Mathf.Repeat(q, n); int a = Mathf.FloorToInt(q) % n, b = (a + 1) % n; float w = q - Mathf.Floor(q); int nOs = pose.ossos.Length;
    var qa = new Vector3(pose.quadril[3 * a], pose.quadril[3 * a + 1], pose.quadril[3 * a + 2]); var qb = new Vector3(pose.quadril[3 * b], pose.quadril[3 * b + 1], pose.quadril[3 * b + 2]);
    alvo[0].position = o + rot * Vector3.Lerp(qa, qb, w);
    for (int i = 0; i < nOs; i++) {
      if (alvo[i] == null) continue;
      int ia = 4 * (a * nOs + i), ib = 4 * (b * nOs + i);
      var ra = new Quaternion(pose.rot[ia], pose.rot[ia + 1], pose.rot[ia + 2], pose.rot[ia + 3]); var rb = new Quaternion(pose.rot[ib], pose.rot[ib + 1], pose.rot[ib + 2], pose.rot[ib + 3]);
      alvo[i].rotation = rot * Quaternion.Slerp(ra, rb, w) * rep[i];
    }
  }

  static PipaVerse.Demo.CapaBarbeiroGravada Vestir(float quadro) {
    montado.TirarCima(true);
    foreach (var t in raizAv.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PipaVerse.Tri.CamadaJogador;
    var pano = PipaVerse.Pipa.MaterialLit(new Color(0.025f, 0.025f, 0.03f), 0.45f); pano.SetFloat("_Cull", 0f);
    var neo = PipaVerse.Pipa.MaterialLit(new Color(0.012f, 0.012f, 0.014f), 0.2f); neo.SetFloat("_Cull", 0f);
    lixo.Add(pano); lixo.Add(neo);
    var go = new GameObject("CapaBarbeiro"); go.hideFlags = HideFlags.HideAndDontSave;
    var c = go.AddComponent<PipaVerse.Demo.CapaBarbeiroGravada>(); c.Quadro = quadro;
    if (!c.Configurar(o, rot, pescoco, pano, neo, PipaVerse.Tri.CamadaJogador)) throw new System.Exception("Configurar falhou");
    foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
    lixo.Add(go);
    return c;
  }

  static void Aplicar(PipaVerse.Demo.CapaBarbeiroGravada c) => TC.GetMethod("Aplicar", BF).Invoke(c, null);
  static Renderer RCapa(PipaVerse.Demo.CapaBarbeiroGravada c) => (Renderer)TC.GetField("rCapa", BF).GetValue(c);
  static bool Pronto(PipaVerse.Demo.CapaBarbeiroGravada c, int k) => (bool)TC.GetMethod("Pronto", BF).Invoke(c, new object[] { k });
  static void LimparGuardados() { var g = TC.GetField("guardados", BF).GetValue(null); g.GetType().GetMethod("Clear").Invoke(g, null); }

  // ---------------------------------------------------------------- câmeras
  static void CamPrevia() {
    var an = raizAv.GetComponentInChildren<Animator>(true);
    var hips = an.GetBoneTransform(HumanBodyBones.Hips); var head = an.GetBoneTransform(HumanBodyBones.Head);
    var center = Vector3.Lerp(hips.position, head.position, 0.5f);
    var posCam = center + Quaternion.AngleAxis(15f, Vector3.up) * jogadorT.forward * 2.7f + Vector3.up * 0.25f;
    if (Physics.Linecast(center, posCam, out var bate, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) posCam = bate.point + (center - posCam).normalized * 0.2f;
    cam.transform.position = posCam; cam.transform.LookAt(center); cam.fieldOfView = 35f;
  }
  static void CamOmbro() {   // ombro esquerdo do avatar = direita da imagem da prévia (onde está o afundamento do print)
    var esq = -(rot * Vector3.right);
    var alvoP = pescoco.position + esq * 0.13f - Vector3.up * 0.04f;
    cam.transform.position = alvoP + (rot * Vector3.forward) * 0.55f + esq * 0.15f + Vector3.up * 0.18f; cam.transform.LookAt(alvoP); cam.fieldOfView = 35f;
  }
  static void CamLado() {
    var dir = rot * Vector3.right; var centro = o + Vector3.up * 0.75f;
    cam.transform.position = centro + dir * 2.2f + (rot * Vector3.forward) * 0.35f + Vector3.up * 0.15f; cam.transform.LookAt(centro); cam.fieldOfView = 40f;
  }
  // No modo de edição a malha com esqueleto (SkinnedMeshRenderer) NÃO é refeita a cada cam.Render() de um script: ela fica na pose
  // do primeiro render (o corpo "atravessava" a capa nas fotos por isso). Para a foto mostrar a pose de verdade, cada malha do avatar
  // é assada (BakeMesh, a mesma malha deformada que o jogo desenha) num objeto temporário só durante a foto.
  static readonly Dictionary<SkinnedMeshRenderer, (GameObject g, Mesh m)> proxies = new Dictionary<SkinnedMeshRenderer, (GameObject, Mesh)>();
  static void Foto(string arq, int w, int h) {
    var ligados = new List<SkinnedMeshRenderer>();
    if (raizAv != null) foreach (var r in raizAv.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!r.enabled || r.sharedMesh == null) continue;
      if (!proxies.TryGetValue(r, out var px)) { var g = new GameObject("t21_proxy"); g.hideFlags = HideFlags.HideAndDontSave; var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterials = r.sharedMaterials; g.layer = r.gameObject.layer; lixo.Add(g); lixo.Add(m); proxies[r] = px = (g, m); }
      r.BakeMesh(px.m, true); px.g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); px.g.SetActive(true);
      r.enabled = false; ligados.Add(r); }
    FotoCam(arq, w, h);
    foreach (var r in ligados) { r.enabled = true; proxies[r].g.SetActive(false); }
  }
  static void FotoCam(string arq, int w, int h) {
    var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
    System.IO.File.WriteAllBytes(arq, t.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }

  // ---------------------------------------------------------------- linha do tempo (tempo real)
  static void Tempo(Transform entrada) {
    float andar = entrada != null ? (entrada.position - (cena.position + cena.forward * 0.62f)).magnitude / 2.0f : 1.5f;   // Jogador.andar = 2 m/s
    // pior caso realista: entra, anda direto até a cadeira e aperta E na hora; sentar 54 q (1,8 s) + transição 0,4 s
    float tCapa = andar + 1.8f + 0.4f;
    log.AppendLine($"andar entrada->cadeira {andar:0.00} s; capa vestida em t={tCapa:0.00} s depois de entrar");
    for (int regra = 0; regra < 2; regra++) {   // 0 = DEPOIS (preparo na entrada), 1 = ANTES (sem preparo, regra antiga de visibilidade)
      LimparGuardados();
      string nome = regra == 0 ? "depois" : "antes";
      var pasta = P + "tempo_" + nome + "/"; System.IO.Directory.CreateDirectory(pasta);
      var sw = System.Diagnostics.Stopwatch.StartNew();
      if (regra == 0) {
        var h = System.Diagnostics.Stopwatch.StartNew();
        montado.TirarCima(true);
        PipaVerse.Demo.CapaBarbeiroGravada.Preparar(o, rot, pescoco);
        montado.TirarCima(false);
        log.AppendLine($"[depois] preparo na entrada (tela preta da transição): {h.ElapsedMilliseconds} ms no quadro");
      }
      PipaVerse.Demo.CapaBarbeiroGravada c = null; var linha = new System.Text.StringBuilder(); int trocas = 0; bool ultimo = false; float tVis = -1f; int foto = 0;
      int visQ = 0, totQ = 0;
      while (true) {
        float t = (float)sw.Elapsed.TotalSeconds;
        if (t > tCapa + 7f) break;
        if (t < tCapa) { System.Threading.Thread.Sleep(15); continue; }
        float q = ((t - tCapa + 0.4f) * 30f) % 120f;
        Posar(q);
        if (c == null) c = Vestir(q);
        c.Quadro = q; Aplicar(c);
        bool vis = RCapa(c).enabled;
        if (regra == 1) {   // regra ANTIGA (até 20/10): mostra se há quadro pronto até 2 antes e até 3 depois; senão some
          int a = Mathf.FloorToInt(q) % 120; int ia = -1, ib = -1;
          for (int d = 0; d <= 2 && ia < 0; d++) if (Pronto(c, (a - d + 120) % 120)) ia = d;
          for (int d = 1; d <= 3 && ib < 0; d++) if (Pronto(c, (a + d) % 120)) ib = d;
          vis = ia >= 0 && ib >= 0;
          RCapa(c).enabled = vis; ((Renderer)TC.GetField("rGola", BF).GetValue(c)).enabled = vis;
        }
        totQ++; if (vis) visQ++;
        if (vis != ultimo) { trocas++; ultimo = vis; linha.AppendLine($"  t={t:0.000} s ({t - tCapa:+0.000;-0.000} s da capa vestida): {(vis ? "APARECE" : "SOME")}"); if (vis && tVis < 0) tVis = t - tCapa; }
        if (foto < 400 && (regra == 0 || foto < 160)) { CamPrevia(); Foto(pasta + $"f{foto:000}_t{(t - tCapa) * 1000f:00000}ms_{(vis ? "vis" : "sumida")}.png", 288, 360); foto++; }
      }
      int prontos = 0; for (int k = 0; k < 120; k++) if (Pronto(c, k)) prontos++;
      log.AppendLine($"[{nome}] {totQ} quadros em 7 s depois de vestir; capa visível em {visQ}; trocas aparece/some: {trocas}; 1ª vez visível {tVis:0.000} s depois de vestir; quadros ajustados prontos no fim: {prontos}/120; fotos: {foto} em {pasta}");
      log.Append(linha);
      Object.DestroyImmediate(c.gameObject); montado.TirarCima(false);
    }
  }

  // ---------------------------------------------------------------- os 120 quadros, um por um, com medição
  static void Laco() {
    LimparGuardados();
    montado.TirarCima(true); PipaVerse.Demo.CapaBarbeiroGravada.Preparar(o, rot, pescoco); montado.TirarCima(false);
    var c = Vestir(0f);
    var sw = System.Diagnostics.Stopwatch.StartNew();
    while (sw.Elapsed.TotalSeconds < 120) { bool ok = true; for (int k = 0; k < 120 && ok; k++) ok = Pronto(c, k); if (ok) break; System.Threading.Thread.Sleep(50); }
    log.AppendLine($"ajuste completo (editor/Mono) {sw.Elapsed.TotalSeconds:0.0} s depois de vestir (já tinha sido iniciado no preparo)");
    foreach (var s in new[] { "laco_previa", "laco_ombro", "laco_lado" }) System.IO.Directory.CreateDirectory(P + s);
    // malhas do corpo que a capa respeita (mesma regra do jogo: sem cabelo/olhos/boca/cílios/sobrancelha/barba)
    var fora = new[] { "cabelo", "boca", "olhoD", "olhoE", "cilios", "sobrancelha", "barba" };
    var rends = raizAv.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(r => r.enabled && r.sharedMesh != null && !(montado.papeis.TryGetValue(r, out var p) && System.Array.IndexOf(fora, p) >= 0)).ToList();
    var mfC = c.transform.Find("Pano").GetComponent<MeshFilter>(); var mfG = c.transform.Find("Gola").GetComponent<MeshFilter>();
    // colisores da cadeira (dentro da sala, perto da cena)
    var cadeira = sala.GetComponentsInChildren<Collider>(false).Where(k => !k.isTrigger && k.name != "chao" && k.name != "bancadas" && k.bounds.SqrDistance(o + Vector3.up * 0.6f) < 0.8f * 0.8f).ToArray();
    var setCad = new HashSet<Collider>(cadeira); var buf = new Collider[16];
    log.AppendLine("colisores da cadeira: " + string.Join(", ", cadeira.Select(k => k.name)));
    var baked = new Mesh(); lixo.Add(baked);
    var csv = new System.Text.StringBuilder("quadro;dentro_corpo;folga_min_mm;vert_menos_2mm;pano_cruza_gola;pano_na_cadeira_2cm;gola_dentro_pescoco\n");
    int totDentro = 0, totCruza = 0; float folgaGlobal = 1f; int min2Global = 0;
    for (int q = 0; q < 120; q++) {
      Posar(q); c.Quadro = q; Aplicar(c);
      // corpo vestido no mundo
      var V = new List<Vector3>(); var T = new List<int>();
      foreach (var r in rends) { r.BakeMesh(baked, true); var vs = baked.vertices; var M = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); int b0 = V.Count; foreach (var v in vs) V.Add(M.MultiplyPoint3x4(v)); foreach (var i in r.sharedMesh.triangles) T.Add(i + b0); }
      var g = new Grade(V, T, 0.02f);
      var cp = mfC.sharedMesh.vertices; var cw = new Vector3[cp.Length]; for (int i = 0; i < cp.Length; i++) cw[i] = c.transform.TransformPoint(cp[i]);
      var gp = mfG.sharedMesh.vertices; var gw = new Vector3[gp.Length]; for (int i = 0; i < gp.Length; i++) gw[i] = c.transform.TransformPoint(gp[i]);
      int dentro = 0, menos2 = 0; float fmin = 1f;
      foreach (var p in cw) { if (!g.Perto(p, 0.04f, out float d, out bool dent)) continue; if (dent) dentro++; else { if (d < fmin) fmin = d; if (d < 0.002f) menos2++; } }
      int golaDentro = 0; foreach (var p in gw) { if (g.Perto(p, 0.04f, out float d, out bool dent) && dent) golaDentro++; }
      // pano x gola: arestas do pano perto do pescoço que atravessam triângulos da gola
      int cruza = 0; var tg = mfG.sharedMesh.triangles; var tc = mfC.sharedMesh.triangles; var pesc = pescoco.position;
      for (int i = 0; i < tc.Length; i += 3) for (int e = 0; e < 3; e++) {
        var A = cw[tc[i + e]]; var B = cw[tc[i + (e + 1) % 3]]; if ((A - pesc).sqrMagnitude > 0.15f * 0.15f) continue;
        for (int j = 0; j < tg.Length; j += 3) if (Corta(A, B, gw[tg[j]], gw[tg[j + 1]], gw[tg[j + 2]])) { cruza++; break; } }
      int naCadeira = 0; foreach (var p in cw) { int nb = Physics.OverlapSphereNonAlloc(p, 0.02f, buf, ~0, QueryTriggerInteraction.Ignore); for (int z = 0; z < nb; z++) if (setCad.Contains(buf[z])) { naCadeira++; break; } }
      csv.AppendLine($"{q};{dentro};{fmin * 1000f:0.00};{menos2};{cruza};{naCadeira};{golaDentro}");
      totDentro += dentro; totCruza += cruza; if (fmin < folgaGlobal) folgaGlobal = fmin; min2Global += menos2;
      CamPrevia(); Foto(P + $"laco_previa/q{q:000}.png", 360, 450);
      CamOmbro(); Foto(P + $"laco_ombro/q{q:000}.png", 360, 300);
      if (q % 10 == 0) { CamLado(); Foto(P + $"laco_lado/q{q:000}.png", 480, 400); }
      if (q == 0 || q == 30 || q == 60 || q == 90) { CamPrevia(); Foto(P + $"previa_grande_q{q:000}.png", 720, 900); CamLado(); Foto(P + $"lado_grande_q{q:000}.png", 900, 750); CamOmbro(); Foto(P + $"ombro_grande_q{q:000}.png", 900, 750); }
    }
    System.IO.File.WriteAllText(P + "medicao_laco.csv", csv.ToString());
    log.AppendLine($"120 quadros: vértices do pano DENTRO do corpo (soma) = {totDentro}; menor folga pano-corpo = {folgaGlobal * 1000f:0.00} mm; vértices < 2 mm (soma) = {min2Global}; arestas do pano cruzando a gola (soma) = {totCruza}");
    // mesma comparação: gravada SEM ajuste (o que a capa era antes do ajuste ao corpo) nos quadros 0 e 60
    TC.GetField("ajCapa", BF).SetValue(c, null);
    foreach (var q in new[] { 0, 60 }) { Posar(q); c.Quadro = q; Aplicar(c); CamPrevia(); Foto(P + $"sem_ajuste_previa_q{q:000}.png", 720, 900); CamOmbro(); Foto(P + $"sem_ajuste_ombro_q{q:000}.png", 900, 750); }
  }

  static bool Corta(Vector3 a, Vector3 b, Vector3 p0, Vector3 p1, Vector3 p2) {
    var e1 = p1 - p0; var e2 = p2 - p0; var d = b - a; var h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h);
    if (Mathf.Abs(det) < 1e-12f) return false; float inv = 1f / det; var s = a - p0; float u = Vector3.Dot(s, h) * inv; if (u < 0f || u > 1f) return false;
    var qv = Vector3.Cross(s, e1); float v = Vector3.Dot(d, qv) * inv; if (v < 0f || u + v > 1f) return false; float t = Vector3.Dot(e2, qv) * inv; return t > 0f && t < 1f;
  }

  // grade simples: ponto mais perto na malha (distância real) e lado (normal do triângulo mais perto)
  class Grade {
    readonly List<Vector3> V; readonly List<int> T; readonly float c; readonly Dictionary<long, List<int>> cel = new Dictionary<long, List<int>>();
    static long K(int x, int y, int z) => ((long)(x + 100000) << 40) | ((long)(y + 100000) << 20) | (long)(z + 100000);
    public Grade(List<Vector3> v, List<int> t, float tam) { V = v; T = t; c = tam;
      for (int f = 0; f < t.Count / 3; f++) { var a = v[t[3 * f]]; var b = v[t[3 * f + 1]]; var d = v[t[3 * f + 2]]; var mn = Vector3.Min(a, Vector3.Min(b, d)); var mx = Vector3.Max(a, Vector3.Max(b, d));
        for (int x = Mathf.FloorToInt(mn.x / c); x <= Mathf.FloorToInt(mx.x / c); x++) for (int y = Mathf.FloorToInt(mn.y / c); y <= Mathf.FloorToInt(mx.y / c); y++) for (int z = Mathf.FloorToInt(mn.z / c); z <= Mathf.FloorToInt(mx.z / c); z++) {
          var k = K(x, y, z); if (!cel.TryGetValue(k, out var l)) cel[k] = l = new List<int>(); l.Add(f); } } }
    public bool Perto(Vector3 p, float alc, out float dist, out bool dentro) {
      int R = Mathf.CeilToInt(alc / c); int cx = Mathf.FloorToInt(p.x / c), cy = Mathf.FloorToInt(p.y / c), cz = Mathf.FloorToInt(p.z / c);
      float best = alc * alc; int bf = -1; Vector3 bq = default; var vis = new HashSet<int>(); var cand = new List<(int f, float d)>();
      for (int x = cx - R; x <= cx + R; x++) for (int y = cy - R; y <= cy + R; y++) for (int z = cz - R; z <= cz + R; z++) {
        if (!cel.TryGetValue(K(x, y, z), out var l)) continue;
        foreach (var f in l) { if (!vis.Add(f)) continue; var q = Mais(p, V[T[3 * f]], V[T[3 * f + 1]], V[T[3 * f + 2]]); float d = (q - p).sqrMagnitude; cand.Add((f, d)); if (d < best) { best = d; bf = f; bq = q; } } }
      dist = Mathf.Sqrt(best); dentro = false; if (bf < 0) return false;
      var n = Vector3.Cross(V[T[3 * bf + 1]] - V[T[3 * bf]], V[T[3 * bf + 2]] - V[T[3 * bf]]);
      // lado pela pseudonormal (soma das normais dos triângulos igualmente perto): dobras/bordas da malha não enganam
      float lim = (dist + 0.0005f) * (dist + 0.0005f); var pn = Vector3.zero;
      foreach (var (f, d) in cand) if (d <= lim) pn += Vector3.Cross(V[T[3 * f + 1]] - V[T[3 * f]], V[T[3 * f + 2]] - V[T[3 * f]]).normalized;
      dentro = Vector3.Dot(p - bq, pn) < 0f && dist < 0.03f; return true; }
    static Vector3 Mais(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
      Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0f && d2 <= 0f) return a;
      Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0f && d4 <= d3) return b;
      float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
      Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0f && d5 <= d6) return c;
      float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
      float va = d3 * d6 - d5 * d4; if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
      float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den); }
  }
}
