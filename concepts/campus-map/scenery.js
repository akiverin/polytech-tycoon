import * as T from './assets/three.module.min.js';

let seed=4709;
function random(){seed=(1664525*seed+1013904223)>>>0;return seed/4294967296}
const choice=items=>items[Math.floor(random()*items.length)];
const batch=new Map(), dummy=new T.Object3D(), cube=new T.BoxGeometry(1,1,1);
function texture(draw){
  const c=document.createElement('canvas');c.width=c.height=32;
  const g=c.getContext('2d');draw(g);
  const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.magFilter=T.NearestFilter;t.minFilter=T.NearestFilter;return t;
}
const plaster=texture(g=>{
  g.fillStyle='#fffaf1';g.fillRect(0,0,32,32);
  for(let i=0;i<60;i++){g.fillStyle=choice(['#f5efdf','#f3eadd','#ffffff']);g.fillRect(random()*32|0,random()*32|0,1,1)}
});
const glass=texture(g=>{
  g.fillStyle='#416466';g.fillRect(0,0,32,32);
  g.fillStyle='#80a5a2';g.fillRect(2,2,28,21);g.fillStyle='#acc1ac';g.fillRect(3,3,7,17);
  g.fillStyle='#638d90';g.fillRect(14,3,14,17);g.fillStyle='#c1b690';g.fillRect(3,23,26,4);
  g.fillStyle='#4b686b';g.fillRect(15,1,2,30);g.fillRect(1,19,30,1);
  g.fillStyle='#d8dcc2';g.fillRect(1,1,30,1);g.fillRect(1,2,1,28);
});
const wood=texture(g=>{g.fillStyle='#fff3ce';g.fillRect(0,0,32,32);for(let y=0;y<32;y+=8){g.fillStyle='#ceb590';g.fillRect(0,y,32,1);g.fillStyle='#ecd6b6';g.fillRect(random()*15,y+4,10,1)}});
const paving=texture(g=>{g.fillStyle='#f4ede2';g.fillRect(0,0,32,32);for(let y=0;y<32;y+=8){g.fillStyle='#d5cec2';g.fillRect(0,y,32,1);for(let x=(y%16?0:8);x<32;x+=16)g.fillRect(x,y,1,8)}});
const materials={solid:new T.MeshLambertMaterial({map:plaster}),glass:new T.MeshBasicMaterial({map:glass}),wood:new T.MeshLambertMaterial({map:wood}),pave:new T.MeshLambertMaterial({map:paving})};
function box(x,y,z,w,h,d,c,mat='solid',angle=0){
  if(!batch.has(mat))batch.set(mat,[]);
  dummy.position.set(x,y,z);dummy.scale.set(w,h,d);dummy.rotation.set(0,angle,0);dummy.updateMatrix();
  batch.get(mat).push([dummy.matrix.clone(),new T.Color(c)]);
}
function finish(scene){
  for(const [key,items] of batch){const mesh=new T.InstancedMesh(cube,materials[key],items.length);
    items.forEach(([m,c],i)=>{mesh.setMatrixAt(i,m);mesh.setColorAt(i,c)});mesh.castShadow=true;mesh.receiveShadow=true;scene.add(mesh)}
  batch.clear();
}
function slab(x,z,w,d,c,y=.035,mat='solid'){box(x,y,z,w,.08,d,c,mat)}
function local(x,z,a){return (dx,y,dz,w,h,d,c,m='solid')=>box(x+dx*Math.cos(a)+dz*Math.sin(a),y,z+dz*Math.cos(a)-dx*Math.sin(a),w,h,d,c,m,a)}
function block(x,z,w,d,stories,a=0,paint='#d28971'){
  const b=local(x,z,a), step=1.09, H=stories*step;
  b(0,H/2,0,w,H,d,paint);
  for(let f=0;f<stories;f++){
    const y=f*step+.63,cols=Math.floor(w/1.04),rows=Math.floor(d/.98);
    for(const s of [-1,1]){
      b(0,y,s*d/2,w-.13,.68,.065,'#334f51');
      for(let j=0;j<cols;j++)b((j+.5-cols/2)*(w-.28)/cols,y,s*(d/2+.05),(w-.28)/cols-.035,.61,.038,choice(['#faf8ec','#ede9d3','#fffaed']),'glass');
      b(0,y-.36,s*(d/2+.045),w+.08,.075,.15,'#edc3a0');
      for(let j=0;j<rows;j++)b(s*(w+.07)/2,y,(j+.5-rows/2)*d/rows,.06,.59,d/rows-.10,'#ece8d7','glass');
    }
    if(f%2===1){b(w*.19,y-.38,d/2+.19,.55,.31,.33,'#c7c7b1');b(w*.19,y-.38,d/2+.365,.31,.19,.02,'#7c8b80')}
  }
  b(0,H+.05,0,w+.18,.17,d+.18,'#754f49');
  b(0,H+.16,0,w-.38,.14,d-.38,'#a4a79a');
  for(const s of [-1,1]){b(0,H+.24,s*(d-.11)/2,w,.34,.12,paint);b(s*(w-.11)/2,H+.24,0,.12,.34,d,paint)}
  for(let k=0;k<Math.max(1,w/5);k++){const xx=-w*.32+k*2.7;b(xx,H+.45,-.4,1.3,.46,.95,'#b4b1a1');for(let l=0;l<5;l++)b(xx-.42+l*.20,H+.69,-.4,.09,.04,.62,'#71807a')}
  return H;
}
function bench(x,z,a=0){const b=local(x,z,a);for(const q of [-.6,.6])b(q,.23,0,.15,.4,.48,'#46574b');b(0,.45,0,1.62,.12,.51,'#ab7547','wood');b(0,.75,-.24,1.62,.28,.09,'#c78c54','wood')}
function lamp(x,z){box(x,.09,z,.35,.17,.35,'#5b6356');box(x,1.13,z,.10,2.1,.10,'#3e504b');box(x,2.22,z,.34,.4,.34,'#f3d9a1');box(x,2.46,z,.46,.12,.46,'#3c514d')}
function bank(scene){
  slab(0,-65,200,145,'#91a36b',-.16);
  slab(0,49,220,89,'#48858b',-.35);
  for(let x=-44;x<46;x+=1.2){let z=7.6+Math.sin(x*.17)*.64;box(x,-.1,z,1.24,.42,1.25,'#a69b7a');slab(x,z-.8,1.23,1.9,'#bdb79b',-.035,'pave')}
  for(let i=0;i<2700;i++){const x=random()*94-47,z=8.9+random()*35;box(x,-.27,z,.12+random()*.83,.014,.025+random()*.077,choice(['#619da0','#75a9a0','#488987','#92b7a7']))}
  for(let i=0;i<2200;i++){let x=random()*85-43,z=random()*64-58;box(x,-.11,z,.13+random()*.31,.017,.09,choice(['#a1b77b','#829c6a','#b2bc86']))}
  for(let x=-43;x<43;x+=2)slab(x,5.1,1.98,2.22,'#d3c4a4',.035,'pave');
  for(let z=-49;z<5;z+=2)slab(9.4,z,2.12,1.98,'#cbbca0',.032,'pave');
  for(let x=-46;x<46;x+=2){slab(x,-14,2.01,4.3,'#72827c',.015);slab(x,-11.6,2.01,.6,'#cfccba',.042);if(x%4===0)slab(x,-14,1.06,.08,'#d5cdb1',.075)}
  for(let i=0;i<6;i++)slab(9.4,-15.65+i*.62,1.83,.24,'#e7e1c7',.085);
  for(const [x,z] of [[-8,5.8],[-1,5.8],[8,5.8],[16,5.8],[-16,5.8]]){bench(x,z,Math.PI);lamp(x-2,z)}
  for(let i=0;i<15;i++)box(3,.03,7+i*.26,1.45,.18,.23,'#bc946a','wood');
  for(let i=0;i<12;i++)box(2+i*.26,.03,10.75,.23,.18,1,'#c9a171','wood');
  for(const [x,z] of [[2.3,7],[3.7,7],[2.3,9.5],[1.87,10.8],[4.9,10.8]])box(x,-.05,z,.14,.8,.14,'#897557');
  for(let i=0;i<2;i++){const x=1+i*3.1,z=11.94+i*.26;const hull=new T.Shape();hull.moveTo(-.95,0);hull.lineTo(-.53,-.34);hull.lineTo(.50,-.34);hull.lineTo(.92,0);hull.lineTo(.50,.34);hull.lineTo(-.53,.34);hull.closePath();
    const boat=new T.Mesh(new T.ExtrudeGeometry(hull,{depth:.20,bevelEnabled:false}),new T.MeshLambertMaterial({color:0xaa7051}));boat.rotation.x=-Math.PI/2;boat.position.set(x,-.2,z);scene.add(boat);box(x,.03,z,1.12,.08,.45,'#d8b27f');for(const off of [-.33,.32])box(x+off,.11,z,.13,.09,.55,'#8e7050')}
  for(const x of [-4,-3.35]){box(x,-.17,10.12,.42,.18,.22,'#b6793f');box(x+.13,-.02,10.12,.17,.19,.15,'#e7d3a7')}
  university(scene);
  pondReflection(scene);
  for(const [x,z,w,d,h,a,c] of [[-21,-25,7,5,3,.12,'#b68e73'],[18,-25,7,5,3,0,'#bf9d82'],[-29,-7,7,5,2,.19,'#aa785f']])block(x,z,w,d,h,a,c);
  // A timber rental hut, racks of oars and a shaded awning mark the pond entrance.
  const hut=local(-1.1,7.23,0);
  hut(0,.71,0,2.24,1.38,1.34,'#ae7757','wood');
  hut(0,.94,.69,1.53,.61,.06,'#3e5b55');hut(0,.60,.82,1.74,.10,.41,'#e4be88');
  for(let k=0;k<8;k++){const a=k<4?k:7-k;hut(0,1.49+a*.09,-.73+k*.20,2.57,.14,.24,'#427575','wood')}
  for(let i=0;i<8;i++)hut(-.88+i*.25,1.32,.89,.24,.1,.54,i%2?'#e7d6aa':'#c77d53');
  for(let i=0;i<3;i++){hut(1.24,.72,i*.23-.25,.07,1.4,.08,'#bc955e');hut(1.24,1.43,i*.23-.25,.16,.46,.12,'#d7ad6e')}
  // Low planted borders and a bicycle rack along the promenade.
  for(const x of [-10.2,-4.8,7.0,12.4]){
    box(x,.15,3.8,1.7,.3,.76,'#b89575','wood');
    for(let i=0;i<8;i++){const xx=x+random()*1.4-.7,zz=3.8+random()*.44-.22;box(xx,.41,zz,.3,.35,.27,choice(['#54805b','#758b48','#829b4f']));box(xx,.62,zz,.095,.07,.095,choice(['#f8cb6a','#d97456','#f3d9b5']))}
  }
  for(const x of [-4.7,-3.8,-2.9]){
    for(const z of [3.7,4.48]){
      const wheel=new T.Mesh(new T.TorusGeometry(.24,.036,4,12),new T.MeshBasicMaterial({color:0x344c47}));wheel.rotation.y=Math.PI/2;wheel.position.set(x,.31,z);scene.add(wheel);
    }box(x,.42,4.08,.09,.13,.65,'#53837d');box(x,.63,4.1,.19,.09,.24,'#594e41');
  }
  for(let k=0;k<340;k++){const x=random()*17-14,z=8.5+random()*3.5;box(x,-.25,z,.15+random()*.46,.018,.05,choice(['#829c80','#9ba68a','#729895','#c4b38d']))}
  // The paths behind the main block connect the departments to a compact sports court.
  for(let z=-36;z<-9;z+=2)slab(-12,z,1.65,2.01,'#c7bd9f',.03,'pave');
  for(let x=-32;x<30;x+=2)slab(x,-18.3,1.99,1.2,'#c2bb9d',.03,'pave');
  slab(6,-26.8,9.3,4.9,'#689784',.015);
  for(const z of [-29,-24.6])slab(6,z,8.9,.09,'#f1dfb6',.074);
  for(const x of [1.58,6,10.42])slab(x,-26.8,.09,4.4,'#f1dfb6',.075);
  for(const x of [1.75,10.25]){box(x,.95,-26.8,.12,1.83,.12,'#586a65');box(x,1.84,-26.8,.13,.62,1.03,'#e1dac6')}
  for(const [x,z,c] of [[-8.5,1.25,'#d68a5f'],[-7.85,1.25,'#538d86']]){
    box(x,1.64,z,.055,3.22,.055,'#655f51');box(x+.28,2.94,z,.56,.45,.035,c);box(x+.28,2.94,z+.021,.17,.17,.014,'#e7d6a5');
  }
  for(const [x,z] of [[-13.6,8.3],[-13.0,8.4],[8.6,8.2],[15,8.6],[-8.5,8.1],[12,8.3]]){
    for(let i=0;i<14;i++){const xx=x+random()*.85,zz=z+random()*.42;box(xx,.05,zz,.07,.45+random()*.38,.055,choice(['#869447','#a7aa5b','#667e4b']))}
  }
  finish(scene);
}
export function makeCampus(scene){bank(scene)}
export function trees(){
  const coords=[[-10.8,2.1,3.8],[-9.5,2.6,2.5],[1.9,1.9,3.35],[4.4,1.3,2.3],[10.8,2.6,3.9],[-14,2.8,4.1],[-8,2.5,3.8],[-13,6.6,3.5],[7.1,2.4,4.2],[12,4,4],[13,7.1,2.7],[-6.3,6.6,2.1],[-19,3,4],[-22,6,4.4]];
  for(let i=0;i<85;i++){let x=random()*75-38,z=-16-random()*31;coords.push([x,z,2.6+random()*2.9])}
  for(let i=0;i<26;i++){let x=(random()*.5+.5)*38*(i%2?1:-1);coords.push([x,random()*16-10,3+random()*1.9])}
  for(let i=0;i<130;i++){coords.push([random()*100-50,-40-random()*45,3.3+random()*3.8])}
  return coords;
}

