using UnityEngine;
public static class Script { public static string Run() {
  Physics.SyncTransforms(); var s = "";
  var pts = new Vector2[] { new Vector2(174.5f,231.6f), new Vector2(170f,231.6f), new Vector2(506.5f,429f), new Vector2(510f,429f), new Vector2(506.5f,229.6f), new Vector2(510f,229.6f), new Vector2(178f,231.6f) };
  foreach (var p in pts) {
    var hs = Physics.RaycastAll(new Vector3(p.x, 300, p.y), Vector3.down, 600f); System.Array.Sort(hs, (a,b)=>a.distance.CompareTo(b.distance));
    s += $"({p.x},{p.y}): "; foreach (var h in hs) { var t = h.collider.transform; s += $"{t.name}<{(t.parent?t.parent.name:"")}<{(t.parent&&t.parent.parent?t.parent.parent.name:"")} y={h.point.y:F2}; "; } s += "\n";
  }
  return s;
} }
