// 22/11/2026 (T23 chão no Unity): prova no Play (cidade por setores) da SEQUÊNCIA de golpes no chão aprovados:
// chute de bico (pose_kb_chute_chao) → pisão (pose_kb_pisao_chao) → chute de bico → pisão.
// O jogador derruba o morador mais perto (socos; se não cair em 9 s, ReacaoNpc.Derrubar), vai para o lado do tronco e chuta:
// 1º clique, 2º e 3º cliques GUARDADOS durante o golpe (fila) e o 4º depois do fim (fora da fila) — os dois caminhos do código.
// Em cada quadro 5–14 de cada golpe no chão: malha do pé do chute × malha do corpo deitado (distância com sinal pela normal; < 0 =
// pé dentro do corpo), sola do pé de apoio × chão, menor vértice do morador × chão, estado da reação, vida. Exceções contadas.
// Fotos (câmera do jogo) em production/qa/evidence/pedidos_2026-11-19/t23/. @ARG@ = "<tag>" | "ler" | "fim".
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  // 23/11/2026 (T23 novo3): onde o passo no chão parou e a margem exata (reflexão: a prova compila com ou sem o novo3)
  static string Campo(string n) { var f = typeof(PipaVerse.CorpoLuta).GetField(n, BindingFlags.Public | BindingFlags.Static); var v = f != null ? f.GetValue(null) : null; return v is float x ? (x * 1000f).ToString("0.0") + " mm" : v != null ? v.ToString() : "-"; }
  static string Parou() => Campo("PassoParou");
  static string Exata() => Campo("MARGEM_EXATA");
  // 23/11/2026 (T23 novo4): campo cru (ms/quadros/texto) por reflexão
  static string Campo2(string n) { var f = typeof(PipaVerse.CorpoLuta).GetField(n, BindingFlags.Public | BindingFlags.Static); var v = f != null ? f.GetValue(null) : null; return v is double d ? d.ToString("0.0") : v != null ? v.ToString() : "-"; }
  static string tag, nomeNpc = ""; static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t23_chao_unity/medidas/";
  static string fotosDir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-19/t23/";
  static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string meuId; static double t0, gravado, tFase, ultTick;
  static PipaVerse.Morador npc; static int fase, fotos, nSoco, cliques, excecoes, erros; static float vidaAnt = -1;
  static List<string> seq = new List<string>(); static string clipeAnt = ""; static int golpeN = 0;
  static Dictionary<int, (float gap, float pen, int q, float apoio, float npcChao)> porGolpe = new Dictionary<int, (float, float, int, float, float)>();
  static HashSet<string> feito = new HashSet<string>(); static List<string> excTxt = new List<string>();
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  public static string Run() {
    if (ARG == "ler") return System.IO.File.Exists(pasta + "ultimo.txt") ? System.IO.File.ReadAllText(pasta + "ultimo.txt") : "nada";
    if (ARG == "fim") { SessionState.SetString("t23_vivo", ""); return "fim pedido"; }
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    { var aa = ARG.Split(new[] { ' ' }, 2); tag = aa[0]; nomeNpc = aa.Length > 1 ? aa[1].ToLower() : ""; } meuId = System.Guid.NewGuid().ToString(); SessionState.SetString("t23_vivo", meuId);
    System.IO.Directory.CreateDirectory(pasta); System.IO.Directory.CreateDirectory(fotosDir);
    t0 = EditorApplication.timeSinceStartup; ultTick = t0; fase = 0; fotos = 0; nSoco = 0; cliques = 0; excecoes = 0; erros = 0; npc = null; vidaAnt = -1;
    log.Clear(); seq.Clear(); clipeAnt = ""; golpeN = 0; porGolpe.Clear(); feito.Clear(); excTxt.Clear();
    Application.runInBackground = true; Time.timeScale = 1f;
    Application.logMessageReceived -= Msg; Application.logMessageReceived += Msg;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    L($"T23 {tag} {System.DateTime.Now:HH:mm:ss} quadros chute={PipaVerse.PoseCalculadaGenies.Quadros(PipaVerse.Golpes.CHUTE_CHAO)} pisão={PipaVerse.PoseCalculadaGenies.Quadros(PipaVerse.Golpes.PISAO_CHAO)}");
    return "t23 iniciado " + tag;
  }
  static void Msg(string c, string st, LogType tp) {
    if (tp == LogType.Exception) { excecoes++; var lin = st.Split('\n').Where(x => x.Contains("PipaVerse")).Take(2);
      if (excTxt.Count < 10) excTxt.Add($"t={EditorApplication.timeSinceStartup - t0:0.00} fase {fase} golpe {golpeN}: {c} | {string.Join(" <- ", lin)} | {QuemSemGrafo()}"); }
    else if (tp == LogType.Error) { erros++; if (excTxt.Count < 10) excTxt.Add("ERRO " + c); }
  }
  static void L(string s) { log.AppendLine(s); }
  static readonly FieldInfo FG = typeof(PipaVerse.Personagem).GetField("graph", BindingFlags.NonPublic | BindingFlags.Instance);
  static string QuemSemGrafo() {
    var s = new System.Text.StringBuilder();
    foreach (var nv in Object.FindObjectsByType<PipaVerse.NavegacaoNpc>(FindObjectsSortMode.None)) {
      if (!nv.enabled) continue; var p = nv.GetComponent<PipaVerse.Personagem>(); if (p == null) continue;
      if (((UnityEngine.Playables.PlayableGraph)FG.GetValue(p)).IsValid()) continue;
      var re = nv.GetComponent<PipaVerse.ReacaoNpc>(); var rv = nv.GetComponent<PipaVerse.RevideNpc>();
      s.Append($"[{nv.name} pers.on={p.enabled} reacao={(re != null && re.Ativo)} revide={(rv != null && rv.Ativo)}]");
    }
    return "sem grafo: " + s;
  }
  static void Foto(string n) {
    if (!feito.Add("foto_" + n)) return;
    var f = fotosDir + tag + "_" + (fotos++).ToString("00") + "_" + n + ".png"; ScreenCapture.CaptureScreenshot(f); L("   FOTO " + f);
  }
  static bool DeGente(Collider c) {
    if (c == null || c.isTrigger) return true; if (c.gameObject.layer == 13) return true;
    return c.GetComponentInParent<PipaVerse.Morador>() != null || c.GetComponentInParent<PipaVerse.Jogador>() != null || c.GetComponentInParent<Animator>() != null && c.GetComponentInParent<Animator>().isHuman;
  }
  static float Chao(Vector3 p) {
    foreach (var h in Physics.RaycastAll(p + Vector3.up * 1.6f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (DeGente(h.collider)) continue; return h.point.y; }
    return float.NaN;
  }
  // vértices (mundo) e normais das malhas visíveis
  static void Malha(Animator an, List<Vector3> vs, List<Vector3> ns, System.Func<Vector3, bool> filtro) {
    vs.Clear(); ns?.Clear(); var mesh = new Mesh();
    foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!r.enabled || r.sharedMesh == null || !r.gameObject.activeInHierarchy) continue;
      r.BakeMesh(mesh, true); var mt = r.transform.localToWorldMatrix; var v = mesh.vertices; var n = ns != null ? mesh.normals : null;
      for (int i = 0; i < v.Length; i++) { var w = mt.MultiplyPoint3x4(v[i]); if (!filtro(w)) continue; vs.Add(w); if (ns != null) ns.Add(n != null && n.Length == v.Length ? mt.MultiplyVector(n[i]).normalized : Vector3.up); }
    }
    Object.DestroyImmediate(mesh);
  }
  static readonly List<Vector3> pv = new List<Vector3>(), cv = new List<Vector3>(), cn = new List<Vector3>(), tmp = new List<Vector3>();
  // pé do chute (direito: os dois golpes aprovados chutam com a perna de trás, a direita) × corpo deitado
  static void PeCorpo(Animator ja, Animator na, out float gap, out float pen) {
    gap = float.PositiveInfinity; pen = 0f;
    var pf = ja.GetBoneTransform(HumanBodyBones.RightFoot).position; var pt = ja.GetBoneTransform(HumanBodyBones.RightToes); var pc = pt != null ? (pf + pt.position) * 0.5f : pf;
    var joelho = ja.GetBoneTransform(HumanBodyBones.RightLowerLeg).position;
    Malha(ja, pv, null, w => (w - pc).sqrMagnitude < 0.17f * 0.17f && w.y < Mathf.Lerp(pf.y, joelho.y, 0.35f));
    Malha(na, cv, cn, w => (w - pc).sqrMagnitude < 0.45f * 0.45f);
    if (pv.Count == 0 || cv.Count == 0) return;
    Tris(na, pc, 0.6f);
    foreach (var p in pv) {
      float best = float.PositiveInfinity;
      for (int i = 0; i < cv.Count; i++) { float d = (p - cv[i]).sqrMagnitude; if (d < best) best = d; }
      float dist = Mathf.Sqrt(best);
      // dentro = o raio vertical do vértice do pé para cima cruza a superfície de alguma malha do corpo um nº ÍMPAR de vezes
      bool dentro = false;
      if (dist < 0.10f) for (int k = 0; k < tris.Count && !dentro; k++) {
        if (!grade[k].TryGetValue(Cel(p), out var idx)) continue; var lst = tris[k]; int n = 0;
        foreach (var i in idx) if (CruzaCima(p, lst[i], lst[i + 1], lst[i + 2])) n++;
        dentro = (n & 1) == 1; }
      if (!dentro && dist < 0.06f) {   // r6: distância de verdade até a SUPERFÍCIE (triângulos), não só até o vértice mais perto
        var c0 = Cel(p); int cx = (int)(c0 >> 32), cz = (int)(uint)c0;
        for (int k = 0; k < tris.Count; k++) { var lst = tris[k];
          for (int ax = -3; ax <= 3; ax++) for (int az = -3; az <= 3; az++) {
            long key = ((long)(cx + ax) << 32) ^ (uint)(cz + az); if (!grade[k].TryGetValue(key, out var idx)) continue;
            foreach (var i in idx) { float dt = (p - Perto(p, lst[i], lst[i + 1], lst[i + 2])).magnitude; if (dt < dist) dist = dt; } } } }
      if (dentro) pen = Mathf.Max(pen, dist); else gap = Mathf.Min(gap, dist);
    }
  }
  // ponto do triângulo abc mais perto de p (Ericson, Real-Time Collision Detection 5.1.5)
  static Vector3 Perto(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
    Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a;
    Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b;
    float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
    Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c;
    float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
    float va = d3 * d6 - d5 * d4; if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
    float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
  }
  static float MenorY(Animator an, System.Func<Vector3, bool> f) { Malha(an, tmp, null, f); return tmp.Count > 0 ? tmp.Min(v => v.y) : float.NaN; }
  static void Camera(PipaVerse.Jogador j, Vector3 alvo, float dist) {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var rig = jogo.GetType().GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig;
    var d = alvo - j.transform.position; d.y = 0;
    if (rig != null && d.sqrMagnitude > 0.01f) { var dn = d.normalized; var f = new Vector3(-dn.z, 0, dn.x); rig.yaw = Mathf.Atan2(f.x, -f.z); rig.distancia = dist; rig.pitch = dist < 2.5f ? -0.62f : -0.50f; }
  }
  static bool Aberto(PipaVerse.Morador m) {
    var p = m.transform.position;
    foreach (var c in Physics.OverlapBox(p + Vector3.up * 1.1f, new Vector3(2.2f, 0.9f, 2.2f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) { if (DeGente(c)) continue; return false; }   // 0,2–2,0 m de altura
    float c0 = Chao(p); if (float.IsNaN(c0) || Mathf.Abs(c0 - p.y) > 0.03f) return false;
    for (int i = 0; i < 8; i++) { var a = i * Mathf.PI / 4f; float ci = Chao(p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.6f); if (float.IsNaN(ci) || Mathf.Abs(ci - c0) > 0.03f) return false; }
    return true;
  }
  static readonly List<(Behaviour d, bool en, GameObject[] o, bool[] at)> dlg = new List<(Behaviour, bool, GameObject[], bool[])>();
  // a fala do Digo toma a câmera no Dialogo.LateUpdate (t21_prova2): desligada só durante a prova e devolvida no fim
  static string DialogoFora() {
    dlg.Clear(); int abertos = 0;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var objs = new List<GameObject>();
      foreach (var campo in new[] { "painel", "canto" }) { var rt = typeof(PipaVerse.Demo.Dialogo).GetField(campo, BF)?.GetValue(d) as RectTransform; if (rt) objs.Add(rt.gameObject); }
      if (d.Ativo) abertos++;
      var at = new bool[objs.Count]; for (int i = 0; i < at.Length; i++) at[i] = objs[i].activeSelf;
      dlg.Add((d, d.enabled, objs.ToArray(), at)); d.enabled = false; foreach (var o in objs) o.SetActive(false); }
    return $"fala do Digo desligada durante a prova (abertas {abertos}, Dialogo {dlg.Count})";
  }
  static void DialogoVolta() { foreach (var x in dlg) { if (!x.d) continue; for (int i = 0; i < x.o.Length; i++) if (x.o[i]) x.o[i].SetActive(x.at[i]); x.d.enabled = x.en; } dlg.Clear(); }
  static readonly List<List<Vector3>> tris = new List<List<Vector3>>(); static readonly List<Dictionary<long, List<int>>> grade = new List<Dictionary<long, List<int>>>();
  const float CEL = 0.02f; static long Cel(Vector3 p) => ((long)Mathf.FloorToInt(p.x / CEL) << 32) ^ (uint)Mathf.FloorToInt(p.z / CEL);
  static void Tris(Animator an, Vector3 c, float raio) {
    tris.Clear(); grade.Clear(); var mesh = new Mesh();
    foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!r.enabled || r.sharedMesh == null || !r.gameObject.activeInHierarchy) continue;
      r.BakeMesh(mesh, true); var mt = r.transform.localToWorldMatrix; var v = mesh.vertices; var w = new Vector3[v.Length];
      for (int i = 0; i < v.Length; i++) w[i] = mt.MultiplyPoint3x4(v[i]);
      var lst = new List<Vector3>(); var tr = mesh.triangles;
      for (int i = 0; i < tr.Length; i += 3) { var a = w[tr[i]]; var b = w[tr[i + 1]]; var e = w[tr[i + 2]];
        var dx = a - c; dx.y = 0; if (dx.sqrMagnitude > raio * raio) continue; lst.Add(a); lst.Add(b); lst.Add(e); }
      if (lst.Count == 0) continue; tris.Add(lst); var gr = new Dictionary<long, List<int>>(); grade.Add(gr);   // grade XZ de 2 cm
      for (int i = 0; i < lst.Count; i += 3) {
        float x0 = Mathf.Min(lst[i].x, Mathf.Min(lst[i + 1].x, lst[i + 2].x)), x1 = Mathf.Max(lst[i].x, Mathf.Max(lst[i + 1].x, lst[i + 2].x));
        float z0 = Mathf.Min(lst[i].z, Mathf.Min(lst[i + 1].z, lst[i + 2].z)), z1 = Mathf.Max(lst[i].z, Mathf.Max(lst[i + 1].z, lst[i + 2].z));
        for (int cx = Mathf.FloorToInt(x0 / CEL); cx <= Mathf.FloorToInt(x1 / CEL); cx++) for (int cz = Mathf.FloorToInt(z0 / CEL); cz <= Mathf.FloorToInt(z1 / CEL); cz++) {
          long key = ((long)cx << 32) ^ (uint)cz; if (!gr.TryGetValue(key, out var l2)) gr[key] = l2 = new List<int>(); l2.Add(i); } }
    }
    Object.DestroyImmediate(mesh);
  }
  // o raio de p para +Y cruza o triângulo abc? (p dentro do triângulo no plano XZ e o triângulo acima de p)
  static bool CruzaCima(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
    float den = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(den) < 1e-12f) return false;
    float u = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / den, v = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / den, w = 1f - u - v;
    if (u < 0f || v < 0f || w < 0f) return false;
    return u * a.y + v * b.y + w * c.y > p.y;
  }
  static bool Caido(PipaVerse.Morador m) => PipaVerse.Golpes.Deitado(m) && PipaVerse.CorpoLuta.Deitado(PipaVerse.CorpoLuta.Anim(m));
  static string Reacao(PipaVerse.Morador m, out float vida) {
    vida = -1; var re = m.GetComponent<PipaVerse.ReacaoNpc>(); var lg = m.GetComponent<PipaVerse.GTA4.LutadorGTA>();
    if (lg != null && lg.Vida != null) vida = lg.Vida.Vida;
    return (re != null && re.Ativo ? re.Clipe : "-") + (re != null && re.Caido ? " caido" : "") + (lg != null ? " luta=" + lg.Estado : "");
  }
  static void Tick() {
    if (SessionState.GetString("t23_vivo", "") != meuId) { Fim(); return; }
    if (!EditorApplication.isPlaying) { L("SAIU DO PLAY"); Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (EditorApplication.timeSinceStartup - gravado > 2) Gravar();
    Cursor.lockState = CursorLockMode.Locked;
    foreach (var x in dlg) foreach (var o in x.o) if (o && o.activeSelf) o.SetActive(false);   // r8: com o Dialogo desligado o cartão abria vazio por cima da briga
    var j = PipaVerse.Jogador.Atual; if (j == null) return; var g = j.GetComponent<PipaVerse.Golpes>(); if (g == null) return;
    // r4: a tela "Carregando Reelo City" ainda estava aberta e cobriu as fotos da r3 — espera fechar (o relógio da prova para junto)
    if (Object.FindObjectsByType<PipaVerse.Demo.TelaCarregando>(FindObjectsSortMode.None).Any(x => x.Aberta)) { if (feito.Add("carregando")) L($"{t:0.00} tela de carregamento aberta: esperando"); t0 += EditorApplication.timeSinceStartup - ultTick; ultTick = EditorApplication.timeSinceStartup; return; }
    ultTick = EditorApplication.timeSinceStartup;
    if (t > 200) { L("FIM do tempo (200 s)"); Resumo(); Fim(); return; }
    if (fase == 0) {
      if (t < 1.5) return;
      // r2: adulto (nada de criança) num lugar ABERTO e plano (nenhum colisor de cenário a 2,5 m; chão com até 3 cm de desnível) — na
      // r1 o mecânico estava colado na parede da oficina e a câmera do jogo não enquadrava a briga
      npc = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)
        .Where(m => PipaVerse.CorpoLuta.Anim(m) != null && !m.NoBanco && m.GetComponent<PipaVerse.VarredorPraca>() == null && m.gameObject.activeInHierarchy
               && !m.name.ToLower().Contains("crian"))
        .OrderBy(m => (m.transform.position - j.transform.position).sqrMagnitude).Take(80).OrderBy(m => nomeNpc != "" && m.name.ToLower().Contains(nomeNpc) ? 0 : 1).FirstOrDefault(Aberto);
      if (npc == null) { L("sem morador adulto em lugar aberto"); Resumo(); Fim(); return; }
      var f = npc.transform.forward; f.y = 0; f.Normalize(); float dist0 = (npc.transform.position - j.transform.position).magnitude;
      j.Teleportar(npc.transform.position + f * 1.2f); j.facing = PipaVerse.Tri.YawDe(-f);
      L($"NPC {npc.name} em {npc.transform.position:F2} (dist {dist0:0.0}); chão {Chao(npc.transform.position):F2}; {DialogoFora()}");
      fase = 1; tFase = t + (dist0 > 30f ? 14 : 1.5); return;
    }
    if (npc == null) { L("npc sumiu"); Resumo(); Fim(); return; }
    var an = PipaVerse.CorpoLuta.Anim(npc); var ja = PipaVerse.CorpoLuta.Anim(j); if (an == null || ja == null) return;
    var re = Reacao(npc, out float vida);
    if (vida >= 0 && vidaAnt >= 0 && vida < vidaAnt - 0.01f) L($"{t:0.00} >>> ACERTOU: vida {vidaAnt:0} -> {vida:0} | reação {re} | jog {j.PoseClipe} q{j.PoseQuadro:0.0}");
    if (vida >= 0) vidaAnt = vida;
    var d = npc.transform.position - j.transform.position; d.y = 0;
    if (fase == 1) {   // derrubar com socos (como o jogador)
      Camera(j, npc.transform.position, 3.6f);
      if (Caido(npc)) { L($"{t:0.00} NPC NO CHÃO ({re}) depois de {nSoco} socos"); Foto("derrubado"); fase = 2; tFase = t + 0.6; return; }
      if (t > tFase + 9 && npc.GetComponent<PipaVerse.ReacaoNpc>() is PipaVerse.ReacaoNpc rr && rr != null && !feito.Contains("derrubar")) { feito.Add("derrubar"); rr.Derrubar(j.transform.position); L($"{t:0.00} não caiu nos socos: ReacaoNpc.Derrubar"); }
      if (t > tFase && !g.Ativo && !g.Apanhando) {
        if (d.magnitude > 1.6f && d.magnitude < 25f) { j.Teleportar(npc.transform.position - d.normalized * 1.1f); }
        if (d.sqrMagnitude > 0.01f) j.facing = PipaVerse.Tri.YawDe(d);
        bool ok = g.Bater(); nSoco++; L($"{t:0.00} soco {nSoco} -> {ok} dist {d.magnitude:0.00} | {re}"); tFase = t + 0.45;
      }
      return;
    }
    if (fase == 2) {   // vai para o lado do tronco, de frente para a costela (como o jogador chegando)
      if (t < tFase) return;
      var c = PipaVerse.CorpoLuta.CentroDeitado(an, j.transform.position, out var lado);
      float chN0 = Chao(npc.transform.position); var pos = c + lado * 0.95f; float ch = Chao(pos);
      if (float.IsNaN(ch) || Mathf.Abs(ch - chN0) > 0.05f) { lado = -lado; pos = c + lado * 0.95f; ch = Chao(pos); }   // r12: o lado do tronco que tem chão no mesmo nível (na r11 um lado era a beira da escada)
      if (float.IsNaN(ch) || Mathf.Abs(ch - chN0) > 0.05f) { L($"{t:0.00} sem chão plano dos dois lados do tronco"); Resumo(); Fim(); return; }
      pos.y = ch;
      if (g.Ativo) { tFase = t + 0.1; return; }
      j.Teleportar(pos); j.facing = PipaVerse.Tri.YawDe(c - pos);
      Time.timeScale = 1f;   // r8: assenta no chão em tempo normal (na r7, a 0,12, o jogador ficou 2 cm acima do chão); desacelera no 1º clique
      L($"{t:0.00} jogador ao lado do tronco: {pos:F2}, tronco {c:F2}; timeScale 0,12");
      // perfil do corpo deitado (malha): largura do lado virado para o jogador e altura do topo ao longo da coluna
      {
        Malha(an, tmp, null, w => true); float chN = chN0;
        var hp = an.GetBoneTransform(HumanBodyBones.Hips).position; var nk = an.GetBoneTransform(HumanBodyBones.Neck).position;
        var eixo = nk - hp; eixo.y = 0; eixo.Normalize(); float ext = 0f;
        foreach (var v in tmp) { var dv = v - c; if (Mathf.Abs(Vector3.Dot(dv, eixo)) < 0.08f && v.y - chN < 0.4f) ext = Mathf.Max(ext, Vector3.Dot(dv, lado)); }
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i <= 10; i++) { var qp = Vector3.Lerp(hp, nk, i / 10f); float top = float.NaN;
          foreach (var v in tmp) { var dv = v - qp; if (Mathf.Abs(Vector3.Dot(dv, eixo)) < 0.04f && Mathf.Abs(Vector3.Dot(dv, lado)) < 0.12f) top = float.IsNaN(top) ? v.y : Mathf.Max(top, v.y); }
          sb.Append($" t{i / 10f:0.0}={(top - chN) * 1000f:0}"); }
        var low = tmp.OrderBy(v => v.y).First(); string osso = "?"; float dm = 9f;
        foreach (HumanBodyBones b in System.Enum.GetValues(typeof(HumanBodyBones))) { if (b == HumanBodyBones.LastBone) continue; var tb = an.GetBoneTransform(b); if (tb == null) continue; float dd = (tb.position - low).magnitude; if (dd < dm) { dm = dd; osso = b.ToString(); } }
        L($"   PERFIL: lado do tronco (malha) a {ext * 1000f:0} mm do meio; topo da malha (mm acima do chão) quadril→pescoço:{sb}; vértice mais baixo {(low.y - chN) * 1000f:0} mm perto de {osso}; quadril {(hp.y - chN) * 1000f:0} mm");
      }
      fase = 3; tFase = t + 0.6; cliques = 0; return;
    }
    if (fase == 3) {
      Camera(j, an.GetBoneTransform(HumanBodyBones.Hips).position, golpeN >= 2 ? 1.9f : 3.4f);
      string cl = j.PoseCenaAtiva ? j.PoseClipe : "-"; float q = j.PoseQuadro;
      bool noChao = cl == PipaVerse.Golpes.CHUTE_CHAO || cl == PipaVerse.Golpes.PISAO_CHAO;
      if (noChao && (cl != clipeAnt || q < 2f && !feito.Contains("ini" + golpeN + cl))) {
        if (cl != clipeAnt || seq.Count == 0) { seq.Add(cl == PipaVerse.Golpes.CHUTE_CHAO ? "chute" : "pisão"); golpeN = seq.Count; feito.Add("ini" + golpeN + cl);
          var pcj = ja.GetComponentInParent<PipaVerse.PoseCalculadaGenies>(); var mp = pcj != null ? pcj.MalhaPeNoQuadro(cl, 10) : null;
          { var pes4 = new List<Vector3>[4]; for (int k4 = 0; k4 < 4; k4++) pes4[k4] = pcj.MalhaPeNoQuadro(cl, 8 + k4); float mg = cl == PipaVerse.Golpes.PISAO_CHAO ? PipaVerse.Golpes.MARGEM_PISAO : PipaVerse.Golpes.MARGEM_CHUTE;
            string real = $"golpe REAL (Golpes) {Campo2("UltimoPassoMs")} ms ({Campo2("UltimoPassoMontou")}); preparo deitado {Campo2("PreparoQuadros")} quadros, maior {Campo2("PreparoMsMax")} ms/quadro; tremedeira até aqui: pose×quadril {Campo2("TremorPoseMm")} mm em {Campo2("TremorQuadros")} quadros";   // 23/11 (T23 novo4)
            int medidos = PipaVerse.CorpoLuta.MapasMedidos; var sw = System.Diagnostics.Stopwatch.StartNew(); PipaVerse.CorpoLuta.PassoNoChao(an, j.transform.position, PipaVerse.Tri.Rot(j.facing), pes4, mg, out _, out _); double guardado = sw.Elapsed.TotalMilliseconds; string parouMapa = Parou(); bool mediu = medidos != PipaVerse.CorpoLuta.MapasMedidos;   // 24/11 (T23 novo5): antes do caminho 2 forçado (no novo4 dava sempre "sim")
            // 23/11 (T23 novo4): pior caso FORÇADO = caminho 2 inteiro (tira o dono do mapa: o golpe monta tudo na hora, como antes do novo4)
            typeof(PipaVerse.CorpoLuta).GetField("prepDe", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, null); sw.Restart(); PipaVerse.CorpoLuta.PassoNoChao(an, j.transform.position, PipaVerse.Tri.Rot(j.facing), pes4, mg, out _, out _); double novo = sw.Elapsed.TotalMilliseconds;
            var pnc = npc.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
            L($"   {real}");
            L($"   custo do passo pela malha: com o mapa guardado {guardado:0.0} ms (teve de medir de novo: {(mediu ? "sim" : "não")}); caminho 2 forçado (mapa inteiro no golpe) {novo:0.0} ms; tremedeira da pose deitada: pose×quadril {Campo2("TremorPoseMm")} mm, quadril {Campo2("TremorQuadrilMm")} mm / {Campo2("TremorQuadrilGraus")}° por quadro, em {Campo2("TremorQuadros")} quadros (tolerância 1 mm); margem {mg * 1000f:0.0} mm, exata {Exata()}, passo parou: {parouMapa} | deitado: folga malha×chão {(pnc != null ? (pnc.FolgaDeitado * 1000f).ToString("0.0") : "-")} mm"); }
          L($"{t:0.00} === GOLPE {golpeN}: {cl} (reação {re}, vida {vida:0}) | sola no clipe (q10, malha assada) {(mp != null && mp.Count > 0 ? (mp.Min(v => v.y) * 1000f).ToString("0") : "-")} mm; jogador.y − chão {(j.transform.position.y - Chao(j.transform.position)) * 1000f:0} mm"); }
      }
      clipeAnt = noChao ? cl : (cl == "pose_kb_guarda" ? clipeAnt : cl);
      // cliques: 1º agora; 2º e 3º guardados durante o golpe (fila); 4º depois do fim, já na guarda
      double tt = t - tFase;
      // 24/11 (T23 novo5, CQ): 1º clique marcado pelo RELÓGIO DA REAÇÃO do morador (s de jogo desde o soco que derruba = tempo do clipe de queda +
      // espera deitado já gasta), não pelo relógio do editor nem pelo "ao lado do tronco": clica aos CLIQUE_S (r7–r15 clicaram a 2,11–2,26 s e o
      // morador ficou deitado; r17 a 2,59 s e levantou). Não espera o mapa: só registra se estava pronto. Jogador assentado há ≥ 0,45 s.
      var rr0 = npc.GetComponent<PipaVerse.ReacaoNpc>(); const double CLIQUE_S = 2.15;
      float esp0 = rr0 != null ? (float)typeof(PipaVerse.ReacaoNpc).GetField("espera", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(rr0) : 0f;
      float noChao0 = (float)typeof(PipaVerse.ReacaoNpc).GetField("NO_CHAO", BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue();
      double tq0 = rr0 != null && rr0.Clipe == "reacao_cair" ? rr0.Tempo + (esp0 > 0f ? noChao0 - esp0 : 0.0) : 99.0;   // 99 = já não está na queda
      if (cliques == 0 && (t < tFase - 0.15 || tq0 < CLIQUE_S)) return;
      if (cliques == 0) { Time.timeScale = 0.12f; L($"{t:0.00} assentado: sola de apoio × chão {(MenorY(ja, w => (w - ja.GetBoneTransform(HumanBodyBones.LeftFoot).position).sqrMagnitude < 0.04f) - Chao(j.transform.position)) * 1000f:0.0} mm; timeScale 0,12"); L($"{t:0.00} 1º clique aos {tq0:0.00} s de jogo desde o soco que derruba (alvo {CLIQUE_S:0.00}; espera deitado que resta {esp0:0.00} s; assentado há {t - tFase + 0.6:0.00} s; {1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f):0} qps){(tq0 > CLIQUE_S + 0.10 ? " — CLIQUE TARDIO: o morador pode levantar antes do impacto; a rodada NÃO vale como medida" : "")} | reação {re} | mapa do deitado no instante do clique: {(PipaVerse.CorpoLuta.MapaValido(an) ? "PRONTO" : "NÃO estava pronto no instante do clique (o 1º golpe sai pelo caminho 2, montando o mapa na hora: AVISAR)")}; preparo {Campo2("PreparoQuadros")} quadros, maior {Campo2("PreparoMsMax")} ms/quadro, {Campo2("Rebases")} troca(s) de referencial"); bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 1 -> {ok}"); }
      else if (cliques == 1 && golpeN == 1 && q > 4) { bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 2 (fila, durante {cl} q{q:0}) -> {ok}"); }
      else if (cliques == 2 && golpeN == 2 && q > 4) { bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 3 (fila, durante {cl} q{q:0}) -> {ok}"); }
      else if (cliques == 3 && golpeN == 3 && !noChao) { bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 4 (fora da fila, depois do fim) -> {ok}; clipe {(j.PoseCenaAtiva ? j.PoseClipe : "-")}; deitado={Caido(npc)} ({re})"); }
      if (noChao && q >= 5 && q <= 14) {
        PeCorpo(ja, an, out float gap, out float pen);
        var lf = ja.GetBoneTransform(HumanBodyBones.LeftFoot).position;
        float chJ = Chao(j.transform.position);
        float apoio = MenorY(ja, w => (w - lf).sqrMagnitude < 0.2f * 0.2f) - chJ;
        float npcY = MenorY(an, w => true) - Chao(an.GetBoneTransform(HumanBodyBones.Hips).position);
        float sola = pv.Count > 0 ? pv.Min(v => v.y) - chJ : float.NaN;
        L($"   {cl.Replace("pose_kb_", "")} q{q:0.0} [folga prevista pela malha {g.FolgaMalha * 1000f:0.0} mm] sola do chute {sola * 1000f:0} mm acima do chão | pé×corpo {(float.IsInfinity(gap) ? "-" : (gap * 1000f).ToString("0.0"))} mm, dentro {pen * 1000f:0.0} mm | sola apoio×chão {apoio * 1000f:0.0} mm | morador×chão {npcY * 1000f:0.0} mm | {re} vida {vida:0}");
        var k = golpeN; if (!porGolpe.TryGetValue(k, out var m0)) m0 = (float.PositiveInfinity, 0f, -1, 0f, 0f);
        if (q >= 7 && q <= 13) {
          if (gap < m0.gap) m0 = (gap, m0.pen, Mathf.RoundToInt(q), m0.apoio, m0.npcChao);
          m0.pen = Mathf.Max(m0.pen, pen); m0.apoio = Mathf.Abs(apoio) > Mathf.Abs(m0.apoio) ? apoio : m0.apoio; m0.npcChao = npcY;
          porGolpe[k] = m0;
        }
        if (q >= 8.5f && q < 11f) Foto($"golpe{golpeN}_{(cl == PipaVerse.Golpes.CHUTE_CHAO ? "chute" : "pisao")}_impacto");
        if (q >= 4.5f && q < 6.5f) Foto($"golpe{golpeN}_{(cl == PipaVerse.Golpes.CHUTE_CHAO ? "chute" : "pisao")}_armar");
      }
      if (golpeN >= 4 && !noChao && !feito.Contains("fimseq")) { feito.Add("fimseq"); tFase = t; L($"{t:0.00} sequência terminou: {string.Join(" → ", seq)}"); }
      if (feito.Contains("fimseq") && t - tFase > 0.6) { Foto("depois_guarda"); }
      if (feito.Contains("fimseq") && t - tFase > 1.2) { L($"{t:0.00} reação final: {re} vida {vida:0}; deitado={Caido(npc)}"); Resumo(); Fim(); return; }
    }
  }
  static void Resumo() {
    L("==== RESUMO " + tag);
    L("sequência: " + string.Join(" → ", seq));
    foreach (var kv in porGolpe.OrderBy(k => k.Key))
      L($"golpe {kv.Key} ({(kv.Key - 1 < seq.Count ? seq[kv.Key - 1] : "?")}): menor folga pé×corpo {kv.Value.gap * 1000f:0.0} mm (q{kv.Value.q}), pé dentro do corpo {kv.Value.pen * 1000f:0.0} mm, sola de apoio×chão (pior) {kv.Value.apoio * 1000f:0.0} mm, morador×chão {kv.Value.npcChao * 1000f:0.0} mm");
    L($"exceções {excecoes}, erros {erros}"); foreach (var e in excTxt) L("   " + e);
  }
  static void Gravar() { gravado = EditorApplication.timeSinceStartup; try { System.IO.File.WriteAllText(pasta + tag + "_log.txt", log.ToString()); System.IO.File.WriteAllText(pasta + "ultimo.txt", tag + " fase " + fase + " golpes " + seq.Count + " exc " + excecoes); } catch { } }
  static void Fim() { Time.timeScale = 1f; DialogoVolta(); SessionState.SetString("t23_vivo", ""); EditorApplication.update -= Tick; Application.logMessageReceived -= Msg; Gravar(); }
}
