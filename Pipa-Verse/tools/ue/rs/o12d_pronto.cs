// o12d: SÓ LÊ — a tela de carregamento ainda está aberta?
using UnityEngine; public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var t = Object.FindFirstObjectByType<PipaVerse.Demo.TelaCarregando>(); return "aberta=" + (t != null && t.Aberta) + $" fps~{1f/Mathf.Max(0.001f,Time.smoothDeltaTime):F0}"; } }
