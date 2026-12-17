// T7 (20/10/2026): varre o que fica DENTRO da pista nova da rua curvada (eixo de tools/agentes_20-10/T7_rua_curva/saida/eixo_novo.json):
// renderers com vértice a < 3,5 m do eixo (pista) ou 3,5–5,5 m (calçada), entre −0,3 e +4 m acima da rua. ARG "mover" = afasta
// os PosteEnergia_LN_* que estão a < 4,0 m para 4,0 m do eixo (y = calçada). Só lê (ou só move postes); salva a cena só em "mover".
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/saida/eixo_novo.json"));
    var C = ((JArray)J["C"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToArray(); var Z = ((JArray)J["z"]).Select(q => (float)q).ToArray();
    (float d, float z, Vector2 pr) Perto(Vector2 p) { float bd = 1e9f, bz = 0; Vector2 bp = default;
      for (int i = 1; i < C.Length; i++) { var ab = C[i] - C[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(p - C[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f)); var q = C[i - 1] + ab * t; float d = (q - p).magnitude; if (d < bd) { bd = d; bz = Mathf.Lerp(Z[i - 1], Z[i], t); bp = q; } }
      return (bd, bz, bp); }
    bool mover = "@ARG@" == "mover"; var sb = new System.Text.StringBuilder(); int movidos = 0;
    var bx = new Bounds(new Vector3(-50, 5, 305), new Vector3(150, 40, 110));
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!r.bounds.Intersects(bx)) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
      string cam = r.name; for (var p = r.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
      if (cam.Contains("MalhaViaria/") || cam.Contains("Patamar_") || cam.Contains("Chao_Nivel") || cam.StartsWith("TrafegoCidade") || cam.Contains("Bairro_LajeNova/Asfalto") || cam.Contains("Bairro_LajeNova/Calcadas")) continue;
      var V = mf.sharedMesh.vertices; float dmin = 1e9f; float yv = 0; int passo = Mathf.Max(1, V.Length / 4000);
      for (int i = 0; i < V.Length; i += passo) { var w = r.transform.TransformPoint(V[i]); var (d, z, _) = Perto(new Vector2(w.x, w.z)); if (d > 6f) continue; float h = w.y - (z + 0.02f); if (h < -0.3f || h > 4f) continue; if (d < dmin) { dmin = d; yv = h; } }
      if (dmin > 5.5f) continue;
      sb.Append($"{(dmin < 3.5f ? "PISTA" : "calcada")}\t{dmin:F2}\t{yv:F2}\t{cam}\n");
      if (mover && cam.Contains("PosteEnergia_LN_") && dmin < 4.0f) {
        var t = r.transform; while (t.parent && !t.parent.name.StartsWith("Bairro_")) t = t.parent;
        var (d, z, pr) = Perto(new Vector2(t.position.x, t.position.z)); var dir = (new Vector2(t.position.x, t.position.z) - pr).normalized;
        var novo = pr + dir * (d + (4.0f - dmin)); Undo.RecordObject(t, "T7"); t.position = new Vector3(novo.x, z + 0.15f, novo.y); EditorUtility.SetDirty(t); movidos++;
        sb.Append($"  movido {t.name} {d:F2} -> {(d + 4.0f - dmin):F2} m do eixo\n"); }
    }
    if (mover && movidos > 0) { var c = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(c); sb.Append("salva=" + EditorSceneManager.SaveScene(c) + "\n"); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/saida/varredura_" + (mover ? "mover" : "ler") + ".tsv", sb.ToString());
    return $"ok movidos={movidos} linhas={sb.ToString().Split('\n').Length - 1}";
  }
}
