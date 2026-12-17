var sb = new System.Text.StringBuilder();
foreach (var n in new[]{"Cuboid_206","Cuboid_207"}) { var b = UnityEngine.GameObject.Find("Colisao/"+n).GetComponent<UnityEngine.BoxCollider>().bounds; sb.AppendLine(n + " min " + b.min.ToString("F2") + " max " + b.max.ToString("F2")); }
Foto("predio206", new UnityEngine.Vector3(-38, 5, 60), new UnityEngine.Vector3(-46, 1.5f, 51.8f));
return sb.ToString();
