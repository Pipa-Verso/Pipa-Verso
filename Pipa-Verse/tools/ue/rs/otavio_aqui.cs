// 11/12/2026: teste do Otávio novo: libera a M01 só na memória (sem gravar) e põe o Otávio @ARG@ m na frente da câmera, de frente para ela.
using System.Reflection; using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  if (!PipaVerse.Demo.EstadoDemo.SemGravar) return "SemGravar desligado: nada feito";
  var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
  var t = typeof(PipaVerse.Jogo); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var est = t.GetField("estado", bf)?.GetValue(jogo) as PipaVerse.Demo.EstadoDemo;
  if (est?.rodaVila != null && est.rodaVila.etapa < 1) est.rodaVila.etapa = 1;
  var ot = t.GetField("otavio", bf)?.GetValue(jogo) as Component;
  if (ot == null) return "esperando a roda criar o Otávio";
  var jog = t.GetField("jogador", bf)?.GetValue(jogo) as PipaVerse.Jogador;
  t.GetMethod("OtavioEmpinar", bf)?.Invoke(jogo, new object[] { false });
  var emp = ot.GetComponent("EmpinarComoJogador") as Behaviour; if (emp != null) emp.enabled = false;
  var cam = Camera.main.transform; var f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
  var p = cam.position + f * @ARG@f; p.y = jog.Posicao.y;
  var mv = ot.GetComponent<PipaVerse.Demo.PersonagemMovel>(); if (mv != null) mv.enabled = false;
  var ag = ot.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null) ag.enabled = false;
  ot.transform.position = p; ot.transform.rotation = Quaternion.LookRotation(-f, Vector3.up);
  var v = ot.GetComponent<PipaVerse.Avatares.OtavioNovoVisual>();
  var mod = ot.transform.Find("Model");
  int antigos = mod != null ? mod.GetComponentsInChildren<Renderer>(true).Count(r => r.enabled) : -1;
  return $"otavio em {p} visual={(v != null && v.Visual != null)} antigasLigadas={antigos} anim={ot.GetComponent<PipaVerse.Personagem>()?.Animacao}";
} }
