"use strict";
const sets = [
  ["Village","마을 골목과 시장",.5],["Castle","성벽과 왕궁",.33],["Abbey","수도원과 들판",.53],
  ["River","내륙 강변",.53],["Harbor","바다와 항구",.37]
];
const fields = {"03":"수도원 종탑","04":"성벽 아래 대장간","07":"기사 훈련장","09":"항구 여관","12":"왕궁 대광장","13":"남문 마구간","16":"성문 필경소","19":"물레방앗간","21":"마을 목공소","40":"수도원 양봉장","53":"왕궁 동쪽 성루","59":"국경 요새","64":"골목 끝 자수방","65":"강변 나무통 공방","66":"시장 빵집"};
const $=id=>document.getElementById(id);
const canvas=$("view"),gl=canvas.getContext("webgl",{alpha:false,antialias:false});
const base="../../../Medieval Cleaner Simulator/Assets/_Project/Art/Environment/Daylight/";
let selected=0,yaw=0,ticket=0,spin=false,frame=0,previous=0,drag=null,texture=null;
const tau=2*Math.PI,wrap=v=>v-Math.floor(v);
function compile(type,source){
  const shader=gl.createShader(type);
  gl.shaderSource(shader,source);gl.compileShader(shader);
  if(!gl.getShaderParameter(shader,gl.COMPILE_STATUS))throw new Error(gl.getShaderInfoLog(shader));
  return shader;
}
let program,uniforms;
if(gl){
  program=gl.createProgram();
  gl.attachShader(program,compile(gl.VERTEX_SHADER,"attribute vec2 pos; varying vec2 screen; void main(){screen=pos; gl_Position=vec4(pos,0.,1.);}"));
  gl.attachShader(program,compile(gl.FRAGMENT_SHADER,`precision highp float;
    varying vec2 screen; uniform sampler2D pano; uniform vec4 camera; uniform vec3 settings;
    void main(){
      float s=sin(camera.x), c=cos(camera.x);
      vec3 eye=vec3(camera.y*c*.4,camera.z,-camera.y*s*.4);
      vec3 ray=normalize(vec3(s+screen.x*camera.w*c,screen.y*.64,c-screen.x*camera.w*s));
      float h=max(dot(ray.xz,ray.xz),.000001), b=dot(eye.xz,ray.xz);
      float wall=(sqrt(max(0.,b*b+h*(5625.-dot(eye.xz,eye.xz))))-b)/h;
      float ground=(eye.y+1.5)/max(.000001,-ray.y);
      vec3 v=normalize(eye+ray*min(wall,ground)-vec3(0.,4.5,0.));
      v=normalize(mix(v,ray,smoothstep(.35,.85,v.y)));
      float u=fract(atan(v.x,v.z)/6.283185307+settings.x);
      vec2 uv=vec2(.022+.978*u,.5+.5*v.y);
      vec3 rgb=texture2D(pano,uv).rgb;
      if(uv.x>.978)rgb=mix(rgb,texture2D(pano,uv-vec2(.978,0.)).rgb,smoothstep(.978,1.,uv.x));
      if(settings.z>.5 && ray.y<0.){
        vec2 waterXZ=vec2(camera.y*c,-camera.y*s)+ray.xz*((camera.z+.91)/max(-ray.y,.00001));
        float nearWater=1.-smoothstep(18.,46.,length(waterXZ));
        if(nearWater>0.){
          vec2 tile=waterXZ*vec2(.074,.093);
          tile.x+=.13*sin(tile.y*1.7);
          vec2 mirrored=1.-abs(fract(tile*.5)*2.-1.);
          rgb=mix(rgb,texture2D(pano,vec2(.44,.32)+mirrored*vec2(.14,.10)).rgb,nearWater);
        }
      }
      gl_FragColor=vec4(mix(rgb,rgb*vec3(1.02,.86,.76),settings.y),1.);
    }`));
  gl.linkProgram(program);
  if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw new Error(gl.getProgramInfoLog(program));
  gl.useProgram(program);
  const buffer=gl.createBuffer();gl.bindBuffer(gl.ARRAY_BUFFER,buffer);
  gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,3,-1,-1,3]),gl.STATIC_DRAW);
  const a=gl.getAttribLocation(program,"pos");gl.enableVertexAttribArray(a);gl.vertexAttribPointer(a,2,gl.FLOAT,false,0,0);
  uniforms={camera:gl.getUniformLocation(program,"camera"),settings:gl.getUniformLocation(program,"settings")};
}
const tabs=sets.map(([,name],i)=>{
  const btn=document.createElement("button");btn.textContent=name;btn.onclick=()=>load(i);$("sets").append(btn);return btn;
});
for(const [id,name] of Object.entries(fields).sort(([a],[b])=>a.localeCompare(b))){
  const a=document.createElement("a"),im=new Image();a.href=id+".jpg";im.src=a.href;im.alt=name;im.loading="lazy";a.append(im,id+" · "+name);$("shots").append(a);
}
for(const [id,place] of [["04",fields["04"]],["65","강변 공방 1층"],["65-upper","강변 공방 2층"]]){
  for(const suffix of ["","-right"]){
    const a=document.createElement("a"),im=new Image();
    a.href=id+suffix+".jpg";im.src=a.href;im.loading="lazy";
    const label=place+" · "+(suffix?"오른쪽 38cm":"기준 위치");
    im.alt=label;a.append(im,label);$("pairs").append(a);
  }
}
async function load(i){
  const request=++ticket; selected=i;tabs.forEach((b,n)=>b.setAttribute("aria-pressed",String(i===n)));
  $("title").textContent=sets[i][1];$("status").textContent="풍경을 불러오는 중…";
  yaw=startHeading(i);$("walk").value=0;
  if(!gl){$("status").textContent="이 브라우저에서 WebGL을 사용할 수 없습니다.";return;}
  try{
    const im=new Image();im.src=base+sets[i][0]+"Landscape.png";await im.decode();
    if(request!==ticket)return;
    if(texture)gl.deleteTexture(texture);texture=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,texture);
    gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,true);
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,gl.LINEAR);
    gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,im);
    $("status").textContent="";draw();
  }catch(e){if(request===ticket)$("status").textContent="배경 이미지를 불러올 수 없습니다.";}
}
function startHeading(i){return sets[i][0]==="River"?-Math.PI/2:0;}
function draw(){
  if(!gl||!texture)return;
  $("bearing").value=Math.round(wrap(yaw/tau)*360)%360+"°";
  gl.viewport(0,0,canvas.width,canvas.height);
  gl.uniform4f(uniforms.camera,yaw,Number($("walk").value),Number($("floor").value),.64*canvas.width/canvas.height);
  const dusk=$("light").value==="dusk";
  gl.uniform3f(uniforms.settings,sets[selected][2],dusk?1:0,dusk && sets[selected][0]==="Harbor"?1:0);
  gl.drawArrays(gl.TRIANGLES,0,3);
}
function resize(){
  const box=canvas.getBoundingClientRect(),scale=Math.min(1.5,devicePixelRatio,1500/box.width);
  canvas.width=Math.round(box.width*scale);canvas.height=Math.round(box.height*scale);draw();
}
function animate(t){frame=0;if(!spin)return;yaw+=Math.min(80,t-previous)*.00013;previous=t;draw();frame=requestAnimationFrame(animate);}
function auto(value){spin=value;$("spin").setAttribute("aria-pressed",String(value));if(frame)cancelAnimationFrame(frame);if(value){previous=performance.now();frame=requestAnimationFrame(animate);}}
$("spin").onclick=()=>auto(!spin);$("reset").onclick=()=>{auto(false);yaw=startHeading(selected);$("walk").value=0;$("floor").value="1.7";draw();};
for(const id of ["walk","floor","light"])$(id).oninput=draw;
canvas.onpointerdown=e=>{auto(false);drag={x:e.clientX,yaw};canvas.setPointerCapture(e.pointerId);};
canvas.onpointermove=e=>{if(drag){yaw=drag.yaw+(drag.x-e.clientX)*3/canvas.clientWidth;draw();}};
canvas.onlostpointercapture=()=>drag=null;
window.addEventListener("keydown",e=>{
  if(/INPUT|SELECT/.test(e.target.tagName)||e.ctrlKey||e.altKey||e.metaKey)return;
  const k=e.key.toLowerCase();if(!["a","d","arrowleft","arrowright"].includes(k))return;e.preventDefault();
  if(k==="a"||k==="d")$("walk").value=Number($("walk").value)+(k==="a"?-.45:.45);
  else yaw+=k==="arrowleft"?-.06:.06;draw();
});
new ResizeObserver(resize).observe(canvas);
const initialSet=new URLSearchParams(location.search).get("set");
load(Math.max(0,sets.findIndex(([key])=>key===initialSet)));
