// T18: guid/fileID das malhas de parede que serão recortadas (para conferir quem mais usa)
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var (arq, nome) in new[] { ("Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Predio_Q15_044_Corpo.043_rodas.asset", "Predio_Q15_044_Corpo.043_rodas"), ("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Quadra_21.asset", "Corpo.044"), ("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Quadra_9.asset", "Corpo.012"), ("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Quadra_4.asset", "Corpo.014"), ("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Quadra_7.asset", "Corpo.023") }) {
    var m = AssetDatabase.LoadAllAssetsAtPath(arq).OfType<Mesh>().FirstOrDefault(x => x.name == nome);
    if (!m) { s += nome + " não achei; "; continue; }
    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string g, out long id); s += $"{nome} {g} {id}; ";
  }
  return s;
}}
