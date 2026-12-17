// o12k: no Play, por que cada porta do json não virou lugar (chão / desnível / NavMesh / caminho bloqueado)
using UnityEngine; using UnityEngine.AI; using System.Collections.Generic; using System.Text;
public static class Script {
  [System.Serializable] class P { public string nome; public Vector3 p; public Vector3 f; }
  [System.Serializable] class PS { public P[] portas; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var lc = PipaVerse.LugaresCidade.Instancia; var tem = new HashSet<string>(); foreach (var l in lc.lugares) tem.Add(l.nome);
    var js = new PS(); var lst = new List<P>(); var ci = System.Globalization.CultureInfo.InvariantCulture;
    foreach (System.Text.RegularExpressions.Match mm in System.Text.RegularExpressions.Regex.Matches(Resources.Load<TextAsset>("portas_casas_vila").text,
      "\"nome\":\"([^\"]+)\",\"p\":[{]\"x\":([-0-9.]+),\"y\":([-0-9.]+),\"z\":([-0-9.]+)[}],\"f\":[{]\"x\":([-0-9.]+),\"y\":([-0-9.]+),\"z\":([-0-9.]+)"))
    { float G(int i) => float.Parse(mm.Groups[i].Value, ci); lst.Add(new P { nome = mm.Groups[1].Value, p = new Vector3(G(2), G(3), G(4)), f = new Vector3(G(5), G(6), G(7)) }); }
    js.portas = lst.ToArray();
    var mot = new Dictionary<string, int>(); var ex = new StringBuilder(); int mask = PipaVerse.Tri.MascaraCenario;
    foreach (var pm in js.portas) {
      if (tem.Contains(pm.nome)) continue; string m;
      var d = pm.f; d.y = 0; d.Normalize(); var fora0 = pm.p + d * 0.9f;
      float chao = Physics.Raycast(fora0 + Vector3.up * 1.8f, Vector3.down, out var h, 4.2f, mask, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
      string quem = float.IsNaN(chao) ? "-" : h.collider.name;
      if (float.IsNaN(chao)) m = "sem chão";
      else if (Mathf.Abs(chao - pm.p.y) > 0.6f) m = "desnível";
      else { var fora = new Vector3(fora0.x, chao, fora0.z);
        bool nm = NavMesh.SamplePosition(fora, out var nh, 0.35f, NavMesh.AllAreas); bool nm2 = NavMesh.SamplePosition(fora, out var nh2, 1.5f, NavMesh.AllAreas);
        bool nm3 = NavMesh.SamplePosition(fora, out var nh3, 12f, NavMesh.AllAreas); if (!nm) m = nm2 ? $"NavMesh a {(nh2.position - fora).magnitude:F2} m" : (nm3 ? $"sem NavMesh 1,5 m (mais perto a {(nh3.position - fora).magnitude:F1} m)" : "sem NavMesh 12 m");
        else { var cs = Physics.OverlapCapsule(nh.position + Vector3.up * 0.4f, nh.position + Vector3.up * 1.6f, 0.25f, mask, QueryTriggerInteraction.Ignore);
          m = cs.Length > 0 ? "bloqueado por " + cs[0].name : "?"; } }
      string k = m.StartsWith("NavMesh a") ? "NavMesh perto mas > 0,35 m" : m.StartsWith("sem NavMesh 1,5") ? "sem NavMesh 1,5 m (há a <12 m)" : m;
      mot[k] = (mot.TryGetValue(k, out var c) ? c : 0) + 1;
      if (ex.Length < 2500) ex.Append($"{pm.nome} p={pm.p:F1} chão={chao:F2}({quem}) -> {m}\n");
    }
    var sb = new StringBuilder(); foreach (var kv in mot) sb.Append(kv.Key).Append(": ").Append(kv.Value).Append(" | ");
    return sb + "\n" + ex;
  }
}
