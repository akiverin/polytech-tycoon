import test from 'node:test';
import assert from 'node:assert/strict';
import {fresh, floorRooms, canVisit, offer, perform, role, faculty, teacherAt} from './management.js';

test('Only room 301 can receive the first investment across both eight-floor wings',()=>{
  const s=fresh();
  for(const wing of [1,2])for(let f=1;f<=8;f++){
    assert.equal(canVisit(s,wing,f),wing===1&&f===3);
    const rooms=floorRooms(wing,f);
    assert.ok(rooms.some(r=>r.kind==='wc')&&rooms.some(r=>r.kind==='lift'));
    for(const r of rooms)assert.equal(offer(s,r,'open')!==null,r.id==='1-3-301');
  }
  const rooms=floorRooms(1,3);
  assert.equal(rooms.filter(r=>r.kind==='class').length,8);
  assert.ok(rooms.filter(r=>r.kind==='class').every(r=>r.x>rooms.find(r=>r.kind==='canteen').x));
});

test('Upgrades, faculty transfers, tuition and the second wing are reachable with earned funds',()=>{
  const s=fresh(),[a,b]=floorRooms(1,3).filter(r=>r.kind==='class');
  perform(s,a,'open');assert.equal(perform(s,a,'open'),null);
  assert.equal(perform(s,a,'teach'),null);assert.equal(perform(s,a,'assign2'),null);
  perform(s,a,'assign');perform(s,a,'capacity');perform(s,a,'interior');
  const balance=s.money;perform(s,a,'teach');assert.equal(s.money,balance+6*350);
  perform(s,a,'teach');assert.equal(s.money,balance+8*350);assert.equal(s.attended,0);
  perform(s,b,'open');perform(s,b,'assign');assert.equal(teacherAt(s,a.id),null);
  while(s.lessons<5)perform(s,b,'teach');assert.equal(role(s),'Проректор');
  perform(s,a,'assign2');assert.equal(teacherAt(s,a.id),faculty[1]);assert.equal(teacherAt(s,b.id),faculty[0]);
  const lib=floorRooms(1,5)[0];assert.equal(lib.kind,'library');assert.ok(perform(s,lib,'open'));
  while(s.lessons<10)perform(s,b,'teach');assert.equal(role(s),'Ректор');
  for(const wing of [1,2])for(let f=1;f<=8;f++)assert.ok(canVisit(s,wing,f));
  s.money=0;const copy=JSON.stringify(s);assert.equal(perform(s,a,'capacity'),null);assert.equal(JSON.stringify(s),copy);
});
