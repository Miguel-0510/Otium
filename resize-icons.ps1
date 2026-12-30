Add-Type -AssemblyName System.Drawing
$src = 'C:\Proyectos\otium\wwwroot\icons\icon-1024.png'
$img = [System.Drawing.Image]::FromFile($src)
$sizes = @(
    @{name='icon-512.png'; size=512},
    @{name='icon-192.png'; size=192},
    @{name='apple-touch-icon.png'; size=180},
    @{name='favicon.png'; size=32}
)
foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($s.size, $s.size)
    $gfx = [System.Drawing.Graphics]::FromImage($bmp)
    $gfx.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $gfx.DrawImage($img, 0, 0, $s.size, $s.size)
    $gfx.Dispose()
    $bmp.Save('C:\Proyectos\otium\wwwroot\icons\' + $s.name, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
$img.Dispose()
Write-Host 'Done'