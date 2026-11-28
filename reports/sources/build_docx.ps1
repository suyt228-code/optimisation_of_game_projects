# Converts a simple markdown-like file into a .docx (no external dependencies).
# Supported: # / ## / ### headings, paragraphs, **bold**, `- ` bullets, ```code```, |tables|, ![caption](image.png), \pagebreak, \toc
param([string]$Source, [string]$Output, [string]$TitleXml = "", [string]$TitleRoot = "", [string]$WorkTitle = "", [string]$Discipline = "", [string]$Logo = "", [string]$Subtitle = "")
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$ErrorActionPreference = "Stop"
$baseDir = Split-Path $Source

function Esc([string]$s) { [Security.SecurityElement]::Escape($s) }
function Runs([string]$text, [string]$rpr = "") {
    $parts = [regex]::Split($text, "(\*\*[^*]+\*\*|``[^``]+``)")
    $sb = New-Object Text.StringBuilder
    foreach ($p in $parts) {
        if ($p -eq "") { continue }
        $noB = $rpr.Replace("<w:b/>", "")
        if ($p.StartsWith("**") -and $p.EndsWith("**")) { [void]$sb.Append("<w:r><w:rPr><w:b/>$noB</w:rPr><w:t xml:space=`"preserve`">$(Esc $p.Substring(2, $p.Length-4))</w:t></w:r>") }
        elseif ($p.StartsWith('`') -and $p.EndsWith('`') -and $p.Length -gt 1) {
            $codeR = ($rpr -replace '<w:sz w:val="\d+"/>', '')
            [void]$sb.Append("<w:r><w:rPr><w:rFonts w:ascii=`"Consolas`" w:hAnsi=`"Consolas`"/>$codeR<w:sz w:val=`"24`"/></w:rPr><w:t xml:space=`"preserve`">$(Esc $p.Substring(1, $p.Length-2))</w:t></w:r>") }
        else { [void]$sb.Append("<w:r><w:rPr>$rpr</w:rPr><w:t xml:space=`"preserve`">$(Esc $p)</w:t></w:r>") }
    }
    $sb.ToString()
}
function Para([string]$text, [string]$style = "", [string]$extraPpr = "", [string]$rpr = "") {
    $ps = if ($style) { "<w:pStyle w:val=`"$style`"/>" } else { "" }
    "<w:p><w:pPr>$ps$extraPpr</w:pPr>$(Runs $text $rpr)</w:p>"
}

$lines = [IO.File]::ReadAllLines($Source, [Text.Encoding]::UTF8)
$body = New-Object Text.StringBuilder
$images = @(); $imgId = 100; $figNo = 0; $tblNo = 0
$i = 0
while ($i -lt $lines.Count) {
    $l = $lines[$i]
    if ($l -match '^```') {
        $i++
        while ($i -lt $lines.Count -and $lines[$i] -notmatch '^```') {
            $t = $lines[$i]
            [void]$body.Append("<w:p><w:pPr><w:pStyle w:val=`"Code`"/></w:pPr><w:r><w:t xml:space=`"preserve`">$(Esc $t)</w:t></w:r></w:p>")
            $i++
        }
        $i++; continue
    }
    if ($l -match '^\\pagebreak') { [void]$body.Append('<w:p><w:r><w:br w:type="page"/></w:r></w:p>'); $i++; continue }
    if ($l -match '^\\toc') {
        [void]$body.Append('<w:p><w:pPr><w:pStyle w:val="TOCHeading"/></w:pPr><w:r><w:t>СОДЕРЖАНИЕ</w:t></w:r></w:p>')
        [void]$body.Append('<w:p><w:r><w:fldChar w:fldCharType="begin" w:dirty="true"/></w:r><w:r><w:instrText xml:space="preserve"> TOC \o "1-2" \h \z \u </w:instrText></w:r><w:r><w:fldChar w:fldCharType="separate"/></w:r><w:r><w:t>Обновите поле (F9), чтобы построить оглавление.</w:t></w:r><w:r><w:fldChar w:fldCharType="end"/></w:r></w:p>')
        $i++; continue
    }
    if ($l -match '^\\center (.*)$') { [void]$body.Append((Para $matches[1] "" '<w:ind w:firstLine="0"/><w:jc w:val="center"/>')); $i++; continue }
    if ($l -match '^\\right (.*)$') { [void]$body.Append((Para $matches[1] "" '<w:ind w:firstLine="0"/><w:jc w:val="right"/>')); $i++; continue }
    if ($l -match '^\\centerbold (.*)$') { [void]$body.Append((Para $matches[1] "" '<w:ind w:firstLine="0"/><w:jc w:val="center"/>' '<w:b/>')); $i++; continue }
    if ($l -match '^# (.*)$') { [void]$body.Append((Para $matches[1] "Heading1")); $i++; continue }
    if ($l -match '^## (.*)$') { [void]$body.Append((Para $matches[1] "Heading2")); $i++; continue }
    if ($l -match '^### (.*)$') { [void]$body.Append((Para $matches[1] "Heading3")); $i++; continue }
    if ($l -match '^!\[(.*)\]\((.*)\)$') {
        $cap = $matches[1]; $path = Join-Path $baseDir $matches[2]
        if (-not (Test-Path $path)) { [void]$body.Append((Para "[нет изображения: $($matches[2])]")); $i++; continue }
        $imgId++; $figNo++
        $img = [Drawing.Image]::FromFile($path); $wpx = $img.Width; $hpx = $img.Height; $img.Dispose()
        $maxW = 6100000; $cx = [long]($wpx * 9525); $cy = [long]($hpx * 9525)
        if ($cx -gt $maxW) { $cy = [long]($cy * $maxW / $cx); $cx = $maxW }
        $images += @{ Id = "rIdImg$imgId"; Path = $path; Name = "image$imgId.png" }
        [void]$body.Append("<w:p><w:pPr><w:keepNext/><w:ind w:firstLine=`"0`"/><w:jc w:val=`"center`"/></w:pPr><w:r><w:drawing><wp:inline distT=`"0`" distB=`"0`" distL=`"0`" distR=`"0`"><wp:extent cx=`"$cx`" cy=`"$cy`"/><wp:docPr id=`"$imgId`" name=`"Picture $imgId`"/><a:graphic xmlns:a=`"http://schemas.openxmlformats.org/drawingml/2006/main`"><a:graphicData uri=`"http://schemas.openxmlformats.org/drawingml/2006/picture`"><pic:pic xmlns:pic=`"http://schemas.openxmlformats.org/drawingml/2006/picture`"><pic:nvPicPr><pic:cNvPr id=`"$imgId`" name=`"image$imgId.png`"/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip r:embed=`"rIdImg$imgId`"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x=`"0`" y=`"0`"/><a:ext cx=`"$cx`" cy=`"$cy`"/></a:xfrm><a:prstGeom prst=`"rect`"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>")
        [void]$body.Append((Para "Рисунок $figNo – $cap" "Caption"))
        $i++; continue
    }
    if ($l -match '^Таблица: (.*)$') { $tblNo++; [void]$body.Append((Para "Таблица $tblNo – $($matches[1])" "TableCaption")); $i++; continue }
    if ($l -match '^\|') {
        $rows = @()
        while ($i -lt $lines.Count -and $lines[$i] -match '^\|') {
            if ($lines[$i] -notmatch '^\|[\s\-:|]+\|$') { $rows += , ($lines[$i].Trim().Trim('|') -split '\|' | % { $_.Trim() }) }
            $i++
        }
        $ncol = $rows[0].Count
        [void]$body.Append('<w:tbl><w:tblPr><w:tblStyle w:val="TableGrid"/><w:tblW w:w="5000" w:type="pct"/><w:tblBorders><w:top w:val="single" w:sz="4"/><w:left w:val="single" w:sz="4"/><w:bottom w:val="single" w:sz="4"/><w:right w:val="single" w:sz="4"/><w:insideH w:val="single" w:sz="4"/><w:insideV w:val="single" w:sz="4"/></w:tblBorders></w:tblPr><w:tblGrid>')
        for ($c = 0; $c -lt $ncol; $c++) { [void]$body.Append("<w:gridCol w:w=`"$([int](9500/$ncol))`"/>") }
        [void]$body.Append('</w:tblGrid>')
        for ($r = 0; $r -lt $rows.Count; $r++) {
            [void]$body.Append('<w:tr>')
            foreach ($cell in $rows[$r]) {
                $shade = if ($r -eq 0) { '<w:shd w:val="clear" w:color="auto" w:fill="D9E2F3"/>' } else { '' }
                $rpr = if ($r -eq 0) { '<w:b/><w:sz w:val="22"/>' } else { '<w:sz w:val="22"/>' }
                [void]$body.Append("<w:tc><w:tcPr>$shade</w:tcPr>$(Para $cell 'TableText' '' $rpr)</w:tc>")
            }
            [void]$body.Append('</w:tr>')
        }
        [void]$body.Append('</w:tbl>'); [void]$body.Append('<w:p><w:pPr><w:spacing w:after="0"/></w:pPr></w:p>')
        continue
    }
    if ($l -match '^- (.*)$') { [void]$body.Append((Para ("– " + $matches[1]) "ListText")); $i++; continue }
    if ($l -match '^\d+\. ') { [void]$body.Append((Para $l "ListText")); $i++; continue }
    if ($l.Trim() -eq "") { $i++; continue }
    [void]$body.Append((Para $l)); $i++
}

$sect = '<w:sectPr><w:footerReference w:type="default" r:id="rIdFooter"/><w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:top="1134" w:right="567" w:bottom="709" w:left="1701" w:header="709" w:footer="709" w:gutter="0"/><w:titlePg/></w:sectPr>'
$ns = 'xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture"'
$rootTag = "<w:document $ns>"
$titleBody = ""
if ($TitleXml) {
    # Title page copied verbatim from the student's template; every paragraph gets the template's Normal (TitleNormal) style
    $titleBody = [IO.File]::ReadAllText($TitleXml, [Text.Encoding]::UTF8)
    $titleBody = [regex]::Replace($titleBody, '<w:pPr>', '<w:pPr><w:pStyle w:val="TitleNormal"/>')
    $titleBody = [regex]::Replace($titleBody, '(<w:p(?: [^>]*)?>)(?!<w:pPr>)', '$1<w:pPr><w:pStyle w:val="TitleNormal"/></w:pPr>')
    $titleBody = $titleBody.Replace('r:embed="rId7"', 'r:embed="rIdLogo"')
    if ($Subtitle) {
        $sub = "<w:p><w:pPr><w:pStyle w:val=`"TitleNormal`"/><w:spacing w:before=`"120`"/><w:jc w:val=`"center`"/></w:pPr><w:r><w:rPr><w:b/><w:sz w:val=`"28`"/><w:szCs w:val=`"28`"/></w:rPr><w:t>$(Esc $Subtitle)</w:t></w:r></w:p>"
        $titleBody = $titleBody.Replace('Лабораторная работа № 9</w:t></w:r></w:p>', 'Лабораторная работа № 9</w:t></w:r></w:p>' + $sub)
    }
    if ($WorkTitle) { $titleBody = $titleBody.Replace('Лабораторная работа № 9', (Esc $WorkTitle)) }
    if ($Discipline) { $titleBody = $titleBody.Replace('Программирование для мобильных устройств 2026', (Esc $Discipline)) }
    if ($TitleRoot) { $rootTag = [IO.File]::ReadAllText($TitleRoot, [Text.Encoding]::UTF8) }
}
$document = "<?xml version=`"1.0`" encoding=`"UTF-8`" standalone=`"yes`"?>$rootTag<w:body>$titleBody$($body.ToString())$sect</w:body></w:document>"

$styles = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
<w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman" w:eastAsia="Times New Roman"/><w:sz w:val="28"/><w:szCs w:val="28"/><w:lang w:val="ru-RU"/></w:rPr></w:rPrDefault>
<w:pPrDefault><w:pPr><w:spacing w:after="0" w:line="360" w:lineRule="auto"/><w:ind w:firstLine="709"/><w:jc w:val="both"/></w:pPr></w:pPrDefault></w:docDefaults>
<w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/></w:style>
<w:style w:type="paragraph" w:customStyle="1" w:styleId="TitleNormal"><w:name w:val="Title Page Normal"/><w:pPr><w:spacing w:after="0" w:line="240" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="left"/></w:pPr><w:rPr><w:sz w:val="24"/><w:szCs w:val="24"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="Heading1"><w:name w:val="heading 1"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/><w:pPr><w:keepNext/><w:pageBreakBefore/><w:spacing w:before="0" w:after="240"/><w:ind w:firstLine="0"/><w:jc w:val="center"/><w:outlineLvl w:val="0"/></w:pPr><w:rPr><w:b/><w:caps/><w:sz w:val="32"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="Heading2"><w:name w:val="heading 2"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/><w:pPr><w:keepNext/><w:spacing w:before="240" w:after="120"/><w:outlineLvl w:val="1"/></w:pPr><w:rPr><w:b/><w:sz w:val="28"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="Heading3"><w:name w:val="heading 3"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/><w:pPr><w:keepNext/><w:spacing w:before="120" w:after="60"/><w:outlineLvl w:val="2"/></w:pPr><w:rPr><w:b/><w:i/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="TOCHeading"><w:name w:val="TOC Heading"/><w:basedOn w:val="Normal"/><w:pPr><w:ind w:firstLine="0"/><w:jc w:val="center"/><w:spacing w:after="240"/></w:pPr><w:rPr><w:b/><w:sz w:val="32"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="Caption"><w:name w:val="caption"/><w:basedOn w:val="Normal"/><w:pPr><w:spacing w:before="60" w:after="200"/><w:ind w:firstLine="0"/><w:jc w:val="center"/></w:pPr><w:rPr><w:sz w:val="24"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="TableCaption"><w:name w:val="Table Caption"/><w:basedOn w:val="Normal"/><w:pPr><w:keepNext/><w:spacing w:before="120" w:after="60"/><w:ind w:firstLine="0"/><w:jc w:val="left"/></w:pPr><w:rPr><w:sz w:val="26"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="TableText"><w:name w:val="Table Text"/><w:basedOn w:val="Normal"/><w:pPr><w:spacing w:line="240" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="left"/></w:pPr></w:style>
<w:style w:type="paragraph" w:styleId="ListText"><w:name w:val="List Text"/><w:basedOn w:val="Normal"/><w:pPr><w:ind w:left="709" w:firstLine="0"/></w:pPr></w:style>
<w:style w:type="paragraph" w:styleId="Code"><w:name w:val="Code"/><w:basedOn w:val="Normal"/><w:pPr><w:shd w:val="clear" w:color="auto" w:fill="F2F2F2"/><w:spacing w:line="240" w:lineRule="auto"/><w:ind w:left="284" w:firstLine="0"/><w:jc w:val="left"/></w:pPr><w:rPr><w:rFonts w:ascii="Consolas" w:hAnsi="Consolas" w:cs="Consolas"/><w:sz w:val="18"/><w:lang w:val="en-US"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="TOC1"><w:name w:val="toc 1"/><w:basedOn w:val="Normal"/><w:pPr><w:ind w:firstLine="0"/></w:pPr></w:style>
<w:style w:type="paragraph" w:styleId="TOC2"><w:name w:val="toc 2"/><w:basedOn w:val="Normal"/><w:pPr><w:ind w:left="284" w:firstLine="0"/></w:pPr></w:style>
<w:style w:type="table" w:styleId="TableGrid"><w:name w:val="Table Grid"/><w:tblPr><w:tblCellMar><w:left w:w="80" w:type="dxa"/><w:right w:w="80" w:type="dxa"/></w:tblCellMar></w:tblPr></w:style>
</w:styles>
'@
$footer = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:ftr xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:p><w:pPr><w:ind w:firstLine="0"/><w:jc w:val="center"/></w:pPr><w:r><w:fldChar w:fldCharType="begin"/></w:r><w:r><w:instrText>PAGE</w:instrText></w:r><w:r><w:fldChar w:fldCharType="separate"/></w:r><w:r><w:t>1</w:t></w:r><w:r><w:fldChar w:fldCharType="end"/></w:r></w:p></w:ftr>'
$settings = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:settings xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:updateFields w:val="true"/><w:defaultTabStop w:val="709"/></w:settings>'
$ct = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Default Extension="png" ContentType="image/png"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/><Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/><Override PartName="/word/settings.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml"/><Override PartName="/word/footer1.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml"/></Types>'
$rels = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>'
$drels = New-Object Text.StringBuilder '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rIdStyles" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/><Relationship Id="rIdSettings" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/settings" Target="settings.xml"/><Relationship Id="rIdFooter" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer" Target="footer1.xml"/>'
foreach ($im in $images) { [void]$drels.Append("<Relationship Id=`"$($im.Id)`" Type=`"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image`" Target=`"media/$($im.Name)`"/>") }
if ($Logo) { [void]$drels.Append("<Relationship Id=`"rIdLogo`" Type=`"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image`" Target=`"media/logo.png`"/>") }
[void]$drels.Append('</Relationships>')

if (Test-Path $Output) { Remove-Item $Output }
$zip = [IO.Compression.ZipFile]::Open($Output, "Create")
$utf8 = New-Object Text.UTF8Encoding $false
function AddText($name, $text) { $e = $zip.CreateEntry($name); $s = $e.Open(); $b = $utf8.GetBytes($text); $s.Write($b, 0, $b.Length); $s.Close() }
AddText "[Content_Types].xml" $ct; AddText "_rels/.rels" $rels; AddText "word/document.xml" $document
AddText "word/styles.xml" $styles; AddText "word/settings.xml" $settings; AddText "word/footer1.xml" $footer
AddText "word/_rels/document.xml.rels" $drels.ToString()
foreach ($im in $images) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $im.Path, "word/media/$($im.Name)") }
if ($Logo) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $Logo, "word/media/logo.png") }
$zip.Dispose()
"built $Output ($figNo figures, $tblNo tables)"
