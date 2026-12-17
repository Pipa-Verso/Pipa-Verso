// 26/11/2026 (ANDAR_NPCS): muda SÓ NESTE PLAY a distância "Medio" do LodPersonagens (padrão 90 m), para medir a que distância o custo de avaliar a pose
// todo quadro de quem anda na tela some. x = "<metros>". Sair do Play devolve o valor do jogo. Não grava nada.
using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "x";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var t = typeof(PipaVerse.Personagem).Assembly.GetTypes().FirstOrDefault(x => x.Name == "LodPersonagens"); if (t == null) return "sem o tipo LodPersonagens";
    var o = Object.FindFirstObjectByType(t); if (o == null) return "sem a instância do LodPersonagens";
    var f = t.GetField("Medio", BindingFlags.Public | BindingFlags.Instance); if (f == null) return "sem o campo Medio";
    float antes = (float)f.GetValue(o); f.SetValue(o, float.Parse(ARG, System.Globalization.CultureInfo.InvariantCulture));
    return "LodPersonagens.Medio " + antes + " -> " + f.GetValue(o) + " m (só neste Play)";
  }
}
