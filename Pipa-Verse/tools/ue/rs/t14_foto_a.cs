using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  // foto em modo de edição (fora do Play): câmera temporária, apagada no fim. ARG: nome;px;py;pz;ax;ay;az
  var a = "dbg_q10;425.0;2.5;345.0;421.2;1.0;349.2;421.19;0.82;349.24".Split(';'); string nome = a[0];
  var p = new Vector3(float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture));
  var alvo = new Vector3(float.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[5], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[6], System.Globalization.CultureInfo.InvariantCulture));
  var go = new GameObject("t14_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 60; c.nearClipPlane = 0.05f; c.farClipPlane = 400;
  go.transform.position = p; go.transform.LookAt(alvo);
  // marcador da cápsula do jogador (opcional: a[7..9])
  GameObject cap = null;
  if (a.Length >= 10) { cap = GameObject.CreatePrimitive(PrimitiveType.Capsule); cap.hideFlags = HideFlags.HideAndDontSave; Object.DestroyImmediate(cap.GetComponent<Collider>());
    cap.transform.position = new Vector3(float.Parse(a[7], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[8], System.Globalization.CultureInfo.InvariantCulture) + 0.92f, float.Parse(a[9], System.Globalization.CultureInfo.InvariantCulture));
    cap.transform.localScale = new Vector3(0.64f, 0.92f, 0.64f);
    var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.color = new Color(1f, 0.2f, 0.1f); cap.GetComponent<Renderer>().sharedMaterial = m; }
  var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
  RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
  var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/provas/" + nome + ".png";
  System.IO.File.WriteAllBytes(f, t.EncodeToPNG());
  RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  if (cap) Object.DestroyImmediate(cap);
  Object.DestroyImmediate(go); return f;
}}
