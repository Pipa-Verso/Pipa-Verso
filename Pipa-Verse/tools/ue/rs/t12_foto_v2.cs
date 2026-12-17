using UnityEngine; using UnityEditor; using System.Reflection;
// T12 (21/10/2026, 2ª tentativa): fotos em MODO DE EDIÇÃO da porta do Hall com marcas TEMPORÁRIAS (apagadas no fim, nada é salvo):
// vermelho = BoxCollider das 6 folhas; verde = ponto do "E entrar no Hall da Fama"; azul = ponto do "E sair do Hall da Fama";
// anel fino = alcance de 2,2 m de cada um. Posições lidas das constantes compiladas do JogoHall (não digitadas à mão).
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: não fotografa";
  var F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  var J = typeof(PipaVerse.Jogo);
  float C(string n) => (float)J.GetField(n, F).GetRawConstantValue();
  float zFora = C("HALL_FORA_Z"), zDentro = C("HALL_DENTRO_Z"), alc = C("HALL_ALCANCE");
  var xs = (float[])J.GetField("HallPortasX", F).GetValue(null); var chao = J.GetMethod("ChaoHall", F);
  var go = new GameObject("t12_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 55; c.nearClipPlane = 0.05f; c.farClipPlane = 600;
  var marcas = new System.Collections.Generic.List<GameObject>();
  Material M(Color k) { var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.color = k; m.hideFlags = HideFlags.HideAndDontSave; return m; }
  var vermelho = M(new Color(1f, 0.1f, 0.1f)); var verde = M(new Color(0.1f, 0.95f, 0.2f)); var azul = M(new Color(0.15f, 0.45f, 1f));
  GameObject Prim(PrimitiveType t, Material m) { var g = GameObject.CreatePrimitive(t); g.hideFlags = HideFlags.HideAndDontSave; Object.DestroyImmediate(g.GetComponent<Collider>()); g.GetComponent<MeshRenderer>().sharedMaterial = m; marcas.Add(g); return g; }
  for (int i = 1; i <= 3; i++) foreach (var l in new[]{"a","b"}) {
    var p = GameObject.Find($"Hall_porta_vidro_{i}{l}"); if (p == null) continue; var bc = p.GetComponent<BoxCollider>(); if (bc == null) continue;
    var m = Prim(PrimitiveType.Cube, vermelho);
    m.transform.SetPositionAndRotation(p.transform.TransformPoint(bc.center), p.transform.rotation);
    m.transform.localScale = Vector3.Scale(bc.size, p.transform.lossyScale) + Vector3.one * 0.01f; }
  foreach (var x in xs) foreach (var (z, mat) in new[]{ (zFora, verde), (zDentro, azul) }) {
    float y = (float)chao.Invoke(null, new object[]{ x, z });
    var s = Prim(PrimitiveType.Sphere, mat); s.transform.position = new Vector3(x, y + 0.9f, z); s.transform.localScale = Vector3.one * 0.3f;
    var haste = Prim(PrimitiveType.Cylinder, mat); haste.transform.position = new Vector3(x, y + 0.45f, z); haste.transform.localScale = new Vector3(0.04f, 0.45f, 0.04f);
    for (int k = 0; k < 48; k++) { float a = k * Mathf.PI * 2f / 48f; var d = Prim(PrimitiveType.Cube, mat);
      d.transform.position = new Vector3(x + Mathf.Cos(a) * alc, y + 0.02f, z + Mathf.Sin(a) * alc); d.transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0); d.transform.localScale = new Vector3(0.05f, 0.03f, 0.3f); } }
  string saida = "";
  var vistas = new (string, Vector3, Vector3)[] {
    ("v2_fora_marcado", new Vector3(770f, 3.2f, 93.5f), new Vector3(770f, 0.9f, 101.6f)),
    ("v2_fora_alto", new Vector3(770f, 7.5f, 95.5f), new Vector3(770f, 0.3f, 102f)),
    ("v2_dentro_marcado", new Vector3(770f, 2.6f, 109.5f), new Vector3(770f, 0.9f, 101.6f)) };
  foreach (var (n, p, alvo) in vistas) {
    go.transform.position = p; go.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T12_hall_porta/fotos/" + n + ".png";
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  foreach (var m in marcas) Object.DestroyImmediate(m);
  Object.DestroyImmediate(vermelho); Object.DestroyImmediate(verde); Object.DestroyImmediate(azul); Object.DestroyImmediate(go); return saida;
}}
