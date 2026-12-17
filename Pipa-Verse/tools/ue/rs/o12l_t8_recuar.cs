// O12L (16/11, ordem do Eduardo "nenhuma construção na rua — vale para a T8_Recepcao"): recua SÓ a frente do volume de entrada da
// T8 (T8_Recepcao) até 0,3 m atrás da borda do asfalto. A torre não se mexe: na malha, só os vértices da faixa da frente (z < Z_FRENTE)
// andam +D em z (fachada, porta, marquise e letreiro vão juntos; as paredes laterais encurtam D). Malha nova em
// Assets/PipaVerse/Cenario/LowPoly_Predios/T8/ (a original do FBX fica intacta), no MeshFilter e no MeshCollider. As portas de vidro e
// o que mais do Elevador_T8 estiver na faixa da frente andam +D. ARG: "listar" | "aplicar". Não grava a cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@"; const float Z_FRENTE = 364.6f, FOLGA = 0.3f; const string PASTA = "Assets/PipaVerse/Cenario/LowPoly_Predios/T8";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var sb = new StringBuilder();
    var rec = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.name == "T8_Recepcao");
    var torre = rec.parent; var mf = rec.GetComponent<MeshFilter>(); var mc = rec.GetComponent<MeshCollider>(); var m0 = mf.sharedMesh;
    var w = m0.vertices.Select(v => rec.TransformPoint(v)).ToArray();
    float frente = w.Where(v => v.y < 6f).Min(v => v.z); float xmin = w.Where(v => v.z < Z_FRENTE).Min(v => v.x), xmax = w.Where(v => v.z < Z_FRENTE).Max(v => v.x);
    // borda do asfalto na frente: em cada x, o maior z onde o chão de cima (fora a T8) ainda é asfalto
    float borda = float.NegativeInfinity;
    for (float x = xmin; x <= xmax + 0.01f; x += 0.25f) for (float z = frente - 1f; z <= Z_FRENTE + 2f; z += 0.05f) {
      var hs = Physics.RaycastAll(new Vector3(x, 30f, z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(torre) && h.collider.bounds.size.y < 2f).OrderBy(h => h.distance).ToList();
      if (hs.Count > 0 && hs[0].collider.name.StartsWith("Asfalto") && !hs[0].collider.name.StartsWith("Asfalto_base")) borda = Mathf.Max(borda, z); }
    float D = Mathf.Max(0f, borda + FOLGA - frente); D = Mathf.Ceil(D * 100f) / 100f;
    int nv = w.Count(v => v.z < Z_FRENTE);
    sb.Append($"T8_Recepcao: frente z {frente:F2}, borda do asfalto z {borda:F2}, recuo D = {D:F2} m ({nv} de {w.Length} vértices na faixa da frente; nada entre {w.Where(v => v.z < Z_FRENTE).Max(v => v.z):F2} e {w.Where(v => v.z >= Z_FRENTE).Min(v => v.z):F2})\n");
    var outros = torre.GetComponentsInChildren<Transform>(true).Where(t => t != rec && t.GetComponent<Renderer>() != null && t.GetComponent<Renderer>().bounds.max.z < Z_FRENTE + 0.2f && t.GetComponent<Renderer>().bounds.min.y < 8f).ToList();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("T8_") && t != rec && !outros.Contains(t))) { var r = t.GetComponent<Renderer>(); if (r != null && r.bounds.max.z < Z_FRENTE + 0.2f && r.bounds.min.y < 8f) outros.Add(t); }
    foreach (var t in outros) sb.Append($"  junto: {t.name} (pai {t.parent?.name}) {t.GetComponent<Renderer>().bounds.min:F2}..{t.GetComponent<Renderer>().bounds.max:F2}\n");
    if (ARG != "aplicar" || D <= 0f) return sb.ToString();
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/LowPoly_Predios", "T8");
    var m1 = Object.Instantiate(m0); m1.name = "T8_Recepcao_recuada_o12l";
    var vs = m0.vertices; var nov = new Vector3[vs.Length];
    for (int i = 0; i < vs.Length; i++) { var p = w[i]; if (p.z < Z_FRENTE) p.z += D; nov[i] = rec.InverseTransformPoint(p); }
    m1.vertices = nov; m1.RecalculateBounds();
    var cam = PASTA + "/T8_Recepcao_recuada_o12l.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(cam) != null) AssetDatabase.DeleteAsset(cam);
    AssetDatabase.CreateAsset(m1, cam);
    Undo.RecordObject(mf, "o12l"); mf.sharedMesh = m1; if (mc != null) { Undo.RecordObject(mc, "o12l"); mc.sharedMesh = m1; }
    foreach (var t in outros) { Undo.RecordObject(t, "o12l"); t.position += new Vector3(0, 0, D); }
    AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    sb.Append($"APLICADO: malha {cam}; frente nova z {frente + D:F2}; {outros.Count} peças andaram {D:F2} m");
    return sb.ToString();
  }
}
