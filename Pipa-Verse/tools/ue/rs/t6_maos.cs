using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { static readonly BindingFlags BF=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); j.StartCoroutine(C(j)); return "ok"; }
 static IEnumerator C(PipaVerse.Jogo j){ var rig=typeof(PipaVerse.Jogo).GetField("rig",BF).GetValue(j); var jog=PipaVerse.Jogador.Atual;
  var P="D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18/t6_mouse_quarto/";
  float[] off={0f,-1.05f,1.05f};
  for(int k=0;k<3;k++){ rig.GetType().GetField("yaw").SetValue(rig, jog.facing+off[k]); rig.GetType().GetField("pitch").SetValue(rig,-0.6f);
   for(int i=0;i<10;i++) yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(P+"maos_semfala_"+k+".png"); yield return null; }
  var dlg=(PipaVerse.Demo.Dialogo)typeof(PipaVerse.Jogo).GetField("dialogo",BF).GetValue(j);
  dlg.Falar(null, PipaVerse.Demo.Dialogo.F("", "Teste T6: olhar em volta na fala."));
  for(int k=0;k<3;k++){ rig.GetType().GetField("yaw").SetValue(rig, jog.facing+off[k]); rig.GetType().GetField("pitch").SetValue(rig,-0.6f);
   for(int i=0;i<10;i++) yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(P+"maos_comfala_"+k+".png"); yield return null; }
  dlg.TesteAvancar(); dlg.TesteAvancar(); } }
