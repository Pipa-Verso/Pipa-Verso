// T2: desce da bike/skate e solta o jogador preso (congelado/poseFixa) — só para continuar os testes
public static class Script { public static string Run() { if (!UnityEngine.Application.isPlaying) return "fora do Play";
  var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var sk = j.GetComponent<PipaVerse.Skate>(); if (sk && sk.Ativo) sk.Desmontar(); var pd = j.GetComponent<PipaVerse.Pedalar>(); if (pd && pd.Ativo) pd.Desmontar();
  j.congelado = false; j.poseFixa = null; return "solto"; } }
