# Builds the defence presentation from slides.ps1 using the course template (coursework.pptx):
# its master, layout, theme and embedded Manrope/Inter fonts are reused, the template slides are replaced.
param([string]$Template, [string]$SlidesScript, [string]$Output)
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$ErrorActionPreference = "Stop"
$baseDir = Split-Path $SlidesScript
. $SlidesScript        # defines $Slides

function Esc([string]$s) { [Security.SecurityElement]::Escape($s) }
$script:id = 10
function NextId { $script:id++; return $script:id }

function TextBox($x, $y, $w, $h, $paras, [string]$anchor = "t", [string]$wrap = "square") {
    # $paras: array of @{ t = "text"; sz = 1800; b = $true; color = "000000"; bullet = $false; algn = "l" }
    $i = NextId
    $ps = ""
    foreach ($p in $paras) {
        $sz = if ($p.sz) { $p.sz } else { 1600 }
        $col = if ($p.color) { $p.color } else { "333333" }
        $b = if ($p.b) { ' b="1"' } else { "" }
        $algn = if ($p.algn) { $p.algn } else { "l" }
        $bul = if ($p.bullet) { '<a:buFont typeface="Arial"/><a:buChar char="•"/>' } else { '<a:buNone/>' }
        $ind = if ($p.bullet) { ' marL="285750" indent="-285750"' } else { "" }
        $ps += "<a:p><a:pPr algn=`"$algn`"$ind><a:lnSpc><a:spcPct val=`"115000`"/></a:lnSpc><a:spcAft><a:spcPts val=`"600`"/></a:spcAft>$bul</a:pPr><a:r><a:rPr lang=`"ru-RU`" sz=`"$sz`"$b noProof=`"1`"><a:solidFill><a:srgbClr val=`"$col`"/></a:solidFill><a:latin typeface=`"Manrope`"/><a:ea typeface=`"Manrope`"/><a:cs typeface=`"Manrope`"/></a:rPr><a:t>$(Esc $p.t)</a:t></a:r></a:p>"
    }
    "<p:sp><p:nvSpPr><p:cNvPr id=`"$i`" name=`"tb$i`"/><p:cNvSpPr txBox=`"1`"/><p:nvPr/></p:nvSpPr><p:spPr><a:xfrm><a:off x=`"$x`" y=`"$y`"/><a:ext cx=`"$w`" cy=`"$h`"/></a:xfrm><a:prstGeom prst=`"rect`"><a:avLst/></a:prstGeom><a:noFill/><a:ln><a:noFill/></a:ln></p:spPr><p:txBody><a:bodyPr lIns=`"0`" rIns=`"0`" tIns=`"0`" bIns=`"0`" wrap=`"$wrap`" rtlCol=`"0`" anchor=`"$anchor`"><a:normAutofit/></a:bodyPr><a:lstStyle/>$ps</p:txBody></p:sp>"
}
function Rect($x, $y, $w, $h, [string]$fill, [string]$line = "") {
    $i = NextId
    $ln = if ($line) { "<a:ln w=`"12700`"><a:solidFill><a:srgbClr val=`"$line`"/></a:solidFill></a:ln>" } else { "<a:ln><a:noFill/></a:ln>" }
    "<p:sp><p:nvSpPr><p:cNvPr id=`"$i`" name=`"r$i`"/><p:cNvSpPr/><p:nvPr/></p:nvSpPr><p:spPr><a:xfrm><a:off x=`"$x`" y=`"$y`"/><a:ext cx=`"$w`" cy=`"$h`"/></a:xfrm><a:prstGeom prst=`"rect`"><a:avLst/></a:prstGeom><a:solidFill><a:srgbClr val=`"$fill`"/></a:solidFill>$ln</p:spPr></p:sp>"
}
function Picture($rid, $x, $y, $maxW, $maxH, $path) {
    $img = [Drawing.Image]::FromFile($path); $iw = $img.Width; $ih = $img.Height; $img.Dispose()
    $w = $maxW; $h = [long]($maxW * $ih / $iw)
    if ($h -gt $maxH) { $h = $maxH; $w = [long]($maxH * $iw / $ih) }
    $i = NextId
    "<p:pic><p:nvPicPr><p:cNvPr id=`"$i`" name=`"pic$i`"/><p:cNvPicPr><a:picLocks noChangeAspect=`"1`"/></p:cNvPicPr><p:nvPr/></p:nvPicPr><p:blipFill><a:blip r:embed=`"$rid`"/><a:stretch><a:fillRect/></a:stretch></p:blipFill><p:spPr><a:xfrm><a:off x=`"$x`" y=`"$y`"/><a:ext cx=`"$w`" cy=`"$h`"/></a:xfrm><a:prstGeom prst=`"rect`"><a:avLst/></a:prstGeom></p:spPr></p:pic>"
}
function Header($kicker, $title, $num) {
    (TextBox 762000 429260 3556000 203200 @(@{ t = "МОСКОВСКИЙ ПОЛИТЕХ"; sz = 1050; b = $true; color = "333333" }) "ctr" "none") +
    (TextBox 762000 812800 7620000 203200 @(@{ t = $kicker; sz = 1100; b = $true; color = "E61E46" }) "t" "none") +
    (Rect 762000 1143000 76200 431800 "E61E46") +
    (TextBox 990600 1092200 10541000 622300 @(@{ t = $title; sz = 2600; b = $true; color = "000000" }) "ctr") +
    (TextBox 10922000 6223000 508000 254000 @(@{ t = ("{0:D2}" -f $num); sz = 1100; b = $true; color = "999999"; algn = "r" }) "t" "none")
}

