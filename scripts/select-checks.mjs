// Chooses the checks for a pull request or release: a quick core set plus the
// checks for whatever changed since the base. The nightly run uses --full.
// Usage: node scripts/select-checks.mjs [--full] [--base <ref>]
// Writes node_tests, browser_checks, native and report_native to $GITHUB_OUTPUT
// when it is set, and prints the same summary.
import {readFileSync,readdirSync,appendFileSync} from 'node:fs';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import {basename,dirname,posix,resolve} from 'node:path';

// Fast (a few seconds each) and broad: imports, evidence, every page family,
// exports, the viewer, reports, the editor, updates and the desktop wiring.
export const CORE_NODE=[
 'imports','imports-firewalls','auvik-neighbors','switchport-import','evidence-reopen','compatibility',
 'layout','diagram','presentation','site-map-layers','standard-port-map','portmap-letter-default',
 'interactive-html','report-package','visio-lineweight','page-cache','document-pages',
 'editor-interactions','editor-recovery','hardware','device-types','connection-types',
 'update-notes','window-placement','select-checks'
].map(n=>`tests/${n}.test.mjs`);
// The app opens, the sample loads, pages, properties, the site map and the HTML viewer work.
export const CORE_BROWSER=['page-navigation','editor-properties','site-map','interactive-html'];
// Every hosted browser suite, run nightly (and in core mode when its script changed).
export const FULL_BROWSER=['color-picker','form-controls','transparent-hops','cable-proximity','editor-properties',
 'documentation','page-navigation','actual-size','user-guide','settings-preview','connection-labels',
 'adaptive-port-map','standard-port-map','page-layout-defaults','direct-transforms','device-rotation',
 'panel-content','interactive-html','device-stacks','port-sizing-controls','wireless-paper',
 'port-map-details','paper-controls','site-map'];
// Paths whose change needs the native window, update and rollback lifecycle check.
const NATIVE=[/^desktop\//,/^tests\/desktop\//,/^scripts\/build-windows\.ps1$/,/^scripts\/package-release\.py$/];
const REPORT_NATIVE=[/^desktop\/SwitchportReports\//,/^tests\/report-paper-native\//,/^src\/web\/reports\//];

const root=resolve(fileURLToPath(new URL('..',import.meta.url)));
const git=(...args)=>execFileSync('git',args,{cwd:root,encoding:'utf8',stdio:['ignore','pipe','ignore']}).trim();
const allNode=()=>readdirSync(resolve(root,'tests')).filter(f=>f.endsWith('.test.mjs')).sort().map(f=>`tests/${f}`);
const allBrowser=()=>{const present=new Set(readdirSync(resolve(root,'tests')).filter(f=>/^browser-.+\.mjs$/.test(f)).map(f=>f.slice(8,-4)));return FULL_BROWSER.filter(b=>present.has(b));};

function previousRelease(){
 try{return git('describe','--tags','--abbrev=0','--match','v*','HEAD^');}catch{return null;}
}

// Tests that import a changed file directly, or whose name contains its name.
export function relatedTests(changed,tests,read){
 const picked=new Set();
 for(const test of tests){
  const text=read(test),dir=posix.dirname(test);
  const imports=[...text.matchAll(/(?:from|import)\s*\(?\s*['"](\.{1,2}\/[^'"]+)['"]/g)].map(m=>posix.normalize(posix.join(dir,m[1])));
  for(const file of changed){
   if(file===test||imports.includes(file)){picked.add(test);break;}
   const stem=basename(file).replace(/\.(test\.)?m?js$/,'');
   if(/\.m?js$/.test(file)&&file.startsWith('src/')&&stem.length>3&&(basename(test).startsWith(stem+'.')||basename(test).startsWith(stem+'-'))){picked.add(test);break;}
  }
 }
 return [...picked];
}

export function selectChecks({full=false,changed=null,nodeTests,browserChecks,read}){
 if(full||!changed)return {mode:full?'full':'full (no base)',node:nodeTests,browser:browserChecks,native:true,reportNative:true};
 const node=new Set(CORE_NODE.filter(t=>nodeTests.includes(t)));
 for(const t of relatedTests(changed,nodeTests,read))node.add(t);
 const browser=new Set(CORE_BROWSER.filter(b=>browserChecks.includes(b)));
 for(const file of changed){const m=/^tests\/browser-(.+)\.mjs$/.exec(file);if(m&&browserChecks.includes(m[1]))browser.add(m[1]);}
 return {mode:'core',node:[...node].sort(),browser:[...browser],native:changed.some(f=>NATIVE.some(r=>r.test(f))),reportNative:changed.some(f=>REPORT_NATIVE.some(r=>r.test(f)))};
}

if(process.argv[1]&&resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 const args=process.argv.slice(2),full=args.includes('--full');
 let base=args.includes('--base')?args[args.indexOf('--base')+1]:'';
 let changed=null;
 if(!full){
  base||=previousRelease();
  try{if(base)changed=git('diff','--name-only',`${base}...HEAD`).split('\n').filter(Boolean);}catch{changed=null;}
 }
 const result=selectChecks({full,changed,nodeTests:allNode(),browserChecks:allBrowser(),read:f=>readFileSync(resolve(root,f),'utf8')});
 const lines=[
  `mode=${result.mode}`,`base=${base||''}`,`changed_files=${changed?changed.length:''}`,
  `node_tests=${result.node.join(' ')}`,`browser_checks=${result.browser.join(' ')}`,
  `native=${result.native}`,`report_native=${result.reportNative}`
 ];
 console.log(lines.join('\n'));
 if(process.env.GITHUB_OUTPUT)appendFileSync(process.env.GITHUB_OUTPUT,lines.join('\n')+'\n');
}
