using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Objetos na mão quando o morador apanha (09/10/2026, Eduardo: "quando bati no cara que segura o celular, ele fica fazendo os
    /// golpes parado na pose de segurar o celular… precisa guardar o celular e começar a luta; lata de refrigerante, vassoura e
    /// objetos que pode descartar ele precisa largar antes de lutar").
    /// No 1º golpe: a mão sai da orelha (<see cref="Telefonando"/>) e do gole (<see cref="Bebendo"/>); a LATA cai da mão com física de
    /// verdade (Rigidbody + colisor do tamanho real, quica e rola no chão, sem atravessar o próprio morador) e fica no chão como lixo.
    /// O CELULAR fica na mão durante o cambalear; antes de partir para a briga o <see cref="RevideNpc"/> toca o
    /// gesto_guardar_celular_APROVADA (Blender, 1,4 s) e o celular entra no bolso no quadro <see cref="QUADRO_BOLSO"/>.
    /// Se o morador não revidar (foge, só xinga), quem estava ao telefone volta ao telefone.
    /// </summary>
    public class ObjetosNaBriga : MonoBehaviour
    {
        /// <summary>Animação aprovada de guardar o celular no bolso (Resources).</summary>
        public const string CLIPE_GUARDAR = "pose_gesto_guardar_celular";
        /// <summary>Quadro (30 q/s) em que o celular já está no fundo do bolso e some.</summary>
        public const float QUADRO_BOLSO = 29f;
        const float LATA_KG = 0.35f;          // lata de 350 ml quase cheia
        const float LIXO_S = 300f;            // a lata fica no chão 5 min

        Morador morador; GestosNpc gestos; Telefonando tel; Bebendo beb;
        bool telAntes, bebAntes, preparado;
        Objetos.ObjetoPreso celularAntigo;
        static PhysicsMaterial matLata;

        /// <summary>Tem celular na mão (ao telefone, gesto de celular ou celular antigo) e ainda não guardou.</summary>
        public bool TemCelular { get; private set; }

        /// <summary>O componente do morador (cria na 1ª vez).</summary>
        public static ObjetosNaBriga De(GameObject g) { var o = g.GetComponent<ObjetosNaBriga>(); return o != null ? o : g.AddComponent<ObjetosNaBriga>(); }

        void Awake() { morador = GetComponent<Morador>(); gestos = GetComponent<GestosNpc>(); }

        /// <summary>Levou um golpe de quem está em 'atacante': solta o que é descartável e tira a mão do telefone/gole.</summary>
        public void Apanhou(Vector3 atacante)
        {
            if (gestos == null) gestos = GetComponent<GestosNpc>();
            if (!preparado)
            {
                preparado = true;
                tel = GetComponent<Telefonando>(); beb = GetComponent<Bebendo>();
                telAntes = tel != null && tel.enabled; bebAntes = beb != null && beb.enabled;
                if (tel != null) tel.enabled = false;
                if (beb != null) beb.enabled = false;
                if (telAntes) TemCelular = true;
                if (gestos != null && gestos.Atual == GestosNpc.Gesto.Celular) TemCelular = true;
            }
            var fora = transform.position - atacante; fora.y = 0f;
            fora = fora.sqrMagnitude > 1e-4f ? fora.normalized : -transform.forward;
            // lata do morador antigo (Objetos) e a do gesto de beber
            if (morador != null)
                for (int i = morador.props.Count - 1; i >= 0; i--)
                {
                    var p = morador.props[i];
                    if (p == null || p.pivot == null) continue;
                    if (p.prop == "lata") { morador.props.RemoveAt(i); Largar(p.pivot.gameObject, fora); }
                    else if (p.prop == "celular" && p.naMao) { celularAntigo = p; TemCelular = true; }
                }
            if (gestos != null)
            {
                var lata = gestos.TirarLata();
                if (lata != null) Largar(lata, fora);
                gestos.EsquecerHabito(GestosNpc.Gesto.Beber);     // sem lata, sem golinhos
            }
            if (beb != null) bebAntes = false;                     // a lata foi para o chão: não volta a beber
        }

        /// <summary>
        /// Começo do guardar o celular (RevideNpc): o celular antigo some e o celular do gesto (encaixe aprovado na mão) passa a
        /// seguir a mão até o bolso.
        /// </summary>
        public void ComecarGuardar()
        {
            if (celularAntigo != null && celularAntigo.pivot != null) celularAntigo.pivot.gameObject.SetActive(false);
            if (gestos != null) gestos.forcarCelular = true;
        }

        /// <summary>O celular entrou no bolso: some de vez (não volta para a orelha).</summary>
        public void Guardou()
        {
            if (gestos != null) gestos.forcarCelular = false;
            if (celularAntigo != null && morador != null) { morador.props.Remove(celularAntigo); celularAntigo = null; }
            TemCelular = false; telAntes = false;
        }

        /// <summary>Terminou de apanhar e NÃO vai brigar: volta ao telefone/gole se o objeto ainda está na mão.</summary>
        public void Retomar()
        {
            if (gestos != null) gestos.forcarCelular = false;
            if (celularAntigo != null && celularAntigo.pivot != null) celularAntigo.pivot.gameObject.SetActive(true);
            if (tel != null && telAntes && celularAntigo != null) tel.enabled = true;
            if (beb != null && bebAntes) beb.enabled = true;
            preparado = false;
        }

        /// <summary>Solta o objeto: sai da mão com o tranco do golpe e cai com física (gravidade, quique, rolar).</summary>
        void Largar(GameObject obj, Vector3 fora)
        {
            if (obj == null) return;
            var t = obj.transform;
            t.SetParent(null, true);
            obj.SetActive(true);
            // colisor do tamanho real: a lata é um cilindro (cápsula no eixo maior), medida pela malha
            var b = LimitesLocais(t);
            var col = obj.AddComponent<CapsuleCollider>();
            var s = b.size; int eixo = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
            col.direction = eixo; col.center = b.center;
            col.height = s[eixo];
            col.radius = 0.5f * Mathf.Max(eixo == 0 ? s.y : s.x, eixo == 2 ? s.y : s.z);
            if (matLata == null) matLata = new PhysicsMaterial("lata") { bounciness = 0.35f, dynamicFriction = 0.35f, staticFriction = 0.5f,
                                                                        bounceCombine = PhysicsMaterialCombine.Maximum };
            col.sharedMaterial = matLata;
            foreach (var c in GetComponentsInChildren<Collider>()) if (c != col) Physics.IgnoreCollision(col, c);
            var rb = obj.AddComponent<Rigidbody>();
            rb.mass = LATA_KG; rb.linearDamping = 0.05f; rb.angularDamping = 0.3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // tranco: a mão abre com o soco, a lata sai para trás/lado de quem apanhou e gira
            var lado = Vector3.Cross(Vector3.up, fora) * Random.Range(-0.6f, 0.6f);
            rb.linearVelocity = (fora * Random.Range(1.2f, 2.0f) + lado) + Vector3.up * Random.Range(0.6f, 1.2f);
            rb.angularVelocity = Random.onUnitSphere * Random.Range(6f, 12f);
            Destroy(obj, LIXO_S);
        }

        /// <summary>Caixa envolvente das malhas do objeto no espaço local dele.</summary>
        static Bounds LimitesLocais(Transform t)
        {
            bool tem = false; var b = new Bounds();
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = t.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p);
                }
            }
            if (!tem) b = new Bounds(Vector3.zero, Vector3.one * 0.1f / Mathf.Max(1e-4f, t.lossyScale.x));
            return b;
        }
    }
}
