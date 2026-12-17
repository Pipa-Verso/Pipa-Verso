// #6: frente do quadril (perpendicular à linha das coxas) e frente do peito (perp. aos ombros) vs frente da raiz, em todos os moradores Genies e no jogador.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var l = new List<string>();
  string Med(Animator a, Transform raiz) {
    Vector3 F(HumanBodyBones e, HumanBodyBones d) { var r = a.GetBoneTransform(d).position - a.GetBoneTransform(e).position; r.y = 0; var f = Vector3.Cross(r.normalized, Vector3.up); return f; }
    var fq = F(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg); var fo = F(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
    var rf = Vector3.ProjectOnPlane(raiz.forward, Vector3.up);
    return $"quadril {Vector3.SignedAngle(rf, fq, Vector3.up):F0}° ombros {Vector3.SignedAngle(rf, fo, Vector3.up):F0}°"; }
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var avj = j.GetComponentInChildren<PipaVerse.Avatares.AvatarJogador>() ?? Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(x => x.GetComponent<PipaVerse.Morador>() == null);
  if (avj && avj.AnimatorVisivel) l.Add("JOGADOR " + Med(avj.AnimatorVisivel, j.transform));
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) { var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (!av || !av.Pronto || !av.AnimatorVisivel) continue;
    if (av.Raiz.GetComponentsInChildren<Renderer>().All(r => !r.enabled)) continue;
    l.Add($"{m.name} [{m.model?.Animacao}] {Med(av.AnimatorVisivel, m.transform)}"); }
  return string.Join(" | ", l.Take(16)); } }
