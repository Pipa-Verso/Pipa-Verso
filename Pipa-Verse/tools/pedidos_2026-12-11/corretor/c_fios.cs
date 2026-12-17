using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Reflection; using PipaVerse;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var jog = (Jogador)typeof(Jogo).GetField("jogador", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(j);
  var arr = (System.Array)typeof(ObstaculosPipa).GetField("trechos", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
  if (arr == null) return "trechos null; TrechosFio=" + ObstaculosPipa.TrechosFio;
  var tt = arr.GetType().GetElementType(); var fa = tt.GetField("a"); var fb = tt.GetField("b"); var fp = tt.GetField("poste");
  int nf = 0; float md = 1e9f; Vector3 mc = default; foreach (var o in arr) { if ((bool)fp.GetValue(o)) continue; nf++; var c = ((Vector3)fa.GetValue(o) + (Vector3)fb.GetValue(o)) * 0.5f; float d = Vector3.Distance(c, jog.Posicao); if (d < md) { md = d; mc = c; } }
  bool nav = NavMesh.SamplePosition(new Vector3(mc.x, 0, mc.z), out var h, 8f, NavMesh.AllAreas);
  return $"trechos {arr.Length} fios {nf}; mais perto {md:F1} m em {mc:F1}; nav={nav}"; } }
