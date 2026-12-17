// 16/10/2026: inicia a medição de fluxo do trânsito de 5 min em Play (por cruzamento/rotatória); resultado em Logs/transito_fluxo_*.txt
public static class Script { public static string Run() {
  if (!UnityEngine.Application.isPlaying) return "fora do Play";
  if (PipaVerse.TrafegoCidade.Instancia == null) return "sem TrafegoCidade";
  PipaVerse.MedidorFluxoTransito.Iniciar(300f); return "medindo 300 s; hora do jogo " + PipaVerse.CicloDiaNoite.Hora.ToString("0.0"); } }
