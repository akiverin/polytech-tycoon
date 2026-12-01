// Rows run from the outer end of the left arm to the bend, then on to the right end.
// null denotes an unlabelled bay on the supplied plan. Its walls still occupy space.
const bentRows={
  1:[['2116','2115','2114'],['2110','2110А','2109','2108','2107'],['cloak',null,null],[null,null]],
  4:[[null,null,'2408'],['2206','2402'],['2410',null,'2411'],['2412','2413']],
  5:[['2555','2554','2553','2552'],['2557',null,'2559'],['2501','2502','2503','2504'],['2507','2506','2505']],
  6:[['2609','2610','2611'],['2608',null,'2605'],['2669','2668','2667','2666'],['2662','2663','2664']]
};
const tRows={
  2:[['1207','1208','1209','1211','1212','1214','1216','1217'],['1205','1204','1203','1202','1201'],['1224','1222','1221','1220','1219'],['1240','1239',null,'1236','1235','1234','1233'],['1225','1226','1227','1228','1229','1230','1231','1232']],
  3:[['1307','1308','1309','1310','1311','1312','1313',null,'1315'],['1306','1304','1303','1302','1301'],['1320','1318','1317','1316'],[null,'1340','1339','1338','1336','1335','1334','1333'],[null,'1326','1327','1328','1330','1331','1332']],
  4:[['1407','1408','1409','1410','1411','1412','1413','1414','1415','1416'],['1406','1404','1403','1402','1401'],['1419','1418','1417'],['1435','1433','1432','1431','1430','1429','1428'],[null,'1423','1424','1425','1426','1427']]
};
const names={wc:'Санузел',lift:'Лифт',cloak:'Гардероб',canteen:'Столовая',library:'Библиотека',blank:'Служебное помещение'};
const leftAngle=.39;
export const floorCount=w=>w===1?8:4;
export function floorLayout(w,f){
  if(![1,2].includes(w)||!Number.isInteger(f)||f<1||f>floorCount(w))return {rooms:[],slabs:[]};
  const rooms=[],slabs=[];
  function room(key,kind,u,v,width,depth,angle=0,display=key){
    const c=Math.cos(angle),s=Math.sin(angle);
    const x=u*c+v*s,z=v*c-u*s;
    rooms.push({id:w+'-'+f+'-'+key,wing:w,floor:f,code:display,name:names[kind]||'Аудитория '+display,kind,x,z,width,depth,angle});
  }
  function numbered(num,x,z,ww,dd,a=0){
    if(!num){room('blank'+rooms.length,'blank',x,z,ww,dd,a);return}
    if(num==='cloak'){room('service','cloak',x,z,ww,dd,a);return}
    room(num,'class',x,z,ww,dd,a);
  }
  function row(nums,start,end,z,depth,angle=0){
    const step=(end-start)/nums.length;
    nums.forEach((code,i)=>numbered(code,start+(i+.5)*step,z,step-.04,depth,angle));
  }
  if(w===1){
    const L=14,R=14;
    slabs.push([-L/2,0,L+.08,7.9,leftAngle],[R/2,0,R+.08,7.9,0],[0,0,2.25,7.9,0]);
    if(f===7){
      room('lib','library',-7,0,13.65,7.36,leftAngle);
      room('reading','library',6,0,11.7,7.36);
      rooms.at(-1).name='Читальный зал';rooms.at(-1).shared=w+'-'+f+'-lib';
    }else if(bentRows[f]){
      const [lb,lf,rb,rf]=bentRows[f];
      row(lb,-L,-.9,-2.13,3.0,leftAngle);row(lf,-L,-.9,2.13,3.0,leftAngle);
      row(rb,.9,12,-2.13,3);row(rf,.9,12,2.13,3);
    }else{
      room('service',f===3?'canteen':'blank',-11.65,0,4.4,7.4,leftAngle);
      for(let i=0;i<8;i++){
        const j=i%4, u=[-7.25,-2.95,3.45,8.85][j], code=String(f*100+i+1);
        room(code,'class',u,i<4?-2.13:2.13,j<2?4.1:5.2,3,j<2?leftAngle:0,''+w+code);
      }
    }
    room('wc','wc',13,-2.13,1.86,3);room('lift','lift',13,2.13,1.86,3);
  }else{
    slabs.push([0,0,34,8,0],[0,11,8.3,14.4,0]);
    const [back,left,right,downL,downR]=tRows[f]||[[null,null,null],[null],[null],[null],[null]];
    row(back,-17,17,-2.13,3);row(left,-17,-4,2.13,3);row(right,4,17,2.13,3);
    for(const [side,arr] of [[-1,downL],[1,downR]]){
      const size=14/arr.length;
      arr.forEach((code,i)=>numbered(code,side*2.35,4+(i+.5)*size,3.4,size-.045));
    }
    room('wc','wc',-2.42,2,2.65,3);room('lift','lift',2.42,2,2.65,3);
  }
  return {rooms,slabs};
}
export function localPoint(r,dx,dz){return {x:r.x+dx*Math.cos(r.angle)+dz*Math.sin(r.angle),z:r.z-dx*Math.sin(r.angle)+dz*Math.cos(r.angle)}}
export function contains(r,p){
  const x=p.x-r.x,z=p.z-r.z,c=Math.cos(r.angle),s=Math.sin(r.angle);
  return Math.abs(x*c-z*s)<=r.width/2 && Math.abs(x*s+z*c)<=r.depth/2;
}
