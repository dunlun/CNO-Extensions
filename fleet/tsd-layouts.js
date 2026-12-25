// Additional simulated TSD studies. All distances on the map are in km.
function drawStudy(mode,s,tools,polar,at){
 const {g,line,arc,box,text,path,band}=tools
 const {heading,up,brg,base,exact,located}=s
 const rose=mode===3,motion=mode===4||mode===11,profile=mode===5,forward=mode===6,course=mode===7,wide=mode>=8
 const tape=mode===9,corners=mode===10,intercept=mode===11,vertical=mode===12,home=mode===13,clear=mode===14
 const top=corners||clear?26:tape?58:49,bottom=corners?316:vertical?229:intercept||home?273:290
 const half=(bottom-top)/2
 const cx=210,cy=profile?129:wide?top+half:166,r=profile?99:wide?half-7.5:130
 const offset=forward?56:0,scale=(r+offset)/range
 const [ox,oy]=polar(heading,-offset)
 const [tx,ty]=polar(348,19.2),[ax,ay]=polar(heading,.15),[vx,vy]=polar(168,.085)
 const dx=vx-ax,dy=vy-ay
 const seconds=Math.max(0,-(tx*dx+ty*dy)/(dx*dx+dy*dy))
 const miss=Math.hypot(tx+seconds*dx,ty+seconds*dy)
 const primary=located?fmt(348):'--'
 const baseBearing=base<3?fmt(brg):'--'
 const deviation=base===1?0:12.4*Math.sin((60-brg)*rad)
 const runway=base<2
 const pointer=(a,ink)=>at(0,0,a-up,()=>path(`M-5 ${-r+1}L0 ${-r+9}L5 ${-r+1}Z`,ink,ink,1))
 function dash(fn){g.save();g.setLineDash([4,3]);fn();g.restore()}
 // Intersect a bearing from the offset aircraft with the circular map edge.
 function edgeDistance(a){
   const [u,v]=polar(a,1),dot=ox*u+oy*v
   if(wide)return Math.min(206/Math.abs(u),half/Math.abs(v))
   return Math.sqrt(r*r-ox*ox-oy*oy+dot*dot)-dot
 }
 function marker(a,km,ink,draw){
   const limit=edgeDistance(a),off=km*scale>limit+.001
   const [x,y]=polar(a,Math.min(km*scale,limit-(rose?23:wide?16:11)))
   if(off)at(x,y,a-up,()=>path('M-6 3L0 -5L6 3',ink,null,2))
   else at(x,y,0,draw)
 }
 function field(right,row,label,value,ink=green){
   const y=(profile?41:49)+row*(profile?49:63),x=right?410:10,align=right?'right':'left'
   const reach=Math.sqrt(Math.max(0,(r+10)**2-(y+7-cy)**2))
   text(x,y,label,10,dim,align,profile?88:60)
   line(x,y+7,cx+(right?reach:-reach),y+7,edge)
   text(x,y+21,value,profile?14:15,ink,align,profile?88:60)
 }
 if(!wide){
   for(const side of [-1,1]){
     const outer=r+7
     for(const y of profile?[28,77,126,175]:[32,95,158,221]){
       const reach=Math.sqrt(outer**2-(y-cy)**2)
       band(cx+side*206,cx+side*reach,y,-side)
     }
     arc(cx,cy,outer,bright,1,side<0?103:-77,side<0?257:77)
   }
 }
 g.save();g.translate(cx,cy);g.beginPath()
 if(wide)g.rect(-206,-half,412,2*half)
 else g.arc(0,0,r,0,Math.PI*2)
 g.clip()
 at(ox,oy,-up,()=>{
   const size=terrain.width*scale/terrainScale
   g.drawImage(terrain,-size/2,-size/2,size,size)
 })
 if(course)box(-r,-r,r*2,r*2,'#02110c99')
 if(wide&&!clear&&!corners){
   at(0,0,-up,()=>{
     for(let i=-5;i<=5;i++){
       line(i*r/2,-260,i*r/2,260,'#254e43',.65)
       line(-260,i*r/2,260,i*r/2,'#254e43',.65)
     }
   })
   dash(()=>arc(0,0,r,dim,1))
 }
 if(!course)for(let j=1;j<=3;j++)if(!clear||j===2)arc(ox,oy,(r+offset)*j/4,corners?'#40805d':'#326952',.8)
 const rimInk=dim
 if(corners)dash(()=>arc(0,0,r,rimInk,1))
 if(rose||course){
   for(let a=0;a<360;a+=5){
     const major=a%30===0
     at(0,0,a-up,()=>line(0,-r,0,-r+(major?9:a%10===0?6:3),major?green:dim,major?1.5:.85))
     if(major){
       const [x,y]=polar(a,r-17)
       text(x,y,({0:'N',90:'E',180:'S',270:'W'})[a]||String(a/10).padStart(2,'0'),10,a%90?dim:white)
     }
   }
   pointer(heading,green)
   if(rose&&located)pointer(348,amber)
   if(rose&&base<3)pointer(brg,cyan)
 }else if(!corners){
   const [nx,ny]=polar(0,r-9);text(nx,ny,'N',10,white)
 }
 g.save();g.translate(ox,oy)
 if(!course){
   at(0,0,heading-up,()=>{
     const span=r+offset
     if(forward){
       g.beginPath();g.moveTo(0,0);g.arc(0,0,span,-120*rad,-60*rad);g.closePath()
       g.fillStyle='#57ff9416';g.fill()
       for(const side of [-1,1])line(0,0,side*span*.5,-span*.866,bright,1)
       dash(()=>line(0,-13,0,-span,green,1))
       for(let i=1;i<=3;i++)at(-6,-span*i/4,up-heading,()=>text(0,0,String(range*i/4),9,dim,'right'))
     }else if(!motion)line(0,-13,0,-Math.min(52,span),green,1.3)
   })
 }
 if(base<3){
   if(home){
     const [x,y]=polar(brg,12.4*scale)
     line(0,0,x,y,cyan,1.3)
     if(runway)at(x,y,60-up,()=>{
       dash(()=>line(0,0,0,35*scale,cyan,1.4))
       for(let n=1;n<=7;n++)line(-4,n*5*scale,4,n*5*scale,cyan,1.3)
     })
   }
   if(course&&runway){
     // Cyan bar is displaced toward the runway centerline, 0.5 km per dot.
     at(0,0,60-up,()=>{
       line(0,-108,0,-45,cyan,2);line(0,45,0,108,cyan,2)
       path('M-8 -87L0 -105L8 -87',cyan,null,2.4)
       for(let n=-4;n<=4;n++)if(n)arc(15*n,0,2,dim,1)
       const bar=-deviation*30
       line(bar,-38,bar,38,cyan,3)
       for(const sign of [-1,1])line(bar-5,sign*38,bar+5,sign*38,cyan,2)
     })
   }else{
     if(rose){const [x,y]=polar(brg,Math.min(12.4*scale,r-23));dash(()=>line(0,0,x,y,cyan,1))}
     marker(brg,12.4,cyan,()=>at(0,0,60-up,()=>{
       if(runway){box(-3,-8,6,16,cyan,false);line(0,-6,0,6,cyan)}
       else arc(0,0,5,cyan,1.6)
     }))
   }
 }
 for(const [a,d,friend] of [[238,24,true],[297,13,true],[126,28,false],[174,16,false],[85,36,true]]){
   const [x,y]=polar(a,d*scale)
   if(wide?(Math.abs(x)>196||Math.abs(y)>half-9):d*scale>edgeDistance(a)-(rose||course?27:9))continue
   at(x,y,0,()=>friend?arc(0,0,4,cyan,1.7):path('M0 -6L5 0L0 6L-5 0Z',red,null,1.6))
 }
 if(located){
   if(intercept){
     const [x,y]=polar(348,Math.min(19.2*scale,edgeDistance(348)-16))
     line(0,0,x,y,amber,1.1)
   }
   if(motion&&exact&&19.2*scale<=edgeDistance(348)-16){
     const x=tx*scale,y=ty*scale,u=x+dx*60*scale,v=y+dy*60*scale
     dash(()=>line(x,y,u,v,amber,1.7))
     arc(u,v,4,amber,1.7)
     at(x,y,Math.atan2(dx,-dy)/rad,()=>{for(const t of [20,40]){
       const length=Math.hypot(dx,dy)*t*scale
       line(-3,-length,3,-length,amber,1.5)
     }})
   }
   if(rose){
     const [x,y]=polar(348,Math.min(19.2*scale,r-24))
     line(0,0,x,y,amber,1.15)
   }
   marker(348,19.2,amber,()=>{
     path('M0 -7L6 0L0 7L-6 0Z',amber,null,1.9)
     if(wide||forward)path('M-6 -11H-11V-6M6 -11H11V-6M-6 11H-11V6M6 11H11V6',amber,null,1.4)
     if(exact&&!motion){const [u,v]=polar(168,16);line(0,0,u,v,amber,1.1)}
   })
 }
 at(0,0,heading-up,()=>path('M0 -11L3 -2L11 3L11 5L2 3L2 8L5 10H-5L-2 8V3L-11 5V3L-3 -2Z',green,green,.7))
 g.restore();g.restore()
 function row(y,values,size=11,ink=green){
   values.forEach((v,i)=>text((i+.5)*420/values.length,y,v,size,Array.isArray(ink)?ink[i]:ink,'center',420/values.length-7))
 }
 const flight=['HDG '+fmt(heading),'282 KT','12 450 FT','FUEL 68%',range+' KM']
 const target=[s.id,'BRG '+primary,s.rng,'VC '+s.vc,'ALT '+s.alt]
 const colors=[amber,amber,amber,dim,dim]
 if(corners){
   // Leave the orientation or missile annunciator clear inside the raised header.
   const span=s.alert?80:64
   for(const side of [-1,1]){
     const x=cx+side*span
     band(cx+side*206,x,23,-side)
     line(x,23,x-side*17,2,bright,1.8)
     for(const inset of [12,22])line(x-side*inset,20,x-side*(inset+9),7,green,2)
   }
   line(cx-span+17,2,cx+span-17,2,bright,1.8)
   line(cx-span,23,cx+span,23,edge)
   for(const [i,label] of ['N','E','S','W'].entries()){
     const [u,v]=polar(i*90,1)
     line(cx+u*(r-5),cy+v*(r-5),cx+u*(r+4),cy+v*(r+4),rimInk,1.6)
     text(cx+u*(r-14),cy+v*(r-14),label,11,rimInk)
   }
   // Concentric rails keep a constant radial gap to the dashed range ring.
   const railRadius=r+35
   for(const [x,y,first,second,ink] of [
     [9,31,fmt(heading),'282 KT',green],[411,31,range+' KM','12 450 FT',green],
     [9,278,s.id,s.rng,amber],[411,278,'BRG '+primary,'VC '+s.vc,amber]
   ]){
     const sign=x<210?1:-1,align=sign===1?'left':'right'
     g.save()
     const join=sign*(cx-x)-Math.sqrt(railRadius**2-(cy-y)**2)
     const end=sign*(cx-x)-Math.sqrt(railRadius**2-(cy-y-31)**2)
     g.translate(x,y)
     g.scale(sign,1)
     g.lineJoin='round'
     path(`M0 31V0H${join} A${railRadius} ${railRadius} 0 0 0 ${end} 31`,ink,null,1.35)
     g.restore()
     text(x+sign*5,y+10,first,13,ink,align,65)
     text(x+sign*5,y+25,second,11,dim,align,65)
   }
   return
 }
 if(tape){
   band(4,416,55);band(4,416,292)
   for(let d=-60;d<=60;d++){
     const a=(heading+d+360)%360,x=210+d*2.35
     if(a%5)continue
     line(x,51,x,a%15?47:43,dim)
     if(!(a%15)&&Math.abs(d)>13)text(x,36,fmt(a).slice(0,3),10,dim)
   }
   for(const [a,ink,ok] of [[348,amber,located],[brg,cyan,base<3]]){
     const d=(a-heading+540)%360-180
     if(ok&&Math.abs(d)<=60)at(210+d*2.35,48,0,()=>path('M-4 3L0 -4L4 3Z',ink,ink))
   }
   box(186,24,48,18,green,false);text(210,33,fmt(heading),14)
   text(32,38,'282 KT',11);text(387,38,range+' KM',11)
   row(306,[s.id,s.rng,'VC '+s.vc,'12 450 FT','FUEL 68%'],11,[amber,amber,amber,green,green])
   return
 }
 if(clear){
   band(4,416,23);band(4,416,292)
   line(14,278,14+r/2,278,green,1.5)
   for(const x of [14,14+r/2])line(x,273,x,281,green,1.5)
   text(14,266,range/2+' KM',10,green,'left')
   text(407,39,range+' KM',12,green,'right')
   text(14,39,fmt(heading),12,green,'left')
   if(s.quality===3)row(306,['282 KT','12 450 FT','FUEL 68%','BASE '+baseBearing,'ETE '+s.ete])
   else row(306,target,11,colors)
   return
 }
 if(intercept||home||vertical){
   band(4,416,46)
   row(33,vertical?[fmt(heading),'12 450 FT',s.id,s.rng,range+' KM']:flight,11,vertical?[green,green,amber,amber,green]:green)
   if(!vertical){
     band(4,416,276)
     const names=home?['BASE BRG','DIST KM','ETE','RWY CRS','TURN']:['TARGET','BRG','RANGE','VC KT','CPA KM']
     const values=home?[baseBearing,base<3?'12.4':'--',s.ete,runway?'060°':'--',runway?turn(60-heading):'--']:
       [s.id,primary,s.rng,s.vc,exact?miss.toFixed(1):'--']
     row(288,names,9,dim);row(306,values,14,home?cyan:amber)
     return
   }
 }else if(wide){
   band(4,416,46);band(4,416,292)
   row(33,flight,11,[green,green,green,green,cyan]);row(306,target,11,colors)
   return
 }
 if(!vertical){
 arc(cx,cy,r,green,1.5)
 field(false,0,'HDG',fmt(heading));field(false,1,'IAS KT','282')
 field(false,2,'ALT FT','12 450');field(false,3,'FUEL','68%')
 field(true,0,forward?'FWD RNG':'RANGE',range+' KM')
 if(profile){
   field(true,1,'TARGET',s.id,amber);field(true,2,'TGT FT',s.alt,amber)
   field(true,3,'DELTA FT',exact?'−4 050':'--',amber)
 }
 }
 if(profile||vertical){
   band(4,416,232)
   text(10,242,'FT',8,dim,'left')
   text(410,246,'RANGE KM',9,dim,'right')
   const altitude=h=>301-h/16000*52
   for(const h of [0,8000,16000]){
     const y=altitude(h)
     text(39,y,h?h/1000+'K':'0',9,dim,'right');line(48,y,349,y,edge,.75)
   }
   for(let j=0;j<=4;j++){
     const x=48+301*j/4
     line(x,249,x,301,'#204434',.7);text(x,310,String(range*j/4),8.5,dim)
   }
   const own=altitude(12450)
   path(`M48 ${own-4}L57 ${own}L48 ${own+4}Z`,green,green)
   if(exact){
     const x=48+301*Math.min(1,19.2/range),y=altitude(12450-4050*Math.min(1,range/19.2))
     dash(()=>line(57,own,x,y,amber,1))
     at(x,y,0,()=>path(range>=19.2?'M0 -6L6 0L0 6L-6 0Z':'M-6 -5L0 0L-6 5',amber,null,1.7))
     text(410,y,range>=19.2?s.alt:'OFF SCALE',10,amber,'right')
   }else text(410,280,'--',11,dim,'right')
   return
 }
 const fields=rose?[['TGT BRG',primary],['REL',located?turn(348-heading):'--'],['BASE BRG',baseBearing,cyan]]:
   motion?[['VC KT',s.vc],['CPA KM',exact?miss.toFixed(1):'--'],['TO CPA',exact?(seconds>0?clock(seconds):'PAST'):'--']]:
   forward?[['TARGET',s.id],['RNG',s.rng],['REL',located?turn(348-heading):'--']]:
   [['RWY',runway?'06':'--',cyan],['COURSE',runway?'060°':'--',cyan],['XTK KM',runway?(deviation?'R 1.3':'0.0'):'--',cyan]]
 fields.forEach(([label,value,ink],i)=>field(true,i+1,label,value,ink||amber))
 text(10,285,base<3?'BASE  12.4 KM':'BASE  --',11,cyan,'left')
 text(10,305,'ETE   '+s.ete,11,dim,'left')
 text(410,285,course?'BRG  '+baseBearing:forward?'BRG  '+primary:s.id,11,course?cyan:amber,'right')
 text(410,305,course?(runway?turn(60-heading):'NO RUNWAY'):'ALT  '+s.alt,11,dim,'right')
 text(cx,309,rose?'TRUE BRG':motion?'REL 60 SEC':forward?'FWD':'0.5 KM / DOT',9.5,dim)
}
