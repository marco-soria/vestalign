using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace VestAlign.Tests.Shared;

/// <summary>
/// Synthetic summary prospectuses built with PdfPig's document builder. Invented text only: no Vanguard prospectus text
/// is ever committed (ADR-0007). Linked into the test projects that need a real PDF.
/// </summary>
internal static class SyntheticProspectusPdf
{
    /// <summary>ETF-style: one heading per line, the singular "Portfolio Manager", "Annual Total Returns" for performance.</summary>
    public static readonly string[] EtfLines =
    [
        "Example Total Market ETF", "Summary Prospectus", "Cover text before the first heading.",
        "Investment Objective", "The Fund seeks to track the performance of a broad index.",
        "Fees and Expenses", "This table describes the fees you may pay.",
        "Portfolio Turnover", "The Fund pays transaction costs when it buys and sells.",
        "Principal Investment Strategies", "The Fund employs an indexing approach.",
        "Principal Risks", "An investment in the Fund could lose money.", "Stock market risk is the main risk.",
        "Annual Total Returns", "The bar chart shows how returns have varied.",
        "Investment Advisor", "An example advisor manages the Fund.",
        "Portfolio Manager", "A manager has managed the Fund since 2020.",
        "Purchase and Sale of Fund Shares", "You can buy and sell shares through a broker.",
        "Tax Information", "Distributions may be taxable.",
        "Payments to Financial Intermediaries", "The Fund does not pay intermediaries.",
    ];

    /// <summary>Mutual-fund-style: plural and long variants, a heading in capitals, the same section spread over pages.</summary>
    public static readonly string[] MutualFundLines =
    [
        "Example Balanced Index Fund", "Admiral Shares",
        "INVESTMENT OBJECTIVE", "The Fund seeks a balance of growth and income.",
        "Fees and Expenses", "Shareholder fees are paid directly from your investment.",
        "Portfolio Turnover", "The turnover rate was low.",
        "Principal Investment Strategies", "The Fund invests in stocks and bonds.",
        "Principal Risks", "The Fund is subject to stock market risk.", "The Fund is subject to interest rate risk.",
        "Performance", "The table shows average annual total returns.", "Annual Total Returns", "Best quarter and worst quarter.",
        "Investment Adviser", "An example adviser manages the Fund.",
        "Portfolio Managers", "Two managers co-manage the Fund.",
        "Purchase and Sale of Fund Shares", "You may purchase or redeem shares online.",
        "Tax Information", "Distributions may be taxable.",
        "Payments to Financial Intermediaries", "Intermediaries may be paid for sales.",
    ];

    /// <summary>The ETF layout without its "Principal Risks" heading and text.</summary>
    public static string[] WithoutPrincipalRisks(string[] lines) =>
        [.. lines.Where(l => l is not ("Principal Risks" or "An investment in the Fund could lose money." or "Stock market risk is the main risk."))];

    /// <summary>A PDF with one line of text per entry, <paramref name="linesPerPage"/> lines on each page.</summary>
    public static byte[] Build(IReadOnlyList<string> lines, int linesPerPage = 12)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var chunk in lines.Chunk(linesPerPage))
        {
            var page = builder.AddPage(PageSize.Letter);
            var y = 720d;
            foreach (var line in chunk)
            {
                page.AddText(line, 11, new PdfPoint(72, y), font);
                y -= 18;
            }
        }

        return builder.Build();
    }
}
