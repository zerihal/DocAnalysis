using System.Text.RegularExpressions;

namespace DocParser.Parsers
{
    /// <summary>
    /// Helper methods for document parsing.
    /// </summary>
    public static class DocParserHelper
    {
        // Matches http, https, and www. links
        private const string UrlPattern = @"(https?:\/\/[^\s]+|www\.[^\s]+)";
        private const string PdfLinkMetadataPrimaryId = @"URI/Type/Action/URI";
        private const string PdfLinkMetadataSecondaryId = @"Subtype/Link";
        private const string PdfLinkMetadataEndLink = @")>>/BS<</W";

        /// <summary>
        /// Extracts all plaintext URLs (including those without http:) from file text.
        /// </summary>
        /// <param name="text">File text.</param>
        /// <param name="isPdfMetadata">Indicates if the text is from PDF metadata.</param>
        /// <returns>List of URLs found.</returns>
        public static List<string> ExtractUrlsFromText(string text, bool isPdfMetadata = false)
        {
            List<string> urls = new List<string>();

            if (isPdfMetadata && !(text.Contains(PdfLinkMetadataPrimaryId) || 
                text.Contains(PdfLinkMetadataSecondaryId)))
            {
                return urls; // Internal metadata link - ignore and return.
            }

            MatchCollection matches = Regex.Matches(text, UrlPattern, RegexOptions.IgnoreCase);

            foreach (Match match in matches)
            {
                // As we are extracting from plaintext, we may have some trailing punctuation that
                // is not actually part of the URL, so trim common trailing punctuation characters
                var url = match.Value.TrimEnd([',', '.', ')', ']', ':']);

                if (isPdfMetadata)
                {
                    // Trim link end metadata from PDF metadata links, as this is not part of the
                    // actual URL
                    url = url.TrimEnd(PdfLinkMetadataEndLink.ToCharArray());
                }

                urls.Add(url);
            }

            return urls;
        }

        /// <summary>
        /// Tries to obtain document text from a file stream, outputting error message if unobtainable.
        /// </summary>
        /// <param name="fileStream">Filestream to try and obtain file text from.</param>
        /// <param name="error">Error message (or null if no error).</param>
        /// <returns>File text if obtainable, or null if not.</returns>
        public static string TryGetDocText(Stream fileStream, out string? error)
        {
            error = null;

            try
            {
                using (StreamReader sr = new StreamReader(fileStream))
                {
                    return sr.ReadToEnd();
                }
            }
            catch (Exception e)
            {
                error = $"Document unsupported or read error ({e.Message})";
            }

            return string.Empty;
        }

        /// <summary>
        /// Tries to obtain document text from a file, outputting error message if unobtainable.
        /// </summary>
        /// <param name="filePath">File path.</param>
        /// <param name="error">Error message (or null if no error).</param>
        /// <returns>File text if obtainable, or null if not.</returns>
        public static string TryGetDocText(string filePath, out string? error)
        {
            var docText = string.Empty;
            error = null;
            FileStream? fileStream = null;

            if (File.Exists(filePath))
            {
                try
                {
                    fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                    docText = TryGetDocText(fileStream, out error);
                }
                catch (Exception e)
                {
                    error = $"Document read error ({e.Message})";
                }
                finally
                {
                    fileStream?.Close();
                }
            }
            else
            {
                error = "File does not exist";
            }

            return docText;
        }
    }
}
