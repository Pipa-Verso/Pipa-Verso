using UnityEngine; using UnityEngine.AI; using UnityEditor; using UnityEditor.SceneManagement; using System.Text;
// T12 (21/10/2026, Eduardo: "no hall ele precisa apertar E para entrar e não atravessar a porta"): as 6 folhas de vidro do Hall da Fama
// ganham colisor sólido (BoxCollider do tamanho da malha) e NavMeshObstacle com recorte (Digo/moradores também não atravessam).
// Reaplicável: não duplica. Termina salvando a cena.
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  var s = new StringBuilder(); int n = 0;
  for (int i = 1; i <= 3; i++) foreach (var l in new[]{"a","b"}) {
    var go = GameObject.Find($"Hall_porta_vidro_{i}{l}"); if (go == null) { s.Append($"falta Hall_porta_vidro_{i}{l}\n"); continue; }
    var mf = go.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) { s.Append($"{go.name} sem malha\n"); continue; }
    // caixa da folha no mundo; o colisor sobe até o topo do vão (3,03 m, bandeira aberta acima da folha de 2,39 m) para ninguém passar por cima
    var wb = go.GetComponent<Renderer>().bounds; var topo = 3.03f; var mn = wb.min; var mx = wb.max; mx.y = Mathf.Max(mx.y, topo);
    var cW = (mn + mx) * 0.5f; var tW = mx - mn; var tl = go.transform.InverseTransformVector(tW);
    var b = new Bounds(go.transform.InverseTransformPoint(cW), new Vector3(Mathf.Abs(tl.x), Mathf.Abs(tl.y), Mathf.Abs(tl.z)));
    var bc = go.GetComponent<BoxCollider>(); if (bc == null) bc = Undo.AddComponent<BoxCollider>(go);
    bc.isTrigger = false; bc.center = b.center; bc.size = b.size;
    var ob = go.GetComponent<NavMeshObstacle>(); if (ob == null) ob = Undo.AddComponent<NavMeshObstacle>(go);
    ob.shape = NavMeshObstacleShape.Box; ob.center = b.center; ob.size = b.size; ob.carving = true; ob.carveOnlyStationary = true;
    n++; s.Append($"{go.name}: colisor centro {b.center.ToString("F3")} tam {b.size.ToString("F3")} rot {go.transform.eulerAngles} esc {go.transform.lossyScale}\n");
  }
  var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
  return $"portas {n}/6, cena salva {ok} ({cena.name})\n" + s;
}}