// Both façades share the same hinge. Their floor and roof edges meet at every level.
const front = [[-12.5, 1.15],[-.65,-2.20],[11.3,.28]];
const bodyDepth = 5, roofY=9.6;
function printSign(scene,text,x,y,z,width,height,angle=0,paint='#293e43',back=null){
  const c=document.createElement('canvas');c.width=512;c.height=64;
  const g=c.getContext('2d');if(back){g.fillStyle=back;g.fillRect(0,0,512,64)}
  g.fillStyle=paint;g.font='bold 47px sans-serif';g.textAlign='center';g.textBaseline='middle';g.fillText(text,256,33,505);
  const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.magFilter=T.NearestFilter;
  const label=new T.Mesh(new T.PlaneGeometry(width,height),new T.MeshBasicMaterial({map:t,transparent:true,side:T.DoubleSide,depthWrite:false}));
  label.position.set(x,y,z);label.rotation.y=angle;scene.add(label);
}
function facadeSkin(bays,wing,end=false){
  const c=document.createElement('canvas');c.width=bays*22+26;c.height=8*34+12;
  const g=c.getContext('2d'),w=c.width;
  g.fillStyle=wing?'#d1907c':'#f1ba9c';g.fillRect(0,0,w,c.height);
  for(let n=0;n<8;n++){
    const y=9+n*34, margin=end?4:wing?4:16, right=w-(wing?12:3);
    g.fillStyle='#aa7061';g.fillRect(0,y-3,w,2);
    g.fillStyle='#eabba1';g.fillRect(0,y+23,w,2);
    g.fillStyle='#374d56';g.fillRect(margin,y,right-margin,23);
    for(let x=margin+1;x<right-2;x+=11){
      const size=Math.min(10,right-x-1),color=choice(['#93b1bf','#7e99aa','#a3bac7','#9eaeb7','#7896a9','#5a738a']);
      g.fillStyle=color;g.fillRect(x,y+2,size,18);
      g.fillStyle=choice(['#c6c5af','#54707b','#8b9b9d']);g.fillRect(x+1,y+3,2,15);
      if(random()<.18){g.fillStyle='#c1bbab';g.fillRect(x,y+2,size,5+Math.floor(random()*8))}
      if(random()<.21){g.fillStyle='#4b6269';g.fillRect(x+2,y+14,4,5)}
      g.fillStyle='#c0beb0';g.fillRect(x,y+1,1,20);
    }
    for(let x=8;x<w;x+=22){g.fillStyle=wing?'#bf806b':'#d69a82';g.fillRect(x,y+25,1,6)}
  }
  g.fillStyle='#704f4a';g.fillRect(0,0,w,3);
  const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.magFilter=T.NearestFilter;
  return new T.MeshLambertMaterial({map:t,side:T.DoubleSide});
}
function university(scene){
  function wall(a,b,mat){
    const geo=new T.BufferGeometry();
    geo.setAttribute('position',new T.Float32BufferAttribute([a[0],0,a[1],b[0],0,b[1],b[0],roofY,b[1],a[0],roofY,a[1]],3));
    geo.setAttribute('uv',new T.Float32BufferAttribute([0,0,1,0,1,1,0,1],2));
    geo.setIndex([0,1,2,0,2,3]);geo.computeVertexNormals();
    const m=new T.Mesh(geo,mat);m.castShadow=true;m.receiveShadow=true;scene.add(m);
  }
  for(let wing=0;wing<2;wing++){
    const a=front[wing],b=front[wing+1],A=[a[0],a[1]-bodyDepth],B=[b[0],b[1]-bodyDepth];
    const angle=-Math.atan2(b[1]-a[1],b[0]-a[0]),w=Math.hypot(b[0]-a[0],b[1]-a[1]);
    const cx=(a[0]+b[0])/2,cz=(a[1]+b[1])/2;
    const at=local(cx,cz,angle),mat=facadeSkin(13,wing);
    wall(a,b,mat);wall(B,A,mat);if(!wing)wall(A,a,facadeSkin(5,wing,true));else wall(b,B,facadeSkin(5,wing,true));
    const shape=new T.Shape();[a,b,B,A].forEach(([x,z],i)=>i?shape.lineTo(x,-z):shape.moveTo(x,-z));shape.closePath();
    const roof=new T.Mesh(new T.ShapeGeometry(shape),new T.MeshLambertMaterial({color:'#989a8f',side:T.DoubleSide}));roof.rotation.x=-Math.PI/2;roof.position.y=roofY;roof.receiveShadow=true;scene.add(roof);
    for(const z of [.01,-bodyDepth]){at(0,roofY+.08,z,w+.02,.21,.15,'#cb927e');at(0,roofY+.21,z,w+.04,.05,.18,'#765c54')}
    for(let i=0;i<5;i++){
      const u=(i+.35)/5,xx=a[0]+(b[0]-a[0])*u,zz=a[1]+(b[1]-a[1])*u;
      box(xx,roofY+.055,zz-2.7,.07,.07,3.7,'#717f7b');
      for(const row of [2,4,6]){
        if((row/2+i+wing)%3===0)continue;
        at((u-.5)*w,row*1.17+.28,.17,.48,.29,.26,'#d7cdb5');at((u-.5)*w,row*1.17+.28,.315,.29,.18,.025,'#72827e');
      }
    }
    at(-2,roofY+.26,-2.25,1.55,.50,.92,'#a8a99d');
    for(let i=0;i<7;i++)at(-2.61+i*.2,roofY+.52,-2.25,.09,.05,.7,'#68797a');
    for(const u of [-2.4,-1.2,0,1.2,2.4])at(u,roofY+.62,-.48,.065,1.13,.07,'#536161');
    at(0,roofY+.52,-.48,5.15,.048,.07,'#536161');
    printSign(scene,wing?'ШКОЛА ПЕЧАТИ':'МОСКОВСКИЙ ПОЛИТЕХ',cx,roofY+.98,cz-.44,wing?4.7:5.1,.64,angle);
    if(!wing){const ring=new T.Mesh(new T.TorusGeometry(.44,.108,5,24),new T.MeshLambertMaterial({color:'#526065'}));
      ring.position.set(cx-3.1,roofY+.93,cz+.32);ring.rotation.y=angle;scene.add(ring)}
  }
  // The lift core has a landing and paired landing doors on all eight storeys.
  for(let f=0;f<8;f++){
    const y=f*1.2;
    box(-.65,y+.61,-7.65,1.5,1.2,1.24,'#bb9583');
    for(const off of [-.29,.29])box(-.65+off,y+.61,-8.29,.54,.91,.06,'#91a6a6','glass');
    box(-.65,y+.06,-8.25,1.57,.10,.53,'#959e93');
  }
  // Entry canopy, three glazed doors, shallow steps and the vertical lift overrun.
  box(-.7,roofY+.49,-5.7,1.5,.98,1.6,'#a99686');box(-.7,roofY+1.02,-5.7,1.66,.08,1.74,'#696e68');
  for(let k=0;k<4;k++)box(-.7,.1+k*.072,-.02-k*.31,3.8,.2+k*.14,.38,'#b5b2a1');
  box(-.7,1.85,-1.15,3.94,.18,2.0,'#ad796a');for(const x of [-2.3,.9])box(x,.96,-.24,.13,1.8,.13,'#606d67');
  for(const x of [-1.52,-.72,.08])box(x,.95,-1.97,.74,1.55,.21,'#c7d7d1','glass');
  slab(-.7,2.5,3.3,4.4,'#c9bf9f',.024,'pave');
}
export {box,slab,finish,printSign};

