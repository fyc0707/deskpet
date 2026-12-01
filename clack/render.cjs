// Bake the black cat's drawing layers from the user's local Clack Clack 0.2.32.
// Only the verified drawing routines are evaluated, without the app, WebView or input bridge.
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const crypto = require('node:crypto');
const { brotliDecompressSync } = require('node:zlib');
const { createCanvas, Path2D, DOMMatrix } = require('@napi-rs/canvas');
const exe = fs.readFileSync(path.join(process.env.LOCALAPPDATA, 'Clack Clack', 'clack-clack.exe'));
const name = Buffer.from('/assets/index-BEkGk2zB.js');
const start = exe.indexOf(name);
if (start < 0) throw Error('Unsupported Clack Clack build');
const source = brotliDecompressSync(exe.subarray(start + name.length)).toString();
if (crypto.createHash('sha256').update(source).digest('hex') !== '63f756c14d9a3c5853f9ddc5627745604a388ead0e088605c2c4b7e88b93ae50') throw Error('Drawing bundle mismatch');
const drawing = source.slice(source.indexOf('const D='), source.indexOf('const ws='));
const sandbox = vm.createContext({ Path2D, DOMMatrix, $e: {}, C: {width:512,height:432,anchorX:230,anchorY:405} });
const paint = vm.runInContext(drawing + `;(function(ctx, group, index, layer) {
    const fur = Dt.black, p = new Je({}).pose;
    const a = index / 4;
    ctx.lineJoin = ctx.lineCap = 'round';
    if (group === 'arrival' || group === 'rise' || group === 'pivot') {
        const window = group==='arrival'?[9200,10198]:group==='rise'?[1554,2418]:[5423,5998];
        const exchange = Le('black','black',window[0]+(window[1]-window[0])*index/11,1);
        const pose = group==='arrival'?exchange.visitor:exchange.resident;
        bs(ctx,{...pose,x:231,y:330});
        return;
    }
    if (group === 'walk') {
        bs(ctx,{ breed:'black',x:231,y:330,stand:1,heading:1,look:.56,pitch:0,
          tension:index===24?1:0,lean:0,stride:index===24?0:1,step:index*Math.PI/12,crouch:0 });
        return;
    }
    if(group==='face' || group==='ears'){
        const originalEye=es;es=()=>{};
        try{
            if(group==='ears'){p.earLeft=-index;p.earRight=index;}
            else {if(index===1)p.earLeft=-15;if(index===2)p.earRight=15;}
            nn(ctx,p,fur);
        }finally{es=originalEye;}
        return;
    }
    if(group==='body'){en(ctx,p,fur);return;}
    if(group==='head'){p.closed=index/12;nn(ctx,p,fur);return;}
    if(group==='armL' || group==='armR'){Ts.prototype.drawArm.call({ctx},p,group==='armL'?'left':'right',fur);return;}
    if(layer===0){ts(ctx,p,fur);en(ctx,p,fur);}
    else {for(const side of ['left','right'])Ts.prototype.drawArm.call({ctx},p,side,fur);nn(ctx,p,fur);}
})`, sandbox);
// Tiles 0–1 are seated transition layers, 2–25 gait phases, 26 the duel,
 // 27 the body, 28–40 the eyelids and 41–42 the individual forepaws.
const frames=[['idle',0,0],['idle',0,1]];
for(let i=0;i<=24;i++)frames.push(['walk',i,0]);
frames.push(['body',0,0]);
for(let i=0;i<=12;i++)frames.push(['head',i,0]);
frames.push(['armL',0,0],['armR',0,0]);
for(let i=0;i<3;i++)frames.push(['face',i,0]);
for(let angle=-12;angle<=32;angle+=2)frames.push(['ears',angle,0]);
for(const motion of ['arrival','rise','pivot']) for(let i=0;i<12;i++) frames.push([motion,i,0]);
const w=380,h=370,cols=7;
const tile=createCanvas(w,h),pen=tile.getContext('2d');
const atlas=createCanvas(cols*w,Math.ceil(frames.length/cols)*h),out=atlas.getContext('2d');
const rim=createCanvas(w,h),edge=rim.getContext('2d');
frames.forEach(([group,index,layer],id)=>{
    pen.resetTransform();
    pen.clearRect(0,0,w,h);
    pen.save();
    pen.translate(-50,-34);
    paint(pen,group,index,layer);
    pen.restore();
    // Restore the narrow light edge so the black silhouette remains visible
    // on a dark desktop. Draw it behind the original coat and contour.
    edge.clearRect(0,0,w,h);
    for(let step=0;step<8;step++){
        const angle=step*Math.PI/4;
        edge.drawImage(tile,2.7*Math.cos(angle),2.7*Math.sin(angle));
    }
    edge.globalCompositeOperation='source-in';
    edge.fillStyle='#C3C8CD';
    edge.fillRect(0,0,w,h);
    edge.globalCompositeOperation='source-over';
    const x=(id%cols)*w,y=Math.floor(id/cols)*h;
    out.drawImage(rim,x,y);
    out.drawImage(tile,x,y);
});
fs.writeFileSync(path.join(__dirname,'black.png'),atlas.toBuffer('image/png'));
