using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Calculon.Parsing
{
    /// <summary>
    /// Interpreta, filtra e normaliza as tags viárias do OpenStreetMap
    /// (<c>highway</c>, <c>oneway</c>, <c>maxspeed</c> e <c>lanes</c>)
    /// com regras determinísticas de fallback.
    /// </summary>
    public class ConversorAtributos
    {
        private const double FatorMphParaKmh = 1.60934;
        private const double VelocidadePadraoGenericaKmh = 40.0;

        private static readonly Regex PadraoVelocidade = new(
            @"^\s*(?<valor>\d+(?:[.,]\d+)?)\s*(?<unidade>km/h|kmh|kph|mph)?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly Dictionary<string, double> _velocidadesPadrao;
        private readonly HashSet<string> _viasPermitidas;

        public ConversorAtributos()
        {
            _viasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "motorway",
                "motorway_link",
                "trunk",
                "trunk_link",
                "primary",
                "primary_link",
                "secondary",
                "secondary_link",
                "tertiary",
                "tertiary_link",
                "residential",
                "unclassified",
                "living_street",
                "service"
            };

            _velocidadesPadrao = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
            {
                ["motorway"] = 80.0,
                ["trunk"] = 70.0,
                ["primary"] = 60.0,
                ["secondary"] = 50.0,
                ["tertiary"] = 40.0,
                ["motorway_link"] = 40.0,
                ["trunk_link"] = 40.0,
                ["primary_link"] = 40.0,
                ["secondary_link"] = 40.0,
                ["tertiary_link"] = 40.0,
                ["residential"] = 30.0,
                ["unclassified"] = 30.0,
                ["living_street"] = 20.0,
                ["service"] = 20.0
            };
        }

        /// <summary>
        /// Verifica se as propriedades da feature correspondem a uma via trafegável por veículos.
        /// </summary>
        public bool ViaTrafegavel(IDictionary<string, object?>? properties)
        {
            string? tipoVia = ExtrairTagTexto(properties, "highway");
            return !string.IsNullOrWhiteSpace(tipoVia) && _viasPermitidas.Contains(tipoVia.Trim());
        }

        /// <summary>
        /// Converte o dicionário de tags OSM em um objeto <see cref="AtributosVia"/> normalizado.
        /// </summary>
        /// <param name="properties">Dicionário de propriedades da feature.</param>
        /// <param name="featureId">Identificador opcional da feature para diagnóstico de exceções.</param>
        /// <param name="modoEstrito">
        /// Quando <c>true</c>, lança <see cref="AtributoViarioInvalidoException"/> caso tags presentes
        /// (<c>oneway</c>, <c>maxspeed</c> ou <c>lanes</c>) tenham formato inválido.
        /// </param>
        public AtributosVia Converter(
            IDictionary<string, object?>? properties,
            string? featureId = null,
            bool modoEstrito = false)
        {
            string? tipoViaBruto = ExtrairTagTexto(properties, "highway");
            if (string.IsNullOrWhiteSpace(tipoViaBruto))
            {
                throw new AtributoViarioInvalidoException(
                    "highway",
                    "A tag obrigatória 'highway' está ausente ou vazia.",
                    featureId);
            }

            string tipoVia = tipoViaBruto.Trim().ToLowerInvariant();
            if (!_viasPermitidas.Contains(tipoVia))
            {
                throw new AtributoViarioInvalidoException(
                    "highway",
                    $"O tipo de via '{tipoVia}' não pertence à malha veicular trafegável.",
                    featureId);
            }

            SentidoVia sentido = ResolverSentido(properties, tipoVia, featureId, modoEstrito);
            double velocidadeMaxima = ResolverVelocidadeMaxima(properties, tipoVia, featureId, modoEstrito);
            int? quantidadeFaixas = ResolverQuantidadeFaixas(properties, featureId, modoEstrito);

            return new AtributosVia(tipoVia, sentido, velocidadeMaxima, quantidadeFaixas);
        }

        /// <summary>
        /// Resolve o sentido de circulação da via a partir de <c>oneway</c> e das regras implícitas do OSM.
        /// </summary>
        public SentidoVia ResolverSentido(
            IDictionary<string, object?>? properties,
            string tipoVia,
            string? featureId = null,
            bool modoEstrito = false)
        {
            string? oneway = ExtrairTagTexto(properties, "oneway")?.Trim().ToLowerInvariant();

            if (!string.IsNullOrEmpty(oneway))
            {
                switch (oneway)
                {
                    case "yes":
                    case "1":
                    case "true":
                        return SentidoVia.MaoUnicaDireta;

                    case "-1":
                    case "reverse":
                        return SentidoVia.MaoUnicaReversa;

                    case "no":
                    case "0":
                    case "false":
                        return SentidoVia.MaoDupla;

                    default:
                        if (modoEstrito)
                        {
                            throw new AtributoViarioInvalidoException(
                                "oneway",
                                $"Valor inválido para a tag 'oneway': '{oneway}'.",
                                featureId);
                        }

                        break;
                }
            }

            // Regra implícita do OSM: autoestradas e rotatórias são mão única direta quando 'oneway' é omitido.
            string? junction = ExtrairTagTexto(properties, "junction")?.Trim();
            if (string.Equals(tipoVia, "motorway", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(tipoVia, "motorway_link", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(junction, "roundabout", StringComparison.OrdinalIgnoreCase))
            {
                return SentidoVia.MaoUnicaDireta;
            }

            return SentidoVia.MaoDupla;
        }

        /// <summary>
        /// Resolve a velocidade máxima da via em km/h a partir da tag <c>maxspeed</c>,
        /// aplicando o fallback da tabela de hierarquia de <c>highway</c> quando ausente ou inválida.
        /// </summary>
        public double ResolverVelocidadeMaxima(
            IDictionary<string, object?>? properties,
            string tipoVia,
            string? featureId = null,
            bool modoEstrito = false)
        {
            string? maxspeed = ExtrairTagTexto(properties, "maxspeed")?.Trim();

            if (!string.IsNullOrEmpty(maxspeed))
            {
                if (TentarInterpretarVelocidadeKmh(maxspeed, out double velocidadeKmh))
                {
                    return velocidadeKmh;
                }

                if (modoEstrito)
                {
                    throw new AtributoViarioInvalidoException(
                        "maxspeed",
                        $"Valor inválido para a tag 'maxspeed': '{maxspeed}'.",
                        featureId);
                }
            }

            return ObterVelocidadePadrao(tipoVia);
        }

        /// <summary>
        /// Resolve a quantidade de faixas a partir da tag <c>lanes</c>, retornando <c>null</c> quando ausente ou inválida.
        /// </summary>
        public int? ResolverQuantidadeFaixas(
            IDictionary<string, object?>? properties,
            string? featureId = null,
            bool modoEstrito = false)
        {
            string? lanes = ExtrairTagTexto(properties, "lanes")?.Trim();

            if (string.IsNullOrEmpty(lanes))
            {
                return null;
            }

            if (int.TryParse(lanes, NumberStyles.Integer, CultureInfo.InvariantCulture, out int quantidade) &&
                quantidade > 0)
            {
                return quantidade;
            }

            if (modoEstrito)
            {
                throw new AtributoViarioInvalidoException(
                    "lanes",
                    $"Valor inválido para a tag 'lanes': '{lanes}'. Esperado inteiro positivo.",
                    featureId);
            }

            return null;
        }

        /// <summary>
        /// Retorna a velocidade padrão (em km/h) associada à categoria da tag <c>highway</c>.
        /// </summary>
        public double ObterVelocidadePadrao(string? tipoVia)
        {
            if (!string.IsNullOrWhiteSpace(tipoVia) &&
                _velocidadesPadrao.TryGetValue(tipoVia.Trim(), out double velocidade))
            {
                return velocidade;
            }

            return VelocidadePadraoGenericaKmh;
        }

        private static bool TentarInterpretarVelocidadeKmh(string texto, out double velocidadeKmh)
        {
            velocidadeKmh = 0.0;

            Match match = PadraoVelocidade.Match(texto);
            if (!match.Success)
            {
                return false;
            }

            string valorNormalizado = match.Groups["valor"].Value.Replace(',', '.');
            if (!double.TryParse(
                    valorNormalizado,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double valorNumerico) ||
                double.IsNaN(valorNumerico) ||
                double.IsInfinity(valorNumerico) ||
                valorNumerico <= 0.0)
            {
                return false;
            }

            string unidade = match.Groups["unidade"].Value;
            velocidadeKmh = string.Equals(unidade, "mph", StringComparison.OrdinalIgnoreCase)
                ? valorNumerico * FatorMphParaKmh
                : valorNumerico;

            return velocidadeKmh > 0.0;
        }

        private static string? ExtrairTagTexto(IDictionary<string, object?>? properties, string chave)
        {
            if (properties is null || properties.Count == 0)
            {
                return null;
            }

            if (!properties.TryGetValue(chave, out object? valorBruto))
            {
                bool encontrou = false;
                foreach (KeyValuePair<string, object?> item in properties)
                {
                    if (string.Equals(item.Key, chave, StringComparison.OrdinalIgnoreCase))
                    {
                        valorBruto = item.Value;
                        encontrou = true;
                        break;
                    }
                }

                if (!encontrou)
                {
                    return null;
                }
            }

            return ConverterObjetoParaString(valorBruto);
        }

        private static string? ConverterObjetoParaString(object? valor)
        {
            return valor switch
            {
                null => null,
                string texto => texto,
                bool booleano => booleano ? "true" : "false",
                JsonElement elemento => elemento.ValueKind switch
                {
                    JsonValueKind.Null or JsonValueKind.Undefined => null,
                    JsonValueKind.String => elemento.GetString(),
                    JsonValueKind.Number => elemento.GetRawText(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    _ => elemento.GetRawText()
                },
                IFormattable formatavel => formatavel.ToString(null, CultureInfo.InvariantCulture),
                _ => valor.ToString()
            };
        }
    }
}

