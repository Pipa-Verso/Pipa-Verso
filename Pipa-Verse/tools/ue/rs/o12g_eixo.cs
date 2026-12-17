// O12G — SÓ LÊ: confere a conversão glTF -> Unity do centro do prédio comparando com o centro das malhas antigas (LOD0) na cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  public static string Run() {
    var j = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json"));
    var raizes = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("Predio_") || t.name.StartsWith("CasaNova_")).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.ToList());
    var sb = new System.Text.StringBuilder(); double eA = 0, eB = 0; int n = 0;
    foreach (var p in j.Properties()) {
      if (p.Name.StartsWith("_") || p.Name == "Praca_Casa2") continue;
      var nome = p.Name; var chave = nome.StartsWith("Predio_") ? nome : "Predio_" + nome;
      if (!raizes.TryGetValue(chave, out var lista)) { if (nome == "Predio1") lista = raizes.Where(k => k.Key.EndsWith("_Predio1")).SelectMany(k => k.Value).ToList(); else continue; }
      foreach (var r in lista) {
        var rends = r.GetComponentsInChildren<MeshRenderer>(true).Where(x => !x.name.EndsWith("_LOD1") && (x.transform.parent == null || x.transform.parent.name != "LOD1")).ToList();
        if (rends.Count == 0) continue; var b = rends[0].bounds; foreach (var x in rends) b.Encapsulate(x.bounds);
        var c = p.Value["centro_no_glb_gltf"].ToObject<float[]>();
        var a = r.TransformPoint(new Vector3(-c[0], c[1], c[2])); var bb = r.TransformPoint(new Vector3(c[0], c[1], -c[2]));
        float dA = new Vector2(a.x - b.center.x, a.z - b.center.z).magnitude, dB = new Vector2(bb.x - b.center.x, bb.z - b.center.z).magnitude;
        eA += dA; eB += dB; n++;
        sb.Append($"\n{nome}: bounds {b.center} chao {b.min.y:F2} | conv(-x,y,z) {a} d={dA:F2} | conv(x,y,-z) {bb} d={dB:F2} | tam {b.size}");
      } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/eixo.txt", sb.ToString());
    return $"n={n} erro medio (-x,y,z)={eA / n:F2} m | (x,y,-z)={eB / n:F2} m";
  }
}
