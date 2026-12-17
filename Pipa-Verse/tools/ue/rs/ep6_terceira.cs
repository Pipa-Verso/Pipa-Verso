// 04/12/2026 (ep. 6, gravação): SÓ NO PLAY. Câmera do jogo em 3ª pessoa atrás do jogador (distância 7 m, FOV 42) a cada quadro, no
// Update (antes do LateUpdate do ep6_enquadrar, que gira a mira e abre o FOV para as duas pipas ficarem no quadro). Rodar de novo desliga.
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; const string K = "ep6_terceira_on";
  public static string Run() { if (!Application.isPlaying) return "fora";
    if (System.AppDomain.CurrentDomain.GetData(K) is bool on && on) { System.AppDomain.CurrentDomain.SetData(K, false); return "3ª pessoa desligada"; }
    System.AppDomain.CurrentDomain.SetData(K, true);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j.StartCoroutine(Laco(j)); return "3ª pessoa ligada (dist 7, fov 42)"; }
  static IEnumerator Laco(PipaVerse.Jogo j) { var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
    while (System.AppDomain.CurrentDomain.GetData(K) is bool on && on) { rig.primeiraPessoa = false; rig.distancia = 7f; rig.camera.fieldOfView = 42f; yield return null; }
    rig.camera.fieldOfView = 60f; }
}
