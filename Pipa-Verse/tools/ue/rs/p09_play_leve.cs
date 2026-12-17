// P09 (24/11): cópia de tools/pedidos_2026-11-22/t26_pipa_parede/b20/t26_play_leve.cs com a lista de componentes por ARG.
// 24/11/2026 (T26 b20) — PLAY LEVE PARA TESTE DE FÍSICA (proposta; NUNCA RODOU). Só vale para a sessão de Play em que é chamado:
// não grava arquivo do jogo, cena, save nem PlayerPrefs; sair do Play devolve tudo. NÃO é para o Play do Eduardo.
// Rodar em Play, DEPOIS de entrar na cidade (db_entrar_cidade devolveu jogo=True) e ANTES do teste:
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b20/t26_play_leve.cs" 30
// O que faz (com arquivo:linha do jogo):
//  1. StreamingSetores.Nivel = 0 (Scripts/Mundo/StreamingSetores.cs:56; precedente: tools/ue/rs/nevoa_prova.cs:40). Com isso o anel
//     PERTO no campo de visão cai de 60 para 50 m (:35), o MÉDIO de 150 para 110 m (:37) e NÃO há anel LONGE (:43 SemLonge).
//     NÃO muda: a célula do jogador + 8 vizinhas (:75 Anel = célula de 50 m) e o médio em volta de 80 m (:47 MEDIO_VOLTA, constante).
//     O JogoDemo.Qualidade repõe o nível quando a qualidade é aplicada de novo (Scripts/JogoDemo.cs:293): chamar este script depois.
//  2. Desliga (enabled = false) os componentes de multidão e trânsito listados em DESLIGAR, para não criarem mais nada. O que eles já
//     criaram NÃO é destruído (a memória já ocupada por eles só volta saindo do Play).
// Escreve em b20/play_leve_saida.txt o que mudou e a memória do processo antes; medir o efeito com t26_memoria_play.cs antes e depois.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/medidas/play_leve.txt";
  /// <summary>Nomes de classe (MonoBehaviour) desligados. Tirar um nome daqui = ele continua ligado.</summary>
  static readonly string[] DESLIGAR = "@ARG@".Split(new[] { (char)44 }, System.StringSplitOptions.RemoveEmptyEntries);   // P09: setor de PESSOAS = só TrafegoCidade; setor só de bichos = os três

  /// <summary>Ponto de entrada do rs.sh.</summary>
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    if (Object.FindFirstObjectByType<PipaVerse.Jogo>() == null) return "ERRO: ainda sem o Jogo da cidade (entrar na cidade antes)";
    var sb = new System.Text.StringBuilder();
    int antes = PipaVerse.Mundo.StreamingSetores.Nivel; PipaVerse.Mundo.StreamingSetores.Nivel = 0;
    sb.AppendLine($"{System.DateTime.Now:dd/MM/yyyy HH:mm:ss} PLAY LEVE: nível do streaming {antes} -> {PipaVerse.Mundo.StreamingSetores.Nivel}; sem anel longe {PipaVerse.Mundo.StreamingSetores.SemLonge}; visão {PipaVerse.Mundo.StreamingSetores.Visao:0} m; médio {PipaVerse.Mundo.StreamingSetores.Medio:0} m; reservado pelo Unity {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024L * 1024L)} MB");
    int n = 0;
    foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) {
      if (mb == null || !mb.enabled || !DESLIGAR.Contains(mb.GetType().Name)) continue;
      mb.enabled = false; n++; sb.AppendLine($"  desligado {mb.GetType().FullName} em {mb.name}");
    }
    sb.AppendLine($"  componentes desligados: {n}");
    System.IO.File.AppendAllText(SAIDA, sb.ToString());
    return sb.ToString().Replace("\n", " | ").Replace("\r", "");
  }
}
