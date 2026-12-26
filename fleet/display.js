// Project a rectangular canvas onto the four measured screen corners.
function place(c,[a,b,d,e,f,h,i,j]){
 const scale=parseFloat($('photo').dataset.scale)*devicePixelRatio
 const resized=document.createElement('canvas')
 resized.width=Math.max(1,Math.round(scale*Math.hypot(d-a,e-b)))
 resized.height=Math.max(1,Math.round(scale*Math.hypot(i-a,j-b)))
 const g=resized.getContext('2d')
 g.imageSmoothingQuality='high'
 g.drawImage(c,0,0,resized.width,resized.height)
 c=resized
 const u=d-f,v=i-f,m=e-h,n=j-h,p=a-d+f-i,q=b-e+h-j
 const det=u*n-v*m,rx=(p*n-v*q)/det,ry=(u*q-p*m)/det
 const w=c.width,H=c.height
 const mat=[(d-a+rx*d)/w,(e-b+rx*e)/w,0,rx/w,
            (i-a+ry*i)/H,(j-b+ry*j)/H,0,ry/H,0,0,1,0,a,b,0,1]
 c.style.transform=`matrix3d(${mat})`
 $('photo').append(c)
}
// Match cap heights so that changing typeface preserves the instrument scale.
const typefaces={
 B612:['B612 Mono Bold',.92],Chakra:['Chakra Petch SemiBold',1],
 Raj:['Rajdhani Bold',1.08],Share:['Share Tech Mono',1]
}
let face=''
const green='#74f69b',dim='#8dc6a5',edge='#296648',bright='#3aca80',dark='#03090c',amber='#ffc053'
function pen(w,h){
 const canvas=document.createElement('canvas'),g=canvas.getContext('2d')
 canvas.width=Math.round(w*3);canvas.height=Math.round(h*3);g.scale(3,3)
 function box(x,y,a,b,c,fill=true){g.fillStyle=g.strokeStyle=c;g.lineWidth=1;fill?g.fillRect(x,y,a,b):g.strokeRect(x,y,a,b)}
 function line(x,y,a,b,c=edge,t=1){g.strokeStyle=c;g.lineWidth=t;g.beginPath();g.moveTo(x,y);g.lineTo(a,b);g.stroke()}
 function arc(x,y,r,c,t=1,s=0,e=360){g.beginPath();g.arc(x,y,r,s*Math.PI/180,e*Math.PI/180);g.strokeStyle=c;g.lineWidth=t;g.stroke()}
 function text(x,y,str,size=12,c=green,align='center',max=w){
   g.font=face?`${size*typefaces[face][1]}px ${face}`:`bold ${size}px Consolas, monospace`
   g.fillStyle=c;g.textAlign=align;g.textBaseline='middle'
   if(face){
    const m=g.measureText('H')
    y+=(m.actualBoundingBoxAscent-m.actualBoundingBoxDescent)/2
   }
   g.fillText(str,x,y+.5,max)
 }
 function path(d,c=bright,fill=null,t=1.3){const p=new Path2D(d);if(fill){g.fillStyle=fill;g.fill(p)}g.strokeStyle=c;g.lineWidth=t;g.stroke(p)}
 function band(x,b,y,side=1){
  box(x,y-2,b-x,4,'#0b432d');line(x,y-2,b,y-2,bright);line(x,y+2,b,y+2,edge)
  for(let i=4;i<20;i+=6)line(x+side*i,y+2,x+side*(i+3),y-2,green,1.4)
 }
 box(0,0,w,h,dark);box(1,1,w-2,h-2,'#198052',false)
  function caution(cx,half,top,bottom,alert,phase=true,divider=false){
    const slope=Math.min(17,half*.21),cap=half-slope
    const frame=`M${cx-half} ${bottom}L${cx-cap} ${top}H${cx+cap}L${cx+half} ${bottom}${divider?'':'Z'}`
    path(frame,bright,alert?(phase?'#cc0a10':'#400409'):null,1.5)
    if(divider)line(1,bottom,w-1,bottom,bright,.8)
    for(const side of [-1,1])for(const offset of [.08,.17]){
      const x=cx+side*(half*(1-offset)-slope*.15)
      line(x,bottom-(bottom-top)*.15,x-side*slope*.7,top+(bottom-top)*.15,
        alert?(phase?'#ff6464':'#ff4141'):green,1.8)
    }
    if(alert)text(cx,(top+bottom)/2,'MISSILE',15,phase?'white':'#ff5959','center',half*1.2)
  }
  function warningHeader(alert,phase=true){
    const half=alert?80:64
    caution(210,half,2,22,alert,phase,true)
  }
  return {canvas,g,line,arc,box,text,path,band,caution,warningHeader}
}
const cmNames=['FLARE','ECM','CHAFF','DECOY']
function selectedSide(g,x,y,r,top,bottom,right){
 const edge=v=>x+Math.sqrt(r*r-(v-y)**2)
 g.beginPath();g.moveTo(right,top);g.lineTo(right,bottom)
 g.lineTo(edge(bottom),bottom)
 g.arc(x,y,r,Math.asin((bottom-y)/r),Math.asin((top-y)/r),true)
 g.closePath();g.fillStyle=green;g.fill()
}
const dividers=[29,93,159,225]
function page(a,img,ratio,rwr,selected){
  const compact=ratio<1.2,w=compact?341:320*ratio,h=compact?Math.round(w/ratio):320,x=w/2
  const y=compact?h*.476:162,r=compact?Math.min(h*.297,(x-57)/1.07):Math.min(138,x-67)
 const {canvas,g,line,arc,box,text,path,band}=pen(w,h)
 const fl=a.cm.map((v,i)=>v==null?'--':v+(i===1?'%':''))
 const fs=compact?10:12, pad=compact?23:30
 box(6,6,pad*2-6,15,bright,false)
 text(pad+3,14,rwr?'RWR':'TSD',fs)
 text(w*.282,14,rwr?'TRK 1':'G +1.0',fs,rwr?amber:green)
 text(w*.718,14,rwr?'SRC 3':'MAX +4.6',fs,dim)
  if(!rwr){
   for(const [offset,label] of [[60,'−'],[31,'+']]){
    box(w-offset,6,25,15,edge,false);text(w-offset+12.5,14,label,fs,dim)
   }
  }else{
   text(w-pad,14,rwr?'TRACK':'40 KM',fs,rwr?amber:dim)
   line(w-pad*2+5,22,w-6,22,rwr?amber:edge)
  }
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
   const card=!rwr && new URLSearchParams(location.search).has('target')
   const span=w-(card?114:12),outer=r*1.07,col=x-outer-12
   const strip=(row,items,cm=false)=>{
    let cell=span/items.length
   items.forEach(([label,value],i)=>{
     const l=6+cell*i,m=l+cell/2,active=cm&&selected===i
     if(active)box(l,row-8.5,cell,17,green)
     text(m,row,`${label} ${value}`,cm?11:12,active?dark:cm&&a.cm[i]==null?dim:!cm&&rwr&&i===1?amber:green,'center',cell-4)
   })
  }
  band(4,w-4,27)
   if(rwr){text(w*.14,42,'SRCH 2');text(w*.4,42,'LOCK 1',12,amber);text(w*.67,42,'GUIDE 0')}
   else{text(w*.14,42,'HDG 012°');text(w*.4,42,'KT 282');text(w*.67,42,'FT 12450')}
   text(w-29,40,rwr?(a.cm[3]==null?'DEC --':'DEC RDY'):'40 KM',10)
   if(!rwr){box(w-53,32,48,14,edge,false);arc(w-29,64,12,edge);path(`M${w-29} 54l5 8h-10Z`,amber,amber)}
   const fields=rwr?[[['PRIMARY','SAM'],['STATE','LOCK'],['SIGNAL','72%']],[['REL BRG','028°'],['MODE','MAN'],['CM SEL',cmNames[selected]]]]:
    [[['BASE KM','12.4'],['ETE','01:32'],['END','24:36']],[['GS KT','293'],['VS FPM','+420'],['THR','74%']]]
   for(const sign of [-1,1]){
    const right=sign>0,l=right?w-9:9,align=right?'right':'left'
    for(const v of [.245,.399,.553,.707])band(right?w-4:4,x+sign*Math.sqrt(outer**2-(v*h-y)**2),v*h,-sign)
    arc(x,y,outer,bright,1,right?-75:105,right?75:255)
    fields[+right].forEach(([title,value],i)=>{
     const v=h*(.322+i*.154)-8
     text(l,v,title,10,dim,align,col)
     line(l,v+6,x+sign*Math.sqrt((outer+5)**2-(v+6-y)**2),v+6)
     text(l,v+17,value,13,rwr&&!right?amber:green,align,col)
    })
   }
   if(rwr)for(let i=0;i<10;i++)box(9+i*(col-4)/10,h*.63+15,(col-4)*.068,5,i<7?amber:edge)
   band(4,w-4,h*.81)
   strip(h*.862,rwr?[['AIR','1'],['SAM','1'],['OTH','1'],['MSL','0']]:[['TGT FT',card?'8400':'--'],['VC KT',card?'+120':'--']])
   line(6,h*.90,6+span,h*.90)
   strip(h*(rwr?.948:.935),rwr?cmNames.map((n,i)=>[n,fl[i]]):[['M','0.48'],['FUEL',a.fuel+'%'],[sensor,status]],rwr)
   if(!rwr)for(let i=0;i<10;i++)box(6+i*span/9.68,h-10,span*.68/9.68,5,i<Math.round(a.fuel/10)?green:edge)
   if(card){
    box(w-104,h*.905-22,98,44,edge,false)
    ;['AIR 01','BRG 040°','RNG 19 KM'].forEach((s,i)=>text(w-97,h*.905-12+i*12,s,9,dim,'left'))
   }
 }else{
  const outer=r+9,col=Math.min(77,x-outer-14)
  function rail(side,rows){
   for(const v of rows)band(side<0?4:w-4,x+side*Math.sqrt(outer**2-(v-y)**2),v,-side)
   arc(x,y,outer,bright,1,side<0?104:-76,side<0?256:76)
  }
  rail(-1,dividers)
  rail(1,dividers)
  const [first,second,third]=dividers.slice(1).map((v,i)=>(v+dividers[i])/2)
   function underline(v,right=false){
    const reach=Math.sqrt((outer+5)**2-(v-y)**2)
    line(right?w-10:10,v,x+(right?reach:-reach),v)
   }
   function block(v,label,value,right=false,ink=green){
   const l=right?w-10:10,align=right?'right':'left'
    text(l,v,label,10,dim,align,col);underline(v+7,right)
   text(l,v+18,value,14,ink,align,col)
  }
   function gauge(v,n,c){
    const step=rwr?col/10:(x-Math.sqrt((outer+5)**2-(v-y)**2)-10)/9.68
    for(let i=0;i<10;i++)box(10+i*step,v,step*.68,5,i<n?c:edge)
   }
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
    block(first-9,'PRIMARY','SAM',false,amber);text(10,first+21,'LOCK',12,amber,'left')
   block(second-17,'SIGNAL','72%',false,amber);gauge(second+15,7,amber)
   block(third-9,'REL BRG','028°',false,amber)
    text(10,238,'CONTACTS',10,dim,'left',col);underline(245)
   ;['AIR   1','SAM   1','UNK   1','MSL   0'].forEach((t,i)=>text(10,256+16*i,t,12,i===1?amber:green,'left',col))
    block(first-9,'DECOY','RDY',true);block(second-17,'MODE','MAN',true)
   block(third-9,'CM SEL',cmNames[selected],true)
   const width=Math.max(65,col+8),pitch=Math.min(21,(y+outer*Math.sin(76*Math.PI/180)-230.5)/4)
   cmNames.forEach((name,i)=>{
    const v=230.5+pitch*(i+.5),ink=i===selected?dark:a.cm[i]==null?edge:green
    const half=Math.min(9,pitch*.45)
    if(i===selected)selectedSide(g,x,y,outer,v-half,v+half,w-6)
    text(w-width-3,v,name,11.5,ink,'left');text(w-10,v,fl[i],11.5,ink,'right')
   })
  }
 }
 return canvas
}

