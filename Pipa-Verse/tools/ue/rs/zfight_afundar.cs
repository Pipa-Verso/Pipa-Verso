// [07/10/2026] Z-fighting de superfícies quase coincidentes (0–6 mm): piso do degrau x topo da alvenaria, laje x topo da parede,
// pé da escadaria x chão, preenchimento x base. Tirar triângulo abriria buraco; aqui a superfície ESCONDIDA (alvenaria, parede,
// chão, preenchimento — nunca piso de degrau: escadas têm medida fixa) afunda 3 cm só nos vértices que ficam por baixo da outra
// (a menos de 2 cm dela). Lista de pares: auditoria.json. Malha nova <nome>_af.asset (render + collider).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  Physics.SyncTransforms();
  var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/auditoria.json"));
  var porCam = new Dictionary<string, Transform>();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { var c = Cam(t); if (!porCam.ContainsKey(c)) porCam[c] = t; }
  Vector3 exAtual = Vector3.zero;
  Transform Achar(string s) {   // vários objetos podem ter o mesmo fim de caminho (cópias da Vila): fica o que está no ponto da auditoria
    Transform melhor = null; float md = float.MaxValue;
    foreach (var kv in porCam) { if (!kv.Key.EndsWith(s)) continue; var c = kv.Value.GetComponent<Collider>(); float d = 1e6f;
      if (c && c.Raycast(new Ray(exAtual + Vector3.up * 2f, Vector3.down), out var h, 4f)) d = Mathf.Abs(h.point.y - exAtual.y);
      if (d < md) { md = d; melhor = kv.Value; } }
    return melhor; }
  bool Escada(string n) => n.StartsWith("Escada") || n.StartsWith("piso.") || n.StartsWith("Degrau");
  string log = ""; int tot = 0;
  foreach (JObject z in (JArray)J["zfighting"]) {
    var par = ((string)z["par"]).Split(new[] { " x " }, System.StringSplitOptions.None);
    exAtual = new Vector3((float)z["ex"][0], (float)z["ex"][1], (float)z["ex"][2]);
    if (((string)z["par"]).Contains("Chao_lago")) continue;                       // lago: item 2, tratado à parte
    var a = Achar(par[0]); var b = Achar(par[1]); if (!a || !b) continue;
    Transform baixo, cima;
    if (a.name.Contains("Preenchimento")) { baixo = a; cima = b; } else if (b.name.Contains("Preenchimento")) { baixo = b; cima = a; }
    else if (a.name.StartsWith("alvenaria") && b.name.StartsWith("piso")) { baixo = a; cima = b; } else if (b.name.StartsWith("alvenaria") && a.name.StartsWith("piso")) { baixo = b; cima = a; }
    else if (Escada(a.name) && !Escada(b.name)) { baixo = b; cima = a; } else if (Escada(b.name) && !Escada(a.name)) { baixo = a; cima = b; }
    else if (a.name.EndsWith("_Laje") || a.name.Contains("Laje_")) { baixo = b; cima = a; } else if (b.name.EndsWith("_Laje") || b.name.Contains("Laje_")) { baixo = a; cima = b; }
    else { var ex = new Vector3((float)z["ex"][0], 0, (float)z["ex"][2]); float ya = Y(a, ex), yb = Y(b, ex); if (ya <= yb) { baixo = a; cima = b; } else { baixo = b; cima = a; } }
    var mf = baixo.GetComponent<MeshFilter>(); var col = cima.GetComponent<Collider>(); if (!mf || !mf.sharedMesh || !col || !mf.sharedMesh.isReadable) { log += "pulado " + baixo.name + "; "; continue; }
    var m = Object.Instantiate(mf.sharedMesh); m.name = mf.sharedMesh.name.EndsWith("_af") ? mf.sharedMesh.name : mf.sharedMesh.name + "_af";
    var V = m.vertices; var M = baixo.localToWorldMatrix; var Mi = baixo.worldToLocalMatrix; int n = 0;
    for (int i = 0; i < V.Length; i++) { var w = M.MultiplyPoint3x4(V[i]);
      if (col.Raycast(new Ray(w + Vector3.up * 0.5f, Vector3.down), out var h, 0.6f) && h.point.y - w.y > -0.005f && h.point.y - w.y < 0.02f) { w.y = h.point.y - 0.03f; V[i] = Mi.MultiplyPoint3x4(w); n++; } }
    if (n == 0) { log += $"nada sob {cima.name} em {baixo.name}; "; continue; }
    m.vertices = V; m.RecalculateBounds();
    var arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + m.name.Replace("/", "_") + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(m, arq);
    var velho = mf.sharedMesh; mf.sharedMesh = m; var mc = baixo.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == velho) mc.sharedMesh = m;
    Physics.SyncTransforms(); tot += n; log += $"{baixo.name} -3cm em {n} vértices (sob {cima.name}); ";
  }
  AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return $"vértices afundados {tot} | {log}";
}
static float Y(Transform t, Vector3 p) { var c = t.GetComponent<Collider>(); return c && c.Raycast(new Ray(new Vector3(p.x, 500, p.z), Vector3.down), out var h, 1000f) ? h.point.y : 0f; }
static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
