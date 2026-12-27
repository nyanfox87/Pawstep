# Recreate the README animations and the silent, captioned action reel.
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    $csc = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$ffmpeg = (Get-Command ffmpeg.exe -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
function Invoke-PreviewTool {
    param([string]$Program, [string[]]$Parameters)
    & $Program @Parameters
    if ($LASTEXITCODE -ne 0) { throw "Preview failed ($LASTEXITCODE) $Program" }
}

# File name, capture program, input frame rate, heading and caption.
$chapters = @(
    @('Tail','ActionPreview',30,'正面搖尾巴','狐狸娘、月牙黑貓、蜜橘虎斑、雪白虎斑'),
    @('FoxGirl','FoxShowcase',25,'跑步與轉身','看腳步落地時，身體和尾巴怎麼跟著起伏。'),
    @('Speed','SpeedPreview',30,'追趕速度','慢速會拉開距離再加速，快速會緊跟圓點。'),
    @('Brake','BrakePreview',30,'急煞滑行','快速移動後停住，看角色伸腳煞車、收步站穩。'),
    @('Click','ActionPreview',30,'點擊','按一下滑鼠，狐狸娘揮袖，貓咪伸爪。'),
    @('Drag','DragPreview',30,'拖移','按住滑鼠轉彎，停下時會保留當下的朝向。'),
    @('Rolls','RollPreview',40,'前後滾翻','面向你時往下捲會前滾翻，背向你時方向相反。'),
    @('Dizzy','FallPreview',30,'眩暈與起身','快速繞圈後，角色會在原地暈倒，再慢慢站起來。'),
    @('Sleep','ActionPreview',30,'睡覺與喚醒','停下五秒就會睡著，按一下滑鼠就能叫醒。')
)
$overview = @('Preview','Preview3D',30)
Push-Location -LiteralPath (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
try {
    $out = Join-Path $PWD.Path 'docs\media'
    $work = Join-Path $PWD.Path ('build\preview-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $work,$out -Force | Out-Null
    $flags = @('/nologo','/nowarn:0649','/codepage:65001','/optimize+','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
    $model = @(Get-ChildItem -Path 'src\Rendering\*.cs','src\Models\*.cs','src\Motion\*.cs' -File |
        Sort-Object FullName | ForEach-Object { $_.FullName })
    $card = Join-Path $work 'ReelCard.exe'
    Invoke-PreviewTool $csc ($flags + @("/out:$card",'src\Previews\ReelCard.cs'))
    $options = @('-y','-loglevel','error','-nostdin')
    $playlist = Join-Path $work 'chapters.txt'
    $palette = '[0:v]split[a][b];[a]palettegen=stats_mode=full:reserve_transparent=0[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle'
    $inset = '[1:v]fps=30,scale=1152:440:force_original_aspect_ratio=decrease:flags=lanczos,setsar=1[art];[0:v][art]overlay=(W-w)/2:338-h/2:shortest=1,format=yuv420p'
    $page = 0
    foreach ($chapter in ($chapters + (,$overview))) {
        $name,$program,$fps,$heading,$caption = $chapter
        $capture = Join-Path $work ($program+'.exe')
        if (-not (Test-Path -LiteralPath $capture)) {
            Invoke-PreviewTool $csc ($flags + @("/out:$capture","src\Previews\$program.cs") + $model)
        }
        $frames = Join-Path $work $name
        $params = @($frames)
        if ($program -eq 'ActionPreview') { $params += $name }
        Write-Output "Rendering $name"
        Invoke-PreviewTool $capture $params
        $png = @('-framerate',"$fps",'-i',(Join-Path $frames '%03d.png'))
        Invoke-PreviewTool $ffmpeg ($options + $png + @('-filter_complex',$palette,'-loop','0',(Join-Path $out "$name.gif")))
        if ($heading) {
            $page++
            $paper = Join-Path $work 'paper.png'
            Invoke-PreviewTool $card @($paper,$page,$chapters.Count,$heading,$caption)
            $inputCard = @('-loop','1','-framerate','30','-i',$paper)
            $encode = @('-filter_complex',$inset,'-an','-c:v','libx264','-crf','17','-preset','fast',(Join-Path $work "$name.mp4"))
            Invoke-PreviewTool $ffmpeg ($options + $inputCard + $png + $encode)
            Add-Content -LiteralPath $playlist -Encoding Ascii -Value "file '$name.mp4'"
        }
    }
    Invoke-PreviewTool $ffmpeg ($options + @('-f','concat','-safe','1','-i',$playlist,'-c','copy','-movflags','+faststart',(Join-Path $out 'Pawstep.mp4')))
    Write-Output "Wrote previews to $out"
} finally {
    if ($work -and (Test-Path -LiteralPath $work)) {
        $resolved = (Resolve-Path -LiteralPath $work).Path
        if ((Split-Path -Parent $resolved) -eq (Join-Path $PWD.Path 'build') -and (Split-Path -Leaf $resolved) -match '^preview-[0-9a-f]{32}$') {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
    Pop-Location
}
