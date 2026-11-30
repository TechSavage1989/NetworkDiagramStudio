import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {inflateSync} from 'node:zlib';
import {sampleSite} from '../src/web/sample.mjs';
import {buildPages,exportVisio} from '../src/web/diagram/index.mjs';
import {svgPage,linePatternDashes,LINE_PATTERNS} from '../src/web/diagram/scene.mjs';
import {exportPdf} from '../src/web/report-export.mjs';
import {exportInteractiveHtml} from '../src/web/interactive-html.mjs';
import {parseConnections,connectionText} from '../src/web/connection-popover.mjs';
import {unzip} from '../src/web/zip.mjs';

const require=createRequire(import.meta.url),jspdf=require('../src/web/vendor/jspdf.umd.min.js');
const siteMap=project=>buildPages(project).find(p=>p.name==='Site Map');
const line=(p,a,b)=>p.items.find(i=>i.type==='path'&&i.siteMapEdge&&i.siteMapEdge.includes(a)&&i.siteMapEdge.includes(b));
// Fictional sample: SW-1 to SW-2 is inferred, EDGE-01 to SW-1 a VPN, SW-2's
// access points wireless bridges; the rest stay as they are.
function layered(){
 const project=sampleSite();
 for(const l of project.links){
  const ends=[l.a,l.b];
  if(ends.includes('sw-1')&&ends.includes('sw-2'))l.status='inferred';
  else if(ends.includes('edge')&&ends.includes('sw-1'))l.media='IPsec VPN';
  else if(ends.includes('sw-2')&&ends.some(id=>/^ap-/.test(id)))l.media='Wireless bridge';
 }
 return project;
}

test('site map lines take a pattern for inferred, wireless and VPN connections, with a key',()=>{
 const plain=siteMap(sampleSite());
 assert.ok(plain.items.filter(i=>i.siteMapEdge).every(i=>!i.linePattern),'a plain site has solid lines');
 assert.ok(!plain.items.some(i=>i.editKey?.includes('|legend|patterns|')),'no line style key without patterns');
 const p=siteMap(layered());
 assert.equal(line(p,'sw-1','device:sw-2').linePattern,'inferred');
 assert.equal(line(p,'device:edge','device:sw-1').linePattern,'vpn');
 assert.equal(line(p,'device:sw-2','group:aps').linePattern,'wireless');
 assert.equal(line(p,'device:sw-1','group:aps').linePattern,undefined);
 // The key lists the styles in use, below the colors and above the map.
 const keys=p.items.filter(i=>i.type==='text'&&i.editKey?.includes('|legend|patterns|')).map(i=>i.value);
 assert.deepEqual(keys,['LINE STYLES',...Object.values(LINE_PATTERNS)]);
 const keyBottom=Math.max(...p.items.filter(i=>i.editKey?.includes('|legend|patterns|')).map(i=>i.y+i.h));
 assert.ok(p.items.filter(i=>i.type==='device'&&i.siteMapNode).every(c=>c.y>keyBottom),'cards sit below the key');
 // A link that is confirmed beside an inferred one keeps the line solid.
 const mixed=layered();mixed.links.push({a:'sw-1',ap:'1/1/28',b:'sw-2',bp:'1/1/28',media:'DAC',speed:10e9});
 assert.equal(line(siteMap(mixed),'sw-1','device:sw-2').linePattern,undefined);
});

test('patterns reach SVG, PDF and Visio, and the lines carry every connection',async()=>{
 const p=siteMap(layered()),svg=svgPage(p),inferred=line(p,'sw-1','device:sw-2');
 const dash=linePatternDashes('inferred',inferred.weight).map(n=>Math.round(n*1e5)/1e5).join(' ');
 assert.match(svg,new RegExp('data-line-pattern="inferred"[^>]*stroke-dasharray="'+dash+'"'));
 assert.match(svg,/data-line-pattern="wireless"/);assert.match(svg,/data-line-pattern="vpn"/);
 // The access point line carries both of its links, by port and device name.
 const aps=line(p,'device:sw-1','group:aps');
 assert.equal(aps.siteMapConnections.length,2);
 assert.deepEqual(aps.siteMapConnections.map(c=>c.bn).sort(),['AP-Library','AP-Studio']);
 const attr=svg.match(/<path class="diagram-cable"[^>]*data-connections="([^"]*)"[^>]*data-drawing-key="Site Map\|line\|device:sw-1~group:aps/);
 assert.ok(attr,'connections attribute');
 const node={getAttribute:()=>attr[1].replace(/&quot;/g,'"').replace(/&apos;/g,"'").replace(/&amp;/g,'&')};
 assert.deepEqual(parseConnections(node),aps.siteMapConnections);
 assert.equal(connectionText(aps.siteMapConnections[0]),aps.siteMapConnections[0].ap+' on SW-1 — AP copper · 1 Gbps — eth0 on '+aps.siteMapConnections[0].bn);
 assert.match(connectionText({...inferred.siteMapConnections[0]}),/\(inferred\)$/);
 assert.deepEqual(parseConnections({getAttribute:()=>'not json'}),[]);
 // PDF: one dash operator per patterned line.
 const previous=globalThis.jspdf;globalThis.jspdf=jspdf;let bytes;try{bytes=await exportPdf([p]);}finally{if(previous===undefined)delete globalThis.jspdf;else globalThis.jspdf=previous;}
 const buffer=Buffer.from(bytes),text=buffer.toString('latin1');let content='';
 for(const m of text.matchAll(/<<[^>]*\/Length\s+(\d+)[^>]*>>\s*stream\r?\n/g)){const start=m.index+m[0].length,data=buffer.subarray(start,start+Number(m[1]));content+=(/\/FlateDecode/.test(m[0])?inflateSync(data):data).toString('latin1');}
 assert.equal((content.match(/\[[\d. ]+\] 0\.? d\n/g)||[]).length,3);
 // Visio: the connectors carry LinePattern 2 (dash), 3 (dot) and 4 (dash-dot).
 const files=await unzip(await exportVisio(layered(),[p]).arrayBuffer());
 const xml=new TextDecoder().decode(files.get('visio/pages/page1.xml')),connectors=[...xml.matchAll(/<Shape [^>]*NameU="Connector\.[^"]*"[^>]*>.*?<\/Shape>/gs)].map(m=>m[0]);
 const patterns=connectors.map(c=>c.match(/<Cell N="LinePattern" V="(\d+)"(?! F)/)?.[1]).filter(Boolean).sort();
 assert.deepEqual(patterns,['2','3','4']);
});

test('grouped and stacked site map cards show a device count badge',()=>{
 const p=siteMap(sampleSite()),group=p.items.find(i=>i.type==='device'&&/^group:/.test(i.siteMapNode));
 const badge=group.children.find(c=>c.type==='text');assert.equal(badge.value,'2');assert.ok(badge.size>=8);
 assert.ok(group.children.some(c=>c.name==='Device count'));
 const single=p.items.find(i=>i.type==='device'&&i.siteMapNode==='device:sw-1');
 assert.ok(!single.children.some(c=>c.type==='text'),'single devices have no badge');
 assert.match(svgPage(p),/>2<\/t/);
});

test('the interactive viewer lists a site map line\'s connections on hover and in its details',()=>{
 const p=siteMap(layered()),html=exportInteractiveHtml([{...p,svg:svgPage(p)}],{title:'Fictional campus'});
 assert.match(html,/<div id="popover" hidden><\/div>/);
 assert.match(html,/data-connections=/);
 assert.match(html,/Connections \('\+carried\.length\+'\)/);
});
