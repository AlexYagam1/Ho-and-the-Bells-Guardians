param([Parameter(Mandatory=$true)][string]$Root)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$Root = [IO.Path]::GetFullPath($Root)
$preview = Join-Path $Root 'Previas'
$paletteNames = @('01_Ardosia','02_Petroleo','03_Laranja','04_Branco','05_Alien')
$labels = @('Cinza azul-ardosia','Cinza azul profundo','Laranja','Branco','Verde alien')
$models = @('CaudaFina','CaudaGrossa','Gordo','CaudaReta')

function New-Sheet([string]$Name, [array]$Cells, [int]$Columns, [int]$Size = 300) {
    $rows = [int][Math]::Ceiling($Cells.Count / [double]$Columns)
    $bitmap = [Drawing.Bitmap]::new($Columns * $Size, $rows * ($Size + 32))
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.Clear([Drawing.Color]::FromArgb(237,242,246))
    $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $font = [Drawing.Font]::new('Segoe UI', 11)
    $brush = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(35,53,70))
    try {
        for ($i = 0; $i -lt $Cells.Count; $i++) {
            $cell = $Cells[$i]
            $image = [Drawing.Image]::FromFile((Join-Path $preview $cell.File))
            $x = ($i % $Columns) * $Size
            $y = [Math]::Floor($i / $Columns) * ($Size + 32)
            try { $graphics.DrawImage($image, [int]$x, [int]$y, $Size, $Size) }
            finally { $image.Dispose() }
            $graphics.DrawString($cell.Label, $font, $brush, [single]($x + 12), [single]($y + $Size + 3))
        }
        $bitmap.Save((Join-Path $Root $Name), [Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $font.Dispose(); $brush.Dispose(); $graphics.Dispose(); $bitmap.Dispose()
    }
}

$cells = @()
foreach ($equipment in @('Mochila','Agulha')) {
    for ($i = 0; $i -lt 5; $i++) {
        $cells += @{File="${equipment}_CaudaFina_$($paletteNames[$i])_Front.png"; Label="$equipment - $($labels[$i])"}
    }
}
New-Sheet 'Paletas.png' $cells 5
foreach ($equipment in @('Mochila','Agulha')) {
    $cells = @()
    foreach ($model in $models) {
        for ($i = 0; $i -lt 5; $i++) {
            $cells += @{File="${equipment}_${model}_$($paletteNames[$i])_Front.png"; Label="$model - $($labels[$i])"}
        }
    }
    New-Sheet "Modelos_${equipment}.png" $cells 5 230
    $cells = @()
    foreach ($view in @('Front','Side','Back')) {
        for ($i = 0; $i -lt 5; $i++) {
            $file = if ($view -eq 'Front') { "${equipment}_CaudaFina_$($paletteNames[$i])_Front.png" }
                    else { "${equipment}_$($paletteNames[$i])_${view}.png" }
            $cells += @{File=$file; Label="$($labels[$i]) - $view"}
        }
    }
    New-Sheet "Vistas_${equipment}.png" $cells 5 260
}
$cells = @()
foreach ($equipment in @('Mochila','Agulha')) {
    Get-ChildItem -LiteralPath $preview -Filter "${equipment}_Anim_*.png" | Sort-Object Name | ForEach-Object {
        $cells += @{File=$_.Name; Label=$_.BaseName.Replace('_Anim_', ' - ')}
    }
}
if ($cells.Count) { New-Sheet 'Animacoes.png' $cells 7 220 }
$cells = @()
foreach ($view in @('Front','Back')) {
    foreach ($model in $models) {
        $file = "UV_${model}_${view}.png"
        if (Test-Path -LiteralPath (Join-Path $preview $file)) { $cells += @{File=$file; Label="$model - $view"} }
    }
}
if ($cells.Count) { New-Sheet 'Conferencia_UV.png' $cells 4 260 }
