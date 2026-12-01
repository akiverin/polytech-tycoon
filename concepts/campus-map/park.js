// The campus occupies the corner between the long bank and the road at its western end.
import * as T from './assets/three.module.min.js';

export const shore = x => 8.3 - .10*x + .45*Math.sin(x*.13);
const roadX = z => -23 - .16*z;
const roadAngle = Math.atan(-.16);
const farShore=x=>48+3.1*Math.sin(x*.09)+2.5*Math.cos(x*.17);
export function waterAt(x,z){return z>shore(x) && z<farShore(x) && x>roadX(z)+2.4 && x<60}
export function pond(scene){
  const shape=new T.Shape();
  shape.moveTo(-25,shore(-25));
  for(let x=-24;x<=64;x++)shape.lineTo(x,shore(x));
  for(const [x,z] of [[76,8],[82,16],[78,27],[65,39]])shape.lineTo(x,z);
  for(let x=58;x>=-27;x--)shape.lineTo(x,farShore(x));
  shape.lineTo(-29.25,41);shape.closePath();
  const water=new T.Mesh(new T.ShapeGeometry(shape),new T.MeshBasicMaterial({color:'#538b99',side:T.DoubleSide}));
  water.rotation.x=Math.PI/2;water.position.y=-.395;scene.add(water);
  const ground=new T.Mesh(new T.PlaneGeometry(260,260),new T.MeshLambertMaterial({color:'#a9ae74'}));
  ground.receiveShadow=true;ground.rotation.x=-Math.PI/2;ground.position.y=-.45;scene.add(ground);
}
export const rearBlocks = [
  {x:-1.6,z:-20,w:21,d:4.2}, {x:-1.6,z:-13.65,w:4.0,d:8.6}
];

export function landscape(scene,box,random){
  function ribbon(points,color,y){
    const verts=[];
    for(let i=1;i<points.length;i++){
      const [a,b]=points[i-1],[c,d]=points[i];
      for(const p of [a,b,c,b,d,c])verts.push(p[0],y,p[1]);
    }
    const geo=new T.BufferGeometry();geo.setAttribute('position',new T.Float32BufferAttribute(verts,3));
    geo.computeVertexNormals();
    const mesh=new T.Mesh(geo,new T.MeshLambertMaterial({color,side:T.DoubleSide}));
    mesh.receiveShadow=true;scene.add(mesh);
  }
  function strip(z,color,y,depth,start=-110){
    const pts=[];
    for(let x=start;x<=110;x+=1)pts.push([[x,z(x)],[x,z(x)+depth]]);
    ribbon(pts,color,y);
  }
  strip(x=>shore(x)-150,'#adb47a',-.14,150);
  strip(x=>shore(x)-.85,'#d0bfa0',-.07,.82,-24);
  strip(x=>shore(x)-.08,'#8e775d',-.10,.26,-24);
  strip(x=>shore(x)+.16,'#7caaa0',-.32,.8,-24);
  strip(x=>shore(x)+.95,'#78a8a3',-.325,1.3,-24);
  const beach=[];
  for(let x=-25;x<=58;x++){
    const width=.5+2.9*Math.exp(-((x-8)**2)/110);
    beach.push([[x,farShore(x)],[x,farShore(x)+width]]);
  }
  ribbon(beach,'#ddc597',-.385);
  const road=[];
  for(let z=-110;z<=104;z+=2)road.push([[-124,z],[roadX(z)+2.4,z]]);
  ribbon(road,'#adb47a',-.105);
  function segment(x1,z1,x2,z2,w,color,y=.02,mat='solid'){
    box((x1+x2)/2,y,(z1+z2)/2,w,.075,Math.hypot(x2-x1,z2-z1)+.09,color,mat,Math.atan2(x2-x1,z2-z1));
  }
  for(const [w,color,y] of [[4.9,'#cfbda5',-.015],[4.0,'#686d68',.013]]){
    segment(roadX(-100),-100,roadX(96),96,w,color,y);
  }
  for(let z=-76;z<=80;z+=3.8)box(roadX(z),.063,z,.085,.023,1.5,'#e3ce9c','solid',roadAngle);
  for(let i=-3;i<=3;i++)box(roadX(2)+i*.50,.076,2,.26,.02,1.5,'#e9d9b8','solid',roadAngle);
  const paths=[
    [[-22.9,2],[-15,2.7],[-13,4.7],[-4,5.6],[5,4.8],[13,3.8],[20,3.7],[33,2.7],[49,.8]],
    [[-14,4],[-14,-8],[-15,-16],[-16,-24],[-11,-29],[2,-31],[14,-30],[23,-34],[34,-41]],
    [[12,4],[14,-3],[13,-11],[13,-23],[14,-30]],
    [[-14,-9],[0,-9],[13,-11]], [[-16,-24],[-22,-31],[-34,-38]], [[13,-23],[23,-20],[32,-14],[40,-11]]
  ];
  for(const path of paths)for(let i=1;i<path.length;i++){
    const [a,b]=path[i-1],[c,d]=path[i];segment(a,b,c,d,1.4,'#d6c39c',.0,'pave');
  }
  // A fork in the park paths opens onto a small circular gravel clearing.
  const circle=[];
  for(let i=0;i<=36;i++){
    const a=2*Math.PI*i/36;
    circle.push([[23+2.7*Math.cos(a),-34+2.7*Math.sin(a)],[23+3.45*Math.cos(a),-34+3.45*Math.sin(a)]]);
  }
  ribbon(circle,'#d7c6a1',.066);
  for(let i=0;i<4700;i++){
    const x=random()*124-62,z=random()*96-65;
    if(z>shore(x)-1&&x>roadX(z))continue;
    box(x,-.088,z,.12+random()*.48,.018,.08+random()*.16,['#bbab72','#b59c64','#c5ac72','#90905e'][i%4]);
  }
  return (x,z)=>{
    if(Math.hypot(x-23,z+34)<3.8||z>shore(x)-.9||Math.abs(x-roadX(z))<3.8)return false;
    if(x>-14 && x<13 && z>-8.9 && z<2.8)return false;
    if(rearBlocks.some(b=>Math.abs(x-b.x)<b.w/2+1.6&&Math.abs(z-b.z)<b.d/2+1.3))return false;
    if(Math.abs(x-6)<5.4&&Math.abs(z+26.8)<3.15)return false;
    if(Math.abs(x)<6 && z>1 && z<12)return false;
    return !paths.some(path=>path.slice(1).some(([bx,bz],i)=>{
      const [ax,az]=path[i],dx=bx-ax,dz=bz-az,k=T.MathUtils.clamp(((x-ax)*dx+(z-az)*dz)/(dx*dx+dz*dz),0,1);
      return Math.hypot(x-ax-k*dx,z-az-k*dz)<1.17;
    }));
  };
}

