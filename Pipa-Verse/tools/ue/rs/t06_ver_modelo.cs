// t06 (janelas acesas à noite), em Play. ARG: "hora H" | "info" | "ir px;py;pz;ax;ay;az" (jogador em p olhando para a) | "on" | "off"
using UnityEngine; using System.Reflection; using PipaVerse;
public static class Script {
  const string ARG = "@ARG@"; static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    if (ARG.StartsWith("hora ")) { CicloDiaNoite.DefinirHora(float.Parse(ARG.Substring(5), ci)); return "hora " + CicloDiaNoite.Hora + " noite " + CicloDiaNoite.Noite; }
    var jn = Object.FindFirstObjectByType<JanelasNoite>(FindObjectsInactive.Include);
    if (ARG == "on" || ARG == "off") { if (jn == null) return "sem JanelasNoite"; jn.enabled = ARG == "on"; return "JanelasNoite " + ARG; }
    if (ARG.StartsWith("ir ")) {
      var a = ARG.Substring(3).Split(';'); System.Func<int, float> f = i => float.Parse(a[i], ci);
      var j = Object.FindFirstObjectByType<Jogo>(); var jog = (Jogador)typeof(Jogo).GetField("jogador", F).GetValue(j);
      var p = new Vector3(f(0), f(1), f(2)); var alvo = new Vector3(f(3), f(4), f(5));
      if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 20f)) p.y = h.point.y + 0.05f;
      jog.Teleportar(p);
      var rig = (CameraRig)typeof(Jogo).GetField("rig", F).GetValue(j);
      float dx = alvo.x - p.x, dz = alvo.z - p.z; rig.yaw = Mathf.Atan2(dx, -dz);
      rig.pitch = Mathf.Atan2(alvo.y - (p.y + 1.62f), Mathf.Sqrt(dx * dx + dz * dz)) * 0.95f;
      var d = alvo - p; d.y = 0; jog.facing = Tri.YawDe(d); jog.transform.rotation = Tri.Rot(jog.facing);
      return "jogador em " + p;
    }
    return $"hora {CicloDiaNoite.Hora:F2} noite {CicloDiaNoite.Noite:F2} | janelas: existe={(jn != null)} ativo={(jn != null && jn.enabled)} medidas {JanelasNoite.Medidas} sorteadas {JanelasNoite.Sorteadas} acesas {JanelasNoite.AcesasAgora} desenhadas {JanelasNoite.DesenhadasUltimo} | cam {(Camera.main ? Camera.main.transform.position.ToString() : "-")}";
  }
}
