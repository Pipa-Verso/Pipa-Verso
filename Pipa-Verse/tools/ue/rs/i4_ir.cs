// 11/11/2026 item4: leva o jogador para perto do morador com cadeira (i4_ir.txt: trecho_nome;indice;dist_m;angulo)
using UnityEngine; using System.Linq; using System.IO; using System.Globalization;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var a = File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/i4_ir.txt").Trim().Split(';'); var ci = CultureInfo.InvariantCulture;
  var ms = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(m => m.name.Contains(a[0]) && m.props.Any(p => p != null && p.prop == "banquinho")).OrderBy(m => m.transform.position.x).ToArray();
  var mo = ms[int.Parse(a[1])]; var f = Quaternion.Euler(0, float.Parse(a[3], ci), 0) * mo.transform.forward; f.y = 0; f.Normalize();
  var alvo = mo.transform.position + f * float.Parse(a[2], ci);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
  var r = mi.Invoke(j, new object[] { new Vector3(alvo.x, a.Length > 4 ? float.NaN : mo.transform.position.y, alvo.z) }); return mo.name + " em " + mo.transform.position.ToString("F2") + " jogador " + r; } }