// A shared crown mesh carries a small, nearest-filtered leaf texture. The trunk, branch
// angle and crown profile change by species, so the planting reads when the camera orbits.
export function autumnPark(scene,canPlant,rand,box){
  const atlas=document.createElement('canvas');atlas.width=atlas.height=32;
  const g=atlas.getContext('2d');g.fillStyle='#eee6d0';g.fillRect(0,0,32,32);
  for(let i=0;i<175;i++){g.fillStyle=['#fff1c8','#dad1b7','#c7bfa9','#fff8dc'][i%4];g.fillRect(rand()*32|0,rand()*32|0,1+(rand()*3|0),1+(rand()*2|0))}
  const tex=new T.CanvasTexture(atlas);tex.colorSpace=T.SRGBColorSpace;tex.magFilter=T.NearestFilter;tex.minFilter=T.NearestFilter;
  const leaves=new T.MeshLambertMaterial({map:tex,flatShading:true});
  const shapes={crown:new T.IcosahedronGeometry(1,1),tuft:new T.IcosahedronGeometry(1,0),fir:new T.ConeGeometry(1,1,7),stem:new T.CylinderGeometry(.70,1,1,6)};
  const groups={},dummy=new T.Object3D();
  function part(type,x,y,z,w,h,d,color,angle=0,tilt=0){
    dummy.position.set(x,y,z);dummy.scale.set(w,h,d);dummy.rotation.set(0,angle,tilt);dummy.updateMatrix();
    (groups[type]??=[]).push([dummy.matrix.clone(),new T.Color(color)]);
  }
  const species=[
    {name:'maple',bark:'#694c41',w:.33,h:.22,n:8,colors:['#a24430','#c4542c','#dd6834','#ee8b3d']},
    {name:'birch',bark:'#e5d6b1',w:.20,h:.24,n:7,colors:['#c59e38','#dab644','#eac450','#f1d773']},
    {name:'oak',bark:'#635142',w:.38,h:.18,n:9,colors:['#99623b','#b3793b','#bf8e44','#d1a153']},
    {name:'rowan',bark:'#846451',w:.24,h:.17,n:6,colors:['#b15b36','#ce7635','#d88d41','#ebad51']},
    {name:'spruce',bark:'#615343'}, {name:'linden',bark:'#7b6751',w:.28,h:.23,n:7,colors:['#969343','#a9a54c','#c1af56','#d5ba68']}
  ];
  function tree(x,z,H,k){
    const s=species[k],angle=rand()*6.28,spread=.84+rand()*.32;
    part('stem',x,H*.36,z,H*.044,H*.73,H*.044,s.bark);
    if(k===4){for(let j=0;j<4;j++)part('fir',x,H*(.35+.17*j),z,H*(.31-.052*j),H*(.51-.055*j),H*(.31-.052*j),['#3f6756','#4c7460','#588168','#6d9170'][j],angle+j*.4);return}
    if(k===1)for(let j=0;j<5;j++)part('stem',x,H*(.08+j*.10),z,H*.044*(1-j*.035),.05,H*.044*(1-j*.035),'#766d60');
    for(let j=0;j<s.n;j++){
      const a=angle+j*2.3999,ring=j===0?0:H*s.w*(.40+rand()*.45),cx=x+ring*Math.cos(a),cz=z+ring*Math.sin(a);
      const cy=H*(j===0?.87:.60+rand()*.18),r=H*s.w*(.54+rand()*.29)*spread;
      part('stem',(cx+x)/2,H*.48,(cz+z)/2,H*.022,H*.31,H*.022,s.bark,-a,ring?-.48:0);
      part('crown',cx,cy,cz,r,H*s.h*(.85+rand()*.31),r*.86,s.colors[j%4],a);
      part('tuft',cx+r*.36,cy+.10*H,cz,r*.61,H*s.h*.62,r*.65,s.colors[(j+1)%4],a);
    }
    for(let j=0;j<14;j++){const a=rand()*6.28,r=rand()*H*.47;
      box(x+Math.cos(a)*r,-.048,z+Math.sin(a)*r,.08+rand()*.16,.018,.07+rand()*.07,s.colors[j%4],'solid',a)}
  }
  function bush(x,z,size,k){
    const shades=[['#893e34','#ac503e','#bc674c'],['#687749','#7b884a','#9a9d57'],['#946d42','#b78a43','#c9a754']][k];
    for(let j=0;j<5;j++){
      const a=j*2.4,r=j?.48*size:0;
      part('tuft',x+r*Math.cos(a),size*(j?.31:.51),z+r*Math.sin(a),size*.55,size*(j?.52:.64),size*.55,shades[j%3],a);
      if(!k)for(let b=0;b<3;b++)box(x+(rand()-.5)*size,.58*size+rand()*.19,z+(rand()-.5)*size,.081,.075,.08,'#d3855c');
    }
  }
  const placed=[];
  function plant(x,z,h,k){
    if(!canPlant(x,z)||placed.some(p=>Math.hypot(x-p[0],z-p[1])<2.55))return;
    tree(x,z,h,k);placed.push([x,z]);
  }
  for(const [x,z,h,k] of [[-12,3,3.8,1],[9,1.9,3.6,0],[-9,6.8,2.9,3],[15,1.4,4.8,1],[-17,-3,4.3,0],[16,-6,5.1,2],[-11,-12,4.1,1],[6,-13,4,0],[17,-12,4.4,4]])plant(x,z,h,k);
  for(let i=0;i<785;i++){
    const x=rand()*103-51,z=rand()*77-60;
    if(Math.abs(x)<13&&z>1&&rand()<.86)continue;
    if(z< -24 && Math.sin(x*.19+z*.12)+Math.cos(z*.27)>.84)continue;
    plant(x,z,2.6+rand()*3.3,Math.floor(rand()*6));
  }
  for(let i=0;i<550;i++){
    const x=rand()*80-40,z=rand()*53-43;
    if(canPlant(x,z))bush(x,z,.44+rand()*.85,i%3);
  }
  for(let i=0;i<110;i++){
    const x=rand()*86-26,z=farShore(x)+4+rand()*11;
    if(i%3===0)bush(x,z,.65+rand(),i%3);else tree(x,z,2.4+rand()*3,i%6);
  }
  for(const [type,items] of Object.entries(groups)){
    const mesh=new T.InstancedMesh(shapes[type],type==='stem'?new T.MeshLambertMaterial():leaves,items.length);
    items.forEach(([m,c],i)=>{mesh.setMatrixAt(i,m);mesh.setColorAt(i,c)});mesh.castShadow=true;mesh.receiveShadow=true;scene.add(mesh);
  }
}
