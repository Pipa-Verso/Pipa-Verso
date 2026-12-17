// 19/10/2026 (chuva 2c) — SÓ LEITURA, fora do Play: lista candidatos a marquise/toldo/cobertura de loja na cena aberta
// (nome do objeto ou do pai), com caixa no mundo, rotação Y, colisor e caminho; e, nas fachadas das lojas (PF_Shop_*, PF_loja_*),
// os triângulos virados para cima entre 2 e 4,6 m que ficam na frente da parede (marquise embutida na malha da fachada).
// Grava tools/chuva/marquises_lista.txt. Também diz se a cena está suja.
using System.Text; using System.Text.RegularExpressions; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script {
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new StringBuilder();
    var cena = EditorSceneManager.GetActiveScene(); sb.AppendLine($"cena={cena.name} suja={cena.isDirty}");
    var rx = new Regex("marquis|toldo|lona|awning|canopy|cobertura|alpendre|tolda", RegexOptions.IgnoreCase);
    int n = 0;
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var t = r.transform; string nome = t.name + " " + (t.parent ? t.parent.name : "");
      if (!rx.IsMatch(nome)) continue;
      var b = r.bounds; n++;
      sb.AppendLine($"R|{Caminho(t)}|ativo={r.gameObject.activeInHierarchy}|c={b.center.x:0.00};{b.center.y:0.00};{b.center.z:0.00}|t={b.size.x:0.00};{b.size.y:0.00};{b.size.z:0.00}|rotY={t.eulerAngles.y:0}|col={(r.GetComponent<Collider>() != null)}");
    }
    sb.AppendLine($"total nomeados={n}");
    // fachadas das lojas: faces de cima entre 2 e 4,6 m
    foreach (var raiz in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!(raiz.name.StartsWith("PF_Shop_") || raiz.name.StartsWith("PF_loja_"))) continue;
      sb.AppendLine($"LOJA|{Caminho(raiz)}|pos={raiz.position}|rotY={raiz.eulerAngles.y:0}");
      foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) {
        var m = mf.sharedMesh; if (m == null || !m.isReadable) { sb.AppendLine($"  malha {mf.name} (não legível: {(m == null ? "nula" : "isReadable=false")})"); continue; }
        var v = m.vertices; var tri = m.triangles; var M = mf.transform.localToWorldMatrix;
        Bounds bb = default; bool tem = false; float area = 0;
        for (int i = 0; i < tri.Length; i += 3) {
          var a = M.MultiplyPoint3x4(v[tri[i]]); var b2 = M.MultiplyPoint3x4(v[tri[i + 1]]); var c = M.MultiplyPoint3x4(v[tri[i + 2]]);
          var nrm = Vector3.Cross(b2 - a, c - a); float ar = nrm.magnitude * 0.5f; if (ar < 1e-4f) continue; nrm /= (2f * ar);
          float y = (a.y + b2.y + c.y) / 3f;
          if (nrm.y < 0.9f || y < 2.0f || y > 4.6f) continue;
          if (!tem) { bb = new Bounds(a, Vector3.zero); tem = true; } bb.Encapsulate(a); bb.Encapsulate(b2); bb.Encapsulate(c); area += ar;
        }
        sb.AppendLine($"  malha {mf.name} verts={v.Length} faces_cima_2a4,6m: {(tem ? $"c={bb.center.x:0.00};{bb.center.y:0.00};{bb.center.z:0.00} t={bb.size.x:0.00};{bb.size.y:0.00};{bb.size.z:0.00} area={area:0.0}" : "nenhuma")}");
      }
      foreach (Transform f in raiz) sb.AppendLine($"  filho {f.name}");
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/chuva/marquises_lista.txt", sb.ToString());
    return $"ok: {n} nomeados; cena suja={cena.isDirty}";
  }
}
