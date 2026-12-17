if (!UnityEditor.EditorApplication.isPlaying) return "parado";
int mor = UnityEngine.Object.FindObjectsByType<PipaVerse.Morador>(UnityEngine.FindObjectsSortMode.None).Length;
int ext = 0; foreach (var m in UnityEngine.Object.FindObjectsByType<PipaVerse.MoradorInfo>(UnityEngine.FindObjectsSortMode.None)) if (m.name.StartsWith("Morador da cidade")) ext++;
int mot = UnityEngine.Object.FindObjectsByType<PipaVerse.Motorista>(UnityEngine.FindObjectsSortMode.None).Length;
float v = 0; int and = 0; foreach (var m in UnityEngine.Object.FindObjectsByType<PipaVerse.Motorista>(UnityEngine.FindObjectsSortMode.None)) { var rb = m.GetComponent<UnityEngine.Rigidbody>(); }
var pov = UnityEngine.GameObject.Find("PovoamentoCidade"); int est = 0; if (pov != null) foreach (UnityEngine.Transform c in pov.transform) if (c.name.StartsWith("carro_")) est++;
int caes = PipaVerse.AnimaisCidade.caes.Count; int caesTodos = UnityEngine.Object.FindObjectsByType<PipaVerse.CaoDeRua>(UnityEngine.FindObjectsSortMode.None).Length;
int pm = UnityEngine.Object.FindObjectsByType<PipaVerse.MotoristaVeiculo>(UnityEngine.FindObjectsSortMode.None).Length;
return "moradores=" + mor + " extras=" + ext + " motoristasTrafego=" + mot + " motoristaVeiculo=" + pm + " estacionados=" + est + " caesCidade=" + caes + " caesTotal=" + caesTodos + " pontosRua=" + PipaVerse.AnimaisCidade.pontosRua.Count + " solasReusadas=" + PipaVerse.PesNoChao.solasReusadas + " poolPreparando=" + PipaVerse.PoolMotoristas.Preparando;
