// 25/11/2026 (P01): só para TESTE em Play (sem gravar). O diálogo do Cap. 1 voltava sozinho entre os casos ("O cachorro pegou o mandado!",
// dialogo=True 40 s depois de fechado) porque a HISTÓRIA continua andando: o MotorHistoria (Historia/MotorHistoria.cs, Executar/Avancar,
// l.168–187) roda os passos do capítulo e o passo de evento "mandado" (JogoCapitulo1.cs:62 → Mandado(), l.288–372) cria o cão, fala
// (l.302 "Caiu! Corre, corre!", l.369 "O cachorro pegou o mandado!") e põe o objetivo. Fechar o diálogo a cada caso não basta.
// Aqui, em memória (nada é gravado; sair do Play devolve tudo): (1) o MotorHistoria é desligado e as corrotinas DELE param; (2) todo
// evento da história vira "não faz nada e não avança" — a história fica parada onde está; (3) o diálogo aberto é cancelado; (4) o cão
// do Mandado, se existir, vai para longe e para. Devolve o que achou.
using System.Reflection; using UnityEngine; using UnityEditor;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    var hist = typeof(PipaVerse.Jogo).GetField("historia", F)?.GetValue(jogo) as PipaVerse.Historia.MotorHistoria;
    int nEv = 0;
    if (hist != null) {
      hist.StopAllCoroutines(); hist.enabled = false;
      typeof(PipaVerse.Historia.MotorHistoria).GetField("passoAtivo", F)?.SetValue(hist, null);
      var chaves = new System.Collections.Generic.List<string>(hist.eventos.Keys);
      foreach (var k in chaves) { hist.eventos[k] = (p, ok) => { }; nEv++; }
    }
    int dl = 0; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) if (d != null && d.Ativo) { d.Cancelar(); dl++; }
    string cao = "sem cão";
    var c = GameObject.Find("Cachorro_Mandado");
    if (c != null) {
      var ag = c.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null) ag.enabled = false;
      foreach (var mb in c.GetComponents<MonoBehaviour>()) if (mb != null && mb.GetType().Name == "Cachorro") mb.enabled = false;
      c.transform.position += new Vector3(600f, 0f, 600f); cao = "cão levado para longe";
    }
    return $"história parada (motor {(hist != null ? "desligado" : "não achado")}, {nEv} eventos sem efeito); diálogos cancelados {dl}; {cao}; emMissao={PipaVerse.Historia.MotorHistoria.EmMissao}";
  }
}
