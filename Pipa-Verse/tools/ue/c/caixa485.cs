var r = "";
foreach (var n in new[] { "Cuboid_485", "Cuboid_637", "Cuboid_534", "Cuboid_308" }) { var g = UnityEngine.GameObject.Find("Colisao/" + n) ?? UnityEngine.GameObject.Find(n); if (g == null) { r += n + " ausente; "; continue; } var b = g.GetComponent<UnityEngine.BoxCollider>(); r += $"{n} pai={g.transform.parent.name} centro={b.bounds.center} tam={b.bounds.size} camada={g.layer}; "; }
return r;
