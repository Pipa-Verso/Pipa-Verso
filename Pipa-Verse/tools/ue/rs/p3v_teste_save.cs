// 11/11/2026 (agente 1B): testa a migração das pipas de 2 varetas numa CÓPIA do save (nunca o do Eduardo).
using System.IO; using UnityEngine;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/save_teste/";
  public static string Run() {
    var s = File.ReadAllText(D + "jogador_teste_entrada.json");
    var a = JsonUtility.FromJson<PipaVerse.Demo.EstadoDemo>(s);
    File.WriteAllText(D + "jogador_teste_sem_migrar.json", JsonUtility.ToJson(a, true));
    var b = JsonUtility.FromJson<PipaVerse.Demo.EstadoDemo>(s);
    bool m = PipaVerse.Demo.EstadoDemo.MigrarPipas3Varetas(b);
    File.WriteAllText(D + "jogador_teste_migrado.json", JsonUtility.ToJson(b, true));
    bool m2 = PipaVerse.Demo.EstadoDemo.MigrarPipas3Varetas(b);
    var r = $"migrou={m} 2ª vez={m2}; ";
    foreach (var it in b.equip.itens) if (it.Construida) r += $"{it.uid}:{it.formato}_{it.vareta} {it.corCima}/{it.corBaixo} skin={it.skin} → modelo {PipaVerse.PipaRealista.Modelo(it.formato, it.vareta)}; "; r += "skins=" + string.Join(",", b.equip.skins) + "; ";
    return r + "escolha 2.2 = " + b.campanha.Escolha("cap2_pipa_formato") + "; Normalizar(classica_grossa)=" + PipaVerse.PipaRealista.Normalizar("classica_grossa") + " Normalizar('')=" + PipaVerse.PipaRealista.Normalizar("");
  }
}
