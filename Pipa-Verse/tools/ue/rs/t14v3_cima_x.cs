using UnityEngine; using System.Linq; using System.Text;
// T14 v3, SÓ LEITURA: foto de cima (modo de edição) de uma árvore colada em prédio + medidas: vão do tronco à parede, distância ao
// meio-fio (onde a calçada acaba) e se o tronco encosta em outro objeto. ARG: caminho_da_arvore;nome
public static class Script { public static string Run() {
  var a = "ReeloCityBairros/Bairro_Centro/Palmeira_362;Palmeira_362".Split(';'); var g = GameObject.Find(a[0]); if (!g) return "sem " + a[0]; int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  var cap = g.GetComponent<CapsuleCollider>(); var b = cap.bounds; var c = new Vector3(b.center.x, b.min.y, b.center.z); float r = Mathf.Max(b.extents.x, b.extents.z);
  var sb = new StringBuilder($"{a[1]} tronco=({c.x:F2};{c.y:F2};{c.z:F2}) raio={r:F2}; ");
  float parede = 99; string pn = ""; Vector3 dirP = Vector3.zero;
  for (int k = 0; k < 72; k++) { var d = Quaternion.Euler(0, k * 5, 0) * Vector3.forward;
    foreach (var h in Physics.RaycastAll(c + Vector3.up * 1.0f + d * (r + 0.01f), d, 5f, MASK, QueryTriggerInteraction.Ignore)) if (h.collider != cap && h.collider.bounds.size.y > 2f && h.distance < parede) { parede = h.distance; pn = h.collider.name; dirP = d; } }
  sb.Append($"vao_ate_parede={parede:F2}m ({pn}); ");
  float mf = 99; for (int k = 0; k < 72; k++) { var d = Quaternion.Euler(0, k * 5, 0) * Vector3.forward; float y0 = c.y;
    for (float s = r; s < 6f; s += 0.05f) { if (!Physics.Raycast(c + d * s + Vector3.up * 1.5f, Vector3.down, out var h, 3f, MASK, QueryTriggerInteraction.Ignore)) break; if (h.collider.bounds.size.y > 2f) break; if (y0 - h.point.y > 0.08f) { mf = Mathf.Min(mf, s - r); break; } } }
  sb.Append($"tronco_ate_meio_fio={mf:F2}m; chao_sob_o_tronco=[");
  for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; if (Physics.Raycast(c + d * r + Vector3.up * 1.5f, Vector3.down, out var h, 3f, MASK, QueryTriggerInteraction.Ignore)) sb.Append($"{k * 45}:{h.collider.name}@{h.point.y:F2} "); }
  sb.Append("]; ");
  var enc = Physics.OverlapCapsule(c + Vector3.up * (r + 0.05f), c + Vector3.up * 2.5f, r + 0.01f, MASK, QueryTriggerInteraction.Ignore).Where(x => x != cap && x.bounds.size.y > 0.3f && !x.name.StartsWith("Calcada") && !x.name.StartsWith("Chao") && !x.name.StartsWith("Asfalto")).Select(x => x.name).ToArray();
  sb.Append($"tronco_encosta_em=[{string.Join(",", enc)}]");
  var camgo = new GameObject("t14_cam_tmp"); camgo.hideFlags = HideFlags.HideAndDontSave; var cam = camgo.AddComponent<Camera>(); cam.fieldOfView = 50; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200;
  camgo.transform.position = c + Vector3.up * 6f; camgo.transform.rotation = Quaternion.Euler(90, 0, 0);
  var copa = g.GetComponentsInChildren<Renderer>().Where(x => x.enabled).ToList();
  foreach (var x in copa) x.enabled = false;   // só na foto: esconde a árvore inteira; o disco marrom marca o tronco
  var m = GameObject.CreatePrimitive(PrimitiveType.Cylinder); m.hideFlags = HideFlags.HideAndDontSave; Object.DestroyImmediate(m.GetComponent<Collider>());
  m.transform.localScale = new Vector3(0.64f, 0.02f, 0.64f); var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.color = new Color(0.1f, 0.85f, 0.2f); m.GetComponent<Renderer>().sharedMaterial = mat;
  m.transform.position = c + dirP * (r + parede * 0.5f) + Vector3.up * 0.3f;
  var tr = GameObject.CreatePrimitive(PrimitiveType.Cylinder); tr.hideFlags = HideFlags.HideAndDontSave; Object.DestroyImmediate(tr.GetComponent<Collider>());
  tr.transform.position = c + Vector3.up * 0.3f; tr.transform.localScale = new Vector3(2 * r, 0.02f, 2 * r); var mt = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mt.color = new Color(0.55f, 0.3f, 0.1f); tr.GetComponent<Renderer>().sharedMaterial = mt;   // disco verde = largura da cápsula do jogador (0,64 m) no vão
  var rt = RenderTexture.GetTemporary(1400, 1000, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
  var tx = new Texture2D(1400, 1000, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1400, 1000), 0, 0); tx.Apply();
  System.IO.File.WriteAllBytes($"D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/provas/v3_cima_{a[1]}.png", tx.EncodeToPNG());
  RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
  foreach (var x in copa) x.enabled = true; Object.DestroyImmediate(m); Object.DestroyImmediate(tr); Object.DestroyImmediate(camgo);
  System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/provas/v3_resultado.txt", sb + "\n");
  return sb.ToString().Replace("\"", "'");
}}
