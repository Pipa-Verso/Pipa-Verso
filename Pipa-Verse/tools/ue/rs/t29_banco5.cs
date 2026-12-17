// 23/11/2026 (T29 etapa 3): prova no Play (cidade por setores) do sentado no banco com quadril no assento + IK das pernas.
// @ARG@ = "<tag>" | "ler" | "fim". Leva os moradores "Morador da cidade 11" e "Morador da cidade 01" a um banco e o "Malandro da praça"
// a outro (de preferência Banco_025/Banco_026), deixa sentados 16 s, levanta e mede a 10 Hz:
//  - vértices da malha das PERNAS e do resto do corpo dentro dos colisores do banco (LEI: 0) e o fundo (mm);
//  - pé × chão de CADA pé pela malha (vértice mais baixo do pé − chão real; LEI ≤ 8 mm, nem enterrado nem no ar);
//  - joelho (° de dobra, LEI 0…140) e tornozelo (° de dorsiflexão em relação à pose de ligação em pé; LEI −35…+20), dos dois lados;
//  - o que o PesNoChaoNpc aplicou (subida, frente, folga do pé, pendurado) e a medida do banco (borda, encosto, altura).
// Fotos de perto (frente e lado de cada um) em production/qa/evidence/pedidos_2026-11-22/t29_banco_npc/<tag>_NN_*.png.
// Log em tools/pedidos_2026-11-22/t29_banco_npc/medidas/<tag>_log.txt (RESUMO no fim com PASSA/FALHA por item).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  static string tag;
  static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t29_banco_npc/medidas/";
  static string fotosDir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t29_banco_npc/";
  static readonly string[] NOMES = { "Morador da cidade 11", "Morador da cidade 01", "Malandro da praça" };
  const double SENTADO_S = 16.0;
  static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string meuId; static double t0, gravado, ultAmostra;
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static System.Type tAg = typeof(PipaVerse.AgendaNpc);
  static FieldInfo fFase = tAg.GetField("fase", BF), fAtv = tAg.GetField("atv", BF), fTFim = tAg.GetField("tFim", BF), fTFase = tAg.GetField("tFase", BF), fLugar = tAg.GetField("lugar", BF);

  class Alvo {
    public PipaVerse.Morador m; public PipaVerse.AgendaNpc ag; public PipaVerse.LugaresCidade.Lugar lugar; public PipaVerse.Avatares.PesNoChaoNpc pes;
    public List<Collider> banco = new List<Collider>(); public Bounds caixa; public string nomeBanco;
    public bool mandouLevantar, sentou, levantou; public double tSentou = -1, tLevantou = -1, tTerminou = -1;
    public float[] tornNeutro = { float.NaN, float.NaN };
    public string[] tornMotivo = { "não medido", "não medido" };
    // REV_T29: amostras em que a MALHA não foi medida (0 vértices lidos ou nenhum vértice de pé) — a prova 'volta' deu "0 vért" assim
    public Dictionary<string, int> semMalha = new Dictionary<string, int>(), amostras = new Dictionary<string, int>();
    // REV_T29: perna medida nos ossos (m, no mundo): coxa, canela, pé (tornozelo->dedo) e altura do tornozelo em pé (menor valor andando)
    public float coxa = float.NaN, canela = float.NaN, peOsso = float.NaN, tornAlt = float.PositiveInfinity;
    // máximos por fase de medida
    public Dictionary<string, int> pernas = new Dictionary<string, int>(), corpo = new Dictionary<string, int>();
    public Dictionary<string, float> fundo = new Dictionary<string, float>(), peMax = new Dictionary<string, float>(), peMin = new Dictionary<string, float>(),
      joelhoMax = new Dictionary<string, float>(), tornMax = new Dictionary<string, float>(), tornMin = new Dictionary<string, float>();
  }
  static List<Alvo> alvos = new List<Alvo>(); static int etapa, fotos; static Dictionary<string, int> fotoFeita = new Dictionary<string, int>();
  static int fotoIdx = -1; static double fotoT; static Vector3 vistaGeral; static Vector3 focoGeral;

  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    tag = ARG.Split(' ')[0];
    if (tag == "fim") { SessionState.SetString("t29b3_vivo", ""); return "fim pedido"; }  // etapa 4: mesma chave da e3 (uma prova por vez)
    if (tag == "ler") return System.IO.File.Exists(pasta + "ultimo3.txt") ? System.IO.File.ReadAllText(pasta + "ultimo3.txt") : "nada";
    meuId = System.Guid.NewGuid().ToString(); SessionState.SetString("t29b3_vivo", meuId);
    System.IO.Directory.CreateDirectory(pasta); System.IO.Directory.CreateDirectory(fotosDir);
    t0 = EditorApplication.timeSinceStartup; etapa = 0; fotos = 0; alvos.Clear(); fotoFeita.Clear(); log.Clear(); fotoIdx = -1;
    Application.runInBackground = true; Time.timeScale = 1f;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "t29_banco3 iniciado " + tag;
  }

  static string Fase(PipaVerse.AgendaNpc ag) => ag == null ? "-" : fFase.GetValue(ag) + "/" + fAtv.GetValue(ag);
  static void L(string s) { log.AppendLine(s); }
  static void Gravar() { gravado = EditorApplication.timeSinceStartup; try { System.IO.File.WriteAllText(pasta + tag + "_log.txt", log.ToString()); System.IO.File.WriteAllText(pasta + "ultimo3.txt", log.ToString()); } catch { } }
  static void Fim() { EditorApplication.update -= Tick; SessionState.SetString("t29b3_vivo", ""); Gravar(); }
  static void Foto(string n) {
    if (fotoFeita.ContainsKey(n)) return; fotoFeita[n] = 1;
    var f = fotosDir + tag + "_" + (fotos++).ToString("00") + "_" + n + ".png"; ScreenCapture.CaptureScreenshot(f); L("   FOTO " + f);
  }

  static bool DeGente(Collider c) {
    if (c == null || c.isTrigger) return true;
    int l = c.gameObject.layer; if (l == PipaVerse.Tri.CamadaMoradores) return true;
    return c.GetComponentInParent<PipaVerse.Morador>() != null || c.GetComponentInParent<PipaVerse.Jogador>() != null || c.GetComponentInParent<Animator>() != null && c.GetComponentInParent<Animator>().isHuman;
  }
  static float Chao(Vector3 p, List<Collider> ignorar) {
    var hs = Physics.RaycastAll(p + Vector3.up * 1.0f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
    foreach (var h in hs) { if (DeGente(h.collider) || ignorar.Contains(h.collider)) continue; return h.point.y; }
    return float.NaN;
  }

  // colisores do banco: tudo que não é gente/chão e encosta na caixa do assento
  static void AcharBanco(Alvo a) {
    var l = a.lugar; var c = new Vector3(l.pos.x, l.chegada.y + 0.6f, l.pos.z);
    var cs = Physics.OverlapBox(c, new Vector3(0.9f, 0.55f, 0.9f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
    a.banco.Clear(); bool primeiro = true;
    foreach (var k in cs) {
      if (DeGente(k)) continue;
      var b = k.bounds; if (b.size.x > 7f || b.size.z > 7f || b.size.y > 2.5f) continue;   // chão / prédio
      if (b.max.y < l.chegada.y + 0.12f) continue;                                          // piso, calçada, meio-fio
      a.banco.Add(k); if (primeiro) { a.caixa = b; primeiro = false; } else a.caixa.Encapsulate(b);
    }
    a.nomeBanco = string.Join(",", a.banco.Select(k => k.name + "(" + k.GetType().Name + ")").Distinct());
  }

  // classe de cada vértice (peso principal): 0 resto, 1 perna (coxa/canela), 2 pé esquerdo, 3 pé direito
  static readonly Dictionary<int, byte[]> classePorMalha = new Dictionary<int, byte[]>();
  static byte[] Classes(SkinnedMeshRenderer r, Animator an) {
    int id = r.GetInstanceID(); if (classePorMalha.TryGetValue(id, out var v)) return v;
    Transform cE = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), cD = an.GetBoneTransform(HumanBodyBones.RightUpperLeg);
    Transform pE = an.GetBoneTransform(HumanBodyBones.LeftFoot), pD = an.GetBoneTransform(HumanBodyBones.RightFoot);
    var bones = r.bones; var cl = new byte[bones.Length];
    for (int i = 0; i < bones.Length; i++) {
      var b = bones[i]; if (b == null) continue;
      if (pE != null && (b == pE || b.IsChildOf(pE))) cl[i] = 2;
      else if (pD != null && (b == pD || b.IsChildOf(pD))) cl[i] = 3;
      else if ((cE != null && (b == cE || b.IsChildOf(cE))) || (cD != null && (b == cD || b.IsChildOf(cD)))) cl[i] = 1;
    }
    var bw = r.sharedMesh.boneWeights; v = new byte[bw.Length];
    for (int i = 0; i < bw.Length; i++) { var w = bw[i]; if (w.weight0 >= 0.5f && w.boneIndex0 < cl.Length) v[i] = cl[w.boneIndex0]; }
    classePorMalha[id] = v; return v;
  }

  static readonly Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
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

  // tornozelo neutro (em pé) = ângulo canela × pé na POSE DE LIGAÇÃO do avatar (bindposes), por lado
  static void TornozeloNeutro(Alvo a, Animator an) {
    for (int k = 0; k < 2; k++) {
      var j = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
      var p = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
      var d = Dedo(an, k, p);
      if (j == null || p == null || d == null) { a.tornMotivo[k] = $"osso nulo: canela {(j != null)} pé {(p != null)} dedo {(d != null)}"; continue; }
      a.tornMotivo[k] = $"dedo={d.name} Toes do Animator={(an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes) != null)}; nenhuma pele tem canela+pé+dedo nos bones";
      foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
        if (r.sharedMesh == null) continue; var bs = r.bones; var bp = r.sharedMesh.bindposes;
        int ij = System.Array.IndexOf(bs, j), ip = System.Array.IndexOf(bs, p), id = System.Array.IndexOf(bs, d);
        if (ij < 0 || ip < 0 || id < 0 || ij >= bp.Length || ip >= bp.Length || id >= bp.Length) continue;
        Vector3 J = bp[ij].inverse.GetColumn(3), P = bp[ip].inverse.GetColumn(3), D = bp[id].inverse.GetColumn(3);
        a.tornNeutro[k] = Vector3.Angle(P - J, D - P); a.tornMotivo[k] = $"ligação ({r.name}, dedo {d.name})"; break;
      }
      if (float.IsNaN(a.tornNeutro[k]) && an.avatar != null) {
        // pose de repouso do esqueleto do avatar (humanDescription.skeleton): pé no espaço da canela, dedo no espaço do pé
        var sk = an.avatar.humanDescription.skeleton; int ip = -1, id = -1;
        for (int i = 0; sk != null && i < sk.Length; i++) { if (sk[i].name == p.name) ip = i; if (sk[i].name == d.name) id = i; }
        if (ip >= 0 && id >= 0 && p.parent == j && d.parent == p) {
          a.tornNeutro[k] = Vector3.Angle(sk[ip].position, sk[ip].rotation * sk[id].position);
          a.tornMotivo[k] += $" -> neutro pelo esqueleto do avatar (dedo {d.name})";
        }
      }
    }
  }
  /// <summary>Dedo do pé: o Toes do Animator; se o avatar não o mapeou, o filho do pé com "Toe" no nome.</summary>
  static Transform Dedo(Animator an, int k, Transform p) {
    var d = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
    if (d != null || p == null) return d;
    foreach (Transform c in p) if (c.name.IndexOf("Toe", System.StringComparison.OrdinalIgnoreCase) >= 0) return c;
    return null;
  }

  static Mesh bake;
  // mede: pernas/corpo dentro do banco, pé×chão por pé (malha), joelho e tornozelo por lado
  static void Medir(Alvo a, string fm, out string txt) {
    txt = "sem avatar";
    var an = PipaVerse.CorpoLuta.Anim(a.m); if (an == null) return;
    if (float.IsNaN(a.tornNeutro[0])) TornozeloNeutro(a, an);
    if (bake == null) bake = new Mesh();
    var cx = a.caixa; cx.Expand(0.04f);
    int pernas = 0, corpo = 0; float fundo = 0f; int lidos = 0, nPe = 0, naCaixa = 0;
    float[] menor = { float.PositiveInfinity, float.PositiveInfinity }; Vector3[] onde = new Vector3[2];
    bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
    try {
      foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
        if (!r.enabled || r.sharedMesh == null) continue;
        var cl = Classes(r, an);
        r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;
        for (int i = 0; i < vs.Length && i < cl.Length; i++) {
          var w = mt.MultiplyPoint3x4(vs[i]); int c = cl[i]; lidos++; if (c >= 2) nPe++;
          if (c >= 2 && w.y < menor[c - 2]) { menor[c - 2] = w.y; onde[c - 2] = w; }
          if (!cx.Contains(w)) continue;
          naCaixa++;
          foreach (var col in a.banco) if (Dentro(col, w, out var f)) { if (c >= 1) { pernas++; fundo = Mathf.Max(fundo, f); } else corpo++; break; }
        }
      }
    } finally { Physics.queriesHitBackfaces = hb; }
    float[] pe = { float.NaN, float.NaN };
    for (int k = 0; k < 2; k++) if (!float.IsInfinity(menor[k])) { float ch = Chao(onde[k], a.banco); if (!float.IsNaN(ch)) pe[k] = menor[k] - ch; }
    float[] joe = new float[2], tor = { float.NaN, float.NaN };
    for (int k = 0; k < 2; k++) {
      var c = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
      var j = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
      var p = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
      var d = Dedo(an, k, p);
      if (c == null || j == null || p == null) continue;
      joe[k] = Vector3.Angle(j.position - c.position, p.position - j.position);
      if (k == 0) { a.coxa = (j.position - c.position).magnitude; a.canela = (p.position - j.position).magnitude; if (d != null) a.peOsso = (d.position - p.position).magnitude; }
      if (fm == "indo") { float cht = Chao(p.position, a.banco); if (!float.IsNaN(cht)) a.tornAlt = Mathf.Min(a.tornAlt, p.position.y - cht); }
      if (d != null && !float.IsNaN(a.tornNeutro[k])) tor[k] = Vector3.Angle(p.position - j.position, d.position - p.position) - a.tornNeutro[k];   // + = ponta para cima
    }
    Max(a.pernas, fm, pernas); Max(a.corpo, fm, corpo); Max(a.fundo, fm, fundo);
    a.amostras[fm] = (a.amostras.ContainsKey(fm) ? a.amostras[fm] : 0) + 1;
    bool malhaOk = lidos > 0 && nPe > 0 && !float.IsNaN(pe[0]) && !float.IsNaN(pe[1]);
    if (!malhaOk) a.semMalha[fm] = (a.semMalha.ContainsKey(fm) ? a.semMalha[fm] : 0) + 1;
    // REV_T29: quadril (osso Hips) em relação ao assento medido — distância atrás da borda e altura sobre o topo
    string qd = ""; var hp = an.GetBoneTransform(HumanBodyBones.Hips);
    if (hp != null && a.lugar != null && !float.IsNaN(a.lugar.alturaAssento)) qd = $" | quadril {Vector3.Dot(a.lugar.borda - hp.position, a.lugar.olhar) * 1000f:0} mm atrás da borda, {(hp.position.y - a.lugar.alturaAssento) * 1000f:0} mm acima do topo, raiz y {a.m.transform.position.y:F3}";
    for (int k = 0; k < 2; k++) {
      if (!float.IsNaN(pe[k])) { Max(a.peMax, fm, pe[k]); Min(a.peMin, fm, pe[k]); }
      Max(a.joelhoMax, fm, joe[k]);
      if (!float.IsNaN(tor[k])) { Max(a.tornMax, fm, tor[k]); Min(a.tornMin, fm, tor[k]); }
    }
    var ps = a.pes;
    string pz = "";   // etapa 5: PesNoChaoNpc sem campos Banco* (código antigo)
    txt = $"{(malhaOk ? "" : "MALHA NÃO MEDIDA ")}malha {lidos} vért ({nPe} de pé, {naCaixa} na caixa do banco){qd} | pernas×banco {pernas} vért (fundo {fundo * 1000f:0} mm) corpo×banco {corpo} | pé E {Mm(pe[0])} D {Mm(pe[1])} mm | joelho E {joe[0]:0}° D {joe[1]:0}° | tornozelo E {Gr(tor[0])} D {Gr(tor[1])}{pz}";
  }
  static string Mm(float v) => float.IsNaN(v) ? "?" : (v * 1000f).ToString("0");
  static string Gr(float v) => float.IsNaN(v) ? "?" : v.ToString("+0;-0") + "°";
  static void Max(Dictionary<string, int> d, string k, int v) { if (!d.ContainsKey(k) || v > d[k]) d[k] = v; }
  static void Max(Dictionary<string, float> d, string k, float v) { if (!d.ContainsKey(k) || v > d[k]) d[k] = v; }
  static void Min(Dictionary<string, float> d, string k, float v) { if (!d.ContainsKey(k) || v < d[k]) d[k] = v; }

  static void Camera(PipaVerse.Jogador j, Vector3 alvo, float dist, float pitch) {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var rig = jogo.GetType().GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig;
    var d = alvo - j.transform.position; d.y = 0;
    if (rig != null && d.sqrMagnitude > 0.01f) { var dn = d.normalized; rig.yaw = Mathf.Atan2(dn.x, -dn.z); rig.distancia = dist; rig.pitch = pitch; }
    j.facing = PipaVerse.Tri.YawDe(d);
  }

  // 23/11/2026 (etapa 4): e3 "Morador da cidade 01 NÃO ACHADO" — procurava só ATIVOS e sem OcupanteCenario (o setor dele dorme ou ele
  // está num cenário). Agora procura também os inativos (liga o objeto) e tira o cenário; o nome confere com ou sem "(Clone)".
  static PipaVerse.AgendaNpc AcharNpc(string nome) {
    PipaVerse.AgendaNpc achado = null;
    foreach (var ag in Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsInactive.Include, FindObjectsSortMode.None))
      if (ag.name == nome || ag.name.Replace("(Clone)", "").Trim() == nome) { achado = ag; if (ag.isActiveAndEnabled && ag.GetComponent<PipaVerse.GTA4.OcupanteCenario>() == null) return ag; }
    if (achado == null) return null;
    if (!achado.gameObject.activeSelf) achado.gameObject.SetActive(true);
    achado.enabled = true;
    var oc = achado.GetComponent<PipaVerse.GTA4.OcupanteCenario>();
    if (oc != null) { try { oc.Encerrar(true); } catch { } Object.Destroy(oc); }
    L($"{nome}: estava {(oc != null ? "num cenário (cenário encerrado)" : "inativo (ligado)")}");
    return achado;
  }

  static void Mandar(PipaVerse.AgendaNpc ag, PipaVerse.LugaresCidade.Lugar l, int i) {
    var nav = ag.GetComponent<PipaVerse.NavegacaoNpc>(); var m = ag.GetComponent<PipaVerse.Morador>();
    var perto = l.chegada + l.olhar * 3f + Vector3.Cross(Vector3.up, l.olhar) * (i == 0 ? -1f : 1f);
    if (UnityEngine.AI.NavMesh.SamplePosition(perto, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas)) perto = h.position;
    nav.Suspender(true); m.Reposicionar(perto, PipaVerse.Tri.YawDe(-l.olhar)); nav.Suspender(false);
    var fl = (PipaVerse.LugaresCidade.Lugar)fLugar.GetValue(ag); if (fl != null) fl.ocupado = Mathf.Max(0, fl.ocupado - 1);
    fLugar.SetValue(ag, l); l.ocupado++;
    fAtv.SetValue(ag, System.Enum.Parse(fAtv.FieldType, "Sentar")); fFase.SetValue(ag, System.Enum.Parse(fFase.FieldType, "Indo")); fTFase.SetValue(ag, 0f);
    nav.IrPara(l.chegada);
    var a = new Alvo { m = m, ag = ag, lugar = l, pes = ag.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() }; AcharBanco(a); alvos.Add(a);
    L($"AGENDA {ag.name} -> {l.nome} assento {l.pos:F3} borda {l.borda:F3} encosto {(float.IsNaN(l.encosto) ? "sem" : (l.encosto * 100f).ToString("0.0") + " cm")} altura assento {l.alturaAssento:F3} (chão chegada {l.chegada.y:F3}) olhar {l.olhar:F2} | banco: {a.nomeBanco} caixa {a.caixa.size:F2}");
  }

  static void Tick() {
    if (SessionState.GetString("t29b3_vivo", "") != meuId) { EditorApplication.update -= Tick; Gravar(); return; }
    if (!EditorApplication.isPlaying) { L("SAIU DO PLAY"); Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (EditorApplication.timeSinceStartup - gravado > 2) Gravar();
    Cursor.lockState = CursorLockMode.Locked;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var lc = PipaVerse.LugaresCidade.Instancia; if (lc == null || !lc.Pronto) { if (t > 30) { L("LugaresCidade não pronto"); Fim(); } return; }

    if (etapa == 0) {
      var bancos = lc.lugares.Where(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco).GroupBy(l => l.nome).Where(g => (g.Count() >= 2 || g.Key == "Banco_025") && g.All(l => l.ocupado == 0)).Select(g => g.ToList()).ToList();
      int medidos = lc.lugares.Count(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco && !float.IsNaN(l.alturaAssento));
      L($"bancos: {lc.lugares.Count(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco)} lugares, {medidos} com assento medido (borda/altura)");
      // 23/11/2026 (etapa 4): quantos lugares o jogo REJEITOU pela chegada (LugaresCidade.ChegadaBanco) e o que houve com o Banco_025
      var rej = PipaVerse.LugaresCidade.BancosRejeitados;
      L($"bancos rejeitados pelo jogo (chegada fora do chão ou assento fora de 0,40–0,52 m): {rej.Count} lugares{(rej.Count > 0 ? ": " + string.Join(", ", rej.Take(40)) : "")}");
      int b25 = lc.lugares.Count(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco && l.nome == "Banco_025");
      L($"Banco_025 (onde o 11 falhou na e3): {b25} lugares na lista{(rej.Any(r => r.StartsWith("Banco_025#")) ? $", {rej.Count(r => r.StartsWith("Banco_025#"))} rejeitados" : "")}" + (b25 == 0 ? " -> SAIU DA LISTA DO JOGO" : " -> o 11 vai de novo a ele"));
      var ags = NOMES.Select(AcharNpc).ToArray();
      for (int i = 0; i < NOMES.Length; i++) L($"{NOMES[i]}: {(ags[i] != null ? "achado em " + ags[i].transform.position.ToString("F1") + " " + Fase(ags[i]) : "NÃO ACHADO")}");
      if (ags.All(x => x == null)) { L("nenhum dos 3 moradores carregado"); Fim(); return; }
      var ref0 = ags.First(x => x != null).transform.position;
      // etapa 5: Banco_025 fora da lista; 11 vai ao 2º lugar do Banco_026 (o do Malandro, válido), 01 ao Banco_passeio_013 (sem encosto)
      var todos = lc.lugares.Where(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco && l.ocupado == 0).GroupBy(l => l.nome).ToDictionary(g => g.Key, g => g.ToList());
      List<PipaVerse.LugaresCidade.Lugar> B = todos.TryGetValue("Banco_026", out var b26) ? b26 : null, P = todos.TryGetValue("Banco_passeio_013", out var p13) ? p13 : null;
      var resto = bancos.Where(g => g[0].nome != "Banco_026" && g[0].nome != "Banco_passeio_013").OrderBy(g => (g[0].chegada - ref0).sqrMagnitude).ToList();
      L($"Banco_026: {(B != null ? B.Count : 0)} lugares; Banco_passeio_013: {(P != null ? P.Count : 0)} lugares");
      var A = B ?? (resto.Count > 0 ? resto[0] : null);
      if (A == null) { L("sem banco livre"); Fim(); return; }
      if (ags[2] != null) Mandar(ags[2], A[0], 2);
      if (ags[0] != null) Mandar(ags[0], A.Count > 1 ? A[1] : (resto.Count > 0 ? resto[0][0] : A[0]), 0);
      if (ags[1] != null) Mandar(ags[1], P != null ? P[0] : (resto.Count > 1 ? resto[1][0] : A[0]), 1);
      focoGeral = new Vector3(A[0].pos.x, A[0].chegada.y, A[0].pos.z);
      vistaGeral = A[0].chegada + A[0].olhar * 2.6f + Vector3.Cross(Vector3.up, A[0].olhar) * 1.1f;
      j.Teleportar(vistaGeral); j.facing = PipaVerse.Tri.YawDe(focoGeral - vistaGeral);
      etapa = 1; return;
    }
    if (t > 170) { L("FIM do tempo"); Resumo(); Fim(); return; }

    // fotos de perto: todos sentados há 4 s → frente e lado de cada um (1,6 s por foto)
    bool todosSentados = alvos.All(a => a.sentou && t - a.tSentou > 4.0 && !a.levantou);
    if (fotoIdx < 0 && todosSentados) { fotoIdx = 0; fotoT = t; }
    if (fotoIdx >= 0 && fotoIdx < alvos.Count * 2) {
      var a = alvos[fotoIdx / 2]; bool lado = fotoIdx % 2 == 1; var l = a.lugar;
      var foco = a.m.transform.position + Vector3.up * 0.45f;
      var lat = Vector3.Cross(Vector3.up, l.olhar);
      var onde = lado ? a.m.transform.position + lat * 1.7f + l.olhar * 0.25f : a.m.transform.position + l.olhar * 1.6f + lat * 0.5f;
      if (t - fotoT < 0.05) j.Teleportar(onde);
      Camera(j, foco, 1.1f, -0.05f);
      if (t - fotoT > 1.4) { Foto(a.m.name.Replace(' ', '_') + (lado ? "_lado" : "_frente")); fotoIdx++; fotoT = t; }
    } else if (fotoIdx >= alvos.Count * 2 && !fotoFeita.ContainsKey("_volta")) { fotoFeita["_volta"] = 1; j.Teleportar(vistaGeral); }
    else Camera(j, focoGeral + Vector3.up * 0.5f, 2.4f, -0.10f);

    if (EditorApplication.timeSinceStartup - ultAmostra < 0.1) return;
    ultAmostra = EditorApplication.timeSinceStartup;
    bool acabou = alvos.Count > 0;
    foreach (var a in alvos) {
      if (a.m == null) continue;
      string fase = Fase(a.ag);
      if (fase == "Fazendo/Sentar" && !a.sentou) { a.sentou = true; a.tSentou = t; }
      if (a.sentou && !a.mandouLevantar && t - a.tSentou > SENTADO_S + alvos.IndexOf(a) * 0.7 && fotoIdx >= alvos.Count * 2) { fTFim.SetValue(a.ag, Time.time); a.mandouLevantar = true; L($"{t:0.0} {a.m.name} MANDA LEVANTAR"); }
      if (fase == "Saindo/Sentar" && !a.levantou) { a.levantou = true; a.tLevantou = t; }
      if (a.levantou && !fase.StartsWith("Saindo") && a.tTerminou < 0) { a.tTerminou = t; L($"{t:0.0} {a.m.name} TERMINOU de levantar ({t - a.tLevantou:0.00} s) pos {a.m.transform.position:F2}"); }
      string fm = !a.sentou ? "indo" : !a.levantou ? "sentado" : a.tTerminou < 0 ? "levantando" : "andando";
      if (fm == "sentado" && (float)fTFase.GetValue(a.ag) < (a.m.model != null ? a.m.model.Duracao("sentar") : 1.5f) + 0.6f) fm = "sentando";
      if (fm == "indo" && fase.StartsWith("Fazendo")) fm = "sentando";
      Medir(a, fm, out var txt);
      L($"{t:0.0} {a.m.name} {fase} [{fm}] anim {(a.m.model != null ? a.m.model.Animacao : "-")} | {txt}");
      if (!(a.tTerminou > 0 && t - a.tTerminou > 4) && !(a.levantou && t - a.tLevantou > 20)) acabou = false;
    }
    if (acabou) { L("todos terminaram"); Resumo(); Fim(); }
  }

  static void Resumo() {
    L($"\nbancos pela malha (tabela bancos_cidade.json): {PipaVerse.LugaresCidade.BancosPelaMalha}; pela caixa alinhada (fora da tabela): {PipaVerse.LugaresCidade.BancosPelaCaixa}; lugares de banco na lista: {PipaVerse.LugaresCidade.Instancia.lugares.Count(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco)}; rejeitados: {PipaVerse.LugaresCidade.BancosRejeitados.Count}");
    L("\n==== RESUMO " + tag + " (LEI: pernas/corpo×banco 0 vért; pé×chão 0…8 mm; joelho 0…140°; tornozelo −35…+20°)");
    foreach (var a in alvos) {
      if (a.m == null) continue;
      L($"{a.m.name} banco {a.lugar.nome}: sentou={a.sentou} levantou={a.levantou} terminou={(a.tTerminou > 0 ? (a.tTerminou - a.tLevantou).ToString("0.00") + " s" : "NÃO")} | tornozelo neutro E {a.tornNeutro[0]:0.0}° D {a.tornNeutro[1]:0.0}° | como: E {a.tornMotivo[0]} / D {a.tornMotivo[1]}");
      // REV_T29: o banco cabe nesta perna? joelho mais alto com o pé no chão (canela na vertical): pé chato e na ponta (35°, limite da LEI)
      { float ta = float.IsInfinity(a.tornAlt) ? float.NaN : a.tornAlt, chato = a.canela + ta, ponta = a.canela + ta * Mathf.Cos(35f * Mathf.Deg2Rad) + a.peOsso * Mathf.Sin(35f * Mathf.Deg2Rad);
        float assentoAlt = a.lugar.pos.y - a.lugar.chegada.y;
        L($"   perna: coxa {a.coxa:0.000} canela {a.canela:0.000} pé {a.peOsso:0.000} tornozelo {ta:0.000} m | joelho máx com o pé no chão: chato {chato:0.000}, na ponta {ponta:0.000} | assento {assentoAlt:0.000} m acima da chegada -> coxa apoiada pede joelho >= assento + raio da coxa (~0,055) = {assentoAlt + 0.055f:0.000}: {(chato >= assentoAlt + 0.055f ? "CABE de pé chato" : ponta >= assentoAlt + 0.055f ? "só na ponta do pé" : "NÃO CABE (banco alto para esta perna)")}"); }
      foreach (var fm in new[] { "sentando", "sentado", "levantando", "andando" }) {
        if (!a.pernas.ContainsKey(fm)) continue;
        int pn = a.pernas[fm], co = a.corpo[fm]; float fu = a.fundo[fm];
        float pMax = a.peMax.ContainsKey(fm) ? a.peMax[fm] : float.NaN, pMin = a.peMin.ContainsKey(fm) ? a.peMin[fm] : float.NaN;
        float jM = a.joelhoMax[fm], tMax = a.tornMax.ContainsKey(fm) ? a.tornMax[fm] : float.NaN, tMin = a.tornMin.ContainsKey(fm) ? a.tornMin[fm] : float.NaN;
        // REV_T29: sem medida NÃO passa (a 'volta' deu PASSA com pé "?" e tornozelo "?": a malha não tinha sido lida)
        int sm = a.semMalha.ContainsKey(fm) ? a.semMalha[fm] : 0, am = a.amostras.ContainsKey(fm) ? a.amostras[fm] : 0;
        bool medido = sm == 0 && am > 0;
        bool okB = medido && pn == 0 && co == 0;
        bool okP = medido && !float.IsNaN(pMax) && (fm != "sentado" || (pMax <= 0.008f && pMin >= -0.008f));   // pé no chão (malha) quando sentado
        bool okJ = jM <= 140f, okT = !float.IsNaN(tMax) && tMax <= 20f && tMin >= -35f;
        if (!medido) L($"   {fm,-10} MALHA NÃO MEDIDA em {sm} de {am} amostras -> FALHA (não é prova)");
        L($"   {fm,-10} pernas {pn} / corpo {co} vért (fundo {fu * 1000f:0} mm) {(okB ? "PASSA" : "FALHA")} | pé×chão {Mm(pMin)}…{Mm(pMax)} mm {(okP ? "PASSA" : "FALHA")} | joelho máx {jM:0}° {(okJ ? "PASSA" : "FALHA")} | tornozelo {Gr(tMin)}…{Gr(tMax)} {(okT ? "PASSA" : "FALHA")}");
      }
    }
  }
}
