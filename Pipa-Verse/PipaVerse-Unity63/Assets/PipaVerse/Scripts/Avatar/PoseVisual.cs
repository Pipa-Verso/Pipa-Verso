using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Quem mexe em ossos ou prende objetos na mão de um morador implementa isto.
    /// Quando o morador ganha o avatar Genies (visível, com outras proporções),
    /// passa a trabalhar nos ossos do avatar visível em vez dos do modelo
    /// antigo, que fica escondido tocando as animações: a vassoura fica nas
    /// mãos que se vê, o celular na orelha que se vê (26/09/2026).
    /// Os ossos do Genies têm os mesmos nomes do Mixamo (RightHand, LeftArm...).
    /// </summary>
    public interface IPoseVisual
    {
        void UsarVisual(Transform raizVisual);
    }

    /// <summary>Atualiza os objetos na mão do morador depois da cópia de pose para o avatar visível.</summary>
    [DefaultExecutionOrder(10003)]
    public class ObjetosNoVisual : MonoBehaviour
    {
        public Morador morador;
        void LateUpdate()
        {
            if (morador == null) return;
            foreach (var p in morador.props) Objetos.AtualizarObjeto(p, morador);
        }
    }
}
