// O12G (13/11) — apaga do cache das cenas de setor (Gerado/MalhasSetor/<guid do .glb>_<fileID>.asset) TODAS as malhas dos .glb
// dos prédios encolhidos (LOD0 e LOD1). Motivo: o gerador de setores reaproveita a malha pelo nome <guid>_<fileID> sem ver se o
// .glb mudou; o LOD1 novo tem o mesmo fileID do antigo, então o setor continuou com o LOD1 VELHO (117_kelowna desenhado com 24,5 m
// de fundo e caixa de 12 m). Depois disto, gerar os setores de novo (eles recriam as malhas a partir dos .glb atuais).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var j = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json"));
    var log = new List<string>(); int n = 0;
    foreach (var p in j.Properties()) {
      if (!(p.Value is JObject v) || v["divisa_13_11"] == null) continue;
      foreach (var s in new[] { "", "_LOD1" }) {
        var guid = AssetDatabase.AssetPathToGUID($"Assets/PipaVerse/Cenario/LowPoly_Predios/Glb/LP_{p.Name}{s}.glb");
        foreach (var f in System.IO.Directory.GetFiles("Assets/PipaVerse/Gerado/MalhasSetor", guid + "_*.asset")) {
          var ap = f.Replace('\\', '/'); if (AssetDatabase.DeleteAsset(ap)) { n++; log.Add(ap); } } } }
    AssetDatabase.SaveAssets();
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/cache_setor_apagado.txt", string.Join("\n", log));
    return $"malhas de setor apagadas do cache: {n} (gerar os setores de novo)";
  }
}
