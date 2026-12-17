// 29/10/2026 — T12 (refazer): Digo e NPCs × porta do Hall, NO PLAY. ARG:
//  digo_fora            — Configura o Digo (como o SeguirDigo da missão faz) e põe na calçada do alpendre (770; 98,6)
//  digo_ir_dentro       — manda o Digo andar (NavMesh) para dentro do Hall sem o E; mede 12 s: cruzou z=101,6 entre as portas?
//  npc_ir_dentro        — o mesmo com um pedestre de verdade (NavMeshAgent de um morador com NavegacaoNpc), posto na calçada
//  caminho              — NavMesh.CalculatePath de fora (770; 98,6) para dentro (770; 110): estado e cantos
//  missao14             — roda o SeguirDigo REAL da missão (Jogo.SeguirDigo) para o ponto do Hall, com o Digo a ~24 m e o jogador na porta
//  resultado            — última medição (também em APROVACAO_29-10/t29_log.txt)
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq; using UnityEngine.AI;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/t29_log.txt";
  static object G(object o, string n) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); t = t.BaseType; } return null; }
  static void Log(string s) { System.IO.File.AppendAllText(LOG, $"[{System.DateTime.Now:HH:mm:ss} t={Time.time:F1}] {s}\n"); }
  static PipaVerse.Jogo J => Object.FindFirstObjectByType<PipaVerse.Jogo>();
  static PipaVerse.Demo.PersonagemMovel Digo { get { var m = G(J, "missao"); return m != null ? (PipaVerse.Demo.PersonagemMovel)G(m, "digo") : null; } }
  static Vector3 NoNav(Vector3 p) => NavMesh.SamplePosition(p, out var h, 3f, NavMesh.AllAreas) ? h.position : p;
  static NavMeshAgent ag; static Transform quem; static double tFim; static float zMax; static bool cruzou; static Vector3 p0; static string nomeTeste;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var d = Digo;
    switch (ARG) {
      case "digo_fora": { if (d == null) return "sem Digo"; d.gameObject.SetActive(true); d.Configurar(); d.travaAnim = false;
        var p = NoNav(new Vector3(770f, 0.3f, 98.6f)); if (d.agente.isOnNavMesh) d.agente.Warp(p); else d.transform.position = p;
        return $"Digo em {d.transform.position.ToString("F2")} naNavMesh={d.agente.isOnNavMesh}"; }
      case "digo_ir_dentro": { if (d == null || d.agente == null) return "Digo sem agente (rode digo_fora)"; d.Ir(new Vector3(770f, 0.3f, 110f), 3f);
        Medir(d.agente, d.transform, "Digo"); return "Digo indo para dentro (12 s)"; }
      case "npc_ir_dentro": {
        var nav = Object.FindObjectsByType<PipaVerse.NavegacaoNpc>(FindObjectsSortMode.None).Select(n => n.GetComponent<NavMeshAgent>()).Where(a => a != null && a.isOnNavMesh && a.gameObject.activeInHierarchy)
          .OrderBy(a => Vector3.Distance(a.transform.position, new Vector3(770f, 0.3f, 98f))).FirstOrDefault();
        if (nav == null) return "nenhum pedestre com NavMeshAgent";
        var nn = nav.GetComponent<PipaVerse.NavegacaoNpc>(); typeof(PipaVerse.NavegacaoNpc).GetMethod("Suspender", F)?.Invoke(nn, new object[] { true }); nn.enabled = false;
        var ag2 = nav.GetComponent<PipaVerse.AgendaNpc>(); if (ag2 != null) ag2.enabled = false;
        nav.enabled = true; nav.Warp(NoNav(new Vector3(767f, 0.3f, 98.6f))); nav.isStopped = false; nav.speed = 1.4f; nav.SetDestination(new Vector3(767f, 0.3f, 110f));
        Medir(nav, nav.transform, "pedestre '" + nav.name + "'"); return "pedestre " + nav.name + " indo para dentro (12 s)"; }
      case "caminho": {
        var path = new NavMeshPath(); var a = NoNav(new Vector3(770f, 0.3f, 98.6f)); var b = NoNav(new Vector3(770f, 0.3f, 110f));
        bool ok = NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path);
        float len = 0; for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
        bool pelaPorta = false; for (int i = 1; i < path.corners.Length; i++) { var p = path.corners[i - 1]; var q = path.corners[i]; if ((p.z - 101.6f) * (q.z - 101.6f) < 0) { float t = (101.6f - p.z) / (q.z - p.z); float x = Mathf.Lerp(p.x, q.x, t); if (x > 765.5f && x < 774.5f) pelaPorta = true; } }
        var s = $"caminho NavMesh fora(770;98,6)→dentro(770;110): calculou={ok} status={path.status} cantos={path.corners.Length} comprimento={len:F1} m · passa pelas portas (z=101,6, x 765,5–774,5)? {pelaPorta} · cantos: " + string.Join(" ", path.corners.Select(c => $"({c.x:F1};{c.z:F1})"));
        Log(s); return s; }
      case "missao14": {
        if (d == null) return "sem Digo"; var j = J; d.gameObject.SetActive(true); d.Configurar();
        var longe = NoNav(new Vector3(770f, 0.3f, 76f)); if (d.agente.isOnNavMesh) d.agente.Warp(longe); else d.transform.position = longe;
        var jog = (PipaVerse.Jogador)G(j, "jogador"); jog.Teleportar(new Vector3(770f, 0.33f, 99.6f));
        var alvo = new Vector3(780.4f, 0.32f, 120.6f);
        var m = typeof(PipaVerse.Jogo).GetMethod("SeguirDigo", F);
        var it = (System.Collections.IEnumerator)m.Invoke(j, new object[] { alvo, "Entre no Hall com o Digo", (System.Action)(() => Log("missão 1.4 (SeguirDigo real): ok() chamado — Digo chegou ao ponto do Hall com o jogador perto")) });
        j.StartCoroutine(it);
        return $"SeguirDigo real iniciado; Digo a {Vector3.Distance(d.transform.position, jog.Posicao):F1} m do jogador; seguirDigoDestino={G(j, "seguirDigoDestino")}"; }
    }
    return "ARG?";
  }
  static void Medir(NavMeshAgent a, Transform t, string nome) { ag = a; quem = t; p0 = t.position; zMax = t.position.z; cruzou = false; nomeTeste = nome; tFim = EditorApplication.timeSinceStartup + 12;
    EditorApplication.update -= Passo; EditorApplication.update += Passo; }
  static void Passo() {
    if (!Application.isPlaying || quem == null) { EditorApplication.update -= Passo; return; }
    var p = quem.position; zMax = Mathf.Max(zMax, p.z); if (p.z > 101.6f && p.x > 765.5f && p.x < 774.5f && p.y < 3f) cruzou = true;
    if (EditorApplication.timeSinceStartup < tFim) return;
    EditorApplication.update -= Passo;
    Log($"{nomeTeste} mandado para DENTRO do Hall sem o E: saiu de {p0.ToString("F2")}, em 12 s parou em {p.ToString("F2")} · maior z={zMax:F2} (porta em z 101,51–101,69) · atravessou a porta={cruzou} · caminho do agente: {ag.pathStatus} · restante {ag.remainingDistance:F1} m");
  }
}
