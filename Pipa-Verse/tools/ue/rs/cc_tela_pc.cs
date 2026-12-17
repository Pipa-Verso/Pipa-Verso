// CC tela-computador (05/11/2026): prova da tela do PC do quarto do Prólogo (adulto). Não grava cena nem save.
// ARG: ini | info | mirar_jogo | mirar_perto | zoom_<fov> | foto_<nome> | brilho_<fator>
using UnityEngine; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/tela-computador-2026-11-05/";
  static Renderer AcharPC(out Transform sala) {
    sala = null; var raiz = GameObject.Find("Interiores"); if (raiz == null) return null;
    sala = raiz.transform.Find("Interior_prologo_adulto"); if (sala == null) return null;
    foreach (var r in sala.GetComponentsInChildren<Renderer>(true))
      foreach (var m in r.sharedMaterials) if (m != null && m.name.StartsWith("material_0_compr")) return r;
    return null;
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
    if (ARG == "ini") { PipaVerse.Demo.EstadoDemo.SemGravar = true; typeof(PipaVerse.Jogo).GetMethod("IniciarPrologo", F).Invoke(j, null); typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true); return "prólogo iniciado"; }
    var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    Transform sala; var pc = AcharPC(out sala);
    if (pc == null) return "PC não achado (sala " + (sala != null ? sala.gameObject.activeInHierarchy.ToString() : "null") + ")";
    var mat = pc.sharedMaterial;
    // tela: plano y=0,7986 no espaço da malha, x -1,4617..3,2423, z 1,1396..3,5901 (Quarto_Adulto.glb, malha Object_1.002)
    var t = pc.transform;
    Vector3 c = t.TransformPoint(new Vector3(-(-1.4617f + 3.2423f) / 2, 0.7986f, (1.1396f + 3.5901f) / 2));   // glTFast inverte o x do glTF
    Vector3 n = t.TransformDirection(Vector3.up).normalized;   // normal da tela (sinal acertado pela entrada)
    var ent = sala.Find("entrada");
    if (Vector3.Dot(ent.position - c, n) < 0) n = -n;
    string info = $"pc={pc.name} mat={mat.name} cor={(mat.GetTexture("baseColorTexture") != null ? mat.GetTexture("baseColorTexture").name + " " + mat.GetTexture("baseColorTexture").width : "-")} emi={(mat.GetTexture("emissiveTexture") != null ? mat.GetTexture("emissiveTexture").name + " " + mat.GetTexture("emissiveTexture").width : "-")} emiF={(mat.HasProperty("emissiveFactor") ? mat.GetColor("emissiveFactor").ToString() : "-")} centroTela={c} normal={n} larguraTela={(t.TransformVector(new Vector3(4.704f, 0, 0))).magnitude:F3} entrada={ent.position} cam={rig.camera.transform.position} distCam={(rig.camera.transform.position - c).magnitude:F2}";
    if (ARG.StartsWith("mirar_")) {
      Vector3 olho;
      if (ARG == "mirar_perto") {
        Vector3 h = new Vector3(n.x, 0, n.z).normalized; Vector3 pes = c + h * 0.85f; pes.y = ent.position.y;
        jog.Teleportar(pes); olho = pes + Vector3.up * 1.62f;
      } else if (ARG == "mirar_jogo") { jog.Teleportar(ent.position); olho = ent.position + Vector3.up * 1.62f; }
      else olho = rig.camera.transform.position;   // mirar_fino: corrige pela posição real da câmera
      Vector3 d = c - olho;
      rig.primeiraPessoa = true;
      rig.yaw = Mathf.Atan2(d.x, -d.z); rig.pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude);
      return ARG + " olho=" + olho + " dist=" + d.magnitude.ToString("F2") + " | " + info;
    }
    if (ARG.StartsWith("brilho_")) {
      float f = float.Parse(ARG.Substring(7), System.Globalization.CultureInfo.InvariantCulture);
      pc.material.SetColor("emissiveFactor", new Color(f, f, f, 1));   // instância só no Play (teste do valor)
      return "brilho " + f + " | " + info;
    }
    if (ARG.StartsWith("zoom_")) {   // perto = a mesma câmera do jogo com a lente fechada (sem câmera nova); zoom_60 devolve
      float fov = float.Parse(ARG.Substring(5), System.Globalization.CultureInfo.InvariantCulture);
      string antes = rig.camera.fieldOfView.ToString("F1"); rig.camera.fieldOfView = fov; return "fov " + antes + " -> " + fov + " | " + info;
    }
    if (ARG.StartsWith("foto_")) { ScreenCapture.CaptureScreenshot(PASTA + ARG.Substring(5) + ".png"); return "foto " + ARG.Substring(5) + " | " + info; }
    return info;
  }
}
