using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em play";
  var sc = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Additive);
  var cel = sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PipaVerse.Mundo.SetorCidade>(true)).ToList();
  var linhas = cel.Select(c=>$"{c.chave.x}\t{c.chave.y}\t{c.bairro}\t{(c.cenas!=null&&c.cenas.Length>0?c.cenas[0]:"")}\t{(c.cenas!=null&&c.cenas.Length>1?c.cenas[1]:"")}\t{c.caixa.center.x:F0}\t{c.caixa.center.z:F0}");
  System.IO.File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t18_vidros_predios/celulas.tsv", linhas);
  EditorSceneManager.CloseScene(sc, true);
  return "celulas="+cel.Count+" bairros="+string.Join(",", cel.GroupBy(c=>c.bairro).Select(g=>g.Key+":"+g.Count()));
}}
