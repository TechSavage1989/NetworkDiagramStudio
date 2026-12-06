import test from 'node:test';
import assert from 'node:assert/strict';
import {CORE_NODE,CORE_BROWSER,FULL_BROWSER,relatedTests,selectChecks} from '../scripts/select-checks.mjs';

const files={
 'tests/a.test.mjs':"import {x} from '../src/web/routing.mjs';",
 'tests/routing-distance.test.mjs':"import {y} from '../src/web/other.mjs';",
 'tests/b.test.mjs':"import {z} from '../src/web/layout.mjs';",
 ...Object.fromEntries(CORE_NODE.map(t=>[t,'']))
};
const nodeTests=Object.keys(files),read=f=>files[f];

test('core mode adds tests importing or named after changed modules',()=>{
 const r=selectChecks({changed:['src/web/routing.mjs'],nodeTests,browserChecks:FULL_BROWSER,read});
 assert.equal(r.mode,'core');
 assert.ok(r.node.includes('tests/a.test.mjs')&&r.node.includes('tests/routing-distance.test.mjs'));
 assert.ok(!r.node.includes('tests/b.test.mjs'));
 for(const t of CORE_NODE)assert.ok(r.node.includes(t),t);
 assert.deepEqual(r.browser,CORE_BROWSER);
 assert.equal(r.native,false);
});

test('changed tests, browser suites and desktop files are included',()=>{
 const r=selectChecks({changed:['tests/b.test.mjs','tests/browser-wireless-paper.mjs','desktop/Studio.cs'],nodeTests,browserChecks:FULL_BROWSER,read});
 assert.ok(r.node.includes('tests/b.test.mjs'));
 assert.ok(r.browser.includes('wireless-paper'));
 assert.equal(r.native,true);
 assert.equal(r.reportNative,false);
 assert.equal(selectChecks({changed:['src/web/reports/scene.mjs'],nodeTests,browserChecks:FULL_BROWSER,read}).reportNative,true);
});

test('full mode, or no known base, runs everything',()=>{
 for(const r of [selectChecks({full:true,changed:[],nodeTests,browserChecks:FULL_BROWSER,read}),selectChecks({changed:null,nodeTests,browserChecks:FULL_BROWSER,read})]){
  assert.deepEqual(r.node,nodeTests);assert.deepEqual(r.browser,FULL_BROWSER);assert.equal(r.native,true);assert.equal(r.reportNative,true);
 }
});

test('relatedTests ignores unrelated changes',()=>{
 assert.deepEqual(relatedTests(['docs/x.md'],nodeTests,read),[]);
});
