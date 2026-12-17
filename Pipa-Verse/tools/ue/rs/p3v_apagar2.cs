// 11/11/2026 (agente 1B-pipas-remover): APAGA a raia hexagonal (substituída pela quadrada, ordem do Eduardo) e a rasgada antiga
// (clássica de 2 varetas, substituída pela quadrada rasgada). Lista em tools/pipas_3varetas/1B/apagar2_lista.txt; cópia em
// tools/pipas_3varetas/1B/apagados2. NADA do planador (Pipa_seda, *_classica de Impermeavel, Pipa_Tira, pipa_planador.json).
using UnityEditor; using System.IO;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    int ok = 0, n = 0; string s = "";
    foreach (var l in File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/apagar2_lista.txt")) {
      if (string.IsNullOrWhiteSpace(l)) continue; n++;
      var p = "Assets/PipaVerse/" + l.Trim().Replace("\\", "/");
      if (p.Contains("_classica") || p.Contains("Pipa_seda.mat") || p.Contains("Pipa_Tira")) { s += "RECUSADO (planador) " + p + "; "; continue; }
      if (AssetDatabase.DeleteAsset(p)) ok++; else s += "falhou " + p + "; ";
    }
    if (AssetDatabase.IsValidFolder("Assets/PipaVerse/Otimizado/Pipa_Rasgada") && Directory.GetFiles("Assets/PipaVerse/Otimizado/Pipa_Rasgada", "*.asset").Length == 0)
      AssetDatabase.DeleteAsset("Assets/PipaVerse/Otimizado/Pipa_Rasgada");
    return $"apagados {ok}/{n}; {s}";
  }
}
