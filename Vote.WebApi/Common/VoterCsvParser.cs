using System.Text;
using Microsoft.VisualBasic.FileIO;
using Vote.Application.UseCases.Voters.Common;

namespace Vote.WebApi.Common;

internal static class VoterCsvParser
{
    private static readonly string[] Header = ["identifier", "full_name", "group_label", "password"];

    public static IReadOnlyCollection<VoterImportRow> Parse(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            throw new ArgumentException("A non-empty CSV file is required.");

        using var stream = file.OpenReadStream();
        using var parser = new TextFieldParser(stream, Encoding.UTF8, true)
        {
            HasFieldsEnclosedInQuotes = true,
            TextFieldType = FieldType.Delimited
        };
        parser.SetDelimiters(",");

        string[]? header;
        try
        {
            header = parser.ReadFields();
        }
        catch (MalformedLineException)
        {
            throw new ArgumentException("CSV header is malformed.");
        }

        if (header is null || !header.Select(value => value.Trim()).SequenceEqual(Header, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("CSV header must be identifier,full_name,group_label,password.");

        var rows = new List<VoterImportRow>();
        while (!parser.EndOfData)
        {
            var rowNumber = checked((int)parser.LineNumber);
            string[]? fields;
            try
            {
                fields = parser.ReadFields();
            }
            catch (MalformedLineException)
            {
                rows.Add(new VoterImportRow(rowNumber, string.Empty, null, null, null, "Malformed CSV row."));
                continue;
            }

            if (fields is null)
                continue;

            var identifier = fields.Length > 0 ? fields[0] : string.Empty;
            if (fields.Length != Header.Length)
            {
                rows.Add(new VoterImportRow(rowNumber, identifier, null, null, null, "CSV row must contain exactly four columns."));
                continue;
            }

            rows.Add(new VoterImportRow(rowNumber, fields[0], fields[1], fields[2], fields[3]));
        }

        return rows;
    }
}
