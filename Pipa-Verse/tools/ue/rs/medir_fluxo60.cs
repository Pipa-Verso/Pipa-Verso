// 16/10/2026: inicia a medição de fluxo do trânsito (60 s) em Play — retorna na hora, o resultado sai em Logs/transito_fluxo_*.txt
public static class Script { public static string Run() {
  if (!UnityEngine.Application.isPlaying) return "fora do Play";
  if (PipaVerse.TrafegoCidade.Instancia == null) return "sem TrafegoCidade";
  PipaVerse.MedidorFluxoTransito.Iniciar(60f); return "medindo 60 s; carros=" + UnityEngine.Object.FindObjectsByType<PipaVerse.VeiculoRodas>(UnityEngine.FindObjectsSortMode.None).Length; } }
