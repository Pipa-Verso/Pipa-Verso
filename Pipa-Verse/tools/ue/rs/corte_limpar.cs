// [07/10/2026] Corte da Rampa Direita — tira o que estava no piso do patamar (y > 5,5) por cima do corte (corte_rampa.json):
// triângulos das malhas grandes do bairro (guarda-corpo, postes, calçadas) e objetos pequenos inteiros (desligados).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var J = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/corte_rampa.json"));
  float alturaMin = System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/corte_altura.txt") ? float.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/corte_altura.txt"), System.Globalization.CultureInfo.InvariantCulture) : 5.5f;
  var polys = J.Select(p => p.Select(c => new Vector2((float)c[0], (float)c[1])).ToArray()).ToList();
  bool Dentro(Vector3 w) { var q = new Vector2(w.x, w.z); foreach (var P in polys) { bool d = false; for (int i = 0, j = P.Length - 1; i < P.Length; j = i++) if (((P[i].y > q.y) != (P[j].y > q.y)) && (q.x < (P[j].x - P[i].x) * (q.y - P[i].y) / (P[j].y - P[i].y) + P[i].x)) d = !d; if (d) return true; } return false; }
  var b = new Bounds(); bool ini = false; foreach (var P in polys) foreach (var c in P) { var v = new Vector3(c.x, 6f, c.y); if (!ini) { b = new Bounds(v, Vector3.zero); ini = true; } else b.Encapsulate(v); }
  b.Expand(new Vector3(1, 40, 1));
  var raiz = GameObject.Find("ReeloCityBairros").transform; var log = ""; int desl = 0;
  foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(false)) {
    var r = mf.GetComponent<MeshRenderer>(); if (!r || !mf.sharedMesh || !r.bounds.Intersects(b)) continue;
    var nm = mf.name; if (nm.StartsWith("Arvore") || nm.StartsWith("Palmeira")) continue;   // árvore: copa pode passar por cima do corte (natural); nunca cortar
    if (nm.StartsWith("Patamar_") || nm == "Chao_Nivel_Baixo" || mf.transform.parent.name == "MalhaViaria" || nm == "Chao_grama_cidade" || nm.StartsWith("Arvores_Instanciadas")) continue;
    var M = mf.transform.localToWorldMatrix; var m = mf.sharedMesh;
    // objeto pequeno: todo dentro e acima do patamar -> desliga
    if (r.bounds.size.magnitude < 12f) { var c = r.bounds.center; if (Dentro(c) && r.bounds.min.y > alturaMin) { mf.gameObject.SetActive(false); desl++; log += "desligado " + nm + "; "; } continue; }
    if (!m.isReadable) { log += "ilegível " + nm + "; "; continue; }
    var V = m.vertices; int tirados = 0; var subs = new List<int[]>();
    for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); var nt = new List<int>(T.Length);
      for (int k = 0; k < T.Length; k += 3) { var w = (M.MultiplyPoint3x4(V[T[k]]) + M.MultiplyPoint3x4(V[T[k + 1]]) + M.MultiplyPoint3x4(V[T[k + 2]])) / 3f;
        if (w.y > alturaMin && Dentro(w)) { tirados++; continue; } nt.Add(T[k]); nt.Add(T[k + 1]); nt.Add(T[k + 2]); }
      subs.Add(nt.ToArray()); }
    if (tirados == 0) continue;
    var nova = Object.Instantiate(m); nova.name = m.name + "_corte"; for (int s = 0; s < subs.Count; s++) nova.SetTriangles(subs[s], s);
    var arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + nova.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nova, arq);
    mf.sharedMesh = nova; var mc = mf.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = nova; log += $"{nm}: -{tirados} tri; ";
  }
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene);
  return $"desligados {desl}; " + log;
} }