// Half outlines traced schematically from the rear views. Centerline at x=0.
const shapes={
 'CI-22':'M0 -14Q5 -14 10 -6H39L42 -12H94L99 -10L96 -1H91L89 -9H72L67 -4H52L55 2L51 20L47 10L32 8L31 0H12L7 13H0 M0 -31H41L53 3H46L38 -28H0',
 'T/A-30':'M0 -19Q5 -19 7 -14L32 -11L45 -48L48 -49L38 -11L98 -10V-8L60 -7L58 -3L36 -4L35 2L86 3L82 5L34 5L25 17L24 9L12 11H0',
 'VT-7':'M0 -48H2L3 -13L14 -9L28 -7L97 0V3L30 -3L25 8L12 11L7 18H0 M0 -36H6L5 -34H0',
 'A-19':'M0 -24L38 -33L41 -38L45 -37L60 0L95 -8L98 -6L97 -3L65 3L58 5L54 2L34 4L30 7H0 M5 -20L39 -30L52 -3L10 -3Z',
 'FS-12':'M0 -49L2 -47L3 -17Q10 -15 16 -9L40 -2L96 -1L99 1L94 2H62L63 9L42 10L39 3L24 7L19 11L12 11L8 14H0',
 'FS-20':'M0 -21Q5 -21 9 -15L25 -10L54 -47L57 -48L28 -8L95 -5L99 -2L38 -3L24 5L17 14H0',
 'KR-67':'M0 -18L5 -12L10 -10L15 -12L28 -12L35 -5H42L86 -44L92 -46L48 -3L96 -2L99 0L64 2L66 13L52 19L35 13L34 6L23 10L7 8L3 11H0',
 'EW-25':'M0 -17H2L3 -10L16 -8L59 -14L48 -43L53 -49L70 -3H84L90 -5L98 -2V0H29L21 11L12 10L6 12H0 M18 -6L61 -11L64 -4H29Z',
 'SFB-81':'M0 -9L9 -11L11 -14H19L29 -2L83 -3L92 -12L99 -13L94 -4L85 -1L44 1L36 7H0 M19 -13L30 -14L44 1H39Z',
 'C-75':'M0 -4L9 -3L15 -6L21 -25L17 -5L44 -2L90 -1L97 -13L99 -14L96 -3L92 1H46L43 4H31L29 1L16 0L11 10H0',
 'AB-4':'M0 -9L20 -6L28 -16L23 -5L33 -1L98 -2V0L32 2L16 5H0'
}
function rearModel(id,{g,path,arc,line}){
 g.lineJoin='round'
 const detail=d=>path(d,bright,null,1)
 const vent=d=>path(d,green,dark,1.1)
 function exhaust(x,y,r){
  g.beginPath();g.arc(x,y,r,0,Math.PI*2);g.fillStyle=dark;g.fill()
  arc(x,y,r,green,1.25);arc(x,y,r*.72,bright,1)
  for(let i=0;i<16;i++){
   const t=i*Math.PI/8,u=Math.cos(t)*r,v=Math.sin(t)*r
   line(x+u*.76,y+v*.76,x+u*.95,y+v*.95,edge,1)
  }
 }
 for(const side of [-1,1]){
  g.save();g.scale(side,1)
  path(shapes[id],green,'#0b281d',1.45)
  switch(id){
   case 'CI-22':
    detail('M40 -29L49 2L51 18M31 0L46 2L47 10M12 -1H31M53 -9H72')
    vent('M44 1L53 0L52 5H44Z');break
   case 'T/A-30':
    detail('M0 -2H8L14 -12L34 -10L38 -22M34 4L28 9')
    exhaust(22,0,8.5);break
   case 'VT-7':
    path('M7 0L13 0L56 21L50 20Z',green,'#103b29')
    detail('M10 -6L23 -4L20 3M3 -12L11 -8');arc(96,1,2,green);break
   case 'A-19':
    detail('M0 -18L8 -10V1H0M41 -32L56 2M62 -2L94 -6')
    g.translate(27,-13)
    for(let i=0;i<8;i++){
     g.rotate(Math.PI/4);path('M4 0Q7 -4 15 -2Q14 2 4 2Z',green,'#114b31',1)
    }
    exhaust(0,0,5);break
   case 'FS-12':
    detail('M12 -8L42 1L38 4L16 7M43 0L59 1L61 8M18 -6L34 -9L31 -7L23 -5')
    arc(96,1,1.8,green);break
   case 'FS-20':
    detail('M0 -15Q10 -16 25 -8L18 -5L17 12M28 -6L41 -4L22 1L17 10M0 11H15L20 6')
    vent('M0 -10H16V10H0');break
   case 'KR-67':
    vent('M9 -6L14 -8H29L33 -5V5L27 7H12L9 5Z')
    detail('M10 4H32M0 4H6L9 0M36 0L45 2L63 1M38 5L39 12L52 17L64 12L62 3M45 6L46 12M54 6L55 13');break
   case 'EW-25':
    detail('M0 -3H7L9 -9L19 -5L13 4L9 10M59 -14L67 -2M36 -3L42 -1')
    vent('M13 1L16 -1H21L20 10H13Z');line(17,0,17,10,edge);break
   case 'SFB-81':
    path('M10 -13L21 -14L34 0H10Z',green,'#103728')
    vent('M15 -7H22L27 -2H15Z')
    detail('M0 -6L9 -8L11 0H42M30 -13L40 0M64 -2L83 -1');break
   case 'C-75':
    detail('M0 -1H7L11 9M0 7H10M14 -4L11 5M18 -3L29 0')
    for(const x of [22,34,40])exhaust(x,2,2.4)
  }
  g.restore()
 }
 if(id==='FS-12')exhaust(0,0,15)
 if(id==='FS-20')exhaust(0,0,11)
 if(id==='CI-22'){exhaust(0,0,9);arc(0,0,3,green)}
 if(id==='VT-7'){
  vent('M-5 -6H5V6H-5Z M-7 9H7L5 16H-5Z')
 }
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
function stores(a,img,ratio,weapon,overlay){
 const w=300,h=w/ratio,portrait=h>215
 const p=pen(w,h),{canvas,g,line,text,path,box,arc}=p
 const racks=a.racks.map(s=>s.split(':')),fixed=a.gun?.[0]===weapon
 const count=fixed?a.gun[1]:racks.reduce((n,[id,v])=>id===weapon?n+Number(v):n,0)
 if(a.id==='AB-4')return weaponStrip(a,img,weapon,count)
 const split=h*(portrait?.59:.70)
 {
  g.save();g.translate(150,split*.47)
  const k=Math.min(1.39,split/114)
  g.scale(k,k)
  rearModel(a.id,p)
  if(overlay)overlay(p)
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
    const root=Math.abs(x)<20?({'FS-12':16,'VT-7':18,'EW-25':12}[a.id]||10):
     ({'CI-22':-9,'FS-20':-3,'EW-25':0,'SFB-81':-1}[a.id]??0)
    line(x,root,x,y-9,c);arc(x,y-12,2.4,c)
   badge(x,y,/^\d+ MM/.test(id)?'G':v,id===weapon)
  })
  if(a.gun)badge(a.id==='CI-22'?-65:['FS-12','VT-7'].includes(a.id)?-23:0,-40,a.id==='EW-25'?'L':'G',fixed)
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
