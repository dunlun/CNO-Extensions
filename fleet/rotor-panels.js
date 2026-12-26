// Preview values transcribed from the three cockpit and loadout references.
const loadouts={
 'UH-90':[['AT-145',4,'R PYL'],['AGM-48',12,'FWD'],['12.7 MM',100,'DOOR']],
 'SAH-46':[['30 MM ROT',750,'CHIN'],['AGM-48',4,'BAY'],['AGR-18',21,'STUB'],['IRM-S1',2,'L TIP'],['EYEBALL II',2,'R TIP']],
 'VL-49':[['IRM-S1',2,'R PYL'],['12.7 ROT',1000,'FLOOR']]
}
function enginePage(id){
 const uh=id==='UH-90',vl=id==='VL-49'
 const rows=vl?['FL','RL','RR','FR'].map(s=>[s+' TURBINE',97,741.5]):
  uh?[['L TURBINE',98,263.6],['LOWER SHAFT',103,237.9],['L FAN',100,25.7],
      ['R TURBINE',98,263.6],['UPPER SHAFT',103,237.9],['R FAN',100,25.7]]:
     [['L TURBINE',97,129.2],['R TURBINE',97,129.2],['TAIL DUCT',96,1]]
 const width=vl?360:240
 const p=pen(vl?1440:uh?480:240,vl?138:378)
 rows.forEach(([label,rpm,power],i)=>{
  const thrust=label==='TAIL DUCT'
  p.g.save()
  p.g.translate(vl?width*i:width*Math.floor(i/3),vl?0:i%3*126)
  p.box(1,1,width-2,vl?136:124,edge,false)
  p.text(10,12,label,14,green,'left')
  p.text(width-10,12,'NOMINAL',12,dim,'right')
  p.band(5,width-5,25)
  dial(p,60,78,46,'RPM',rpm+'%',rpm/110)
  dial(p,180,78,46,thrust?'kN':'kW',power.toFixed(1),power/(vl?1000:thrust?5:label.endsWith('FAN')?40:400))
  if(vl)dial(p,300,78,46,'PROP','97.6%',.976)
  p.g.restore()
 })
 return p.canvas
}
function utilityPower(){
 const p=pen(300,192)
 dial(p,150,79,56,'HEAT','1.1',.55)
 for(const [x,name,v] of [[48,'FUEL',50],[252,'COLL',62]]){
  p.text(x,15,name,15,dim)
  for(let i=0;i<20;i++)p.box(x-20,115-4.5*i,40,3.2,i<v/5?green:edge)
  p.text(x,134,v+'%',19)
 }
 p.band(5,295,151);p.text(12,172,'MASS  9.2 t',16,green,'left')
 p.text(288,172,'TWR  0.49 kW/kg',16,green,'right')
 return p.canvas
}
function rearView(p,id){
 const {g,path,line,arc}=p
 const uh=id==='UH-90',vl=id==='VL-49'
 function fan(x,y,r){
  g.save();g.translate(x,y)
  arc(0,0,r,green,2);arc(0,0,r-3,edge)
  for(let i=0;i<6;i++){
   g.rotate(Math.PI/3)
   path(`M2 -2 Q${r*.6} -6 ${r-4} 0 L${r-6} 3 L2 2Z`,bright,'#174332',1)
  }
  arc(0,0,3,green,2);g.restore()
 }
 for(const s of [-1,1]){
  g.save();g.scale(s,1)
  if(vl){
   path('M0 -19L33 -24L54 -13L128 -12L146 -20L144 -3L50 4L46 28L35 30H0',green,'#0c3025',2)
   path('M0 -12H31L39 4L34 24H0 M0 -5H24L29 16H0 M51 -7H110',bright)
   path('M115 -33L119 -44H130L135 -33V17L130 35H120L115 17Z',green,'#0b261e',2)
   line(65,-34,184,-34,green,2);line(89,-31,160,-31,bright)
   line(39,30,39,39,green,5)
  }else if(uh){
   path('M0 -20H19L32 -5L68 -4L85 -10L88 8L36 12L27 32H0',green,'#0b3023',2)
   path('M0 -10H17L24 0V22H0 M0 26H24 M13 -21L10 -28H0',bright)
   fan(67,3,21)
   path('M89 -18L94 -19V23H90Z',green,'#133b29')
   line(24,30,24,39,green,4)
  }else{
   path('M0 -25L10 -22L21 -6L70 4L82 1L86 9L62 13L16 6L11 29H0',green,'#0a3023',2)
   path('M0 -19L11 -11L13 3L6 18H0 M15 -6L22 6M28 0L71 8',bright)
   path('M42 8V17H55V10 M72 9V16H82V9',green,'#143a2c')
   line(13,17,19,32,bright,2);line(19,30,19,38,green,4)
  }
  if(!vl){
   line(0,-44,0,-20,green,4)
   for(const v of uh?[-44,-33]:[-44]){
    line(0,v,112,v+2,green,2);line(0,v+2,32,v+3,bright,2)
   }
  }
  g.restore()
 }
 if(!uh&&!vl)fan(0,-4,10)
}
function weaponPage(id,index,projection){
 const vl=id==='VL-49',uh=id==='UH-90',w=vl?540:300
 const p=pen(w,360),{g,text,box,line,path,band}=p
 const [weapon,count,station]=loadouts[id][index]
 const stations=vl?['L ECM','FLOOR','BAY','R PYL']:uh?['L ECM','DOOR','FWD','AFT','R PYL']:['L TIP','STUB','BAY','CHIN','R TIP']
 text(11,15,id,15,green,'left');text(w-11,15,'STORES',14,dim,'right')
 band(5,w-5,30)
  if(projection)projection(p,w)
  else {g.save();g.translate(w/2,89);rearView(p,id);g.restore()}
 const points=vl?[-67,0,26,67]:uh?[-41,-25,0,18,41]:[-78,-49,-8,0,78]
 const cell=(w-16)/stations.length
 stations.forEach((s,i)=>{
  const active=s===station,x=8+(i+.5)*cell,c=active?green:edge
  const tx=w/2+points[i],ty=uh?107:vl?114:109
  path(`M${tx} ${ty}V${ty+10}L${x} 149V156`,c,null,active?2:1)
  box(tx-3,ty-3,6,6,c,active)
  box(x-cell/2+2,155,cell-4,28,c,active)
  text(x,169,s,13,active?dark:dim,'center',cell-8)
 })
 band(5,w-5,198)
 text(14,220,'WEAPON',14,dim,'left');text(w-14,220,'QTY',14,dim,'right')
 text(14,248,weapon,25,green,'left');text(w-14,248,count,28,green,'right')
 g.save();g.translate(w/2,284)
 if(weapon.includes('ROT')||weapon.includes('MM')){
  path('M-87 -4H12V-9H54L60 -5H78V6H58L52 10H12V4H-87Z',green,'#113b2a',2)
  path('M-86 0H10 M-77 -5V5 M-32 -5V5 M22 -8V9 M48 -8V9 M60 0H77',bright)
 }else if(weapon==='EYEBALL II'){
  path('M-42 0L0 -5L42 0L8 4L0 10L-8 4Z M-24 0L-29 -11H-22L-18 0 M24 0L29 -11H22L18 0',green,'#143d2b')
 }else{
  const fin=weapon==='AGM-48'?16:weapon==='AGR-18'?6:11
  path(`M-85 0L-69 -5H-24L-7 -${fin}H0L-5 -5H56L71 -12H77V12H71L56 5H-5L0 ${fin}H-7L-24 5H-69Z`,green,'#103b29',1.8)
  path('M-62 -5V5M-57 -5V5M41 -5V5M-22 0H74',bright)
 }
 g.restore()
 line(8,309,w-8,309)
 const [flare,ecm]=profiles[id].cm
 text(13,333,'FLARE  '+flare,17,green,'left');text(w-13,333,'ECM  '+ecm+'%',17,green,'right')
 return p.canvas
}
// Cut the detail canvases at bezel boundaries; preserve physical status keys.
function projectInstruments(id,engines,weapon){
 function slice(canvas,x,y,w,h,points){
  const cut=document.createElement('canvas')
  cut.width=w*3;cut.height=h*3
  cut.getContext('2d').drawImage(canvas,-x*3,-y*3)
  place(cut,points)
 }
 if(id==='UH-90'){
  slice(engines,0,0,240,378,[770,119,972,104,970,382,775,408])
  slice(engines,240,0,240,378,[999,101,1183,88,1176,357,998,379])
  slice(weapon,0,0,300,200,[36,138,262,123,274,276,51,294])
  place(utilityPower(),[52,296,274,278,286,424,68,451])
  slice(weapon,0,200,300,160,[69,471,285,447,295,555,82,586])
 }else if(id==='SAH-46'){
  place(engines,[61,289,261,288,281,598,86,600])
  place(weapon,[911,288,1100,288,1085,514,901,517])
 }else{
  const strips=[[396,544,607,487,621,585,413,650],[632,480,809,433,819,523,645,578],
    [831,426,982,386,990,471,840,517],[999,382,1129,344,1136,424,1006,467]]
  strips.forEach((corners,i)=>slice(engines,i*360,0,360,138,corners))
 }
}
