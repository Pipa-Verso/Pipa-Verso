// T22 integração 22/10 — PASSO 1: copia os 3 .glb exportados do blend aprovado para Assets e importa (glTFast). Não mexe na cena.
// Confere a orientação: raiz com giro de 180° em Y deve pôr o sofá em x 40,89..41,54 / z 52,57..54,15 / y 0..0,80 (medidas do Blender).
using UnityEngine; using UnityEditor; using System.IO; using System.Linq;
public static class Script {
  const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T22_barbearia_lowpoly/integracao/saida/";
  const string DEST = "Assets/PipaVerse/Environment/Shops/BarbeariaDaQuebrada/Models/T22";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    Directory.CreateDirectory(Path.GetFullPath(DEST));
    foreach (var f in Directory.GetFiles(ORIG, "*.glb")) File.Copy(f, Path.GetFullPath(DEST + "/" + Path.GetFileName(f)), true);
    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    var s = "";
    for (int n = 0; n < 3; n++) {
      var p = DEST + "/T22_Barbearia_LOD" + n + ".glb"; var g = AssetDatabase.LoadAssetAtPath<GameObject>(p);
      if (!g) { s += "ERRO import " + p + "\n"; continue; }
      var tmp = Object.Instantiate(g); tmp.hideFlags = HideFlags.HideAndDontSave; tmp.transform.position = Vector3.zero; tmp.transform.rotation = Quaternion.Euler(0, 180, 0);
      var rs = tmp.GetComponentsInChildren<MeshRenderer>(true); int tris = rs.Sum(r => { var m = r.GetComponent<MeshFilter>().sharedMesh; return m ? (int)(m.triangles.Length / 3) : 0; });
      var sofa = tmp.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "T22_Sofa"); string sb = "-";
      if (sofa) { var rr = sofa.GetComponentsInChildren<Renderer>(); var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds); sb = "min=" + b.min.ToString("F2") + " max=" + b.max.ToString("F2"); }
      s += p + " renderers=" + rs.Length + " tris=" + tris + " mats=" + AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>().Count() + " tex=" + AssetDatabase.LoadAllAssetsAtPath(p).OfType<Texture2D>().Count() + " sofa " + sb + "\n";
      Object.DestroyImmediate(tmp); }
    return s;
  }
}
