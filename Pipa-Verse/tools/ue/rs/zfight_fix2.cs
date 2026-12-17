// [07/10/2026] Z-fighting restante (auditoria_visual.cs -> auditoria.json), item 6 do Eduardo (texturas piscando). Por par:
//  • sem MeshRenderer (colisor de escada), MalhaViaria/Preenchimento (refeitos pelo pipeline), lago (item 2): pula;
//  • duplicata exata (mesma caixa ±3 cm, ex. pilar de cerca repetido): desliga o segundo;
//  • "Marcas" (pintura sobre piso): sobe 1,5 cm;
//  • resto: do objeto MENOR saem os triângulos deitados que ficam colados (< 2 cm) na superfície do outro (área repetida).
// Malhas novas em Cenario/ReeloCity/Recortes/<nome>_zf.asset (render + collider). Desfazer: zfight2_desfazer.json.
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
  var desf = new JObject(); string log = ""; int nDup = 0, nSob = 0, nTri = 0, nPula = 0; var feitos = new HashSet<Transform>();
  foreach (JObject z in (JArray)J["zfighting"]) {
    var par = ((string)z["par"]).Split(new[] { " x " }, System.StringSplitOptions.None);
    exAtual = new Vector3((float)z["ex"][0], (float)z["ex"][1], (float)z["ex"][2]);
    var a = Achar(par[0]); var b = Achar(par[1]); if (!a || !b) { nPula++; continue; }
    var ra = a.GetComponent<MeshRenderer>(); var rb = b.GetComponent<MeshRenderer>();
    string nm = par[0] + par[1];
    if (!ra || !rb || nm.Contains("MalhaViaria") || nm.Contains("colisao")) { nPula++; continue; }
    if (feitos.Contains(a) || feitos.Contains(b)) continue;
    // duplicata
    if ((ra.bounds.center - rb.bounds.center).magnitude < 0.03f && (ra.bounds.size - rb.bounds.size).magnitude < 0.03f) {
      b.gameObject.SetActive(false); desf[Cam(b)] = "desligado"; feitos.Add(b); nDup++; log += "dup " + b.name + "; "; continue; }
    // marcas
    var mar = a.name.Contains("Marcas") ? a : b.name.Contains("Marcas") ? b : null;
    if (mar) { mar.position += Vector3.up * 0.015f; desf[Cam(mar)] = "subiu 0.015"; feitos.Add(mar); nSob++; continue; }
    // área repetida: tira do menor
    var menor = ra.bounds.size.x * ra.bounds.size.z < rb.bounds.size.x * rb.bounds.size.z ? a : b; var outro = menor == a ? b : a;
    if (a.name.EndsWith("_Laje")) { menor = b; outro = a; } else if (b.name.EndsWith("_Laje")) { menor = a; outro = b; }       // a laje fica; sai a tampa da parede embaixo dela
    var mf = menor.GetComponent<MeshFilter>(); var col = outro.GetComponent<Collider>(); if (!mf || !mf.sharedMesh || !col) { nPula++; continue; }
    var m = mf.sharedMesh; if (!m.isReadable) { log += "ilegível " + menor.name + "; "; nPula++; continue; }
    bool soCentro = (menor.name.StartsWith("calcada_obj") && outro.name.StartsWith("calcada_obj")) || outro.name.EndsWith("_Laje") || (menor.name.StartsWith("Chao_lago") && outro.name.StartsWith("Chao_lago"));   // emenda de pedaços / tampa de parede sob a laje   // emenda de pedaços do mesmo piso
    var V = m.vertices; var M = menor.localToWorldMatrix; int tirados = 0; var subs = new List<int[]>();
    for (int s = 0; s < m.subMeshCount; s++) {
      var T = m.GetTriangles(s); var nt = new List<int>(T.Length);
      for (int k = 0; k < T.Length; k += 3) {
        Vector3 p0 = M.MultiplyPoint3x4(V[T[k]]), p1 = M.MultiplyPoint3x4(V[T[k + 1]]), p2 = M.MultiplyPoint3x4(V[T[k + 2]]);
        var n = Vector3.Cross(p1 - p0, p2 - p0); bool deitado = n.sqrMagnitude > 1e-10f && Mathf.Abs(n.normalized.y) > 0.9f;
        bool colado = false;
        if (deitado) {
          colado = true;
          var amostras = soCentro ? new[] { (p0 + p1 + p2) / 3f } : new[] { (p0 + p1 + p2) / 3f, Vector3.Lerp((p0 + p1 + p2) / 3f, p0, 0.8f), Vector3.Lerp((p0 + p1 + p2) / 3f, p1, 0.8f), Vector3.Lerp((p0 + p1 + p2) / 3f, p2, 0.8f) };
          foreach (var q in amostras) {
            if (!col.Raycast(new Ray(q + Vector3.up * 0.5f, Vector3.down), out var h, 1.0f) || Mathf.Abs(h.point.y - q.y) > 0.02f) { colado = false; break; } }
        }
        if (colado) { tirados++; continue; }
        nt.Add(T[k]); nt.Add(T[k + 1]); nt.Add(T[k + 2]);
      }
      subs.Add(nt.ToArray());
    }
    if (tirados == 0) { log += $"sem área colada {menor.name}; "; continue; }
    var nova = Object.Instantiate(m); nova.name = m.name.EndsWith("_zf") ? m.name : m.name + "_zf"; for (int s = 0; s < subs.Count; s++) nova.SetTriangles(subs[s], s);
    var arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + nova.name.Replace("/", "_") + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nova, arq);
    desf[Cam(menor)] = AssetDatabase.GetAssetPath(m) + "#" + m.name;
    mf.sharedMesh = nova; var mc = menor.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == m) mc.sharedMesh = nova;
    feitos.Add(menor); nTri += tirados; log += $"{menor.name} -{tirados}; ";
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/zfight2_desfazer.json", desf.ToString());
  AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return $"duplicatas desligadas {nDup}; marcas subidas {nSob}; triângulos repetidos tirados {nTri}; pulados {nPula} | {log}";
}
static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
