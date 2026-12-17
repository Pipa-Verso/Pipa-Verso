// apaga um objeto da cena-fonte e o asset de malha dele (refazer pelo gerador). ARG = "caminho|asset"
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() { var a = "@ARG@".Split('|'); var g = GameObject.Find(a[0]); string r = "";
  if (g) { var sc = g.scene; Object.DestroyImmediate(g); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); r = "apagado; "; } else r = "não achado; ";
  return r + (a.Length > 1 && AssetDatabase.DeleteAsset(a[1]) ? "asset apagado" : "sem asset"); } }
