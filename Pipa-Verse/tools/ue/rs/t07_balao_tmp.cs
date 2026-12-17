// T7 12/12: no Play, lista os balões de fala abertos (dono: texto). ARG "esconder": tira da frente o cartão "Clique para jogar"
// (aviso de mouse da HUD, editor sem foco) só para a foto do balão; nada é gravado.
using System.Collections; using System.Reflection; using UnityEngine; using UnityEngine.UI;
public static class Script { const string ARG = "listar"; public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  string r = "";
  if (ARG == "esconder") foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if (t.name == "start" && t.Find("card") != null) { t.gameObject.SetActive(false); r += "cartão escondido; "; }
  var tb = typeof(PipaVerse.UI.BalaoCartoon); var fl = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static;
  var dic = (IDictionary)tb.GetField("balaoDe", fl).GetValue(null); int n = 0;
  foreach (DictionaryEntry e in dic) { var b = e.Value as PipaVerse.UI.BalaoCartoon; var dono = e.Key as Transform; if (b == null || dono == null) continue;
    float fim = (float)tb.GetField("fim", fl).GetValue(b); var tx = (Text)tb.GetField("texto", fl).GetValue(b);
    if (fim > Time.time && b.isActiveAndEnabled) { n++; r += $"[{dono.name}: {tx?.text?.Replace("\"", "")}] "; } }
  return $"balões abertos {n}: {r}"; } }