function pondReflection(scene){
  // Reflection is painted in rippled strips at the water surface, under the pier.
  const c=document.createElement('canvas');c.width=512;c.height=192;
  const g=c.getContext('2d');
  for(let y=0;y<180;y++){
    const depth=y/180,shift=Math.round(Math.sin(y*.78)*2+Math.sin(y*.19)*3);
    for(let x=0;x<512;x+=3){
      const offset=x<250?(250-x)*.065:(x-250)*.045;
      const row=y-offset,mask=(Math.sin(x*.027)+Math.cos(x*.049))*5;
      if(row<0 || row>152+mask || random()<.24+depth*.46)continue;
      let color=row%17<8?'#d9aa8b':'#6f919c';
      if(row<25+mask)color=random()<.6?'#506b54':'#809062';
      g.globalAlpha=(1-depth*.48)*.50;g.fillStyle=color;g.fillRect(x+shift,y,2+random()*9,1);
    }
  }
  const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.magFilter=T.NearestFilter;
  const m=new T.Mesh(new T.PlaneGeometry(25,11),new T.MeshBasicMaterial({map:t,transparent:true,depthWrite:false,opacity:.8}));
  m.position.set(-.7,-.245,14.4);m.rotation.x=-Math.PI/2;scene.add(m);
}
