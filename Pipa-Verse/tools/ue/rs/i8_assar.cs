// 11/11/2026 (item 8): assa os NavMesh dos bairros com as áreas de pista/faixa (Editor/NavMeshBairros.Assar), FORA do Play
public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "em Play";
  var t = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
  if (t == null) return "sem NavMeshBairros";
  var r = (string)t.GetMethod("Assar", new[] { typeof(string) }).Invoke(null, new object[] { null });
  UnityEditor.AssetDatabase.SaveAssets(); return r; } }
