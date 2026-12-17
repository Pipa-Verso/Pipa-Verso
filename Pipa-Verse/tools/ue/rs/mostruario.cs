// Mostruário temporário (editor): um de cada modelo de árvore enfileirado num campo vazio, para foto de comparação. 2ª chamada apaga.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var velho = GameObject.Find("_mostruario"); if (velho) { Object.DestroyImmediate(velho); return "apagado"; }
  var raiz = new GameObject("_mostruario"); raiz.hideFlags = HideFlags.DontSave; float x = 0; var s = "";
  var nomes = new[] { "LIB_Arvore_media", "LIB_Arvore_media_claro", "LIB_Arvore_media2", "LIB_Arvore_media2_escuro", "LIB_Arvore_grande", "LIB_Arvore_grande_claro", "LIB_ArvoreGLB_3", "LIB_ArvoreGLB_4", "LajeNova_v2_LN_Vegetacao", "LIB_ArvoreGLB_1" };
  var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
  foreach (var n in nomes) { var o = mfs.FirstOrDefault(m => m.sharedMesh && m.sharedMesh.name == n); if (!o) { s += "sem " + n + "; "; continue; }
    var g = new GameObject(n); g.transform.SetParent(raiz.transform); g.AddComponent<MeshFilter>().sharedMesh = o.sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterials = o.GetComponent<MeshRenderer>().sharedMaterials;
    var b = o.sharedMesh.bounds; float esc = 10f / Mathf.Max(0.1f, b.size.y); g.transform.localScale = Vector3.one * esc; var px = new Vector3(735 + x, 60, 55); float yc = Physics.Raycast(px, Vector3.down, out var hc, 120f) ? hc.point.y : 0f; g.transform.position = new Vector3(px.x, yc - b.min.y * esc, px.z); x += 14f; s += n + "; "; }
  return "criado: " + s; } }
