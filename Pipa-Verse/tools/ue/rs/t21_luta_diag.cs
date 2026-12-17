// 19/11/2026 (T21 lutas): diagnóstico/prova da briga no Play (cidade por setores). @ARG@ = "<tag> [nome do NPC]".
// O jogador vai até um morador no chão de terra perto dele e bate (socos e chutes) por 32 s; quando o morador está no chão, chuta.
// Log 20 Hz: estados (CorpoAtivo, ReacaoNpc, RevideNpc, LutadorGTA), quadril × chão, menor vértice da malha × chão (sola), pés.
// Fotos (ScreenCapture) em production/qa/evidence/pedidos_2026-11-19/t21_lutas/<tag>_NN_<fase>.png.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  static string tag, alvoNome; static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t21_lutas/medidas/";
  static string fotosDir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-19/t21_lutas/";
  static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string meuId; static double t0, gravado, ultAmostra, ultBake, ultGolpe;
  static PipaVerse.Morador npc; static int fase, fotos, nGolpe; static float vidaAnt = -1; static string estAnt = "";
  static double tQuedaIni = -1, tChao = -1; static bool estavaEmPe = true; static float solaUlt = float.NaN; static List<float> solasEmPe = new List<float>(), solasRevide = new List<float>(), solasLevantou = new List<float>();
  static float distAntes = -1; static Dictionary<string, int> fotoFeita = new Dictionary<string, int>();
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var a = ARG.Split(' '); tag = a[0]; alvoNome = a.Length > 1 ? string.Join(" ", a.Skip(1)) : "";
    if (tag == "fim") { SessionState.SetString("t21_vivo", ""); return "fim pedido"; }
    if (tag == "ler") return System.IO.File.Exists(pasta + "ultimo.txt") ? System.IO.File.ReadAllText(pasta + "ultimo.txt") : "nada";
    meuId = System.Guid.NewGuid().ToString(); SessionState.SetString("t21_vivo", meuId);
    System.IO.Directory.CreateDirectory(pasta); System.IO.Directory.CreateDirectory(fotosDir);
    t0 = EditorApplication.timeSinceStartup; fase = 0; fotos = 0; nGolpe = 0; npc = null; vidaAnt = -1; estAnt = ""; tQuedaIni = -1; tChao = -1; estavaEmPe = true;
    log.Clear(); fotoFeita.Clear(); solasEmPe.Clear(); solasRevide.Clear(); solasLevantou.Clear(); ultGolpe = 0;
    Application.runInBackground = true; Time.timeScale = 1f;
    if (distAntes < 0) distAntes = PipaVerse.GTA4.ParametrosQueda.Padrao.desempenho.distanciaFisica;
    PipaVerse.GTA4.ParametrosQueda.Padrao.desempenho.distanciaFisica = tag.Contains("semcorpo") ? 0f : distAntes;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "t21 iniciado " + tag;
  }
  static void L(string s) { log.AppendLine(s); }
  static void Foto(string n) {
    if (fotoFeita.ContainsKey(n)) return; fotoFeita[n] = 1;
    var f = fotosDir + tag + "_" + (fotos++).ToString("00") + "_" + n + ".png"; ScreenCapture.CaptureScreenshot(f); L("   FOTO " + f);
  }
  static bool DeGente(Collider c) {
    if (c == null || c.isTrigger) return true;
    if (c.gameObject.layer == 13) return true;
    return c.GetComponentInParent<PipaVerse.Morador>() != null || c.GetComponentInParent<PipaVerse.Jogador>() != null || c.GetComponentInParent<Animator>() != null && c.GetComponentInParent<Animator>().isHuman;
  }
  static float Chao(Vector3 p, out string nome) {
    nome = "-";
    var hs = Physics.RaycastAll(p + Vector3.up * 1.6f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
    foreach (var h in hs) { if (DeGente(h.collider)) continue; nome = h.collider.name; return h.point.y; }
    return float.NaN;
  }
  // menor vértice das malhas visíveis do avatar (sola de pé; corpo quando deitado)
  static float MenorVertice(Animator an, out Vector3 onde) {
    onde = Vector3.zero; float m = float.PositiveInfinity; var mesh = new Mesh();
    foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!r.enabled || r.sharedMesh == null) continue;
      r.BakeMesh(mesh, true); var mt = r.transform.localToWorldMatrix; var vs = mesh.vertices;
      for (int i = 0; i < vs.Length; i += 2) { var w = mt.MultiplyPoint3x4(vs[i]); if (w.y < m) { m = w.y; onde = w; } }
    }
    Object.DestroyImmediate(mesh); return m;
  }
  static void Camera(PipaVerse.Jogador j, Vector3 alvo) {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var rig = jogo.GetType().GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig;
    var d = alvo - j.transform.position; d.y = 0;
    if (rig != null && d.sqrMagnitude > 0.01f) { var dn = d.normalized; var f = new Vector3(-dn.z, 0, dn.x); rig.yaw = Mathf.Atan2(f.x, -f.z); rig.distancia = 3.6f; rig.pitch = -0.22f; }
  }
  static string Estado(PipaVerse.Morador m, out bool caido, out float vida) {
    caido = false; vida = -1;
    var ca = m.GetComponentInChildren<PipaVerse.GTA4.CorpoAtivo>(); var re = m.GetComponent<PipaVerse.ReacaoNpc>(); var rv = m.GetComponent<PipaVerse.RevideNpc>();
    var lg = m.GetComponent<PipaVerse.GTA4.LutadorGTA>();
    if (lg != null && lg.Vida != null) vida = lg.Vida.Vida;
    if (ca != null && ca.NoChao) caido = true; if (re != null && re.Caido) caido = true;
    string s = "";
    s += ca != null ? $"corpo[{ca.Estado}/{ca.TarefaAtual} ocup={(ca.Ocupado ? 1 : 0)} acord={(ca.Acordado ? 1 : 0)}]" : "corpo[-]";
    s += re != null && re.Ativo ? $" reacao[{re.Clipe}]" : " reacao[-]";
    s += rv != null && rv.Ativo ? $" revide[{rv.Estado} {rv.PoseClipe}]" : " revide[-]";
    s += lg != null ? $" luta[{lg.Estado}]" : " luta[-]";
    var cer = m.GetComponent<PipaVerse.GTA4.CerebroNpc>(); if (cer != null) s += " cerebro[" + (cer.GetType().GetProperty("Estado", BF)?.GetValue(cer) ?? cer.GetType().GetField("estado", BF)?.GetValue(cer) ?? "?") + "]";
    return s;
  }
  static void Tick() {
    if (SessionState.GetString("t21_vivo", "") != meuId) { EditorApplication.update -= Tick; Gravar(); return; }
    if (!EditorApplication.isPlaying) { L("SAIU DO PLAY"); Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (EditorApplication.timeSinceStartup - gravado > 2) Gravar();
    Cursor.lockState = CursorLockMode.Locked;   // sem o cartão "Clique para jogar" nas fotos
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var g = j.GetComponent<PipaVerse.Golpes>(); if (g == null) return;
    if (fase == 0) {
      if (t < 1.5) return;
      var cands = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)
        .Where(m => PipaVerse.CorpoLuta.Anim(m) != null && !m.NoBanco && m.GetComponent<PipaVerse.VarredorPraca>() == null && m.gameObject.activeInHierarchy)
        .OrderBy(m => (m.transform.position - j.transform.position).sqrMagnitude).ToList();
      if (alvoNome != "") { var n = cands.FirstOrDefault(m => m.name.ToLower().Contains(alvoNome.ToLower())); if (n != null) npc = n; }
      if (npc == null) npc = cands.FirstOrDefault(m => Mathf.Abs(m.transform.position.y - j.transform.position.y) < 0.6f && (m.transform.position - j.transform.position).magnitude < 80f);
      if (npc == null) { L("sem morador perto: " + string.Join(", ", cands.Take(5).Select(c => c.name + " " + (c.transform.position - j.transform.position).magnitude.ToString("0")))); Fim(); return; }
      var f = npc.transform.forward; f.y = 0; f.Normalize(); bool longe = (npc.transform.position - j.transform.position).magnitude > 30f;
      j.Teleportar(npc.transform.position + f * 1.3f); j.facing = PipaVerse.Tri.YawDe(-f);
      L($"NPC {npc.name} em {npc.transform.position:F2}; jogador {j.transform.position:F2}; anim {PipaVerse.CorpoLuta.Anim(npc).name}");
      L($"fixedDeltaTime {Time.fixedDeltaTime} maxDelta {Time.maximumDeltaTime} timeScale {Time.timeScale}");
      fase = 1; ultGolpe = t + (longe ? 14.0 : 1.2); t0 -= 0; if (longe) L("longe: espera 14 s o setor carregar"); return;
    }
    if (npc == null) { L("npc sumiu"); Fim(); return; }
    var an = PipaVerse.CorpoLuta.Anim(npc);
    Camera(j, npc.transform.position);
    var d = npc.transform.position - j.transform.position; d.y = 0;
    string est = Estado(npc, out bool caido, out float vida);
    // golpes do jogador
    if (t > 48) { L("FIM do tempo"); Resumo(); Fim(); return; }
    if (t > ultGolpe && fase == 1) {
      bool podeBater = !g.Apanhando;
      if (podeBater) {
        // jogador persegue: longe de 1,7 m → anda até 1,2 m (como o jogador indo atrás)
        if (d.magnitude > 1.7f && d.magnitude < 25f && (!g.Ativo || !j.PoseCenaAtiva || j.PoseClipe == "pose_kb_guarda")) { j.Teleportar(npc.transform.position - d.normalized * 1.2f); j.facing = PipaVerse.Tri.YawDe(d); }
        else if (d.sqrMagnitude > 0.01f && !g.Ativo) j.facing = PipaVerse.Tri.YawDe(d);
        bool chute = caido || (nGolpe % 5 == 4);
        bool ok = chute ? g.Chutar() : g.Bater();
        L($"{t:0.00} GOLPE {nGolpe} {(chute ? "chute" : "soco")}{(caido ? " (NPC NO CHÃO)" : "")} -> {ok} dist {d.magnitude:0.00} clipe {(j.PoseCenaAtiva ? j.PoseClipe : "-")}");
        nGolpe++; ultGolpe = t + (caido ? 0.9 : (nGolpe % 4 == 0 ? 3.0 : 0.42));   // combo de 4 e uma pausa: o morador tem tempo de revidar
      }
    }
    if (j.PoseCenaAtiva && j.PoseClipe == "pose_kb_chute_chao" && an != null) {
      int qq = Mathf.FloorToInt(j.PoseQuadro);
      if (qq >= 6 && qq <= 12 && !fotoFeita.ContainsKey("dbg" + nGolpe + "_" + qq)) { fotoFeita["dbg" + nGolpe + "_" + qq] = 1;
        var op = g.GetType().GetField("ossoPonta", BF).GetValue(g) as Transform; bool tp = (bool)g.GetType().GetField("temPonta", BF).GetValue(g);
        var al = g.GetType().GetField("alvo", BF).GetValue(g) as PipaVerse.Morador; var pl = (Vector3)g.GetType().GetField("pontaLocal", BF).GetValue(g);
        var og = (Vector3)g.GetType().GetField("origem", BF).GetValue(g); var rt = (Quaternion)g.GetType().GetField("rot", BF).GetValue(g);
        var hp = an.GetBoneTransform(HumanBodyBones.Hips).position; var nk = an.GetBoneTransform(HumanBodyBones.Neck).position;
        var prev = og + rt * pl;
        bool c1 = PipaVerse.CorpoLuta.Contato(prev, an, npc.transform.position, out _, out _); bool c2 = op != null && PipaVerse.CorpoLuta.Contato(op.position, an, npc.transform.position, out _, out _);
        L($"   CHAO q{qq} alvo={(al != null ? al.name : "-")} temPonta={tp} osso={(op != null ? op.name + " " + op.position.ToString("F2") : "-")} prevista={prev:F2} quadrilNPC={hp:F2} pescoco={nk:F2} contato prev/osso={c1}/{c2}");
        if (qq >= 8 && qq <= 10) Foto("chute_chao_impacto"); }
    }
    // amostra 20 Hz
    if (EditorApplication.timeSinceStartup - ultAmostra >= 0.05 && an != null) {
      ultAmostra = EditorApplication.timeSinceStartup;
      var hips = an.GetBoneTransform(HumanBodyBones.Hips);
      float ch = Chao(hips.position, out string chN);
      float hq = hips.position.y - ch, hr = npc.transform.position.y - ch;
      float pe = Mathf.Min(an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, an.GetBoneTransform(HumanBodyBones.RightFoot).position.y) - ch;
      string sola = "";
      if (EditorApplication.timeSinceStartup - ultBake > 0.2) {
        ultBake = EditorApplication.timeSinceStartup; float mv = MenorVertice(an, out var ondeV); float chV = Chao(ondeV, out _);
        solaUlt = mv - chV; sola = $" malha-chão {solaUlt * 100f:0.0} cm";
        if (!caido && hq > 0.55f && est.Contains("reacao[-]") && !est.Contains("Caido")) solasEmPe.Add(solaUlt);
        if (!caido && est.Contains("reacao[-]") && (est.Contains("revide[2") || est.Contains("revide[3"))) solasRevide.Add(solaUlt);
        if (tChao > 0 && !caido && est.Contains("reacao[-]")) solasLevantou.Add(solaUlt);
      }
      string jog = $"{(j.congelado ? "CONGELADO " : "")}jog[{(j.PoseCenaAtiva ? j.PoseClipe + " q" + j.PoseQuadro.ToString("0") : "livre")}{(g.Apanhando ? " APANHANDO" : "")}]";
      L($"{t:0.00} quadril {hq:0.00} raiz {hr:0.00} pé(osso) {pe:0.00}{sola} vida {vida:0} chão {chN} | {est} | {jog} dist {d.magnitude:0.00}");
      // eventos
      if (vida >= 0 && vidaAnt >= 0 && vida < vidaAnt - 0.01f) L($"{t:0.00} >>> ACERTOU: vida {vidaAnt:0} -> {vida:0} {(caido ? "(no chão)" : "")}");
      if (vida >= 0) vidaAnt = vida;
      bool emPe = hq > 0.55f;
      if (estavaEmPe && (est.Contains("reacao_cair") || est.Contains("Cambale") || est.Contains("Caindo") || est.Contains("Caido") || est.Contains("QuedaAlta")) && tQuedaIni < 0) { tQuedaIni = t; L($"{t:0.00} >>> QUEDA começou"); Foto("queda_comeca"); }
      if (tQuedaIni > 0 && tChao < 0 && hq < 0.35f) { tChao = t; L($"{t:0.00} >>> NO CHÃO: tempo até cair {tChao - tQuedaIni:0.00} s"); Foto("no_chao"); }
      if (tChao > 0 && emPe && !estavaEmPe) { L($"{t:0.00} >>> DE PÉ de novo (quadril {hq:0.00}) malha-chão {solaUlt * 100f:0.0} cm"); Foto("levantou"); }
      if (!emPe && estavaEmPe && tChao > 0) { }
      estavaEmPe = emPe;
      if (est != estAnt) { L($"{t:0.00} ### {est}"); estAnt = est; }
      if (est.Contains("reacao[reacao_cambalear]")) Foto("cambaleia");
      if (est.Contains("reacao[reacao_levantar]") || est.Contains("Levant")) Foto("levantando");
      if (est.Contains("revide[2")) Foto("npc_bate");
      if (g.Apanhando) Foto("jogador_apanha");
      if (caido && j.PoseCenaAtiva && j.PoseClipe != null && j.PoseClipe.Contains("circular|teep|joelhada|chao".Split('|')[0])) Foto("chute_no_chao");
      if (caido && j.PoseCenaAtiva) Foto("chute_no_chao_" + j.PoseClipe);
    }
  }
  static void Resumo() {
    L("==== RESUMO " + tag);
    L($"tempo até cair: {(tChao > 0 ? (tChao - tQuedaIni).ToString("0.00") + " s" : "não caiu")}");
    if (solasRevide.Count > 0) L($"malha-chão nos golpes/guarda do NPC: min {solasRevide.Min() * 100f:0.0} máx {solasRevide.Max() * 100f:0.0} média {solasRevide.Average() * 100f:0.0} cm (n={solasRevide.Count})");
    if (solasLevantou.Count > 0) L($"malha-chão depois de levantar (em pé): min {solasLevantou.Min() * 100f:0.0} máx {solasLevantou.Max() * 100f:0.0} média {solasLevantou.Average() * 100f:0.0} cm (n={solasLevantou.Count})");
    if (solasEmPe.Count > 0) L($"malha-chão em pé (sem reação): min {solasEmPe.Min() * 100f:0.0} máx {solasEmPe.Max() * 100f:0.0} média {solasEmPe.Average() * 100f:0.0} cm (n={solasEmPe.Count})");
  }
  static void Gravar() { gravado = EditorApplication.timeSinceStartup; try { System.IO.File.WriteAllText(pasta + tag + "_log.txt", log.ToString()); System.IO.File.WriteAllText(pasta + "ultimo.txt", tag + " fase " + fase + " linhas " + log.Length); } catch { } }
  static void Fim() { if (distAntes >= 0) PipaVerse.GTA4.ParametrosQueda.Padrao.desempenho.distanciaFisica = distAntes; SessionState.SetString("t21_vivo", ""); EditorApplication.update -= Tick; Gravar(); }
}
