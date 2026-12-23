$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$src=[Drawing.Bitmap]::new("$PSScriptRoot\FS12.jpg")
$green='58ED87'; $dim='76B594'; $edge='246344'; $amber='FFB747'; $red='FF5647'; $cyan='48CCFF'
function color($c){[Drawing.ColorTranslator]::FromHtml("#$c")}
function line($x,$y,$u,$v,$c=$edge,$w=0.85){
 $pen=[Drawing.Pen]::new((color $c),$w)
 $g.DrawLine($pen,[single]$x,[single]$y,[single]$u,[single]$v)
 $pen.Dispose()
}
function txt($x,$y,$s,$size=11,$c=$green,$right=$false,$center=$false){
 $font=[Drawing.Font]::new('Consolas',[single]$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
 $brush=[Drawing.SolidBrush]::new((color $c))
 $format=[Drawing.StringFormat]::GenericTypographic.Clone()
 $format.Alignment=if($center){'Center'}elseif($right){'Far'}else{'Near'}
 $g.DrawString($s,$font,$brush,[single]$x,[single]$y,$format)
 $format.Dispose()
 $brush.Dispose()
 $font.Dispose()
}
function header($left,$right,$first,$second,$ink,$other){
 $inset=($right-$left)*.265
 txt ($left+$inset) 618 $first 10 $ink $false $true
 txt ($right-$inset) 618 $second 10 $other $false $true
}
function block($x,$y,$label,$value,$c=$green){
 txt $x $y $label 9 $dim
 line $x ($y+12) ($x+53) ($y+12)
 txt $x ($y+15) $value 13 $c
}
function rightBlock($end,$y,$label,$value){
 txt $end $y $label 9 $dim $true
 line ($end-53) ($y+12) $end ($y+12)
 txt $end ($y+15) $value 13 $green $true
}
function gauge($x,$y,$n,$c=$green){
 foreach($k in 0..9){
 $ink=if($k -lt $n){$c}else{$edge}
 line ($x+5.4*$k) $y ($x+5.4*$k) ($y+5) $ink 3.4
 }
}
function mark($x,$y,$s,$c){
 txt ($x-3.5) ($y-7) $s 12 $c
}
function diamond($x,$y,$c){
 foreach($i in -1,1){foreach($j in -1,1){line ($x+$i*10) $y $x ($y+$j*10) $c 1.15}}
}
# Each photographed ring is a slightly sheared ellipse. Offset its normal
# by a fixed distance so the gap stays the same even on the sloping parts.
function rail($scope,[int]$side,$edgeTop,$edgeBottom,$cuts){
 $cx,$cy,$rx,$ry,$shear=$scope
 $gap=10.0
 $points=[Drawing.PointF[]]::new(305)
 for($i=0;$i -lt $points.Length;$i++){
  $theta=($i-152)*[math]::PI/360
  $u=$side*[math]::Cos($theta)
  $v=[math]::Sin($theta)
  $nx=$u/$rx
  $ny=($v-$shear*$nx)/$ry
  $scale=$gap/[math]::Sqrt($nx*$nx+$ny*$ny)
  $points[$i]=[Drawing.PointF]::new(($cx+$rx*$u+$shear*$v+$scale*$nx),($cy+$ry*$v+$scale*$ny))
 }
 $pen=[Drawing.Pen]::new((color '2DA967'),1.05)
 $g.DrawLines($pen,$points)
 $pen.Dispose()
 $j=1
 foreach($y in $cuts){
  while($points[$j].Y -lt $y){$j++}
  $p=$points[$j-1];$q=$points[$j]
  $x=$p.X+($q.X-$p.X)*($y-$p.Y)/($q.Y-$p.Y)
  $end=$edgeTop+($edgeBottom-$edgeTop)*($y-611)/326
  $dx=2.2*($q.X-$p.X)/($q.Y-$p.Y)
  $band=[Drawing.PointF[]]@(
   [Drawing.PointF]::new(($x-$dx),($y-2.2))
   [Drawing.PointF]::new($end,($y-2.2))
   [Drawing.PointF]::new($end,($y+2.2))
   [Drawing.PointF]::new(($x+$dx),($y+2.2))
  )
  $brush=[Drawing.SolidBrush]::new((color '0C422D'))
  $g.FillPolygon($brush,$band)
  $brush.Dispose()
  line ($x-$dx) ($y-2.2) $end ($y-2.2) '2DA967' 1
  line ($x+$dx) ($y+2.2) $end ($y+2.2) $edge 1
  foreach($offset in 4,10,16){
   $a=$end-$side*$offset
   line $a ($y+2.2) ($a-3*$side) ($y-2.2) $green 1.45
  }
 }
}
function separators{
 # Center, radii and lateral shift at the bottom of the ring (2000 x 1125).
 $tsd=780.86,775.96,136.51,143.5,-3.18
 $rwr=1224.79,776.06,136.72,143.90,3.19
 rail $tsd -1 571 557 @(641,697,748,793,839,893)
 rail $tsd 1 997 998 @(641,704,777,850)
 rail $rwr -1 1010 1010 @(641,706,769,829)
 rail $rwr 1 1434 1447 @(641,706,792)
}
function savePreview($bitmap,$name){
 $out=[Drawing.Bitmap]::new(1900,780)
 $gr=[Drawing.Graphics]::FromImage($out)
 $gr.InterpolationMode='HighQualityBicubic'
 $gr.DrawImage($bitmap,0,0,1900,780)
 $out.Save("$PSScriptRoot\$name.png",[Drawing.Imaging.ImageFormat]::Png)
 $gr.Dispose()
 return $out
}
$frame=[Drawing.Bitmap]::new(3800,1560)
$g=[Drawing.Graphics]::FromImage($frame)
$g.SmoothingMode='AntiAlias'
$g.ScaleTransform(4,4)
$g.TranslateTransform(-528,-580)
separators
$g.Dispose()
$framePreview=savePreview $frame 'Separators'
$frame.Dispose()
foreach($cm in 'FLARE','ECM','CHAFF','DECOY'){
 $mode='Advanced'
 $high=[Drawing.Bitmap]::new(3800,1560)
 $g=[Drawing.Graphics]::FromImage($high)
 $g.SmoothingMode='AntiAlias'
 $g.InterpolationMode='HighQualityBicubic'
 $g.TextRenderingHint='AntiAliasGridFit'
 $g.ScaleTransform(4,4)
 $g.TranslateTransform(-528,-580)
 $g.DrawImage($src,0,0,2000,1125)
 # Center the photographed compass under the range chip.
 $clear=[Drawing.RectangleF]::new(960,663,32,31)
 $background=[Drawing.RectangleF]::new((929*1.28),(662*1.28),(20*1.28),(30*1.28))
 $g.DrawImage($src,$clear,$background,[Drawing.GraphicsUnit]::Pixel)
 $dest=[Drawing.RectangleF]::new(956.5,661.5,30,30)
 $sample=[Drawing.RectangleF]::new((961*1.28),(663*1.28),(30*1.28),(30*1.28))
 $g.DrawImage($src,$dest,$sample,[Drawing.GraphicsUnit]::Pixel)
 # Common simulated contacts and receiver state for a like-for-like comparison.
 $g.FillRectangle([Drawing.Brushes]::Black,1380,619,50,12)
 txt 1391 617 'TRACK' 10 $amber
 line 1380 632 1431 632 $amber
 mark 1265 697 'S' $amber
 diamond 1265 697 $amber
 line 1271 686 1289 650 $amber 1.2
 mark 1148 741 'A' $green
 mark 1296 840 'U' $dim
 diamond 813 713 $amber
 line 813 703 818 694 $amber 1.3
 line 727 745 733 738 $cyan 1.5
 line 733 738 739 745 $cyan 1.5
  block 578 650 'HDG' ('012'+[char]176)
 block 575 848 'FUEL' '68%'
 gauge 577 881 7
  block 1020 650 'PRIMARY' 'SAM' $amber
 txt 1020 683 'LOCK' 11 $amber
  $remaining=@{FLARE='40';ECM='82%';CHAFF='5';DECOY='1'}
    txt 1435 819 'CM SEL' 9 $dim $true
   line 1372 831 1439 831
  $row=833
  foreach($label in 'FLARE','ECM','CHAFF','DECOY'){
   $entry='{0,-5}{1,4}' -f $label,$remaining[$label]
   if($label -eq $cm){
    $brush=[Drawing.SolidBrush]::new((color $green))
    $g.FillRectangle($brush,1372,$row,67,18)
    $brush.Dispose()
    txt 1376 ($row+2) $entry 12 '07110D'
   }else{txt 1376 ($row+2) $entry 12 $dim}
   $row+=22
  }
 if($mode -ne 'Minimal'){
  block 576 709 'IAS  KT' '482'
  block 575 756 'ALT  FT' '12450'
  txt 574 900 'WP 03   12.4 KM' 11
  txt 574 914 'ETE     01:32' 10 $dim
   rightBlock 992 718 'RDR' 'AIR'
   txt 992 749 ('60'+[char]176) 10 $dim $true
  line 910 862 986 862
  line 910 862 910 924 $amber 1.5
  txt 917 867 'TGT    01' 11 $amber
   txt 917 882 ('BRG   040'+[char]176) 11
  txt 917 897 'RNG  19 KM' 11
  txt 917 912 'ALT  8400' 11
  block 1019 719 'SIGNAL' '72%' $amber
  gauge 1021 752 7 $amber
  txt 1019 840 'CONTACTS' 9 $dim
  line 1019 853 1073 853
  txt 1019 860 'AIR   1'
  txt 1019 875 'SAM   1' 11 $amber
  txt 1019 890 'UNK   1'
  txt 1019 905 'MSL   0' 11 $dim
   rightBlock 1431 650 'DECOY' 'RDY'
 }
 if($mode -eq 'Advanced'){
  block 575 800 'MACH' '0.82'
   rightBlock 992 801 'VC KT' '+320'
   header 567 1002 'G +1.0' 'MAX +4.6' $green $dim
  txt 756 922 'END 24:36' 10 $dim
   block 1019 781 'REL BRG' ('028'+[char]176) $amber
   rightBlock 1434 729 'MODE' 'MAN'
   header 1004 1439 'TRK  1' 'SRC  3' $amber $green
  foreach($n in 1,2,4,5,7,8,10,11){
   $a=$n*[math]::PI/6
   $x=[math]::Sin($a);$y=-[math]::Cos($a)
   line (1225+133*$x) (775+141*$y) (1225+137*$x) (775+145*$y) $dim
  }
  # Restore an uninterrupted edge from the adjacent section of the original ring.
  foreach($left in 1083,1351){
   $dest=[Drawing.RectangleF]::new($left,771,15,6)
   $sample=[Drawing.RectangleF]::new(($left*1.28),(765*1.28),(15*1.28),(6*1.28))
   $g.DrawImage($src,$dest,$sample,[Drawing.GraphicsUnit]::Pixel)
  }
  foreach($side in -1,1){
   foreach($sign in -1,1){
    line (1224.5+124*$side) (774+7*$sign) (1224.5+136.5*$side) (774+7.5*$sign) '3AD477' 1.35
   }
  }
 }
 $g.Dispose()
 $name=if($cm -eq 'FLARE'){'Advanced'}else{"Advanced-$cm"}
 $out=savePreview $high $name
 if($cm -eq 'FLARE'){
  $gr=[Drawing.Graphics]::FromImage($out)
  $gr.DrawImageUnscaled($framePreview,0,0)
  $gr.Dispose()
  $out.Save("$PSScriptRoot\AdvancedFramed.png",[Drawing.Imaging.ImageFormat]::Png)
  $crop=$out.Clone([Drawing.Rectangle]::new(950,50,916,680),$out.PixelFormat)
  $crop.Save("$PSScriptRoot\RWR.png",[Drawing.Imaging.ImageFormat]::Png)
  $crop.Dispose()
 }
 $out.Dispose();$high.Dispose()
}
$framePreview.Dispose()
$src.Dispose()
