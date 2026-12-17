using UnityEngine;
public static class Script { public static string Run() {
  var sala = GameObject.Find("Interiores").transform.Find("Interior_casa"); int n = 0;
  foreach (var c in sala.GetComponentsInChildren<Collider>()) if (PipaVerse.GTA4.ColisaoCamera.Atravessa(c)) n++;
  var a = sala.GetComponentsInParent<PipaVerse.GTA4.CameraAtravessa>(true).Length + sala.GetComponentsInChildren<PipaVerse.GTA4.CameraAtravessa>(true).Length;
  return $"atravessáveis na casa: {n}; CameraAtravessa: {a}; total {PipaVerse.GTA4.ColisaoCamera.Quantos}"; } }
