// 22/11/2026 (T27, Eduardo: "em primeira pessoa não dá nem pra ver a pipa"): prova da primeira pessoa empinando.
// ARG = "fp" | "tp" (troca a câmera) | "estado" | "vigia N nome" (grava a cada quadro por N s) | "ler nome".
// Mede: pitch/yaw da câmera, elevação da pipa vista do olho, a pipa na tela (viewport), se está dentro do quadro, distância em
// px entre a mão da linha e a pipa na tela, posição/linha/estado da pipa. Grava em tools/pedidos_2026-11-22/t27_primeira_pessoa_pipa/medidas/.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text; using PipaVerse;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t27_primeira_pessoa_pipa/medidas/";
  static double fim, t0; static string arq; static StringBuilder log = new StringBuilder(); static int ult = -1, quadros, dentro, comPipa;
  static float minX = 9, maxX = -9, minY = 9, maxY = -9, minElev = 999, maxElev = -999, minYaw = 999, maxYaw = -999;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static string Linha(Jogo j) {
    var rig = (CameraRig)G(j, "rig"); var pj = (Pipa)G(j, "pipa"); var jog = (Jogador)G(j, "jogador"); var cam = rig.camera;
    var p = pj.PosicaoVista; var olho = cam.transform.position; var d = p - olho; float h = new Vector2(d.x, d.z).magnitude;
    float elev = Mathf.Atan2(d.y, h) * Mathf.Rad2Deg; float az = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    var vp = cam.WorldToViewportPoint(p); bool na = vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1;
    var mao = cam.WorldToScreenPoint(jog.PosicaoMao()); var ps = cam.WorldToScreenPoint(p);
    float pxMao = mao.z > 0 && ps.z > 0 ? Vector2.Distance(mao, ps) : -1;
    bool ativa = pj.state == EstadoPipa.Voando || pj.state == EstadoPipa.Caida;
    if (ativa) { comPipa++; if (na) dentro++; minX = Mathf.Min(minX, vp.x); maxX = Mathf.Max(maxX, vp.x); minY = Mathf.Min(minY, vp.y); maxY = Mathf.Max(maxY, vp.y); minElev = Mathf.Min(minElev, elev); maxElev = Mathf.Max(maxElev, elev); minYaw = Mathf.Min(minYaw, az); maxYaw = Mathf.Max(maxYaw, az); }
    return $"fp={rig.primeiraPessoa} emp={G(j, "empinando")} pipa={pj.state} camPitch={rig.pitch * Mathf.Rad2Deg:F1} camYaw={rig.yaw * Mathf.Rad2Deg:F1} fov={cam.fieldOfView:F0} " +
      $"elevPipa={elev:F1} azPipa={az:F1} dist={d.magnitude:F1} alt={p.y - jog.Posicao.y:F1} linha={pj.lineLength:F1} tela=({vp.x:F2},{vp.y:F2},{vp.z:F1}) naTela={na} pxMao={pxMao:F0} tela={Screen.width}x{Screen.height}";
  }
  public static string Run() {
    var a = ARG.Split(' ');
    if (a[0] == "ler") return System.IO.File.Exists(D + a[1] + ".txt") ? System.IO.File.ReadAllText(D + a[1] + ".txt") : "sem log";
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<Jogo>(); if (j == null) return "sem Jogo";
    var rig = (CameraRig)G(j, "rig");
    if (a[0] == "fp") { rig.primeiraPessoa = true; return "fp " + Linha(j); }
    if (a[0] == "tp") { rig.primeiraPessoa = false; return "tp " + Linha(j); }
    if (a[0] == "estado") return Linha(j);
    System.IO.Directory.CreateDirectory(D); arq = D + a[2] + ".txt"; log.Clear(); quadros = dentro = comPipa = 0;
    minX = minY = 9; maxX = maxY = -9; minElev = minYaw = 999; maxElev = maxYaw = -999;
    t0 = EditorApplication.timeSinceStartup; fim = t0 + float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
    EditorApplication.update -= Q; EditorApplication.update += Q; return "vigiando " + ARG;
  }
  static void Q() {
    if (!Application.isPlaying || EditorApplication.timeSinceStartup >= fim) {
      EditorApplication.update -= Q;
      log.Insert(0, $"{System.DateTime.Now:dd/MM HH:mm:ss} quadros={quadros} comPipaNoAr={comPipa} pipaNaTela={dentro} ({(comPipa > 0 ? 100f * dentro / comPipa : 0):F0}%) " +
        $"telaX {minX:F2}..{maxX:F2} telaY {minY:F2}..{maxY:F2} elevPipa {minElev:F0}..{maxElev:F0} graus azimute {minYaw:F0}..{maxYaw:F0}\n");
      System.IO.File.WriteAllText(arq, log.ToString()); return;
    }
    if (Time.frameCount == ult) return; ult = Time.frameCount; quadros++;
    var j = Object.FindFirstObjectByType<Jogo>(); if (j == null) return;
    string s = Linha(j);
    if (quadros % 5 == 1) log.AppendLine($"{EditorApplication.timeSinceStartup - t0:F2} {s}");
  }
}
