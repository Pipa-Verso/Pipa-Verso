// 16/10/2026: devolve a câmera principal à pose guardada por camera_no_*.cs e apaga o arquivo
using UnityEngine; using System.IO;
public static class Script { public static string Run() {
  string arq = Path.GetFullPath("../tools/ue/rs/camera_pose_original.txt"); if (!File.Exists(arq)) return "nada a devolver";
  var v = File.ReadAllText(arq).Split(';'); float F(int i) => float.Parse(v[i], System.Globalization.CultureInfo.CurrentCulture);
  var cam = Camera.main; if (cam != null && Application.isPlaying) cam.transform.SetPositionAndRotation(new Vector3(F(0), F(1), F(2)), new Quaternion(F(3), F(4), F(5), F(6)));
  File.Delete(arq); return "câmera devolvida";
} }
