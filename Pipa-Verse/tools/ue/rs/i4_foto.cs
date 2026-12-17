// 11/11/2026 agente item4: foto com a CÂMERA DO JOGO (CameraRig.retrato, sem câmera extra) do morador sentado na cadeira.
// Pedido em tools/ue/rs/i4_foto.txt (uma linha): nome_morador_trecho;indice;angulo_graus(0 = de frente);dist_m;altura_alvo_m;arquivo
// Primeira chamada põe a câmera (retrato) e devolve; a segunda (com "tirar" no fim da linha) grava o PNG; "soltar" volta a câmera.
using UnityEngine; using System.IO; using System.Linq; using System.Globalization; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var ci = CultureInfo.InvariantCulture; var l = File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/i4_foto.txt").Trim(); var a = l.Split(';');
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(j);
  if (a[0] == "soltar") { rig.retrato = null; return "câmera solta"; }
  var ms = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(m => m.name.Contains(a[0]) && m.props.Any(p => p != null && p.prop == "banquinho")).OrderBy(m => m.transform.position.x).ToArray();
  int idx = int.Parse(a[1]); if (idx >= ms.Length) return "não achou (" + ms.Length + ")";
  var mo = ms[idx]; float ang = float.Parse(a[2], ci), dist = float.Parse(a[3], ci), alt = float.Parse(a[4], ci);
  var frente = Quaternion.Euler(0, ang, 0) * mo.transform.forward; frente.y = 0; frente.Normalize();
  var alvo = mo.transform.position + Vector3.up * alt;
  rig.retrato = (alvo, frente, dist);
  if (a.Length > 6 && a[6] == "tirar") { var dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/npc-cadeira-2026-11-11/"; Directory.CreateDirectory(dir); ScreenCapture.CaptureScreenshot(dir + a[5] + ".png"); return "foto " + a[5] + " de " + mo.name + " " + mo.transform.position.ToString("F2"); }
  return "câmera em " + mo.name + " " + mo.transform.position.ToString("F2") + " (" + ms.Length + " com cadeira)";
} }
