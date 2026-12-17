var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var cc = j.GetComponent<UnityEngine.CharacterController>();
string s = $"cc step={cc.stepOffset:F2} r={cc.radius:F2} h={cc.height:F2} slope={cc.slopeLimit} escala={j.transform.lossyScale.x:F2}\n";
foreach (var c in UnityEngine.Physics.OverlapBox(new UnityEngine.Vector3(4f, 1.5f, 45.5f), new UnityEngine.Vector3(3.2f, 1.6f, 2.6f)))
  s += $"{c.name} [{c.GetType().Name} L{c.gameObject.layer}] {c.bounds.center:F2} {c.bounds.size:F2} pai={(c.transform.parent? c.transform.parent.name:"-")}\n";
for (float z = 48.2f; z > 42.5f; z -= 0.135f) { UnityEngine.Physics.Raycast(new UnityEngine.Vector3(3.5f, 6f, z), UnityEngine.Vector3.down, out var h, 8f, PipaVerse.Tri.MascaraCenario); s += $"z={z:F2} y={h.point.y:F3} {h.collider?.name} | "; }
return s;
