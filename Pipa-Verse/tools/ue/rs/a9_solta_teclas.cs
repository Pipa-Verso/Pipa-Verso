using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script { static int n; public static string Run(){ n=0; InputSystem.onBeforeUpdate-=B; InputSystem.onBeforeUpdate+=B; return "soltando"; }
 static void B(){ if(InputState.currentUpdateType!=InputUpdateType.Dynamic) return; InputState.Change(Keyboard.current,new KeyboardState(),InputUpdateType.Dynamic); if(++n>=5) InputSystem.onBeforeUpdate-=B; } }
