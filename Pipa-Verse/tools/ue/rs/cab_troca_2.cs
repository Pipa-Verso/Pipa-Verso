// 20/10/2026 bug cabelo: troca para o cabelo B (outro quadro, como na barbearia)
using UnityEngine; using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  var m = GameObject.Find("TesteCabeloTroca").GetComponent<AvatarMontado>(); bool ok = m.Vestir("WardrobeGear/" + "@ARG@");
  return "B vestido=" + ok + " f=" + Time.frameCount; } }
