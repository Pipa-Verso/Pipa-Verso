using UnityEngine; using UnityEditor; using System.Linq;
// T24 (21/10/2026): prova em MODO DE EDIÇÃO (fora do Play) da porta das 3 Reelo Skate. Varre a cápsula do jogador (raio 0,32,
// altura 1,8) da rua (z local +4) para dentro da loja pelo meio da porta; põe uma cápsula temporária VERMELHA onde ela para
// (ou 1,5 m dentro, se passar) e fotografa da rua e de cima. Câmera e cápsula temporárias (DontSave), apagadas no fim; a cena
// não é salva. ARG = antes|depois.
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: Play";
    Physics.SyncTransforms();
    string tag = "depois", dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T24_loja_skate/provas/";
    System.IO.Directory.CreateDirectory(dir);
    var raiz = GameObject.Find("Lojas_Rodas"); if (!raiz) return "sem Lojas_Rodas";
    string saida = "";
    var go = new GameObject("t24_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
    c.fieldOfView = 55; c.nearClipPlane = 0.1f; c.farClipPlane = 400;
    var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule); cap.hideFlags = HideFlags.HideAndDontSave; Object.DestroyImmediate(cap.GetComponent<Collider>());
    var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")); mat.color = new Color(1f, 0.05f, 0.05f); mat.hideFlags = HideFlags.HideAndDontSave;
    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 0.05f, 0.05f));
    cap.GetComponent<MeshRenderer>().sharedMaterial = mat; cap.transform.localScale = new Vector3(0.64f, 0.9f, 0.64f);
    try {
      foreach (Transform pf in raiz.transform) {
        if (!pf.name.StartsWith("PF_loja_skate_")) continue;
        var a = pf.TransformPoint(new Vector3(0, 0.57f, 4f)); var b = pf.TransformPoint(new Vector3(0, 1.48f, 4f));
        float dist = 5.5f; string bateu = "nada (entra até 1,5 m dentro)";
        var hits = Physics.CapsuleCastAll(a, b, 0.32f, -pf.forward, dist, ~0, QueryTriggerInteraction.Ignore).Where(h => h.distance > 0f).OrderBy(h => h.distance).ToArray();
        float d = dist; if (hits.Length > 0) { d = hits[0].distance; bateu = hits[0].collider.name + " (" + (hits[0].collider.transform.parent ? hits[0].collider.transform.parent.name : "") + ")"; }
        float zPara = 4f - d;
        cap.transform.position = pf.TransformPoint(new Vector3(0, 0.25f + 0.9f, zPara)); cap.transform.rotation = pf.rotation;
        saida += $"{pf.name}: cápsula para em z local {zPara:F2} (vidro/porta em z 0,07) — bateu em {bateu}\n";
        foreach (var (n, p, alvo) in new[] { ("rua", new Vector3(0, 2.4f, 7.5f), new Vector3(0, 1.1f, -0.5f)), ("cima", new Vector3(0.01f, 9f, 1.2f), new Vector3(0, 0, 0.6f)) }) {
          go.transform.position = pf.TransformPoint(p); go.transform.LookAt(pf.TransformPoint(alvo), pf.forward * -1f);
          if (n == "rua") go.transform.LookAt(pf.TransformPoint(alvo), Vector3.up);
          var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
          RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
          var f = dir + tag + "_" + pf.name.Replace("PF_loja_skate_", "") + "_" + n + ".png";
          System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += "  " + f + "\n";
          RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
        }
      }
    } finally { Object.DestroyImmediate(go); Object.DestroyImmediate(cap); Object.DestroyImmediate(mat); }
    return saida;
  }
}
