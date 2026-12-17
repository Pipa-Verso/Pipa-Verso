// T7 (20/10/2026): só leitura. Altura do chão do lado de FORA da calçada nova (saida/pontos_sonda.json: x, z, topo da calçada):
// raio de cima para baixo começando 2,5 m acima da calçada; vale o 1º acerto em superfície de chão (normal para cima), ignorando a
// rua nova (LN_RuaCurva_*), carros, moradores, gatilhos e postes/fios. Grava saida/alturas_sonda.json {"x,z": y | null}.
using UnityEngine; using UnityEditor; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script {
  static bool Ignora(Collider c) { string cam = c.name; for (var p = c.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    return cam.Contains("LN_RuaCurva") || cam.StartsWith("TrafegoCidade") || cam.Contains("Moradores") || cam.Contains("Poste") || cam.Contains("Fios") || cam.Contains("Arvore") || cam.Contains("Arbusto") || cam.Contains("Guarda_corpos") || cam.Contains("Placas"); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/saida/";
    var P = JArray.Parse(System.IO.File.ReadAllText(D + "pontos_sonda.json")); var o = new JObject(); int ok = 0, nada = 0;
    foreach (JArray q in P) { float x = (float)q[0], z = (float)q[1], topo = (float)q[2]; var chave = x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "," + z.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
      var hits = Physics.RaycastAll(new Vector3(x, topo + 2.5f, z), Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
      var h0 = hits.FirstOrDefault(h => !Ignora(h.collider) && h.normal.y > 0.5f);
      if (h0.collider != null) { o[chave] = h0.point.y; ok++; } else { o[chave] = null; nada++; } }
    System.IO.File.WriteAllText(D + "alturas_sonda.json", o.ToString(Newtonsoft.Json.Formatting.None));
    return $"ok {ok}, sem chão {nada}";
  }
}
