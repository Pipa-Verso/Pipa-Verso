using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 20/10/2026 (Eduardo: "quando a gente entra nos lugares a parte de fora fica aparecendo na câmera, precisamos de foco somente
    /// na parte de dentro, igual no GTA"). Fica na câmera do jogo enquanto o jogador está num interior:
    ///  1) <see cref="Prender"/> (chamado pelo CameraRig na 3ª pessoa): a câmera para na frente da primeira parede/teto/chão entre a
    ///     cabeça e ela (vidro e plantas também bloqueiam aqui dentro) e nunca sai da caixa do cômodo encolhida 0,25 m;
    ///  2) sala FECHADA (fora do mapa: Prólogo, casa, lojas antigas): a câmera só desenha até o tamanho do cômodo (plano de corte
    ///     distante) e o fundo vira cor escura sólida no lugar do céu. As salas ficam a ~300 m de altura, longe de tudo, então o
    ///     corte distante tira a cidade inteira sem mexer em camadas nem desligar milhares de renderers (mais barato e seguro:
    ///     o que nasce dentro da sala — foto na mão, bike na garagem, marcadores — continua aparecendo).
    /// Só vale com a câmera DENTRO da caixa da sala (com folga de 2 m): câmera de cutscene/fala posta em outro lugar não é afetada.
    /// Roda depois do VisaoPorAltura (820, que reescreve o corte distante todo quadro) e antes do EspelhoPlanar (30000, que copia
    /// a câmera principal), então o espelho do Prólogo herda o mesmo corte e o mesmo fundo.
    /// </summary>
    [DefaultExecutionOrder(900)]
    [RequireComponent(typeof(Camera))]
    public class CameraInterior : MonoBehaviour
    {
        /// <summary>Cor do fundo dentro de sala fechada (janelas e frestas).</summary>
        public static Color FundoDentro = new Color(0.035f, 0.035f, 0.04f, 1f);
        const float ENCOLHER = 0.25f, RAIO = 0.2f, FOLGA_DENTRO = 2f, FOLGA_CORTE = 2f;

        static Transform sala;
        static bool fechada, temCaixa;
        // 26/11/2026 (t07): caixa dada por quem entrou (loja de vitrine Reelo Bikes/Skate: o cômodo vem do piso e das paredes medidos,
        // não dos renderers do marcador) — o Recalcular não a troca
        static bool caixaFixa;
        static Bounds caixa;
        static readonly RaycastHit[] buffer = new RaycastHit[32];

        Camera cam;
        bool aplicado;
        float corteAntes, corteNosso;
        CameraClearFlags fundoAntes;
        Color corAntes;

        /// <summary>Há um interior ativo (sala ligada).</summary>
        public static bool Ativo => sala != null && sala.gameObject.activeInHierarchy;

        /// <summary>Sala do interior ativo (null fora). 21/10/2026: o Hall da Fama (JogoHall) só desliga a câmera se for a dele.</summary>
        public static Transform SalaAtual => sala;

        /// <summary>Entrou num interior (ou trocou de sala do Prólogo). <paramref name="salaFechada"/> = fora do mapa (sem vitrine para a rua).</summary>
        public static void Entrar(Camera camera, Transform s, bool salaFechada)
        {
            sala = s; fechada = salaFechada; caixaFixa = false;
            temCaixa = CalcularCaixa(s, out caixa);
            if (camera != null && camera.GetComponent<CameraInterior>() == null) camera.gameObject.AddComponent<CameraInterior>();
            if (!temCaixa) Debug.LogWarning($"[CameraInterior] sala {(s != null ? s.name : "?")} sem renderers/colisores: só a colisão da câmera vale");
        }

        /// <summary>
        /// 26/11/2026 (t07, Eduardo: "dentro da loja ao girar a câmera não pode atravessar parede/vidro e mostrar o lado de fora"):
        /// entrou num cômodo cuja caixa (mundo, do piso ao teto, até a face de dentro das paredes e do vidro) quem chama já mediu —
        /// as lojas de vitrine Reelo Bikes/Reelo Skate (LojaVitrineRodas.CaixaCamera), que antes não prendiam a câmera.
        /// </summary>
        public static void Entrar(Camera camera, Transform s, bool salaFechada, Bounds caixaDoComodo)
        {
            sala = s; fechada = salaFechada;
            caixa = caixaDoComodo; temCaixa = true; caixaFixa = true;
            if (camera != null && camera.GetComponent<CameraInterior>() == null) camera.gameObject.AddComponent<CameraInterior>();
        }

        /// <summary>
        /// 18/11/2026 (T14): refaz a caixa da sala atual — os móveis e paredes da sala fechada chegam com a cena de setor perto
        /// (PecasDaSala) alguns quadros DEPOIS do teleporte para dentro; quem os recebe chama isto.
        /// </summary>
        public static void Recalcular()
        {
            if (sala == null || caixaFixa) return;
            temCaixa = CalcularCaixa(sala, out caixa);
        }

        /// <summary>Saiu do interior: o próximo LateUpdate devolve o corte distante e o céu.</summary>
        public static void Sair() { sala = null; temCaixa = false; fechada = false; caixaFixa = false; }

        /// <summary>
        /// 3ª pessoa: devolve a posição da câmera presa dentro do cômodo. Sem interior, devolve <paramref name="pos"/> como veio.
        /// </summary>
        public static Vector3 Prender(Vector3 cabeca, Vector3 pos)
        {
            if (!Ativo) return pos;
            var v = pos - cabeca;
            float L = v.magnitude;
            if (L > 0.02f)
            {
                var dir = v / L;
                float d = L;
                bool trasAntes = Physics.queriesHitBackfaces;
                Physics.queriesHitBackfaces = true;   // parede do Blender de uma face só também segura
                try
                {
                    // aqui dentro nada é atravessável (vidro da vitrine, vaso, toldo): sem a lista do ColisaoCamera
                    int n = Physics.SphereCastNonAlloc(cabeca, RAIO, dir, buffer, L, Tri.MascaraCamera, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++)
                    {
                        var h = buffer[i];
                        if (h.distance <= 0f && h.point == Vector3.zero) continue;   // já começava encostado: o raio abaixo cuida
                        if (h.distance < d) d = h.distance;
                    }
                    // raio fino: pega a parede que a esfera já começava tocando (o SphereCast ignora essas)
                    if (Physics.Raycast(cabeca, dir, out var r, L, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                        d = Mathf.Min(d, r.distance - RAIO);
                }
                finally { Physics.queriesHitBackfaces = trasAntes; }
                d = Mathf.Clamp(d - 0.02f, 0.05f, L);
                pos = cabeca + dir * d;
            }
            // caixa do cômodo encolhida: só quando a cabeça está dentro dela (senão a caixa não é deste cômodo e não se usa)
            if (temCaixa)
            {
                var min = caixa.min + Vector3.one * ENCOLHER;
                var max = caixa.max - Vector3.one * ENCOLHER;
                bool cabecaDentro = cabeca.x > min.x && cabeca.y > min.y && cabeca.z > min.z && cabeca.x < max.x && cabeca.y < max.y && cabeca.z < max.z;
                if (cabecaDentro)
                    pos = new Vector3(Mathf.Clamp(pos.x, min.x, max.x), Mathf.Clamp(pos.y, min.y, max.y), Mathf.Clamp(pos.z, min.z, max.z));
            }
            return pos;
        }

        void Awake() { cam = GetComponent<Camera>(); }

        void LateUpdate()
        {
            bool aplicar = Ativo && fechada && temCaixa && cam != null && Dentro(cam.transform.position, FOLGA_DENTRO);
            if (aplicar)
            {
                if (!aplicado)
                {
                    corteAntes = cam.farClipPlane; fundoAntes = cam.clearFlags; corAntes = cam.backgroundColor;
                    aplicado = true;
                }
                else if (!Mathf.Approximately(cam.farClipPlane, corteNosso)) corteAntes = cam.farClipPlane;   // VisaoPorAltura reescreveu
                // até o canto mais longe do cômodo + folga; nunca maior que o corte de fora
                corteNosso = Mathf.Max(cam.nearClipPlane + 1f, Mathf.Min(corteAntes, caixa.size.magnitude + FOLGA_CORTE));
                cam.farClipPlane = corteNosso;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = FundoDentro;
            }
            else if (aplicado) Restaurar();
        }

        void OnDisable() { if (aplicado) Restaurar(); }

        void Restaurar()
        {
            aplicado = false;
            if (cam == null) return;
            if (Mathf.Approximately(cam.farClipPlane, corteNosso)) cam.farClipPlane = corteAntes;   // outro script já mexeu: deixa o dele
            cam.clearFlags = fundoAntes;
            cam.backgroundColor = corAntes;
        }

        static bool Dentro(Vector3 p, float folga)
        {
            var b = caixa; b.Expand(folga * 2f);
            return b.Contains(p);
        }

        /// <summary>Caixa do cômodo: renderers (sem partículas nem UI) e colisores sólidos da sala.</summary>
        static bool CalcularCaixa(Transform s, out Bounds b)
        {
            b = default; bool tem = false;
            if (s == null) return false;
            foreach (var r in s.GetComponentsInChildren<Renderer>(false))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.GetComponentInParent<Canvas>() != null) continue;
                if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds);
            }
            foreach (var c in s.GetComponentsInChildren<Collider>(false))
            {
                if (c.isTrigger) continue;
                if (!tem) { b = c.bounds; tem = true; } else b.Encapsulate(c.bounds);
            }
            // 18/11/2026 (T14): sala fechada dividida em setores: as paredes, o piso e os móveis estão nas cenas perto carregadas
            if (fechada)
            {
                foreach (var p in PipaVerse.Mundo.PecasDaSala.Ligadas(s))
                {
                    if (p == null) continue;
                    foreach (var r in p.GetComponentsInChildren<Renderer>(false))
                    {
                        if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                        if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds);
                    }
                    foreach (var c in p.GetComponentsInChildren<Collider>(false))
                    {
                        if (c.isTrigger) continue;
                        if (!tem) { b = c.bounds; tem = true; } else b.Encapsulate(c.bounds);
                    }
                }
            }
            // caixa absurda (algum objeto da sala longe do cômodo) não serve para prender a câmera
            if (tem && (b.size.x > 60f || b.size.y > 30f || b.size.z > 60f)) { Debug.LogWarning($"[CameraInterior] caixa de {s.name} grande demais ({b.size}): ignorada"); return false; }
            return tem;
        }
    }
}
