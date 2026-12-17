const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const source = fs.readFileSync(path.resolve(__dirname, '../../../wwwroot/js/site.js'), 'utf8');

// Yalnız uygulamanın Escape/odak ekini sınar; Bootstrap veya tarayıcı taklidi değildir.
function page({mobile=true, expanded=true, dropdown=false}={}) {
    const handlers={}, labels={}, calls=[];
    const trigger={focus:()=>calls.push('dropdown-focus')};
    const menu={addEventListener:(name, fn)=>{handlers[name]=fn;},
        querySelector:()=>dropdown ? {parentElement:{querySelector:()=>trigger}} : null,
        classList:{contains:()=>expanded}};
    const toggle={setAttribute:(name,value)=>{labels[name]=value;},
        getClientRects:()=>mobile ? [{}] : [], focus:()=>calls.push('menu-focus')};
    const bootstrap={
        Dropdown:{getOrCreateInstance:element=>{assert.equal(element,trigger);return {hide:()=>calls.push('dropdown-hide')};}},
        Collapse:{getOrCreateInstance:(element,options)=>{
            assert.equal(element,menu);assert.equal(options.toggle,false);
            return {hide:()=>calls.push('menu-hide')};}}
    };
    vm.runInNewContext(source,{document:{getElementById:()=>menu,querySelector:()=>toggle},window:{bootstrap}});
    const key = value => handlers.keydown({key:value,preventDefault:()=>calls.push('prevent'),
        stopPropagation:()=>calls.push('stop')});
    return {handlers,labels,calls,key};
}

test('Bootstrap open/close events update the mobile button name',()=>{
    const p=page();p.handlers['shown.bs.collapse']();assert.equal(p.labels['aria-label'],'Menüyü kapat');
    p.handlers['hidden.bs.collapse']();assert.equal(p.labels['aria-label'],'Menüyü aç');
});
test('Escape closes the active dropdown first and returns focus to its trigger',()=>{
    const p=page({dropdown:true});p.key('Escape');
    assert.deepEqual(p.calls,['dropdown-hide','dropdown-focus','prevent','stop']);
});
test('Escape closes an expanded mobile menu and returns focus to the toggle',()=>{
    const p=page();p.key('Escape');assert.deepEqual(p.calls,['menu-hide','menu-focus','prevent','stop']);
});
test('Escape leaves desktop navigation and unrelated focus intact',()=>{
    const p=page({mobile:false});p.key('Escape');assert.deepEqual(p.calls,[]);
});
test('Escape does not open or refocus a closed mobile menu',()=>{
    const p=page({expanded:false});p.key('Escape');assert.deepEqual(p.calls,[]);
});
test('Other keys remain available to native controls and Bootstrap',()=>{
    const p=page({dropdown:true});p.key('ArrowDown');p.key('Tab');p.key('Enter');assert.deepEqual(p.calls,[]);
});
test('Missing navigation or Bootstrap leaves the document usable without an exception',()=>{
    for(const window of [{},{bootstrap:{}}])
        assert.doesNotThrow(()=>vm.runInNewContext(source,{document:{getElementById:()=>null,querySelector:()=>null},window}));
});

function serviceSummary(option) {
    let change;
    const selection={selectedOptions:[option],addEventListener:(_,fn)=>{change=fn;}};
    const summary={textContent:''};
    vm.runInNewContext(source,{window:{},document:{
        getElementById:id=>id==='secim-hizmet'?selection:id==='randevu-hizmet-bilgisi'?summary:null,
        querySelector:()=>null}});
    return {selection,summary,change:()=>change()};
}
test('The selected service shows server supplied duration and formatted price without arithmetic',()=>{
    const p=serviceSummary({value:'4',dataset:{duration:'45',price:'1.234,56'}});
    assert.match(p.summary.textContent,/45 dakika · 1.234,56 TL/);
    p.selection.selectedOptions=[{value:'5',dataset:{duration:'20',price:'75,00'}}];p.change();
    assert.match(p.summary.textContent,/20 dakika · 75,00 TL/);
});
test('Clearing the service restores a useful empty description',()=>{
    const p=serviceSummary({value:'',dataset:{}});assert.match(p.summary.textContent,/bir hizmet seçiniz/);
});
test('The summary treats even unexpected data as text, never HTML',()=>{
    const p=serviceSummary({value:'4',dataset:{duration:'<b>fixture</b>',price:'1'}});
    assert.equal(Object.hasOwn(p.summary,'innerHTML'),false);
    assert.match(p.summary.textContent,/<b>fixture<\/b>/);
});
