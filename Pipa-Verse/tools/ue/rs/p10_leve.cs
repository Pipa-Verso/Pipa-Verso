// 24/11/2026 (P10): liga/desliga os interruptores de TESTE dos patches do P10 (tools/pedidos_2026-11-23/p10_memoria_play/aplicar.py)
// SEM gravar arquivo do jogo, cena, save nem PlayerPrefs. Vale só para esta sessão do editor. Tudo por reflexão: se o patch não
// está aplicado, o script diz "patch ausente" e não faz nada (por isso compila com ou sem os patches).
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/p10_leve.cs" "<raio>|<limpeza_s>|<diag>"
//     raio       m em volta do jogador para criar empinadores na entrada (patch B). 0 = desligado (jogo normal).
//                Fica em SessionState: chamar FORA do Play, ANTES de entrar; vale para os próximos Plays até "0" ou fechar o editor.
//     limpeza_s  StreamingSetores.LimpezaPorTempoS (patch A): 60 = padrão do patch, 0 = só por descargas (como antes). Só em Play.
//     diag       1 liga StreamingSetores.DiagCargaLonge (patch C): linha "[Setores] carga LONGE ..." no Editor.log. Só em Play
//                (para pegar a ENTRADA: chamar na Abertura, com o Play ligado, antes do "Continuar").
//   "ver" só mostra o estado. Exemplos: "150||" (antes do Play) ; "|0|" (Play: rodada ANTES do patch A) ; "||1" (diagnóstico).
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@";
  const BindingFlags F = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
  static System.Type Tipo(string nome) { foreach (var a in System.AppDomain.CurrentDomain.GetAssemblies()) { var t = a.GetType(nome); if (t != null) return t; } return null; }
  static string Campo(string tipo, string campo, object novo) {
    var t = Tipo(tipo); var f = t?.GetField(campo, F);
    if (f == null) return $"{campo}: patch ausente";
    if (novo != null) f.SetValue(null, novo);
    return $"{campo} = {f.GetValue(null)}";
  }
  /// <summary>Ponto de entrada do rs.sh.</summary>
  public static string Run() {
    var a = ARG.Split('|'); var ci = System.Globalization.CultureInfo.InvariantCulture; var sb = new System.Text.StringBuilder();
    bool ver = a[0] == "ver" || a[0].StartsWith("@");
    if (!ver && a[0].Length > 0 && float.TryParse(a[0], System.Globalization.NumberStyles.Float, ci, out float raio)) {
      if (EditorApplication.isPlaying) sb.Append("raio: ignorado dentro do Play (definir antes de entrar) | ");
      else { if (raio > 0f) SessionState.SetFloat("PipaVerse.TesteLeve.Raio", raio); else SessionState.EraseFloat("PipaVerse.TesteLeve.Raio"); }
    }
    sb.Append($"SessionState raio {SessionState.GetFloat("PipaVerse.TesteLeve.Raio", 0f).ToString(ci)} m | ");
    sb.Append(Campo("PipaVerse.Mundo.TesteLeve", "RaioCriacao", null)).Append(" | ").Append(Campo("PipaVerse.Mundo.TesteLeve", "Pulados", null)).Append(" | ");
    object limp = null, diag = null;
    if (!ver && EditorApplication.isPlaying) {
      if (a.Length > 1 && a[1].Length > 0 && float.TryParse(a[1], System.Globalization.NumberStyles.Float, ci, out float s)) limp = s;
      if (a.Length > 2 && a[2].Length > 0) diag = a[2] == "1";
    }
    sb.Append(Campo("PipaVerse.Mundo.StreamingSetores", "LimpezaPorTempoS", limp)).Append(" | ").Append(Campo("PipaVerse.Mundo.StreamingSetores", "Limpezas", null)).Append(" | ");
    sb.Append(Campo("PipaVerse.Mundo.StreamingSetores", "DiagCargaLonge", diag));
    return sb.ToString();
  }
}
