// 23/11/2026 (P04 NPCs bugados): CENSO no Play (só leitura; não grava nada em Assets). @ARG@ =
//   "medir <tag> <seg> [raio]"  amostra a 4 Hz, por <seg> s, TODO personagem (pessoa e bicho) ativo a até <raio> m da câmera:
//        - DESLIZA: corpo andando (> 0,2 m/s) com as pernas paradas (giro das pernas < 8 °/s) — "pernas paradas, deslizando";
//        - POSE BASE: braços abertos na horizontal e esticados (T-pose) — humanos;
//        - SENTADO DENTRO: vértices da malha (pernas/corpo) dentro do assento (colisor do banco ou malha da cadeira), sentado há > 2 s;
//        - ESTÁTUA: corpo visível longe (> 0,5 m) do motor (o avatar ficou para trás).
//   "ler" (último resultado) | "fim" | "assentos" (lista os tipos de assento e o ponto de sentar) | "foto <nome>" | "tp x y z" | "olhar x y z dist"
// Log em tools/pedidos_2026-11-23/p04_npcs/medidas/<tag>.txt; fotos em production/qa/evidence/pedidos_2026-11-23/p04_npcs/.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public | BindingFlags.Static;
  static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static string fotos = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p04_npcs/";
  static string tag, meuId; static float dur = 30f, raio = 90f; static double t0, tAnt, gravado;
  static System.Text.StringBuilder log = new System.Text.StringBuilder();

  class Ser {
    public string nome, tipo; public bool humano; public Transform raiz; public Animator an; public Transform[] ossos; public Quaternion[] rotAnt; public int nJan; public float dtJan, giroJan = 999f;
    public Vector3 posAnt; public bool temAnt; public int amostras, andando, deslizando, tpose, estatua, longe;
    public float distMin = 999, vMax, giroAndandoSoma; public Dictionary<string, int> clipes = new Dictionary<string, int>();
    public string extra = ""; public double sentadoDesde = -1; public bool medidoSentado; public int dentroVert; public float dentroFundo, solaSentado = float.NaN; public string assento = "";
    public Vector3 ultimaPos; public float solaEmPe = float.NaN; public int invisivel; public int abertoDentro = -1; public float abertoFundo, abertoBumbum = float.NaN; public int membroCorpo = -1; public float membroFundo; public float pata = float.NaN; public string pataMalha = "", solaMalha = "";
  }
  static Dictionary<int, Ser> seres = new Dictionary<int, Ser>();

  public static string Run() {
    var a = ARG.Split(' ');
    if (a[0] == "ler") return System.IO.File.Exists(pasta + "ultimo.txt") ? System.IO.File.ReadAllText(pasta + "ultimo.txt") : "nada";
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    if (a[0] == "fim") { SessionState.SetString("p04_vivo", ""); return "fim"; }
    if (a[0] == "fov") { var c = Camera.main; float v = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); var antes = c.fieldOfView; c.fieldOfView = v; return $"fov {antes:0} -> {v:0}"; }
    if (a[0] == "trava") { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; return "mouse travado"; }
    if (a[0] == "foto") { System.IO.Directory.CreateDirectory(fotos); var f = fotos + a[1] + ".png"; ScreenCapture.CaptureScreenshot(f); return "foto " + f; }
    if (a[0] == "tp") { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.Teleportar(new Vector3(float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture))); return "tp " + j.transform.position; }
    if (a[0] == "assentos") return Assentos();
    if (a[0] == "olhar") {   // olhar x z dist [pitch]: câmera do jogo virada para (x, z), na distância dada (altura do jogador)
      var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
      var ci = System.Globalization.CultureInfo.InvariantCulture;
      var alvo = new Vector3(float.Parse(a[1], ci), j.transform.position.y, float.Parse(a[2], ci)); float dist = float.Parse(a[3], ci);
      float pitch = a.Length > 4 ? float.Parse(a[4], ci) : -0.10f;
      var rig = jogo != null ? jogo.GetType().GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig : null;
      var dd = alvo - j.transform.position; dd.y = 0;
      if (rig != null && dd.sqrMagnitude > 0.01f) { var dn = dd.normalized; rig.yaw = Mathf.Atan2(dn.x, -dn.z); rig.distancia = dist; rig.pitch = pitch; }
      j.facing = PipaVerse.Tri.YawDe(dd);
      return "olhar " + alvo + " rig=" + (rig != null);
    }
    if (a[0] == "perto") {   // perto <raio>: lista personagens/bichos perto do jogador com posição, clipe e tipo
      var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sb = new System.Text.StringBuilder(); float r = a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 40f;
      foreach (var (c, tipo) in Todos()) { if (c == null || !c.gameObject.activeInHierarchy) continue; float d = Vector3.Distance(c.transform.position, j.transform.position); if (d > r) continue;
        var p = c.GetComponent<PipaVerse.Personagem>(); bool h; var an = AnimVisivel(c, out h);
        sb.AppendLine($"{tipo} {c.name} d={d:0.0} @{c.transform.position:F1} clipe={(p != null ? p.Animacao : "-")} anim={(an != null ? an.name + (an.enabled ? "" : "[off]") : "nenhum")} tpose={(h && an != null && TPose(an))}"); }
      return sb.ToString();
    }
    if (a[0] != "medir") return "arg?";
    tag = a.Length > 1 ? a[1] : "censo"; if (a.Length > 2) float.TryParse(a[2], out dur); if (a.Length > 3) float.TryParse(a[3], out raio);
    System.IO.Directory.CreateDirectory(pasta);
    meuId = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_vivo", meuId);
    seres.Clear(); bios.Clear(); log.Clear(); t0 = tAnt = EditorApplication.timeSinceStartup; Application.runInBackground = true;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "p04 censo " + tag + " " + dur + " s raio " + raio;
  }

  static readonly HumanBodyBones[] PERNAS = { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };

  static Animator AnimVisivel(Component c, out bool humano) {
    humano = false;
    var av = c.GetComponent<PipaVerse.Avatares.AvatarJogador>();
    if (av != null && av.Pronto && av.AnimatorVisivel != null) { humano = av.AnimatorVisivel.isHuman; return av.AnimatorVisivel; }
    var p = c.GetComponent<PipaVerse.Personagem>();
    var an = p != null && p.Animator != null ? p.Animator : c.GetComponentInChildren<Animator>();
    if (an != null) humano = an.isHuman && an.avatar != null && an.avatar.isValid;
    return an;
  }

  static Ser Novo(Component c, string tipo) {
    bool h; var an = AnimVisivel(c, out h); if (an == null) return null;
    var s = new Ser { nome = c.name, tipo = tipo, humano = h, raiz = c.transform, an = an };
    if (h) s.ossos = PERNAS.Select(b => an.GetBoneTransform(b)).Where(x => x != null).ToArray();
    else {
      var smr = an.GetComponentInChildren<SkinnedMeshRenderer>();
      // bicho: os 12 ossos mais baixos (patas) na 1ª amostra
      // 25/11 (P04): as 12 pontas mais baixas ("nubs") não giram localmente -> giro 0 com a pata andando; entram o pai e o avô de cada uma
      var pontas = smr != null ? smr.bones.Where(x => x != null).OrderBy(x => x.position.y).Take(12).ToList() : new List<Transform>();
      s.ossos = pontas.Concat(pontas.Select(x => x.parent)).Concat(pontas.Select(x => x.parent != null ? x.parent.parent : null)).Where(x => x != null && x != an.transform).Distinct().ToArray();
    }
    s.rotAnt = s.ossos.Select(x => x.localRotation).ToArray();
    return s;
  }

  static IEnumerable<(Component c, string tipo)> Todos() {
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
      if (p == null || !p.isActiveAndEnabled && !p.gameObject.activeInHierarchy) continue;
      if (p.GetComponentInParent<PipaVerse.Jogador>() != null || p.transform.root.name == "Jogador") continue;
      if (p.GetComponent<PipaVerse.Demo.Cachorro>() != null) continue;
      string t = p.name.StartsWith("Empinador_") ? "empinador" : p.GetComponent<PipaVerse.Morador>() != null ? "morador" : "personagem";
      yield return (p, t);
    }
    foreach (var c in Object.FindObjectsByType<PipaVerse.CaoDeRua>(FindObjectsSortMode.None)) yield return (c, "cao_rua");
    foreach (var c in Object.FindObjectsByType<PipaVerse.CaoDoDono>(FindObjectsSortMode.None)) yield return (c, "cao_do_dono");
    foreach (var c in Object.FindObjectsByType<PipaVerse.Demo.Cachorro>(FindObjectsSortMode.None)) yield return (c, "cachorro");
    foreach (var c in Object.FindObjectsByType<PipaVerse.Gato>(FindObjectsSortMode.None)) yield return (c, "gato");
    foreach (var c in Object.FindObjectsByType<PipaVerse.Galinha>(FindObjectsSortMode.None)) yield return (c, "galinha");
    foreach (var c in Object.FindObjectsByType<PipaVerse.BichoMata>(FindObjectsSortMode.None)) yield return (c, "bicho_mata");
  }

  static bool TPose(Animator an) {
    Vector3 D(HumanBodyBones a, HumanBodyBones b) { var x = an.GetBoneTransform(a); var y = an.GetBoneTransform(b); return x && y ? (y.position - x.position).normalized : Vector3.zero; }
    var dir = an.transform.right; var q = an.GetBoneTransform(HumanBodyBones.Hips);
    var bl = D(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm); var br = D(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm);
    var fl = D(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand); var fr = D(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
    if (bl == Vector3.zero || br == Vector3.zero) return false;
    bool horiz = Mathf.Abs(bl.y) < 0.35f && Mathf.Abs(br.y) < 0.35f;
    bool aberto = Vector3.Dot(bl, br) < -0.7f;                                // um braço para cada lado
    bool esticado = Vector3.Dot(bl, fl) > 0.94f && Vector3.Dot(br, fr) > 0.94f;
    return horiz && aberto && esticado;
  }

  static void L(string s) { log.AppendLine(s); }

  static void Tick() {
    if (SessionState.GetString("p04_vivo", "") != meuId) { EditorApplication.update -= Tick; return; }
    if (!EditorApplication.isPlaying) { L("SAIU DO PLAY"); Fim(); return; }
    double agora = EditorApplication.timeSinceStartup; double t = agora - t0;
    if (agora - tAnt < 0.25) return;
    float dt = (float)(agora - tAnt); tAnt = agora;
    var cam = Camera.main; if (cam == null) return; var olho = cam.transform.position;
    float escalaT = Time.timeScale <= 0f ? 1f : 1f;
    foreach (var (c, tipo) in Todos()) {
      if (c == null || !c.gameObject.activeInHierarchy) continue;
      int id = c.GetInstanceID();
      if (!seres.TryGetValue(id, out var s)) { s = Novo(c, tipo); if (s == null) continue; seres[id] = s; }
      // corpo remontado/trocado: relê o animator e os ossos
      bool h; var anAgora = AnimVisivel(c, out h);
      if (anAgora != s.an && anAgora != null) { var n = Novo(c, tipo); if (n == null) continue; n.amostras = s.amostras; n.andando = s.andando; n.deslizando = s.deslizando; n.tpose = s.tpose; n.clipes = s.clipes; n.distMin = s.distMin; n.vMax = s.vMax; n.estatua = s.estatua; n.extra = s.extra + "[remontou]"; seres[id] = s = n; }
      var pos = s.raiz.position; float d = Vector3.Distance(pos, olho);
      if (d > raio) { s.temAnt = false; continue; }
      if (s.an == null || s.ossos.Length == 0) continue;
      // giro das pernas/patas desde a amostra anterior (°/s)
      // 25/11 (P04): giro numa JANELA de 4 amostras (o LodPersonagens avalia longe a cada 2–4 quadros; quadro sem avaliação não é "perna parada")
      s.nJan++; s.dtJan += dt;
      if (s.nJan >= 4) {
        float g = 0f; for (int i = 0; i < s.ossos.Length; i++) { if (s.ossos[i] == null) continue; g = Mathf.Max(g, Quaternion.Angle(s.rotAnt[i], s.ossos[i].localRotation)); s.rotAnt[i] = s.ossos[i].localRotation; }
        s.giroJan = g / Mathf.Max(1e-4f, s.dtJan); s.nJan = 0; s.dtJan = 0f;
      }
      float giro = s.giroJan;
      if (!s.temAnt) { s.temAnt = true; s.posAnt = pos; continue; }
      var dv = pos - s.posAnt; dv.y = 0; float v = dv.magnitude / (dt * Mathf.Max(0.01f, Time.timeScale)); s.posAnt = pos;
      s.amostras++; s.distMin = Mathf.Min(s.distMin, d); s.vMax = Mathf.Max(s.vMax, v); s.ultimaPos = pos;
      string clipe = "-";
      var p = c.GetComponent<PipaVerse.Personagem>(); if (p != null) clipe = p.Animacao ?? "(nenhum)";
      else if (s.an != null && s.an.isActiveAndEnabled && s.an.runtimeAnimatorController != null) { var ci = s.an.GetCurrentAnimatorClipInfo(0); clipe = ci.Length > 0 ? ci[0].clip.name : "(nenhum)"; }
      if (s.an != null && !s.an.enabled) clipe += "[anim off]";
      if (!s.humano && s.an != null && v > 0.2f) s.extra = $"anim.speed={s.an.speed:0.00}";
      s.clipes[clipe] = s.clipes.TryGetValue(clipe, out var k) ? k + 1 : 1;
      // só conta o que o jogador VÊ: corpo com malha ligada e dentro da câmera (o motor invisível de quem foi desmontado longe e o
      // bicho fora da tela com CullUpdateTransforms não aparecem)
      bool visto = false; foreach (var r in s.an.GetComponentsInChildren<Renderer>()) if (r.enabled && r.isVisible) { visto = true; break; }
      if (!visto) { s.invisivel++; continue; }
      if (v > 0.2f && v < 12f) { s.andando++; s.giroAndandoSoma += giro; if (giro < 8f) s.deslizando++; }
      if (s.humano && TPose(s.an)) s.tpose++;
      if (s.humano) Biomecanica(s);
      if (s.humano && s.membroCorpo < 0 && d < 40f) s.membroCorpo = MembroNoCorpo(s.an, out s.membroFundo);
      if (!s.humano && float.IsNaN(s.pata) && d < 40f) s.pata = PataChao(s.an, out s.pataMalha);
      if (s.humano) { var hq = s.an.GetBoneTransform(HumanBodyBones.Hips); if (hq != null) { var dd = hq.position - pos; dd.y = 0; if (dd.magnitude > 0.6f) s.estatua++; } }
      // sentado: mede a malha contra o assento uma vez, sentado há > 2 s, perto
      bool sent = clipe.StartsWith("sentad");
      if (s.humano && sent) { if (s.sentadoDesde < 0) s.sentadoDesde = t; if (!s.medidoSentado && t - s.sentadoDesde > 2 && d < 70f) { MedirSentado(c, s); s.medidoSentado = true; } }
      else s.sentadoDesde = -1;
      // em pé e parado, perto: sola × chão real na MALHA (revisão T29: Malandro com a sola 15 mm dentro do chão em pé)
      if (s.humano && !sent && v < 0.05f && d < 40f && float.IsNaN(s.solaEmPe)) s.solaEmPe = PataChao(s.an, out s.solaMalha);
    }
    if (agora - gravado > 3) Gravar(false);
    if (t > dur) Fim();
  }

  // ---------------------------------------------------------------- sentado × assento
  static bool DeGente(Collider c) {
    if (c == null || c.isTrigger) return true;
    int l = c.gameObject.layer; if (l == 13 || l == PipaVerse.Tri.CamadaMoradores || l == PipaVerse.Tri.CamadaJogador) return true;
    var an = c.GetComponentInParent<Animator>();
    return c.GetComponentInParent<PipaVerse.Morador>() != null || c.GetComponentInParent<PipaVerse.Jogador>() != null || (an != null && an.isHuman);
  }
  static readonly Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
  static bool Dentro(Collider c, Vector3 p, out float fundo) {
    fundo = 0f; bool convexo = !(c is MeshCollider mc) || mc.convex;
    if (convexo) {
      if ((c.ClosestPoint(p) - p).sqrMagnitude > 1e-10f) return false;
      float best = float.MaxValue; foreach (var d in dirs) { var de = p + d * 3f; if (c.Raycast(new Ray(de, -d), out var h, 3f)) best = Mathf.Min(best, 3f - h.distance); }
      fundo = best == float.MaxValue ? 0f : best; return true;
    }
    int costas = 0; float min = float.MaxValue;
    foreach (var d in dirs) if (c.Raycast(new Ray(p, d), out var h, 2f) && Vector3.Dot(h.normal, d) > 0f) { costas++; min = Mathf.Min(min, h.distance); }
    if (costas >= 5) { fundo = min; return true; }
    return false;
  }
  static Mesh bake;
  static void MedirAssentoAberto(Component c, Ser s) {
    var mfs = new System.Collections.Generic.List<MeshFilter>();
    var mor = c.GetComponent<PipaVerse.Morador>();
    if (mor != null) foreach (var o in mor.props) if (o != null && o.prop == "banquinho" && o.pivot != null) mfs.AddRange(o.pivot.GetComponentsInChildren<MeshFilter>());
    if (mfs.Count == 0) {
      var hq = s.an.GetBoneTransform(HumanBodyBones.Hips);
      foreach (var k in Physics.OverlapBox(hq.position + Vector3.down * 0.2f, new Vector3(0.9f, 0.6f, 0.9f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) {
        if (DeGente(k)) continue; var bb = k.bounds; if (bb.size.x > 7f || bb.size.z > 7f || bb.size.y > 2.5f || bb.max.y < s.raiz.position.y + 0.12f) continue;
        var mf = k.GetComponent<MeshFilter>();
        if (mf == null && k.name.EndsWith("_colisor")) { var vis = GameObject.Find(k.name.Substring(0, k.name.Length - 8)); if (vis != null) mf = vis.GetComponent<MeshFilter>(); }
        if (mf != null && !mfs.Contains(mf)) mfs.Add(mf);
      }
    }
    assentoNoCorpo = -1; s.abertoDentro = AssentoAberto(s.an, mfs, c.transform.forward, out s.abertoFundo, out s.abertoBumbum); s.assento += $" | assento dentro do corpo: {assentoNoCorpo} vért";
    s.assento += $" | MALHA VISUAL [{string.Join(",", mfs.Select(m => m.name).Distinct())}]";
  }

  static void MedirSentado(Component c, Ser s) {
    MedirAssentoAberto(c, s);
    var an = s.an; var hq = an.GetBoneTransform(HumanBodyBones.Hips); if (hq == null) return;
    var temp = new List<GameObject>(); var cols = new List<Collider>();
    // cadeira (prop "banquinho" do Morador): colisor temporário da malha da cadeira (não existe colisor nela)
    var mor = c.GetComponent<PipaVerse.Morador>();
    if (mor != null) foreach (var o in mor.props) if (o != null && o.prop == "banquinho" && o.pivot != null)
      foreach (var mf in o.pivot.GetComponentsInChildren<MeshFilter>()) {
        if (mf.sharedMesh == null) continue;
        var g = new GameObject("p04_tmp_cadeira"); g.hideFlags = HideFlags.HideAndDontSave; g.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation); g.transform.localScale = mf.transform.lossyScale;
        var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(g); cols.Add(mc); s.assento = "cadeira:" + mf.name;
      }
    Physics.SyncTransforms();
    if (cols.Count == 0) {
      foreach (var k in Physics.OverlapBox(hq.position + Vector3.down * 0.2f, new Vector3(0.7f, 0.5f, 0.7f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) {
        if (DeGente(k)) continue; var b = k.bounds; if (b.size.x > 7f || b.size.z > 7f || b.size.y > 2.5f) continue;
        if (b.max.y < s.raiz.position.y + 0.12f) continue; cols.Add(k);
      }
      s.assento = string.Join(",", cols.Select(k => k.name).Distinct());
    }
    if (bake == null) bake = new Mesh();
    bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; float menor = float.PositiveInfinity;
    try {
      var caixa = new Bounds(hq.position, Vector3.one * 1.6f);
      foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
        if (!r.enabled || r.sharedMesh == null) continue;
        r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;
        for (int i = 0; i < vs.Length; i += 2) {
          var w = mt.MultiplyPoint3x4(vs[i]); if (w.y < menor) menor = w.y; if (!caixa.Contains(w)) continue;
          // ATRAVESSA O ASSENTO (vale também para malha aberta, como a cadeira de plástico): raio de 0,3 m acima do vértice para
          // baixo; se a 1ª superfície do assento está ACIMA do vértice e a menos de 6 cm (a tábua/plástico + a pele), o vértice está
          // cruzando o assento. Perna embaixo do assento (mais de 6 cm abaixo) não conta.
          foreach (var k in cols)
          {
            if (k.Raycast(new Ray(w + Vector3.up * 0.30f, Vector3.down), out var hs, 0.30f) && hs.point.y > w.y + 0.001f && hs.point.y < w.y + 0.06f)
            { s.dentroVert++; s.dentroFundo = Mathf.Max(s.dentroFundo, hs.point.y - w.y); break; }
          }
        }
      }
    } finally { Physics.queriesHitBackfaces = hb; foreach (var g in temp) Object.DestroyImmediate(g); }
    var pes = c.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
    if (pes != null) { var tp = pes.GetType(); string P(string n) { var pr = tp.GetProperty(n); return pr != null ? string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.###}", pr.GetValue(pes)) : "-"; }
      s.assento += $" | elevacao={pes.elevacao:0.000} suspenso={pes.suspenso} plantar={(tp.GetField("plantarSentado") != null ? tp.GetField("plantarSentado").GetValue(pes) : "-")} folgaPe={P("CadeiraFolgaPe")} joelho={P("CadeiraJoelho")} tornozelo={P("CadeiraTornozelo")} pendurado={P("CadeiraPendurado")}";
      var asn = c.GetComponent("AssentoNpc");
      if (asn != null) { var ta = asn.GetType(); string A(string n) { var pr = ta.GetProperty(n); return pr != null ? string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}", pr.GetValue(asn)) : "-"; }
        s.assento += $" | BANCO medido={A("Medido")} dentroMedida={A("Dentro")}/{A("Pontos")} subida={A("Subida")} frente={A("Frente")} semSolucao={A("SemSolucao")} banco=[{A("BancoMedido")}]"; }
      if (mor != null) foreach (var o in mor.props) if (o != null && o.prop == "banquinho") s.assento += $" medida={o.medidaNoVisual} elevMedida={o.elevacao:0.000} dentroMedida={o.malhaDentro}"; }
    if (!float.IsInfinity(menor) && Physics.Raycast(s.raiz.position + Vector3.up * 0.3f, Vector3.down, out var hc, 2f, ~((1 << PipaVerse.Tri.CamadaMoradores) | (1 << PipaVerse.Tri.CamadaJogador) | (1 << 13)), QueryTriggerInteraction.Ignore)) s.solaSentado = menor - hc.point.y;
  }

  static float SolaEmPe(Ser s) {
    if (bake == null) bake = new Mesh(); float menor = float.PositiveInfinity; Vector3 onde = Vector3.zero;
    foreach (var r in s.an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!r.enabled || r.sharedMesh == null) continue;
      r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;
      for (int i = 0; i < vs.Length; i++) { var w = mt.MultiplyPoint3x4(vs[i]); if (w.y < menor) { menor = w.y; onde = w; } }
    }
    if (float.IsInfinity(menor)) return float.NaN;
    var hs = Physics.RaycastAll(onde + Vector3.up * 0.6f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
    foreach (var h in hs) { if (DeGente(h.collider)) continue; return menor - h.point.y; }
    return float.NaN;
  }

  // ===================================================================== P04 (23/11, revisão do Controle de Qualidade)
  // Biomecânica no Unity sobre a pose REAL de cada quadro (LEI do CLAUDE.md): joelho 0…140°, cotovelo 0…145°, punho ≤ 80° (desvio
  // antebraço × mão), tornozelo −35…+20° em relação ao neutro EM PÉ do próprio avatar (lido do esqueleto de repouso do Avatar
  // humanoide, humanDescription.skeleton — não depende da pele ter o osso do dedo).
  static int assentoNoCorpo = -1;
  public class Bio { public float joelhoMax, cotoveloMax, punhoMax, tornozeloMin = 999, tornozeloMax = -999; public int quadros, foraLei; public string pior = ""; public float[] neutro; }
  static readonly System.Collections.Generic.Dictionary<int, Bio> bios = new System.Collections.Generic.Dictionary<int, Bio>();

  static float[] NeutroTornozelos(Animator an) {
    var r = new[] { float.NaN, float.NaN };
    if (an.avatar == null || !an.avatar.isHuman) return r;
    var hd = an.avatar.humanDescription; var sk = new System.Collections.Generic.Dictionary<string, SkeletonBone>();
    foreach (var b in hd.skeleton) sk[b.name] = b;
    string Nome(string h) { foreach (var hb in hd.human) if (hb.humanName == h) return hb.boneName; return null; }
    Vector3 Repouso(Transform t) {   // posição de repouso no espaço do Animator: TRS locais do esqueleto de repouso, da raiz até o osso
      var cadeia = new System.Collections.Generic.List<Transform>(); for (var x = t; x != null && x != an.transform; x = x.parent) cadeia.Add(x);
      var m = Matrix4x4.identity;
      for (int i = cadeia.Count - 1; i >= 0; i--) { var x = cadeia[i]; m = sk.TryGetValue(x.name, out var b) ? m * Matrix4x4.TRS(b.position, b.rotation, b.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }
      return m.GetColumn(3);
    }
    for (int k = 0; k < 2; k++) {
      var j = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
      var p = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
      var d = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
      if (j == null || p == null || d == null) continue;
      Vector3 J = Repouso(j), P = Repouso(p), D = Repouso(d);
      r[k] = Vector3.Angle(P - J, D - P);
    }
    return r;
  }

  static void Biomecanica(Ser s) {
    var an = s.an; if (an == null || !an.isHuman) return;
    int id = an.GetInstanceID();
    if (!bios.TryGetValue(id, out var b)) { b = new Bio { neutro = NeutroTornozelos(an) }; bios[id] = b; }
    float Ang(HumanBodyBones a1, HumanBodyBones a2, HumanBodyBones a3) {
      var x = an.GetBoneTransform(a1); var y = an.GetBoneTransform(a2); var z = an.GetBoneTransform(a3);
      return x && y && z ? Vector3.Angle(y.position - x.position, z.position - y.position) : 0f;
    }
    b.quadros++;
    string fora = "";
    for (int k = 0; k < 2; k++) {
      bool e = k == 0;
      float joelho = Ang(e ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg, e ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg, e ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
      float cotovelo = Ang(e ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm, e ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, e ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
      float punho = Ang(e ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, e ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand, e ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
      b.joelhoMax = Mathf.Max(b.joelhoMax, joelho); b.cotoveloMax = Mathf.Max(b.cotoveloMax, cotovelo); b.punhoMax = Mathf.Max(b.punhoMax, punho);
      if (joelho > 140f) fora += $" joelho{(e ? "E" : "D")} {joelho:0}°";
      if (cotovelo > 145f) fora += $" cotovelo{(e ? "E" : "D")} {cotovelo:0}°";
      if (punho > 80f) fora += $" punho{(e ? "E" : "D")} {punho:0}°";
      if (!float.IsNaN(b.neutro[k])) {
        var j = an.GetBoneTransform(e ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg); var p = an.GetBoneTransform(e ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var d = an.GetBoneTransform(e ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
        float rel = Vector3.Angle(p.position - j.position, d.position - p.position) - b.neutro[k];   // + = ponta para cima
        b.tornozeloMin = Mathf.Min(b.tornozeloMin, rel); b.tornozeloMax = Mathf.Max(b.tornozeloMax, rel);
        if (rel > 20f || rel < -35f) fora += $" tornozelo{(e ? "E" : "D")} {rel:0}°";
      }
    }
    if (fora.Length > 0) { b.foraLei++; if (b.pior.Length == 0) b.pior = fora.Trim(); }
  }

  // Membro × corpo (LEI 4): vértices de braço/mão e de perna dentro do TRONCO (cápsula quadril→pescoço com o raio de 70 % dos
  // vértices do próprio tronco, encolhida 1 cm) — mão no colo/coxa não conta; braço/mão dentro da barriga/peito conta.
  static int MembroNoCorpo(Animator an, out float fundo) {
    fundo = 0f; if (an == null || !an.isHuman) return -1;
    var q = an.GetBoneTransform(HumanBodyBones.Hips); var n = an.GetBoneTransform(HumanBodyBones.Neck); if (q == null || n == null) return -1;
    var tronco = new System.Collections.Generic.HashSet<Transform>(); foreach (var hb in new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest }) { var t = an.GetBoneTransform(hb); if (t) tronco.Add(t); }
    var membrosRaiz = new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm }.Select(h => an.GetBoneTransform(h)).Where(t => t != null).ToArray();
    var nomesTronco = new System.Collections.Generic.HashSet<string>(tronco.Select(x => x.name));
    var nomesBraco = new System.Collections.Generic.HashSet<string>(membrosRaiz.SelectMany(z => z.GetComponentsInChildren<Transform>(true)).Select(x => x.name));
    Vector3 A = q.position, B = n.position; var ab = B - A; float L2 = ab.sqrMagnitude;
    float Dist(Vector3 p, out float u) { u = Mathf.Clamp01(Vector3.Dot(p - A, ab) / L2); return (p - (A + ab * u)).magnitude; }
    var dsTronco = new System.Collections.Generic.List<float>(); var membros = new System.Collections.Generic.List<Vector3>();
    if (bake == null) bake = new Mesh();
    foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!r.enabled || r.sharedMesh == null) continue;
      var bones = r.bones; var bw = r.sharedMesh.boneWeights; if (bw.Length == 0) continue;
      r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;
      var ehBraco = new bool[bones.Length]; var ehTronco = new bool[bones.Length];
      for (int i = 0; i < bones.Length; i++) { var t = bones[i]; if (t == null) continue; var nb = t.name.EndsWith("Bind") ? t.name.Substring(0, t.name.Length - 4) : t.name; ehTronco[i] = tronco.Contains(t) || nomesTronco.Contains(nb); ehBraco[i] = membrosRaiz.Any(z => t == z || t.IsChildOf(z)) || nomesBraco.Contains(nb) || nb.StartsWith("LeftArm") || nb.StartsWith("RightArm") || nb.StartsWith("LeftForeArm") || nb.StartsWith("RightForeArm") || nb.StartsWith("LeftHand") || nb.StartsWith("RightHand"); }   // 25/11 V4: peles Genies = "<osso>Bind"   // 25/11 (P04): rig Genies espelhado (EspelhoHumanoide) = outros Transforms com os mesmos nomes
      for (int i = 0; i < vs.Length && i < bw.Length; i += 2) {
        var w = bw[i]; if (w.weight0 < 0.7f || w.boneIndex0 >= bones.Length) continue;
        var p = mt.MultiplyPoint3x4(vs[i]);
        if (ehTronco[w.boneIndex0]) dsTronco.Add(Dist(p, out _)); else if (ehBraco[w.boneIndex0]) membros.Add(p);
      }
    }
    if (dsTronco.Count < 20) return -1;
    dsTronco.Sort(); float raio = dsTronco[(int)(dsTronco.Count * 0.7f)] - 0.01f;
    int dentro = 0;
    foreach (var p in membros) { float d = Dist(p, out float u); if (u > 0.05f && u < 0.95f && d < raio) { dentro++; fundo = Mathf.Max(fundo, raio - d); } }
    return dentro;
  }

  // Assento em malha ABERTA ou fechada (cadeira de plástico tem 161 arestas abertas): o vértice da coxa/bumbum/costas está "atrás"
  // de uma face do assento se um raio a partir dele, para cima ou para a frente do assento, encontra a face pelo lado de trás (normal
  // no mesmo sentido do raio) a menos de 6 cm. Malha VISUAL (MeshFilter legível) num colisor temporário, raios com faces de trás.
  static int AssentoAberto(Animator an, System.Collections.Generic.List<MeshFilter> malhas, Vector3 frente, out float fundo, out float bumbumFolga) {
    fundo = 0f; bumbumFolga = float.NaN; if (malhas.Count == 0) return -1;
    var temp = new System.Collections.Generic.List<GameObject>(); var cols = new System.Collections.Generic.List<Collider>();
    foreach (var mf in malhas) { if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
      var g = new GameObject("p04_tmp_assento"); g.hideFlags = HideFlags.HideAndDontSave; g.layer = 31; g.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation); g.transform.localScale = mf.transform.lossyScale;
      var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(g); cols.Add(mc); }
    Physics.SyncTransforms(); bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; int dentro = 0;
    try {
      var q = an.GetBoneTransform(HumanBodyBones.Hips); var jE = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var jD = an.GetBoneTransform(HumanBodyBones.RightLowerLeg);
      float yMin = Mathf.Min(jE.position.y, jD.position.y) - 0.09f, yMax = q.position.y + 0.6f; float menorBumbum = float.PositiveInfinity;
      if (bake == null) bake = new Mesh();
      var dirs = new[] { Vector3.up, frente.normalized };
      foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
        if (!r.enabled || r.sharedMesh == null) continue;
        r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;
        for (int i = 0; i < vs.Length; i += 2) {
          var w = mt.MultiplyPoint3x4(vs[i]); if (w.y < yMin || w.y > yMax) continue;
          foreach (var c in cols) {
            bool atras = false;
            foreach (var d in dirs) if (c.Raycast(new Ray(w, d), out var h, 0.06f) && Vector3.Dot(h.normal, d) > 0f) { atras = true; fundo = Mathf.Max(fundo, h.distance); break; }
            if (atras) { dentro++; break; }
            // folga do bumbum: raio para baixo do vértice até a face de CIMA do assento
            if (w.y < q.position.y + 0.05f && c.Raycast(new Ray(w, Vector3.down), out var hd, 0.3f) && hd.normal.y > 0.5f) menorBumbum = Mathf.Min(menorBumbum, hd.distance);
          }
        }
      }
      if (!float.IsInfinity(menorBumbum)) bumbumFolga = menorBumbum;
      // ASSENTO DENTRO DO CORPO (malha REAL do corpo, BakeMesh): vértice da cadeira/banco que, por raio para cima E para baixo (ou para a
      // frente E para trás), encontra a pele do corpo pelo LADO DE DENTRO nas duas direções, a menos de 25 cm = está dentro do corpo.
      var corpoTmp = new System.Collections.Generic.List<GameObject>(); var corpoCols = new System.Collections.Generic.List<Collider>();
      foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
        if (!r.enabled || r.sharedMesh == null) continue; var m = new Mesh(); r.BakeMesh(m, true);
        var g = new GameObject("p04_tmp_corpo"); g.hideFlags = HideFlags.HideAndDontSave; g.layer = 31; g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
        var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = m; corpoTmp.Add(g); corpoCols.Add(mc); }
      Physics.SyncTransforms(); int noCorpo = 0; var caixa = new Bounds(q.position, Vector3.one * 1.6f);
      bool PorDentro(Vector3 p, Vector3 d) { foreach (var c in corpoCols) if (c.Raycast(new Ray(p, d), out var h, 0.25f) && Vector3.Dot(h.normal, d) > 0f) return true; return false; }
      foreach (var mf in malhas) { if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue; var M = mf.transform.localToWorldMatrix;
        foreach (var v in mf.sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v); if (!caixa.Contains(w)) continue;
          if ((PorDentro(w, Vector3.up) && PorDentro(w, Vector3.down)) || (PorDentro(w, frente) && PorDentro(w, -frente))) noCorpo++; } }
      foreach (var g in corpoTmp) { Object.DestroyImmediate(g.GetComponent<MeshCollider>().sharedMesh); Object.DestroyImmediate(g); }
      assentoNoCorpo = noCorpo;
    } finally { Physics.queriesHitBackfaces = hb; foreach (var g in temp) Object.DestroyImmediate(g); }
    return dentro;
  }

  // Pata/pé × chão pela MALHA (bicho e gente): vértice mais baixo − chão real logo embaixo (sem gente, sem o próprio corpo).
  static float PataChao(Animator an, out string malha) {
    malha = ""; if (an == null) return float.NaN; if (bake == null) bake = new Mesh(); float menor = float.PositiveInfinity; Vector3 onde = Vector3.zero;
    foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!r.enabled || r.sharedMesh == null) continue;
      r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;
      for (int i = 0; i < vs.Length; i++) { var w = mt.MultiplyPoint3x4(vs[i]); if (w.y < menor) { menor = w.y; onde = w; malha = r.name; } }
    }
    if (float.IsInfinity(menor)) return float.NaN;
    foreach (var h in Physics.RaycastAll(onde + Vector3.up * 0.6f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (DeGente(h.collider) || h.collider.transform.IsChildOf(an.transform.root)) continue; return menor - h.point.y; }
    return float.NaN;
  }

  // ---------------------------------------------------------------- tipos de assento
  static string Assentos() {
    var sb = new System.Text.StringBuilder();
    var lc = PipaVerse.LugaresCidade.Instancia;
    if (lc != null) {
      var bancos = lc.lugares.Where(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco).ToList();
      sb.AppendLine($"LugaresCidade.Banco (AgendaNpc): {bancos.Count} lugares em {bancos.Select(l => l.nome).Distinct().Count()} bancos");
      foreach (var g in bancos.GroupBy(l => System.Text.RegularExpressions.Regex.Replace(l.nome ?? "?", "[_ ]?\\d+.*$", "")).OrderByDescending(g => g.Count()))
        sb.AppendLine($"  {g.Key}: {g.Count()} lugares; assento (pos.y - chegada.y) médio {g.Average(l => l.pos.y - l.chegada.y):0.000} m");
    }
    var pts = Object.FindObjectsByType<PipaVerse.GTA4.PontoCenarioPop>(FindObjectsSortMode.None);
    foreach (var g in pts.GroupBy(x => x.GetType().GetField("tipo", BF)?.GetValue(x)?.ToString() ?? x.name)) sb.AppendLine($"PontoCenarioPop {g.Key}: {g.Count()}");
    int cad = 0; foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) foreach (var o in m.props) if (o != null && o.prop == "banquinho") { cad++; if (cad <= 40) sb.AppendLine($"  cadeira {m.name} @ {m.transform.position:F1} espera={(m.info != null ? m.info.espera : "-")} topoAssento={o.GetType().GetField("topoAssento", BF)?.GetValue(o)} elevacao={o.GetType().GetField("elevacao", BF)?.GetValue(o)} medida={o.GetType().GetField("medidaNoVisual", BF)?.GetValue(o)}"); }
    sb.AppendLine($"Morador com cadeira (prop banquinho): {cad}");
    var emp = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name.StartsWith("Empinador_")).ToList();
    sb.AppendLine($"Empinadores: {emp.Count}; exemplos " + string.Join(" ", emp.Take(8).Select(p => p.name + "@" + p.transform.position.ToString("F0"))));
    var toalhas = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.name == "Toalha_piquenique").Select(r => r.transform.position.ToString("F0"));
    sb.AppendLine("Toalhas de piquenique: " + string.Join(" ", toalhas));
    System.IO.Directory.CreateDirectory(pasta); System.IO.File.WriteAllText(pasta + "assentos.txt", sb.ToString());
    return sb.ToString();
  }

  static void Fim() { EditorApplication.update -= Tick; SessionState.SetString("p04_vivo", ""); Gravar(true); }
  static void Gravar(bool fim) {
    gravado = EditorApplication.timeSinceStartup;
    var sb = new System.Text.StringBuilder();
    var vistos = seres.Values.Where(s => s.amostras >= 4).ToList();
    var desl = vistos.Where(s => s.andando >= 4 && s.deslizando >= 0.5f * s.andando).ToList();
    var tp = vistos.Where(s => s.tpose >= 0.5f * s.amostras).ToList();
    var est = vistos.Where(s => s.estatua >= 0.5f * s.amostras).ToList();
    var sentM = vistos.Where(s => s.medidoSentado).ToList(); var sentD = sentM.Where(s => s.dentroVert > 0).ToList();
    sb.AppendLine($"== P04 censo {tag} t={EditorApplication.timeSinceStartup - t0:0} s {(fim ? "FIM" : "parcial")} | raio {raio} m");
    sb.AppendLine($"RESUMO: vistos {vistos.Count} (humanos {vistos.Count(s => s.humano)}, bichos {vistos.Count(s => !s.humano)}) | andando {vistos.Count(s => s.andando >= 4)} | DESLIZA {desl.Count} | POSE BASE {tp.Count} | ESTÁTUA {est.Count} | sentados medidos {sentM.Count}, DENTRO do assento {sentD.Count}");
    foreach (var g in vistos.GroupBy(s => s.tipo)) sb.AppendLine($"  {g.Key}: {g.Count()} vistos, andando {g.Count(s => s.andando >= 4)}, desliza {g.Count(s => desl.Contains(s))}, pose base {g.Count(s => tp.Contains(s))}");
    string C(Ser s) => string.Join(",", s.clipes.OrderByDescending(x => x.Value).Take(3).Select(x => x.Key + ":" + x.Value));
    foreach (var s in desl) sb.AppendLine($"  DESLIZA {s.tipo} {s.nome} @{s.ultimaPos:F1} d={s.distMin:0} m andando {s.andando}/{s.amostras} parado-pernas {s.deslizando} giro médio {s.giroAndandoSoma / Mathf.Max(1, s.andando):0} °/s vmax {s.vMax:0.0} clipes {C(s)} {s.extra}");
    foreach (var s in tp) sb.AppendLine($"  POSE BASE {s.tipo} {s.nome} @{s.ultimaPos:F1} d={s.distMin:0} m {s.tpose}/{s.amostras} clipes {C(s)} {s.extra}");
    foreach (var s in est) sb.AppendLine($"  ESTÁTUA {s.tipo} {s.nome} @{s.ultimaPos:F1} {s.estatua}/{s.amostras} clipes {C(s)}");
    foreach (var s in sentM) sb.AppendLine($"  SENTADO {s.tipo} {s.nome} @{s.ultimaPos:F1} assento [{s.assento}] | MALHA ABERTA/FECHADA: vértices atrás da face {s.abertoDentro} (fundo {s.abertoFundo * 1000:0} mm), bumbum→assento {s.abertoBumbum * 1000:0} mm | antigo: {s.dentroVert} vért, sola-chão {s.solaSentado * 1000:0} mm");
    sb.AppendLine($"SENTADOS (malha visual, faces de trás): medidos {sentM.Count}, com vértice dentro {sentM.Count(x => x.abertoDentro > 0)}");
    var hum = vistos.Where(x => x.humano && bios.ContainsKey(x.an.GetInstanceID())).ToList();
    sb.AppendLine($"BIOMECÂNICA (pose real, todos os quadros vistos): humanos {hum.Count}, com junta fora da LEI {hum.Count(x => bios[x.an.GetInstanceID()].foraLei > 0)} | joelho máx {(hum.Count > 0 ? hum.Max(x => bios[x.an.GetInstanceID()].joelhoMax) : 0):0}° (≤140) cotovelo máx {(hum.Count > 0 ? hum.Max(x => bios[x.an.GetInstanceID()].cotoveloMax) : 0):0}° (≤145) punho máx {(hum.Count > 0 ? hum.Max(x => bios[x.an.GetInstanceID()].punhoMax) : 0):0}° (≤80) tornozelo {(hum.Count > 0 ? hum.Min(x => bios[x.an.GetInstanceID()].tornozeloMin) : 0):0}…{(hum.Count > 0 ? hum.Max(x => bios[x.an.GetInstanceID()].tornozeloMax) : 0):0}° (−35…+20; NaN sem neutro: {hum.Count(x => float.IsNaN(bios[x.an.GetInstanceID()].neutro[0]))})");
    foreach (var x in hum.Where(x => bios[x.an.GetInstanceID()].foraLei > 0).Take(20)) { var bb = bios[x.an.GetInstanceID()]; sb.AppendLine($"  FORA DA LEI {x.tipo} {x.nome}: {bb.foraLei}/{bb.quadros} quadros, ex.: {bb.pior}"); }
    var mc = vistos.Where(x => x.membroCorpo >= 0).ToList();
    sb.AppendLine($"MEMBRO × CORPO (braço/mão dentro do tronco): medidos {mc.Count}, com vértice dentro {mc.Count(x => x.membroCorpo > 0)}");
    foreach (var x in mc.Where(x => x.membroCorpo > 0).Take(15)) sb.AppendLine($"  MEMBRO NO CORPO {x.tipo} {x.nome}: {x.membroCorpo} vért, fundo {x.membroFundo * 1000:0} mm");
    var pt = vistos.Where(x => !float.IsNaN(x.pata)).ToList();
    sb.AppendLine($"PATA × CHÃO (bichos, malha): medidos {pt.Count}, abaixo de −8 mm {pt.Count(x => x.pata < -0.008f)}, acima de +8 mm {pt.Count(x => x.pata > 0.008f)}");
    foreach (var x in pt) sb.AppendLine($"  PATA {x.tipo} {x.nome} {x.pata * 1000:0} mm ({x.pataMalha})");
    var emPe = vistos.Where(s => !float.IsNaN(s.solaEmPe)).ToList();
    sb.AppendLine($"SOLA EM PÉ (malha × chão): medidos {emPe.Count}, abaixo de −8 mm {emPe.Count(s => s.solaEmPe < -0.008f)}, acima de +8 mm {emPe.Count(s => s.solaEmPe > 0.008f)}");
    foreach (var s in emPe.Where(s => Mathf.Abs(s.solaEmPe) > 0.008f).OrderBy(s => s.solaEmPe).Take(30)) sb.AppendLine($"  SOLA {s.tipo} {s.nome} {s.solaEmPe * 1000:0} mm (malha mais baixa: {s.solaMalha})");
    sb.AppendLine("-- andando OK (giro médio das pernas °/s):");
    foreach (var s in vistos.Where(s => s.andando >= 4 && !desl.Contains(s)).OrderBy(s => s.distMin).Take(60)) sb.AppendLine($"  ok {s.tipo} {s.nome} d={s.distMin:0} andando {s.andando} desl {s.deslizando} giro {s.giroAndandoSoma / Mathf.Max(1, s.andando):0} vmax {s.vMax:0.0} {C(s)}");
    try { System.IO.File.WriteAllText(pasta + tag + ".txt", sb.ToString()); System.IO.File.WriteAllText(pasta + "ultimo.txt", sb.ToString()); } catch { }
  }
}
