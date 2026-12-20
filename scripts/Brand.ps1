$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.Drawing
$folder=Join-Path $PSScriptRoot ../assets
$null=New-Item -ItemType Directory -Force "$folder/branding","$folder/icons"
$bars=12,30,48,24,40,18,8
$svg=for($i=0;$i -lt 7;$i++){'<rect rx="2.5" x="{0}" y="{1}" width="5" height="{2}"/>' -f (4+8*$i),(32-$bars[$i]/2),$bars[$i]}
foreach($theme in 'logo','light','dark'){
 $ink=if($theme -eq 'dark'){'#ffffff'}else{'#161616'}
 "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 300 64' fill='$ink'>$svg<text font-family='Segoe UI,sans-serif' font-size='46' x='72' y='48'>voice<tspan font-weight='700'>Jibon</tspan></text></svg>"|Set-Content "$folder/branding/$theme.svg"
}
foreach($variant in 'logo','social','icon'){
 $icon=$variant -eq 'icon'
 $width=if($icon){256}elseif($variant -eq 'social'){1280}else{1200}
 $height=if($variant -eq 'social'){640}else{256}
 $bmp=[Drawing.Bitmap]::new($width,$height)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.SmoothingMode='AntiAlias'
 $g.TextRenderingHint='AntiAliasGridFit'
 if($icon){$g.Clear([Drawing.Color]::FromArgb(22,22,22))}
 if($variant -eq 'social'){$g.Clear([Drawing.Color]::White);$g.TranslateTransform(40,142)}
 $pen=[Drawing.Pen]::new($(if($icon){[Drawing.Color]::White}else{[Drawing.Color]::Black}),20)
 $pen.StartCap=$pen.EndCap='Round'
 for($i=0;$i -lt 7;$i++){$h=$bars[$i]*2-10;$g.DrawLine($pen,(32+$i*32),(128-$h),(32+$i*32),(128+$h))}
 if(!$icon){
  function Write-BrandPart($word,$x,$y,$size,$style){
   $font=[Drawing.Font]::new("Segoe UI",$size,$style,[Drawing.GraphicsUnit]::Pixel)
   $g.DrawString($word,$font,[Drawing.Brushes]::Black,$x,$y,[Drawing.StringFormat]::GenericTypographic)
   $font.Dispose()
  }
  Write-BrandPart voice 288 4 184 Regular
  Write-BrandPart Jibon 699 4 184 Bold
  if($variant -eq 'social'){Write-BrandPart "Your Voice. Your Freedom." 292 276 56 Regular}
  $bmp.Save("$folder/branding/$variant.png",[Drawing.Imaging.ImageFormat]::Png)
 }else{
  $stream=[IO.MemoryStream]::new()
  $bmp.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
  $writer=[IO.BinaryWriter]::new([IO.File]::Create("$folder/icons/voiceJibon.ico"))
  $writer.Write([byte[]](0,0,1,0,1,0,0,0,0,0,1,0,32,0))
  $writer.Write([int]$stream.Length)
  $writer.Write([int]22)
  $writer.Write($stream.ToArray())
  $writer.Dispose()
 }
 $g.Dispose()
 $bmp.Dispose()
}
