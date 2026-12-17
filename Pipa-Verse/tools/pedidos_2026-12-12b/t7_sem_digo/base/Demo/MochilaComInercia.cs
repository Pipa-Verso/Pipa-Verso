using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Mochila com inércia: massa pendurada numa mola presa no alto (alças). Quando o corpo
    /// acelera, freia ou vira, a mochila atrasa e volta, balançando com amortecimento. Nunca
    /// entra nas costas (o deslocamento para dentro do corpo é cortado); gira em volta do ponto
    /// das alças, então o topo fica no lugar e o fundo é o que balança.
    /// Roda depois da pose e do espelho do avatar (a posição de repouso segue o peito).
    /// </summary>
    [DefaultExecutionOrder(10008)]
    public class MochilaComInercia : MonoBehaviour
    {
        /// <summary>rigidez da mola (1/s²) e amortecimento (1/s)</summary>
        public float rigidez = 260f, amortecimento = 26f;
        /// <summary>quanto da aceleração do corpo a mochila sente (massa solta nas alças)</summary>
        public float resposta = 0.35f;
        // mochila presa pelas alças mexe pouco: até 2 cm e 5°
        const float DeslocMax = 0.02f, AnguloMax = 5f;

        Transform peito;
        Vector3 localPos;
        Quaternion localRot;
        Vector3 frenteLocal; // frente do corpo no espaço do peito
        float meiaAltura;
        Vector3 offset, vel, pivoAnt, velAnt;
        bool iniciado;

        public void Configurar(Vector3 frenteMundo, float altura)
        {
            peito = transform.parent;
            localPos = transform.localPosition;
            localRot = transform.localRotation;
            frenteLocal = peito != null ? peito.InverseTransformDirection(frenteMundo) : Vector3.forward;
            meiaAltura = Mathf.Max(0.05f, altura * 0.5f);
            iniciado = false;
        }

        void LateUpdate()
        {
            if (peito == null) return;
            float dt = Time.deltaTime;
            // repouso (seguindo o peito já animado)
            var repousoPos = peito.TransformPoint(localPos);
            var repousoRot = peito.rotation * localRot;
            var cima = peito.rotation * (localRot * Vector3.up);
            var pivo = repousoPos + cima * meiaAltura; // ponto das alças
            if (dt <= 0f) { transform.SetPositionAndRotation(repousoPos, repousoRot); return; }
            if (!iniciado) { pivoAnt = pivo; velAnt = Vector3.zero; iniciado = true; }
            // aceleração do ponto de apoio: a mochila "fica para trás" o oposto dela
            var velPivo = (pivo - pivoAnt) / dt;
            var acel = (velPivo - velAnt) / dt;
            pivoAnt = pivo; velAnt = velPivo;
            acel = Vector3.ClampMagnitude(acel, 40f);
            // mola amortecida no deslocamento do centro em relação ao repouso
            var forca = -rigidez * offset - amortecimento * vel - acel * resposta;
            vel += forca * dt;
            offset += vel * dt;
            // nunca para dentro das costas
            var frenteMundo = peito.TransformDirection(frenteLocal).normalized;
            float dentro = Vector3.Dot(offset, frenteMundo);
            if (dentro > 0f) { offset -= frenteMundo * dentro; float vd = Vector3.Dot(vel, frenteMundo); if (vd > 0f) vel -= frenteMundo * vd; }
            offset = Vector3.ClampMagnitude(offset, DeslocMax);
            // gira em volta do pivô (alças) para o centro chegar a repouso + offset
            var braco = repousoPos - pivo;
            var novo = braco + offset;
            var giro = Quaternion.FromToRotation(braco, novo);
            float ang = Quaternion.Angle(Quaternion.identity, giro);
            if (ang > AnguloMax) giro = Quaternion.Slerp(Quaternion.identity, giro, AnguloMax / ang);
            transform.SetPositionAndRotation(pivo + giro * braco, giro * repousoRot);
        }
    }
}
