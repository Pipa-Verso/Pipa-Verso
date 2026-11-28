namespace PipaVerse
{
    /// <summary>
    /// 18/10/2026: material da vela (cobertura) da pipa. A forma não muda, só o material (texturas aprovadas pelo Eduardo no
    /// Blender: cenarios/pipa_realista/Pipa_Impermeavel_APROVADO_2026-10-18.blend). Fica gravado no item da pipa (ItemEq.material)
    /// e na skin da loja (Catalogo.Item.material). Valor 0 = Papel: saves antigos continuam pipa de papel.
    /// </summary>
    public enum MaterialPipa
    {
        /// <summary>Papel de seda (a pipa de sempre). Não é impermeável.</summary>
        Papel = 0,
        /// <summary>Plástico liso (tipo sacola/lona fina), com fita adesiva na borda. Impermeável.</summary>
        Plastico = 1,
        /// <summary>Tecido de guarda-chuva (náilon/poliéster), com bainha costurada. Impermeável.</summary>
        Tecido = 2,
    }

    /// <summary>Regras do material da pipa (sem Unity: dá para levar ao servidor).</summary>
    public static class MateriaisPipa
    {
        /// <summary>
        /// Plástico e tecido aguentam chuva. O sistema de chuva (ainda não feito) vai usar isto:
        /// pipa de papel não sobe na chuva.
        /// </summary>
        public static bool Impermeavel(this MaterialPipa m) => m != MaterialPipa.Papel;

        /// <summary>Nome para a UI ("papel", "plástico", "tecido").</summary>
        public static string Nome(this MaterialPipa m) =>
            m == MaterialPipa.Plastico ? "plástico" : m == MaterialPipa.Tecido ? "tecido" : "papel";
    }
}
