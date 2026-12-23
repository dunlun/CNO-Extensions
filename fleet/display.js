// All positions are in unprojected display units. Photos supply the terrain and selected cockpit icon.
const green='#74f69b',dim='#8dc6a5',edge='#296648',bright='#3aca80',dark='#03090c',amber='#ffc053'
function pen(w,h){
 const canvas=document.createElement('canvas'),g=canvas.getContext('2d')
 canvas.width=Math.round(w*3);canvas.height=Math.round(h*3);g.scale(3,3)
 function box(x,y,a,b,c,fill=true){g.fillStyle=g.strokeStyle=c;g.lineWidth=1;fill?g.fillRect(x,y,a,b):g.strokeRect(x,y,a,b)}
 function line(x,y,a,b,c=edge,t=1){g.strokeStyle=c;g.lineWidth=t;g.beginPath();g.moveTo(x,y);g.lineTo(a,b);g.stroke()}
 function arc(x,y,r,c,t=1,s=0,e=360){g.beginPath();g.arc(x,y,r,s*Math.PI/180,e*Math.PI/180);g.strokeStyle=c;g.lineWidth=t;g.stroke()}
 function text(x,y,str,size=12,c=green,align='center',max=w){
  g.font=`bold ${size}px Consolas, monospace`;g.fillStyle=c;g.textAlign=align;g.textBaseline='middle';g.fillText(str,x,y+.5,max)
 }
 function path(d,c=bright,fill=null,t=1.3){const p=new Path2D(d);if(fill){g.fillStyle=fill;g.fill(p)}g.strokeStyle=c;g.lineWidth=t;g.stroke(p)}
 function band(x,b,y,side=1){
  box(x,y-2,b-x,4,'#0b432d');line(x,y-2,b,y-2,bright);line(x,y+2,b,y+2,edge)
  for(let i=4;i<20;i+=6)line(x+side*i,y+2,x+side*(i+3),y-2,green,1.4)
 }
 box(0,0,w,h,dark);box(1,1,w-2,h-2,'#198052',false)
 return {canvas,g,line,arc,box,text,path,band}
}
const cmNames=['FLARE','ECM','CHAFF','DECOY']
const dividers=[29,93,159,225]
function page(a,img,ratio,rwr,selected){
 const w=320*ratio,h=320,x=w/2,compact=ratio<1.2,y=compact?153:162,r=compact?98:Math.min(138,x-67)
 const {canvas,g,line,arc,box,text,path,band}=pen(w,h)
 const fl=a.cm.map((v,i)=>v==null?'--':v+(i===1?'%':''))
 const fs=compact?10:12, pad=compact?23:30
 box(6,6,pad*2-6,15,bright,false)
 text(pad+3,14,rwr?'RWR':'TSD',fs)
 text(w*.282,14,rwr?'TRK 1':'G +1.0',fs,rwr?amber:green)
 text(w*.718,14,rwr?'SRC 3':'MAX +4.6',fs,dim)
 text(w-pad,14,rwr?'TRACK':compact?'40 KM':'−   +',fs,rwr?amber:dim)
 line(w-pad*2+5,22,w-6,22,rwr?amber:edge)
 if(!rwr){
  let [u,v,rx,ry]=a.map
  g.save();g.beginPath();g.arc(x,y,r,0,Math.PI*2);g.clip()
  g.drawImage(img,(u-rx)*1.28,(v-ry)*1.28,rx*2.56,ry*2.56,x-r,y-r,2*r,2*r)
  g.restore()
  arc(x,y,r,edge)
  const tx=x+r*.26,ty=y-r*.53
  line(tx,ty,tx+9,ty-15,amber,1.4)
  path(`M${tx} ${ty-8}l7 8 -7 8 -7 -8Z`,amber,dark)
  line(x-r*.57,y+r*.19,x-r*.51,y+r*.13,'#68deff',2)
 }else{
  arc(x,y,r,green,1.35);arc(x,y,r/2,'#10261f')
  for(let i=0;i<12;i++){
   g.save();g.translate(x,y);g.rotate(i*Math.PI/6)
   if(i===3||i===9){for(let j of [-1,1])line(j*7,-r,j*6,-r+12,green,1.6)}
   else line(0,-r,0,-r+(i%3?5:9),dim)
   g.restore()
  }
  line(x-6,y,x+6,y,green);line(x,y-6,x,y+6,green)
  text(x-.57*r,y-.25*r,'A',15);text(x+.54*r,y+.48*r,'U',14,dim)
  let tx=x+r*.32,ty=y-r*.60
  line(tx,ty,tx+.13*r,ty-.25*r,amber)
  path(`M${tx} ${ty-11}l10 11 -10 11 -10 -11Z`,amber,dark)
  text(tx,ty,'S',13,amber)
 }
 const sensor=a.opt?'OPT':'RDR',status=a.opt?'ON':'SCAN'
 if(compact){
  const strip=(row,items,cm=false)=>{
   let cell=(w-10)/items.length
   items.forEach(([label,value],i)=>{
    const l=5+cell*i,m=l+cell/2,active=cm&&selected===i
    if(active)box(l,row-10,cell,21,green)
    if(i)line(l,row-7,l,row+7)
    text(m,row,`${label} ${value}`,Math.min(12,cell/((label.length+value.length+1)*.59)),active?dark:cm&&a.cm[i]==null?dim:!cm&&rwr&&i===0?amber:green)
   })
  }
  band(4,w-4,27)
  strip(40,rwr?[['SAM','LOCK'],['SIG','72%'],['BRG','028°']]:[['HDG','012°'],['KT','282'],['FT','12450']])
  for(let sign of [-1,1])arc(x,y,r+6,bright,1,sign<0?107:-73,sign<0?253:73)
  band(4,w-4,263)
  strip(277,rwr?[['AIR','1'],['SAM','1'],['UNK','1'],['MSL','0']]:[['M','0.48'],['FUEL',a.fuel+'%'],[sensor,status]])
  line(5,289,w-5,289)
  strip(302,rwr?cmNames.map((n,i)=>[n,fl[i]]):[['TGT','01'],['040°','19 KM'],['VC','+120']],rwr)
 }else{
  const outer=r+9,col=Math.min(77,x-outer-14)
  function rail(side,rows){
   for(const v of rows)band(side<0?4:w-4,x+side*Math.sqrt(outer**2-(v-y)**2),v,-side)
   arc(x,y,outer,bright,1,side<0?104:-76,side<0?256:76)
  }
  rail(-1,dividers)
  rail(1,dividers)
  const [first,second,third]=dividers.slice(1).map((v,i)=>(v+dividers[i])/2)
  function block(v,label,value,right=false,ink=green){
   const l=right?w-10:10,align=right?'right':'left'
   text(l,v,label,10,dim,align,col);line(l,v+7,l+(right?-col:col),v+7)
   text(l,v+18,value,14,ink,align,col)
  }
  function gauge(v,n,c){for(let i=0;i<10;i++)box(10+i*col/10,v,col*.068,5,i<n?c:edge)}
  if(!rwr){
   block(first-9,'HDG','012°');block(second-17,'IAS KT','282')
   text(10,second+18,'M 0.48',11,dim,'left')
   block(third-9,'ALT FT','12450');block(238,'FUEL',a.fuel+'%');gauge(268,Math.round(a.fuel/10),green)
   text(10,287,'BASE  12.4 KM',11,green,'left');text(10,303,'ETE   01:32',11,dim,'left')
   text(x,311,'END 24:36',10,dim)
   text(w-34,43,'40 KM',11);box(w-58,35,48,16,edge,false)
   arc(w-34,71,12,edge);path(`M${w-37} 62l-2 8 8 -3Z`,'#ff5656','#ff5656')
   path(`M${w-31} 80l2 -8 -8 3Z`,dim)
   block(second-17,sensor,status,true);if(!a.opt)text(w-10,second+18,'60°',11,dim,'right')
   block(third-9,'VC KT','+120',true)
   line(w-col-12,235,w-col-12,309,amber,1.6)
   ;['TGT    01','BRG  040°','RNG 19 KM','ALT  8400'].forEach((t,i)=>text(w-10,244+19*i,t,11,i?green:amber,'right',col-2))
  }else{
   block(first-17,'PRIMARY','SAM',false,amber);text(10,first+18,'LOCK',12,amber,'left')
   block(second-17,'SIGNAL','72%',false,amber);gauge(second+15,7,amber)
   block(third-9,'REL BRG','028°',false,amber)
   text(10,238,'CONTACTS',10,dim,'left',col);line(10,245,10+col,245)
   ;['AIR   1','SAM   1','UNK   1','MSL   0'].forEach((t,i)=>text(10,256+16*i,t,12,i===1?amber:green,'left',col))
   block(first-9,'DECOY','RDY',true);block(second-9,'MODE','MAN',true)
   block(third-9,'CM SEL',cmNames[selected],true)
   const width=Math.max(65,col+8)
   cmNames.forEach((name,i)=>{
    const v=241+21*i,ink=i===selected?dark:a.cm[i]==null?edge:green
    if(i===selected)box(w-width-6,v-9,width,18,green)
    text(w-width-3,v,name,11.5,ink,'left');text(w-10,v,fl[i],11.5,ink,'right')
   })
  }
 }
 return canvas
}

