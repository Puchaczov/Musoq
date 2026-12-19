param(folder: string = 'docs/examples/experiments/pdf/inputs')

-- Each table cell is drawn with a position (X, Y) and a text value.
text PdfCell {
    _: literal 'BT 1 0 0 1 ',
    PosX: until ' ',
    PosY: until ' ',
    _: literal 'Tm ',
    CellText: between '(' ')' nested,
    _: literal ' Tj T* ET'
}

-- Each sample page has one compressed stream. Latin-1 maps one byte to one character.
WITH Documents AS (
    SELECT f.FileName AS Invoice, f.ToText(f.GetFileBytes(), 'latin1') AS Pdf
    FROM os.files($folder, false) f
    WHERE f.Extension = '.pdf'
),
-- Find the first byte after the stream header and read the length from the header.
PageRanges AS (
    SELECT d.Invoice,
           d.IndexOf(d.Pdf, h.Value) + d.Length(h.Value) AS StartByte,
           d.ToInt32(d.ExtractBetween(h.Value, '/Length ', ' /Filter')) AS ByteCount
    FROM Documents d
    CROSS APPLY d.RegexMatches(r'(?m)^\d+ 0 obj\n<< /Length \d+ /Filter /FlateDecode >>\nstream\n', d.Pdf) h
),
Pages AS (
    SELECT p.Invoice, RowNumber() OVER (PARTITION BY p.Invoice ORDER BY p.StartByte) AS PageNo,
           f.DecompressZLib(f.GetFileBytes(p.ByteCount ?? 0, p.StartByte ?? 0), 'latin1') AS Instructions
    FROM PageRanges p
    INNER JOIN os.files($folder, false) f ON f.FileName = p.Invoice
),
Cells AS (
    SELECT p.Invoice, p.PageNo, c.PosX, p.ToInt32(c.PosY) AS PosY, c.CellText
    FROM Pages p
    CROSS APPLY p.SplitByNewLines(p.Instructions) line
    CROSS APPLY TryParse<PdfCell>(line.Value) c
),
-- A value belongs to the heading directly above it on the same page.
LabelledCells AS (
    SELECT v.Invoice, v.PageNo, v.PosY, h.CellText AS Heading, v.CellText
    FROM Cells v
    INNER JOIN Cells h ON v.Invoice = h.Invoice AND v.PageNo = h.PageNo AND v.PosX = h.PosX
    WHERE v.PosY < h.PosY AND h.CellText IN ('ITEM', 'QTY', 'UNIT / PLN', 'TOTAL / PLN')
),
-- Values at the same height form one invoice line.
Items AS (
    SELECT Invoice, PageNo, PosY,
           Max(CellText) FILTER (WHERE Heading = 'ITEM') AS Product,
           Max(ToInt32(CellText)) FILTER (WHERE Heading = 'QTY') AS Qty,
           Max(ToDecimal(CellText, 'en-US')) FILTER (WHERE Heading = 'UNIT / PLN') AS UnitPrice,
           Max(ToDecimal(CellText, 'en-US')) FILTER (WHERE Heading = 'TOTAL / PLN') AS LineTotal
    FROM LabelledCells
    GROUP BY Invoice, PageNo, PosY
)
SELECT Invoice, Count(*) AS Lines,
       Sum(Qty * UnitPrice) AS Calculated, Sum(LineTotal) AS LineSum,
       Sum(LineTotal - Qty * UnitPrice) AS Difference,
       AggregateValues(Product, ', ') FILTER (WHERE LineTotal <> Qty * UnitPrice) AS IncorrectItems
FROM Items
GROUP BY Invoice
ORDER BY Invoice
