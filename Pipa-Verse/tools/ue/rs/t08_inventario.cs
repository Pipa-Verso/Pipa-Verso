using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
// T08: só LÊ. Estado ANTES de cada arbusto de icosfera (LIB_Flores_2/3, Vegetacao): caminho, posição, rotação, escala, colisor.
public static class Script { public static string Run() {
  var alvo = new[]{"LIB_Flores_2","LIB_Flores_3","Vegetacao"}; var sb = new StringBuilder("caminho;mesh;mat_flor;px;py;pz;rx;ry;rz;sx;sy;sz;colisor;ativo\n"); int n = 0;
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    if (!mf.sharedMesh || !alvo.Contains(mf.sharedMesh.name)) continue; var t = mf.transform; var r = mf.GetComponent<Renderer>();
    var c = t.GetComponent<Collider>(); string col = c ? c.GetType().Name + (c is CapsuleCollider cc ? $"(r={cc.radius:F2},h={cc.height:F2})" : "") : "-";
    string cam = t.name; var p = t.parent; while (p) { cam = p.name + "/" + cam; p = p.parent; }
    sb.AppendLine($"{cam};{mf.sharedMesh.name};{r.sharedMaterials.Last().name};{t.position.x:F3};{t.position.y:F3};{t.position.z:F3};{t.eulerAngles.x:F1};{t.eulerAngles.y:F1};{t.eulerAngles.z:F1};{t.lossyScale.x:F3};{t.lossyScale.y:F3};{t.lossyScale.z:F3};{col};{t.gameObject.activeInHierarchy}"); n++;
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/antes/arbustos_icosfera_estado.csv", sb.ToString()); return "n=" + n;
}}
