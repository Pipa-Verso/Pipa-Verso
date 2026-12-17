// T11 (29/10/2026): Play de teste — põe SÓ EM MEMÓRIA (nada de save) os marcadores de missão de um jogador no Cap. 3
// (3.1–3.3 e secundárias, de Resources/Historia/marcadores.json), pelo mesmo GpsMapa.MarcadorMissao do jogo, e abre o mapa grande no zoom 1.
using UnityEngine; using System.Collections.Generic; using Newtonsoft.Json.Linq; using PipaVerse.UI;
public static class Script {
  static Vector3 PontoDe(JArray a) { float x = (float)a[0], z = (float)a[a.Count - 1]; return new Vector3(x, a.Count >= 3 ? (float)a[1] : 0f, z); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var gps = Object.FindFirstObjectByType<GpsMapa>();
    var ph = new Dictionary<string, Vector3>();
    foreach (var kv in JObject.Parse(Resources.Load<TextAsset>("Historia/pontos").text)) if (kv.Value is JArray pa) ph[kv.Key] = PontoDe(pa);
    int n = 0; string letras = "";
    foreach (JObject mk in (JArray)JObject.Parse(Resources.Load<TextAsset>("Historia/marcadores").text)["marcadores"]) {
      var req = mk["requer"].ToString(); string tipo = (string)mk["tipo"];
      if (!(req.Contains("cap02") || tipo == "secundaria")) continue;
      var onde = mk["pos"] ?? mk["ponto"]; Vector3 pos;
      if (onde is JArray oa) pos = PontoDe(oa); else if (onde != null && ph.TryGetValue((string)onde, out var pp)) pos = pp; else continue;
      gps.MarcadorMissao((string)mk["id"], (string)mk["titulo"], tipo, pos, (string)mk["letra"]); n++; letras += (string)mk["letra"];
    }
    gps.Abrir(true); if (gps.Zoom != 1f) gps.ZoomNoCentro(1f / gps.Zoom);
    return $"{n} marcadores de missão em memória ({letras}); mapa aberto zoom={gps.Zoom:F2}";
  }
}
