// O12G — SÓ LÊ: qual cena está aberta e de onde vêm as malhas dos prédios do Centro (amostra).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var cenas = Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Select(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i)).Select(s => s.path + (s.isLoaded ? "" : "(não carregada)"));
    var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    var cont = new Dictionary<string, int>();
    foreach (var mf in mfs) { if (mf.sharedMesh == null) continue; var ap = AssetDatabase.GetAssetPath(mf.sharedMesh);
      if (ap.Contains("Predio") || ap.Contains("Praca_Casa2") || ap.Contains("PrediosCentro")) { cont.TryGetValue(ap, out var n); cont[ap] = n + 1; } }
    var gos = new[] { "PrediosNovos", "PrediosReais", "Bairro_Centro", "CasasNovas" }.Select(n => { var g = GameObject.Find(n); return n + "=" + (g ? g.transform.childCount.ToString() : "nao"); });
    return $"cenas: {string.Join(" ; ", cenas)} | mf {mfs.Length} | {string.Join(" ", gos)} | malhas: " + string.Join(" | ", cont.OrderByDescending(k => k.Value).Take(25).Select(k => k.Key.Replace("Assets/PipaVerse/", "") + "×" + k.Value));
  }
}
