using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  var f = typeof(PipaVerse.AjustesCorteLinha).GetField("puxaoRitmoAcel"); var a = PipaVerse.AjustesCorteLinha.Atual;
  return $"compilando={EditorApplication.isCompiling} falhou={EditorUtility.scriptCompilationFailed} play={Application.isPlaying} ritmoAcel={a.puxaoRitmoAcel} max={a.puxaoRitmoAcelMax} recolher={a.velRecolherJogador} ritmoInst={(typeof(PipaVerse.Pipa).GetField("ritmoInst", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!=null)}"; } }
