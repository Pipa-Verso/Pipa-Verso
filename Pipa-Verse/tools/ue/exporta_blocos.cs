var col = UnityEngine.GameObject.Find("Colisao"); var sb = new System.Text.StringBuilder("[");
var ci = System.Globalization.CultureInfo.InvariantCulture; bool first = true;
foreach (UnityEngine.Transform t in col.transform)
{
    var b = t.GetComponent<UnityEngine.BoxCollider>(); if (b == null) continue;
    var s = UnityEngine.Vector3.Scale(b.size, t.lossyScale); var c = t.TransformPoint(b.center);
    float yaw = t.eulerAngles.y;
    if (!first) sb.Append(","); first = false;
    sb.Append(string.Format(ci, "{{\"n\":\"{0}\",\"x\":{1:F3},\"y\":{2:F3},\"z\":{3:F3},\"sx\":{4:F3},\"sy\":{5:F3},\"sz\":{6:F3},\"yaw\":{7:F1}", t.name, c.x, c.y, c.z, UnityEngine.Mathf.Abs(s.x), UnityEngine.Mathf.Abs(s.y), UnityEngine.Mathf.Abs(s.z), yaw) + "}");
}
sb.Append("]");
System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/blocos_colisao.json", sb.ToString());
return "ok";
