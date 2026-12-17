// T22 integração — SÓ LÊ: fotos em MODO DE EDIÇÃO do salão (câmera temporária HideAndDontSave, apagada no fim; nunca em Play).
// Liga Interiores/Interior_barbearia só durante a foto (a cadeira do corte fica nele) e devolve como estava. ARG prefixo|nome,px,py,pz,ax,ay,az,fov;...
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
  var arg = "depois|porta,39.78,1.6,54.35,38.6,1.0,51.6,75;bancadas,38.2,1.5,54.2,37.6,1.0,51.4,60;espera,37.0,1.5,53.6,41.2,0.6,53.4,65;expositor,40.2,1.5,53.7,40.5,1.3,51.4,60;sala_alto,36.0,2.5,54.4,40,0.5,52,80;vitrine_de_fora,37.5,1.6,58.5,38.5,1.0,52.5,55;zoom_sofa,39.9,1.0,53.4,41.2,0.5,53.4,50;zoom_cadeiras,37.2,1.3,54.0,37.2,0.6,52.5,60;zoom_bancada_produtos,37.75,1.35,52.6,37.75,0.95,51.5,50".Split('|'); string pre = arg[0]; var ci = System.Globalization.CultureInfo.InvariantCulture;
  const string OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T22_barbearia_lowpoly/fotos_integracao/";
  System.IO.Directory.CreateDirectory(OUT);
  var sala = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t => t.name == "Interior_barbearia" && t.parent && t.parent.name == "Interiores" && t.gameObject.scene.IsValid());
  bool estava = sala && sala.gameObject.activeSelf; bool sujo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
  var go = new GameObject("t22i_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.enabled = false; c.nearClipPlane = 0.03f; c.farClipPlane = 300;
  string s = "";
  try {
    if (sala) sala.gameObject.SetActive(true);
    foreach (var v in arg[1].Split(';')) {
      var f = v.Split(','); float F(int i) => float.Parse(f[i], ci);
      go.transform.position = new Vector3(F(1), F(2), F(3)); go.transform.LookAt(new Vector3(F(4), F(5), F(6))); c.fieldOfView = F(7);
      int W = 1600, H = 1000; var rt = RenderTexture.GetTemporary(W, H, 24); c.targetTexture = rt; c.Render();
      RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
      var arq = OUT + pre + "_" + f[0] + ".png"; System.IO.File.WriteAllBytes(arq, t.EncodeToPNG()); s += arq + "\n";
      RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); }
  } finally { RenderTexture.active = null; Object.DestroyImmediate(go); if (sala) sala.gameObject.SetActive(estava);
 }
  return "sala=" + (sala ? sala.name : "nao achei") + " estava=" + estava + "\n" + s;
}}
