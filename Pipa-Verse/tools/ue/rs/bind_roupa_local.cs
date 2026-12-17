using UnityEngine; using UnityEditor; using System.Linq; using PipaVerse.AvatarProprio; public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(FindObjectsInactive.Include); var r = j.roupasGenies[0];
  var s = r.modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true)[0]; var m = s.sharedMesh;
  var base_ = CatalogoAvatar.Instancia.Peca(MontadorAvatar.IdBaseFeminina); var pb = base_.partes.First(p => p.papel == "pele" && p.malha.vertexCount > 3000);
  string Info(string osso) {
    int i = System.Array.FindIndex(s.bones, b => b && b.name == osso); int k = System.Array.IndexOf(pb.ossos, osso);
    var a = i >= 0 ? m.bindposes[i].inverse : Matrix4x4.zero; var b2 = k >= 0 ? pb.malha.bindposes[k].inverse : Matrix4x4.zero;
    return $"{osso}: roupa pos={(Vector3)a.GetColumn(3)} rot={a.rotation.eulerAngles} | corpo pos={(Vector3)b2.GetColumn(3)} rot={b2.rotation.eulerAngles}";
  }
  return $"malha escala transform={s.transform.lossyScale} rot={s.transform.rotation.eulerAngles} | " + Info("LeftArmBind") + " | " + Info("LeftForeArmBind") + " | " + Info("HipsBind") + " | " + Info("LeftArm"); } }
