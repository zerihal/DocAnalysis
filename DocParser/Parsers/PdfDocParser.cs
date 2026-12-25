using DocParser.Interfaces;
using DocParser.Logging;
using DocParser.Strings;

namespace DocParser.Parsers
{
    /// <summary>
    /// Parser for PDF documents.
    /// </summary>
    public class PdfDocParser : DocParserBase, IPdfDocParser
    {
        /// <inheritdoc/>
        public override string[] ApplicableFileTypes => ["*.pdf"];

        /// <inheritdoc/>
        public override IEnumerable<string> GetDocLinks()
        {
            var docLinks = new List<string>();

            if (RawFile?.Length > 0)
            {
                using (var streamReader = new StreamReader(new MemoryStream(RawFile)))
                {
                    try
                    {
                        while (streamReader.ReadLine() is string line)
                        {
                            // Ignore empty lines
                            if (line.Length > 0)
                            {
                                // Each line in raw file is effectively a paragraph, so may contain multiple links
                                var paragraphLinks = DocParserHelper.ExtractUrlsFromText(line, true).Distinct().ToList();

                                if (paragraphLinks.Any())
                                    docLinks.AddRange(paragraphLinks);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError(string.Format(SR.DocParsingError, "pdf"), ex);
                    }
                }
            }

            return docLinks;
        }
    }
}
