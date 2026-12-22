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
function txt($x,$y,$s,$size=11,$c=$green){
 $font=[Drawing.Font]::new('Consolas',[single]$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
 $brush=[Drawing.SolidBrush]::new((color $c))
 $g.DrawString($s,$font,$brush,[single]$x,[single]$y,[Drawing.StringFormat]::GenericTypographic)
 $brush.Dispose()
 $font.Dispose()
}
function block($x,$y,$label,$value,$c=$green){
 txt $x $y $label 9 $dim
 line $x ($y+12) ($x+53) ($y+12)
 txt $x ($y+15) $value 13 $c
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
# Trace the margin around each scope. The outer edge follows the photographed bezel.
function arcX($cx,$cy,$rx,$ry,$side,$y){
 $dy=($y-$cy)/$ry
 return $cx+$side*$rx*[math]::Sqrt(1-$dy*$dy)
}
function rail($cx,$cy,$rx,$ry,[int]$side,$edgeTop,$edgeBottom,$from,$to,$cuts){
 $pen=[Drawing.Pen]::new((color '2DA967'),1.05)
 $a=[math]::Atan2(($from-$cy),((arcX $cx $cy $rx $ry 1 $from)-$cx))*180/[math]::PI
 $b=[math]::Atan2(($to-$cy),((arcX $cx $cy $rx $ry 1 $to)-$cx))*180/[math]::PI
 if($side -lt 0){$a=180-$a;$b=180-$b}
 $g.DrawArc($pen,[single]($cx-$rx),[single]($cy-$ry),[single](2*$rx),[single](2*$ry),[single]$a,[single]($b-$a))
 $pen.Dispose()
 foreach($y in $cuts){
  $x=arcX $cx $cy $rx $ry $side $y
  $end=$edgeTop+($edgeBottom-$edgeTop)*($y-611)/326
  line $x $y $end $y '268657' .9
  line $x $y ($x+6*$side) $y '43B77A' 1.1
 }
}
function separators{
 # TSD: keep the range controls, target data and endurance readout clear.
 rail 781 774 147 155 -1 571 557 624 924 @(641,697,748,793,839,893)
 rail 781 774 147 155 1 997 998 624 924 @(641,704,777,850)
 # RWR: uninterrupted left edge, individual right-hand groups.
 rail 1224.5 774 147 156 -1 1010 1010 623 925 @(641,706,769,829)
 rail 1224.5 774 147 156 1 1434 1447 623 696 @(641,696)
 rail 1224.5 774 147 156 1 1434 1447 716 776 @(716,776)
 rail 1224.5 774 147 156 1 1434 1447 808 925 @(808)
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
 block 578 650 'HDG' '012°'
 block 575 848 'FUEL' '68%'
 gauge 577 881 7
  block 1020 650 'PRIMARY' 'SAM' $amber
 txt 1020 683 'LOCK' 11 $amber
  $remaining=@{FLARE='40';ECM='82%';CHAFF='5';DECOY='1'}
   txt 1372 819 'CM SEL' 9 $dim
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
  block 933 718 'RDR' 'AIR'
  txt 933 749 '60°' 10 $dim
  line 910 862 986 862
  line 910 862 910 924 $amber 1.5
  txt 917 867 'TGT    01' 11 $amber
  txt 917 882 'BRG   040°' 11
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
  block 1375 650 'DECOY' 'RDY'
 }
 if($mode -eq 'Advanced'){
  block 575 800 'MACH' '0.82'
  block 933 801 'VC KT' '+320'
  txt 636 618 'G +1.0' 10
  txt 859 618 'MAX +4.6' 10 $dim
  txt 756 922 'END 24:36' 10 $dim
  block 1019 781 'REL BRG' '028°' $amber
  block 1377 729 'MODE' 'MAN'
  txt 1090 618 'TRK  1' 10 $amber
  txt 1299 618 'SRC  3' 10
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
