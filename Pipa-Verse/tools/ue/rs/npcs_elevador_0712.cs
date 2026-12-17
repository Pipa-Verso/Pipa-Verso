// 07/12/2026 (sessão 0f182f76): teste do ELEVADOR das torres (sem gravar). "ir": põe o jogador na cabine do térreo da 1ª torre.
// "viajar": chama a viagem (sobe ou desce) e por 16 s conta, a cada quadro, os escurecimentos de tela (Image "preto" do JogoInteriores
// passando de 0,5) e os NPCs na tela a ≤60 m que APARECEM com a tela clara. "ler": resultado.
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string K = "npcs_elevador_0712";
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@"; PipaVerse.Demo.EstadoDemo.SemGravar = true;
    if (arg == "ler") { var l = System.AppDomain.CurrentDomain.GetData(K) as List<string>; return l == null ? "nada" : string.Join("\n", l.Take(30)); }
    var el = Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsSortMode.None).OrderBy(e => e.torre).FirstOrDefault(); if (!el) return "sem elevador";
    var jog = PipaVerse.Jogador.Atual;
    var terreo = (PipaVerse.Centro.ElevadorTorre.Parada)el.GetType().GetField("terreo").GetValue(el);
    var topo = (PipaVerse.Centro.ElevadorTorre.Parada)el.GetType().GetField("topo").GetValue(el);
    if (arg == "ir") { jog.Teleportar(terreo.centro + Vector3.up * 0.02f); return $"{el.torre}: jogador na cabine do térreo {terreo.centro} (topo {topo.centro})"; }
    bool emCima = Vector3.Distance(jog.transform.position, topo.centro) < Vector3.Distance(jog.transform.position, terreo.centro);
    var de = emCima ? topo : terreo;
    el.GetType().GetMethod("Viajar", BF).Invoke(el, new object[] { de });
    var preto = Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(i => i.name == "preto" && i.transform.parent && i.transform.parent.name == "Escurecer");
    var cam = Camera.main; var log = new List<string>(); System.AppDomain.CurrentDomain.SetData(K, log);
    float t0 = Time.time; int escuros = 0, apar = 0; bool escuro = false; var estado = new Dictionary<int, bool>(); var y0 = jog.transform.position.y;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => {
      float t = Time.time - t0;
      float a = preto && preto.gameObject.activeInHierarchy ? preto.color.a : 0f;
      if (!escuro && a > 0.5f) { escuro = true; escuros++; log.Add($"t={t:F2} s tela escureceu"); } else if (escuro && a < 0.1f) { escuro = false; log.Add($"t={t:F2} s tela clareou"); }
      if (t > 16f) { Application.onBeforeRender -= cb; log.Insert(0, $"FIM: {(emCima ? "desceu" : "subiu")} de y={y0:F1} para y={jog.transform.position.y:F1}; escurecimentos {escuros}; aparecimentos na tela a ≤60 m com a tela clara = {apar}"); return; }
      var olho = cam.transform.position;
      foreach (var pp in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
        if (pp == null || pp.Animator == null || pp.transform == jog.transform) continue;
        float d = Vector3.Distance(pp.transform.position, olho); if (d > 60f) continue;
        var v = cam.WorldToViewportPoint(pp.transform.position + Vector3.up); if (!(v.z > 0 && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f)) continue;
        bool vis = pp.gameObject.activeInHierarchy && pp.Animator.GetComponentsInChildren<SkinnedMeshRenderer>(false).Any(r => r.enabled && !r.forceRenderingOff);
        int id = pp.GetInstanceID();
        if (a < 0.1f && estado.TryGetValue(id, out var antes) && !antes && vis) { apar++; log.Add($"t={t:F2} s {pp.name} d={d:F0} m APARECEU"); }
        estado[id] = vis;
      }
    };
    Application.onBeforeRender += cb;
    return $"{el.torre}: viagem {(emCima ? "descendo" : "subindo")} começou";
  }
}
