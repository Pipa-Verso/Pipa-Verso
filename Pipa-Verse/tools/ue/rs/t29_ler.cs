// 29/10 (T05/T06/T12 refazer): só leitura em edição — posições das crianças, cena suja, resíduos dos testes do T12
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  string s = "";
  foreach (var n in new[]{"Criança na amarelinha 1","Criança na amarelinha 2"}) {
    var t = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(x => x.name == n && x.gameObject.scene.IsValid());
    if (t == null) { s += n + ": não achei\n"; continue; }
    s += $"{n}: pos={t.position.ToString("F3")} rotY={t.eulerAngles.y:F1} escala={t.localScale.x:F3} pai={t.parent?.name}\n";
  }
  var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); s += $"cena={sc.name} suja={sc.isDirty}\n";
  var lixo = Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.scene.IsValid() && (g.name.StartsWith("t12") || g.name.StartsWith("t05") || g.name.StartsWith("t06") || g.name.Contains("_tmp"))).Select(g => g.name).ToArray();
  s += "residuos t12/t05/t06/_tmp na cena: " + lixo.Length + " " + string.Join(",", lixo.Take(10)) + "\n";
  return s.Replace("\"","'");
} }
