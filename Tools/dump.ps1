$ErrorActionPreference = 'Stop'
$path = Join-Path $PSScriptRoot '..\Assets\Scene\map_indor.unity'
$lines = [System.IO.File]::ReadAllLines($path)

$docs = @{}
$cur = $null
$curLines = $null
foreach ($line in $lines) {
    if ($line -match '^--- !u!(\d+) &(\d+)') {
        if ($cur -ne $null) { $docs[$cur] = $curLines }
        $cur = $matches[2]
        $curLines = New-Object System.Collections.Generic.List[string]
        $curLines.Add($line)
    } elseif ($cur -ne $null) {
        $curLines.Add($line)
    }
}
if ($cur -ne $null) { $docs[$cur] = $curLines }

function Get-Val($doc, $key) {
    foreach ($l in $doc) {
        if ($l -match "^\s*$([regex]::Escape($key)):\s*(.*)$") { return $matches[1] }
    }
    return $null
}
function Parse-Vec($s) {
    if ($s -match 'x:\s*([-\d\.eE]+),\s*y:\s*([-\d\.eE]+),\s*z:\s*([-\d\.eE]+)') {
        return [pscustomobject]@{X=[double]$matches[1]; Y=[double]$matches[2]; Z=[double]$matches[3]}
    }
    return [pscustomobject]@{X=0.0; Y=0.0; Z=0.0}
}
function Parse-Quat($s) {
    if ($s -match 'x:\s*([-\d\.eE]+),\s*y:\s*([-\d\.eE]+),\s*z:\s*([-\d\.eE]+),\s*w:\s*([-\d\.eE]+)') {
        return [pscustomobject]@{X=[double]$matches[1]; Y=[double]$matches[2]; Z=[double]$matches[3]; W=[double]$matches[4]}
    }
    return [pscustomobject]@{X=0.0; Y=0.0; Z=0.0; W=1.0}
}
function VAdd($a, $b) { return [pscustomobject]@{X=$a.X+$b.X; Y=$a.Y+$b.Y; Z=$a.Z+$b.Z} }
function VMul($a, $b) { return [pscustomobject]@{X=$a.X*$b.X; Y=$a.Y*$b.Y; Z=$a.Z*$b.Z} }
function Rot($q, $v) {
    $tx = 2*($q.Y*$v.Z - $q.Z*$v.Y)
    $ty = 2*($q.Z*$v.X - $q.X*$v.Z)
    $tz = 2*($q.X*$v.Y - $q.Y*$v.X)
    return [pscustomobject]@{
        X = $v.X + $q.W*$tx + ($q.Y*$tz - $q.Z*$ty)
        Y = $v.Y + $q.W*$ty + ($q.Z*$tx - $q.X*$tz)
        Z = $v.Z + $q.W*$tz + ($q.X*$ty - $q.Y*$tx)
    }
}
function QMul($a, $b) {
    return [pscustomobject]@{
        X = $a.W*$b.X + $a.X*$b.W + $a.Y*$b.Z - $a.Z*$b.Y
        Y = $a.W*$b.Y - $a.X*$b.Z + $a.Y*$b.W + $a.Z*$b.X
        Z = $a.W*$b.Z + $a.X*$b.Y - $a.Y*$b.X + $a.Z*$b.W
        W = $a.W*$b.W - $a.X*$b.X - $a.Y*$b.Y - $a.Z*$b.Z
    }
}

$gameObjects = @{}
$transforms = @{}
foreach ($k in $docs.Keys) {
    $doc = $docs[$k]
    $header = $doc[0]
    if ($header -match '!u!1 ') {
        $gameObjects[$k] = @{ name = (Get-Val $doc 'm_Name') }
    } elseif ($header -match '!u!4 ') {
        $children = @()
        $inChild = $false
        foreach ($l in $doc) {
            if ($l -match '^  m_Children:') { $inChild = $true; continue }
            if ($inChild) {
                if ($l -match '\{fileID: (\d+)\}') { $children += $matches[1] }
                elseif ($l -match '^  [a-zA-Z]') { $inChild = $false }
            }
        }
        $goRef = Get-Val $doc 'm_GameObject'
        $goId = if ($goRef -match '(\d+)') { $matches[1] } else { '0' }
        $father = Get-Val $doc 'm_Father'
        $fatherId = if ($father -match '(\d+)') { $matches[1] } else { '0' }
        $transforms[$k] = @{
            go = $goId
            father = $fatherId
            children = $children
            pos = (Parse-Vec (Get-Val $doc 'm_LocalPosition'))
            rot = (Parse-Quat (Get-Val $doc 'm_LocalRotation'))
            scale = (Parse-Vec (Get-Val $doc 'm_LocalScale'))
        }
    }
}

function Fmt($v) { return ('({0:F2},{1:F2},{2:F2})' -f $v.X, $v.Y, $v.Z) }

$sb = New-Object System.Text.StringBuilder
function Walk($trId, $depth, $pPos, $pRot, $pScale) {
    $tr = $transforms[$trId]
    if ($tr -eq $null) { return }
    $go = $gameObjects[$tr.go]
    $name = if ($go) { $go.name } else { '?' }
    $sp = VMul $tr.pos $pScale
    $rp = Rot $pRot $sp
    $wp = VAdd $pPos $rp
    $ws = VMul $pScale $tr.scale
    $wr = QMul $pRot $tr.rot
    $indent = ' ' * ($depth*2)
    [void]$sb.AppendLine("$indent$name  local=$(Fmt $tr.pos) world=$(Fmt $wp) scale=$(Fmt $ws)")
    foreach ($c in $tr.children) { Walk $c ($depth+1) $wp $wr $ws }
}

$roots = @()
foreach ($k in $transforms.Keys) { if ($transforms[$k].father -eq '0') { $roots += $k } }
$zero = [pscustomobject]@{X=0.0;Y=0.0;Z=0.0}
$qid = [pscustomobject]@{X=0.0;Y=0.0;Z=0.0;W=1.0}
$one = [pscustomobject]@{X=1.0;Y=1.0;Z=1.0}
foreach ($r in $roots) { Walk $r 0 $zero $qid $one }

[System.IO.File]::WriteAllText((Join-Path $PSScriptRoot '..\PrisonHierarchy.txt'), $sb.ToString())
Write-Host "Done. transforms=$($transforms.Count) gos=$($gameObjects.Count) roots=$($roots.Count)"
