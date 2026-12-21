// 입구 → 상인 또는 진열대 앞 → 상품 확인
let shopSide=0,shopStep=0
function shopKey(e){
 const k=e.key.toLowerCase()
 if(k==='escape'||k==='s'){
  if(!shopStep)return act('hub')
  shopStep--
 }else if(!shopStep&&['a','d','arrowleft','arrowright'].includes(k)){
  shopSide=Number(k==='d'||k==='arrowright')
 }else if((!shopStep&&k==='w')||(shopStep===1&&k==='e')){
  shopStep++
 }else return
 e.preventDefault();draw()
}
function drawShop(path){
 const state=shopStep===2?(owned?2:Number(gold>=60)):0
 const key='store'+shopSide+shopStep+state
 const scene=document.createElement('div')
 scene.className='store-scene'
 main.append(scene)
 img(ref('shop'))
 const photo=main.lastChild
 scene.append(photo)
 if(shopStep)pos(photo,shopSide?-1180:0,shopSide?-170:-125,3100,1744)
 img(path+key+'.svg')
 $('#file').href=path+key+'.svg'
 $('#note').textContent=['상인 또는 진열대 클릭 · A / D 선택 후 W 접근','E 또는 클릭으로 상호작용 · S 뒤로','구매는 버튼으로 확정 · Esc 돌아가기'][shopStep]
 label(166,84,220,gold+' 금화',32)
 function action(x,y,w,h,k,name,run){
  const b=document.createElement('button')
  pos(b,x,y,w,h);b.dataset.action=k;b.setAttribute('aria-label',name)
  b.onclick=run;main.append(b)
  return b
 }
 if(!shopStep){
  for(const side of [0,1]){
   const b=action(side?1230:202,160,side?535:486,side?680:580,side?'rack':'merchant',side?'상품 진열대로 다가가기':'상인에게 다가가기',()=>{
    shopSide=side;shopStep=1;draw()
   })
   b.className='store-target'
   b.onpointermove=b.onfocus=()=>{
    if(shopSide===side)return
    shopSide=side
    const url=path+'store'+side+'00.svg'
    main.querySelector(':scope > img').src=url;$('#file').href=url
   }
  }
 }else if(shopStep===1){
  const b=action(shopSide?870:210,168,shopSide?795:735,735,'near',shopSide?'넓은 빗자루 확인':'상인과 대화',()=>{shopStep=2;draw()})
  b.className='store-target'
 }else{
  const balance=owned?gold:gold-60
  label((shopSide?90:984)+452,660,322,Math.abs(balance)+' 금화'+(balance<0?' 부족':''),34,'#f5c66d','end')
 }
 for(const [x,y,w,h,k,name] of storeMap[key]){
  action(x,y,w,h,k,name,()=>{
   if(k==='leave'||k==='closeShop')shopStep--
   else if(k==='inspect')shopStep=2
   else return act(k)
   draw()
  })
 }
}
