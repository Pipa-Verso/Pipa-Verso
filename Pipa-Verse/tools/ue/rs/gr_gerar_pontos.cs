// 10/11/2026: gera Resources/povoar_pontos_calcada.json com a cidade inteira carregada (editor)
using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() {
  if (Application.isPlaying) return "em Play";
  var inst = new System.Collections.Generic.List<NavMeshDataInstance>();
  foreach (var d in Resources.LoadAll<NavMeshData>("NavMeshBairros")) inst.Add(NavMesh.AddNavMeshData(d));
  var json = PipaVerse.PovoarCidade.GerarPontosCalcada(400);
  foreach (var x in inst) NavMesh.RemoveNavMeshData(x);
  System.IO.File.WriteAllText(System.IO.Path.GetFullPath("Assets/PipaVerse/Resources/povoar_pontos_calcada.json"), json);
  UnityEditor.AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/povoar_pontos_calcada.json");
  var a = JsonUtility.FromJson<Tmp>(json); string s = ""; for (int i = 0; i < a.bairros.Length; i++) s += a.bairros[i] + " " + ((i + 1 < a.inicio.Length ? a.inicio[i + 1] : a.xz.Length / 2) - a.inicio[i]) + "; ";
  return "pontos: " + s + " | cercados descartados " + PipaVerse.PovoarCidade.cercados; }
  [System.Serializable] class Tmp { public string[] bairros; public int[] inicio; public float[] xz; } }
