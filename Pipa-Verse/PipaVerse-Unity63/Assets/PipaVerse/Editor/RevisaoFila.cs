using System;using System.IO;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
namespace PipaVerse.Editor {
[InitializeOnLoad] public static class RevisaoFila {
static readonly string Request=Path.GetFullPath("../tools/revisao_pedido.txt");static readonly string Result=Path.GetFullPath("../tools/revisao_resultado.txt");
static RevisaoFila(){EditorApplication.update+=Tick;}
static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Request))return;var cmd=File.ReadAllText(Request).Trim();File.Delete(Request);try{
if(!Application.dataPath.EndsWith("PipaVerse-Unity63/Assets"))throw new Exception("Projeto incorreto");
if(cmd=="genies"){PrepararAnimacoesGenies.Gerar();File.WriteAllText(Result,"GENIES_CLIPES_OK");}
else if(cmd=="exportar"){
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var backup="../Backups/Revisao-2026-09-27-Codex/ReeloCity.unity";if(!File.Exists(backup))EditorSceneManager.SaveScene(scene,backup,true);
var count=ImportadorEscadasPredios.Colocar();File.WriteAllText(Result,"EXPORTADO predios="+count);
}else if(cmd=="aplicar"){
RevisaoDemo.Aplicar();RevisaoDemo.Foto("escadaria",new Vector3(10,3.7f,54),new Vector3(4,1.8f,45));File.WriteAllText(Result,"APLICADO E TESTADO");
}else if(cmd=="play"){EditorApplication.isPlaying=true;File.WriteAllText(Result,"PLAY solicitado");}
else if(cmd=="sentar"){TestesRevisao.Sentar();File.WriteAllText(Result,"SENTAR agendado (resultado em ~26 s)");}
else if(cmd=="inicio"){TestesRevisao.Inicio();}
else if(cmd=="stop"){EditorApplication.isPlaying=false;File.WriteAllText(Result,"STOP solicitado");}
else if(cmd.StartsWith("runtime_")){File.WriteAllText(Result,RevisaoRuntime.Run(cmd));} else if(cmd=="fotos"){RevisaoDemo.Foto("escadaria",new Vector3(4,2.6f,51),new Vector3(4,1.7f,45));var v=GameObject.Find("Vasos").transform.GetChild(0);RevisaoDemo.Foto("vaso",v.position+new Vector3(1,1.2f,1.5f),v.position+Vector3.up*.6f);File.WriteAllText(Result,"FOTOS_OK");} else if(cmd=="build"){if(EditorApplication.isPlaying)throw new Exception("Play Mode ativo");File.WriteAllText(Result,"BUILD_INICIANDO");PipaVerse.EditorTools.BuildWindows.Gerar();File.WriteAllText(Result,"BUILD_FINALIZADA");} else if(cmd=="navmesh"){MontarTudo.AssarNavMesh();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());File.WriteAllText(Result,"NAVMESH_OK");} else throw new Exception("Comando desconhecido "+cmd);
}catch(Exception ex){Debug.LogException(ex);File.WriteAllText(Result,"ERRO "+ex);}}
}}




