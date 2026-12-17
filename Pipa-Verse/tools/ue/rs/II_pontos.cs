// 05/11/2026 agente II — só leitura, fora do Play: escolhe os pontos das fotos antes/depois (Praça, Parque, Vila frentes de pedra,
// Quadras T07, Quadras com casa .glb) e grava II_objetos/foto_lista.txt: "<nome> <x> <y> <z> <direção graus> <pitch>" (jogador a
// 7 m do alvo, olhando para ele). Mesmos pontos antes e depois.
using UnityEngine; using UnityEngine.SceneManagement; using System.Linq; using System.Text; using System.Globalization;
public static class Script {
  public static string Run() {
    var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder();
    var cena = SceneManager.GetSceneByName("ReeloCity"); var raiz = cena.GetRootGameObjects().First(g => g.name == "ReeloCityBairros").transform;
    void Ponto(string nome, Transform alvo, float dist) {
      if (!alvo) { sb.AppendLine("# sem alvo " + nome); return; }
      var rs = alvo.GetComponentsInChildren<Renderer>(); var b = rs.Length > 0 ? rs[0].bounds : new Bounds(alvo.position, Vector3.one); foreach (var r in rs) b.Encapsulate(r.bounds);
      // lado aberto: a direção (de 8) com menos obstáculos entre o jogador e o alvo
      float melhor = -1; float ang = 0;
      for (int k = 0; k < 8; k++) { float a = k * 45f; var f = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0, -Mathf.Cos(a * Mathf.Deg2Rad));
        var p = b.center - f * (dist + b.extents.magnitude * 0.5f); p.y = b.min.y + 1.2f;
        float livre = Physics.Linecast(p, b.center, ~0, QueryTriggerInteraction.Ignore) ? 0 : 1; if (!Physics.CheckSphere(p, 0.5f, ~0, QueryTriggerInteraction.Ignore)) livre += 0.5f;
        if (livre > melhor) { melhor = livre; ang = a; } }
      var fr = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, -Mathf.Cos(ang * Mathf.Deg2Rad));
      var pos = b.center - fr * (dist + b.extents.magnitude * 0.5f); pos.y = b.min.y;
      sb.AppendLine($"{nome} {pos.x.ToString("F2", ci)} {pos.y.ToString("F2", ci)} {pos.z.ToString("F2", ci)} {ang.ToString("F0", ci)} 0.05");
    }
    Transform Primeiro(string caminho, System.Func<Transform, bool> f) { var t = raiz.Find(caminho); if (!t) return null; var l = t.GetComponentsInChildren<Transform>(true).Where(f).ToList(); return l.Count == 0 ? null : l[l.Count / 2]; }
    Ponto("praca_arbustos", Primeiro("Bairro_Praca", t => t.name.StartsWith("Arbusto_") && t.parent && t.parent.name == "Bairro_Praca"), 6f);
    Ponto("praca_longe", Primeiro("Bairro_Praca", t => t.name.StartsWith("Arbusto_") && t.parent && t.parent.name == "Bairro_Praca"), 28f);
    Ponto("praca_vincas", Primeiro("Bairro_Praca", t => t.name.StartsWith("Vinca") && t.parent && t.parent.name == "Bairro_Praca"), 5f);
    Ponto("parque_arbustos", Primeiro("Bairro_Parque", t => t.name.StartsWith("Arbusto") && t.parent && t.parent.name == "Bairro_Parque"), 6f);
    Ponto("vila_frentes_pedra", Primeiro("Bairro_Vila/Vila_FrentesPedra", t => t.name == "Planta_monstera"), 6f);
    Ponto("vila_frentes_pedra2", Primeiro("Bairro_Vila/Vila_FrentesPedra", t => t.name == "Planta_strelitzia"), 6f);
    Ponto("quadras_t07", Primeiro("CasasNovas/Quadras_T07", t => t.parent && t.parent.name == "Quadras_T07"), 9f);
    Ponto("quadras_glb", Primeiro("CasasNovas/Quadras", t => t.parent && t.parent.name == "Quadras" && t.name.Contains("Vila_Casa")), 9f);
    Ponto("praca_casa_glb", Primeiro("CasasNovas/Praca", t => t.parent && t.parent.name == "Praca"), 9f);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/II_objetos/foto_lista.txt", sb.ToString());
    return sb.ToString();
  }
}
