// T2: fecha o diálogo que a missão abriu durante o teste (Play de teste, sem gravar)
public static class Script { public static string Run() { if (!UnityEngine.Application.isPlaying) return "fora do Play";
  var d = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); if (d == null) return "sem dialogo"; bool a = d.Ativo; d.Cancelar(); return $"ativo={a} → {d.Ativo}"; } }
