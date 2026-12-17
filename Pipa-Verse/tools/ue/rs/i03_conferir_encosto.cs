// [02/12/2026 item 03] SÓ LEITURA: confere no editor (fora do Play) que as 2 malhas do encosto foram importadas com 756 triângulos.
using UnityEngine; using UnityEditor;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string r = "";
    foreach (var p in new[] { "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_encosto_T1_t18.asset",
                              "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Calcada_encosto_T1.asset" }) {
      var m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
      r += p + ": " + (m ? ("tri=" + m.triangles.Length / 3 + " vert=" + m.vertexCount + " sub=" + m.subMeshCount) : "NÃO CARREGOU") + "\n";
    }
    return r + "play=" + EditorApplication.isPlaying + " compilando=" + EditorApplication.isCompiling;
  }
}
