
# How a file is cut into the parts one bug hunt takes, for qwen-hunt.ps1 and qwen-pipeline.ps1, which must name them alike.

# Parts of -PartLines lines. A last part of -TailLines or fewer joins the one before it: it would cost a whole run of
# reading for a few lines.
function Get-PartRanges([int]$Length, [int]$PartLines, [int]$TailLines) {
    $first = 1
    do {
        $last = $first + $PartLines - 1
        if ($Length - $last -le $TailLines) { $last = $Length }
        [pscustomobject]@{ First = $first; Last = $last }
        $first = $last + 1
    } while ($first -le $Length)
}

function Get-PartNames([string]$File, [int]$Length, [int]$PartLines, [int]$TailLines) {
    $ranges = @(Get-PartRanges $Length $PartLines $TailLines)
    if ($ranges.Count -eq 1) { return $File }
    $ranges | ForEach-Object { "$File lines $($_.First)-$($_.Last)" }
}
