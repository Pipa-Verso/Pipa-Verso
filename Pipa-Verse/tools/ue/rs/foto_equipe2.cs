// 16/10/2026: segunda parte da foto — bandeira na mão do Digo, câmera, PNG cru em tools/historia/foto_equipe/
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var d = ((PipaVerse.Demo.Missao)T.GetField("missao", F).GetValue(j)).digo;
  Transform mao = null, cabecaJ = null, cabecaD = null;
  foreach (var a in d.GetComponentsInChildren<Animator>()) if (a.isHuman) { mao = a.GetBoneTransform(HumanBodyBones.RightHand); cabecaD = a.GetBoneTransform(HumanBodyBones.Head); if (mao) break; }
  foreach (var a in jog.GetComponentsInChildren<Animator>()) if (a.isHuman && a.gameObject.activeInHierarchy) { cabecaJ = a.GetBoneTransform(HumanBodyBones.Head); if (cabecaJ) break; }
  Transform Osso(Transform r, string n) { foreach (var t in r.GetComponentsInChildren<Transform>()) if (t.name.EndsWith(n) || t.name.Contains(n + "_")) return t; return null; }
  if (mao == null) mao = Osso(d.transform, "RightHand"); if (cabecaD == null) cabecaD = Osso(d.transform, "Head");
  if (cabecaJ == null) cabecaJ = Osso(jog.transform, "Head");
  if (mao == null || cabecaJ == null || cabecaD == null) return $"sem ossos mao={mao} cJ={cabecaJ} cD={cabecaD}";
  var raiz = new GameObject("FotoEquipe_temp");
  // bandeira: mastro de bambu na mão direita do Digo + pano desbotado com o nome borrado (ilegível)
  float chaoY = d.transform.position.y;
  var mastro = GameObject.CreatePrimitive(PrimitiveType.Cylinder); mastro.transform.SetParent(raiz.transform);
  Object.Destroy(mastro.GetComponent<Collider>());
  var baseM = mao.position + Vector3.down * 0.85f; float alt = 1.65f;   // o mastro passa pela mão do Digo
  mastro.transform.position = baseM + Vector3.up * alt * 0.5f; mastro.transform.localScale = new Vector3(0.025f, alt * 0.5f, 0.025f);
  var mm = new Material(Shader.Find("Universal Render Pipeline/Lit")); mm.color = new Color(0.62f, 0.52f, 0.33f); mastro.GetComponent<Renderer>().material = mm;
  var pano = GameObject.CreatePrimitive(PrimitiveType.Quad); pano.transform.SetParent(raiz.transform);
  Object.Destroy(pano.GetComponent<Collider>());
  pano.transform.position = baseM + Vector3.up * (alt - 0.24f) + Vector3.right * 0.37f + Vector3.forward * 0.02f; pano.transform.rotation = Quaternion.LookRotation(-Vector3.forward); pano.transform.localScale = new Vector3(0.72f, 0.46f, 1f);
  var tex = new Texture2D(256, 166); var rnd = new System.Random(7);
  for (int y = 0; y < tex.height; y++) for (int x = 0; x < tex.width; x++)
  {
    var cor = y > 128 || y < 22 ? new Color(0.16f, 0.27f, 0.55f) : new Color(0.97f, 0.94f, 0.86f);   // pano creme com barras azuis (cores da equipe: a definir)
    bool letra = y > 62 && y < 92 && x > 30 && x < 226 && ((x / 9) % 3 != 2) && rnd.NextDouble() < 0.55;   // nome apagado: manchas
    if (letra) cor = Color.Lerp(cor, new Color(0.25f, 0.18f, 0.2f), 0.45f);
    tex.SetPixel(x, y, cor);
  }
  tex.Apply();
  var mp = new Material(Shader.Find("Universal Render Pipeline/Lit")); mp.mainTexture = tex; mp.SetFloat("_Cull", 0f); pano.GetComponent<Renderer>().material = mp;
  // câmera da foto: de frente para os dois, altura do peito, um pouco abaixo (foto tirada por outra criança)
  var meio = (cabecaJ.position + cabecaD.position) * 0.5f;
  var go = new GameObject("CamFoto"); go.transform.SetParent(raiz.transform);
  var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 38f; cam.nearClipPlane = 0.05f;
  cam.transform.position = meio + Vector3.forward * 3.5f + Vector3.down * 0.25f + Vector3.right * 0.15f;
  cam.transform.rotation = Quaternion.LookRotation(meio + Vector3.down * 0.3f + Vector3.right * 0.15f - cam.transform.position);
  var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
  cam.targetTexture = rt; cam.Render();
  RenderTexture.active = rt; var img = new Texture2D(1200, 800, TextureFormat.RGB24, false); img.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); img.Apply(); RenderTexture.active = null;
  var dir = @"D:\Pipa Verse\Pipa-Verse\tools\historia\foto_equipe"; System.IO.Directory.CreateDirectory(dir);
  System.IO.File.WriteAllBytes(dir + @"\foto_crua.png", img.EncodeToPNG());
  var vJ = cam.WorldToViewportPoint(cabecaJ.position + Vector3.up * 0.08f); var vD = cam.WorldToViewportPoint(cabecaD.position);
  cam.targetTexture = null; rt.Release(); Object.Destroy(raiz);
  return $"foto ok rostoJogador={vJ.x:F3};{vJ.y:F3} rostoDigo={vD.x:F3};{vD.y:F3}";
} }
