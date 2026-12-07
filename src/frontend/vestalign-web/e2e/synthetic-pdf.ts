/**
 * A synthetic summary prospectus as PDF bytes, written by hand (no dependency): Helvetica, one text line per entry,
 * 12 lines per page, uncompressed content streams that PdfPig extracts line by line. Invented text only, no Vanguard
 * text (ADR-0007); the headings match the section splitter like the backend's `SyntheticProspectusPdf`.
 */
export const SYNTHETIC_LINES: readonly string[] = [
  'Example Health Care ETF',
  'Summary Prospectus',
  'Investment Objective',
  'The Fund seeks to track the performance of an example index.',
  'Fees and Expenses',
  'This table describes the fees you may pay.',
  'Portfolio Turnover',
  'The Fund pays transaction costs when it buys and sells.',
  'Principal Investment Strategies',
  'The Fund employs an indexing approach.',
  'Principal Risks',
  'An investment in the Fund could lose money.',
  'Annual Total Returns',
  'The bar chart shows how returns have varied.',
  'Investment Advisor',
  'An example advisor manages the Fund.',
  'Portfolio Manager',
  'A manager has managed the Fund since 2020.',
  'Purchase and Sale of Fund Shares',
  'You can buy and sell shares through a broker.',
  'Tax Information',
  'Distributions may be taxable.',
  'Payments to Financial Intermediaries',
  'The Fund does not pay intermediaries.',
];

/** `nonce` adds a last line, so each test run uploads a file the server has not seen (Created, then Unchanged). */
export function syntheticProspectusPdf(nonce: string, lines = SYNTHETIC_LINES): Buffer {
  const all = [...lines, `Edition ${nonce}`];
  const pages: string[][] = [];
  for (let i = 0; i < all.length; i += 12) {
    pages.push(all.slice(i, i + 12));
  }

  // Objects: 1 catalog, 2 pages, 3 font, then a page and its content stream per page.
  const objects: string[] = [];
  const pageIds = pages.map((_, i) => 4 + i * 2);
  objects[1] = '<< /Type /Catalog /Pages 2 0 R >>';
  objects[2] = `<< /Type /Pages /Kids [${pageIds.map((id) => `${id} 0 R`).join(' ')}] /Count ${pages.length} >>`;
  objects[3] = '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>';
  pages.forEach((pageLines, i) => {
    const text = pageLines.map((line) => `(${escape(line)}) Tj 0 -18 Td`).join('\n');
    const stream = `BT\n/F1 11 Tf\n72 720 Td\n${text}\nET`;
    objects[pageIds[i]] =
      '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] ' +
      `/Resources << /Font << /F1 3 0 R >> >> /Contents ${pageIds[i] + 1} 0 R >>`;
    objects[pageIds[i] + 1] = `<< /Length ${stream.length} >>\nstream\n${stream}\nendstream`;
  });

  let pdf = '%PDF-1.7\n';
  const offsets: number[] = [];
  for (let id = 1; id < objects.length; id++) {
    offsets[id] = pdf.length;
    pdf += `${id} 0 obj\n${objects[id]}\nendobj\n`;
  }
  const xref = pdf.length;
  pdf += `xref\n0 ${objects.length}\n0000000000 65535 f \n`;
  for (let id = 1; id < objects.length; id++) {
    pdf += `${String(offsets[id]).padStart(10, '0')} 00000 n \n`;
  }
  pdf += `trailer\n<< /Size ${objects.length} /Root 1 0 R >>\nstartxref\n${xref}\n%%EOF\n`;
  // ASCII only, so string length equals byte length for the offsets above.
  return Buffer.from(pdf, 'latin1');
}

const escape = (line: string) => line.replace(/[\\()]/g, (c) => `\\${c}`);
