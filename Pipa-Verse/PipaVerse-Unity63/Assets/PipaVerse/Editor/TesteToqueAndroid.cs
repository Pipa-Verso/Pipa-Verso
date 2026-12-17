using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using PipaVerse.UI;

namespace PipaVerse.EditorTools
{
    public static class TesteToqueAndroid
    {
        const string Chave = "PipaVerse.SimularToque";
        [MenuItem("Pipa Verse/Android/Alternar toque no próximo Play")]
        public static void Alternar()
        {
            EditorPrefs.SetBool(Chave,!EditorPrefs.GetBool(Chave,false));
            Debug.Log("Toque no próximo Play = " + Entrada.ModoToque);
        }

        [MenuItem("Pipa Verse/Android/Validar controles")]
        public static void Testar() => Debug.Log(Executar());
        public static string Executar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Execute fora do Play");
            int testes=0;
            void Exigir(bool ok,string nome)
            {
                if (!ok) throw new Exception(nome);
                testes++;
            }
            foreach (int formato in new[]{16,20,22})
            foreach (int notch in new[]{-1,0,1})
            foreach (int altura in new[]{320,360,412})
            {
                float w = altura*formato/9f;
                float gps = w-98;
                float recorte = notch<0 ? 32 : 0;
                var g=HudUI.Calcular(w-Mathf.Abs(notch)*32,altura-16,gps-recorte);
                Exigir(g.grupo.xMax+recorte <= gps-8 && g.grupo.xMin >= g.analogico.xMax+8,"GPS e stick");
                Exigir(g.altura>=48 && g.larguraA>=48 && g.grupo.width-g.larguraA-16>=48,"alvos");
                Exigir(g.atalhos.yMin-30 > g.grupo.yMax+56 && g.analogico.yMax < altura-16-137,"margens");
                Exigir(!g.aviso.Overlaps(g.grupo) && !g.aviso.Overlaps(g.analogico),"avisos");
            }
            Exigir(ControleToque.Eixo(new Vector2(.15f,0),false)==Vector2.zero,"zona morta");
            Exigir(Mathf.Abs(ControleToque.Eixo(new Vector2(.575f,0),false).x-.5f)<.001f,"remapeamento");
            Exigir(ControleToque.Eixo(new Vector2(3,7),true)==Vector2.right,"bico");

