// [08/10/2026] Eduardo #4: z-fighting em parede (auditoria_paredes.cs). Em cada par, a peça "de cima" (faixa, marcas, guarda-corpo,
// armário, parede encostada na pedra) é afastada 1,2 cm para fora ao longo das normais da própria malha (cópia _af2.asset).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var J = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/paredes_zfight.json"));
  var todos = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
  MeshFilter Achar(string cam, Vector3 ex) {
    var nome = cam.Split('/').Last(); MeshFilter melhor = null; float md = float.MaxValue;
    foreach (var m in todos) { if (m.name != nome) continue; var c = m.GetComponent<Collider>(); if (!c) continue; float d = (c.ClosestPoint(ex) - ex).sqrMagnitude; if (d < md) { md = d; melhor = m; } }
    return melhor; }
  bool Decal(string n) => n.Contains("Faixa") || n.Contains("Marcas") || n.Contains("Guarda_corpos") || n.StartsWith("Armario");
  var feitos = new HashSet<MeshFilter>(); var s = "";
  foreach (JArray it in J) {
    var par = ((string)it[0]).Split(new[] { " x " }, System.StringSplitOptions.None); var ex = new Vector3((float)it[2], (float)it[3], (float)it[4]);
    string alvo = Decal(par[0].Split('/').Last()) ? par[0] : Decal(par[1].Split('/').Last()) ? par[1] : (par[0].Contains("Paredes") ? par[0] : par[1].Contains("Paredes") ? par[1] : null);
    if (alvo == null) { s += "sem regra " + it[0] + "; "; continue; }
    var mf = Achar(alvo, ex); if (!mf || feitos.Contains(mf) || !mf.sharedMesh.isReadable) continue;
    var m = Object.Instantiate(mf.sharedMesh); m.name = mf.sharedMesh.name + "_af2"; var V = m.vertices; var N = m.normals;
    if (N == null || N.Length != V.Length) { m.RecalculateNormals(); N = m.normals; }
    var esc = mf.transform.lossyScale; float k = 0.012f / Mathf.Max(0.001f, (Mathf.Abs(esc.x) + Mathf.Abs(esc.y) + Mathf.Abs(esc.z)) / 3f);
    for (int i = 0; i < V.Length; i++) V[i] += N[i] * k;
    m.vertices = V; m.RecalculateBounds();
    var arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + m.name.Replace("/", "_").Replace(":", "_") + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(m, arq);
    var velho = mf.sharedMesh; Undo.RecordObject(mf, "af"); mf.sharedMesh = m; var mc = mf.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == velho) mc.sharedMesh = m;
    feitos.Add(mf); s += mf.name + "; "; }
  AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return $"afastadas {feitos.Count}: {s}"; } }
