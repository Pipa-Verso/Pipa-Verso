using UnityEngine; using System.Reflection;
// 19/10/2026: confere o acabamento das peças na pipa empinada (só em memória): aplica nível 4 na armação e 3 no cabresto e lê a cor
// que ficou nas varetas e na linha da pipa do jogador; volta para o nível do equipamento depois.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var pipa = (PipaVerse.Pipa)jogo.GetType().GetField("pipa", F).GetValue(jogo);
    var mesh = (Transform)pipa.GetType().GetField("kiteMesh", F).GetValue(pipa);
    pipa.AcabamentoPecas(4, 3);
    var b = new MaterialPropertyBlock(); string s = "";
    foreach (var r in mesh.GetComponentsInChildren<Renderer>(true)) {
      if (!r.name.StartsWith("Varetas") && !r.name.StartsWith("Linha")) continue;
      r.GetPropertyBlock(b, 0); s += $"{r.transform.parent.name}/{r.name}: {b.GetColor("_BaseColor")} metal {b.GetFloat("_Metallic"):0.0}; ";
    }
    jogo.GetType().GetMethod("AplicarPipaEquipada", F).Invoke(jogo, null);
    return s;
  }
}
