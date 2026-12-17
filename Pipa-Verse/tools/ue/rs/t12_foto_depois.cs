using UnityEngine; using UnityEditor;
// T12 (21/10/2026): fotos em MODO DE EDIÇÃO da porta do Hall da Fama (câmera temporária apagada no fim). depois = antes/depois.
// Na foto "colisores" os colisores das portas aparecem como caixas vermelhas temporárias (apagadas antes de sair, nada é salvo).
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: não fotografa";
  var go = new GameObject("t12_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 55; c.nearClipPlane = 0.1f; c.farClipPlane = 600;
  var marcas = new System.Collections.Generic.List<GameObject>();
  var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.color = new Color(1f, 0.1f, 0.1f);
  for (int i = 1; i <= 3; i++) foreach (var l in new[]{"a","b"}) {
    var p = GameObject.Find($"Hall_porta_vidro_{i}{l}"); if (p == null) continue; var bc = p.GetComponent<BoxCollider>(); if (bc == null) continue;
    var m = GameObject.CreatePrimitive(PrimitiveType.Cube); m.hideFlags = HideFlags.HideAndDontSave; Object.DestroyImmediate(m.GetComponent<Collider>());
    m.transform.SetPositionAndRotation(p.transform.TransformPoint(bc.center), p.transform.rotation);
    m.transform.localScale = Vector3.Scale(bc.size, p.transform.lossyScale) + Vector3.one * 0.02f; m.GetComponent<MeshRenderer>().sharedMaterial = mat; m.SetActive(false); marcas.Add(m); }
  string saida = "";
  var vistas = new (string, Vector3, Vector3, bool)[] {
    ("fora", new Vector3(770f, 2.6f, 92.5f), new Vector3(770f, 1.4f, 101.6f), false),
    ("fora_perto", new Vector3(767.0f, 1.7f, 98.6f), new Vector3(768.5f, 1.2f, 101.6f), false),
    ("dentro", new Vector3(770f, 2.3f, 109f), new Vector3(770f, 1.2f, 101.6f), false),
    ("colisores", new Vector3(770f, 2.6f, 94.5f), new Vector3(770f, 1.3f, 101.6f), true) };
  foreach (var (n, p, alvo, mostrar) in vistas) {
    foreach (var m in marcas) m.SetActive(mostrar);
    if (mostrar && marcas.Count == 0) continue;
    go.transform.position = p; go.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T12_hall_porta/fotos/depois_" + n + ".png";
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  foreach (var m in marcas) Object.DestroyImmediate(m);
  Object.DestroyImmediate(mat); Object.DestroyImmediate(go); return saida;
}}
