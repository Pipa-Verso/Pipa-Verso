using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using System.Linq;
// 18/10/2026 — resenha do Cap. 2 (aprovados no Blender: Resenha_Laje_APROVADO_2026-10-18.blend): o lanche na laje da G125 e o
// cartaz do campeonato no muro da frente, DESLIGADOS dentro do Bairro_Vila (o roteiro liga). Rodar de novo troca os anteriores.
// Os .glb saem do Blender com origem própria (lanche: base do engradado; cartaz: meio da borda de baixo, no plano do muro) e
// o glTF já vira a frente do cartaz (−Y no Blender) para +Z no Unity, que é para onde a parede da frente da G125 olha.
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: não mexe na cena";
  var vila = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila");
  string r = "";
  foreach (var (nome, glb, pos, colisor) in new[] {
      ("Cap2_Resenha_Lanche", "Assets/PipaVerse/Cenario/Cap2/Resenha_Lanche.glb", new Vector3(-24.6f, 5.78f, 50.4f), true),
      ("Cap2_Cartaz_Campeonato", "Assets/PipaVerse/Cenario/Cap2/Cartaz_Campeonato.glb", new Vector3(-26.0f, 1.16f, 54.642f), false) }) {
    var velha = vila.Find(nome); if (velha) Object.DestroyImmediate(velha.gameObject);
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(glb); if (pf == null) return "glb não importado: " + glb;
    var g = (GameObject)PrefabUtility.InstantiatePrefab(pf);
    PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    g.name = nome; g.transform.SetParent(vila, false); g.transform.SetPositionAndRotation(pos, Quaternion.identity);
    if (colisor) {   // só o engradado colide (caixa); o resto é miudeza em cima dele
      var eng = g.GetComponentsInChildren<MeshFilter>().First(m => m.name.StartsWith("Engradado_Tampo"));
      var bc = eng.gameObject.AddComponent<BoxCollider>(); bc.center = eng.sharedMesh.bounds.center; bc.size = eng.sharedMesh.bounds.size; }
    var b = g.GetComponentsInChildren<Renderer>().Select(x => x.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
    g.SetActive(false);
    r += $"{nome}: {g.GetComponentsInChildren<MeshFilter>(true).Length} malhas, caixa {b.min.ToString("F3")} {b.max.ToString("F3")}; ";
  }
  var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s);
  return r + "cena salva";
} }
