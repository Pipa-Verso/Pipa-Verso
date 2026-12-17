using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using System.Linq;
public static class Script {
  public static string Run() {
    var tab = PipaVerse.GTA4.TabelaObjetosRua.Atual;
    var sb = new System.Text.StringBuilder($"tabela {tab.name} fichas {tab.fichas.Count} ligado {tab.ligado}\n");
    foreach (var f in tab.fichas.Take(40)) sb.AppendLine($"  {f.tipo} tomba={f.tomba} quebra={f.quebra} nomes={string.Join("|", f.nomes ?? new string[0])}");
    var c = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (c.name != "ReeloCity") c = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
    int n = 0, nt = 0; var ex = new System.Collections.Generic.Dictionary<string,int>();
    foreach (var r in c.GetRootGameObjects()) foreach (var t in r.GetComponentsInChildren<Transform>(true)) { nt++; var f = tab.Achar(t.name, null); if (f != null) { n++; ex.TryGetValue(f.tipo, out var k); ex[f.tipo] = k + 1; } }
    sb.AppendLine($"transforms {nt}, casados {n}: " + string.Join("; ", ex.Select(kv => kv.Key + " " + kv.Value)));
    return sb.ToString();
  }
}
