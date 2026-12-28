const fs=require('fs');
const out=process.argv[2] || 'Dist';
fs.mkdirSync(out+'/Looks',{recursive:true});
let n=33, rows=['TITLE "First Year - SDR"','# Lantern | display-referred RGB, red varies fastest','LUT_3D_SIZE '+n];
function curve(x) {return x + .094*Math.exp(-((x-.36)**2)/.074)*Math.min(1,x*4.4)}
for(let b=0;b<n;b++)for(let g=0;g<n;g++)for(let r=0;r<n;r++){
 let rgb=[r,g,b].map(x=>x/(n-1)), y=.2126*rgb[0]+.7152*rgb[1]+.0722*rgb[2];
 let amber=Math.pow(Math.sin(y*Math.PI),1.16)*(1.13-.54*y),toe=(1-y)**4, shoulder=y**4;
 let color=rgb.map((v,i)=>{
  let t=y+(v-y)*(.91+.09*amber);
  let base=.014+.952*curve(t);
  return base + [ .122,.010,-.094 ][i]*amber+[.001,.002,-.001][i]*toe+[.033,.013,-.026][i]*shoulder
 });
 rows.push(color.map(x=>Math.max(0,Math.min(1,x)).toFixed(6)).join(' '));
}
fs.writeFileSync(out+'/Looks/First Year.cube',rows.join('\n')+'\n');
const logo=fs.readFileSync('docs/lantern.png');
const header=Buffer.alloc(22);
header[2]=1; header[4]=1; header[10]=1; header[12]=32;
header.writeUInt32LE(logo.length,14); header[18]=22;
fs.writeFileSync('build/Lantern.ico',Buffer.concat([header,logo]));
