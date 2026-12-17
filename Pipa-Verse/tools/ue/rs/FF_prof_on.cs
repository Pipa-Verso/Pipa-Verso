// FF (05/11/2026): grava o Profiler (sem deep) com buffer grande, para pegar o quadro da ativação da cidade
public static class Script { public static string Run() {
  var t = System.Type.GetType("UnityEditor.Profiling.ProfilerUserSettings, UnityEditor");
  string fc = "?";
  if (t != null) { var p = t.GetProperty("frameCount", System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
    if (p != null) { p.SetValue(null, 2000); fc = p.GetValue(null).ToString(); } }
  UnityEditorInternal.ProfilerDriver.ClearAllFrames();
  UnityEditorInternal.ProfilerDriver.deepProfiling = false;
  UnityEngine.Profiling.Profiler.enabled = true; UnityEditorInternal.ProfilerDriver.enabled = true;
  return "gravando, frames=" + fc; } }
