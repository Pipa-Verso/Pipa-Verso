// 16/10/2026: em Play (menu, câmera parada), põe a CÂMERA PRINCIPAL (a mesma, nenhuma câmera nova) acima do nó NO_ID olhando para ele,
// para o trânsito em volta rodar com a simulação completa (TrafegoCidade.Olho = câmera). Guarda a pose original em camera_pose_original.txt.
using UnityEngine; using System.Linq; using System.IO;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var cam = Camera.main; if (cam == null) return "sem câmera";
  string arq = Path.GetFullPath("../tools/ue/rs/camera_pose_original.txt");
  if (!File.Exists(arq)) { var t0 = cam.transform; File.WriteAllText(arq, $"{t0.position.x};{t0.position.y};{t0.position.z};{t0.rotation.x};{t0.rotation.y};{t0.rotation.z};{t0.rotation.w}"); }
  var tr = PipaVerse.TrafegoCidade.Instancia; var cs = tr.conexoes.Where(c => c.no == NO_ID).ToList(); if (cs.Count == 0) return "nó sem conversões";
  var centro = cs.Select(c => c.Ponto(c.L * 0.5f)).Aggregate(Vector3.zero, (a, b) => a + b) / cs.Count;
  var p = centro + new Vector3(0f, 45f, -40f);
  cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(centro - p));
  return $"câmera em {p} olhando o nó NO_ID ({centro.x:0},{centro.z:0})";
} }
