using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class Script {
 public static string Run() {
  if(!Application.isPlaying || SceneManager.GetActiveScene().name!="ReeloCity") return "ABORT: cena/play invalido";
  var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); if(j==null) return "ABORT: Jogo ausente";
  var t=typeof(PipaVerse.Jogo); var nq=t.GetProperty("NoQuarto",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
  if(nq==null || (bool)nq.GetValue(j,null)) return "ABORT: NoQuarto";
  if(!PipaVerse.Demo.EstadoDemo.SemGravar || !PipaVerse.Demo.EstadoDemo.SemGravarTeste) return "ABORT: save guard ausente";
  var m=t.GetField("missao",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(j) as PipaVerse.Demo.Missao;
  if(m==null || m.vento==null || m.criancas==null || m.criancas.Length==0) return "ABORT: precondicoes mundo ausentes";
  m.IniciarLivre();
  return $"IniciarLivre chamado em ReeloCity; criancasModelos={m.criancas.Length}; SemGravar={PipaVerse.Demo.EstadoDemo.SemGravar}/{PipaVerse.Demo.EstadoDemo.SemGravarTeste}; NoQuarto=false";
 }
}