            var cena=EditorSceneManager.NewPreviewScene();
            FotoAerea foto = null;
            try
            {
                var go=new GameObject("TesteHUD");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,cena);
                var entrada=new Entrada(false) { touchMode=true };
                var hud=go.AddComponent<HudUI>();
                hud.Configurar(entrada);
                hud.Moedas(20000,300);
                hud.Vida(.75f);
                var pipa=(Pipa)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Pipa));
                pipa.maxLine=50;
                pipa.lineLength=18;
                foto = new FotoAerea(-100,100,-100,100,128,go.transform);
                var mapa = go.AddComponent<GpsMapa>();
                mapa.Configurar(hud.canvas,foto,new System.Collections.Generic.List<GpsMapa.Poi>(),(x,y)=>0,
                    new System.Collections.Generic.Dictionary<string,Sprite>());
                Canvas.ForceUpdateCanvases();
                var gps = mapa.ReservaToque();
                Exigir(gps.width>0 && gps.height>gps.width,"reserva do GPS");
                mapa.MarcarMundo(new Vector3(4,1,6));
                Exigir(mapa.Alvo.HasValue && mapa.ReservaToque()==gps,"rota");
                mapa.Limpar();
                Exigir(!mapa.Alvo.HasValue,"limpar rota");
                void Estado(EstadoPipa f,bool perto=false)
                {
                    pipa.state=f;
                    hud.SincronizarToque(false,f,gps);
                    hud.Atualizar(new HudUI.Estado { kite=pipa,pickupNear=perto,empinando=pipa.Active });
                    Canvas.ForceUpdateCanvases();
                    foreach (var bt in go.GetComponentsInChildren<ControleToque>())
                    {
                        if (bt.name=="olhar") continue;
                        var v=new Vector3[4];
                        ((RectTransform)bt.transform).GetWorldCorners(v);
                        var caixa=Rect.MinMaxRect(v[0].x,v[0].y,v[2].x,v[2].y);
                        Exigir(!gps.Overlaps(caixa),"GPS sobre "+bt.name);
                    }
                }
                ControleToque B(string nome) => Array.Find(go.GetComponentsInChildren<ControleToque>(true),x=>x.name==nome);
                bool Vis(string nome)=>B(nome).gameObject.activeInHierarchy;
                PointerEventData D(int id)=>new PointerEventData(null){pointerId=id,button=PointerEventData.InputButton.Left};
                Estado(EstadoPipa.Guardada);
                var vidro=go.GetComponentInChildren<VidroToque>();
                Exigir(vidro.TryGetComponent<CanvasRenderer>(out var renderer),"renderizador uGUI");
                vidro.Rebuild(UnityEngine.UI.CanvasUpdate.PreRender);
                Exigir(renderer.GetMesh() != null && renderer.GetMesh().vertexCount>0,"malha de vidro");
                Exigir(Vis("pular") && Vis("pipa") && Vis("stick") && !Vis("puxar"),"a pé");
                hud.SetPodeEmpinar(false);
                Estado(EstadoPipa.Guardada);
                Exigir(!Vis("pipa"),"quarto");
                hud.SetPodeEmpinar(true);
                Estado(EstadoPipa.Guardada);
                Exigir(Vis("pipa"),"retorno ao exterior");
                var a=D(-1);var b=D(0);
                var olhar=B("olhar");
                var caixa=(RectTransform)B("camera").transform;
                Exigir(!olhar.IsRaycastLocationValid(caixa.TransformPoint(caixa.rect.center),null),"câmera fora dos atalhos");
                Exigir(!olhar.IsRaycastLocationValid(gps.center,null),"câmera fora do GPS");
                foreach(string nome in new[] {"inventario","camera","menu","pipa"})
                {
                    var botao=B(nome);
                    a.position=botao.transform.position;
                    botao.OnPointerDown(a);
                    Exigir(!entrada.toquePressionado.Contains(nome),"antes de soltar "+nome);
                    botao.OnPointerUp(a);
                    Exigir(entrada.toquePressionado.SetEquals(new[]{nome}),"confirmação "+nome);
                    entrada.FimDoQuadro();
                    botao.OnPointerDown(a);
                    botao.OnCancel(a);
                    botao.OnPointerUp(a);
                    Exigir(!entrada.toquePressionado.Contains(nome),"cancelamento "+nome);
                }
                var stick=B("stick");
                a.position=stick.transform.position;
                stick.OnPointerDown(a);
                a.position+=new Vector2(120,40);
                stick.OnDrag(a);
                b.position=new Vector2(900,500);
                olhar.OnPointerDown(b);
                b.position+=new Vector2(50,30);
                olhar.OnDrag(b);
                entrada.Ler(.016f,false);
                Exigir(entrada.acoes.moveX>0 && entrada.acoes.run && entrada.acoes.lookDX>0 && entrada.acoes.lookDY<0,"andar e olhar");
                stick.OnPointerUp(a);
                olhar.OnPointerUp(b);
                entrada.FimDoQuadro();
                Exigir(entrada.toqueStick==Vector2.zero && entrada.toqueOlhar==Vector2.zero,"soltura fora");
                B("pular").OnPointerDown(a);
                Exigir(entrada.toquePressionado.Contains("pular"),"pulo");
                entrada.FimDoQuadro();
                B("pular").OnPointerDown(b);
                Exigir(!entrada.toquePressionado.Contains("pular"),"segundo dedo");
                Estado(EstadoPipa.Voando);
                Exigir(!Vis("pular") && Vis("puxar") && Vis("soltar") && Vis("recolher") && entrada.toqueSegurando.Count==0,"voo");
                B("puxar").OnPointerDown(a);
                B("soltar").OnPointerDown(b);
                var c=D(5);
                c.position=stick.transform.position;
                stick.OnPointerDown(c);
                c.position+=new Vector2(100,70);
                stick.OnDrag(c);
                entrada.Ler(.016f,true);
                Exigir(entrada.acoes.reel && entrada.acoes.pull && entrada.acoes.release &&
                    entrada.acoes.steer>0 && entrada.acoes.moveY==0 && entrada.toqueStick.y==0,"linha e direção");
                B("puxar").OnPointerUp(b);
                Exigir(entrada.toqueSegurando.Count==2,"donos");
                B("soltar").OnPointerUp(b);
                Exigir(entrada.toqueSegurando.SetEquals(new[]{"puxar"}),"soltura inversa");
                hud.SincronizarToque(true,pipa.state,gps);
                Exigir(entrada.toqueSegurando.Count==0 && !Vis("puxar"),"bloqueio");
                Exigir(entrada.toqueStick==Vector2.zero && !entrada.acoes.pull && !entrada.acoes.reel,"fila limpa");
                Estado(EstadoPipa.Caida);
                Exigir(Vis("puxar") && !Vis("soltar") && Vis("recolher"),"caída");
                var rec=B("recolher");
                a.position=rec.transform.position;
                rec.OnPointerDown(a);
                a.position+=Vector2.right*200;
                rec.OnDrag(a);
                rec.OnPointerUp(a);
                Exigir(!entrada.toquePressionado.Contains("recolher"),"arraste fora");
                a.position=rec.transform.position;
                rec.OnPointerDown(a);
                rec.OnPointerUp(a);
                Exigir(entrada.toquePressionado.Contains("recolher"),"recolher confirmado");
                Estado(EstadoPipa.Recolhendo);
                Exigir(!Vis("puxar") && !Vis("recolher") && !Vis("soltar"),"recolhendo");
                Estado(EstadoPipa.Cortada);
                Exigir(!Vis("pipa") && !Vis("soltar"),"cortada");
                Estado(EstadoPipa.Perdida);
                Exigir(!Vis("pipa"),"longe");
                Estado(EstadoPipa.Perdida,true);
                Exigir(Vis("pipa"),"perto");
                Exigir(Resources.Load<Texture2D>("IconesToque")!=null,"atlas");
                return testes+" verificações aprovadas";
            }
            finally { foto?.Liberar(); EditorSceneManager.ClosePreviewScene(cena); }
        }
    }
}
