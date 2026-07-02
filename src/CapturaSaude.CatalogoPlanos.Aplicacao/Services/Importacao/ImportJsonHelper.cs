using CapturaSaude.CatalogoPlanos.Dominio;
using System.Globalization;
using System.Text.Json;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Importacao
{
    internal static class ImportJsonHelper
    {
        public static void FindObjects(JsonElement element, string propertyName, List<JsonElement> results)
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in element.EnumerateObject())
                {
                    if (string.Equals(prop.Name, propertyName, StringComparison.OrdinalIgnoreCase) &&
                        prop.Value.ValueKind == JsonValueKind.Object)
                    {
                        results.Add(prop.Value);
                    }

                    FindObjects(prop.Value, propertyName, results);
                }
            }
            else if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                    FindObjects(item, propertyName, results);
            }
        }

        public static bool TryGetObject(JsonElement el, string propertyName, out JsonElement value)
        {
            value = default;

            return el.ValueKind == JsonValueKind.Object &&
                   el.TryGetProperty(propertyName, out value) &&
                   value.ValueKind == JsonValueKind.Object;
        }

        public static bool TryGetArray(JsonElement el, string propertyName, out JsonElement value)
        {
            value = default;

            return el.ValueKind == JsonValueKind.Object &&
                   el.TryGetProperty(propertyName, out value) &&
                   value.ValueKind == JsonValueKind.Array;
        }

        public static string? TryGetString(JsonElement el, params string[] path)
        {
            var current = el;

            foreach (var item in path)
            {
                if (current.ValueKind != JsonValueKind.Object)
                    return null;

                if (!current.TryGetProperty(item, out current))
                    return null;
            }

            return current.ValueKind switch
            {
                JsonValueKind.String => current.GetString(),
                JsonValueKind.Number => current.ToString(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => null
            };
        }

        public static int? TryGetInt(JsonElement el, string name)
        {
            if (el.ValueKind != JsonValueKind.Object) return null;
            if (!el.TryGetProperty(name, out var v)) return null;

            if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var number)) return number;
            if (v.ValueKind == JsonValueKind.String &&
                int.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var textNumber))
            {
                return textNumber;
            }

            return null;
        }

        public static bool? TryGetBool(JsonElement el, string name)
        {
            if (el.ValueKind != JsonValueKind.Object) return null;
            if (!el.TryGetProperty(name, out var v)) return null;

            if (v.ValueKind == JsonValueKind.True) return true;
            if (v.ValueKind == JsonValueKind.False) return false;
            if (v.ValueKind == JsonValueKind.String && bool.TryParse(v.GetString(), out var parsed)) return parsed;

            return null;
        }

        public static DateTime? TryGetDateTime(JsonElement el, string name)
        {
            if (el.ValueKind != JsonValueKind.Object) return null;
            if (!el.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.String) return null;

            return DateTime.TryParse(v.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
                ? date
                : null;
        }

        public static decimal? TryGetDecimal(JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out var number)) return number;

            if (el.ValueKind == JsonValueKind.String)
            {
                var value = el.GetString();
                if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var invariant)) return invariant;
                if (decimal.TryParse(value, NumberStyles.Number, new CultureInfo("pt-BR"), out var ptBr)) return ptBr;
            }

            return null;
        }

        public static string NormalizeKey(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Trim().ToLowerInvariant();
        }

        public static string NormalizeCategoria(string categoria)
        {
            var value = categoria.Replace("_", " ").Trim();

            return value.ToLowerInvariant() switch
            {
                "carencia" => "Carencia",
                "reembolso" => "Reembolso",
                "elegibilidade" => "Elegibilidade",
                "vencimentos" => "Vencimentos",
                "opcionais" => "Opcionais",
                "area de abrangencia" => "Area de Abrangencia",
                "area de comercializacao" => "Area de Comercializacao",
                _ => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.ToLowerInvariant())
            };
        }

        public static string? ExtractConteudoInformacao(JsonElement value)
        {
            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.ToString(),
                JsonValueKind.Object => TryGetString(value, "conteudo") ??
                                        TryGetString(value, "descricao") ??
                                        TryGetString(value, "texto") ??
                                        value.GetRawText(),
                _ => value.GetRawText()
            };
        }

        public static TipoRede MapTipoRede(string tipo)
        {
            var ts = (tipo ?? string.Empty).ToLowerInvariant();
            if (ts.Contains("hospit")) return TipoRede.Hospital;
            if (ts.Contains("clin")) return TipoRede.Clinica;
            if (ts.Contains("lab")) return TipoRede.Laboratorio;
            return TipoRede.Outros;
        }

        public static TipoPlano MapTipoPlano(string? modalidade, bool? adesao)
        {
            if (adesao == true) return TipoPlano.Adesao;

            var value = (modalidade ?? string.Empty).ToLowerInvariant();
            if (value.Contains("individual")) return TipoPlano.Individual;
            if (value.Contains("familiar")) return TipoPlano.Familiar;
            if (value.Contains("empresa") || value.Contains("pj")) return TipoPlano.Empresarial;
            if (value.Contains("ades")) return TipoPlano.Adesao;
            if (value.Contains("pne")) return TipoPlano.Pne;

            return TipoPlano.NaoIdentificado;
        }

        public static string ExtractToken(string url)
        {
            try
            {
                var u = new Uri(url);
                var parts = u.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                var viewIndex = Array.FindIndex(parts, p => string.Equals(p, "view", StringComparison.OrdinalIgnoreCase));

                if (viewIndex >= 0 && viewIndex + 1 < parts.Length)
                    return parts[viewIndex + 1];

                return parts.LastOrDefault() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
