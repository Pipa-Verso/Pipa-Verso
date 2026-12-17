// 12/11 (a9): corrida de verdade pelo caminho do teclado — Shift + A apertados no Input System (Entrada lê kb.isPressed), por @ARG@ s
using UnityEngine; using UnityEditor; using System.Reflection; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script { const string ARG="@ARG@"; static double fim; static string tecla="A"; static InputSettings.EditorInputBehaviorInPlayMode antes; static InputSettings.BackgroundBehavior bg; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
  t.GetField("everLocked",F)?.SetValue(j,true); Cursor.lockState=CursorLockMode.Locked;
  var p=ARG.Split(' '); float s=float.Parse(p[0],System.Globalization.CultureInfo.InvariantCulture); tecla=p.Length>1?p[1]:"shift";
  var ss=InputSystem.settings; antes=ss.editorInputBehaviorInPlayMode; bg=ss.backgroundBehavior; ss.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; ss.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus; fim=EditorApplication.timeSinceStartup+s; EditorApplication.update-=Q; EditorApplication.update+=Q; Q();
  return "teclas "+tecla+" por "+s+" s; "+Estado(j,t); }
 static string Estado(PipaVerse.Jogo j, System.Type t){ var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j); var en=t.GetField("entrada",F).GetValue(j); var ac=en.GetType().GetField("acoes").GetValue(en);
  return $"speed={jog.speed:F2} andar={jog.andar:F2} run={ac.GetType().GetField("run").GetValue(ac)} kbShift={(Keyboard.current!=null&&Keyboard.current.leftShiftKey.isPressed)} andando={t.GetField("dicaCorrerAndando",F)?.GetValue(j)} correndo={t.GetField("dicaCorrerCorrendo",F)?.GetValue(j)} aprendida={t.GetField("dicaCorrerAprendida",F)?.GetValue(j)} dica={t.GetProperty("DicaAtual",F)?.GetValue(j)}"; }
 static void Q(){ var kb=Keyboard.current; if(kb==null) return;
  bool fimJa=!Application.isPlaying || EditorApplication.timeSinceStartup>=fim;
  if(fimJa){ EditorApplication.update-=Q; InputState.Change(kb,new KeyboardState(),InputUpdateType.Dynamic); InputSystem.settings.editorInputBehaviorInPlayMode=antes; InputSystem.settings.backgroundBehavior=bg; return; }
  var st = tecla=="shift" ? new KeyboardState(Key.LeftShift, Key.A) : new KeyboardState(Key.Z);
  if(tecla=="z"){ InputState.Change(kb.zKey, 1f, InputUpdateType.Dynamic); return; } InputState.Change(kb, st, InputUpdateType.Dynamic); } }
