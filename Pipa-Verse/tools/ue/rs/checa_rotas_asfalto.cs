// confere se cada ponto das rotas (e 1 m para cada lado: largura de um carro) cai sobre o asfalto da Laje Nova
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  Physics.SyncTransforms();
  var J = JObject.Parse(System.IO.File.ReadAllText("Assets/PipaVerse/Resources/Trafego/rotas_laje_nova.json"));
  var s = new System.Text.StringBuilder();
  foreach (var r in (JArray)J["rotas"]) {
    var p = ((JArray)r["p"]).Select(x => (float)x).ToArray(); int n = p.Length / 3; var fora = new Dictionary<string, int>(); var ex = new List<string>();
    for (int i = 0; i < n; i++) {
      var q = new Vector3(p[3 * i], p[3 * i + 1], p[3 * i + 2]);
      var a = i > 0 ? new Vector3(p[3 * i - 3], 0, p[3 * i - 1]) : new Vector3(p[3], 0, p[5]); var d = (new Vector3(q.x, 0, q.z) - a).normalized; if (i == 0) d = -d;
      var dir = new Vector3(d.z, 0, -d.x);
      foreach (var off in new[] { -1f, 0f, 1f }) {
        var o = q + dir * off + Vector3.up * 3f;
        string nome = Physics.Raycast(o, Vector3.down, out var h, 8f, ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12)), QueryTriggerInteraction.Ignore) ? h.collider.name : "nada";
        if (!nome.StartsWith("Asfalto") && !nome.StartsWith("Sinaliz") && !nome.StartsWith("Bueiro")) { fora[nome] = fora.TryGetValue(nome, out var c) ? c + 1 : 1; if (ex.Count < 4) ex.Add($"{nome}@({q.x:F1},{q.z:F1})"); }
      }
    }
    s.Append($"{r["nome"]}: {n} pontos; fora do asfalto: {string.Join(", ", fora.Select(kv => kv.Key + "=" + kv.Value))} ex: {string.Join(" ", ex)}\n");
  }
  return s.ToString(); } }
