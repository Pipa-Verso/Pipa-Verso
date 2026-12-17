// t18 (12/11/2026, agente t18 — "As malhas das casas estão bugando conforme a distância"). Fora do Play.
// CAUSA: os materiais da Praca_Casa1 (casa das Quadras/Praça, paredes brancas sem textura) vieram do .glb com roughnessFactor 0,2
// (lisura 0,8 = verniz/espelho) e o gradil "Fer forgé" com metallicFactor 0,49 / roughness 0,17 (cromado). Parede lisa como espelho
// reflete o céu em ângulo rasante: de perto (olhando de frente) parece normal; quanto mais longe, mais rasante e mais a casa vira
// "metal espelhado com manchas" (as manchas são as normais da malha, que um espelho amplia), e o gradil preto vira "grade picotada"
// brilhando. Correção: valores físicos de cada superfície (reboco pintado 0,85; telha cerâmica 0,7; piso/azulejo 0,5; caixa d'água de
// plástico 0,5; ferro forjado PINTADO = dielétrico, metálico 0 e rugosidade 0,55). Só parâmetros de material: nenhum shader,
// palavra-chave, textura ou malha muda (mesmos desenhos/lotes). ARG: "simular" (só lista) | "aplicar" | "desfazer" (volta os valores antigos).
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Text; using System.IO;
public static class Script {
  const string ARG = "desfazer";
  const string C = "Assets/PipaVerse/Cenario/CasasNovas/Comprimido/Praca_Casa1/", V = "Assets/PipaVerse/Cenario/CasasNovas/Materiais/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t18_casas_distancia/materiais_antes.txt";
  // material -> (metallic novo, roughness novo)
  static readonly Dictionary<string, (float met, float rough)> Novo = new Dictionary<string, (float, float)> {
    { C + "Wall_001_compr.mat", (0f, 0.85f) }, { C + "Material_001_compr.mat", (0f, 0.85f) }, { C + "Material_003_compr.mat", (0f, 0.85f) },
    { C + "Material_004_compr.mat", (0f, 0.85f) }, { C + "material_compr.mat", (0f, 0.85f) }, { C + "Concrete_compr.mat", (0f, 0.9f) },
    { C + "Root_compr.mat", (0f, 0.85f) }, { C + "Tile_compr.mat", (0f, 0.5f) }, { C + "Roof_compr.mat", (0f, 0.7f) },
    { C + "Tanque_001_compr.mat", (0f, 0.5f) }, { C + "Fer_forgé_compr.mat", (0f, 0.55f) },
    { V + "Praca_Casa1_v1.mat", (0f, 0.85f) }, { V + "Praca_Casa1_v2.mat", (0f, 0.85f) }, { V + "Praca_Casa1_v3.mat", (0f, 0.85f) },
    { V + "Praca_Casa1_v4.mat", (0f, 0.85f) }, { V + "Praca_Casa1_v5.mat", (0f, 0.85f) },
  };
  public static string Run() {
    // em Play também: só muda valores de material (asset), nenhum .cs/cena
    var sb = new StringBuilder(); int n = 0;
    Dictionary<string, (float, float)> antigos = null;
    if (ARG == "desfazer") { antigos = new Dictionary<string, (float, float)>();
      foreach (var l in File.ReadAllLines(LOG)) { var p = l.Split('\t'); if (p.Length == 3) antigos[p[0]] = (float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)); } }
    var antes = new StringBuilder();
    foreach (var kv in Novo) {
      var m = AssetDatabase.LoadAssetAtPath<Material>(kv.Key);
      if (!m) { sb.AppendLine("FALTA " + kv.Key); continue; }
      if (!m.HasProperty("metallicFactor") || !m.HasProperty("roughnessFactor")) { sb.AppendLine("sem propriedade glTF " + kv.Key); continue; }
      float met0 = m.GetFloat("metallicFactor"), ro0 = m.GetFloat("roughnessFactor");
      antes.AppendLine(kv.Key + "\t" + met0.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\t" + ro0.ToString(System.Globalization.CultureInfo.InvariantCulture));
      var alvo = ARG == "desfazer" ? (antigos.TryGetValue(kv.Key, out var a) ? a : (met0, ro0)) : kv.Value;
      sb.AppendLine($"{Path.GetFileName(kv.Key)}: met {met0:0.##}->{alvo.Item1:0.##} rough {ro0:0.##}->{alvo.Item2:0.##}");
      if (ARG == "aplicar" || ARG == "desfazer") { m.SetFloat("metallicFactor", alvo.Item1); m.SetFloat("roughnessFactor", alvo.Item2); EditorUtility.SetDirty(m); n++; }
    }
    if (ARG == "aplicar" && !File.Exists(LOG)) File.WriteAllText(LOG, antes.ToString());
    if (n > 0) AssetDatabase.SaveAssets();
    return $"{ARG}: {n} materiais gravados\n" + sb;
  }
}
