# Musoq

## Liberate SQL from database

SQL is too useful to be tied to any database.

**Musoq is a SQL query engine for files, logs, Git repositories, APIs, and operating-system resources.** I use it when I have a question about data and don't want to write a script just to answer it. Providers expose that data as typed rows and columns, so there is no need to import it into a database first.

Musoq extends SQL with declarative text and binary layouts, generating parsers as part of query compilation so you can describe a format and query its contents in the same script.

I increasingly use the engine through coding agents. I ask a question, the agent writes a query, I can read it, validate, and reuse. I am shaping Musoq around that way of working.

[Try Musoq](#try-musoq) · [Everyday queries](#everyday-questions-i-answer-with-musoq) · [Format discovery](#discover-a-format-then-query-the-files) · [Experiments](#experiments-with-musoq) · [SQL features](#sql-features-at-a-glance) · [Reusable queries](#from-a-question-to-a-reusable-query) · [How it works](#how-a-query-runs) · [Feedback](#feedback)

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![NuGet](https://img.shields.io/badge/NuGet-packages-blue.svg)](https://www.nuget.org/packages?q=musoq)
![Tests](https://raw.githubusercontent.com/puchaczov/musoq/badges/assets/tests-badge.svg)

With Musoq, you can:

- **Query data where it lives.** Read files, logs, repositories, APIs, and system resources as rows and columns.
- **Search and investigate.** Find patterns, extract fields, and retain source paths and line numbers alongside your findings.
- **Describe unfamiliar formats.** Declare a text or binary layout, let Musoq generate the parser, and query the decoded fields.
- **Connect different sources.** Join parsed logs to deployment records, compare inventories, or find records missing from another dataset.
- **Ask more involved questions.** Calculate running totals, correlate events over time, rank results, and traverse hierarchical relationships using SQL.
- **Keep the investigation reusable.** Saved parameterized SQL that agent can inspect, refine, and run against new inputs.

## Try Musoq

[![npm](https://img.shields.io/badge/npm-install-CB3837?logo=npm&logoColor=white)](https://github.com/Puchaczov/Musoq.CLI/blob/main/scripts/npm/README.md) Windows and Linux with Node.js 22.14+ and npm 11+.

```sh
npm install -g @musoq/cli
```

[![Windows PowerShell](https://img.shields.io/badge/Windows-PowerShell-5391FE)](https://github.com/Puchaczov/Musoq.CLI#install-on-windows) Run as Administrator on Windows x64.

```powershell
$installer = irm https://raw.githubusercontent.com/Puchaczov/Musoq.CLI/refs/heads/main/scripts/powershell/install.ps1
& ([scriptblock]::Create($installer))
```

[![Linux Bash](https://img.shields.io/badge/Linux-Bash-4EAA25?logo=gnubash&logoColor=white)](https://github.com/Puchaczov/Musoq.CLI#install-on-linux) For Linux and WSL, install the prerequisites in the linked guide first.

```bash
curl -fsSLo musoq-install.sh https://raw.githubusercontent.com/Puchaczov/Musoq.CLI/refs/heads/main/scripts/bash/install.sh && sudo bash musoq-install.sh
```

On a fresh Linux account, run `mkdir -p "${XDG_DATA_HOME:-$HOME/.local/share}"`. On Alpine, install `icu-libs` as well.

Open a new terminal and check that Musoq can run a query.

```sh
musoq run "select 1 as Value from system.dual()" --format json
```

The query returns `[{"Value":1}]`.

## Everyday questions I answer with Musoq

Run each query separately with `musoq run`. Adjust the paths to match your files.

### How many units of each product should I reorder?

From the repository root, join [stock counts](docs/examples/readme/fixtures/stock.csv) with the [product catalog](docs/examples/readme/fixtures/products.json) by SKU.

```sql
select p.Name, s.OnHand, p.TargetStock - s.OnHand as UnitsToOrder
from separatedvalues.comma('./docs/examples/readme/fixtures/stock.csv', true, 0) s
inner join json.file('./docs/examples/readme/fixtures/products.json') p on s.Sku = p.Sku
where s.OnHand < p.ReorderAt
order by s.OnHand
```

| Name | OnHand | UnitsToOrder |
|---|---:|---:|
| Pencils | 0 | 50 |
| Notebooks | 3 | 17 |

### Which local Docker images are the largest?

```sql
select Coalesce(RepoTags[0], ID) as Image, Size / 1048576 as MiB
from docker.images()
order by Size desc take 10
```

### Which daily reports are missing from the ZIP file?

Look for `2026-01-01.csv` through `2026-01-07.csv` at the root of `reports.zip`.

```sql
select d.ToString(d.DateTime, 'yyyy-MM-dd') as MissingDay
from time.interval('2026-01-01', '2026-01-07', 'days') d
left outer join archives.file('./reports.zip') f
    on f.Key = d.ToString(d.DateTime, 'yyyy-MM-dd') + '.csv'
where f.Key is null
order by MissingDay
```

### How many commits are in each local repository?

```sql
with Repos as (
    select d.Parent.FullName as RepoPath
    from os.directories('./projects', true) d
    where d.Name = '.git'
)
select r.RepoPath, Count(c.Sha) as Commits
from Repos r
outer apply git.commits(r.RepoPath) c
group by r.RepoPath
order by Commits desc
```

This counts commits reachable from `HEAD` in each repository with a `.git` directory. `outer apply` keeps empty repositories in the results with zero commits.

<details>
<summary>Check invoices, customer exports and mailing lists</summary>

**Which invoice numbers are missing from 1001 through 1010?**

```sql
select n.Value as MissingInvoice
from system.range(1001, 1011) n
left outer join separatedvalues.comma('./invoices.csv', true, 0) i on n.Value = i.InvoiceNo
where i.InvoiceNo is null
order by MissingInvoice
```

**Which customers disappeared between two CSV exports?**

```sql
select distinct a.CustomerId
from separatedvalues.comma('./customers-before.csv', true, 0) a
left outer join separatedvalues.comma('./customers-after.csv', true, 0) b
    on a.CustomerId = b.CustomerId
where a.CustomerId is not null and b.CustomerId is null
order by a.CustomerId
```

**Which addresses are still on the mailing list after unsubscribing?**

Put one address per line in `unsubscribed.txt`.

```sql
select distinct s.Email
from separatedvalues.comma('./subscribers.csv', true, 0) s
inner join flat.file('./unsubscribed.txt') u on s.Email = u.Line
order by s.Email
```

</details>

<details>
<summary>How many Jira issues are unassigned in each status?</summary>

Set `JIRA_URL`, `JIRA_USERNAME` and `JIRA_API_TOKEN`, then replace `SHOP` with your project key.

```sql
select Status, Count(*) as Unassigned
from jira.issues('SHOP')
where Assignee is null
group by Status
order by Unassigned desc
```

</details>

<a name="keep-the-investigation-in-sql"></a><a name="search-several-patterns-then-group-the-matches"></a>

<details>
<summary>Explore logs by severity and service</summary>

Run these queries from the repository root against the [sample logs](docs/examples/readme/fixtures/).

**How many errors and warnings are in the logs?**

```sql
param(root: string = './docs/examples/readme/fixtures')

select m.PatternId as Level, Count(*) as Occurrences
from search.many($root, patterns: array {
    (id: 'ERROR', pattern: 'ERROR'),
    (id: 'WARN', pattern: 'WARN')
}, options: (scope: (include: array { '*.log' }))) m
group by m.PatternId
order by Level
```

| Level | Occurrences |
|---|---:|
| ERROR | 3 |
| WARN | 1 |

**Which service logged the most errors?**

```sql
select c.Text as Service, Count(*) as Errors
from search.matches('./docs/examples/readme/fixtures', 'ERROR service=(?<service>[^ ]+)',
    options: (scope: (include: array { '*.log' }), text: (mode: 'regex'))) m
cross apply m.Captures c
where c.GroupName = 'service'
group by c.Text
order by Errors desc
```

| Service | Errors |
|---|---:|
| checkout | 2 |
| payments | 1 |

Check the totals by level with ripgrep and PowerShell.

```powershell
rg --no-config -o --no-filename -g '*.log' 'ERROR|WARN' ./docs/examples/readme/fixtures |
    Group-Object -NoElement |
    Sort-Object Name
```

</details>

<details>
<summary>Which C# class declarations have the most methods?</summary>

```sql
select p.Name as Project, d.Name as FileName, c.FullName, c.MethodsCount
from csharp.solution('./app/Example.sln') s
cross apply s.Projects p
cross apply p.Documents d
cross apply d.Classes c
order by c.MethodsCount desc take 10
```

</details>

<details>
<summary>Which CAN bus messages have “Temperature” in a signal name?</summary>

```sql
select m.Name as Message, s.Name as Signal, s.Unit
from can.messages('./vehicle.dbc') m
cross apply m.Signals s
where s.Name like '%Temperature%'
order by m.Name
```

</details>

<details>
<summary>Compare release folders and find duplicate files</summary>

**What changed between two release directories?**

```sql
select EnumName(State) as Change,
       Coalesce(DestinationFileRelative, SourceFileRelative) as FilePath
from os.dirscompare('./before', './after')
where State <> 'TheSame'
order by FilePath
```

**Which files have identical contents, even under different names?**

```sql
with Hashes as (
    select FullPath, Sha256File() as Digest
    from os.files('./downloads', true)
)
select Count(*) as Copies, AggregateValues(h.FullPath, ', ') as Paths
from Hashes h
where h.Digest is not null
group by h.Digest
having Count(*) > 1
order by Copies desc
```

</details>

<details>
<summary>Which Windows processes use the most paged memory?</summary>

```sql
select Id, ProcessName, PagedMemorySize64 as PagedBytes
from os.processes()
order by PagedBytes desc take 10
```

</details>

## Discover a format, then query the files

Like [Kaitai Struct](https://kaitai.io/), Musoq lets me describe a binary layout declaratively: fields, lengths, byte order, nested records, and conditional structures. The declaration lives alongside the SQL. Musoq generates and compiles the parser on the fly when it compiles the query, then exposes the decoded fields as columns.

An agent can start with the part of a format it understands, query sample files, inspect the results, and extend the declaration as it discovers more of the layout. The same declaration can then be applied to every file supplied by a provider, so one query can compare, filter, or aggregate decoded values across a whole collection of files.

The declaration also serves as executable documentation of the format. It records my understanding of the layout and tells Musoq how to read it. As that understanding improves, I can refine the declaration and immediately query the decoded fields across the file collection. The format description and the analysis stay together in the same SQL file.

The binary/text specification is still quite experimental. I added it for investigations where understanding the format and analyzing its contents happen together.

### Find oversized PNG images

Which image assets exceed 2,048 pixels in either dimension? Describe the PNG header, then query every PNG in a directory and its subdirectories.

```sql
param(root: string = './images')

binary PngHeader {
    SignatureStart: ushort be,
    SignatureEnd: ushort be,
    SignatureLow: uint be,
    HeaderLength: uint be,
    HeaderType: uint be,
    Width: uint be,
    Height: uint be
};

select f.FullPath as Path, p.Width as Width, p.Height as Height
from os.files($root, true) f
cross apply TryInterpret<PngHeader>(f.GetFileBytes(24, 0)) p
where ToLowerInvariant(f.Extension) = '.png'
  and p.SignatureStart = 0x8950 and p.SignatureEnd = 0x4E47 and p.SignatureLow = 0x0D0A1A0A
  and p.HeaderLength = 13 and p.HeaderType = 0x49484452
  and (p.Width > 2048 or p.Height > 2048)
order by Path
```

### Find x86 DLLs in an x64 release

Did a 32-bit native DLL slip into an x64 package? Read the DOS header's offset to the PE header, then filter DLLs by their machine type.

```sql
param(root: string = './release')

binary PeHeader {
    DosSignature: ushort le,
    PeOffset: uint le at 0x3C,
    Signature: uint le at PeOffset,
    Machine: ushort le
};

select f.FullPath as Path, 'x86' as Architecture
from os.files($root, true) f
cross apply TryInterpret<PeHeader>(f.GetFileBytes(f.Length, 0)) p
where ToLowerInvariant(f.Extension) = '.dll'
  and p.DosSignature = 0x5A4D and p.Signature = 0x00004550
  and p.Machine = 0x014C
order by Path
```

### Inspect a ZIP without extracting it

What is inside a release archive? Query the ZIP's file size and modification time alongside each file's full entry name, original and compressed sizes, and timestamp.

```sql
param(archive: string = './release.zip')

select
    f.FullPath as Archive,
    f.Length as ArchiveBytes,
    f.LastWriteTime as ArchiveModified,
    e.FullName as Entry,
    e.Length as Bytes,
    e.CompressedLength as CompressedBytes,
    e.LastWriteTime as EntryModified
from os.file($archive) f
cross join os.zip($archive) e
order by Entry
```

## Experiments with Musoq

One thing I enjoy about Musoq is how quickly I can try an idea. These experiments show what an agent can build with SQL and declarative format descriptions.

<details>
<summary>Query a SQLite table directly from its database file</summary>

I asked an agent to read SQLite rows straight from the file bytes. You give Musoq a database path, a table name, and the columns you want. The query follows the table's B-tree and returns those values as JSON, with the page number and cell offset of each record.

```sql
-- Read a SQLite main file using Musoq's filesystem source and binary interpretation.
-- SQLite file format: https://www.sqlite.org/fileformat2.html
-- Params example: {"filePath":"C:/path/to/Musoq/docs/examples/experiments/sqlite/inputs/telemetry.db","tableName":"events","columns":["device","state"]}
-- The output is one row per stored record, with a JSON object of requested columns.
PARAM(filePath: string, tableName: string, columns: string[], skipRows: int = 0, takeRows: int = 1000)

-- Split the DDL at top-level commas and reuse the same lexical rules to
-- inspect constraints. Quoted tokens are opaque and nested expressions
-- reduce to () so their contents cannot be mistaken for constraints.
LET quotedToken: string = r'"(?:[^"]|"")*"|''(?:[^'']|'''')*''|`(?:[^`]|``)*`|\[[^\]]*\]';
LET ddlComment: string = r'--[^\r\n]*|/\*[\s\S]*?\*/';
LET ddlAtom: string = $quotedToken + '|' + $ddlComment + r'|[^(),"''`\[/-]+|-(?!--)|/(?!\*)';
LET groupBody: string = '(?>' + $ddlAtom + r'|,|(?<depth>\()|(?<-depth>\)))*(?(depth)(?!))';
LET ddlParts: string = r'\G((?>' + $ddlAtom + r'|\(' + $groupBody + r'\))+)(?:,|$)';
LET ddlSurface: string = '(' + $quotedToken + ')|' + $ddlComment + r'|(\()' + $groupBody + r'(\))';
LET keySurface: string = '(' + $quotedToken + ')|' + $ddlComment + r'|[()]';
LET identifier: string = '(' + $quotedToken + r'|[\p{L}_][\p{L}\p{M}\p{N}_$]*)';
LET leadingTrivia: string = '(?:\s|' + $ddlComment + ')*';
LET doubledDelimiter: string = r'(?s)(?<=^".*)(")"|(?<=^`.*)(`)`|(?<=^''.*)('')''';
LET unquoteIdentifier: string = r'(?s)^(?:"(.*)"|`(.*)`|\[(.*)\]|''(.*)'')$';
LET collation: string = r'(?i)^(?>' + $quotedToken + r'|[^"''`\[])*(?<![\w$])COLLATE\s+' + $identifier;

BINARY Varint {
    B0: byte,
    B1: byte WHEN B0 >= 128,
    B2: byte WHEN B1 >= 128,
    B3: byte WHEN B2 >= 128,
    B4: byte WHEN B3 >= 128,
    B5: byte WHEN B4 >= 128,
    B6: byte WHEN B5 >= 128,
    B7: byte WHEN B6 >= 128,
    B8: byte WHEN B7 >= 128,
    Width: CASE
        WHEN B0 < 128 THEN 1
        WHEN B1 < 128 THEN 2
        WHEN B2 < 128 THEN 3
        WHEN B3 < 128 THEN 4
        WHEN B4 < 128 THEN 5
        WHEN B5 < 128 THEN 6
        WHEN B6 < 128 THEN 7
        WHEN B7 < 128 THEN 8
        ELSE 9
    END,
    UnsignedValue: CASE
        WHEN Width = 1 THEN (B0 & 127) * 1.0
        WHEN Width = 2 THEN (B0 & 127) * 128.0 + ((B1 ?? 0) & 127) * 1.0
        WHEN Width = 3 THEN (B0 & 127) * 16384.0 + ((B1 ?? 0) & 127) * 128.0 + (
                (B2 ?? 0) & 127
            ) * 1.0
        WHEN
            Width = 4
        THEN
            (B0 & 127) * 2097152.0 + ((B1 ?? 0) & 127) * 16384.0 + ((B2 ?? 0) & 127) * 128.0 + (
                (B3 ?? 0) & 127
            ) * 1.0
        WHEN
            Width = 5
        THEN
            (B0 & 127) * 268435456.0 + ((B1 ?? 0) & 127) * 2097152.0 + (
                (B2 ?? 0) & 127
            ) * 16384.0 + ((B3 ?? 0) & 127) * 128.0 + ((B4 ?? 0) & 127) * 1.0
        WHEN
            Width = 6
        THEN
            (B0 & 127) * 34359738368.0 + ((B1 ?? 0) & 127) * 268435456.0 + (
                (B2 ?? 0) & 127
            ) * 2097152.0 + ((B3 ?? 0) & 127) * 16384.0 + ((B4 ?? 0) & 127) * 128.0 + (
                (B5 ?? 0) & 127
            ) * 1.0
        WHEN
            Width = 7
        THEN
            (B0 & 127) * 4398046511104.0 + ((B1 ?? 0) & 127) * 34359738368.0 + (
                (B2 ?? 0) & 127
            ) * 268435456.0 + ((B3 ?? 0) & 127) * 2097152.0 + ((B4 ?? 0) & 127) * 16384.0 + (
                (B5 ?? 0) & 127
            ) * 128.0 + ((B6 ?? 0) & 127) * 1.0
        WHEN
            Width = 8
        THEN
            (B0 & 127) * 562949953421312.0 + ((B1 ?? 0) & 127) * 4398046511104.0 + (
                (B2 ?? 0) & 127
            ) * 34359738368.0 + ((B3 ?? 0) & 127) * 268435456.0 + ((B4 ?? 0) & 127) * 2097152.0 + (
                (B5 ?? 0) & 127
            ) * 16384.0 + ((B6 ?? 0) & 127) * 128.0 + ((B7 ?? 0) & 127) * 1.0
        ELSE
            (B0 & 127) * 144115188075855872.0 + ((B1 ?? 0) & 127) * 1125899906842624.0 + (
                (B2 ?? 0) & 127
            ) * 8796093022208.0 + ((B3 ?? 0) & 127) * 68719476736.0 + (
                (B4 ?? 0) & 127
            ) * 536870912.0 + ((B5 ?? 0) & 127) * 4194304.0 + ((B6 ?? 0) & 127) * 32768.0 + (
                (B7 ?? 0) & 127
            ) * 256.0 + (B8 ?? 0) * 1.0
    END,
    Value: CASE
        WHEN UnsignedValue > 9223372036854775807.0 THEN UnsignedValue - 18446744073709551616.0
        ELSE UnsignedValue * 1.0
    END
};

-- SQLite also stores signed fixed-width integers. Three- and six-byte formats
-- combine a signed high part with an unsigned low part. For example, a high
-- byte of -1 and low word FFFF give -1*65536 + 65535 = -1.
-- Schema computed fields consume no bytes. be means big-endian: high bytes first.
BINARY Int24 {
    High: sbyte,
    Low: ushort be,
    Value: High * 65536.0 + Low
};

BINARY Int48 {
    High: short be,
    Low: uint be,
    Value: High * 4294967296.0 + Low
};

-- Database header and pages
-- A named nested schema uses parent.PageSize to read a size from its container.
-- This block represents a whole page, including the database header on page 1.
BINARY PageBlock {
    Data: byte[parent.PageSize]
};

-- The first 16 bytes are SQLite's exact signature, including the final zero.
-- Header bytes 16..17 give page size; the special value 1 means 65536 bytes.
-- Byte 20 gives reserved bytes at each page end. Bytes 28..31 give page count;
-- bytes 56..59 give encoding: 1=UTF-8, 2=UTF-16LE, 3=UTF-16BE.
-- AT is absolute within this input buffer. Pages AT 0 deliberately seeks back
-- and reads the file as pages after extracting the header facts.
-- A zero-length array consumes no bytes. A negative length fails interpretation.
BINARY Database {
    Signature: byte[16] magic[
        0x53,
        0x51,
        0x4C,
        0x69,
        0x74,
        0x65,
        0x20,
        0x66,
        0x6F,
        0x72,
        0x6D,
        0x61,
        0x74,
        0x20,
        0x33,
        0
    ],
    RawPageSize: ushort be oneOf[1, 512, 1024, 2048, 4096, 8192, 16384, 32768],
    PageSize: CASE
        WHEN RawPageSize = 1 THEN 65536
        ELSE RawPageSize
    END,
    Reserved: byte AT 20,
    PageCount: uint be AT 28,
    PageCountCheck: byte[
        CASE
            WHEN PageCount > 0 THEN 0
            ELSE -1
        END
    ],
    Encoding: uint be oneOf[1, 2, 3] AT 56,
    PageDescriptor: byte[5] AT 16,
    EncodingBytes: byte[4] AT 56,
    Pages: PageBlock[PageCount] AT 0
};

-- B-tree pages have a cell count at +3. Leaf pointer slots begin at +8.
-- Interior pointer slots begin at +12, after the four-byte rightmost child.
-- Each cell pointer is a two-byte page-relative location, not a row ID.
-- The first page's b-tree header starts after its 100-byte database header.
-- The query supplies that header slice; actual cell reads still use a full page.
BINARY PageHeader {
    Kind: byte,
    CellCount: ushort be AT 3 WHEN Kind = 2 OR Kind = 5 OR Kind = 10 OR Kind = 13,
    RightChild: uint be AT 8 WHEN Kind = 2 OR Kind = 5,
    Pointers: ushort be[CellCount ?? 0] AT CASE
        WHEN Kind = 2 OR Kind = 5 THEN 12
        ELSE 8
    END
};

BINARY ChildPointer {
    PageNumber: uint be
};

-- Catalog records contain the object type, name, table name, root page and DDL.
BINARY CatalogRecord {
    Encoding: uint be,
    HeaderSize: Varint,
    Type0: Varint,
    Type1: Varint,
    Type2: Varint,
    Type3: Varint,
    Type4: Varint,
    HeaderCheck: byte[
        CASE
            WHEN
                HeaderSize.Value = HeaderSize.Width + Type0.Width + Type1.Width + Type2.Width + Type3.Width + Type4.Width
                AND Type0.Value >= 13
                AND Type0.Value % 2 = 1
                AND Type1.Value >= 13
                AND Type1.Value % 2 = 1
                AND Type2.Value >= 13
                AND Type2.Value % 2 = 1
            THEN
                0
            ELSE -1
        END
    ],
    ObjectType8: string[(Type0.Value - 13) / 2] utf8 WHEN Encoding = 1,
    ObjectType16LE: string[(Type0.Value - 13) / 2] utf16le WHEN Encoding = 2,
    ObjectType16BE: string[(Type0.Value - 13) / 2] utf16be WHEN Encoding = 3,
    Name8: string[(Type1.Value - 13) / 2] utf8 WHEN Encoding = 1,
    Name16LE: string[(Type1.Value - 13) / 2] utf16le WHEN Encoding = 2,
    Name16BE: string[(Type1.Value - 13) / 2] utf16be WHEN Encoding = 3,
    Table8: string[(Type2.Value - 13) / 2] utf8 WHEN Encoding = 1,
    Table16LE: string[(Type2.Value - 13) / 2] utf16le WHEN Encoding = 2,
    Table16BE: string[(Type2.Value - 13) / 2] utf16be WHEN Encoding = 3,
    Root1: sbyte WHEN Type3.Value = 1,
    Root2: short be WHEN Type3.Value = 2,
    Root3: Int24 WHEN Type3.Value = 3,
    Root4: int be WHEN Type3.Value = 4,
    Root6: Int48 WHEN Type3.Value = 5,
    Root8: long be WHEN Type3.Value = 6,
    RootPage: CASE
        WHEN
            Type3.Value = 0
            OR Type3.Value = 8
        THEN
            (0 * 1.0)
        WHEN Type3.Value = 9 THEN 1.0
        WHEN Type3.Value = 1 THEN Root1 * 1.0
        WHEN Type3.Value = 2 THEN Root2 * 1.0
        WHEN Type3.Value = 3 THEN Root3.Value * 1.0
        WHEN Type3.Value = 4 THEN Root4 * 1.0
        WHEN Type3.Value = 5 THEN Root6.Value * 1.0
        WHEN Type3.Value = 6 THEN Root8
        ELSE NULL
    END,
    Ddl8: string[(Type4.Value - 13) / 2] utf8 WHEN Type4.Value >= 13 AND Type4.Value % 2 = 1 AND Encoding = 1,
    Ddl16LE: string[(Type4.Value - 13) / 2] utf16le WHEN Type4.Value >= 13 AND Type4.Value % 2 = 1 AND Encoding = 2,
    Ddl16BE: string[(Type4.Value - 13) / 2] utf16be WHEN Type4.Value >= 13 AND Type4.Value % 2 = 1 AND Encoding = 3,
    Ddl: Ddl8 ?? Ddl16LE ?? Ddl16BE,
    ObjectType: ObjectType8 ?? ObjectType16LE ?? ObjectType16BE,
    Name: Name8 ?? Name16LE ?? Name16BE,
    TableName: Table8 ?? Table16LE ?? Table16BE
};

-- SQLite serial types specify a storage class and payload width.
BINARY SerialType {
    Code: Varint,
    ByteLength: CASE
        WHEN
            Code.Value = 0
            OR Code.Value = 8
            OR Code.Value = 9
        THEN
            0
        WHEN
            (
                Code.Value >= 1
                AND Code.Value <= 4
            )
        THEN
            Code.Value * 1.0
        WHEN Code.Value = 5 THEN 6
        WHEN
            Code.Value = 6
            OR Code.Value = 7
        THEN
            8
        WHEN
            Code.Value >= 13
            AND Code.Value % 2 = 1
        THEN
            (Code.Value - 13) / 2
        WHEN Code.Value >= 12 THEN (Code.Value - 12) / 2
        ELSE -1
    END
};

-- The query builds a temporary buffer: [slot present][encoding bytes]
-- [original type varint][original field bytes]. This makes one layout reusable for every
-- stored field, without assuming a fixed table shape.
-- Numeric fields use signed big-endian or IEEE-754 double decoding. Text uses
-- exactly its declared byte length. Conditional fields consume bytes only for
-- the active type/encoding. Empty text/blob are handled explicitly by the query.
BINARY FieldValue {
    MissingColumnDefaultUnsupported: byte magic 1,
    Encoding: uint be oneOf[1, 2, 3],
    Serial: Varint,
    SerialCheck: byte[
        CASE
            WHEN
                Serial.Value >= 0
                AND Serial.Value <> 10
                AND Serial.Value <> 11
            THEN
                0
            ELSE -1
        END
    ],
    Int1: sbyte WHEN Serial.Value = 1,
    Int2: short be WHEN Serial.Value = 2,
    Int3: Int24 WHEN Serial.Value = 3,
    Int4: int be WHEN Serial.Value = 4,
    Int6: Int48 WHEN Serial.Value = 5,
    Int8: long be WHEN Serial.Value = 6,
    RealValue: double be WHEN Serial.Value = 7,
    Text8: string[
        CASE
            WHEN Serial.Value >= 13 THEN (Serial.Value - 13) / 2
            ELSE 0
        END
    ] utf8 WHEN Serial.Value > 13
    AND Serial.Value % 2 = 1
    AND Encoding = 1,
    Text16LE: string[
        CASE
            WHEN Serial.Value >= 13 THEN (Serial.Value - 13) / 2
            ELSE 0
        END
    ] utf16le WHEN Serial.Value > 13
    AND Serial.Value % 2 = 1
    AND Encoding = 2,
    Text16BE: string[
        CASE
            WHEN Serial.Value >= 13 THEN (Serial.Value - 13) / 2
            ELSE 0
        END
    ] utf16be WHEN Serial.Value > 13
    AND Serial.Value % 2 = 1
    AND Encoding = 3,
    BlobValue: byte[
        CASE
            WHEN Serial.Value >= 12 THEN (Serial.Value - 12) / 2
            ELSE 0
        END
    ] WHEN Serial.Value > 12
    AND Serial.Value % 2 = 0,
    IntegerValue: CASE
        WHEN Serial.Value = 8 THEN (0 * 1.0)
        WHEN Serial.Value = 9 THEN 1.0
        WHEN Serial.Value = 1 THEN Int1 * 1.0
        WHEN Serial.Value = 2 THEN Int2 * 1.0
        WHEN Serial.Value = 3 THEN Int3.Value * 1.0
        WHEN Serial.Value = 4 THEN Int4 * 1.0
        WHEN Serial.Value = 5 THEN Int6.Value * 1.0
        WHEN Serial.Value = 6 THEN Int8
        ELSE NULL
    END,
    TextValue: CASE
        WHEN Serial.Value = 13 THEN ''
        ELSE Text8 ?? Text16LE ?? Text16BE
    END
};

BINARY StoredTableExists { Present: byte magic 1 };
BINARY RequestedColumnExists { Present: byte magic 1 };
BINARY RequestedColumnIsStored { VirtualGeneratedColumnUnsupported: byte magic 1 };
BINARY ReadArguments {
    NonNegativePaging: byte magic 1,
    NonEmptyColumnList: byte magic 1
};

-- The input descriptor precedes a slice of the cell and carries its page kind
-- and usable size. The local payload limit differs between table and index pages.
BINARY CellPayload {
    Kind: byte oneOf[2, 10, 13],
    RawPageSize: ushort be,
    _: byte[2],
    Reserved: byte,
    UsableSize: CASE WHEN RawPageSize = 1 THEN 65536 ELSE RawPageSize END - Reserved,
    _: uint be WHEN Kind = 2,
    Size: Varint,
    Key: Varint WHEN Kind = 13,
    IndexLimitScaled: (UsableSize - 12) * 64,
    LocalLimit: CASE
        WHEN Kind = 13 THEN UsableSize - 35
        ELSE (IndexLimitScaled - IndexLimitScaled % 255) / 255 - 23
    END,
    PayloadMustBeLocal: byte[CASE WHEN Size.Value >= 0 AND Size.Value <= LocalLimit THEN 0 ELSE -1 END],
    Payload: byte[Size.Value],
    RowId: CASE WHEN Kind = 13 THEN Key.Value ELSE NULL END
};

BINARY TypeList { Types: SerialType repeat until eof };

BINARY StoredRecord {
    HeaderSize: Varint,
    Header: substream[HeaderSize.Value - HeaderSize.Width] as TypeList,
    TypeBytes: byte[HeaderSize.Value - HeaderSize.Width] AT HeaderSize.Width
};

WITH RECURSIVE pages AS (
    SELECT block.Ordinal + 1 AS PageNumber, block.Data AS Data,
           db.PageSize AS PageSize, db.Reserved AS Reserved, h.Kind AS Kind,
           h.RightChild AS RightChild, h.Pointers AS Pointers, h.CellCount AS CellCount,
           db.PageDescriptor AS PageDescriptor, db.EncodingBytes AS EncodingBytes
    FROM os.file($filePath) f
    CROSS APPLY Interpret<Database>(f.GetFileBytes()) db
    CROSS APPLY db.Pages block WITH ORDINALITY
    CROSS APPLY Interpret<PageHeader>(
        f.EnumerableToArray(f.Skip(block.Data, CASE WHEN block.Ordinal = 0 THEN 100 ELSE 0 END))
    ) h
),
branches AS (
    SELECT p.PageNumber, p.Data, p.RightChild, p.Pointers
    FROM pages p WHERE p.Kind IN (2, 5)
),
edges AS (
    SELECT p.PageNumber AS Parent, (p.ToInt32(p.RightChild) ?? 0) AS Child
    FROM branches p
    UNION ALL
    SELECT p.PageNumber AS Parent, (p.ToInt32(c.PageNumber) ?? 0) AS Child
    FROM branches p
    CROSS APPLY p.Pointers ptr
    CROSS APPLY InterpretAt<ChildPointer>(p.Data, p.ToInt32(ptr.Value) ?? 0) c
),
catalog_tree AS (
    SELECT 1 AS PageNumber FROM system.dual()
    UNION ALL
    SELECT e.Child AS PageNumber FROM catalog_tree t INNER JOIN edges e ON t.PageNumber = e.Parent
),
catalog_leaves AS (
    SELECT p.Data, p.PageSize, p.Reserved, p.Pointers, p.PageDescriptor, p.EncodingBytes
    FROM catalog_tree t INNER JOIN pages p ON t.PageNumber = p.PageNumber AND p.Kind = 13
),
catalog AS (
    SELECT entry.Name AS Name, entry.RootPage AS RootPage, entry.Ddl AS Ddl
    FROM catalog_leaves p
    CROSS APPLY p.Pointers ptr
    CROSS APPLY Interpret<CellPayload>(p.MergeArrays(p.FromHexToBytes('0D'), p.PageDescriptor, p.EnumerableToArray(
        p.SkipAndTake(p.Data, p.ToInt32(ptr.Value) ?? 0, p.PageSize - p.Reserved - ptr.Value)
    ))) cell
    CROSS APPLY Interpret<CatalogRecord>(p.MergeArrays(p.EncodingBytes, cell.Payload)) entry
    WHERE entry.ObjectType = 'table' AND entry.RootPage > 0
),
table_match AS (
    SELECT t.Name AS Name, (f.ToInt32(t.RootPage) ?? 0) AS RootPage, t.Ddl AS Ddl,
           CASE WHEN t.Name IS NULL THEN '00' ELSE '01' END AS Found
    FROM system.dual() f
    LEFT JOIN catalog t ON f.ToLowerInvariant($tableName) = t.ToLowerInvariant(t.Name)
),
requested_table AS (
    SELECT t.Name, t.RootPage, t.Ddl
    FROM table_match t
    CROSS APPLY Interpret<StoredTableExists>(t.FromHexToBytes(t.Found)) checkTable
    WHERE checkTable.Present = 1
),
tree_root AS (
    SELECT t.RootPage FROM requested_table t
),
table_definition AS (
    SELECT t.Name, t.RootPage, p.Kind IN (2, 10) AS IsWithoutRowId,
           t.RegexExtract(t.Ddl, r'(?i)^CREATE\s+TABLE\s+' + $identifier + $leadingTrivia + r'\((' + $groupBody + r')\)', 2) AS Body
    FROM requested_table t INNER JOIN pages p ON t.RootPage = p.PageNumber
),
definitions AS (
    SELECT t.Name, t.RootPage, t.IsWithoutRowId, part.Ordinal AS ClauseIndex, part.Value AS Clause
    FROM table_definition t
    CROSS APPLY t.RegexExtractAll(t.Body, $ddlParts, 1) part WITH ORDINALITY
),
column_tokens AS (
    SELECT d.ClauseIndex, d.IsWithoutRowId, d.RegexExtract(d.Clause, '^' + $leadingTrivia + $identifier, 1) AS Token,
           d.RegexReplace(d.RegexReplace(d.Clause, '^' + $leadingTrivia + $identifier, ''), $ddlSurface, ' $1$2$3 ') AS Attributes
    FROM definitions d
    WHERE NOT d.IsMatch(d.Clause, '(?i)^' + $leadingTrivia + r'(?:CONSTRAINT|PRIMARY|UNIQUE|CHECK|FOREIGN)(?![\w$])')
),
primary_key_clauses AS (
    SELECT d.RegexExtract(d.Clause,
        '(?i)^' + $leadingTrivia + r'(?:CONSTRAINT\b' + $leadingTrivia + $identifier + $leadingTrivia +
        r')?PRIMARY\b' + $leadingTrivia + r'KEY\b' + $leadingTrivia + r'\((' + $groupBody + r')\)', 2) AS KeyColumns
    FROM definitions d
),
-- SQLite permits parentheses around a key column and its COLLATE clauses.
primary_key_terms AS (
    SELECT p.Ordinal AS KeyIndex, k.RegexReplace(p.Value, $keySurface, ' $1 ') AS Term
    FROM primary_key_clauses k
    CROSS APPLY k.RegexExtractAll(k.KeyColumns ?? '', $ddlParts, 1) p WITH ORDINALITY
),
primary_key_tokens AS (
    SELECT k.KeyIndex, k.RegexExtract(k.Term, r'^\s*' + $identifier, 1) AS Token,
           k.RegexExtract(k.Term, $collation, 1) AS CollationToken
    FROM primary_key_terms k
),
column_names AS (
    SELECT c.RegexReplace(c.RegexReplace(c.Token, $doubledDelimiter, r'$1$2$3'), $unquoteIdentifier, r'$1$2$3$4') AS Name,
           c.ClauseIndex, c.IsWithoutRowId, c.Attributes,
           c.RegexReplace(c.Attributes, $quotedToken, ' @ ') AS UnquotedAttributes,
           c.RegexExtract(c.Attributes, $collation, 1) AS CollationToken
    FROM column_tokens c
),
primary_key_names AS (
    SELECT k.RegexReplace(k.RegexReplace(k.Token, $doubledDelimiter, r'$1$2$3'), $unquoteIdentifier, r'$1$2$3$4') AS Name,
           k.KeyIndex, Count(*) OVER () AS KeyCount,
           k.ToLowerInvariant(k.RegexReplace(k.RegexReplace(k.CollationToken, $doubledDelimiter, r'$1$2$3'),
               $unquoteIdentifier, r'$1$2$3$4')) AS Collation
    FROM primary_key_tokens k
),
column_properties AS (
    SELECT c.Name, c.ClauseIndex, c.IsWithoutRowId,
           c.ToLowerInvariant(c.RegexReplace(c.RegexReplace(c.CollationToken, $doubledDelimiter, r'$1$2$3'),
               $unquoteIdentifier, r'$1$2$3$4')) AS Collation,
           c.IsMatch(c.Attributes, r'(?i)^\s*(?:INTEGER\b|"INTEGER"|`INTEGER`|\[INTEGER\]|''INTEGER'')\s*' +
               r'(?:$|(?:CONSTRAINT|PRIMARY|NOT|NULL|UNIQUE|CHECK|DEFAULT|COLLATE|REFERENCES|GENERATED|AS)\b)') AS IsInteger,
           c.IsMatch(c.UnquotedAttributes, r'(?i)(?<![\w$])PRIMARY\s+KEY(?![\w$])') AS HasInlineKey,
           c.IsMatch(c.UnquotedAttributes, r'(?i)(?<![\w$])PRIMARY\s+KEY\s+DESC(?![\w$])') AS IsInlineDescending,
           c.IsMatch(c.UnquotedAttributes, r'(?i)(?<![\w$])AS\s*\(\)(?!\s*STORED(?![\w$]))') AS IsVirtual,
           c.IsMatch(c.UnquotedAttributes, r'(?i)^\s*(?:REAL|FLOAT|DOUBLE(?:\s+PRECISION)?)\b') AS IsReal
    FROM column_names c
),
-- WITHOUT ROWID records start with the primary-key terms. Keep the first
-- term of each (column, effective collation) pair, then add non-key columns.
-- Ordinary rowid records have one slot per stored column in declaration order.
key_terms AS (
    SELECT c.ClauseIndex, k.KeyIndex, k.Collation ?? c.Collation ?? 'binary' AS EffectiveCollation
    FROM column_properties c
    INNER JOIN primary_key_names k ON c.ToLowerInvariant(c.Name) = k.ToLowerInvariant(k.Name)
    WHERE c.IsWithoutRowId
),
key_slots AS (
    SELECT k.ClauseIndex, Min(k.KeyIndex) AS KeyIndex
    FROM key_terms k
    GROUP BY k.ClauseIndex, k.EffectiveCollation
),
physical_slots AS (
    SELECT c.ClauseIndex,
           RowNumber() OVER (ORDER BY
               CASE WHEN c.IsWithoutRowId AND c.HasInlineKey THEN 0
                    WHEN k.KeyIndex IS NOT NULL THEN 1 ELSE 2 END,
               k.KeyIndex, c.ClauseIndex) - 1 AS FieldIndex
    FROM column_properties c
    LEFT JOIN key_slots k ON c.ClauseIndex = k.ClauseIndex
    WHERE NOT c.IsVirtual
),
first_slots AS (
    SELECT s.ClauseIndex, Min(s.FieldIndex) AS FieldIndex
    FROM physical_slots s GROUP BY s.ClauseIndex
),
logical_columns AS (
    SELECT c.Name, s.FieldIndex, c.IsReal, c.IsVirtual,
           NOT c.IsWithoutRowId AND c.IsInteger AND
               ((c.HasInlineKey AND NOT c.IsInlineDescending) OR k.KeyIndex IS NOT NULL) AS IsRowIdAlias
    FROM column_properties c
    LEFT JOIN first_slots s ON c.ClauseIndex = s.ClauseIndex
    LEFT JOIN primary_key_names k ON c.ToLowerInvariant(c.Name) = k.ToLowerInvariant(k.Name) AND k.KeyCount = 1
),
requested_name_values AS (
    SELECT inputs.ToLowerInvariant(w.Value) AS Name
    FROM (SELECT $columns AS Names FROM system.dual()) inputs
    CROSS APPLY Interpret<ReadArguments>(inputs.FromHexToBytes(
        CASE WHEN $skipRows >= 0 AND $takeRows >= 0 THEN '01' ELSE '00' END +
        CASE WHEN inputs.Length(inputs.EnumerableToArray(inputs.Names)) > 0 THEN '01' ELSE '00' END
    )) checked
    CROSS APPLY inputs.Names w
    WHERE checked.NonNegativePaging = 1 AND checked.NonEmptyColumnList = 1
),
requested_names AS (
    SELECT DISTINCT w.Name FROM requested_name_values w
),
column_matches AS (
    SELECT c.Name, c.FieldIndex, c.IsRowIdAlias, c.IsReal, c.IsVirtual,
           CASE WHEN c.Name IS NULL THEN '00' ELSE '01' END AS Found
    FROM requested_names w
    LEFT JOIN logical_columns c ON w.Name = c.ToLowerInvariant(c.Name)
),
selected_columns AS (
    SELECT c.Name, c.FieldIndex, c.IsRowIdAlias, c.IsReal
    FROM column_matches c
    CROSS APPLY Interpret<RequestedColumnExists>(c.FromHexToBytes(c.Found)) checkColumn
    CROSS APPLY Interpret<RequestedColumnIsStored>(c.FromHexToBytes(CASE WHEN c.IsVirtual THEN '00' ELSE '01' END)) checkStored
    WHERE checkColumn.Present = 1 AND checkStored.VirtualGeneratedColumnUnsupported = 1
),

-- Visit only the pages that belong to the requested table. An index-style
-- interior cell stores a row as well as a left child. A table-style interior
-- cell stores only a child and separator key.
table_tree AS (
    SELECT t.RootPage AS PageNumber FROM tree_root t
    UNION ALL
    SELECT e.Child AS PageNumber FROM table_tree t INNER JOIN edges e ON t.PageNumber = e.Parent
),
stored_pages AS (
    SELECT p.PageNumber, p.Data, p.PageSize, p.Reserved, p.Pointers, p.EncodingBytes,
           p.MergeArrays(p.FromHexToBytes(CASE WHEN p.Kind = 13 THEN '0D' WHEN p.Kind = 10 THEN '0A' ELSE '02' END),
                         p.PageDescriptor) AS CellDescriptor
    FROM table_tree t INNER JOIN pages p ON t.PageNumber = p.PageNumber
    WHERE p.Kind IN (2, 10, 13)
),
-- Order cell pointers before opening record payloads, then page the ordered keys.
selected_cells AS (
    SELECT p.PageNumber, p.Data, p.EncodingBytes, p.CellDescriptor, p.PageSize, p.Reserved,
           ptr.Value AS CellOffset, ptr.Ordinal AS CellOrdinal
    FROM stored_pages p CROSS APPLY p.Pointers ptr WITH ORDINALITY
    ORDER BY p.PageNumber, ptr.Ordinal
    SKIP $skipRows TAKE $takeRows
),
records AS (
    SELECT p.PageNumber, p.CellOffset, p.CellOrdinal, p.EncodingBytes, cell.Payload AS Payload,
           p.ToInt64(cell.RowId) AS RowId,
           (p.ToInt32(h.HeaderSize.Value) ?? 0) AS HeaderSize, h.TypeBytes AS TypeBytes,
           h.Header.Types AS Types
    FROM selected_cells p
    CROSS APPLY Interpret<CellPayload>(p.MergeArrays(p.CellDescriptor, p.EnumerableToArray(
        p.SkipAndTake(p.Data, p.ToInt32(p.CellOffset) ?? 0, p.PageSize - p.Reserved - p.CellOffset)
    ))) cell
    CROSS APPLY Interpret<StoredRecord>(cell.Payload) h
),

-- The substream stops the repeat at the end of the record header. The
-- running sums locate each original serial-type varint and its field body.
serial_types AS (
    SELECT r.PageNumber, r.CellOffset, r.HeaderSize,
           s.Ordinal AS FieldIndex, s.Code.Width AS TypeWidth,
           (r.ToInt32(s.Code.Value) ?? -1) AS SerialCode, (r.ToInt32(s.ByteLength) ?? -1) AS ByteLength
    FROM records r CROSS APPLY r.Types s WITH ORDINALITY
),
field_positions AS (
    SELECT s.PageNumber, s.CellOffset, s.TypeWidth, s.SerialCode, s.ByteLength,
           s.FieldIndex,
           (s.ToInt32(Sum(s.TypeWidth) OVER (
               PARTITION BY s.PageNumber, s.CellOffset ORDER BY s.FieldIndex ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
           )) ?? 0) - s.TypeWidth AS TypeOffset,
           s.HeaderSize + Sum(s.ByteLength) OVER (
               PARTITION BY s.PageNumber, s.CellOffset ORDER BY s.FieldIndex ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
           ) - s.ByteLength AS BodyOffset
    FROM serial_types s
),
-- Every requested column is checked for each selected record, even if a
-- pre-ALTER record has no corresponding serial type in its header.
selected_fields AS (
    SELECT r.PageNumber, r.CellOffset, p.TypeOffset, p.TypeWidth, p.BodyOffset, p.ByteLength, p.SerialCode,
           r.TypeBytes, r.Payload, r.RowId, r.CellOrdinal, r.EncodingBytes,
           c.Name, c.IsRowIdAlias, c.IsReal
    FROM records r CROSS JOIN selected_columns c
    LEFT JOIN field_positions p ON r.PageNumber = p.PageNumber AND r.CellOffset = p.CellOffset AND c.FieldIndex = p.FieldIndex
),
decoded_fields AS (
    SELECT p.PageNumber, p.CellOffset, p.CellOrdinal, p.RowId, p.ToJson(p.Name) + ':' +
           CASE
               WHEN p.IsRowIdAlias THEN p.ToJson(p.RowId)
               WHEN p.SerialCode = 0 THEN 'null'
               WHEN p.SerialCode = 7 THEN p.ToJson(v.RealValue)
               WHEN p.SerialCode BETWEEN 1 AND 6 OR p.SerialCode IN (8, 9) THEN
                   CASE WHEN p.IsReal THEN p.ToJson(p.ToDouble(v.IntegerValue)) ELSE p.ToJson(p.ToInt64(v.IntegerValue)) END
               WHEN p.SerialCode = 12 THEN '{"$blob":""}'
               WHEN p.SerialCode > 12 AND p.SerialCode % 2 = 0 THEN '{"$blob":' + p.ToJson(p.ToHex(v.BlobValue, '')) + '}'
               ELSE p.ToJson(v.TextValue)
           END AS JsonMember
    FROM selected_fields p
    CROSS APPLY Interpret<FieldValue>(p.MergeArrays(
        p.FromHexToBytes(CASE WHEN p.SerialCode IS NULL THEN '00' ELSE '01' END),
        p.EncodingBytes,
        p.EnumerableToArray(p.SkipAndTake(p.TypeBytes, p.TypeOffset ?? 0, p.TypeWidth ?? 0)),
        p.EnumerableToArray(p.SkipAndTake(p.Payload, p.ToInt32(p.BodyOffset) ?? 0, p.ByteLength ?? 0))
    )) v
    WHERE v.MissingColumnDefaultUnsupported = 1
),
result_rows AS (
    SELECT d.PageNumber, d.CellOffset, d.CellOrdinal, d.RowId, '{' + AggregateValues(d.JsonMember, ',') + '}' AS ValuesJson
    FROM decoded_fields d
    GROUP BY d.PageNumber, d.CellOffset, d.CellOrdinal, d.RowId
)
SELECT r.RowId, r.ValuesJson, r.PageNumber, r.CellOffset
FROM result_rows r
ORDER BY r.PageNumber, r.CellOrdinal
```

</details>

<details>
<summary>Find a 0.01 PLN error in a compressed PDF invoice</summary>

[Invoice 101](docs/examples/experiments/pdf/inputs/invoice-101.pdf) and [invoice 102](docs/examples/experiments/pdf/inputs/invoice-102.pdf) both show **1,642.80 PLN** due. I asked an agent to find the one line that doesn't add up.

With the Musoq CLI and the `os` datasource installed, run this from the repository root.

```sh
musoq run docs/examples/experiments/pdf/check.sql
```

| Invoice | Lines | Calculated | LineSum | Difference | IncorrectItems |
|---|---:|---:|---:|---:|---|
| invoice-101.pdf | 5 | 1642.80 | 1642.80 | 0.00 | |
| invoice-102.pdf | 5 | 1642.80 | 1642.81 | 0.01 | Mechanical keyboard |

On page 2 of invoice 102, **2 × 249.90 = 499.80 PLN**, but the keyboard line shows **499.81 PLN**. That puts the sum of the printed line totals (`LineSum`) one grosz above the recalculated total (`Calculated`).

**How does SQL find the table?** These PDFs store each cell as an instruction to draw text at a position. The [query](docs/examples/experiments/pdf/check.sql) decompresses each page and finds the headings. Text at the same horizontal position as a heading belongs to that column. Text at the same height belongs to the same row. This works even when the columns shift on page 2.

The query assumes the layout and compression used in these sample PDFs.

```sql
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
```

</details>

## Performance

Performance has become one of my main priorities for Musoq. I use it to process growing amounts of data in more formats, and some workloads span dozens of gigabytes. Agents can issue several queries as they investigate a question, so I need the engine to stay fast as that work adds up.

At that scale, bottlenecks in earlier versions became serious limits on what I could do. That is why I started to track execution time and allocations across versions, and this is why I care about how much work a query repeats and how much intermediate data it creates.

### Benchmark trends

The charts compare nine workflows over **100,000 input rows** on the same Intel Core Ultra 9 285K
with 24 logical processors. All four Official campaigns used BenchmarkDotNet 0.15.8 on `reference-desktop`.

| Recorded releases | Result consumption | Runtime and SDK |
| --- | --- | --- |
| [17.0.17](benchmarks/history/engine-v3/20261111T233043559Z-f182beae1eb5/manifest.json) and [17.0.25](benchmarks/history/engine-v3/20261207T230555548Z-fcf5d776fca8/manifest.json) | Materialized table (engine-v3) | .NET 10.0.14, SDK 10.0.403 |
| [18.0.0-alpha.3](benchmarks/history/engine-v4/20261222T220249258Z-2e00aef1ced0/manifest.json) and [18.0.0-alpha.4](benchmarks/history/engine-v4/20261229T230236944Z-7b9babdcaebe/manifest.json) | Streamed rows (engine-v4) | .NET 10.0.16, SDK 10.0.405 |

Each percentage compares adjacent points. The change from 17.0.25 to 18.0.0-alpha.3 includes both
the move to streaming and the runtime upgrade. These measurements cannot isolate their individual effects.

![Mean execution time and observed min–max ranges for nine workflows across Musoq 17 and 18](images/benchmarks/release-execution.svg)

![Managed allocations per query for the same nine workflows across Musoq 17 and 18](images/benchmarks/release-allocations.svg)

Queries are compiled before measurement; inputs are synthetic and in memory, and all result rows are consumed. Source I/O and compilation are excluded. Allocations are cumulative managed bytes per query, rather than peak process memory. Results depend on the query, provider, data distribution, and hardware.

Timing whiskers show the minimum and maximum of the samples BenchmarkDotNet used to calculate each mean.

<details>
<summary>18.0.0-alpha.4 workload timings and input-size scaling</summary>

![Mean execution time with observed min–max ranges and managed allocations for six analytics queries over 100,000 input rows at Musoq 18.0.0-alpha.4](images/benchmarks/execution.svg)

![Mean execution time and observed min–max ranges at 1,000, 10,000, and 100,000 input rows for four Musoq 18.0.0-alpha.4 workflows on logarithmic axes](images/benchmarks/scaling.svg)

</details>

### How the engine reduces work

Musoq already compiles generated query assemblies with Roslyn's **`OptimizationLevel.Release`**. The .NET JIT then compiles their methods to native code. Release compilation is the starting point. The plan and generated code still determine how much data is read, how much work is repeated, and how much memory is allocated.

The engine currently applies several kinds of optimization:

| Area | Current approach |
|---|---|
| Process less data | Move filters earlier where semantics allow, prune unused projections, and request supported filtering/projection from capable providers. |
| Choose suitable operators | Use hash joins for eligible equality conditions and sort-merge strategies for supported range conditions; choose a smaller hash-build input when row-count information supports it. Specialize aggregation by grouping-key shape, stream eligible `UNION ALL` inputs, use hash-based set operations, and bound ordering for eligible `ORDER BY` with `TAKE` or `SKIP`/`TAKE`. |
| Match text efficiently | Turn eligible `LIKE` and simple `RLIKE` patterns into direct string comparisons; prepare and reuse matchers for other supported patterns. |
| Share window work | Share partition and ordering-key preparation between compatible windows, and use specialized running or batch evaluation for supported functions and frames. |
| Reuse stable computations | Fold constant expressions, reuse repeated expressions, and move stable calculations out of loops where their inputs do not change. |
| Reduce intermediate allocations | Remove unused CTEs, fuse eligible single-use pipelines and read-once CTEs, use compact typed source rows where supported, and provide capacity hints for intermediate collections. Build reusable CTE lookup indexes while producing rows and reuse iteration-independent inputs in eligible recursive queries. |
| Reduce byte-buffer copying | Plan byte ranges, lengths, and bounded prefixes to avoid unnecessary byte-array copies while preserving required snapshot behavior. |
| Use parallel execution selectively | Parallelize supported filtering, projection, aggregation, and independent CTE work when compilation options and safety checks permit it. |
| Reuse compilation work | Reuse parsed query templates, semantic analysis, and compiled artifacts for compatible requests, reducing work before execution. |

These choices depend on query shape, compilation options, and source contracts.


The current execution model is primarily row-oriented and managed.

The benchmark suite measures execution, first compilation, warmed compilation, and artifact loading separately. I care about both a query I run once to answer a question and one I keep running, so compilation time matters too. I want to try an optimization, measure its time and allocations before and after, and check that the results stay correct.

### How I use Musoq to optimize Musoq

When a query is slow, I write another one to find out why. I record one Musoq process with `dotnet-trace`, then build `run.midx` with `musoq dotnet index` from the DotNetDiagnostics provider.

These examples read the whole trace. To exclude warmup, I [filter by start and stop markers](scripts/benchmarks/CoreProbe/observations/).

**What was `COUNT(*)` allocating?**

```sql
select TypeName, Sum(AllocationAmountBytes) as SampledBytes
from dotnet.allocations('run.midx')
group by TypeName
order by SampledBytes desc take 5
```

Arrays of rows topped the list. I sized each buffer to fit its CSV block. Across eight scans, sampled allocations for those arrays fell from **487 MB to 67 MB**.

**Did my parallel `GROUP BY` fall back to serial execution?**

```sql
select s.ThreadId, Count(*) as MatchingFrames
from dotnet.threadSamples('run.midx') s
inner join dotnet.stackFrames('run.midx') f
    on s.TraceId = f.TraceId and s.StackId = f.StackId
where f.MethodName like '%ConsumeSerial%'
group by s.ThreadId
order by MatchingFrames desc
```

I counted **3,689** `ConsumeSerial` frames across eight scans. The [aggregator](src/dotnet/Musoq.Runtime/PartitionedAggregate.cs) switched to serial execution after seeing 2,048 distinct keys. The first repeat came on row 8,193.

<details>
<summary>Seven more .NET queries, including JIT time, lock waits and GC pauses</summary>

The `Us` suffix means microseconds. Thread samples can include waits.

```sql
-- Did the trace lose events or miss any stacks?
select Measurement, Status, Observations, EventsLost, MissingStacks
from dotnet.captureQuality('run.midx')
```

```sql
-- Which methods did the thread sampler catch most often?
select MethodName, Count(*) as Samples
from dotnet.threadSamples('run.midx')
group by MethodName
order by Samples desc take 5
```

```sql
-- Who called Musoq's generated query loop?
select Caller, Callee, Samples
from dotnet.callers('run.midx', 'ComputeShapeRows')
where Measurement = 'threadSamples'
order by Samples desc take 5
```

```sql
-- Which methods took the most JIT compilation time?
select MethodName, OptimizationTier, CompilationCount, TotalJitUs
from dotnet.jitSummary('run.midx')
order by TotalJitUs desc take 5
```

```sql
-- Which threads waited longest for locks?
select ThreadId, Observations, TotalUs
from dotnet.threadSummary('run.midx')
where Measurement = 'contentions'
order by TotalUs desc take 5
```

```sql
-- Which operations overlapped a garbage collection pause?
select a.OperationName,
       OverlapDuration(a.StartUs, a.EndUs, p.StartUs, p.EndUs) as OverlapUs
from dotnet.activities('run.midx') a
inner join dotnet.gcPauses('run.midx') p
    on a.TraceId = p.TraceId and a.ProcessId = p.ProcessId
    and (a.StartUs, a.EndUs) overlaps (p.StartUs, p.EndUs)
order by OverlapUs desc take 5
```

```sql
-- On the same workload, which methods took a larger share of thread samples?
select MethodName, BaselinePercent, CandidatePercent, DeltaPercentagePoints
from dotnet.compareHotspots('before.midx', 'after.midx')
where Measurement = 'threadSamples' and DeltaPercentagePoints > 0
order by DeltaPercentagePoints desc take 5
```

</details>

## SQL features at a glance

The examples above only show a few parts of the language. Here is a quick overview:

| What you can do | Available syntax |
|---|---|
| Query rows | `SELECT` or `FROM`-first queries, `DISTINCT`, `WHERE`, `ORDER BY`, `NULLS FIRST`/`NULLS LAST`, `SKIP`, `TAKE`. |
| Choose output columns | `*`/`alias.*`, column-name `LIKE`/`NOT LIKE`, `EXCLUDE`, `REPLACE`, and `RENAME`. |
| Compute and match values | `CASE`, postfix `::` casts, `??` fallback, null-safe `IS DISTINCT FROM`, `LIKE`/`RLIKE`, and multi-field `any`/`all` pattern matching. |
| Group and aggregate | `GROUP BY`, `GROUP BY ALL`, positional grouping, `HAVING`, `DISTINCT` aggregates, and aggregate `FILTER`. |
| Join sources | `INNER`, `LEFT`, `RIGHT`, `FULL OUTER`, `CROSS`, `SEMI`, and `ANTI` joins; `IS PRESENT`/`IS MISSING` for unmatched sides. |
| Find nearest matches | `ASOF JOIN`, `ASOF LEFT JOIN`, and `TIE BREAK BY`. |
| Compose queries | `WITH` CTEs, `WITH RECURSIVE`, and derived tables. |
| Use subqueries | Scalar and correlated subqueries; `IN`/`NOT IN`, `EXISTS`/`NOT EXISTS`, and `ANY`/`SOME`/`ALL` comparisons. |
| Calculate over windows | Ranking, offset, aggregate, and value functions; `OVER`, `PARTITION BY`, named `WINDOW` definitions, `ROWS`/`RANGE` frames, and `QUALIFY`. |
| Combine results | `UNION`, `UNION ALL`, `INTERSECT`, and `EXCEPT`; optional comparison keys for the distinct set operations. `UNION ALL` keeps every row. |
| Expand collections | `CROSS APPLY`, `OUTER APPLY`, and `WITH ORDINALITY`. |
| Reshape data | Static `PIVOT` and `UNPIVOT`. |
| Supply reusable inputs | Inline `VALUES`, arrays, named records, typed `param`/`params` inputs, and compile-time `let` constants. |
| Declare types and sources | Query-local `ENUM`/`FLAGS ENUM` and `TABLE`/`COUPLE` source declarations. |
| Inspect available data | `DESC` for schemas, columns, arguments, and functions; `DESC QUERY` for result metadata. |
| Parse records | `binary`/`text` declarations; `Interpret`/`Parse` and tolerant `TryInterpret`/`TryParse` through `APPLY`. Still experimental. |

Musoq uses its own SQL dialect.

Diagnostic-aware compilation reports likely mistakes, including null-sensitive predicates such as `where Name not in ('Alice', NULL)` and impossible implicit conversions (`MQ5025`).

## From a question to a reusable query

I want to ask a question, let an agent work through the data, and keep the SQL it used to answer it. That query should be something I can read, check, and run again.

## How a query runs

For .NET hosts, [read the result streaming guide](docs/runtime-migration-v18.md#replace-table-results)
to choose a typed projection, inspect columns before the first row, or consume rows with
`await foreach`.

The diagram shows how Musoq generates C# from a new SQL query, compiles it into a .NET assembly, and runs it to return rows. Cached queries can reuse earlier compilation work. The engine uses provider metadata to bind and plan the query; finding a source's columns and types can itself require reading the input.

```mermaid
flowchart TD
    SQL[/SQL query/] --> Lexer

    subgraph Frontend["Parse and bind"]
        Lexer[Lexer] -->|Token stream| Parser[Parser]
        Parser --> AST["Parser AST"]
        AST --> Schemas["Prepare text/binary schemas<br/>when declared"]
        Schemas --> Binding["Normalization, binding,<br/>type inference and rewrites"]
        Binding --> TypedAST["Typed AST"]
    end

    subgraph Planning["Plan the query"]
        Logical["Logical query plan"] --> LogicalOpt["Logical optimization"]
        LogicalOpt --> Planner["Derive query properties<br/>and plan source interactions"]
        Planner --> Physical["Build physical query plan"]
        Physical --> PhysicalOpt["Physical-plan optimization"]
        PhysicalOpt --> Strategies["Finalize execution strategies"]
        Strategies --> ExecutionIR["Lower to Execution IR"]
        ExecutionIR --> IROpt["Optimize Execution IR<br/>and finalize execution layout"]
    end

    subgraph Compilation["Render, compile and load"]
        TargetChecks["Target analysis and validation"] --> CSharp
        CSharp["C# renderer:<br/>Roslyn syntax tree"] --> Roslyn["Roslyn compilation"]
        Roslyn --> Artifact["Compiled .NET artifact<br/>IL assembly"]
        Artifact --> Activate["Load assembly and create runnable"]
    end

    TypedAST --> Logical
    IROpt --> TargetChecks
    Schemas -.->|Interpreter source| CSharp
    Activate --> Run["CompiledQuery.Run()<br/>.NET runtime execution"]
    Run --> Results[/Single-pass result rows/]

    Contracts[("Provider metadata<br/>and capabilities")] -.->|Columns, types, functions| Binding
    Contracts -.->|Source planning| Planner
    Sources[(Data sources)] -->|Records| Run
```

## AI Usage

I started Musoq long before LLMs became everyday tools. I had questions about data, and writing Python or other scripts to answer them was tedious. I wanted to express those questions in SQL and let the runtime do the work.

I don't like writing loops. I want the runtime to handle iteration and bookkeeping automatically. When I am investigating data, I want to concentrate on the question and the answer.

For a long time, I struggled to give Musoq as much time as I wanted. AI has helped me focus on what the language should do and how its architecture should work, while the model handles much of the detailed implementation.

AI also makes the original idea more important to me. For these questions, I find SQL easier to validate than a generated Python script. There is less code to read, and the compiler and runtime enforce the language's rules. I can focus on whether the query asks the right question, while the engine takes care of iteration, accumulation, and matching records.

I increasingly see agents as the primary users of Musoq. I want to ask a question, have an agent read the documentation and inspect the sources, and get back a query I can understand, validate, and reuse. I want to keep using that query after the conversation ends.

Many of the questions I return to only need to read data and compute a result. They have no reason to change the underlying data. That is why Musoq's query language is read-only by design.

## Current goals

The language already does most of what I need, so I am pausing new syntax features for a while and concentrating on stability, correctness, and thorough testing.

In my own use, the engine is stable and agents can use it effectively. It doesn't mean it doesn't have bugs - it does and I am clashing them once they are found. I still need to test it more thoroughly and looking for a way to create a more robust testing framework.

Benchmark infrastructure right now gained a lot of importance. I'm trying to measure the impact of changes and lead the development across performance metrics. Key goals for near future are:

- Reduce allocations in the generated code and runtime.
- Avoid unnecessary work.
- Keep the engine saturated with CPU and memory bandwidth.

I also want to find out how far I can get with AI-driven implementation. Extensive tests and measurements lead me to decide which changes to keep. There are lots of ideas to try, and testing them properly will take time.

At some point, I want to try native C++ alongside the managed runtime, vectorization where the row-oriented engine can benefit, and generating IL directly instead of going through C#. There will probably be other approaches I haven't thought of yet or will find in someone's article. Trying them and seeing what works is part of the fun.

I really enjoy watching an agent read the specification and documentation of the current version, understand what is available, produce a query and iterate on it.

## Feedback

I welcome bug reports, feature ideas, and feedback from people using Musoq. Please report bugs and documentation problems in [GitHub Issues](https://github.com/Puchaczov/Musoq/issues). In Discussions, share feature [ideas](https://github.com/Puchaczov/Musoq/discussions/categories/ideas) or ask questions in [Q&A](https://github.com/Puchaczov/Musoq/discussions/categories/q-a).

I accept pull requests only from repository collaborators. See the [contribution guidelines](CONTRIBUTING.md) for what to include in a report.

## License

Musoq is available under the [MIT License](LICENSE).
