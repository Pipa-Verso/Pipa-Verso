// 07/12/2026 (sessão 0f182f76): teste do PISCA-PISCA com o jogador ANDANDO (sem gravar). "ir": leva o jogador por uma rota
// (Vila → Laje Nova, depois uma volta na Praça do Vento), 20 m por segundo, girando a câmera 30° a cada passo; a cada quadro conta,
// para cada NPC NA TELA a ≤60 m, as trocas de "desenhado" (algum SkinnedMeshRenderer ligado, ativo e não forçado off) e de ativo.
// "ler": devolve o total de trocas e quem apareceu/sumiu à vista.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string K = "npcs_pisca_andando_0712";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@";
    if (arg == "ler") {
      var log = System.AppDomain.CurrentDomain.GetData(K) as List<string>; if (log == null) return "nada gravado";
      return string.Join("\n", log.Take(60));
    }
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var jog = PipaVerse.Jogador.Atual; var cam = Camera.main; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var rig = j.GetType().GetField("rig", BF)?.GetValue(j); var yawF = rig?.GetType().GetField("yaw", BF);
    var rota = new List<Vector3>();
    void Trecho(Vector3 a, Vector3 b) { int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 20f)); for (int i = 0; i <= n; i++) rota.Add(Vector3.Lerp(a, b, i / (float)n)); }
    Trecho(new Vector3(0f, 0f, -50f), new Vector3(-10f, 0f, 120f)); Trecho(new Vector3(-10f, 0f, 120f), new Vector3(-33f, 0f, 233f));
    for (int i = 0; i < 12; i++) { float a = i * 30f * Mathf.Deg2Rad; rota.Add(new Vector3(778f + 40f * Mathf.Cos(a), 0f, 44f + 40f * Mathf.Sin(a))); }
    var log2 = new List<string>(); var estado = new Dictionary<int, bool>(); var motivo = new Dictionary<int, string>(); int trocas = 0, quadros = 0, passo = -1; float tPasso = -1f, yaw = 0f;
    System.AppDomain.CurrentDomain.SetData(K, log2);
    UnityEngine.Events.UnityAction cb = null;
    cb = () => {
      if (jog == null || cam == null) { Application.onBeforeRender -= cb; return; }
      if (Time.time - tPasso >= 1f) {
        passo++; tPasso = Time.time;
        if (passo >= rota.Count) { Application.onBeforeRender -= cb; log2.Insert(0, $"FIM: {quadros} quadros, {rota.Count} pontos da rota, trocas à vista (≤60 m, na tela) = {trocas}"); return; }
        var p = rota[passo]; if (Physics.Raycast(p + Vector3.up * 60f, Vector3.down, out var h, 120f, ~0, QueryTriggerInteraction.Ignore)) p = h.point + Vector3.up * 0.05f;
        var cc = jog.GetComponent<CharacterController>(); if (cc) cc.enabled = false; jog.transform.position = p; if (cc) cc.enabled = true;
        yaw += 30f * Mathf.Deg2Rad; if (yawF != null) yawF.SetValue(rig, yaw);
        estado.Clear();   // ponto novo: o estado anterior não conta como troca (teleporte)
      }
      quadros++;
      var olho = cam.transform.position;
      foreach (var pp in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
        if (pp == null || pp.Animator == null || pp.transform == jog.transform) continue;
        var pos = pp.transform.position; float d = Vector3.Distance(pos, olho); if (d > 60f) continue;
        var v = cam.WorldToViewportPoint(pos + Vector3.up); bool naTela = v.z > 0 && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f;
        if (!naTela) continue;
        bool vis = pp.gameObject.activeInHierarchy && pp.Animator.GetComponentsInChildren<SkinnedMeshRenderer>(false).Any(r => r.enabled && !r.forceRenderingOff);
        int id = pp.GetInstanceID();
        if (!vis) { var av = pp.GetComponent("AvatarJogador"); var smr = pp.Animator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
          var pr = av != null ? av.GetType().GetProperty("Pronto")?.GetValue(av) : null; var rz = av != null ? av.GetType().GetProperty("Raiz")?.GetValue(av) : null;
          motivo[id] = $"ativo={pp.gameObject.activeInHierarchy} montado(Pronto)={pr} raiz={(rz != null)} smr={smr.Length} ligados={smr.Count(r => r.enabled)} forceOff={smr.Count(r => r.forceRenderingOff)}"; }
        if (estado.TryGetValue(id, out var antes) && antes != vis) { trocas++; if (log2.Count < 80) log2.Add($"passo {passo} t={Time.time:F2} {pp.name} d={d:F0} m {(vis ? "APARECEU" : "SUMIU")} anim={pp.Animacao} | antes: {(motivo.TryGetValue(id, out var mo) ? mo : "?")}"); }
        estado[id] = vis;
      }
    };
    Application.onBeforeRender += cb;
    return $"rota de {rota.Count} pontos (~{rota.Count} s) começou";
  }
}
