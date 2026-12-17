using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace PipaVerse.UI
{
    public partial class HudUI
    {
        RectTransform camada, faixa, painel, perfil, ventoMovel, barraLinha, barraVida, avisos, objetivos, zona;
        RawImage fotoMovel, iconeVento;
        Text tituloPipa, tituloPegar, moedas, rubis, linha, dados, situacao, ventoAtual, mensagem, objetivoMovel, gesto, rotulo;
        ControleToque stick, salto, empinar, puxar, soltar, recolher, interagir, pegar, trecho, olhar;
        readonly List<ControleToque> alvos = new List<ControleToque>();
        readonly List<ControleToque> topo = new List<ControleToque>();
        Texture2D atlas;
        float vidaToque = 1, escala, proximoTexto;
        Rect segura, gpsAnterior;
        Vector2 telaAnterior;
        string contextoToque;
        bool bloqueado = true;
        public System.Action aoLimparToque;

        static void Caixa(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = Vector2.one * .5f;
            r.anchoredPosition = new Vector2(x + w*.5f, y + h*.5f);
            r.sizeDelta = new Vector2(w,h);
        }

        static RectTransform Vidro(Transform pai, string nome, bool quente = false)
        {
            var rt = UIUtil.Vazio(pai, nome);
            rt.gameObject.AddComponent<CanvasRenderer>();
            var v = rt.gameObject.AddComponent<VidroToque>();
            v.raycastTarget = false;
            v.quente = quente;
            return rt;
        }

        static Text Texto(Transform pai, string texto, int tam, float x, float y, float w, float h)
        {
            var t = UIUtil.Texto(pai, "legenda", texto, tam, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 8;
            t.resizeTextMaxSize = tam;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0,-1);
            Caixa(t.rectTransform,x,y,w,h);
            return t;
        }

        static Rect Uv(int i) => new Rect(i%4*.25f,(3-i/4)*.25f,.25f,.25f);
        RawImage Icone(Transform pai, int i, float x, float y, float lado)
        {
            var rt = UIUtil.Vazio(pai,"icone");
            Caixa(rt,x,y,lado,lado);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            img.texture = atlas;
            img.uvRect = Uv(i);
            return img;
        }

        ControleToque Alvo(Transform pai, string comando)
        {
            var rt = UIUtil.Vazio(pai,comando);
            rt.gameObject.AddComponent<Image>().color = Color.clear;
            var b = rt.gameObject.AddComponent<ControleToque>();
            b.entrada = entrada;
            b.comando = comando;
            alvos.Add(b);
            return b;
        }

        ControleToque Botao(Transform pai, string comando, int i, string nome, bool realce=false, bool secundario=false)
        {
            var b = Alvo(pai,comando);
            var v = realce || secundario ? Vidro(b.transform,"reflexo",realce) : UIUtil.Vazio(b.transform,"conteudo");
            UIUtil.Esticar(v);
            b.visual = v;
            var img = Icone(v,i,0,0,22);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = nome == null ? Vector2.one*.5f : new Vector2(0,.5f);
            rt.anchoredPosition = nome == null ? Vector2.zero : new Vector2(17,0);
            if (nome != null)
            {
                var t = Texto(v,nome,12,0,0,1,1);
                UIUtil.Esticar(t.rectTransform);
                t.rectTransform.offsetMin = new Vector2(29,4);
                t.rectTransform.offsetMax = new Vector2(-7,-4);
                if (comando == "interagir") rotulo = t;
                if (comando == "pipa") tituloPipa = t;
                if (comando == "pegar") tituloPegar = t;
            }
            return b;
        }

        void ConfigurarToque(Transform root)
        {
            atlas = Resources.Load<Texture2D>("IconesToque");
            // Os componentes originais mantêm temporizadores e dados. Não recebem eventos atrás dos botões.
            foreach (var r in new Transform[]{statusRt,windArrow.parent,kitePanel,hint,promptRt,toast,objetivoRt,dicaRt,start})
            {
                if (!r.TryGetComponent<CanvasGroup>(out var grupo)) grupo = r.gameObject.AddComponent<CanvasGroup>();
                grupo.alpha = 0;
                grupo.blocksRaycasts = grupo.interactable = false;
            }
            camada = UIUtil.Vazio(root,"Controles Android");
            camada.SetAsFirstSibling();
            olhar = Alvo(camada,"olhar");
            perfil = Vidro(camada,"jogador");
            var recorte = UIUtil.Imagem(perfil,"mascara",UIUtil.Circulo(),Color.white);
            Caixa(recorte.rectTransform,4,4,36,36);
            recorte.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            fotoMovel = UIUtil.Vazio(recorte.transform,"foto").gameObject.AddComponent<RawImage>();
            fotoMovel.raycastTarget = false;
            UIUtil.Esticar(fotoMovel.rectTransform);
            var fundo = UIUtil.Imagem(perfil,"vida",null,new Color(0,0,0,.35f));
            Caixa(fundo.rectTransform,46,28,100,4);
            barraVida = UIUtil.Imagem(fundo.transform,"atual",null,new Color(.45f,1,.81f)).rectTransform;
            UIUtil.Esticar(barraVida);
            Icone(perfil,10,45,8,13).color = new Color(1,.84f,.4f);
            moedas = Texto(perfil,"",11,58,6,44,16);
            Icone(perfil,11,103,8,13).color = new Color(1,.52f,.68f);
            rubis = Texto(perfil,"",11,116,6,35,16);

            painel = Vidro(camada,"telemetria");
            linha = Texto(painel,"",13,8,51,158,18);
            barraLinha = UIUtil.Imagem(painel,"metragem",null,new Color(1,.86f,.57f)).rectTransform;
            Caixa(barraLinha,12,45,150,3);
            situacao = Texto(painel,"",11,6,23,162,20);
            dados = Texto(painel,"",11,6,5,162,18);
            var menu = Vidro(camada,"atalhos");
            topo.Add(Botao(menu,"inventario",0,null));
            topo.Add(Botao(menu,"camera",1,null));
            topo.Add(Botao(menu,"menu",2,null));
            for(int i=0;i<3;i++) Caixa((RectTransform)topo[i].transform,2+i*56,2,48,48);
            ventoMovel = Vidro(camada,"vento");
            iconeVento = Icone(ventoMovel,9,7,4,16);
            ventoAtual = Texto(ventoMovel,"",11,23,2,53,20);

            stick = Alvo(camada,"stick");
            var baseStick = Vidro(stick.transform,"base");
            UIUtil.Esticar(baseStick);
            zona = Vidro(baseStick,"curso");
            zona.GetComponent<VidroToque>().aro = true;
            stick.visual = Vidro(baseStick,"nucleo");
            stick.visual.GetComponent<VidroToque>().nucleo = true;
            var ponto = UIUtil.Imagem(stick.visual,"ponto",UIUtil.Circulo(),Color.white).rectTransform;
            ponto.sizeDelta = new Vector2(5,5);
            gesto = Texto(camada,"Andar",12,0,0,100,18);
            faixa = Vidro(camada,"comandos");
            salto = Botao(faixa,"pular",3,"Pular");
            empinar = Botao(faixa,"pipa",4,"Erguer pipa",true);
            puxar = Botao(faixa,"puxar",5,"Puxar");
            soltar = Botao(faixa,"soltar",6,"Dar linha",true);
            recolher = Botao(camada,"recolher",7,"Recolher pipa",false,true);
            interagir = Botao(camada,"interagir",8,"Interagir",false,true);
            pegar = Botao(camada,"pegar",8,"Pegar",false,true);
            trecho = Botao(faixa,"trecho",5,"Enrolar",true);
            avisos = Vidro(camada,"avisos");
            mensagem = Texto(avisos,"",12,0,0,1,1);
            UIUtil.Esticar(mensagem.rectTransform,5);
            objetivos = Vidro(camada,"missao");
            objetivoMovel = Texto(objetivos,"",12,0,0,1,1);
            UIUtil.Esticar(objetivoMovel.rectTransform,5);
            olhar.paineis = new[] { perfil, painel, menu, ventoMovel, faixa, avisos, objetivos };
            camada.gameObject.SetActive(false);
        }

        public struct Geometria
        {
            public Rect grupo, analogico, atalhos, aviso;
            public float altura, larguraA;
        }
        // Todas as medidas internas são dp. A conversão para pixels do display ocorre uma vez no pai.
        public static Geometria Calcular(float w, float h, float limiteGps)
        {
            float lado = Mathf.Clamp(Mathf.Min(w*.11f,h*.27f),80,108);
            float dir = Mathf.Min(w-12,limiteGps-10);
            float largura = Mathf.Clamp(dir-lado-40,160,224);
            float altura = Mathf.Clamp(h*.145f,48,56);
            float esq = dir-largura;
            float avisoX = lado+20;
            return new Geometria {
                grupo = new Rect(esq,12,largura,altura+8),
                analogico = new Rect(12,31,lado,lado),
                atalhos = new Rect(w-188,h-64,176,52),
                aviso = new Rect(avisoX,14,Mathf.Max(1,esq-avisoX-8),48),
                altura = altura, larguraA = (largura-16)*.43f
            };
        }

        static void Caixa(Transform t, Rect r) => Caixa((RectTransform)t,r.x,r.y,r.width,r.height);
        float densidade;
        static float Densidade()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var resources = activity.Call<AndroidJavaObject>("getResources");
                using var metrics = resources.Call<AndroidJavaObject>("getDisplayMetrics");
                return metrics.Get<float>("density");
            }
            catch (System.Exception) { return Screen.dpi > 0 ? Screen.dpi / 160 : Screen.height / 360f; }
#else
            return Screen.height / 360f;
#endif
        }
        void Posicionar(Rect r, Rect gps)
        {
            CancelarToques();
            segura = r;
            gpsAnterior = gps;
            olhar.reservaMapa = gps;
            telaAnterior = new Vector2(Screen.width,Screen.height);
            escala = canvas.scaleFactor;
            densidade = Mathf.Max(.1f,Densidade());
            float w = r.width/densidade, h = r.height/densidade;
            camada.anchorMin = camada.anchorMax = camada.pivot = Vector2.zero;
            camada.anchoredPosition = r.position/escala;
            camada.sizeDelta = new Vector2(w,h);
            camada.localScale = Vector3.one * (densidade/escala);
            var g = Calcular(w,h,gps.width > 0 ? (gps.xMin-r.xMin)/densidade : w-96);
            Caixa(stick.transform,g.analogico);
            stick.visual.sizeDelta = Vector2.one * (g.analogico.width*.43f);
            Caixa(gesto.rectTransform,12,12,g.analogico.width,18);
            Caixa((RectTransform)olhar.transform,w*.5f,0,w*.5f,h);
            Caixa(faixa,g.grupo);
            Caixa(topo[0].transform.parent,g.atalhos);
            Caixa(ventoMovel,w-94,h-94,82,24);
            Caixa(perfil,12,h-56,158,44);
            Caixa(painel,12,h-137,174,74);
            Caixa(objetivos,194,h-74,Mathf.Max(1,w-390),62);
            Caixa(avisos,g.aviso);
            foreach (var b in new[]{puxar,salto,trecho})
                Caixa((RectTransform)b.transform,4,4,g.larguraA,g.altura);
            foreach (var b in new[]{empinar,soltar})
                Caixa((RectTransform)b.transform,g.larguraA+12,4,g.grupo.width-g.larguraA-16,g.altura);
            foreach (var b in new[]{recolher,interagir,pegar})
                Caixa((RectTransform)b.transform,g.grupo.xMax-154,g.grupo.yMax+8,154,48);
        }

        public void CancelarToques()
        {
            if (entrada == null || !entrada.touchMode) return;
            foreach (var b in alvos) if (b != null) b.Cancelar();
            entrada.LimparToque();
            aoLimparToque?.Invoke();
        }
        void OnDisable()
        {
            CancelarToques();
            if (camada != null) { bloqueado = true; camada.gameObject.SetActive(false); }
        }
        void OnApplicationFocus(bool foco) => CancelarToques();
        void OnApplicationPause(bool pausa) => CancelarToques();

        EstadoPipa fase;
        public void SincronizarToque(bool bloquear, EstadoPipa estado, Rect gps)
        {
            if (camada == null) return;
            bloquear |= !canvas.enabled || !isActiveAndEnabled;
            if (bloqueado != bloquear || fase != estado)
            {
                CancelarToques();
                bloqueado = bloquear;
                fase = estado;
                camada.gameObject.SetActive(!bloquear);
            }
            if (!bloquear && (gpsAnterior != gps || segura != Screen.safeArea ||
                telaAnterior != new Vector2(Screen.width,Screen.height) || escala != canvas.scaleFactor))
                Posicionar(Screen.safeArea,gps);
        }

        static void Mostrar(ControleToque b,bool mostrar)
        {
            if (b.gameObject.activeSelf != mostrar) b.gameObject.SetActive(mostrar);
        }

        public string dicaControleToque;
        public bool impedirPipa, planando;
        string ultimoContexto, tituloContexto;
        void AtualizarToque(Estado e)
        {
            if (bloqueado || camada == null) return;
            var k = e.kite;
            bool controle = podeEmpinar && (fase == EstadoPipa.Voando || fase == EstadoPipa.Caida);
            bool andando = fase == EstadoPipa.Guardada || fase == EstadoPipa.Perdida;
            bool perto = fase == EstadoPipa.Perdida && e.pickupNear;
            bool erguer = fase == EstadoPipa.Guardada && !impedirPipa;
            bool enrolar = podeEmpinar && k.TemTrechoMao && !controle && fase != EstadoPipa.Recolhendo;
            Mostrar(salto,andando && !enrolar && !planando);
            Mostrar(trecho,enrolar);
            Mostrar(empinar,podeEmpinar && !impedirPipa && (perto || erguer));
            Mostrar(puxar,controle);
            Mostrar(soltar,controle && fase == EstadoPipa.Voando);
            Mostrar(recolher,controle);
            bool segunda = empinar.gameObject.activeSelf || soltar.gameObject.activeSelf;
            faixa.gameObject.SetActive(salto.gameObject.activeSelf || segunda || controle || enrolar);
            float largura = faixa.rect.width;
            float metade = (largura-16)*.43f;
            var primeiro = (RectTransform)(controle ? puxar : enrolar ? trecho : salto).transform;
            float alvo = segunda ? metade : largura-8;
            if (Mathf.Abs(primeiro.sizeDelta.x-alvo) > .01f) Caixa(primeiro,4,4,alvo,faixa.rect.height-8);
            stick.horizontal = controle;
            Mostrar(stick,controle || andando);
            gesto.gameObject.SetActive(controle || andando);
            gesto.text = controle ? "Virar bico" : planando ? "Planar" : "Andar";
            float lado = ((RectTransform)stick.transform).rect.width * .76f;
            zona.sizeDelta = new Vector2(lado,controle ? 4 : lado);
            tituloPipa.text = perto ? "Pegar pipa" : "Erguer pipa";
            if (ultimoContexto != contextoToque)
            {
                ultimoContexto = contextoToque;
                tituloContexto = "";
                if (!string.IsNullOrEmpty(contextoToque) && contextoToque.Length>3 && contextoToque[1]==' ' && contextoToque[2]==' ')
                {
                    var t = contextoToque.Substring(3).Split('·')[0].Trim();
                    if (t.Length>0) tituloContexto = char.ToUpperInvariant(t[0])+t.Substring(1);
                }
                pegar.contexto = interagir.contexto = contextoToque;
                rotulo.text = tituloContexto;
                tituloPegar.text = tituloContexto;
            }
            bool acao = andando && !planando && !string.IsNullOrEmpty(tituloContexto);
            Mostrar(interagir,acao && !contextoToque.StartsWith("Z  "));
            Mostrar(pegar,acao && contextoToque.StartsWith("Z  "));
            painel.gameObject.SetActive(k.Active);
            perfil.gameObject.SetActive(statusRt.gameObject.activeSelf);
            fotoMovel.texture = retrato.texture;
            fotoMovel.color = retrato.color;
            moedas.text = coinValor.text;
            rubis.text = rubiValor.text;
            barraVida.anchorMax = new Vector2(vidaToque,1);
            if (Time.unscaledTime >= proximoTexto || ultimaFase != fase)
            {
                ultimaFase = fase;
                proximoTexto = Time.unscaledTime+.1f;
                iconeVento.rectTransform.localEulerAngles = new Vector3(0,0,-e.windScreenAngle*Mathf.Rad2Deg);
                ventoAtual.text = $"{e.windSpeed:F1} m/s";
                if (k.Active)
                {
                    linha.text = $"Linha  {k.lineLength:F1} / {k.maxLine:F0} m";
                    Caixa(barraLinha,12,45,150*Mathf.Clamp01(k.lineLength/Mathf.Max(.01f,k.maxLine)),3);
                    situacao.text = fase == EstadoPipa.Recolhendo ? "Recolhendo…" : e.contact ? "Linhas cruzadas!" : Status(k);
                    dados.text = $"{k.tension:F1} N   ↑ {Mathf.Max(0,k.AlturaAcimaDaMao()):F1} m   Uso {Mathf.Clamp01(k.lineWear):P0}";
                }
            }
            string alerta = fase == EstadoPipa.Cortada ? "Pipa cortada! Veja onde cai." :
                fase == EstadoPipa.Perdida && !perto ? "Vá buscar a pipa" :
                fase == EstadoPipa.Caida ? "Segure Puxar para relançar" :
                planando ? "Mova o analógico para planar" : "";
            mensagem.text = toastTimer>0 ? toastText.text : alerta;
            avisos.gameObject.SetActive(!string.IsNullOrEmpty(mensagem.text));
            string meta = objetivoTimer>0 ? objetivoTxt.text : "";
            string dica = dicaRt.gameObject.activeSelf ? dicaTxt.text : dicaControleToque ?? "";
            if (meta != metaAnt || dica != dicaAnt)
            {
                metaAnt = meta; dicaAnt = dica;
                objetivoMovel.text = string.IsNullOrEmpty(meta) ? dica : string.IsNullOrEmpty(dica) ? meta : meta+"\n"+dica;
                objetivos.gameObject.SetActive(!string.IsNullOrEmpty(objetivoMovel.text));
            }
        }
        EstadoPipa ultimaFase;
        string metaAnt, dicaAnt;
    }
}
