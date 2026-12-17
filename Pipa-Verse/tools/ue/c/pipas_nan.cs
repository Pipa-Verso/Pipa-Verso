var m = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); var BF = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance;
var mi = typeof(PipaVerse.Jogo).GetField("missao", BF).GetValue(m); var lista = (System.Collections.IList)mi.GetType().GetField("praca_", BF).GetValue(mi);
var sb = new System.Text.StringBuilder(); int n = 0;
foreach (var e in lista) { var t = e.GetType(); var k = (PipaVerse.Pipa)t.GetField("kite").GetValue(e); var p = k.position;
  bool ruim = float.IsNaN(p.x) || float.IsInfinity(p.y) || float.IsNaN(p.y);
  if (ruim) { n++; if (n <= 6) sb.Append($"[{t.GetField("nome").GetValue(e)} estado {k.state} parada {t.GetField("parada").GetValue(e)} correndo {t.GetField("correndo").GetValue(e)} grupo {t.GetField("grupo").GetValue(e)} embolada {k.Embolada} linha {k.lineLength:F1}] "); } }
var pj = (PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa", BF).GetValue(m);
return "pipas NaN " + n + " de " + lista.Count + " | jogador: " + pj.state + " " + pj.position + " | " + sb;
