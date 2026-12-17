// 20/10/2026 bug cabelo: monta avatar de teste e veste o cabelo A (quadro 1)
using UnityEngine; using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  var v = GameObject.Find("TesteCabeloTroca"); if (v) Object.Destroy(v);
  var g = MontadorAvatar.Montar(null, "TesteCabeloTroca"); g.transform.position = new Vector3(0, -500, 0);
  var m = g.GetComponent<AvatarMontado>(); bool ok = m.Vestir("WardrobeGear/rec1GL3hq9XhgRKNP");
  return "A vestido=" + ok + " play=" + Application.isPlaying; } }
