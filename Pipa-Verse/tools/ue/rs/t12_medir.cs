// [20/10/2026] T12 — medição por raios do final da rua (só leitura): pista/calçada/guia, obstáculos na pegada, gabarito vertical 4,5 m
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent&&t.parent.name!="ReeloCityBairros"){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms();
    var E = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T12/eixo12.json"));
    var pts = E["pts"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray(); var ys = E["y"].Select(v => (float)v).ToArray();
    var cont = new Dictionary<string,int>(); var outros = new Dictionary<string,string>(); var tetos = new Dictionary<string,string>();
    float dyMax = 0, guiaMin = 9, guiaMax = 0; int nPista = 0, nCal = 0; var larg = new List<float>();
    for (int i = 2; i < pts.Length - 2; i += 2) {
      var t = (pts[i+1]-pts[i-1]).normalized; var n = new Vector2(-t.y, t.x); float esq = 0, dir = 0;
      for (float o = -5.4f; o <= 5.41f; o += 0.2f) {
        var q = pts[i] + n*o; var org = new Vector3(q.x, ys[i] + 30f, q.y);
        var hits = Physics.RaycastAll(org, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray();
        if (hits.Length == 0) { cont["NADA"] = cont.GetValueOrDefault("NADA") + 1; continue; }
        var h0 = hits.FirstOrDefault(h => h.point.y < ys[i] + 1.0f); // primeira superfície perto da rua
        foreach (var h in hits) if (h.point.y > ys[i] + 0.35f && h.point.y < ys[i] + 4.5f) { var k = P(h.collider.transform); tetos[k] = $"s={i*0.5f:F1} t={o:F1} y={h.point.y:F2}"; }
        if (h0.collider == null) continue; var nome = P(h0.collider.transform); cont[nome] = cont.GetValueOrDefault(nome) + 1;
        bool pista = Mathf.Abs(o) < 3.45f;
        if (pista) { if (nome.EndsWith("Asfalto_Rampa_Direita")) { nPista++; dyMax = Mathf.Max(dyMax, Mathf.Abs(h0.point.y - ys[i])); if (o < 0) esq = Mathf.Min(esq, o); else dir = Mathf.Max(dir, o); } else outros[nome] = $"s={i*0.5f:F1} t={o:F1} y={h0.point.y:F2}"; }
        else if (Mathf.Abs(o) > 3.6f) { if (nome.EndsWith("Calcada_Rampa_Direita")) { nCal++; var g = h0.point.y - ys[i]; guiaMin = Mathf.Min(guiaMin, g); guiaMax = Mathf.Max(guiaMax, g); } }
      }
    }
    var sb = new System.Text.StringBuilder();
    sb.Append($"pista: {nPista} raios no asfalto novo, |y - perfil| máx {dyMax*100:F1} cm\ncalçada: {nCal} raios, altura sobre o eixo {guiaMin:F3}..{guiaMax:F3} m\n");
    sb.Append("primeira superfície por objeto: " + string.Join("; ", cont.OrderByDescending(k => k.Value).Select(k => k.Key + "=" + k.Value)) + "\n");
    sb.Append("NA PISTA, outra coisa: " + (outros.Count == 0 ? "nenhuma" : string.Join("; ", outros.Select(k => k.Key + " " + k.Value))) + "\n");
    sb.Append("ACIMA da rua até 4,5 m (gabarito): " + (tetos.Count == 0 ? "nada" : string.Join("; ", tetos.Select(k => k.Key + " " + k.Value))) + "\n");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T12/medicao.txt", sb.ToString());
    return sb.ToString();
  }
}
