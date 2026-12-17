using UnityEngine; using System.Text; using System.Reflection; using PipaVerse;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var j = Object.FindFirstObjectByType<Jogo>();
  var cena = typeof(Jogo).GetField("cenaPonto", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(j) as Transform;
  var sala = cena.parent; var cad = sala.Find("cadeira_barbeiro");
  foreach (var t in cad.GetComponentsInChildren<Transform>()) {
    var r = t.GetComponent<Renderer>(); var c = t.GetComponent<Collider>();
    sb.AppendLine($"{t.name} pos={t.position - cena.position:F2} esc={t.lossyScale:F2}" + (r != null ? $" bounds min={r.bounds.min - cena.position:F2} max={r.bounds.max - cena.position:F2}" : "") + (c != null ? " col=" + c.GetType().Name + " camada=" + t.gameObject.layer : ""));
  }
  var av = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>(); var an = av.AnimatorVisivel;
  foreach (var b in new[] { HumanBodyBones.Neck, HumanBodyBones.Chest, HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.Head })
  { var t = an.GetBoneTransform(b); if (t != null) sb.AppendLine($"osso {b} pos={t.position - cena.position:F2}"); }
  var capa = GameObject.Find("CapaBarbeiro") ?? GameObject.Find("capa");
  foreach (var t in Object.FindObjectsByType<PipaVerse.Demo.CapaSentada>(FindObjectsSortMode.None)) { var r = t.GetComponentInChildren<Renderer>(); sb.AppendLine($"capa {t.name} bounds min={r.bounds.min - cena.position:F2} max={r.bounds.max - cena.position:F2} verts={t.GetComponentInChildren<MeshFilter>()?.sharedMesh.vertexCount}"); }
  sb.AppendLine("cena.forward=" + cena.forward.ToString("F2"));
  System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../production/qa/evidence/cena-2026-09-30/cadeira_dump.txt"), sb.ToString()); return "ok"; } }
