// Grava no Catalogo.asset as paletas extraídas (tools/ue/catalogo_paletas.json) — cada opção com as chaves de cor que muda.
using UnityEngine; using UnityEditor; using System.Linq; using Newtonsoft.Json.Linq; using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  var olhos = "D:/Pipa Verse/Pipa-Verse/tools/ue/catalogo_paletas_olhos.json";
  bool soOlhos = System.IO.File.Exists(olhos);
  var json = JArray.Parse(System.IO.File.ReadAllText(soOlhos ? olhos : "D:/Pipa Verse/Pipa-Verse/tools/ue/catalogo_paletas.json"));
  var cat = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
  Color C(JToken t) => new Color((float)t[0], (float)t[1], (float)t[2], (float)t[3]);
  if (soOlhos) cat.paletas.RemoveAll(p => p.tipo == "Eyes"); else cat.paletas.Clear(); var res = "";
  foreach (var p in json) {
    var pal = new PaletaCores { tipo = (string)p["tipo"] };
    foreach (var o in p["opcoes"]) {
      var op = new OpcaoCor { amostra = C(o["amostra"]) };
      foreach (var kv in ((JObject)o["chaves"]).Properties()) { op.chaves.Add(kv.Name); op.cores.Add(C(kv.Value)); }
      if (op.chaves.Count > 0) pal.opcoes.Add(op);
    }
    cat.paletas.Add(pal); res += $"{pal.tipo}:{pal.opcoes.Count} ";
  }
  EditorUtility.SetDirty(cat); AssetDatabase.SaveAssets();
  return res;
} }