// Half outlines traced schematically from the rear views. Centerline at x=0.
const shapes={
 'CI-22':'M0 -4H98L96 5H91V0H54L51 13H46L47 1H15L10 11H0 M0 -27H42L55 7H51L40 -24H0',
 'T/A-30':'M0 -6L31 -9L49 -48L45 -46L28 -10L98 -8V-6L35 -2L23 14L19 5L0 6',
 'VT-7':'M0 -46L2 -45L3 -9L98 -1V2L18 -2L51 17L45 16L7 3L6 10H0 M0 -31H9V-29H0',
 'A-19':'M0 -20L42 -34L59 3H54L40 -30L0 -16 M0 -5L98 -11L97 -6L14 3H0',
 'FS-12':'M0 -49L3 -45L5 -12L15 -4L98 -2V1L27 3L15 7L0 9 M9 -5L41 -10L38 -7L12 0',
 'FS-20':'M0 -16L18 -11L39 -6L70 -47L66 -45L34 -7L98 -4L96 0H37L18 9L0 12',
 'KR-67':'M0 -16L8 -10L42 -6L92 -43L87 -37L47 -4L98 -3V0L36 2L22 7H0',
 'EW-25':'M0 -13L53 -18L45 -41L51 -46L69 0H60L54 -15L16 -9L98 -2V1L23 2L16 10H0',
 'SFB-81':'M0 -10L17 -12L40 0L83 -2L96 -11H99L93 0L42 4L29 10H0',
 'C-75':'M0 -3L13 -5L22 -25L15 -4L92 -2L98 -13L96 0L17 2L11 12H0',
 'AB-4':'M0 -9L20 -6L28 -16L23 -5L33 -1L98 -2V0L32 2L16 5H0'
}
function weaponStrip(a,img,weapon,count){
 const {canvas,g,line,box,text,path}=pen(440,36)
 g.clearRect(0,0,440,36)
 path('M1 31L33 1H413L439 31V35H1Z',bright,dark,1.3)
 for(const x of [115,199,254]){
  line(x,5,x,31,edge,1.5)
  line(x+3,6,x+3,12,bright)
 }
 text(72,10,'WEAPON',8.5,dim)
 text(72,24,weapon,15,green,'center',75)
 if(weapon===a.initial){
  const [u,v,b,d]=a.icon
  g.filter='brightness(165%)'
  g.drawImage(img,u*1.28,v*1.28,b*1.28,d*1.28,123,10,68,16)
  g.filter='none'
 }else if(weapon==='IRM-S2')path('M123 18L133 15H149L155 10H158L156 15H182L189 11V25L182 21H156L158 26H155L149 21H133Z',green)
 else path('M126 12H181L188 18L181 24H126L122 18Z M168 12V24',green)
 text(227,10,'QTY',9,dim);text(227,24,count,18)
 const groups=['FWD','AFT','HTR','WNG']
 const ids=[2,3,1,0]
 groups.forEach((name,i)=>{
  const x=264+i*37,[id,n]=a.racks[ids[i]].split(':'),active=id===weapon
  box(x,6,32,24,active?green:edge,active)
  text(x+16,12,name,9,active?dark:dim)
  text(x+16,24,i<2?n:2*n,12,active?dark:green)
 })
 return canvas
}
function stores(a,img,ratio,weapon){
 const w=300,h=w/ratio,portrait=h>215
 const {canvas,g,line,text,path,box,arc}=pen(w,h)
 const racks=a.racks.map(s=>s.split(':')),fixed=a.gun?.[0]===weapon
 const count=fixed?a.gun[1]:racks.reduce((n,[id,v])=>id===weapon?n+Number(v):n,0)
 if(a.id==='AB-4')return weaponStrip(a,img,weapon,count)
 const split=h*(portrait?.59:.70)
 {
  g.save();g.translate(150,split*.47)
  const k=Math.min(1.39,split/114)
  g.scale(k,k)
  for(let side of [-1,1]){
   g.save();g.scale(side,1);path(shapes[a.id],green,'#0b281d')
   if(a.id==='A-19'){arc(25,-15,13,dim);arc(25,-15,4,green);for(let n=0;n<8;n++){let t=n*Math.PI/4;line(25+5*Math.cos(t),-15+5*Math.sin(t),25+12*Math.cos(t+.23),-15+12*Math.sin(t+.23),bright,2)}}
   if(a.id==='T/A-30'){arc(20,0,8,green);arc(20,0,5,edge)}
   if(['KR-67','SFB-81','AB-4','EW-25'].includes(a.id))box(8,-5,15,7,dim,false)
   if(a.id==='C-75')for(let dx of [25,38])arc(dx,4,4,green)
   g.restore()
  }
  if(['FS-12','FS-20','CI-22'].includes(a.id))for(let rad of [11,8,4])arc(0,0,rad,bright)
  if(a.id==='EW-25'){box(-25,-22,50,5,bright,false);line(0,-17,0,-12,green)}
  const pitch=Math.min(40,188/racks.length),narrow=pitch<22
  function badge(x,y,s,on){
   const d=narrow?7:9
   box(x-d,y-8,2*d,16,on?green:dark)
   box(x-d,y-8,2*d,16,on?green:dim,false)
   if(on)for(let i of [-1,1])for(let j of [-1,1]){
    line(x+i*(d+3),y+j*11,x+i*(d-1),y+j*11,green,1.5)
    line(x+i*(d+3),y+j*11,x+i*(d+3),y+j*7,green,1.5)
   }
   text(x,y,s,14,on?dark:green,'center',d*2-1)
  }
  racks.forEach(([id,v],i)=>{
   const x=(i-(racks.length-1)/2)*pitch,y=narrow?28+i%2*13:38-Math.abs(x)*.085
   const c=id===weapon?green:dim
   line(x,Math.abs(x)<20?10:2,x,y-9,c);arc(x,y-12,2.4,c)
   badge(x,y,/^\d+ MM/.test(id)?'G':v,id===weapon)
  })
  if(a.gun)badge(0,a.id==='EW-25'?-36:-26,a.id==='EW-25'?'L':'G',fixed)
  g.restore();line(3,split,w-3,split,bright)
 }
 const row=h-split,cy=split+row/2
 if(portrait){
  text(150,split+row*.16,weapon,25,green)
  text(150,split+row*.81,count,36)
 }else{
  line(110,split+4,110,h-4);line(201,split+4,201,h-4)
  text(57,cy,weapon,16,green,'center',97);text(249,cy,count,22)
 }
 g.save();g.translate(portrait?150:155,portrait?split+row*.46:cy)
 if(weapon===a.initial){
  const [u,v,b,d]=a.icon
  if(d>b)g.rotate(-Math.PI/2)
  const scale=Math.min((portrait?164:78)/Math.max(b,d),row*.65/Math.min(b,d))
  g.filter='brightness(155%)'
  g.drawImage(img,u*1.28,v*1.28,b*1.28,d*1.28,-b*scale/2,-d*scale/2,b*scale,d*scale)
 }else{
  if(portrait)g.scale(1.7,1.7)
  if(/^\d+ MM/.test(weapon))path('M-34 -2H4L9 -6H30V6H9L4 2H-34Z M10 0H29 M-30 0H7',green)
  else if(weapon==='JAM POD')path('M-31 -6H25L32 0L25 6H-31L-34 0Z M15 -6V6',green)
  else path('M-36 0L-27 -3H-8L-1 -8H4L2 -3H25L30 -7H34V7H30L25 3H2L4 8H-1L-8 3H-27Z',green)
 }
 g.restore()
 return canvas
}
