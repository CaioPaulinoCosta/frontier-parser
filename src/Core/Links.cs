namespace FrontierParser.Core
{
    /// <summary>Todos os endereços usados pelo programa. Um endereço vazio oculta o ícone correspondente.</summary>
    public static class Links
    {
        public const string Discord = "";
        public const string Website = "";
        public const string ChatlogStudio = "";

        /// <summary>Repositório no GitHub, no formato "dono/repositorio". Vazio desliga a verificação de atualizações.</summary>
        public const string Repository = "CaioPaulinoCosta/frontier-parser";

        public static string Project => Repository.Length == 0 ? "" : "https://github.com/" + Repository;
        public static string Releases => Repository.Length == 0 ? "" : Project + "/releases";
    }
}
