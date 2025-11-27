using Microsoft.SemanticKernel.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.PageSegmenter;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;

namespace GraficaChat.Services.Ingestion;

public class PDFDirectorySource(string sourceDirectory) : IIngestionSource
{
    // Chiave documento = path relativa normalizzata (evita collisioni di nomi uguali in cartelle diverse)
    private static string MakeId(string fullPath, string root)
        => Path.GetRelativePath(root, fullPath).Replace('\\', '/');

    private static string MakeVersion(string path)
        => File.GetLastWriteTimeUtc(path).ToString("o");

    public string SourceId => $"{nameof(PDFDirectorySource)}:{sourceDirectory}";

    public Task<IEnumerable<IngestedDocument>> GetNewOrModifiedDocumentsAsync(IReadOnlyList<IngestedDocument> existingDocuments)
    {
        var results = new List<IngestedDocument>();

        // 1) Normalizza gli esistenti ed elimina duplicati (case-insensitive)
        var existingById = existingDocuments
            .GroupBy(d => d.DocumentId, StringComparer.OrdinalIgnoreCase)
            // Prendi la versione "più recente" tra i duplicati (oppure semplicemente First())
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(d => d.DocumentVersion, StringComparer.Ordinal).First(),
                StringComparer.OrdinalIgnoreCase
            );

        // 2) Scansiona i PDF (anche sottocartelle)
        var files = Directory.EnumerateFiles(sourceDirectory, "*.pdf", SearchOption.AllDirectories);

        foreach (var fullPath in files)
        {
            var id = MakeId(fullPath, sourceDirectory);
            var version = MakeVersion(fullPath);

            var exists = existingById.TryGetValue(id, out var existing);
            var existingVersion = exists ? existing?.DocumentVersion : null;

            // Se non c’è o la versione è cambiata → nuovo/aggiornato
            if (!string.Equals(existingVersion, version, StringComparison.Ordinal))
            {
                results.Add(new IngestedDocument
                {
                    Key = Guid.CreateVersion7().ToString(),
                    SourceId = SourceId,
                    DocumentId = id,              // path relativa
                    DocumentVersion = version
                });
            }
        }

        return Task.FromResult<IEnumerable<IngestedDocument>>(results);
    }

    public Task<IEnumerable<IngestedDocument>> GetDeletedDocumentsAsync(IReadOnlyList<IngestedDocument> existingDocuments)
    {
        // Costruisci set di ID correnti su disco (case-insensitive)
        var currentIds = new HashSet<string>(
            Directory.EnumerateFiles(sourceDirectory, "*.pdf", SearchOption.AllDirectories)
                     .Select(p => MakeId(p, sourceDirectory)),
            StringComparer.OrdinalIgnoreCase
        );

        // Qualsiasi doc esistente con ID non più presente su disco è "deleted"
        var deleted = existingDocuments
            .GroupBy(d => d.DocumentId, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .Where(d => !currentIds.Contains(d.DocumentId));

        return Task.FromResult<IEnumerable<IngestedDocument>>(deleted);
    }

    public Task<IEnumerable<IngestedChunk>> CreateChunksForDocumentAsync(IngestedDocument document)
    {
        // DocumentId è relativo → ricostruisci path assoluto
        var fullPath = Path.Combine(sourceDirectory, document.DocumentId.Replace('/', Path.DirectorySeparatorChar));

        using var pdf = PdfDocument.Open(fullPath);
        var paragraphs = pdf.GetPages().SelectMany(GetPageParagraphs).ToList();

        var chunks = paragraphs.Select(p => new IngestedChunk
        {
            Key = Guid.CreateVersion7().ToString(),
            DocumentId = document.DocumentId,
            PageNumber = p.PageNumber,
            Text = p.Text,
        });

        return Task.FromResult(chunks);
    }

    private static IEnumerable<(int PageNumber, int IndexOnPage, string Text)> GetPageParagraphs(Page pdfPage)
    {
        var letters = pdfPage.Letters;
        var words = NearestNeighbourWordExtractor.Instance.GetWords(letters);
        var textBlocks = DocstrumBoundingBoxes.Instance.GetBlocks(words);
        var pageText = string.Join(Environment.NewLine + Environment.NewLine,
            textBlocks.Select(t => t.Text.ReplaceLineEndings(" ")));

#pragma warning disable SKEXP0050 // Type is for evaluation purposes only
        return TextChunker.SplitPlainTextParagraphs([pageText], 200)
            .Select((text, index) => (pdfPage.Number, index, text));
#pragma warning restore SKEXP0050 // Type is for evaluation purposes only
    }
}
