// t23 (12/11/2026, agente t23 — vídeo "Texturas bugadas": "tá renderizando tipo como se fosse um chromium, tá com altos brilhos").
// FORA do Play. CAUSA: os prédios gerados do Centro (Predio_Q* "Reais" e T31, gerador tools/predios_centro/b_predio_real.py) deram
// metálico 0,7–0,8 à grade, à porta de enrolar e à esquadria ("metal_pintado") e o mapa de rugosidade do metal_pintado tem G≈0,39
// (lisura 0,6): grade/porta/esquadria viraram ESPELHO de metal e refletem o céu (branco cromado, cheio de faísca). A varredura de
// todos os .mat do Cenario achou o mesmo erro em casas de favela, galpão, casa da praça 2 (telhado cromado), prédios do Sketchfab etc.
// Lista e valores: tools/agentes_12-11/t23_texturas/lista.txt (gerada por regras.py). Só valores de material: metálico, rugosidade e,
// onde o mapa metallicRoughness era a causa, o mapa sai (o shader glTFast usa branco = os fatores valem direto). Mesmo shader,
// mesmas palavras-chave, texturas de cor/normal e malhas.
// ARG: "simular" (só lista) | "aplicar" (grava os antigos em materiais_antes.tsv na 1ª vez) | "desfazer" (volta tudo do .tsv).
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Text;
public static class Script {
  const string ARG = "@ARG@";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t23_texturas/";
  static readonly CultureInfo IC = CultureInfo.InvariantCulture;
  static string F(float v) => v.ToString("0.###", IC);
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play (rodar fora do Play)";
    var sb = new StringBuilder(); int n = 0, falta = 0;
    if (ARG == "desfazer") {
      if (!File.Exists(DIR + "materiais_antes.tsv")) return "ERRO: sem materiais_antes.tsv";
      foreach (var l in File.ReadAllLines(DIR + "materiais_antes.tsv")) {
        var p = l.Split('\t'); if (p.Length < 5) continue;
        var m = AssetDatabase.LoadAssetAtPath<Material>(p[0]); if (!m) { falta++; continue; }
        float met = float.Parse(p[2], IC), ro = float.Parse(p[3], IC);
        if (p[1] == "gltf") {
          m.SetFloat("metallicFactor", met); m.SetFloat("roughnessFactor", ro);
          if (p[4] != "-") m.SetTexture("metallicRoughnessTexture", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(p[4])));
        } else { m.SetFloat("_Metallic", met); m.SetFloat("_Smoothness", ro); }
        EditorUtility.SetDirty(m); n++;
      }
      AssetDatabase.SaveAssets();
      return $"desfazer: {n} materiais voltaram ao valor antigo, {falta} não achados";
    }
    var antes = new StringBuilder();
    foreach (var l in File.ReadAllLines(DIR + "lista.txt")) {
      var p = l.Split('\t'); if (p.Length < 5) continue;
      var m = AssetDatabase.LoadAssetAtPath<Material>(p[0]);
      if (!m) { sb.AppendLine("FALTA " + p[0]); falta++; continue; }
      bool gltf = p[1] == "gltf";
      string pm = gltf ? "metallicFactor" : "_Metallic", pr = gltf ? "roughnessFactor" : "_Smoothness";
      if (!m.HasProperty(pm) || !m.HasProperty(pr)) { sb.AppendLine("sem propriedade " + p[0]); falta++; continue; }
      float met0 = m.GetFloat(pm), r0 = m.GetFloat(pr);
      Texture mr0 = gltf && m.HasProperty("metallicRoughnessTexture") ? m.GetTexture("metallicRoughnessTexture") : null;
      string g0 = mr0 ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mr0)) : "-";
      antes.AppendLine($"{p[0]}\t{p[1]}\t{F(met0)}\t{F(r0)}\t{g0}");
      float met = p[2] == "" ? met0 : float.Parse(p[2], IC);
      float r = p[3] == "" ? r0 : (gltf ? float.Parse(p[3], IC) : 1f - float.Parse(p[3], IC));
      bool tira = p[4] == "1" && mr0;
      sb.AppendLine($"{Path.GetFileName(p[0])}: met {F(met0)}->{F(met)} {(gltf ? "rough" : "liso")} {F(r0)}->{F(r)}{(tira ? " (sem mapa MR)" : "")}");
      if (ARG == "aplicar") {
        m.SetFloat(pm, met); m.SetFloat(pr, r); if (tira) m.SetTexture("metallicRoughnessTexture", null);
        EditorUtility.SetDirty(m); n++;
      }
    }
    if (ARG == "aplicar") {
      if (!File.Exists(DIR + "materiais_antes.tsv")) File.WriteAllText(DIR + "materiais_antes.tsv", antes.ToString());
      AssetDatabase.SaveAssets();
    }
    File.WriteAllText(DIR + "materiais_" + ARG + ".log", sb.ToString());
    return $"{ARG}: {n} materiais gravados, {falta} faltando (detalhe em t23_texturas/materiais_{ARG}.log)";
  }
}
