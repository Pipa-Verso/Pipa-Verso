using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var path in new[]{"ReeloCityBairros/CasasNovas/Quadras","ReeloCityBairros/CasasNovas/Praca","ReeloCityBairros/CasasNovas/LajeNova_Favela","ReeloCityBairros/Bairro_Vila/Vila_Casas","ReeloCityBairros/Bairro_Centro/PrediosNovos","ReeloCityBairros/Bairro_Centro/PrediosReais","Lojas_Rodas","Interiores"}) {
    var t = GameObject.Find(path)?.transform; if (t==null){sb.AppendLine("SEM "+path);continue;}
    sb.AppendLine($"== {path} filhos={t.childCount}");
    int k=0; foreach (Transform c in t) { if (k++<6) { var mc=c.GetComponentsInChildren<MeshCollider>(true); sb.AppendLine($"   {c.name} filhos={c.childCount} mesh={mc.Length} prof2={(c.childCount>0?c.GetChild(0).name+"("+c.GetChild(0).childCount+")":"")}"); } }
  }
  return sb.ToString().Replace("\"","'").Replace("\n"," | ");
}}
