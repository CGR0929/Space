# 한글 문구를 굴림 도트 글꼴로 찍어 0/1 텍스트(hangul.txt)로 저장. 문구를 바꿨을 때만 다시 실행.
param([string]$In, [string]$Out)
Add-Type -AssemblyName System.Drawing
$lines = [IO.File]::ReadAllLines($In, [Text.Encoding]::UTF8)
$sb = New-Object Text.StringBuilder
foreach ($line in $lines) {
    if (-not $line.Trim()) { continue }
    $parts = $line.Split('|'); $key = $parts[0]; $px = [int]$parts[1]; $text = $parts[2]
    $font = New-Object Drawing.Font 'Gulim', $px, ([Drawing.FontStyle]::Regular), ([Drawing.GraphicsUnit]::Pixel)
    $bmp = New-Object Drawing.Bitmap 700, 40
    $g = [Drawing.Graphics]::FromImage($bmp); $g.Clear([Drawing.Color]::Black)
    $g.TextRenderingHint = 'SingleBitPerPixelGridFit'
    $fmt = New-Object Drawing.StringFormat ([Drawing.StringFormat]::GenericTypographic); $fmt.FormatFlags = $fmt.FormatFlags -bor 'MeasureTrailingSpaces'
    $g.DrawString($text, $font, [Drawing.Brushes]::White, [single]4, [single]4, $fmt)
    $x0 = 700; $x1 = 0; $y0 = 40; $y1 = 0
    for ($y = 0; $y -lt 40; $y++) { for ($x = 0; $x -lt 700; $x++) { if ($bmp.GetPixel($x, $y).R -gt 127) { if ($x -lt $x0) { $x0 = $x }; if ($x -gt $x1) { $x1 = $x }; if ($y -lt $y0) { $y0 = $y }; if ($y -gt $y1) { $y1 = $y } } } }
    [void]$sb.AppendLine("@$key")
    for ($y = $y0; $y -le $y1; $y++) { $r = New-Object Text.StringBuilder; for ($x = $x0; $x -le $x1; $x++) { [void]$r.Append($(if ($bmp.GetPixel($x, $y).R -gt 127) { '#' } else { '.' })) }; [void]$sb.AppendLine($r.ToString()) }
    $g.Dispose(); $bmp.Dispose()
}
[IO.File]::WriteAllText($Out, $sb.ToString(), (New-Object Text.UTF8Encoding $false))
