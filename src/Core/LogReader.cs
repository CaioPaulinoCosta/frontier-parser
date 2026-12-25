using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace FrontierParser.Core
{
    /// <summary>
    /// Lê as mensagens do ft_chat em um CitizenFX_log_*.log. Cada chamada a <see cref="ReadNew"/>
    /// continua de onde a anterior parou, então serve para a leitura completa e para a prévia ao vivo.
    /// </summary>
    public sealed class LogReader
    {
        /// <summary>Recurso que grava o chat; identifica uma conexão ao Frontier 1899.</summary>
        private const string ChatResource = "ft_chat";

        // Formato escrito por ft_chat/client/chatlog.lua. O </span> final é ancorado no fim da linha.
        private static readonly Regex ChatPattern = new Regex(
            @"^\[\s*(?<ms>\d+)\]\s+\[[^\]]*\]\s+[^/]*/ <span style=""color: rgb\(255, 255, 255\);"">(?:\[(?<time>\d{2}:\d{2}:\d{2})\] )?(?<text>.*)</span>\s*$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex BeginPattern = new Regex(
            @"^\[\s*(?<ms>\d+)\].*--- BEGIN LOGGING AT (?<date>.+?) ---", RegexOptions.CultureInvariant);

        private static readonly Regex ResourcesPattern = new Regex(
            @"^\[\s*\d+\]\s+\[[^\]]*\]\s+[^/]*/ Required resources: (?<list>.*)$", RegexOptions.CultureInvariant);

        private static readonly Regex FileNamePattern = new Regex(
            @"^CitizenFX_log_(?<date>\d{4}-\d{2}-\d{2}T\d{6})", RegexOptions.CultureInvariant);

        private readonly List<ChatLine> _lines = new List<ChatLine>();
        private long _offset;
        private long _startMilliseconds;
        private DateTime _startUtc;
        private bool? _onFrontier;

        public LogReader(string path)
        {
            Path = path;
            Reset();
        }

        public string Path { get; }

        public IReadOnlyList<ChatLine> Lines => _lines;

        /// <summary>Início do log, no horário deste computador.</summary>
        public DateTime StartedAt => _startUtc.ToLocalTime();

        /// <summary>Houve ao menos uma conexão ao Frontier 1899 neste log.</summary>
        public bool ConnectedToFrontier { get; private set; }

        /// <summary>Lê o que foi acrescentado ao arquivo e devolve só as mensagens novas.</summary>
        public IReadOnlyList<ChatLine> ReadNew()
        {
            var added = new List<ChatLine>();
            foreach (string line in ReadCompleteLines())
            {
                ChatLine? chat = Process(line);
                if (chat != null) added.Add(chat);
            }

            _lines.AddRange(added);
            return added;
        }

        private void Reset()
        {
            _lines.Clear();
            _offset = 0;
            _startMilliseconds = 0;
            _onFrontier = null;
            ConnectedToFrontier = false;

            Match name = FileNamePattern.Match(System.IO.Path.GetFileName(Path));
            _startUtc = name.Success && DateTime.TryParseExact(name.Groups["date"].Value, "yyyy-MM-dd'T'HHmmss",
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime start)
                ? start
                : File.GetCreationTimeUtc(Path);
        }

        private IEnumerable<string> ReadCompleteLines()
        {
            byte[] data;

            // O RedM mantém o arquivo aberto para escrita durante o jogo.
            using (var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (stream.Length < _offset) Reset();

                stream.Seek(_offset, SeekOrigin.Begin);
                using (var buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    data = buffer.ToArray();
                }
            }

            // A última linha pode estar pela metade: ela fica para a próxima leitura.
            int end = Array.LastIndexOf(data, (byte)'\n') + 1;
            _offset += end;
            return end == 0
                ? Array.Empty<string>()
                : Encoding.UTF8.GetString(data, 0, end - 1).Split('\n');
        }

        private ChatLine? Process(string line)
        {
            // Filtro barato antes das expressões regulares: quase nenhuma linha do log é de chat.
            if (line.IndexOf("<span style=", StringComparison.Ordinal) >= 0)
                return ProcessChat(line);

            if (line.IndexOf("Required resources: ", StringComparison.Ordinal) >= 0)
            {
                Match resources = ResourcesPattern.Match(line);
                if (resources.Success)
                {
                    _onFrontier = Array.IndexOf(resources.Groups["list"].Value.Split(new[] { ' ', '\r' }, StringSplitOptions.RemoveEmptyEntries), ChatResource) >= 0;
                    ConnectedToFrontier |= _onFrontier.Value;
                }
            }
            else if (line.IndexOf("BEGIN LOGGING AT", StringComparison.Ordinal) >= 0)
            {
                Match begin = BeginPattern.Match(line);
                if (begin.Success && DateTime.TryParseExact(begin.Groups["date"].Value, "ddd MMM d HH:mm:ss yyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out DateTime start))
                {
                    _startUtc = start;
                    _startMilliseconds = long.Parse(begin.Groups["ms"].Value, CultureInfo.InvariantCulture);
                }
            }

            return null;
        }

        private ChatLine? ProcessChat(string line)
        {
            // Outro servidor pode usar o mesmo formato; sem a lista de recursos, aceita.
            if (_onFrontier == false) return null;

            Match match = ChatPattern.Match(line);
            if (!match.Success) return null;

            string time = match.Groups["time"].Success
                ? match.Groups["time"].Value
                : _startUtc.AddMilliseconds(long.Parse(match.Groups["ms"].Value, CultureInfo.InvariantCulture) - _startMilliseconds)
                    .ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);

            return new ChatLine(time, match.Groups["text"].Value);
        }
    }
}
