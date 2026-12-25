using DocParser.Logging;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;

namespace DocParser.Utilities
{
    /// <summary>
    /// Provides methods for extracting text, paragraphs, and annotations from PDF streams.
    /// </summary>
    public static class PDFUtils
    {
        /// <summary>
        /// Extracts logical paragraphs from a PDF stream.
        /// </summary>
        /// <param name="stream">The PDF stream to analyze.</param>
        /// <returns>A collection of PDF blocks containing the extracted paragraphs.</returns>
        public static IEnumerable<PdfBlock> GetParagraphs(Stream stream)
        {
            var paragraphs = new List<PdfBlock>();

            try
            {
                using var document = PdfDocument.Open(stream);
                var paragraphNo = 0;

                foreach (var page in document.GetPages())
                {
                    var pageParagraphs = new List<string>();

                    // Group words into logical paragraphs automatically
                    var words = NearestNeighbourWordExtractor.Instance.GetWords(page.Letters);

                    if (words.Any())
                    {
                        pageParagraphs = GetParagraphTexts(words);
                    }
                    else if (page.Text?.Length > 0)
                    {
                        pageParagraphs = page.Text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries).ToList();
                    }

                    if (pageParagraphs.Any())
                    {
                        foreach (var paragraph in pageParagraphs)
                        {
                            paragraphs.Add(new PdfBlock(page.Number, paragraph, paragraphNo++));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("Error extracting paragraphs from PDF", ex);
            }

            return paragraphs;
        }

        /// <summary>
        /// Extracts text from all pages of a PDF document.
        /// </summary>
        /// <param name="stream">The stream containing the PDF document.</param>
        /// <returns>
        /// The extracted page text joined by newline characters, or an empty string if 
        /// extraction fails.
        /// </returns>
        public static string GetText(Stream stream)
        {
            try
            {
                using var document = PdfDocument.Open(stream);
                return string.Join("\n", document.GetPages().Select(p => p.Text));
            }
            catch (Exception ex)
            {
                Logger.LogError("Error extracting text from PDF", ex);
                return string.Empty;
            }
        }

        /// <summary>
        /// Extracts annotation text from a PDF stream.
        /// </summary>
        /// <param name="stream">The stream containing the PDF document.</param>
        /// <returns>The extracted annotation text, associated with its page number.</returns>
        public static IEnumerable<PdfBlock> GetAnnotations(Stream stream)
        {
            var annotations = new List<PdfBlock>();

            try
            {
                using var document = PdfDocument.Open(stream);

                foreach (var page in document.GetPages())
                {
                    var pageAnnotations = page.GetAnnotations();
                    foreach (var annot in pageAnnotations)
                    {
                        // Extracts text from FreeText comments, Sticky Notes, and Form Widgets
                        if (annot.Content is string content)
                            annotations.Add(new PdfBlock(page.Number, content));
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("Error extracting annotations from PDF", ex);
            }

            return annotations;
        }

        /// <summary>
        /// Groups words into paragraph text using their visual positions and font sizes.
        /// </summary>
        /// <param name="words">The words to group into paragraphs.</param>
        /// <returns>A list of paragraph texts, with words and lines separated by spaces.</returns>
        private static List<string> GetParagraphTexts(IEnumerable<Word> words)
        {
            var lines = new List<List<Word>>();

            // Words on the same visual line can have slightly different baseline positions.
            foreach (var word in words.Where(word => !string.IsNullOrWhiteSpace(word.Text))
                .OrderByDescending(word => word.BoundingBox.Bottom).ThenBy(word => word.BoundingBox.Left))
            {
                if (lines.Count == 0 || lines[lines.Count - 1][0].BoundingBox.Bottom - word.BoundingBox.Bottom > 2)
                {
                    lines.Add(new List<Word>());
                }

                lines[lines.Count - 1].Add(word);
            }

            var paragraphs = new List<string>();
            var paragraphLines = new List<string>();

            for (var i = 0; i < lines.Count; i++)
            {
                if (i > 0)
                {
                    var previous = lines[i - 1];
                    var current = lines[i];
                    var gap = previous.Average(word => word.BoundingBox.Bottom)
                        - current.Average(word => word.BoundingBox.Bottom);
                    var fontSize = previous.Concat(current)
                        .SelectMany(word => word.Letters)
                        .Select(letter => letter.FontSize)
                        .Where(size => size > 0)
                        .DefaultIfEmpty(10)
                        .Average();

                    // A font-relative gap separates paragraphs without splitting normally wrapped lines.
                    if (gap > fontSize * 1.7)
                    {
                        paragraphs.Add(string.Join(" ", paragraphLines));
                        paragraphLines.Clear();
                    }
                }

                paragraphLines.Add(string.Join(" ", lines[i].Select(word => word.Text)));
            }

            if (paragraphLines.Count > 0)
            {
                paragraphs.Add(string.Join(" ", paragraphLines));
            }

            return paragraphs;
        }
    }

    /// <summary>
    /// Represents a block of text extracted from a PDF page.
    /// </summary>
    /// <param name="PageNumber">The page number containing the text block.</param>
    /// <param name="Text">The text extracted from the PDF page.</param>
    /// <param name="ParagraphNo">The paragraph number within the document.</param>
    public record PdfBlock(int PageNumber, string Text, int? ParagraphNo = null);
}
