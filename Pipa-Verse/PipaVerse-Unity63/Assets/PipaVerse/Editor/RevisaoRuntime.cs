using System;using System.IO;using System.Reflection;using UnityEngine;using UnityEditor;using PipaVerse.Demo;using PipaVerse.Avatares;
namespace PipaVerse.Editor {
public static class RevisaoRuntime {
static object Field(object obj,string name)=>obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(obj);
static void Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Invoke(obj,args);
public static string Run(string command){
var j=UnityEngine.Object.FindFirstObjectByType<Jogo>();if(j==null)throw new Exception("Jogo nao carregado");
var player=(Jogador)Field(j,"jogador");var avatar=(AvatarJogador)Field(j,"avatarJogador");
if(command=="runtime_genies") return ValidarRigGenies.Executar(player,avatar);
else if(command=="runtime_inicio") {((EstadoDemo)Field(j,"estado")).introConcluida=true;Call(j,"ContinuarExplorando");}
else if(command=="runtime_barbearia")Call(j,"EntrarInterior","barbearia");
else if(command=="runtime_sentado")Call(j,"AbrirLoja","barbearia");
else if(command=="runtime_sair_cena"){Call(j,"EncerrarCenaLoja");var preview=Field(j,"criacaoGenies");Call(preview,"Mostrar",false,"",false);Call(j,"EntrarNoJogo");}
else if(command=="runtime_sair_loja")Call(j,"SairInterior");
else if(command=="runtime_pipas")Call(j,"EntrarInterior","pipas");
else if(command=="runtime_segurar"){Call(j,"AbrirLoja","pipas");Call(j,"AoSelecionarNaLoja",Catalogo.De("pipa_branca"));}
else if(command=="runtime_foto"){
var origin=avatar!=null&&avatar.AnimatorVisivel!=null?avatar.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips).position:player.Posicao+Vector3.up;
RevisaoDemo.Foto("avatar_"+(string)Field(j,"cenaLoja"),origin+player.transform.forward*2.5f+Vector3.up*.3f,origin+Vector3.up*.1f);
foreach(var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))if(cam.name=="CamPreviewGenies"&&cam.targetTexture!=null){
 var rt=cam.targetTexture;var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes("../production/revisao-2026-09-27/barbearia_painel.png",tex.EncodeToPNG());RenderTexture.active=prev;UnityEngine.Object.Destroy(tex);
}
}
else if(command=="runtime_combate")RevisaoDemo.TestarCombate();
return "RUNTIME "+command+" avatar="+(avatar!=null&&avatar.Pronto)+" pos="+player.Posicao+" pose="+player.PoseClipe+" capa="+(GameObject.Find("CapaBarbeiro")!=null);
}}
}
