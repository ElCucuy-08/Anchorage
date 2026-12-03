Add-Type -AssemblyName System.Drawing

$rows = Import-Csv (Join-Path $PSScriptRoot '..\..\PrisonObjects.csv') -Delimiter ';' |
    Where-Object { $_.collider -eq 'box' } |
    ForEach-Object {
        [pscustomobject]@{
            Name = $_.name
            MinX = [double]$_.minx; MaxX = [double]$_.maxx
            MinY = [double]$_.miny; MaxY = [double]$_.maxy
            MinZ = [double]$_.minz; MaxZ = [double]$_.maxz
        }
    }

function Draw-Plan($rows, $yMin, $yMax, $file, $scale) {
    $sel = $rows | Where-Object { (($_.MinY + $_.MaxY) / 2) -ge $yMin -and (($_.MinY + $_.MaxY) / 2) -lt $yMax }
    $minX = ($rows | Measure-Object MinX -Minimum).Minimum - 1
    $maxX = ($rows | Measure-Object MaxX -Maximum).Maximum + 1
    $minZ = ($rows | Measure-Object MinZ -Minimum).Minimum - 1
    $maxZ = ($rows | Measure-Object MaxZ -Maximum).Maximum + 1
    $w = [int](($maxX - $minX) * $scale) + 40
    $h = [int](($maxZ - $minZ) * $scale) + 40
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::White)
    $g.SmoothingMode = 'AntiAlias'
    $font = New-Object System.Drawing.Font('Consolas', 7)
    $brushWall = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(70, 40, 40, 40))
    $brushFloor = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(90, 120, 170, 220))
    $penEdge = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(160, 0, 0, 0), 0.5)
    $penGrid = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(40, 0, 0, 0), 0.5)
    # grid every 2m
    for ($x = [math]::Floor($minX / 2) * 2; $x -le $maxX; $x += 2) {
        $px = ($x - $minX) * $scale + 20
        $g.DrawLine($penGrid, $px, 20, $px, $h - 20)
        if ($x % 10 -eq 0) { $g.DrawString("$x", $font, [System.Drawing.Brushes]::Gray, $px - 8, 2) }
    }
    for ($z = [math]::Floor($minZ / 2) * 2; $z -le $maxZ; $z += 2) {
        $pz = ($z - $minZ) * $scale + 20
        $g.DrawLine($penGrid, 20, $pz, $w - 20, $pz)
        if ($z % 10 -eq 0) { $g.DrawString("$z", $font, [System.Drawing.Brushes]::Gray, 2, $pz - 6) }
    }
    foreach ($r in $sel) {
        $x1 = ($r.MinX - $minX) * $scale + 20
        $x2 = ($r.MaxX - $minX) * $scale + 20
        $z1 = ($r.MinZ - $minZ) * $scale + 20
        $z2 = ($r.MaxZ - $minZ) * $scale + 20
        $ww = [math]::Max(1, $x2 - $x1)
        $hh = [math]::Max(1, $z2 - $z1)
        $isWall = ($r.MaxY - $r.MinY) -gt 1.0
        if ($isWall) {
            $g.FillRectangle($brushWall, $x1, $z1, $ww, $hh)
        } else {
            $g.FillRectangle($brushFloor, $x1, $z1, $ww, $hh)
        }
        $g.DrawRectangle($penEdge, $x1, $z1, $ww, $hh)
    }
    $g.DrawString("PLAN y=$yMin..$yMax  X right, Z down  scale=${scale}px/m", $font, [System.Drawing.Brushes]::Black, 20, $h - 16)
    $bmp.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    Write-Output "$file  boxes=$($sel.Count)  ${w}x${h}"
}

function Draw-Side($rows, $file, $scale) {
    $minX = ($rows | Measure-Object MinX -Minimum).Minimum - 1
    $maxX = ($rows | Measure-Object MaxX -Maximum).Maximum + 1
    $minY = ($rows | Measure-Object MinY -Minimum).Minimum - 1
    $maxY = ($rows | Measure-Object MaxY -Maximum).Maximum + 1
    $w = [int](($maxX - $minX) * $scale) + 40
    $h = [int](($maxY - $minY) * $scale) + 40
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::White)
    $font = New-Object System.Drawing.Font('Consolas', 7)
    $brush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(70, 40, 40, 40))
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(160, 0, 0, 0), 0.5)
    foreach ($r in $rows) {
        $x1 = ($r.MinX - $minX) * $scale + 20
        $x2 = ($r.MaxX - $minX) * $scale + 20
        $y1 = ($maxY - $r.MaxY) * $scale + 20
        $y2 = ($maxY - $r.MinY) * $scale + 20
        $g.FillRectangle($brush, $x1, $y1, [math]::Max(1, $x2 - $x1), [math]::Max(1, $y2 - $y1))
        $g.DrawRectangle($pen, $x1, $y1, [math]::Max(1, $x2 - $x1), [math]::Max(1, $y2 - $y1))
    }
    $g.DrawString("SIDE X-Y  scale=${scale}px/m", $font, [System.Drawing.Brushes]::Black, 20, $h - 16)
    $bmp.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    Write-Output "$file ${w}x${h}"
}

Draw-Plan $rows 0.0 2.2 (Join-Path $PSScriptRoot 'plan_l1.png') 26
Draw-Plan $rows 2.2 4.4 (Join-Path $PSScriptRoot 'plan_l2.png') 26
Draw-Plan $rows 4.4 7.0 (Join-Path $PSScriptRoot 'plan_l3.png') 26
Draw-Side $rows (Join-Path $PSScriptRoot 'side.png') 20
