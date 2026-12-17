// T3 CORRETOR: escreve o código no campo da janela aberta (InputField ativo) e aperta o "Entrar" ao lado.
using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run(){ if(!Application.isPlaying) return "fora do Play";
  foreach(var f in Object.FindObjectsByType<InputField>(FindObjectsSortMode.None)){ if(!f.isActiveAndEnabled) continue; f.text="@ARG@";
   foreach(var b in f.transform.parent.GetComponentsInChildren<Button>()){ foreach(var t in b.GetComponentsInChildren<Text>()) if(t.text=="Entrar"){ b.onClick.Invoke(); return "codigo @ARG@ enviado ("+f.transform.parent.name+")"; } }
   return "campo achado sem botao: "+f.transform.parent.name; }
  return "sem campo"; } }
