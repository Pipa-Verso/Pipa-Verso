using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// 22/11/2026 (T25, Eduardo: "em cima de cada pipa tem que ter a quantos metros ela tá de linha"): rótulo pequeno "48 m" (metros
    /// de linha soltos, <see cref="Pipa.lineLength"/>) em cima de CADA pipa no céu — a do jogador, a dos rivais e a dos empinadores.
    /// <para>
    /// Feito para o PC fraco: um só Canvas aninhado no HUD (isola a reconstrução da malha da UI do resto do HUD), um punhado fixo de
    /// rótulos reaproveitados (no máximo <see cref="AjustesCorteLinha.rotuloMax"/>, as pipas mais perto da câmera), textos guardados
    /// por número (o texto só muda quando o metro muda) e nenhuma alocação por quadro. Fora da tela, atrás da câmera ou além de
    /// <see cref="AjustesCorteLinha.rotuloDistMax"/> m o rótulo some (esmaece nos últimos <see cref="AjustesCorteLinha.rotuloEsmaecer"/> m).
    /// </para>
    /// <para>
    /// 29/11/2026 (i03, Eduardo: "ela sempre fica por cima de tudo [...] tá escondendo a pipa do personagem [...] não precisa deixar
    /// com esse negócio branco em volta"): o Canvas do HUD é ScreenSpaceOverlay, desenhado depois do mundo 3D sem teste de profundidade,
    /// então o rótulo cobria qualquer pipa que caísse embaixo dele. Agora o rótulo NUNCA cobre uma pipa: cada pipa ativa vira um círculo
    /// na tela (raio = tamanho real da pipa projetado na distância dela) e o rótulo só é posto num lugar livre de todos os círculos —
    /// em cima da própria pipa, senão à direita, senão à esquerda; sem lugar livre, o rótulo não aparece (a pipa sempre fica na frente).
    /// Sem a pílula branca: só o número, letra branca (a do jogador laranja) com contorno escuro e sombra para ler no céu claro e escuro.
    /// </para>
    /// </summary>
    public class MetrosPipa : MonoBehaviour
    {
        class Rotulo
        {
            public RectTransform el;
            public Text texto;
            public CanvasGroup grupo;
            public int metros = -1;
            public bool doJogador, ligado;
        }

        const float ALTURA = 22f, MARGEM = 12f;
        /// <summary>29/11 (i03): raio (m) do círculo que cobre o corpo da pipa em volta do <see cref="Pipa.position"/> (o pivô do "Corpo",
        /// escala <c>1,3</c>): a quadrada vai de −0,59 m (ponta de baixo, −0,45 × 1,3) a +0,86 m (ponta da vareta, 0,66 × 1,3) → 0,95 m;
        /// as 49 pipas-modelo têm a maior medida da vela até 1,6 no Corpo a partir de −0,45 → ponta até (1,6 − 0,45) × 1,3 = 1,5 m → 1,55 m.</summary>
        const float RAIO_PIPA = 0.95f, RAIO_MODELO = 1.55f;
        /// <summary>29/11 (i03): círculo mínimo (px) da pipa longe (um pontinho ainda se vê) e folga (unidades do Canvas) entre o rótulo e a pipa.</summary>
        const float RAIO_MIN_PX = 3f, FOLGA = 4f;
        Canvas canvas;
        RectTransform raiz;
        Rotulo[] rotulos = new Rotulo[0];
        Pipa[] escolhidas = new Pipa[0];
        float[] distEscolhidas = new float[0];
        Vector3[] telaEscolhidas = new Vector3[0];   // x, y = centro na tela (px); z = raio do círculo (px)
        Vector3[] ocl = new Vector3[16];             // 29/11 (i03): círculo de cada pipa ativa na tela (x, y, raio em px)
        Pipa[] oclPipa = new Pipa[16];
        int nOcl;
        static readonly string[] textos = new string[1001];

        /// <summary>04/12/2026 (Eduardo: "tem um monte de dialog de distância das pipas piscando"): o lugar livre (em cima / direita /
        /// esquerda) era decidido de novo a cada quadro; com várias pipas juntas o círculo de uma passava pelo rótulo da outra e o rótulo
        /// apagava e acendia (ou pulava de lado) de um quadro para o outro. Agora cada pipa lembra o lugar e a hora em que o rótulo dela
        /// apareceu: o mesmo lugar tem preferência enquanto estiver livre, e sem lugar livre o rótulo fica onde estava por
        /// <see cref="SEGURA_S"/> antes de sumir (mesma ideia do Segurar do StreamingSetores).</summary>
        public const float SEGURA_S = 0.45f;
        /// <summary>04/12/2026 (medido no jogo compilado: pipa de empinador atrás de um prédio subindo e caindo, etiqueta "6 m…8 m" acesa
        /// ~0,25 s a cada ~1,7 s): a etiqueta só aparece depois que a pipa ficou no céu sem parar por este tempo.</summary>
        public const float APARECE_S = 0.6f;
        struct Memoria { public int lugar; public float vistoEm, ceuDesde, ceuEm; public bool oculto; public int oclQuadro; }
        /// <summary>06/12/2026 (item 4): folga (m) do raio câmera → pipa antes da pipa (o próprio corpo/rabiola não conta).</summary>
        const float FOLGA_RAIO = 1.2f;
        int ocultosAgora; float logOcultosEm;
        readonly System.Collections.Generic.Dictionary<Pipa, Memoria> memoria = new System.Collections.Generic.Dictionary<Pipa, Memoria>(32);
        readonly System.Collections.Generic.List<Pipa> esquecer = new System.Collections.Generic.List<Pipa>(16);
        float limpouEm;

        /// <summary>Canto de baixo à esquerda (px) do rótulo no <paramref name="lugar"/> (0 em cima, 1 à direita, 2 à esquerda) do círculo <paramref name="c"/>.</summary>
        static void Lugar(int lugar, Vector3 c, float w, float h, float folgaPx, out float x0, out float y0)
        {
            float afasta = c.z + folgaPx;
            if (lugar == 0) { x0 = c.x - 0.5f * w; y0 = c.y + afasta; }
            else if (lugar == 1) { x0 = c.x + afasta; y0 = c.y - 0.5f * h; }
            else { x0 = c.x - afasta - w; y0 = c.y - 0.5f * h; }
        }

        /// <summary>Monta a camada dos rótulos dentro do Canvas do HUD (atrás do resto do HUD).</summary>
        public void Configurar(Canvas hud)
        {
            canvas = hud;
            var go = new GameObject("metros_pipa", typeof(RectTransform));
            go.transform.SetParent(hud.transform, false);
            raiz = (RectTransform)go.transform;
            UIUtil.Esticar(raiz);
            raiz.SetAsFirstSibling();
            go.AddComponent<Canvas>();   // Canvas aninhado: mexer nos rótulos não reconstrói o HUD inteiro
        }

        static string Texto(int m)
        {
            if (m < 0) m = 0;
            if (m >= textos.Length) return m + " m";
            return textos[m] ??= m + " m";
        }

        Rotulo Criar(int i)
        {
            // 29/11 (i03): sem fundo — só o texto em destaque (contorno escuro + sombra)
            var go = new GameObject("metros" + i, typeof(RectTransform));
            go.transform.SetParent(raiz, false);
            var el = (RectTransform)go.transform;
            el.anchorMin = el.anchorMax = Vector2.zero;
            el.pivot = new Vector2(0.5f, 0f);
            el.sizeDelta = new Vector2(48f, ALTURA);
            var t = Pv.Texto(el, "t", "", 17, Color.white, TextAnchor.MiddleCenter, true);
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIUtil.Esticar(t.rectTransform);
            var sombra = t.gameObject.AddComponent<Shadow>();
            sombra.effectColor = new Color(Pv.Tinta.r, Pv.Tinta.g, Pv.Tinta.b, 0.45f);
            sombra.effectDistance = new Vector2(0f, -2.5f);
            var contorno = t.gameObject.AddComponent<Outline>();
            contorno.effectColor = new Color(Pv.Tinta.r, Pv.Tinta.g, Pv.Tinta.b, 0.95f);
            contorno.effectDistance = new Vector2(1.5f, -1.5f);
            var g = go.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false; g.interactable = false;
            go.SetActive(false);
            return new Rotulo { el = el, texto = t, grupo = g };
        }

        void Garantir(int n)
        {
            if (rotulos.Length >= n) return;
            int n0 = rotulos.Length;
            System.Array.Resize(ref rotulos, n); System.Array.Resize(ref escolhidas, n); System.Array.Resize(ref distEscolhidas, n);
            System.Array.Resize(ref telaEscolhidas, n);
            for (int i = n0; i < n; i++) rotulos[i] = Criar(i);
        }

        static bool NoCeu(Pipa p) => p != null && (p.state == EstadoPipa.Voando || p.state == EstadoPipa.Recolhendo)
                                     && p.Linha != null && p.Linha.enabled && !p.Descarregada   // 30/11 (item 2): pipa fora do mundo não tem etiqueta
                                     && p.CorpoAMostra;   // 06/12/2026 (item 4): sem corpo desenhado, sem rótulo

        /// <summary>
        /// 06/12/2026 (item 4, Eduardo: rótulo "6 m" no céu sem pipa nenhuma — ela estava atrás de uma casa): raio da câmera até a pipa
        /// contra o cenário (<see cref="Tri.MascaraCenario"/>: a camada das pipas fica de fora), refeito a cada
        /// <see cref="AjustesCorteLinha.rotuloQuadrosOclusao"/> quadros por pipa (cache na memória dela). Oculta = sem rótulo; ao
        /// reaparecer vale o <see cref="APARECE_S"/> (não pisca).
        /// </summary>
        static bool Oculta(Vector3 cam, Vector3 pipa)
        {
            var d = pipa - cam; float L = d.magnitude;
            if (L <= FOLGA_RAIO + 0.1f) return false;
            return Physics.Raycast(cam, d / L, L - FOLGA_RAIO, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
        }

        /// <summary>29/11 (i03): o retângulo (px, canto de baixo à esquerda) encosta no círculo de alguma pipa que não seja <paramref name="dona"/>?</summary>
        bool CobrePipa(float x0, float y0, float w, float h, Pipa dona, float folgaPx)
        {
            float x1 = x0 + w, y1 = y0 + h;
            for (int j = 0; j < nOcl; j++)
            {
                if (oclPipa[j] == dona) continue;
                var c = ocl[j];
                float dx = c.x < x0 ? x0 - c.x : c.x > x1 ? c.x - x1 : 0f;
                float dy = c.y < y0 ? y0 - c.y : c.y > y1 ? c.y - y1 : 0f;
                float r = c.z + folgaPx;
                if (dx * dx + dy * dy < r * r) return true;
            }
            return false;
        }

        /// <summary>
        /// Cada quadro: escolhe as pipas no céu mais perto da câmera (até o máximo da config), projeta e escreve os metros num lugar
        /// que não cobre nenhuma pipa. <paramref name="doJogador"/> = a pipa do jogador (número laranja); <paramref name="mostrar"/> = falso esconde todos.
        /// </summary>
        public void Atualizar(Camera cam, Pipa doJogador, bool mostrar)
        {
            if (raiz == null) return;
            var aj = AjustesCorteLinha.Atual;
            int max = Mathf.Clamp(aj.rotuloMax, 0, 64);
            Garantir(max);
            int n = 0;
            nOcl = 0;
            int ocultos = 0, quadrosOcl = Mathf.Max(1, aj.rotuloQuadrosOclusao);
            float W = Screen.width, H = Screen.height, sf = Mathf.Max(0.01f, canvas.scaleFactor);
            if (mostrar && aj.rotuloMetros && cam != null && max > 0 && !PipaVerse.Demo.Dialogo.EmConversa)
            {
                var camPos = cam.transform.position;
                float dMax = Mathf.Max(1f, aj.rotuloDistMax), dMax2 = dMax * dMax;
                // px por metro a 1 m de profundidade (perspectiva: raio na tela = R · foco / profundidade)
                float foco = cam.orthographic ? 0f : 0.5f * cam.pixelHeight / Mathf.Tan(0.5f * cam.fieldOfView * Mathf.Deg2Rad);
                float pxOrto = cam.orthographic ? cam.pixelHeight / Mathf.Max(0.01f, 2f * cam.orthographicSize) : 0f;
                var todas = Pipa.Todas;
                for (int i = 0; i < todas.Count; i++)
                {
                    var p = todas[i];
                    if (p == null || !p.Active) continue;
                    // 29/11 (i03): toda pipa ativa na tela (no céu, caindo ou recolhendo, perto ou longe) vira um círculo que rótulo nenhum cobre
                    var sp = cam.WorldToScreenPoint(p.position);
                    if (sp.z <= 0.05f) continue;
                    float rPx = Mathf.Max(RAIO_MIN_PX, (p.EhModeloRef ? RAIO_MODELO : RAIO_PIPA) * (cam.orthographic ? pxOrto : foco / sp.z));
                    if (sp.x < -rPx || sp.x > W + rPx || sp.y < -rPx || sp.y > H + rPx) continue;
                    if (nOcl == ocl.Length) { System.Array.Resize(ref ocl, nOcl * 2); System.Array.Resize(ref oclPipa, nOcl * 2); }
                    ocl[nOcl] = new Vector3(sp.x, sp.y, rPx); oclPipa[nOcl] = p; nOcl++;

                    if (!NoCeu(p)) continue;
                    float d2 = (p.position - camPos).sqrMagnitude;
                    if (d2 > dMax2) continue;
                    // 04/12: no céu sem parar há APARECE_S? (pipa que sobe e cai em seguida não acende etiqueta)
                    float agoraC = Time.unscaledTime;
                    memoria.TryGetValue(p, out var mc);
                    // 06/12/2026 (item 4): atrás de casa/prédio/árvore = sem rótulo (raio a cada ~6 quadros, guardado)
                    if (mc.oclQuadro == 0 || Time.frameCount - mc.oclQuadro >= quadrosOcl) { mc.oculto = Oculta(camPos, p.position); mc.oclQuadro = Time.frameCount; }
                    if (mc.oculto) { ocultos++; memoria[p] = mc; continue; }   // ceuEm não renova: ao reaparecer espera APARECE_S
                    if (mc.ceuEm <= 0f || agoraC - mc.ceuEm > 0.25f) mc.ceuDesde = agoraC;
                    mc.ceuEm = agoraC;
                    memoria[p] = mc;
                    if (agoraC - mc.ceuDesde < APARECE_S) continue;
                    // as mais perto ficam (inserção numa lista curta e fixa: sem alocar)
                    int k = n;
                    if (n < max) n++;
                    else if (d2 >= distEscolhidas[max - 1]) continue;
                    else k = max - 1;
                    while (k > 0 && distEscolhidas[k - 1] > d2)
                    {
                        escolhidas[k] = escolhidas[k - 1]; distEscolhidas[k] = distEscolhidas[k - 1]; telaEscolhidas[k] = telaEscolhidas[k - 1]; k--;
                    }
                    escolhidas[k] = p; distEscolhidas[k] = d2; telaEscolhidas[k] = ocl[nOcl - 1];
                }
            }
            ocultosAgora = ocultos;
            if (Time.unscaledTime - logOcultosEm >= 10f)
            {
                logOcultosEm = Time.unscaledTime;
                Debug.Log($"[MetrosPipa] ocultos={ocultosAgora} rotulos={n} (pipas no céu atrás do cenário, sem rótulo)");
            }
            int usados = 0;
            float folgaPx = FOLGA * sf, h = ALTURA * sf;
            for (int i = 0; i < n; i++)
            {
                var p = escolhidas[i];
                var c = telaEscolhidas[i];
                var r = rotulos[usados];
                int m = Mathf.RoundToInt(p.lineLength);
                float wC = m >= 100 ? 58f : m >= 10 ? 50f : 42f, w = wC * sf;
                // 29/11 (i03): 3 lugares, todos fora do círculo da própria pipa: em cima, à direita, à esquerda; o 1º que não cobre
                // nenhuma outra pipa e cabe na tela fica. 04/12: o lugar da vez anterior é testado primeiro (não pula de lado) e, sem
                // nenhum livre, o rótulo segura o último lugar por SEGURA_S antes de sumir (não pisca quando outra pipa passa perto)
                float x0 = 0f, y0 = 0f, agora = Time.unscaledTime;
                bool lembra = memoria.TryGetValue(p, out var mem) && agora - mem.vistoEm <= SEGURA_S;
                int achouLugar = -1;
                for (int t = lembra ? -1 : 0; t < 3 && achouLugar < 0; t++)
                {
                    int lugar = t < 0 ? mem.lugar : t;
                    if (t >= 0 && lembra && lugar == mem.lugar) continue;
                    Lugar(lugar, c, w, h, folgaPx, out x0, out y0);
                    if (x0 < MARGEM || x0 + w > W - MARGEM || y0 < MARGEM || y0 + h > H - MARGEM) continue;
                    if (!CobrePipa(x0, y0, w, h, p, folgaPx)) achouLugar = lugar;
                }
                if (achouLugar >= 0) { mem.lugar = achouLugar; mem.vistoEm = agora; memoria[p] = mem; }
                else if (lembra)
                {
                    Lugar(mem.lugar, c, w, h, folgaPx, out x0, out y0);   // segura onde estava (só o tempo da histerese)
                    x0 = Mathf.Clamp(x0, MARGEM, W - MARGEM - w); y0 = Mathf.Clamp(y0, MARGEM, H - MARGEM - h);
                }
                else continue;
                usados++;
                bool meu = p == doJogador;
                if (meu != r.doJogador || !r.ligado)
                {
                    r.doJogador = meu;
                    r.texto.color = meu ? Pv.Laranja : Color.white;
                }
                if (m != r.metros)
                {
                    r.metros = m;
                    r.texto.text = Texto(m);
                    r.el.sizeDelta = new Vector2(wC, ALTURA);
                }
                float d = Mathf.Sqrt(distEscolhidas[i]);
                float fade = Mathf.Max(0.01f, aj.rotuloEsmaecer);
                float a = Mathf.Clamp01((aj.rotuloDistMax - d) / fade);
                if (!Mathf.Approximately(r.grupo.alpha, a)) r.grupo.alpha = a;
                r.el.anchoredPosition = new Vector2((x0 + 0.5f * w) / sf, y0 / sf);   // pivô (0,5; 0): meio de baixo
                if (!r.ligado) { r.ligado = true; r.el.gameObject.SetActive(true); }
            }
            for (int i = usados; i < rotulos.Length; i++)
            {
                var r = rotulos[i];
                if (r.ligado) { r.ligado = false; r.el.gameObject.SetActive(false); }
            }
            // 04/12: a memória de lugar esquece pipa sumida/destruída (a cada 5 s, sem alocar)
            if (Time.unscaledTime - limpouEm > 5f)
            {
                limpouEm = Time.unscaledTime;
                esquecer.Clear();
                foreach (var kv in memoria) if (kv.Key == null || Time.unscaledTime - Mathf.Max(kv.Value.vistoEm, kv.Value.ceuEm) > 2f) esquecer.Add(kv.Key);
                for (int i = 0; i < esquecer.Count; i++) memoria.Remove(esquecer[i]);
                esquecer.Clear();
            }
            for (int i = 0; i < n; i++) escolhidas[i] = null;   // nada segura uma pipa destruída
            for (int j = 0; j < nOcl; j++) oclPipa[j] = null;
        }

        /// <summary>Teste/diagnóstico: quantos rótulos estão à mostra agora e o texto do i-ésimo.</summary>
        /// <summary>06/12/2026 (item 4): pipas no céu sem rótulo por estarem atrás do cenário no último quadro.</summary>
        public int Ocultos => ocultosAgora;
        public int Visiveis { get { int c = 0; foreach (var r in rotulos) if (r.ligado) c++; return c; } }
        public string TextoDe(int i) => i >= 0 && i < rotulos.Length && rotulos[i].ligado ? rotulos[i].texto.text : null;
    }
}
