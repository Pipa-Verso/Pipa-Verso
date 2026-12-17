// T16 (19/11): lê os modelos da FlorestaReelo e mede Perto/Longe/Impostor: tri por submalha, materiais. Só leitura.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  var comp = Object.FindObjectsByType<PipaVerse.FlorestaReelo>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
  string s = "";
  UnityEngine.SceneManagement.Scene aberta = default;
  if (comp == null) {
    if (EditorApplication.isPlaying) return "em Play sem floresta";
    aberta = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Additive);
    comp = Object.FindObjectsByType<PipaVerse.FlorestaReelo>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
    if (comp == null) { EditorSceneManager.CloseScene(aberta, true); return "sem floresta"; }
  }
  s += "cena=" + comp.gameObject.scene.path + " obj=" + comp.gameObject.name + " DistPerto=" + comp.DistanciaPerto + " DistImp=" + comp.DistanciaImpostor + " Sombra=" + comp.DistanciaSombra + "\n";
  string M(Mesh x) { if (!x) return "-"; string r = x.name + "[" + AssetDatabase.GetAssetPath(x) + "] sub=" + x.subMeshCount + " v=" + x.vertexCount + " readable=" + x.isReadable + " tri:";
    for (int k = 0; k < x.subMeshCount; k++) r += " " + x.GetIndexCount(k) / 3; r += " bounds=" + x.bounds.size; return r; }
  string Mt(Material a) => a ? a.name + "[" + AssetDatabase.GetAssetPath(a) + "](" + a.shader.name + " tex=" + (a.HasProperty("_BaseMap") && a.GetTexture("_BaseMap") ? a.GetTexture("_BaseMap").name : "-") + " cut=" + (a.HasProperty("_Cutoff") ? a.GetFloat("_Cutoff") : -1) + " clip=" + (a.HasProperty("_AlphaClip") ? a.GetFloat("_AlphaClip") : -1) + " cull=" + (a.HasProperty("_Cull") ? a.GetFloat("_Cull") : -1) + ")" : "null";
  string Comp(Mesh x) { if (!x) return ""; string r = " comps:"; try { var v = x.vertices;
      for (int k = 0; k < x.subMeshCount; k++) { var t = x.GetTriangles(k); var pai = new System.Collections.Generic.Dictionary<int,int>();
        int F(int a) { if (!pai.ContainsKey(a)) pai[a] = a; while (pai[a] != a) { pai[a] = pai[pai[a]]; a = pai[a]; } return a; }
        for (int j = 0; j < t.Length; j += 3) { int a = F(t[j]), b = F(t[j+1]), c = F(t[j+2]); pai[b] = a; pai[F(c)] = a; }
        var cont = new System.Collections.Generic.Dictionary<int,int>(); for (int j = 0; j < t.Length; j += 3) { int rr = F(t[j]); cont[rr] = cont.TryGetValue(rr, out var c0) ? c0 + 1 : 1; }
        var ord = cont.Values.OrderByDescending(z => z).ToList();
        r += " s" + k + "=" + ord.Count + " comps (tri max " + ord.First() + ", mediana " + ord[ord.Count/2] + ", top5 " + string.Join("/", ord.Take(5)) + ")"; } } catch (System.Exception e) { r += "ERRO " + e.Message; } return r; }
  for (int i = 0; i < comp.Modelos.Length; i++) {
    var m = comp.Modelos[i];
    s += "m" + i + Comp(m.Perto) + "\n";
    s += "m" + i + " soPerto=" + m.SoPerto + "\n  Perto " + M(m.Perto) + "\n  Longe " + M(m.Longe) + "\n  Imp " + M(m.Impostor) + " impMat=" + Mt(m.ImpostorMaterial) + "\n  mats " + string.Join(", ", m.Materiais.Select(Mt)) + "\n";
  }
  if (aberta.IsValid()) EditorSceneManager.CloseScene(aberta, true);
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t16_arvores/info.txt", s);
  return s;
} }