$slidesXml = @(); $slideRels = @(); $media = @(); $n = 0
foreach ($s in $Slides) {
    $n++; $script:id = 10; $rels = @('<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideLayout" Target="../slideLayouts/slideLayout1.xml"/>')
    $body = ""
    if ($s.type -eq "title") {
        $body += (Rect 762000 508000 10668000 25400 "000000") + (Rect 762000 6324600 10668000 25400 "000000")
        $body += TextBox 762000 2286000 9000000 254000 @(@{ t = $s.kicker; sz = 1100; b = $true; color = "E61E46" }) "t" "none"
        $body += TextBox 762000 2667000 10000000 1600000 @(@{ t = $s.title; sz = 3600; b = $true; color = "000000" })
        $body += Rect 762000 4419600 711200 63500 "E61E46"
        $lines = @(); foreach ($l in $s.lines) { $lines += @{ t = $l; sz = 1600; color = "666666" } }
        $body += TextBox 762000 4673600 10000000 1400000 $lines
    }
    else {
        $body += Header $s.kicker $s.title $n
        $textW = if ($s.image) { 5300000 } else { 10541000 }
        $y = 1900000
        if ($s.stats) {
            $cw = [long](10541000 / $s.stats.Count) - 152400; $x = 990600
            foreach ($st in $s.stats) {
                $body += Rect $x $y $cw 1150000 "F5F5F5"
                $body += Rect $x $y 50800 1150000 "E61E46"
                $body += TextBox ($x + 203200) ($y + 120000) ($cw - 304800) 560000 @(@{ t = $st.v; sz = 2800; b = $true; color = "000000" })
                $body += TextBox ($x + 203200) ($y + 700000) ($cw - 304800) 400000 @(@{ t = $st.l; sz = 1100; color = "666666" })
                $x += $cw + 152400
            }
            $y += 1350000
        }
        if ($s.bullets) {
            $ps = @(); foreach ($b in $s.bullets) { $ps += @{ t = $b; sz = $(if ($s.sz) { $s.sz } else { 1500 }); bullet = $true; color = "222222" } }
            $body += TextBox 990600 $y $textW (6100000 - $y) $ps
        }
        if ($s.image) {
            $media += @{ path = (Join-Path $baseDir $s.image); name = "s$n.png" }
            $rels += "<Relationship Id=`"rIdImg`" Type=`"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image`" Target=`"../media/s$n.png`"/>"
            $imgX = if ($s.bullets) { 6500000 } else { 990600 }
            $imgW = if ($s.bullets) { 4960000 } else { 10541000 }
            $body += Picture "rIdImg" $imgX $y $imgW (6100000 - $y) (Join-Path $baseDir $s.image)
        }
    }
    $slidesXml += "<?xml version=`"1.0`" encoding=`"UTF-8`" standalone=`"yes`"?><p:sld xmlns:a=`"http://schemas.openxmlformats.org/drawingml/2006/main`" xmlns:r=`"http://schemas.openxmlformats.org/officeDocument/2006/relationships`" xmlns:p=`"http://schemas.openxmlformats.org/presentationml/2006/main`"><p:cSld><p:bg><p:bgPr><a:solidFill><a:srgbClr val=`"FFFFFF`"/></a:solidFill><a:effectLst/></p:bgPr></p:bg><p:spTree><p:nvGrpSpPr><p:cNvPr id=`"1`" name=`"`"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr><a:xfrm><a:off x=`"0`" y=`"0`"/><a:ext cx=`"0`" cy=`"0`"/><a:chOff x=`"0`" y=`"0`"/><a:chExt cx=`"0`" cy=`"0`"/></a:xfrm></p:grpSpPr>$body</p:spTree></p:cSld><p:clrMapOvr><a:masterClrMapping/></p:clrMapOvr></p:sld>"
    $slideRels += "<?xml version=`"1.0`" encoding=`"UTF-8`" standalone=`"yes`"?><Relationships xmlns=`"http://schemas.openxmlformats.org/package/2006/relationships`">$($rels -join '')</Relationships>"
}

