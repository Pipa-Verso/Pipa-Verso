// 12/11 (a9): segura teclas escrevendo o estado no próprio passo do jogo (onBeforeUpdate, Dynamic) por N s. ARG "segundos Tecla[,Tecla]"
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script { const string ARG="0.3 Escape"; static double fim; static Key[] ks;
 public static string Run(){ var p=ARG.Split(' '); var ns=p[1].Split(','); ks=new Key[ns.Length]; for(int i=0;i<ns.Length;i++) ks[i]=(Key)System.Enum.Parse(typeof(Key),ns[i]);
  fim=EditorApplication.timeSinceStartup+float.Parse(p[0],System.Globalization.CultureInfo.InvariantCulture); InputSystem.onBeforeUpdate-=B; InputSystem.onBeforeUpdate+=B; return "segurando "+ARG; }
 static void B(){ var kb=Keyboard.current; if(kb==null) return; if(!Application.isPlaying||EditorApplication.timeSinceStartup>=fim){ InputSystem.onBeforeUpdate-=B; InputState.Change(kb,new KeyboardState(),InputUpdateType.Dynamic); return; }
  if(InputState.currentUpdateType==InputUpdateType.Dynamic) InputState.Change(kb,new KeyboardState(ks),InputUpdateType.Dynamic); } }
