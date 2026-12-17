// T19 (21/10/2026): instala no Resources as poses da loja de pipas com os dedos encostando sem atravessar (t19c.cs) e o lugar do objeto.
// Backup dos originais em tools/agentes_21-10/T19_inventario_pipa/antes2/. Não mexe na cena.
using UnityEditor; using UnityEngine; using System.Reflection;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: só fora do Play";
    const string DE = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T19_inventario_pipa/novo2/";
    const string PARA = "Assets/PipaVerse/Resources/";
    var s = "";
    foreach (var n in new[] { "pose_segurar_carretel", "segurar_carretel_na_mao", "pose_segurar_rabiola", "segurar_rabiola_na_mao", "pose_segurar_pipa", "pipa_na_mao", "pose_segurar_armacao", "segurar_armacao_na_mao" }) {
      var f = DE + n + ".json";
      if (!System.IO.File.Exists(f)) { s += n + "=FALTA; "; continue; }
      System.IO.File.Copy(f, PARA + n + ".json", true);
      AssetDatabase.ImportAsset(PARA + n + ".json", ImportAssetOptions.ForceUpdate);
      var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(PARA + n + ".json");
      s += n + "=" + (ta != null && ta.text.Contains("t19c") ? "ok" : "ERRO") + "; ";
    }
    // o cabeçalho das poses fica guardado em memória (estático): limpa para ler os novos
    var cab = typeof(PipaVerse.PoseCalculadaGenies).GetField("cabecalhos", BindingFlags.NonPublic | BindingFlags.Static);
    (cab?.GetValue(null) as System.Collections.IDictionary)?.Clear();
    return s + $" quadros armacao={PipaVerse.PoseCalculadaGenies.Quadros("pose_segurar_armacao")} pipa={PipaVerse.PoseCalculadaGenies.Quadros("pose_segurar_pipa")}";
  }
}
