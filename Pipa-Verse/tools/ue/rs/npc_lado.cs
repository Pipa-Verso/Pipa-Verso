// Eduardo #6 (NPCs andando de lado): ângulo entre o deslocamento (2 chamadas) e a frente do quadril do avatar visível / da raiz.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "não está em Play";
  var mem = System.AppDomain.CurrentDomain.GetData("lado") as Dictionary<int, (Vector3 p, float t)> ?? new Dictionary<int, (Vector3, float)>(); var novo = new Dictionary<int, (Vector3, float)>();
  var linhas = new List<string>(); var angs = new List<float>();
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
    var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (!av || !av.Pronto || !av.AnimatorVisivel) continue;
    if (av.Raiz.GetComponentsInChildren<Renderer>().All(r => !r.enabled)) continue;
    int id = m.GetInstanceID(); novo[id] = (m.transform.position, Time.time);
    if (!mem.TryGetValue(id, out var a)) continue; var d = m.transform.position - a.p; d.y = 0; float v = d.magnitude / Mathf.Max(0.01f, Time.time - a.t); if (v < 0.4f) continue;
    var hips = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips); var lh = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var rh = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.RightUpperLeg);
    var direita = rh.position - lh.position; direita.y = 0; var frenteQ = Vector3.Cross(direita.normalized, Vector3.up) * -1f;   // frente do quadril = perpendicular à linha das coxas
    if (Vector3.Dot(frenteQ, av.AnimatorVisivel.transform.forward) < 0) frenteQ = -frenteQ;
    float angQ = Vector3.Angle(frenteQ, d), angR = Vector3.Angle(Vector3.ProjectOnPlane(av.Raiz.forward, Vector3.up), d), angM = Vector3.Angle(Vector3.ProjectOnPlane(m.transform.forward, Vector3.up), d);
    angs.Add(angQ); linhas.Add($"{m.name}: v{v:F1} quadril {angQ:F0}° raizGenies {angR:F0}° motor {angM:F0}° anim {m.model?.Animacao}"); }
  System.AppDomain.CurrentDomain.SetData("lado", novo);
  return $"andando visíveis {angs.Count}; ângulo médio {(angs.Count > 0 ? angs.Average() : 0):F0}°, máx {(angs.Count > 0 ? angs.Max() : 0):F0}° | " + string.Join(" ; ", linhas.Take(12)); } }
