let wheel=null
function wheelScene(){
 return !isFlow&&!modal&&(screen==='field'||(screen==='extra'&&x.mode==='play'))
}
function openWheel(e){
 if(!wheelScene()||(screen==='field'?holding:x.hold))return
 drag=null
 main.setPointerCapture(e.pointerId)
 const items=screen==='field'?slots():x.items
 const names=['맨손','기본 빗자루','넓은 빗자루','작은 솔','천']
 for(const name of items){
  if(!names.includes(name))names[{'말 전용 솔':3,'갈퀴':2,'잔디 도구':2,'전정가위':3}[name]]=name
 }
 const shade=document.createElement('div')
 shade.className='shade tool-shade';main.append(shade)
 const group=document.createElement('div')
 group.style.cssText='position:absolute;inset:0;transform:translateY(15%) scale(.425);pointer-events:none'
 main.append(group)
 const path=partsPath()
 function layer(name,cx,cy,size){
  const layerImage=picture(path+name+'.svg',cx-size/2,cy-size/2,size,size,'wheel-layer')
  group.append(layerImage)
  return layerImage
 }
 layer('Wheel',960,540,800)
 const focus=layer('WheelFocus',960,540,800)
 const entries=names.map((name,i)=>{
  const angle=i*2*Math.PI/5
  const art=layer('Item-'+(i===0?'hand':name==='넓은 빗자루'?'wide':icons[name]),960+280*Math.sin(angle),540-280*Math.cos(angle),146)
  const slot=i===0?0:items.indexOf(name)+1||-1
  if(slot<0)art.style.opacity='.27'
  return {name,slot}
 })
 const title=label(780,520,360,'도구 선택',41,'#ffedc8','center')
 const hint=label(780,626,360,'방향으로 이동',26,'#f6cf88','center')
 group.append(title,hint)
 wheel={group,id:e.pointerId,entries,focus,title,hint,index:-1}
 focus.hidden=true
 $('#note').textContent='우클릭 유지 · 방향 선택 후 놓기 · 중앙 또는 Esc 취소'
 $('#file').href=path+'Wheel.svg'
}
function pointWheel(e){
 const b=wheel.group.getBoundingClientRect()
 const dx=e.clientX-b.left-b.width/2,dy=e.clientY-b.top-b.height/2
 const i=Math.hypot(dx,dy)<b.width*.09?-1:(Math.round(Math.atan2(dx,-dy)*5/(2*Math.PI))+5)%5
 if(i===wheel.index)return
 wheel.index=i
 wheel.focus.hidden=i<0
 wheel.focus.style.transform='rotate('+i*72+'deg)'
 const entry=wheel.entries[i]
 wheel.title.textContent=entry?.name||'도구 선택'
 wheel.hint.textContent=!entry?'놓으면 취소':entry.slot<0?'미휴대 · 선택 불가':'우클릭을 놓아 선택'
}
function closeWheel(commit){
 if(!wheel)return
 const {id,entries,index}=wheel
 wheel=null
 if(main.hasPointerCapture(id))main.releasePointerCapture(id)
 const slot=entries[index]?.slot
 if(commit&&slot>=0){
  if(screen==='field')tool=slot
  else x.selected=slot
 }
 draw()
}
main.oncontextmenu=e=>{if(wheel||wheelScene())e.preventDefault()}
main.onlostpointercapture=()=>closeWheel(false)
main.onpointerup=e=>{
 drag=null
 if(wheel&&e.pointerId===wheel.id)closeWheel(e.button===2)
}
main.onpointercancel=window.onblur=()=>{drag=null;closeWheel(false)}
