// 18/11/2026 (T2): aperta F (0,3 s) e registra, a cada tick, acoes.kiteToggle/kiteHeld, F do teclado, Digitando e o estado da pipa
using UnityEngine; using UnityEditor; using System.Reflection; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
 static double t0; static System.Text.StringBuilder sb = new System.Text.StringBuilder(); static string ult = "";
 public static string Run() { if (ARG() == "ler") return sb.ToString(); sb.Clear(); ult = ""; t0 = EditorApplication.timeSinceStartup; InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B; EditorApplication.update -= Q; EditorApplication.update += Q; return "sonda"; }
 static string ARG() => "@ARG@";
 static void B() { var kb = Keyboard.current; double t = EditorApplication.timeSinceStartup - t0; if (t > 0.5) { if (InputState.currentUpdateType != InputUpdateType.Dynamic) return; InputSystem.onBeforeUpdate -= B; InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); return; }
   if (t > 0.2 && InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, new KeyboardState(Key.F), InputUpdateType.Dynamic); }
 static void Q() { double t = EditorApplication.timeSinceStartup - t0; if (t > 3 || !Application.isPlaying) { EditorApplication.update -= Q; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t2_pipa_jogabilidade/medidas/sonda.txt", sb.ToString()); return; }
   var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var en = typeof(PipaVerse.Jogo).GetField("entrada", F).GetValue(j); var ac = en.GetType().GetField("acoes", F).GetValue(en);
   var pj = (PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa", F).GetValue(j);
   string s = $"q{Time.frameCount} toggle={ac.GetType().GetField("kiteToggle").GetValue(ac)} held={ac.GetType().GetField("kiteHeld").GetValue(ac)} F={Keyboard.current.fKey.isPressed} dig={PipaVerse.Entrada.Digitando} pipa={pj.state}";
   if (s.Substring(s.IndexOf(' ')) != ult) { sb.AppendLine($"{t:F2} {s}"); ult = s.Substring(s.IndexOf(' ')); } } }
