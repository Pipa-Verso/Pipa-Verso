// t01 (12/11): em Play. ARG = "<pista>;<qp>;<lado>" (pista vila|laje|centro, qp L|O, lado +|-). Põe o jogador no flat da pista
// perto do quarter pipe e a câmera principal (CameraCinema desligado, como camera_soltar.cs) olhando a lateral do quarter.
// Diz qual malha cada pista está usando e se a lateral tem face (raio da câmera até o centro da lateral).
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(';'); var pf = GameObject.Find("PF_pista_skate_" + a[0]); if (!pf) return "não achei PF_pista_skate_" + a[0];
  var mf = pf.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.sharedMesh && m.sharedMesh.name.StartsWith("SM_Concreto_PISTA_SkateReelo"));
  if (!mf) return "sem malha de concreto";
  var t = mf.transform; bool leste = a[1] == "L"; float s = a[2] == "+" ? 1 : -1;
  float zl = s * (leste ? 4f : 5f), xm = leste ? 14.0f : -14.6f;   // centro da lateral (local)
  var alvo = t.TransformPoint(new Vector3(xm, 0.6f, zl));
  var cam = t.TransformPoint(new Vector3(leste ? 8.0f : -8.0f, 1.6f, zl + s * 4.5f));
  var jogPos = t.TransformPoint(new Vector3(leste ? 9.0f : -9.0f, 0.1f, zl + s * 2.5f));
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j) j.Teleportar(jogPos);
  var c = Camera.main; var cc = c.GetComponent("CameraCinema") as Behaviour; if (cc) cc.enabled = false;
  c.transform.position = cam; c.transform.rotation = Quaternion.LookRotation(alvo - cam);
  var malhas = string.Join(" ", pf.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh && m.sharedMesh.name.StartsWith("SM_Concreto")).Select(m => m.sharedMesh.name));
  string hit = Physics.Raycast(cam, (alvo - cam).normalized, out var h, 30f) ? $"{h.collider.name} a {h.distance:F2} m" : "nada";
  return $"pista {a[0]} QP_{(leste ? "Leste" : "Oeste")} lado {a[2]}: câmera {cam.ToString("F2")} → {alvo.ToString("F2")} | malhas: {malhas} | raio: {hit}";
} }
