// t17 rodada22 (16/11/2026; base rodada21) — pipa × corpo: (1) a rodada 21 achou −119,6 mm SÓ no quadro 1 da pipa (perto do RightIndex-
// Intermediate): é o quadro em que a prova cria a pipa e a põe na mão com o morador ainda na pose de antes (a prova pula a fase "pegando"
// do jogo) → os 3 primeiros quadros com a pipa não entram na medida (a folga deles vai à parte); (2) os outros 200 quadros davam −3,0/−3,1 mm
// em quase todo quadro = a vareta DENTRO DOS DEDOS que a seguram (a regra antiga só tirava 10 cm em volta do osso da mão; o original de 12/11
// tirava a ponta presa nos dedos, 6 cm) → a pega (≤ 6 cm da ponta presa) vai à parte e o "corpo" é o resto; (3) 3 moradores de verdade: sem
// outro pronto a 80 m, o jogador vai até o próximo morador que pode correr, espera até 30 s o avatar montar e roda ali.
using UnityEngine; using UnityEditor; using UnityEngine.AI;
using System.Collections.Generic; using System.Linq; using System.Text; using System.Reflection;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada22/correr/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const int MASK = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));
  const float CAM_ALT = 0.9f, CAM_DIST = 4.2f, PASSO_AMOSTRA = 0.5f, DESNIVEL = 0.03f, TOL_C = 0.02f, TOL_D = 0.010f;
  static float CAMINHO = 18f;
  static readonly System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
  static Transform jogT; static StringBuilder med = new StringBuilder(), res = new StringBuilder();
  static Vector3 S, dirM, lado, origMorador; static float yawOrig, yaw0, pitch0, dist0; static bool pp0;
  static PipaVerse.Morador mor; static PipaVerse.CorredorPipa cor; static GameObject pipaGo; static Transform pipaM; static List<Vector3> pipaV;
  static int fase, nFoto, q; static float t0, ultT, pausaAte; static string fotoPend;
  static readonly List<string[]> linhas = new List<string[]>(); static readonly List<float> folgas = new List<float>();
  // r21: dados de cada quadro para a procura do giro (âncora, giro de hoje, mão, corpo perto da pipa)
  class QuadroPipa { public string quem; public Vector3 anc, mao; public Quaternion r0; public Vector3[] vs, ns; public Vector3 e1, e2, e3; public Dictionary<Vector3Int, List<int>> grade; }
  static readonly List<QuadroPipa> qp = new List<QuadroPipa>();
  static readonly HashSet<PipaVerse.Morador> usados = new HashSet<PipaVerse.Morador>();
  static readonly List<string> porMorador = new List<string>(); static float piorM = float.MaxValue; static string piorOnde = ""; static int corrida;

  static PipaVerse.CameraRig Rig() { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); return jg == null ? null : typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jg) as PipaVerse.CameraRig; }
  static void Cartao(bool esconder) { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("revisaoFotos", F); if (f != null && j != null) f.SetValue(j, esconder); }
  static bool Ignorar(Collider c) => (jogT != null && c.transform.IsChildOf(jogT)) || (mor != null && c.transform.IsChildOf(mor.transform));

  // ---------------------------------------------------------------- lugar (mesmo critério da prova 8 + NavMesh reto)
  static readonly Dictionary<Collider, int> cacheClasse = new Dictionary<Collider, int>(); static readonly Dictionary<Collider, string> cacheNome = new Dictionary<Collider, string>();
  static int Classe(Collider c) {
    if (cacheClasse.TryGetValue(c, out int k)) return k;
    var sb = new StringBuilder(c.name); if (c.transform.parent != null) sb.Append(' ').Append(c.transform.parent.name);
    var r = c.GetComponent<Renderer>(); if (r != null) foreach (var m in r.sharedMaterials) if (m != null) sb.Append(' ').Append(m.name);
    string nome = sb.ToString(), n = nome.ToLowerInvariant();
    if (c is TerrainCollider) k = -1;
    else if (n.Contains("calcad") || n.Contains("calçad") || n.Contains("passeio")) k = 3;
    else if (n.Contains("grama") || n.Contains("grass") || n.Contains("campo") || n.Contains("terra") || n.Contains("agua") || n.Contains("água") || n.Contains("lago") || n.Contains("water")) k = -1;
    else if (n.Contains("piso") || n.Contains("praca") || n.Contains("praça") || n.Contains("concreto") || n.Contains("cimento") || n.Contains("ladrilho")) k = 2;
    else if (n.Contains("rua") || n.Contains("asfalt") || n.Contains("estrada") || n.Contains("avenida")) k = 1;
    else k = 0;
    cacheClasse[c] = k; cacheNome[c] = nome; return k;
  }
  static bool Chao(Vector3 p, float sobe, float desce, out RaycastHit h) {
    h = default; bool ok = false; float best = float.MaxValue;
    foreach (var x in Physics.RaycastAll(p + Vector3.up * sobe, Vector3.down, sobe + desce, MASK, QueryTriggerInteraction.Ignore))
      if (!Ignorar(x.collider) && x.distance < best) { best = x.distance; h = x; ok = true; }
    return ok;
  }
  // 16/11 (rodada12): chão SOB a ponta do pé — o mais alto que está abaixo dela (+3 cm), sem a pipa da prova nem o corpo; a rodada 11
  // pegava o 1º colisor de cima para baixo (a pipa na mão dava "ponta 453 mm abaixo do chão")
  static bool ChaoSob(Vector3 p, out float y) {
    y = float.NaN;
    foreach (var x in Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, 1.1f, MASK, QueryTriggerInteraction.Ignore)) {
      if (Ignorar(x.collider) || (pipaGo != null && x.collider.transform.IsChildOf(pipaGo.transform)) || x.normal.y < 0.5f) continue;
      if (x.point.y > p.y + 0.03f) continue;
      if (float.IsNaN(y) || x.point.y > y) y = x.point.y;
    }
    return !float.IsNaN(y);
  }
  static bool Livre(Vector3 o, float raio, Vector3 d, float L) {
    foreach (var x in Physics.SphereCastAll(o, raio, d, L, MASK, QueryTriggerInteraction.Ignore)) if (!Ignorar(x.collider)) return false;
    return true;
  }
  static bool Seco(Vector3 p) { return !(PipaVerse.GTA4.ObjetoDeRua.NivelAgua(p, out float nv) && nv > p.y - 0.05f); }
  static int Caminho(Vector3 s, Vector3 d, int minClasse, out Vector3 ld, out string sup) {
    ld = Vector3.zero; sup = "";
    int boas = 0; var nomes = new HashSet<string>();
    for (float x = 0f; x <= CAMINHO + 0.01f; x += PASSO_AMOSTRA) {
      var qp = s + d * x;
      if (!Chao(qp, 0.8f, 0.8f, out var h)) return -1;
      if (Mathf.Abs(h.point.y - s.y) > DESNIVEL) return -1;
      int c = Classe(h.collider); if (c < minClasse || c < 0) return -1;
      if (c == 3) boas++; nomes.Add(cacheNome[h.collider]);
    }
    if (!Seco(s) || !Seco(s + d * CAMINHO * 0.5f) || !Seco(s + d * CAMINHO)) return -1;
    if (!Livre(s + Vector3.up * 0.95f, 0.35f, d, CAMINHO) || !Livre(s + Vector3.up * 0.35f, 0.25f, d, CAMINHO) || !Livre(s + Vector3.up * 1.7f, 0.3f, d, CAMINHO)) return -1;
    // NavMesh reto do começo ao fim (o corredor anda pelo NavMesh)
    if (!NavMesh.SamplePosition(s, out var a, 0.6f, NavMesh.AllAreas) || NavMesh.Raycast(a.position, s + d * CAMINHO, out _, NavMesh.AllAreas)) return -1;
    var perp = new Vector3(-d.z, 0f, d.x);
    foreach (var sg in new[] { 1f, -1f }) {
      var lv = perp * sg; var m = s + d * (CAMINHO * 0.5f) + Vector3.up * CAM_ALT; var c = m + lv * CAM_DIST;
      if (!Livre(m, 0.15f, lv, CAM_DIST + 0.3f) || Physics.CheckSphere(c, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
      ld = lv; sup = string.Join(" | ", nomes.Take(4)); return boas;
    }
    return -1;
  }
  static string Procurar(Vector3 seed) {
    var cand = new List<(Vector3 p, int c, float d)>();
    for (float dx = -120f; dx <= 120f; dx += 3f) for (float dz = -120f; dz <= 120f; dz += 3f) {
      float dd = Mathf.Sqrt(dx * dx + dz * dz); if (dd > 120f) continue;
      var hs = Physics.RaycastAll(new Vector3(seed.x + dx, seed.y + 15f, seed.z + dz), Vector3.down, 30f, MASK, QueryTriggerInteraction.Ignore).Where(x => !Ignorar(x.collider)).OrderBy(x => x.distance).ToArray();
      for (int i = 0; i < hs.Length; i++) {
        if (i > 0 && hs[i - 1].point.y - hs[i].point.y < 2.2f) continue;
        if (Mathf.Abs(hs[i].point.y - seed.y) > 3f) break;
        int c = Classe(hs[i].collider); if (c >= 1) cand.Add((hs[i].point, c, dd)); break;
      }
    }
    foreach (float comp in new[] { 18f, 14f }) { CAMINHO = comp;
      foreach (int minC in new[] { 3, 2, 1 }) {
        var lista = cand.Where(x => x.c >= minC).OrderBy(x => x.d).Take(150).ToList();
        int melhor = -1; Vector3 bS = Vector3.zero, bD = Vector3.zero, bL = Vector3.zero; string bSup = ""; int alvo = (int)(CAMINHO / PASSO_AMOSTRA) + 1;
        foreach (var cd in lista) {
          for (int a = 0; a < 72; a++) {
            var d = Quaternion.Euler(0f, a * 5f, 0f) * Vector3.forward;
            int b = Caminho(cd.p, d, minC == 3 ? 2 : minC, out var ld, out var sup);
            if (b > melhor) { melhor = b; bS = cd.p; bD = d; bL = ld; bSup = sup; }
            if (melhor >= alvo) break;
          }
          if (melhor >= alvo) break;
        }
        if (melhor >= 0) {
          S = bS; dirM = bD; lado = bL;
          return $"  lugar: {(minC == 3 ? "CALÇADA" : minC == 2 ? "PISO/PRAÇA" : "RUA")}, início {S.ToString("F2")} direção {dirM.ToString("F2")}, {CAMINHO:F0} m reto, plano, seco, livre, NavMesh reto; superfície: {bSup}";
        }
      } }
    return null;
  }

  // ---------------------------------------------------------------- a pipa na mão (a conta do PerseguicaoPipas.PorNaMaoClipe)
  static Bounds CaixaLocal(Transform m) {
    bool tem = false; var b = new Bounds(); var inv = m.worldToLocalMatrix;
    foreach (var mf in m.GetComponentsInChildren<MeshFilter>()) {
      if (mf.sharedMesh == null) continue; var mb = mf.sharedMesh.bounds; var mat = inv * mf.transform.localToWorldMatrix;
      for (int i = 0; i < 8; i++) { var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); var p = mat.MultiplyPoint3x4(c); if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p); }
    }
    return b;
  }
  static bool PorNaMao(Animator av) {
    if (pipaM == null || av == null) return false;
    var mao = av.GetBoneTransform(HumanBodyBones.RightHand); var md = av.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
    var ind = av.GetBoneTransform(HumanBodyBones.RightIndexProximal); var mi = av.GetBoneTransform(HumanBodyBones.RightLittleProximal);
    if (mao == null || md == null || ind == null || mi == null) return false;
    var o = mao.position; var e1 = md.position - o; float comp = e1.magnitude; if (comp < 1e-4f) return false; e1 /= comp;
    var e2 = ind.position - mi.position; e2 = (e2 - e1 * Vector3.Dot(e2, e1)).normalized; var e3 = -Vector3.Cross(e1, e2);
    var Lp = PipaVerse.AjustesPerseguicao.Atual.ladrao;
    var a = Lp.maoPipaAncora; var c = Lp.maoPipaCima; var t = Lp.maoPipaCostas; float esc = comp / Mathf.Max(1e-4f, Lp.maoPipaComp);
    var ancora = o + esc * (a.x * e1 + a.y * e2 + a.z * e3);
    var giro = Quaternion.LookRotation((t.x * e1 + t.y * e2 + t.z * e3).normalized, (c.x * e1 + c.y * e2 + c.z * e3).normalized);
    var caixa = CaixaLocal(pipaM); var ponta = new Vector3(caixa.center.x, caixa.min.y, caixa.min.z);
    pipaM.SetPositionAndRotation(ancora - giro * Vector3.Scale(ponta, pipaM.lossyScale), giro);
    ancoraW = ancora;
    return true;
  }
  // menor folga (com sinal pela normal) entre os pontos da pipa e a malha do corpo; fora a ponta presa nos dedos (6 cm)
  static Vector3 ancoraW; static float folgaPega = float.MaxValue, folgaEntrada = float.MaxValue; static int nPipa;
  static float FolgaPipa(Animator av) {
    var smrs = mor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.gameObject.activeInHierarchy && s.sharedMesh != null).ToArray();
    var vs = new List<Vector3>(); var ns = new List<Vector3>(); var malha = new Mesh();
    foreach (var s in smrs) { s.BakeMesh(malha, true); var mw = s.transform.localToWorldMatrix; vs.AddRange(malha.vertices.Select(v => mw.MultiplyPoint3x4(v))); ns.AddRange(malha.normals.Select(v => mw.MultiplyVector(v).normalized)); }
    Object.Destroy(malha);
    var mao = av.GetBoneTransform(HumanBodyBones.RightHand).position;
    var todos = pipaV.Select(v => pipaM.TransformPoint(v)).Where(p => (p - mao).magnitude > 0.10f).ToArray();
    var kw = todos.Where(p => (p - ancoraW).magnitude > 0.06f).ToArray(); if (kw.Length == 0 || vs.Count == 0) return 1f;
    var pega = todos.Where(p => (p - ancoraW).magnitude <= 0.06f).ToArray();
    var bb = new Bounds(kw[0], Vector3.zero); foreach (var p in kw) bb.Encapsulate(p); bb.Expand(0.12f);
    const float C = 0.03f; var grade = new Dictionary<Vector3Int, List<int>>();
    for (int i = 0; i < vs.Count; i++) { if (!bb.Contains(vs[i])) continue; var cc = Vector3Int.FloorToInt(vs[i] / C); if (!grade.TryGetValue(cc, out var l)) grade[cc] = l = new List<int>(); l.Add(i); }
    float menor = 0.06f;
    foreach (var p in kw) {
      var cc = Vector3Int.FloorToInt(p / C); float d2 = float.MaxValue; int bi = -1;
      for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
        if (grade.TryGetValue(cc + new Vector3Int(x, y, z), out var l)) foreach (var i in l) { float e = (vs[i] - p).sqrMagnitude; if (e < d2) { d2 = e; bi = i; } }
      if (bi < 0) continue; float d = Mathf.Sqrt(d2); menor = Mathf.Min(menor, Vector3.Dot(p - vs[bi], ns[bi]) >= 0 ? d : -d);
    }
    // a pega (vareta nos dedos) à parte
    foreach (var p in pega) {
      var cc = Vector3Int.FloorToInt(p / C); float d2 = float.MaxValue; int bi = -1;
      for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
        if (grade.TryGetValue(cc + new Vector3Int(x, y, z), out var l)) foreach (var i in l) { float e = (vs[i] - p).sqrMagnitude; if (e < d2) { d2 = e; bi = i; } }
      if (bi < 0) continue; float d = Mathf.Sqrt(d2); folgaPega = Mathf.Min(folgaPega, Vector3.Dot(p - vs[bi], ns[bi]) >= 0 ? d : -d);
    }
    return menor;
  }

  // ---------------------------------------------------------------- prova
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    var rg = Rig(); if (rg == null) return "sem CameraRig";
    var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); if (dlg != null && dlg.Ativo) return "ABORTADO: diálogo aberto — rode db_modo_livre.cs e fechar_dialogo.cs antes";
    jogT = jog.transform; folgaPega = float.MaxValue; folgaEntrada = float.MaxValue; nPipa = 0; tentados.Clear(); qp.Clear(); usados.Clear(); porMorador.Clear(); piorM = float.MaxValue; piorOnde = ""; corrida = 0; cacheClasse.Clear(); cacheNome.Clear(); linhas.Clear(); folgas.Clear(); med.Clear(); mor = null;
    System.IO.Directory.CreateDirectory(PASTA + "fotos");
    foreach (var f in System.IO.Directory.GetFiles(PASTA + "fotos", "t17r22_correr_*.png")) System.IO.File.Delete(f);
    res.Clear(); res.AppendLine($"t17 rodada22 prova da corrida com a pipa {System.DateTime.Now:HH:mm:ss}; jogador em {jog.transform.position.ToString("F2")}");
    var clip = Resources.Load<AnimationClip>(PipaVerse.AjustesPerseguicao.Atual.ladrao.correrPipaClipe);
    res.AppendLine($"  clipe {PipaVerse.AjustesPerseguicao.Atual.ladrao.correrPipaClipe}: {(clip == null ? "NÃO ACHADO" : $"{clip.length:F4} s, humano={clip.humanMotion}")}; velFuga {PipaVerse.AjustesPerseguicao.Atual.ladrao.velFuga:F2} m/s");
    // rodada17: 1º um morador PRONTO (avatar montado, passada medida) até 60 m do jogador; se não houver, o jogador vai até o morador que
    // pode correr mais perto dele (em qualquer lugar carregado da cidade), espera até 30 s (relógio real) o avatar montar e então procura
    // o trecho reto ali perto. Na rodada 16: "nenhum morador até 60 m com o avatar pronto".
    if (Pronto(jog.transform.position, 60f)) return Continuar(jog);
    var alvo = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Where(m => PipaVerse.CorredorPipa.PodeCorrer(m))
      .OrderBy(m => (m.transform.position - jog.transform.position).sqrMagnitude).FirstOrDefault();
    if (alvo == null) return Fim("ABORTADO: nenhum morador da cidade pode correr agora (CorredorPipa.PodeCorrer)");
    var perto = alvo.transform.position - alvo.transform.forward * 3f;
    res.AppendLine($"  nenhum morador pronto até 60 m: o jogador vai até {alvo.name} ({(alvo.transform.position - jog.transform.position).magnitude:F0} m) e espera o avatar dele montar (até 30 s)");
    jog.Teleportar(perto + Vector3.up * 0.1f); Physics.SyncTransforms();
    esperaAte = System.DateTime.Now.AddSeconds(30); proxTentativa = System.DateTime.Now.AddSeconds(1.5);
    EditorApplication.update -= Esperar; EditorApplication.update += Esperar; Gravar();
    return "corrida t17: esperando o avatar de um morador montar perto do jogador (até 30 s) — resultado em " + PASTA + "prova_correr_resumo.txt";
  }
  static System.DateTime esperaAte, proxTentativa;
  static readonly List<string> tentados = new List<string>();
  // tenta os 8 moradores que podem correr mais perto do ponto (até 'raio'): o 1º cujo CorredorPipa mede a passada (> 0,8 m) fica
  static bool Pronto(Vector3 ponto, float raio) {
    mor = null;
    foreach (var m0 in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Where(m => !usados.Contains(m) && PipaVerse.CorredorPipa.PodeCorrer(m) && (m.transform.position - ponto).magnitude < raio)
      .OrderBy(m => (m.transform.position - ponto).sqrMagnitude).Take(8)) {
      var c0 = m0.GetComponent<PipaVerse.CorredorPipa>() ?? m0.gameObject.AddComponent<PipaVerse.CorredorPipa>();
      var o0 = m0.transform.position; float y0 = PipaVerse.Tri.YawDe(m0.transform);
      if (c0.Comecar(o0 + m0.transform.forward * 10f) && c0.PassoCorridaPipa > 0.8f) { mor = m0; cor = c0; origMorador = o0; yawOrig = y0; return true; }
      tentados.Add($"{m0.name} a {(o0 - ponto).magnitude:F0} m (passo {c0.PassoCorridaPipa:F2})"); if (c0.Ativo) c0.Parar();
    }
    return false;
  }
  static void Esperar() {
    var jog = PipaVerse.Jogador.Atual;
    if (!Application.isPlaying || jog == null) { EditorApplication.update -= Esperar; Fim("ABORTADO: Play parou esperando o morador"); return; }
    if (System.DateTime.Now < proxTentativa) return;
    proxTentativa = System.DateTime.Now.AddSeconds(0.5);
    if (Pronto(jog.transform.position, 40f)) { EditorApplication.update -= Esperar; Continuar(jog); return; }
    if (System.DateTime.Now > esperaAte) { EditorApplication.update -= Esperar; if (tentados.Count > 0) res.AppendLine("  moradores recusados (avatar sem passada medida): " + string.Join("; ", tentados.Distinct().Take(12))); Fim("ABORTADO: 30 s perto de moradores e nenhum avatar ficou pronto para correr"); }
  }
  // com o morador pronto: o trecho reto perto do jogador, o morador vai para o começo e foge com a pipa
  static string Continuar(PipaVerse.Jogador jog) {
    var rg = Rig();
    if (cor != null && cor.Ativo) cor.Parar();
    var lug = Procurar(jog.transform.position);
    if (lug == null) return Fim("ABORTADO: nenhum trecho reto, plano, seco, livre e com NavMesh de 14–18 m até 120 m do jogador");
    res.AppendLine(lug);
    if (!cor.Comecar(S + dirM * CAMINHO)) return Fim("ABORTADO: CorredorPipa.Comecar falhou no trecho achado");
    Teleportar(S, PipaVerse.Tri.YawDe(dirM));
    cor.Fugir(() => S - dirM * 40f);
    Destino();
    res.AppendLine($"  morador: {mor.name} ({cor.Nome}), estava a {(origMorador - S).magnitude:F1} m; avatar {cor.AnimatorVisivel?.avatar?.name}; passo do clipe medido nele {cor.PassoCorridaPipa:F3} m");
    pipaGo = PipaVerse.Pipa.ConstruirMalha(Color.white); pipaM = pipaGo.transform;
    pipaV = new List<Vector3>(); foreach (var mf in pipaGo.GetComponentsInChildren<MeshFilter>()) { if (mf.sharedMesh == null) continue; var mm = pipaM.worldToLocalMatrix * mf.transform.localToWorldMatrix; var vv = mf.sharedMesh.vertices; for (int i = 0; i < vv.Length; i += 3) pipaV.Add(mm.MultiplyPoint3x4(vv[i])); }
    if (rg != null) { yaw0 = rg.yaw; pitch0 = rg.pitch; dist0 = rg.distancia; pp0 = rg.primeiraPessoa; rg.primeiraPessoa = false; }
    Time.captureDeltaTime = 1f / 60f;
    fase = 0; nFoto = 0; q = 0; t0 = -1f; ultT = -1f; fotoPend = null; pausaAte = Time.time + 0.3f;
    EditorApplication.update -= Q; EditorApplication.update += Q;
    Gravar();
    return "prova da corrida com a pipa começou (relógio 1/60, ~6 s de jogo). " + lug + " — resultado em " + PASTA + "prova_correr_resumo.txt";
  }
  static void Teleportar(Vector3 p, float yaw) {
    var cc = mor.GetComponent<CharacterController>(); bool en = cc != null && cc.enabled; if (cc != null) cc.enabled = false;
    mor.transform.SetPositionAndRotation(p + Vector3.up * 0.05f, PipaVerse.Tri.Rot(yaw)); mor.Reposicionar(mor.transform.position, yaw);
    if (cc != null) cc.enabled = en; Physics.SyncTransforms();
  }
  static void Destino() {   // foge reto até o fim do trecho, sem trocar de rumo
    var T = typeof(PipaVerse.CorredorPipa);
    var fim = S + dirM * (CAMINHO + 6f); if (NavMesh.SamplePosition(fim, out var h, 2f, NavMesh.AllAreas)) fim = h.position;
    T.GetField("destino", F).SetValue(cor, fim); T.GetField("repath", F).SetValue(cor, 0f);
    T.GetField("trocaMin", F).SetValue(cor, 999f); T.GetField("tempoRota", F).SetValue(cor, 999f);
  }
  static void Segurar() {
    var rg = Rig(); if (rg == null) return;
    rg.primeiraPessoa = false; rg.retrato = (S + dirM * (CAMINHO * 0.5f) + Vector3.up * CAM_ALT, lado, CAM_DIST); Cartao(true);
  }
  static void Q() {
    if (!Application.isPlaying || mor == null || cor == null) { Fim("ABORTADO: Play parou / morador sumiu no meio"); return; }
    float t = Time.time; if (t == ultT) return; ultT = t;
    Segurar();
    var av = cor.AnimatorVisivel;
    if (fase == 0) { if (t >= pausaAte) { fase = 1; t0 = t; } return; }
    float tt = t - t0;
    if (av != null && cor.Ativo) {
      var le = av.GetBoneTransform(HumanBodyBones.LeftFoot); var re = av.GetBoneTransform(HumanBodyBones.RightFoot);
      var lt = av.GetBoneTransform(HumanBodyBones.LeftToes) ?? le; var rt = av.GetBoneTransform(HumanBodyBones.RightToes) ?? re; var hq = av.GetBoneTransform(HumanBodyBones.Hips);
      bool pipa = cor.CorrendoComPipa && PorNaMao(av);
      float folga = float.NaN;
      if (pipa) { nPipa++; folga = FolgaPipa(av); if (nPipa <= 3) { folgaEntrada = Mathf.Min(folgaEntrada, folga); folga = float.NaN; } else { if (corrida == 0) folgas.Add(folga); Registrar(av, folga); } }
      float ce = ChaoSob(lt.position, out float y1) ? y1 : float.NaN, cd = ChaoSob(rt.position, out float y2) ? y2 : float.NaN;
      var p = mor.transform.position; float vel = (float)typeof(PipaVerse.CorredorPipa).GetField("vel", F).GetValue(cor);
      string l = string.Format(ci, "{0:F4} q {1} pos {2:F4} {3:F4} {4:F4} tor_e {5:F4} {6:F4} {7:F4} ponta_e {8:F4} {9:F4} {10:F4} tor_d {11:F4} {12:F4} {13:F4} ponta_d {14:F4} {15:F4} {16:F4} quadril {17:F4} {18:F4} {19:F4} chao_e {20:F4} chao_d {21:F4} vel {22:F3} fase {23} pipa {24} folga {25:F4} foto {26}",
        tt, Time.frameCount, p.x, p.y, p.z, le.position.x, le.position.y, le.position.z, lt.position.x, lt.position.y, lt.position.z,
        re.position.x, re.position.y, re.position.z, rt.position.x, rt.position.y, rt.position.z, hq.position.x, hq.position.y, hq.position.z, ce, cd, vel, cor.FaseAtual, pipa ? 1 : 0, folga, fotoPend ?? "-");
      med.AppendLine(l); linhas.Add(l.Split(' '));
      fotoPend = null;
      float sAqui = Vector3.Dot(p - S, dirM);
      if (pipa && sAqui > CAMINHO * 0.35f && nFoto < 6 && q % 5 == 0) { nFoto++; fotoPend = $"t17r22_correr_{nFoto:00}"; ScreenCapture.CaptureScreenshot(PASTA + "fotos/" + fotoPend + ".png"); }
      q++;
      if (sAqui > CAMINHO + 1f || tt > 8f) { FimCorrida(); }
    } else if (tt > 2f) { Fim("ABORTADO: o corredor parou (briga/remontou) antes de terminar"); }
  }

  static (float e, float d) BlenderCentros() {
    // r18: o gerador que regerou o clipe gravou em rodada12_clipes/ (a prova procurava na própria pasta → "Blender NaN")
    const string T17 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/";
    foreach (var arq in new[] { T17 + "rodada12_clipes/gerador_morador_correr_pipa.txt", T17 + "rodada12_clipes/diag_morador_correr_pipa.txt", T17 + "rodada11_correr_pipa/gerador_morador_correr_pipa.txt" }) {
      if (!System.IO.File.Exists(arq)) continue;
      float e = float.NaN, d = float.NaN;
      foreach (var ln in System.IO.File.ReadAllLines(arq)) {
        var m = System.Text.RegularExpressions.Regex.Match(ln, @"BLENDER \(FBX generic\) pé (esq|dir): centro do vaivém ([+-]?[0-9.]+)");
        if (m.Success) { float v = float.Parse(m.Groups[2].Value, ci); if (m.Groups[1].Value == "esq") e = v; else d = v; }
      }
      if (!float.IsNaN(e) && !float.IsNaN(d)) return (e, d);
    }
    return (float.NaN, float.NaN);
  }
  static void Analisar() {
    System.IO.File.WriteAllText(PASTA + "med_correr.txt", med.ToString());
    System.Func<string[], string, int, float> V = (a, k, i) => { int j = System.Array.IndexOf(a, k); return float.Parse(a[j + 1 + i], ci); };
    System.Func<string[], string, Vector3> V3 = (a, k) => new Vector3(V(a, k, 0), V(a, k, 1), V(a, k, 2));
    var reg = linhas.Where(a => V(a, "pipa", 0) > 0.5f).Where(a => { float s = Vector3.Dot(V3(a, "pos") - S, dirM); return s > 3f && s < CAMINHO - 3f; }).ToList();
    float velFuga = PipaVerse.AjustesPerseguicao.Atual.ladrao.velFuga;
    string vm = "?";
    if (reg.Count > 2) { float dtR = float.Parse(reg[reg.Count - 1][0], ci) - float.Parse(reg[0][0], ci); var dR = V3(reg[reg.Count - 1], "pos") - V3(reg[0], "pos"); dR.y = 0f; vm = (dR.magnitude / Mathf.Max(1e-3f, dtR)).ToString("F2", ci); }
    res.AppendLine($"== regime (correndo com a pipa, 3 m depois do início e antes do fim): {reg.Count} quadros a 60 Hz; velocidade média {vm} m/s (velFuga {velFuga:F2})");
    bool ok = reg.Count >= 40;
    if (!ok) res.AppendLine("   FALHA: poucos quadros em regime (o morador não correu com a pipa o trecho)");
    var bl = BlenderCentros();
    res.AppendLine($"   Blender (gerador da rodada 12, sem a deriva): centro esq {bl.e:+0.000;-0.000} m, dir {bl.d:+0.000;-0.000} m" + (float.IsNaN(bl.e) ? " — SEM o gerador_/diag_morador_correr_pipa.txt: não achei rodada12_clipes/gerador_morador_correr_pipa.txt" : ""));
    foreach (var (k, kp, kc, nome, cb) in new[] { ("tor_e", "ponta_e", "chao_e", "esq", bl.e), ("tor_d", "ponta_d", "chao_d", "dir", bl.d) }) {
      if (reg.Count < 10) break;
      // direção da corrida pela própria trajetória
      var us = reg.Select(a => Vector3.Dot(Vector3.ProjectOnPlane(V3(a, k) - V3(a, "quadril"), Vector3.up), dirM)).ToList();
      float c = (us.Max() + us.Min()) / 2f; bool okc = !float.IsNaN(cb) && Mathf.Abs(c - cb) <= TOL_C;
      // apoios: ponta do pé na altura mínima sobre o chão (+6 mm) por ≥ 3 quadros
      var alt = reg.Select(a => V(a, kp, 1) - V(a, kc, 0)).ToList(); float mn = alt.Where(x => !float.IsNaN(x)).DefaultIfEmpty(0f).Min();
      var aps = new List<(float d, float t0, float t1, float gap)>(); int i0 = 0;
      while (i0 < reg.Count) {
        if (!(alt[i0] <= mn + 0.006f)) { i0++; continue; }
        int j = i0; while (j < reg.Count && alt[j] <= mn + 0.006f) j++;
        if (j - i0 >= 3 && i0 > 0 && j < reg.Count) {
          var p0 = V3(reg[i0], kp); var p1 = V3(reg[j - 1], kp); var dd = p1 - p0; dd.y = 0f;
          aps.Add((dd.magnitude, float.Parse(reg[i0][0], ci), float.Parse(reg[j - 1][0], ci), alt.Skip(i0).Take(j - i0).Max()));
        }
        i0 = j;
      }
      bool okd = aps.Count >= 2 && aps.All(x => x.d <= TOL_D);
      res.AppendLine($"   pé {nome}: centro do vaivém (tornozelo × quadril, na direção da corrida) {c:+0.000;-0.000} m (Blender {cb:+0.000;-0.000}) {(okc ? "OK" : "FORA")}; " +
        $"apoios (ponta no chão; ponta mais baixa {mn * 1000:0} mm sobre o chão): {(aps.Count == 0 ? "nenhum" : string.Join(", ", aps.Select(x => $"{x.d * 100:0.0} cm ({x.t0:F2}–{x.t1:F2} s)")))} {(okd ? "OK" : "FORA")}");
      ok = ok && okc && okd;
    }
    var fv = folgas.Where(x => !float.IsNaN(x)).ToList();
    bool okp = fv.Count > 0 && fv.Min() >= 0f;
    res.AppendLine($"   pipa × corpo (malha, com sinal, {fv.Count} medidas): menor folga {(fv.Count > 0 ? (fv.Min() * 1000).ToString("F1", ci) : "?")} mm {(okp ? "OK" : "FALHA (entra no corpo ou não medida)")}");
    ok = ok && okp;
    res.AppendLine($"   fotos: {nFoto} em {PASTA}fotos/t17r22_correr_NN.png");
    res.AppendLine($"T17_CORRER={(ok ? "PASSOU" : "FALHOU")}");
  }
  // r21: guarda o quadro (mão, âncora, giro de hoje, malha do corpo perto da pipa) e a pior folga com a parte do corpo
  static void Registrar(Animator av, float folga) {
    var mao = av.GetBoneTransform(HumanBodyBones.RightHand); var md = av.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
    var ind = av.GetBoneTransform(HumanBodyBones.RightIndexProximal); var mi = av.GetBoneTransform(HumanBodyBones.RightLittleProximal);
    var o = mao.position; var e1 = md.position - o; float comp = e1.magnitude; e1 /= comp;
    var e2 = ind.position - mi.position; e2 = (e2 - e1 * Vector3.Dot(e2, e1)).normalized; var e3 = -Vector3.Cross(e1, e2);
    var Lp = PipaVerse.AjustesPerseguicao.Atual.ladrao; float esc = comp / Mathf.Max(1e-4f, Lp.maoPipaComp);
    var a = Lp.maoPipaAncora; var c = Lp.maoPipaCima; var t = Lp.maoPipaCostas;
    var anc = o + esc * (a.x * e1 + a.y * e2 + a.z * e3);
    var r0 = Quaternion.LookRotation((t.x * e1 + t.y * e2 + t.z * e3).normalized, (c.x * e1 + c.y * e2 + c.z * e3).normalized);
    var vs = new List<Vector3>(); var ns = new List<Vector3>(); var malha = new Mesh();
    foreach (var sm in mor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x => x.enabled && x.gameObject.activeInHierarchy && x.sharedMesh != null)) {
      sm.BakeMesh(malha, true); var mw = sm.transform.localToWorldMatrix; var vv = malha.vertices; var nn = malha.normals;
      for (int k = 0; k < vv.Length; k += 2) { var w = mw.MultiplyPoint3x4(vv[k]); if ((w - anc).sqrMagnitude > 2.25f) continue; vs.Add(w); ns.Add(mw.MultiplyVector(nn[k]).normalized); }
    }
    Object.Destroy(malha);
    qp.Add(new QuadroPipa { quem = mor.name, anc = anc, mao = o, r0 = r0, vs = vs.ToArray(), ns = ns.ToArray(), e1 = e1, e2 = e2, e3 = e3 });
    if (!float.IsNaN(folga) && folga < piorM) {
      piorM = folga;
      // parte do corpo: o osso mais perto do vértice do corpo mais perto da pipa
      var caixa = CaixaLocal(pipaM); var pts = pipaV.Select(v => pipaM.TransformPoint(v)).Where(p => (p - o).magnitude > 0.10f).ToArray();
      float best = float.MaxValue; Vector3 bv = Vector3.zero;
      foreach (var p in pts.Where((x, k) => k % 7 == 0)) foreach (var v in vs) { float d2 = (v - p).sqrMagnitude; if (d2 < best) { best = d2; bv = v; } }
      string osso = "?"; float bo = float.MaxValue;
      for (int h = 0; h < (int)HumanBodyBones.LastBone; h++) { var tb = av.GetBoneTransform((HumanBodyBones)h); if (tb == null) continue; float d2 = (tb.position - bv).sqrMagnitude; if (d2 < bo) { bo = d2; osso = ((HumanBodyBones)h).ToString(); } }
      piorOnde = $"{mor.name}: {folga * 1000:F1} mm, parte do corpo perto de {osso}, quadro {q}";
    }
  }
  // fim de uma corrida: a 1ª dá deslize/centros; até 3 moradores; depois a procura do giro
  static void FimCorrida() {
    var vals = qp.Where(x => x.quem == mor.name).ToList();
    porMorador.Add($"{mor.name}: {vals.Count} quadros, pior {(piorOnde.StartsWith(mor.name) ? piorOnde : "ver acima")}");
    if (corrida == 0) Analisar();
    corrida++;
    usados.Add(mor);
    var jog = PipaVerse.Jogador.Atual;
    if (corrida < 3 && jog != null) {
      if (cor != null && cor.Ativo) cor.Parar();
      if (mor != null && origMorador != Vector3.zero) Teleportar(origMorador, yawOrig);
      piorM = float.MaxValue;
      if (Pronto(S, 80f)) {
        if (cor.Comecar(S + dirM * CAMINHO)) {
          Teleportar(S, PipaVerse.Tri.YawDe(dirM)); cor.Fugir(() => S - dirM * 40f); Destino();
          res.AppendLine($"  corrida {corrida + 1} (só a pipa): {mor.name} ({cor.Nome}), passo {cor.PassoCorridaPipa:F3} m");
          fase = 0; q = 0; t0 = -1f; nPipa = 0; pausaAte = Time.time + 0.3f; Gravar(); return;
        }
      }
      var jg2 = PipaVerse.Jogador.Atual;
      var alvo = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Where(m => !usados.Contains(m) && PipaVerse.CorredorPipa.PodeCorrer(m))
        .OrderBy(m => (m.transform.position - jg2.transform.position).sqrMagnitude).FirstOrDefault();
      if (alvo != null) {
        res.AppendLine($"  corrida {corrida + 1}: ninguém pronto a 80 m — o jogador vai até {alvo.name} ({(alvo.transform.position - jg2.transform.position).magnitude:F0} m) e espera o avatar (até 30 s)");
        EditorApplication.update -= Q; jg2.Teleportar(alvo.transform.position - alvo.transform.forward * 3f + Vector3.up * 0.1f); Physics.SyncTransforms();
        esperaAte = System.DateTime.Now.AddSeconds(30); proxTentativa = System.DateTime.Now.AddSeconds(1.5);
        EditorApplication.update -= Esperar2; EditorApplication.update += Esperar2; Gravar(); return;
      }
      res.AppendLine($"  corrida {corrida + 1}: nenhum outro morador pode correr — a procura usa {corrida} morador(es)");
    }
    BuscarGiro(); Fim(null);
  }
  // r22: espera o avatar do próximo morador e roda a corrida dele num trecho reto perto do jogador
  static void Esperar2() {
    var jog = PipaVerse.Jogador.Atual;
    if (!Application.isPlaying || jog == null) { EditorApplication.update -= Esperar2; Fim("ABORTADO: Play parou"); return; }
    if (System.DateTime.Now < proxTentativa) return;
    proxTentativa = System.DateTime.Now.AddSeconds(0.5);
    if (Pronto(jog.transform.position, 40f)) {
      EditorApplication.update -= Esperar2;
      if (cor.Ativo) cor.Parar();
      var lug = Procurar(jog.transform.position);
      if (lug != null && cor.Comecar(S + dirM * CAMINHO)) {
        Teleportar(S, PipaVerse.Tri.YawDe(dirM)); cor.Fugir(() => S - dirM * 40f); Destino();
        res.AppendLine($"  corrida {corrida + 1} (só a pipa): {mor.name} ({cor.Nome}), passo {cor.PassoCorridaPipa:F3} m; {lug.Trim()}");
        Time.captureDeltaTime = 1f / 60f; fase = 0; q = 0; t0 = -1f; ultT = -1f; nPipa = 0; pausaAte = Time.time + 0.3f; piorM = float.MaxValue;
        EditorApplication.update -= Q; EditorApplication.update += Q; Gravar(); return;
      }
      res.AppendLine($"  corrida {corrida + 1}: sem trecho reto perto de {mor.name}"); BuscarGiro(); Fim(null); return;
    }
    if (System.DateTime.Now > esperaAte) { EditorApplication.update -= Esperar2; res.AppendLine($"  corrida {corrida + 1}: 30 s e o avatar não ficou pronto"); BuscarGiro(); Fim(null); }
  }
  static float FolgaQ(QuadroPipa f, Quaternion qq, Vector3[] pl, Vector3 ponta, Vector3 esc) {
    var r = f.r0 * qq; float menor = 0.06f;
    const float C = 0.03f;
    if (f.grade == null) { f.grade = new Dictionary<Vector3Int, List<int>>(); for (int i = 0; i < f.vs.Length; i++) { var cc = Vector3Int.FloorToInt(f.vs[i] / C); if (!f.grade.TryGetValue(cc, out var l)) f.grade[cc] = l = new List<int>(); l.Add(i); } }
    var grade = f.grade;
    foreach (var v in pl) {
      var p = f.anc + r * Vector3.Scale(v - ponta, esc); if ((p - f.mao).magnitude <= 0.10f || (p - f.anc).magnitude <= 0.06f) continue;
      var cc = Vector3Int.FloorToInt(p / C); float d2 = float.MaxValue; int bi = -1;
      for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
        if (grade.TryGetValue(cc + new Vector3Int(x, y, z), out var l)) foreach (var i in l) { float e = (f.vs[i] - p).sqrMagnitude; if (e < d2) { d2 = e; bi = i; } }
      if (bi < 0) continue; float d = Mathf.Sqrt(d2); menor = Mathf.Min(menor, Vector3.Dot(p - f.vs[bi], f.ns[bi]) >= 0 ? d : -d);
      if (menor < 0.005f) return menor;
    }
    return menor;
  }
  static void BuscarGiro() {
    res.AppendLine("T17_PIPA_3=" + string.Join(" | ", porMorador) + $"; pior de todos: {piorOnde}");
    res.AppendLine($"  à parte: pega (vareta a ≤ 6 cm da ponta presa, dentro dos dedos) {folgaPega * 1000:F1} mm; 3 primeiros quadros da pipa (criada na mão pela prova, sem a fase 'pegando') {folgaEntrada * 1000:F1} mm");
    if (qp.Count == 0 || pipaM == null) { res.AppendLine("T17_PIPA_GIRO=ERRO sem quadros com a pipa"); return; }
    var caixa = CaixaLocal(pipaM); var ponta = new Vector3(caixa.center.x, caixa.min.y, caixa.min.z); var esc = pipaM.lossyScale;
    var pl = pipaV.Where((v, k) => k % 15 == 0).ToArray();
    var fr = qp.Where((x, k) => k % 2 == 0).ToList();
    // já passa como está?
    float hoje = fr.Min(f => FolgaQ(f, Quaternion.identity, pl, ponta, esc));
    res.AppendLine($"  folga com o JSON de hoje nos {fr.Count} quadros (de 2 em 2, {qp.Select(x => x.quem).Distinct().Count()} moradores): {hoje * 1000:F1} mm");
    var cands = new List<(float ang, Quaternion q, string nome)>();
    foreach (int ax in new[] { 0, -10, 10, -20, 20, -30, 30, -45, 45, -60, 60 }) foreach (int ay in new[] { 0, -15, 15, -30, 30, -45, 45, -60, 60 }) foreach (int az in new[] { 0, -10, 10, -20, 20, -30, 30, -45, 45 }) {
      var qq = Quaternion.Euler(ax, ay, az); cands.Add((Quaternion.Angle(Quaternion.identity, qq), qq, $"x{ax} y{ay} z{az}")); }
    var ordem = fr.OrderBy(f => FolgaQ(f, Quaternion.identity, pl, ponta, esc)).ToList();   // os piores primeiro
    foreach (var cnd in cands.OrderBy(c => c.ang)) {
      bool ok = true; foreach (var f in ordem) if (FolgaQ(f, cnd.q, pl, ponta, esc) < 0.005f) { ok = false; break; }
      if (!ok) continue;
      // conferência em TODOS os quadros
      float pior = qp.Min(f => FolgaQ(f, cnd.q, pl, ponta, esc)); if (pior < 0.005f) continue;
      var f0 = qp[0]; var r = f0.r0 * cnd.q; var up = r * Vector3.up; var tr = r * Vector3.forward;
      var nc = new Vector3(Vector3.Dot(up, f0.e1), Vector3.Dot(up, f0.e2), Vector3.Dot(up, f0.e3)); var nt = new Vector3(Vector3.Dot(tr, f0.e1), Vector3.Dot(tr, f0.e2), Vector3.Dot(tr, f0.e3));
      res.AppendLine($"T17_PIPA_GIRO=OK {cnd.nome} ({cnd.ang:F0}° a partir do JSON de hoje): folga ≥ {pior * 1000:F1} mm em todos os {qp.Count} quadros dos {qp.Select(x => x.quem).Distinct().Count()} moradores; NOVO maoPipaCima = [{nc.x.ToString("F6", ci)}, {nc.y.ToString("F6", ci)}, {nc.z.ToString("F6", ci)}]; NOVO maoPipaCostas = [{nt.x.ToString("F6", ci)}, {nt.y.ToString("F6", ci)}, {nt.z.ToString("F6", ci)}]");
      System.IO.File.WriteAllText(PASTA + "pipa_giro_play.json", "{\"maoPipaCima\": [" + string.Join(", ", new[] { nc.x, nc.y, nc.z }.Select(x => x.ToString("F6", ci))) + "], \"maoPipaCostas\": [" + string.Join(", ", new[] { nt.x, nt.y, nt.z }.Select(x => x.ToString("F6", ci))) + $"], \"folga_mm\": {(pior * 1000).ToString("F1", ci)}, \"giro\": \"{cnd.nome}\"}}");
      return;
    }
    res.AppendLine("T17_PIPA_GIRO=ERRO nenhum giro testado deixa a vela ≥ 5 mm fora do corpo em todos os quadros");
  }
  static string Fim(string motivo) {
    EditorApplication.update -= Q;
    Time.captureDeltaTime = 0f;
    var rg = Rig(); if (rg != null) { rg.retrato = null; rg.yaw = yaw0; rg.pitch = pitch0; rg.distancia = dist0; rg.primeiraPessoa = pp0; }
    Cartao(false);
    if (cor != null && cor.Ativo) cor.Parar();
    if (mor != null && origMorador != Vector3.zero) Teleportar(origMorador, yawOrig);
    if (pipaGo != null) Object.Destroy(pipaGo); pipaGo = null; pipaM = null;
    if (motivo != null) { res.AppendLine(motivo); if (!res.ToString().Contains("T17_CORRER=")) res.AppendLine("T17_CORRER=FALHOU (" + motivo + ")"); }
    res.AppendLine($"FIM {System.DateTime.Now:HH:mm:ss}: relógio/câmera/cartão devolvidos, pipa da prova apagada, morador devolvido ao lugar e ao que fazia.");
    Gravar(); return res.ToString();
  }
  static void Gravar() { System.IO.File.WriteAllText(PASTA + "prova_correr_resumo.txt", res.ToString()); }
}
