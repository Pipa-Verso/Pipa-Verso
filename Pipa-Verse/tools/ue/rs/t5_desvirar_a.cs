// [20/10/2026 T5] Desvira as casas de ponta-cabeça da Laje Nova (CasasNovas/LajeNova_mais).
// Causa: ln_mais_casas.cs fazia Quaternion.FromToRotation(frenteLocal=(0,0,-1), forward) — vetores opostos → giro de 180°
// em volta de um eixo horizontal (saiu Z=180°): casa de cabeça para baixo. Correção: mesma frente para a rua
// (f = rot*(0,0,-1), horizontal), giro só em Y: rot = LookRotation(f) * Euler(0,180,0). Mantém o centro XZ da pegada e
// o pé da casa na mesma cota (bounds.min.y). aplicar = listar | aplicar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  bool aplicar = "aplicar" == "aplicar";
  var raiz = GameObject.Find("ReeloCityBairros"); var cena = raiz.scene;
  var cn = raiz.transform.Find("CasasNovas"); var sb = new StringBuilder(); int n = 0, ruim = 0;
  foreach (var g in new[]{"LajeNova","LajeNova_mais"}) foreach (Transform t in cn.Find(g)) {
    if (t.up.y >= 0.5f) continue;
    var f = t.rotation * new Vector3(0,0,-1);
    if (Mathf.Abs(f.y) > 0.1f) { ruim++; sb.Append($"\nPULEI {t.name} frente não horizontal {f}"); continue; }
    f.y = 0; f.Normalize();
    var b0 = Bounds(t); var e0 = t.eulerAngles;
    var nova = Quaternion.LookRotation(f) * Quaternion.Euler(0,180,0);
    if (aplicar) {
      Undo.RecordObject(t, "desvirar");
      t.rotation = nova;
      var b1 = Bounds(t);
      t.position += new Vector3(b0.center.x - b1.center.x, b0.min.y - b1.min.y, b0.center.z - b1.center.z);
    }
    var b2 = aplicar ? Bounds(t) : b0;
    var fd = t.rotation * new Vector3(0,0,-1);
    sb.Append($"\n{g}/{t.name}: antes eul=({e0.x:F0},{e0.y:F0},{e0.z:F0}) up.y=-1 | depois eul=({t.eulerAngles.x:F0},{t.eulerAngles.y:F0},{t.eulerAngles.z:F0}) up.y={t.up.y:F2} frente·antes={Vector3.Dot(fd.normalized, f):F2} pé y {b0.min.y:F2}->{b2.min.y:F2} centroXZ Δ={new Vector2(b2.center.x-b0.center.x,b2.center.z-b0.center.z).magnitude:F3}");
    n++;
  }
  string salvo = "";
  if (aplicar && n > 0) { Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(cena); salvo = " salvo=" + EditorSceneManager.SaveScene(cena);
    salvo += " !u!115=" + System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count; }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T5/desvirar_aplicar.txt", $"{n} casas, puladas {ruim}{salvo}" + sb);
  return $"{n} casas, puladas {ruim}{salvo}";
}
  static Bounds Bounds(Transform t) { var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
}
