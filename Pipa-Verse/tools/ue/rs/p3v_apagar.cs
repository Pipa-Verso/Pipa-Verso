// 11/11/2026 (agente 1B-pipas-remover): APAGA a pipa de 2 varetas (clássica e comprida) de Resources/PipaRealista — lei
// "substituído = apagado". Cópia já guardada em tools/pipas_3varetas/1B/apagados. Não toca na raia, nos materiais comuns,
// na Pipa_Tira nem na Pipa_Rasgada (esta espera a raia rasgada ser aprovada) nem em NADA do planador
// (Impermeavel/mat|tex *_classica ficam: o planador usa).
using UnityEditor; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string R = "Assets/PipaVerse/Resources/PipaRealista/";
    var l = new List<string> { "Pipa_LOD0.glb", "Pipa_LOD1.glb", "Pipa_LOD2.glb", "Pipa_classica_fina_Montagem.glb" };
    foreach (var f in new[] { "classica_grossa", "comprida_fina", "comprida_grossa" })
      foreach (var p in new[] { "_LOD0", "_LOD1", "_LOD2", "_Montagem" }) l.Add($"Pipa_{f}{p}.glb");
    l.AddRange(new[] { "Impermeavel/mat/Pipa_plastico_comprida.mat", "Impermeavel/mat/Pipa_tecido_comprida.mat",
      "Impermeavel/tex/plastico_cor_comprida.png", "Impermeavel/tex/plastico_normal_comprida.png", "Impermeavel/tex/tecido_cor_comprida.png", "Impermeavel/tex/tecido_normal_comprida.png" });
    for (int i = 0; i < l.Count; i++) l[i] = R + l[i];
    // 11/11 (ordem do Eduardo): os 5 losangos de 2 varetas das referências (prefab, glb LOD0-2, material, texturas)
    foreach (var n in new[] { "Losango_chevron", "Losango_quatro", "Losango_listrado", "Losango_arco_iris", "Losango_degrade" }) {
      l.Add($"Assets/PipaVerse/Resources/PipasModelos/{n}.prefab");
      for (int k = 0; k < 3; k++) l.Add($"Assets/PipaVerse/PipasModelos/FonteGlb/{n}_LOD{k}.glb");
      l.Add($"Assets/PipaVerse/PipasModelos/mat/{n}_{(n == "Losango_degrade" ? "nylon" : "seda")}.mat");
      l.Add($"Assets/PipaVerse/PipasModelos/tex/{n}_cor.png"); l.Add($"Assets/PipaVerse/PipasModelos/tex/{n}_normal.png");
    }
    int ok = 0; string s = "";
    foreach (var f in l) { if (AssetDatabase.DeleteAsset(f)) ok++; else s += "falhou " + f + "; "; }
    return $"apagados {ok}/{l.Count}; {s}";
  }
}
