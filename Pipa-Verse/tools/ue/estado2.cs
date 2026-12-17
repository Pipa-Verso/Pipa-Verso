var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var T = typeof(PipaVerse.Jogador); var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
bool temGiro = T.GetProperty("PoseGiro") != null;
return "play=" + UnityEditor.EditorApplication.isPlaying + " runInBackground=" + UnityEngine.Application.runInBackground + " codigoNovo(PoseGiro)=" + temGiro + " t=" + UnityEngine.Time.time + " pos=" + (j ? j.Posicao.ToString("F2") : "-") + " clipe=" + (j ? j.PoseClipe : "-");