# ---- assemble: copy template parts except its slides, write ours
if (Test-Path $Output) { Remove-Item $Output }
$src = [IO.Compression.ZipFile]::OpenRead($Template)
$dst = [IO.Compression.ZipFile]::Open($Output, "Create")
$utf8 = New-Object Text.UTF8Encoding $false
function Put($name, $text) { $e = $dst.CreateEntry($name); $st = $e.Open(); $b = $utf8.GetBytes($text); $st.Write($b, 0, $b.Length); $st.Close() }
function ReadEntry($name) { $r = New-Object IO.StreamReader($src.GetEntry($name).Open()); $t = $r.ReadToEnd(); $r.Close(); $t }

foreach ($e in $src.Entries) {
    $f = $e.FullName
    if ($f -match '^ppt/slides/' -or $f -in @('ppt/presentation.xml', 'ppt/_rels/presentation.xml.rels', '[Content_Types].xml')) { continue }
    $ne = $dst.CreateEntry($f); $in = $e.Open(); $out = $ne.Open(); $in.CopyTo($out); $in.Close(); $out.Close()
}
$pres = ReadEntry 'ppt/presentation.xml'
$ids = ""; for ($i = 1; $i -le $n; $i++) { $ids += "<p:sldId id=`"$(255 + $i)`" r:id=`"rIdS$i`"/>" }
$pres = [regex]::Replace($pres, '<p:sldIdLst>.*?</p:sldIdLst>', "<p:sldIdLst>$ids</p:sldIdLst>")
Put 'ppt/presentation.xml' $pres
$prels = ReadEntry 'ppt/_rels/presentation.xml.rels'
$prels = [regex]::Replace($prels, '<Relationship Id="rId\d+" Type="[^"]+/slide" Target="slides/slide\d+\.xml"/>', '')
$add = ""; for ($i = 1; $i -le $n; $i++) { $add += "<Relationship Id=`"rIdS$i`" Type=`"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slide`" Target=`"slides/slide$i.xml`"/>" }
Put 'ppt/_rels/presentation.xml.rels' ($prels.Replace('</Relationships>', "$add</Relationships>"))
$ct = ReadEntry '[Content_Types].xml'
$ct = [regex]::Replace($ct, '<Override PartName="/ppt/slides/slide\d+\.xml"[^>]*/>', '')
$ov = ""; for ($i = 1; $i -le $n; $i++) { $ov += "<Override PartName=`"/ppt/slides/slide$i.xml`" ContentType=`"application/vnd.openxmlformats-officedocument.presentationml.slide+xml`"/>" }
Put '[Content_Types].xml' ($ct.Replace('</Types>', "$ov</Types>"))
for ($i = 1; $i -le $n; $i++) { Put "ppt/slides/slide$i.xml" $slidesXml[$i - 1]; Put "ppt/slides/_rels/slide$i.xml.rels" $slideRels[$i - 1] }
foreach ($m in $media) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($dst, $m.path, "ppt/media/$($m.name)") }
$dst.Dispose(); $src.Dispose()
"built $Output ($n slides)"
