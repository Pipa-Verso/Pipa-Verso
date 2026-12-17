bool ok = UnityEditor.EditorApplication.ExecuteMenuItem("Pipa Verse/Escadas/Escadarias de rua (malha e textura do Blender)");
var esc = UnityEngine.GameObject.Find("EscadasBlender").transform.Find("Escada_1466");
var mf = esc.GetComponent<UnityEngine.MeshFilter>(); var mc = esc.GetComponent<UnityEngine.MeshCollider>();
string antes = mc.sharedMesh ? mc.sharedMesh.name : "-";
mc.sharedMesh = null; mc.sharedMesh = mf.sharedMesh;
UnityEditor.EditorUtility.SetDirty(mc);
var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
UnityEngine.Physics.SyncTransforms();
var sb = new System.Text.StringBuilder("menu=" + ok + " colisao: " + antes + " -> " + mc.sharedMesh.name + " | alturas (s: y): ");
foreach (float s in new float[] { 0.3f, 0.6f, 0.8f, 1.0f, 1.3f, 3.0f, 6.0f, 6.3f })
{
    var hits = UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(1f, 15f, -73.2328f - s), UnityEngine.Vector3.down, 8f);
    float best = -99; foreach (var h in hits) if (h.collider.name == "Escada_1466" && h.point.y > best) best = h.point.y;
    sb.Append(s + ":" + (best > -90 ? best.ToString("F3") : "chão") + "  ");
}
return sb.ToString();
