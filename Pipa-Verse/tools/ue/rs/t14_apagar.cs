// t14 12/11 — APAGA da ReeloCity os objetos que fazem o "V" preto na calçada do campo (Eduardo: "Isso ai nem devia existir").
// Rodar FORA do Play, com a trava, SÓ depois da t14_prova2 apontar o(s) culpado(s) — ARG = caminhos completos da cena separados
// por ';' (ex.: "ReeloCityBairros/Bairro_Parque/Xyz;ReeloCityBairros/Bairro_Parque/Abc"), copiados da lista OUTROS do prova2.txt.
// Seguro: cada caminho tem que existir UMA vez; peça interna de prefab não é apagada (aborta tudo); nada é apagado se um caminho
// falhar. Grava o que apagou (posição, malha, materiais) em t14_sombra_V/rodada2/apagados.txt e termina com SaveScene.
// Se o culpado nascer em tempo de jogo (não está na cena), este script responde "não está na cena" e o conserto é no .cs.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t14_sombra_V/rodada2/apagados.txt";
  public static string Run() {
    if (Application.isPlaying) return "ABORTADO: está em Play (rodar fora do Play)";
    if (ARG.StartsWith("@")) return "ABORTADO: falta o ARG com os caminhos (da t14_prova2)";
    var cena = EditorSceneManager.GetActiveScene();
    if (!cena.path.Replace('\\', '/').EndsWith("Cenas/ReeloCity.unity")) return "ABORTADO: cena aberta não é a ReeloCity (" + cena.path + ")";
    var caminhos = ARG.Split(';').Select(c => c.Trim()).Where(c => c.Length > 0).ToArray();
    var achados = new List<GameObject>(); var sb = new StringBuilder($"t14_apagar {System.DateTime.Now:yyyy-MM-dd HH:mm:ss} cena {cena.path}\n");
    foreach (var c in caminhos) {
      var partes = c.Split(new[] { '/' }, 2);
      var raizes = cena.GetRootGameObjects().Where(g => g.name == partes[0]).ToArray();
      var lista = new List<GameObject>();
      foreach (var r in raizes) { if (partes.Length == 1) lista.Add(r); else foreach (var t in Todos(r.transform, partes[1])) lista.Add(t.gameObject); }
      if (lista.Count != 1) return $"ABORTADO, nada apagado: '{c}' achado {lista.Count} vezes (precisa ser 1; se 0 e o objeto só aparece no Play, ele nasce por código)";
      var g0 = lista[0];
      if (PrefabUtility.IsPartOfPrefabInstance(g0) && !PrefabUtility.IsOutermostPrefabInstanceRoot(g0))
        return $"ABORTADO, nada apagado: '{c}' é peça de dentro de um prefab (apagar a peça no prefab de origem ou desempacotar — decidir antes)";
      achados.Add(g0);
    }
    foreach (var g in achados) {
      var mf = g.GetComponentsInChildren<MeshFilter>(true); var mr = g.GetComponentsInChildren<Renderer>(true);
      sb.Append($"APAGADO {Caminho(g.transform)} pos={g.transform.position:F2} rot={g.transform.eulerAngles:F1} esc={g.transform.lossyScale:F2} filhos={g.transform.childCount}" +
        $" malhas=[{string.Join(", ", mf.Select(m => m.sharedMesh ? m.sharedMesh.name + "@" + AssetDatabase.GetAssetPath(m.sharedMesh) : "null"))}]" +
        $" materiais=[{string.Join(", ", mr.SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Distinct())}]\n");
    }
    foreach (var g in achados) Object.DestroyImmediate(g);
    EditorSceneManager.MarkSceneDirty(cena);
    bool ok = EditorSceneManager.SaveScene(cena);
    int n115 = System.IO.File.ReadAllText(cena.path).Split(new[] { "--- !u!115 " }, System.StringSplitOptions.None).Length - 1;
    sb.Append($"SaveScene={ok} blocos !u!115 na cena={n115}\n");
    System.IO.File.WriteAllText(SAIDA, sb.ToString());
    return sb.ToString();
  }
  static IEnumerable<Transform> Todos(Transform raiz, string resto) {
    var p = resto.Split(new[] { '/' }, 2);
    foreach (Transform f in raiz) if (f.name == p[0]) { if (p.Length == 1) yield return f; else foreach (var x in Todos(f, p[1])) yield return x; }
  }
  static string Caminho(Transform t) { var s = t.name; for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s; return s; }
}
