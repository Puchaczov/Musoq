function New-ParserCase([string] $Id, [string] $Sql, [string[]] $Expect, [int] $ExitCode = 0) {
    [pscustomobject]@{ Id = $Id; Sql = $Sql; Expect = $Expect; ExitCode = $ExitCode }
}

New-ParserCase P001 'select 37 as Value from system.dual()' 'projection=IntegerNode:System.Int32','source=#system.dual'
New-ParserCase P002 'select null as Missing from system.dual()' 'projection=NullNode:sql-null'
New-ParserCase P003 'select 9007199254740993 as N from system.dual()' 'diagnostic=MQ1009|7,16,1,8|' 1
New-ParserCase P004 'select 1..2 from system.dual()' 'diagnostic=MQ1003|7,4,1,8|' 1
New-ParserCase P005 "select`r`n  9007199254740993 as N from system.dual()" 'diagnostic=MQ1009|10,16,2,3|' 1
New-ParserCase P006 'select from #A.entities(); select 37 from system.dual()' 'diagnostic=MQ2005|7,4,1,8|','HasRoot=True','source=#system.dual' 1
New-ParserCase P007 "/* keep */ select 'literal' as V from system.dual()" '/* keep */','+WordNode'
New-ParserCase P008 'select 1 from' 'diagnostic=MQ2001|13,0,1,14|','HasRoot=False' 1
New-ParserCase N001 'select null + 1, null + 1L, null + 1.25 from system.dual()' 'AddNode:System.Int32?','AddNode:System.Int64?','AddNode:System.Decimal?'
New-ParserCase N002 'select null + null, (1 + null) * 2, null is null from system.dual()' '+NullNode','+StarNode'
New-ParserCase N003 'select case when 1 = 1 then null else 3 end from system.dual()' '+CaseNode','+NullNode'
New-ParserCase I001 "select Items[0], Map['A'], Map['zero_key'] from #A.entities()" '+AccessObjectArrayNode','+AccessObjectKeyNode','+ArrayIndexNode','Map\|A\|Constant','Items\|0'
New-ParserCase Q001 'with recursive counter (Value) as (select Value from values {( Value: 1 )} seed union all select c.Value + 1 from counter c where c.Value < 3) select Value from counter' '+UnionAllNode','+ValuesFromNode'
New-ParserCase Q002 'with first as (select City from stdin.TextBlock()), second as (select City from first) select City from second' 'source=#stdin.TextBlock'
New-ParserCase Q003 'select Sum(Population) over (partition by City order by Population rows between 1 preceding and 2 following) from #A.entities()' 'source=#A.entities','+Window'
New-ParserCase Q004 'select 1 from #A.entities() skip 1 take $limit' '+ParameterReferenceNode','+TakeNode'
New-ParserCase Q005 'select a.Name, n.Value from #A.entities() a cross apply a.Numbers n with ordinality' 'source=#A.entities','+Apply'
New-ParserCase Q006 'select a.Name, b.Name from #A.entities() a inner join #B.entities() b on a.Id = b.Id' 'source=#A.entities','source=#B.entities'
New-ParserCase Q007 'select (select 1 from system.dual()) as Value from #A.entities()' '+ScalarSubqueryNode'
New-ParserCase Q008 'select case when 1 = 1 then case when 2 = 2 then 3 else 4 end else 5 end from system.dual()' '+CaseNode','+IntegerNode'
New-ParserCase Q009 'select Value from values {(Value: array { 1, 2 })} seed' '+ValuesFromNode','+ArrayLiteralNode'
New-ParserCase Q010 'with pairs as (select a.Id as Id from #A.entities() a inner join #B.entities() b on a.Id = b.Id) select RowNumber() over (partition by Id order by Id) as N from pairs' 'source=#A.entities','source=#B.entities','+Window'
New-ParserCase S001 'binary Rec { Count: byte, Copy: (Count + 1), Items: (byte repeat until Items[-1] = 0)[2], Tail: byte }' 'field=Items:System.Byte[][]','+RepeatUntilTypeNode'
New-ParserCase S002 'binary Stream { Chunks: byte[3] repeat until eof }' 'field=Chunks:System.Byte[][]'
New-ParserCase S003 'binary Rec { Items: substream[1] as { Value: byte } exact[2] }' '+SubstreamTypeNode','+InlineSchemaTypeNode'
New-ParserCase S004 'binary Rec { Kind: byte, Body: switch Kind { 1 => First: byte, _ => Raw: byte[2] } }' '+BinarySwitchTypeNode','field=Body:System.Dynamic.ExpandoObject'
New-ParserCase S005 'binary Rec { Body: switch Kind { 1 => First: byte } }' 'diagnostic=MQ4011|26,4,1,27|' 1
New-ParserCase S006 "binary Rec { Kind: byte, Body: switch Kind { 'bad' => First: byte } }" 'diagnostic=MQ4013|45,5,1,46|' 1
New-ParserCase S007 'binary Rec { Kind: byte, Body: switch Kind { 1 => First: byte, 2 => First: byte } }' 'diagnostic=MQ4012|68,5,1,69|' 1
New-ParserCase S008 'binary Rec { A: bits[4], B: bits[12], C: bits[24], D: bits[40] }' 'field=A:System.Byte','field=B:System.UInt16','field=C:System.UInt32','field=D:System.UInt64'
New-ParserCase S009 'binary Rec { Data: substream[4] raw }' 'field=Data:System.Byte[]'
New-ParserCase S010 'binary Entry { Value: byte }; binary Rec { Items: Entry[3] }; select 1 from system.dual()' 'field=Items:System.Object[]','source=#system.dual'
New-ParserCase T001 'text Rec { Content: switch { _ => chars[2] } }' '+TextFieldDefinitionNode','Chars'
New-ParserCase T002 'text Rec { Items: repeat chars[1] until end }' 'System.String[]'
New-ParserCase T003 'text Rec { Items: repeat Entry until end }' 'System.Object[]'
New-ParserCase S011 'binary Stream { Chunks: byte[-1] repeat until eof }' 'diagnostic=MQ4001|29,2,1,30|' 1
New-ParserCase S012 'binary Rec { Kind: short le[2][3], Body: switch Kind { 1 => First: byte } }' 'diagnostic=MQ4013|55,1,1,56|' 1
New-ParserCase S013 'binary Rec { Items: (short le[1][2] repeat until Items[-1] = 0)[3][2] }' 'field=Items:System.Int16[][][][][]'
New-ParserCase N004 'select null + 1b, null + 1ub, null + 1s, null + 1us, null + 1i, null + 1ui, null + 1l, null + 1ul from system.dual()' @(
    'AddNode:System.SByte?', 'AddNode:System.Byte?', 'AddNode:System.Int16?', 'AddNode:System.UInt16?',
    'AddNode:System.Int32?', 'AddNode:System.UInt32?', 'AddNode:System.Int64?', 'AddNode:System.UInt64?'
)
New-ParserCase N005 'select null + 1f from system.dual()' 'diagnostic=MQ1003|7,9,1,8|' 1
New-ParserCase Q011 'select 1 from #A.entities() skip $offset take 2' '+SkipNode','+ParameterReferenceNode'
New-ParserCase Q012 'let limit: int? = null; select $limit from #test.rows()' '+ScriptVariableDeclarationNode','+NullNode'
New-ParserCase Q013 "select x.Value from #inputs.numbers(values: array { (Id: 'todo'), (Pattern: 'FIXME', Id: 'fixme'), }) x" '+RecordLiteralNode','+ArrayLiteralNode','source=#inputs.numbers'
New-ParserCase Q014 'select F(G(1,2),H(3)) as V from system.dual()' '+AccessMethodNode','|F','|G','|H'
New-ParserCase S014 'binary Rec { Kind: byte, Items: switch Kind { 1 => First: byte, _ => Raw: byte[2] } repeat until eof }' 'field=Items:System.Dynamic.ExpandoObject[]','+BinarySwitchTypeNode'
New-ParserCase T004 "text Rec { Items: repeat pattern 'a' until end }" 'field=Items:System.String[]'

$leaves = [ordered]@{
    'byte'='Byte'; 'sbyte'='SByte'; 'short le'='Int16'; 'ushort le'='UInt16'
    'int le'='Int32'; 'uint le'='UInt32'; 'long le'='Int64'; 'ulong le'='UInt64'
    'float le'='Single'; 'double le'='Double'; 'string[1] ascii'='String'; 'Entry'='Object'
}
foreach ($depth in 1,2,3,4,8,16,32,64) {
    $fields = foreach ($leaf in $leaves.Keys) { "F$($leaves[$leaf]): $leaf$('[2]' * $depth)" }
    $expected = foreach ($name in $leaves.Values) { "field=F${name}:System.$name$('[]' * $depth)" }
    New-ParserCase "Deep$depth" "binary Rec { $($fields -join ', ') }" $expected
}
