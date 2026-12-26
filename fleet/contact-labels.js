// Simulated 09B label studies. No game or network access.
const contactStyles=[
 ['Direct','Red numerals','Speed above and altitude below, in the same color as the hostile symbol.'],
 ['Selection contrast','White selected · coral others','The selected pair is larger and brighter. Other tracks keep smaller coral numbers.'],
 ['Explicit units','KT / FT','Thin selection ring · Secondary readings match each hostile symbol'],
 ['Offset pair','Short leader','A short leader keeps both values clear of the motion line and selection ring.']
]

function contactReadings(t,now){
 if(!t.hostile||!t.aircraft||!t.live||!t.located||t.passive||!t.visible)return []
 // A retained contact or cached velocity alone is insufficient. Test each
 // measurement independently and never carry a value across a loss.
 const fresh=(v,stamp)=>Number.isFinite(v)&&now>=stamp&&now-stamp<4
 const values=[]
 if(fresh(t.speed,t.speedAt))values.push({sign:-1,value:air(t.speed),unit:metric()?'KM/H':'KT'})
 if(fresh(t.alt,t.altAt))values.push({sign:1,value:heightValue(t.alt),unit:metric()?'M':'FT'})
 return values
}

// Approximate the lighter SDF weight at the same cap height. Trim only
// the glyph mask, leaving the underlying terrain and vector untouched.
const thinGlyph=document.createElement('canvas')
thinGlyph.width=256;thinGlyph.height=64
const glyph=thinGlyph.getContext('2d')
function thinReading(g,value,x,y){
 glyph.setTransform(4,0,0,4,128,32)
 glyph.clearRect(-32,-8,64,16)
 glyph.font=g.font;glyph.textAlign='center';glyph.textBaseline='middle'
 glyph.fillStyle=g.fillStyle;glyph.fillText(value,0,0)
 glyph.globalCompositeOperation='destination-out'
 glyph.lineWidth=.25;glyph.strokeText(value,0,0)
 glyph.globalCompositeOperation='source-over'
 g.drawImage(thinGlyph,x-32,y-8,64,16)
}
function drawContactLabels(p,style,s){
 const {g,line,path,arc}=p
 const {x,y,angle,d,valid,speed,hdg,k,state,time}=s
 const scope=$('scope').selectedIndex
 const now=100+time
 const primary={x,y,selected:state!==4,hostile:true,aircraft:true,visible:state!==6,
  live:state!==1,located:state!==6,passive:state===2,
  speed:state===3?null:speed,alt:state===5?null:+$('alt').value,speedAt:now,altAt:now}
 const tracks=[primary]
 const occupied=[[c,cy,9,12],[44,47,38,19],[w-44,47,38,19],[44,269,38,20],[w-44,269,38,20]]
 const reserve=(u,v,a,b)=>occupied.push([u,v,a,b])
 if(primary.visible)reserve(x,y,primary.selected?11:6,primary.selected?11:6)
 for(let i=0;i<4;i++){
  const a=(90*i-hdg)*rad
  reserve(c+Math.sin(a)*(r-14),cy-Math.cos(a)*(r-14),6,7)
 }
 // Positions are defined at the reference heading and 10 km scale.
 const traffic=[
  [-80,-35,365,12640,42], [18,-69,482,9250,142], [91,5,316,3810,-38],
  [-44,62,273,6600,127,'stale'],[-13,-30,0,0,15,'friendly'],
  [-113,20,0,0,100,'friendly'],[55,-38,0,0,-12,'friendly']
 ]
 if($('traffic').checked)traffic.push(
  [-61,-4,413,5100,160],[-46,-29,520,7800,95],[-28,-63,365,2640,39],
  [24,-34,394,11130,70],[58,34,270,4720,44],[83,59,330,1090,118],
  [104,-53,390,8950,-20,'passive'],[-9,47,0,0,65,'friendly'],
  [9,82,0,0,120,'friendly'],[-82,47,0,0,44,'friendly'],[80,-19,0,0,28,'friendly'])
 const a=(226-hdg)*rad
 for(const [u,v,kt,ft,course,kind] of traffic){
  const dir=course*rad,dist=kind?0:kt*.000514444*time
  const east=u/12.55+dist*Math.cos(dir),south=v/12.55+dist*Math.sin(dir)
  const px=c+k*(east*Math.cos(a)-south*Math.sin(a)),py=cy+k*(east*Math.sin(a)+south*Math.cos(a)+(s.own||0))
  if(px<4||px>w-4||py<26||py>290)continue
  const friendly=kind==='friendly',stale=kind==='stale',passive=kind==='passive'
  reserve(px,py,6,6)
  g.save();g.translate(px,py);g.rotate(dir+a+Math.PI/2)
  if(friendly)arc(0,0,4.6,'#82e1fa',1.45,190,350)
  else path('M-5 2L0 -3L5 2',stale||passive?'#ad7770':hostile,null,1.7)
  g.restore()
  tracks.push({x:px,y:py,selected:false,hostile:!friendly,aircraft:true,visible:true,
   live:!stale,located:true,passive,speed:kt,alt:ft,speedAt:now,altAt:now})
 }
 const centered=style===2
 if(s.tactical){
  reserve(44,243,40,9);reserve(w-44,243,40,9)
 }
 if(s.adaptive){
  const priority=t=>t.selected?-1:Math.hypot(t.x-c,t.y-cy)
  tracks.sort((a,b)=>priority(a)-priority(b))
 }
 if(valid&&(!centered||s.adaptive))for(let t=12;t<=d;t+=3)reserve(x+t*Math.cos(angle),y+t*Math.sin(angle),1,1)
 const overlap=([u,v,hw,hh])=>u-hw<5||u+hw>w-5||v-hh<27||v+hh>289||
  occupied.some(([a,b,m,n])=>Math.abs(u-a)<m+hw&&Math.abs(v-b)<n+hh)
 let count=0
  for(const t of tracks){
   if(s.adaptive&&count>=6)break
  if(scope===2||scope===1&&!t.selected)continue
  const readings=contactReadings(t,now)
  if(!readings.length)continue
  const size=centered ? .81*(t.selected?11:9.5) : t.selected?12:style===0?10:9.5
  const ink=t.selected&&centered?($('readoutColor').selectedIndex===0?vectorInk():green):
   centered?hostile:t.selected&&style!==0?'#fff5cf':style===0?'#ff7463':'#ffa093'
  g.save()
  g.font=`${size}px Chakra, sans-serif`;g.textAlign='center';g.textBaseline='middle'
  g.lineJoin='round';g.lineWidth=2.6;g.strokeStyle='#041011';g.fillStyle=ink
  const labels=readings.map(q=>({...q,text:q.value+(style===2?' '+q.unit:'')}))
  const half=Math.max(...labels.map(q=>g.measureText(q.text).width))/2+1
  const height=size*.46+1
  const offset=style===3?size*.59:(t.selected?12:7)+height
  const shift=half+(t.selected?17:11)
  const sign=t.selected&&Math.cos(angle)>0?-1:1
  const trials=centered?[0]:style===3?[sign*shift,-sign*shift]:[0,sign*half*.6,-sign*half*.6,sign*half,-sign*half]
  // Give the selected aircraft first choice; discard crowded secondary
  // labels before they can cover another aircraft, the compass or the arrow.
  for(const dx of trials){
   const boxes=labels.map(q=>[t.x+dx,t.y+q.sign*offset,half,height])
   if(centered&&t.selected){
    if(boxes.some(([u,v,m,n])=>u-m<5||u+m>w-5||v-n<27||v+n>289))continue
   }else if(boxes.some(overlap))continue
   if(style===3){
    const side=Math.sign(dx)
    line(t.x+side*(t.selected?11:6),t.y,t.x+dx-side*half,t.y,ink,1)
    g.fillStyle=ink
   }
   boxes.forEach(([u,v,m,n],j)=>{
    g.strokeStyle='#041011';g.lineWidth=2.6
    if(centered)thinReading(g,labels[j].text,u,v)
    else {g.strokeText(labels[j].text,u,v);g.fillText(labels[j].text,u,v)}
    reserve(u,v,m,n)
   })
   count++
   break
  }
  g.restore()
 }
 p.canvas.dataset.labeled=count
}
