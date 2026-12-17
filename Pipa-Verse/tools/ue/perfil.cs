var sb = new System.Text.StringBuilder(); var chao = UnityEngine.GameObject.Find("ChaoIrregular");
var colsChao = new System.Collections.Generic.HashSet<UnityEngine.Collider>(chao.GetComponentsInChildren<UnityEngine.Collider>(true));
foreach (float x in new float[] { -120, -60, 0, 60, 120 })
{
    sb.Append("x=" + x + ": ");
    foreach (float z in new float[] { -90, -96, -100, -102, -105, -108, -112, -120, -135 })
    {
        float topo = -99, terreno = -99; string quem = "";
        foreach (var h in UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(x, 200, z), UnityEngine.Vector3.down, 400))
        { if (h.point.y > topo) { topo = h.point.y; quem = h.collider.name; } if (colsChao.Contains(h.collider) && h.point.y > terreno) terreno = h.point.y; }
        sb.Append(z + ":" + topo.ToString("F1") + "/" + terreno.ToString("F1") + " ");
    }
    sb.Append(" || ");
}
return sb.ToString();
