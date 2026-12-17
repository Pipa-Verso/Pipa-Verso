// T11_icones_mapa 3ª entrega: só LEITURA — posições (Unity x,z) dos marcadores de runtime (lojas/pista dos Pontos, missões)
using UnityEngine; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static Vector3 PontoDe(JArray a) { float x = (float)a[0], z = (float)a[a.Count - 1]; return new Vector3(x, 0, z); }
  public static string Run() {
    string s = "";
    var pts = GameObject.Find("Pontos");
    if (pts != null) foreach (Transform t in pts.transform) {
      string id = t.name; bool bikes = id.StartsWith("loja_bikes_"), sk = id.StartsWith("loja_skate_"), pista = id.StartsWith("pista_skate_");
      if (!bikes && !sk && !pista) continue;
      s += $"R {id} {(pista ? "lazer" : "loja")} {t.position.x:F2} {t.position.z:F2}\n";
    }
    var ph = new Dictionary<string, Vector3>();
    foreach (var kv in JObject.Parse(Resources.Load<TextAsset>("Historia/pontos").text)) if (kv.Value is JArray pa) ph[kv.Key] = PontoDe(pa);
    foreach (JObject mk in (JArray)JObject.Parse(Resources.Load<TextAsset>("Historia/marcadores").text)["marcadores"]) {
      var req = mk["requer"].ToString(); string tipo = (string)mk["tipo"];
      if (!(req.Contains("cap02") || tipo == "secundaria")) continue;
      var onde = mk["pos"] ?? mk["ponto"]; Vector3 pos;
      if (onde is JArray oa) pos = PontoDe(oa); else if (onde != null && ph.TryGetValue((string)onde, out var pp)) pos = pp; else continue;
      s += $"M {(string)mk["id"]} {tipo} {pos.x:F2} {pos.z:F2}\n";
    }
    return s;
  }
}
