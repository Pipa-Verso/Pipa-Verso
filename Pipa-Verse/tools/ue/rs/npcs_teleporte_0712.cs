// 07/12/2026 (sessão 0f182f76): teste do aparecimento DEPOIS DE UM TELEPORTE (sem gravar). "ir": Jogador.Teleportar (o mesmo de lojas,
// renascer, missões) para um lugar longe, e por 8 s, a cada quadro, conta os NPCs na tela a ≤60 m que APARECEM (sem corpo → com corpo),
// girando a câmera 45°/s. "ler": resultado.
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string K = "npcs_teleporte_0712";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@";
    if (arg.StartsWith("ler")) { var l = System.AppDomain.CurrentDomain.GetData(K) as List<string>; return l == null ? "nada" : string.Join("\n", l.Take(40)); }
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var jog = PipaVerse.Jogador.Atual; var cam = Camera.main; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var rig = j.GetType().GetField("rig", BF)?.GetValue(j); var yawF = rig?.GetType().GetField("yaw", BF);
    var alvos = new[] { new Vector3(371f, 0f, 49f), new Vector3(-33f, 0f, 233f), new Vector3(0f, 0f, -50f), new Vector3(775f, 0f, 36f) };
    var o = jog.transform.position; var dest = alvos.OrderByDescending(a => (a - o).sqrMagnitude).First();
    if (Physics.Raycast(dest + Vector3.up * 80f, Vector3.down, out var h, 160f, ~0, QueryTriggerInteraction.Ignore)) dest = h.point + Vector3.up * 0.05f;
    var log = new List<string>(); System.AppDomain.CurrentDomain.SetData(K, log);
    float d0 = Vector3.Distance(o, dest); jog.Teleportar(dest);
    float t0 = Time.time, yaw = 0f, tClara = -1f; int quadros = 0, apar = 0; var estado = new Dictionary<int, bool>();
    UnityEngine.Events.UnityAction cb = null;
    cb = () => {
      float t = Time.time - t0;
      if (t > 8f) { Application.onBeforeRender -= cb; log.Insert(0, $"FIM: teleporte de {d0:F0} m para {dest}; {quadros} quadros em 8 s; tela clara em {tClara:F2} s; aparecimentos na tela a ≤60 m com a tela clara = {apar}"); return; }
      // 07/12: com a tela escura do salto (JogoInteriores.SaltoComTela) só conta o que aparece com a tela CLARA: depois de DestinoPronto + 0,35 s de clarear, ou do limite de 3 s
      if (tClara < 0f && (PipaVerse.Avatares.NpcsGenies.DestinoPronto || t > 3f)) tClara = t + 0.35f;
      bool contar = tClara >= 0f && t >= tClara;
      quadros++; yaw += 45f * Mathf.Deg2Rad * Time.deltaTime; if (yawF != null) yawF.SetValue(rig, yaw);
      var olho = cam.transform.position;
      foreach (var pp in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
        if (pp == null || pp.Animator == null || pp.transform == jog.transform) continue;
        float d = Vector3.Distance(pp.transform.position, olho); if (d > 60f) continue;
        var v = cam.WorldToViewportPoint(pp.transform.position + Vector3.up); if (!(v.z > 0 && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f)) continue;
        bool vis = pp.gameObject.activeInHierarchy && pp.Animator.GetComponentsInChildren<SkinnedMeshRenderer>(false).Any(r => r.enabled && !r.forceRenderingOff);
        int id = pp.GetInstanceID();
        if (contar && estado.TryGetValue(id, out var antes) && !antes && vis) { apar++; if (log.Count < 40) log.Add($"t={t:F2} s {pp.name} d={d:F0} m APARECEU"); }
        estado[id] = vis;
      }
    };
    Application.onBeforeRender += cb;
    return $"teleporte de {d0:F0} m para {dest}";
  }
}
