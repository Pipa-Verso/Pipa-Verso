// 17/10/2026 (lojas_rodas): em Play, entra direto na cidade só em memória (método da pipa-verse-65, sem campanha): EntrarNoJogo,
// fecha o menu, sem o cartão "clique para jogar" e esconde a tela de carregamento. O save é copiado antes e devolvido depois.
using System.Reflection; using UnityEngine;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    typeof(PipaVerse.Jogo).GetMethod("EntrarNoJogo", F).Invoke(j, null);
    var menu = G(j, "menu"); menu.GetType().GetMethod("Mostrar").Invoke(menu, new object[] { false, false, false });
    typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true);
    var tc = Object.FindFirstObjectByType<PipaVerse.Demo.TelaCarregando>(); if (tc && tc.Aberta) ((Component)G(tc, "raiz")).gameObject.SetActive(false);
    return "na cidade";
  }
}
