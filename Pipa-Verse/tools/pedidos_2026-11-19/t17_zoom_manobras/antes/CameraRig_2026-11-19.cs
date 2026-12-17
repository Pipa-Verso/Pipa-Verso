using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Câmera em terceira pessoa (sobre o ombro) e primeira pessoa (CameraRig.ts).
    /// yaw = 0 olha para o norte (−Z); pitch > 0 olha para cima.
    /// </summary>
    public class CameraRig
    {
        const float ALTURA_OLHO = 1.62f;
        const float ALTURA_PIVO = 1.55f;

        public float sensibilidade = 0.0025f;
        public float distancia = 5.5f;
        float distAtual = 5.5f;
        // 20/10/2026: dentro de interior (CameraInterior), distância cabeça→câmera depois de presa no cômodo; volta suave
        float distInterior = -1f;
        public float atrasoAssistencia = 1.2f;
        /// <summary>
        /// 03/11/2026 (Eduardo: "a câmera precisa se mexer automaticamente seguindo a pipa"): rapidez (1/s) com que a câmera vira
        /// para a pipa no ar (guinada e pitch limitado por pitchMinAssist/pitchMaxAssist). Empinando, WASD anda e não mexe a
        /// câmera; só as setas/analógico direito reiniciam o atraso (atrasoAssistencia).
        /// </summary>
        public float taxaAssistencia = 2.5f;
        public bool primeiraPessoa;
        public float yaw;
        public float pitch = 0.12f;
        /// <summary>
        /// 03/11/2026 (Eduardo: "com a pipa no ar a câmera joga pra baixo, travada"): a assistência que vira a câmera para a pipa
        /// levava o pitch até 0,75 da elevação dela (pipa alta: elev = -0,22, câmera ~1,2 m abaixo do pivô, batendo no chão).
        /// Agora o pitch da assistência fica entre estes limites (rad) e olhar mais para cima é com o mouse/analógico.
        /// </summary>
        public float pitchMinAssist = -0.2f, pitchMaxAssist = 0.35f;
        /// <summary>Com uma pipa em foco a câmera nunca desce abaixo desta elevação (rad) sobre o pivô do ombro.</summary>
        public float elevMinPipa = 0.12f;
        /// <summary>
        /// 03/11/2026 (primeira pessoa com braços): olho do avatar no mundo, posto pelo Jogo a cada quadro (null = ALTURA_OLHO
        /// acima dos pés). O plano próximo vai para nearPrimeiraPessoa: perto o bastante para não cortar antebraço e mão
        /// (≥ 25 cm do olho) e longe o bastante para não mostrar a gola por dentro (0,02 mostrava, Prólogo 22/10).
        /// </summary>
        [System.NonSerialized] public Vector3? olhoPrimeiraPessoa;
        public float nearPrimeiraPessoa = 0.08f;
        float nearTerceira = -1f;

        public readonly Camera camera;
        float idleTime;
        // 19/10/2026 (Eduardo: "a câmera nas manobras precisa mudar o foco automaticamente pra aparecer o avatar de corpo inteiro no
        // skate"): enquanto alguém pede Enquadrar (manobra de skate), a câmera mira o meio do conjunto corpo + skate e se afasta o
        // necessário (pela abertura vertical da lente, 40 % de folga) para caber dos pés/shape até a cabeça; entra e sai suave
        bool enqPedido; Vector3 enqCentro, enqDesl; float enqAltura, pesoEnq;
        const float ENQ_FOLGA = 1.4f, ENQ_DIST_MIN = 2.2f, ENQ_DIST_MAX = 6.5f;

        /// <summary>Enquadra neste quadro o volume de baixo até cima (ex.: shape até a cabeça na manobra de skate).</summary>
        public void Enquadrar(Vector3 baixo, Vector3 cima)
        {
            enqPedido = true; enqCentro = (baixo + cima) * 0.5f; enqAltura = Mathf.Max(0.5f, cima.y - baixo.y);
        }

        public CameraRig(Camera camera)
        {
            this.camera = camera;
        }

        public void AplicarMouse(float dx, float dy)
        {
            if (dx == 0f && dy == 0f) return;
            idleTime = 0f;
            yaw -= dx * sensibilidade;
            pitch -= dy * sensibilidade;
            LimitarPitch();
        }

        public void Zoom(float steps)
        {
            distancia = Mathf.Clamp(distancia + steps * 0.6f, 2.5f, 10f);
        }

        public void AlternarModo()
        {
            primeiraPessoa = !primeiraPessoa;
            LimitarPitch();
        }

        /// <summary>Direção horizontal "para frente" da câmera (Three: (−sin, 0, −cos) → X espelhado).</summary>
        public Vector3 Frente() => new Vector3(Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
        public Vector3 Direita() => new Vector3(-Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));

        /// <summary>
        /// 10/11/2026 (agente QQ; coordenador: o Eduardo aprova o tingir em 512 vendo o avatar de FRENTE): retrato da conferência por
        /// fotos (PercursoTeste "rosto"). Com valor, a câmera fica em <c>alvo + frente × distância</c> mirando o <c>alvo</c> (o rosto ou o
        /// meio do corpo, centralizado), sem ombro, sem assistência nem colisão. Null = câmera normal. Só o -conferir usa.
        /// </summary>
        public (Vector3 alvo, Vector3 frente, float dist)? retrato;

        public void Update(float dt, Vector3 feet, Vector3? focus)
        {
            if (retrato.HasValue)
            {
                var r = retrato.Value;
                var f = new Vector3(r.frente.x, 0f, r.frente.z); f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
                camera.transform.position = r.alvo + f * r.dist;
                camera.transform.rotation = Quaternion.LookRotation(-f, Vector3.up);
                return;
            }
            idleTime += dt;
            if (focus.HasValue && idleTime > atrasoAssistencia)
            {
                float eyeY = feet.y + ALTURA_OLHO;
                float dx = focus.Value.x - feet.x;
                float dz = focus.Value.z - feet.z;
                float targetYaw = Mathf.Atan2(dx, -dz);
                float elevation = Mathf.Atan2(focus.Value.y - eyeY, Mathf.Sqrt(dx * dx + dz * dz));
                float k = 1f - Mathf.Exp(-taxaAssistencia * dt);
                yaw += Tri.Wrap(targetYaw - yaw) * k;
                pitch += (Mathf.Clamp(elevation * 0.75f, pitchMinAssist, pitchMaxAssist) - pitch) * k;
                LimitarPitch();
            }

            float cp = Mathf.Cos(pitch);
            var look = new Vector3(Mathf.Sin(yaw) * cp, Mathf.Sin(pitch), -Mathf.Cos(yaw) * cp);

            if (primeiraPessoa)
            {
                if (nearTerceira < 0f) nearTerceira = camera.nearClipPlane;
                camera.nearClipPlane = nearPrimeiraPessoa;
                camera.transform.position = olhoPrimeiraPessoa ?? feet + Vector3.up * ALTURA_OLHO;
                camera.transform.rotation = Quaternion.LookRotation(look, Vector3.up);
                return;
            }
            if (nearTerceira > 0f) { camera.nearClipPlane = nearTerceira; nearTerceira = -1f; }

            if (enqPedido) enqDesl = enqCentro - feet; else enqCentro = feet + enqDesl;   // saindo da manobra: o centro acompanha o jogador
            pesoEnq = Mathf.MoveTowards(pesoEnq, enqPedido ? 1f : 0f, dt / 0.35f); enqPedido = false;
            float pe = Mathf.SmoothStep(0f, 1f, pesoEnq);

            // pivô sobre o ombro: o deslocamento lateral encurta se houver parede ao lado
            var cabeca = new Vector3(feet.x, feet.y + ALTURA_PIVO, feet.z);
            var lado = Direita();
            float ombro = 0.55f;
            if (PipaVerse.GTA4.ColisaoCamera.SphereCast(cabeca, 0.22f, lado, out var hl, ombro, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                ombro = Mathf.Max(0f, hl.distance - 0.04f);
            var pivot = cabeca + lado * ombro;
            float elev = Mathf.Clamp(-pitch * 0.9f + 0.2f, focus.HasValue ? elevMinPipa : -0.22f, 1.1f);   // pipa no ar: sempre acima do ombro
            float dist = distancia;
            if (pe > 0f)
            {
                // manobra: pivô no meio do corpo + skate (sem ombro), um pouco de cima, longe o bastante para caber tudo
                float meiaLente = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                float precisa = enqAltura * 0.5f * ENQ_FOLGA / Mathf.Tan(meiaLente);
                pivot = Vector3.Lerp(pivot, enqCentro, pe);
                elev = Mathf.Lerp(elev, Mathf.Clamp(elev, 0.1f, 0.5f), pe);
                dist = Mathf.Lerp(distancia, Mathf.Clamp(Mathf.Max(precisa, Mathf.Min(distancia, ENQ_DIST_MAX)), ENQ_DIST_MIN, ENQ_DIST_MAX), pe);
            }
            float back = Mathf.Cos(elev) * dist;
            var desired = new Vector3(pivot.x - Mathf.Sin(yaw) * back, pivot.y + Mathf.Sin(elev) * dist, pivot.z + Mathf.Cos(yaw) * back);

            var dir = desired - pivot;
            float len = dir.magnitude;
            dir /= len;
            float d = len;
            // a câmera nunca atravessa parede: esfera do tamanho do plano próximo, sem distância mínima
            if (PipaVerse.GTA4.ColisaoCamera.SphereCast(pivot, 0.22f, dir, out var hit, len, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                d = Mathf.Max(0.02f, hit.distance - 0.04f);
            // suaviza só a volta (aproximar é imediato, afastar é gradual)
            if (d > distAtual) d = Mathf.Lerp(distAtual, d, 1f - Mathf.Exp(-6f * dt));
            distAtual = d;
            var pos = pivot + dir * d;
            // o jogador sempre visível: se uma quina fica entre a cabeça e a câmera, a câmera chega mais perto
            var vis = pos - cabeca;
            float lv = vis.magnitude;
            if (lv > 0.05f && PipaVerse.GTA4.ColisaoCamera.SphereCast(cabeca, 0.12f, vis / lv, out var hv, lv, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                pos = cabeca + vis / lv * Mathf.Max(0.02f, hv.distance - 0.04f);
            // 20/10/2026 (Eduardo: "dentro dos lugares não pode aparecer a parte de fora"): num interior a câmera nunca passa da
            // parede/teto/chão do cômodo (vidro e vasos também seguram) nem sai da caixa da sala; aproximar é na hora, afastar é suave
            if (CameraInterior.Ativo)
            {
                var presa = CameraInterior.Prender(cabeca, pos);
                var vp = presa - cabeca;
                float dp = vp.magnitude;
                if (distInterior < 0f || dp < distInterior) distInterior = dp;
                else distInterior = Mathf.Lerp(distInterior, dp, 1f - Mathf.Exp(-6f * dt));
                pos = dp > 1e-4f ? cabeca + vp / dp * distInterior : presa;
            }
            else distInterior = -1f;
            // 18/10/2026: mergulhando, a câmera fica embaixo d'água (antes subia para fora ao olhar para baixo)
            pos = EmbaixoDagua.LimitarCamera(pivot, pos);
            camera.transform.position = pos;
            var olhar = Quaternion.LookRotation((pivot + look * 10f) - camera.transform.position, Vector3.up);
            if (pe > 0f && (enqCentro - pos).sqrMagnitude > 1e-4f)   // manobra: mira o meio do conjunto
                olhar = Quaternion.Slerp(olhar, Quaternion.LookRotation(enqCentro - pos, Vector3.up), pe);
            camera.transform.rotation = olhar;
        }

        void LimitarPitch()
        {
            float min = primeiraPessoa ? -1.4f : -0.75f;
            float max = primeiraPessoa ? 1.45f : 1.2f;
            pitch = Mathf.Clamp(pitch, min, max);
        }
    }
}
