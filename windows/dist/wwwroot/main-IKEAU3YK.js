var xx=Object.defineProperty,wx=Object.defineProperties;var Ex=Object.getOwnPropertyDescriptors;var Og=Object.getOwnPropertySymbols;var Mx=Object.prototype.hasOwnProperty,Ix=Object.prototype.propertyIsEnumerable;var Ng=(t,n,e)=>n in t?xx(t,n,{enumerable:!0,configurable:!0,writable:!0,value:e}):t[n]=e,I=(t,n)=>{for(var e in n||={})Mx.call(n,e)&&Ng(t,e,n[e]);if(Og)for(var e of Og(n))Ix.call(n,e)&&Ng(t,e,n[e]);return t},le=(t,n)=>wx(t,Ex(n));var gt=null,nl=!1,Nu=1,Sx=null,Je=Symbol("SIGNAL");function J(t){let n=gt;return gt=t,n}function al(){return gt}var ir={version:0,lastCleanEpoch:0,dirty:!1,producers:void 0,producersTail:void 0,consumers:void 0,consumersTail:void 0,recomputing:!1,consumerAllowSignalWrites:!1,consumerIsAlwaysLive:!1,kind:"unknown",producerMustRecompute:()=>!1,producerRecomputeValue:()=>{},consumerMarkedDirty:()=>{},consumerOnSignalRead:()=>{}};function rr(t){if(nl)throw new Error("");if(gt===null)return;gt.consumerOnSignalRead(t);let n=gt.producersTail;if(n!==void 0&&n.producer===t)return;let e,i=gt.recomputing;if(i&&(e=n!==void 0?n.nextProducer:gt.producers,e!==void 0&&e.producer===t)){gt.producersTail=e,e.lastReadVersion=t.version;return}let r=t.consumersTail;if(r!==void 0&&r.consumer===gt&&(!i||Tx(r,gt)))return;let o=no(gt),a={producer:t,consumer:gt,nextProducer:e,prevConsumer:r,lastReadVersion:t.version,nextConsumer:void 0};gt.producersTail=a,n!==void 0?n.nextProducer=a:gt.producers=a,o&&Vg(t,a)}function Fg(){Nu++}function sl(t){if(!(no(t)&&!t.dirty)&&!(!t.dirty&&t.lastCleanEpoch===Nu)){if(!t.producerMustRecompute(t)&&!to(t)){ol(t);return}t.producerRecomputeValue(t),ol(t)}}function Fu(t){if(t.consumers===void 0)return;let n=nl;nl=!0;try{for(let e=t.consumers;e!==void 0;e=e.nextConsumer){let i=e.consumer;i.dirty||kx(i)}}finally{nl=n}}function Pu(){return gt?.consumerAllowSignalWrites!==!1}function kx(t){t.dirty=!0,Fu(t),t.consumerMarkedDirty?.(t)}function ol(t){t.dirty=!1,t.lastCleanEpoch=Nu}function vi(t){return t&&Pg(t),J(t)}function Pg(t){t.producersTail=void 0,t.recomputing=!0}function or(t,n){J(n),t&&Lg(t)}function Lg(t){t.recomputing=!1;let n=t.producersTail,e=n!==void 0?n.nextProducer:t.producers;if(e!==void 0){if(no(t))do e=Lu(e);while(e!==void 0);n!==void 0?n.nextProducer=void 0:t.producers=void 0}}function to(t){for(let n=t.producers;n!==void 0;n=n.nextProducer){let e=n.producer,i=n.lastReadVersion;if(i!==e.version||(sl(e),i!==e.version))return!0}return!1}function yi(t){if(no(t)){let n=t.producers;for(;n!==void 0;)n=Lu(n)}t.producers=void 0,t.producersTail=void 0,t.consumers=void 0,t.consumersTail=void 0}function Vg(t,n){let e=t.consumersTail,i=no(t);if(e!==void 0?(n.nextConsumer=e.nextConsumer,e.nextConsumer=n):(n.nextConsumer=void 0,t.consumers=n),n.prevConsumer=e,t.consumersTail=n,!i)for(let r=t.producers;r!==void 0;r=r.nextProducer)Vg(r.producer,r)}function Lu(t){let n=t.producer,e=t.nextProducer,i=t.nextConsumer,r=t.prevConsumer;if(t.nextConsumer=void 0,t.prevConsumer=void 0,i!==void 0?i.prevConsumer=r:n.consumersTail=r,r!==void 0)r.nextConsumer=i;else if(n.consumers=i,!no(n)){let o=n.producers;for(;o!==void 0;)o=Lu(o)}return e}function no(t){return t.consumerIsAlwaysLive||t.consumers!==void 0}function ll(t){Sx?.(t)}function Tx(t,n){let e=n.producersTail;if(e!==void 0){let i=n.producers;do{if(i===t)return!0;if(i===e)break;i=i.nextProducer}while(i!==void 0)}return!1}function cl(t,n){return Object.is(t,n)}function va(t,n){let e=Object.create(Ax);e.computation=t,n!==void 0&&(e.equal=n);let i=()=>{if(sl(e),rr(e),e.value===ba)throw e.error;return e.value};return i[Je]=e,ll(e),i}var il=Symbol("UNSET"),rl=Symbol("COMPUTING"),ba=Symbol("ERRORED"),Ax=le(I({},ir),{value:il,dirty:!0,error:null,equal:cl,kind:"computed",producerMustRecompute(t){return t.value===il||t.value===rl},producerRecomputeValue(t){if(t.value===rl)throw new Error("");let n=t.value;t.value=rl;let e=vi(t),i,r=!1;try{i=t.computation(),J(null),r=n!==il&&n!==ba&&i!==ba&&t.equal(n,i)}catch(o){i=ba,t.error=o}finally{or(t,e)}if(r){t.value=n;return}t.value=i,t.version++}});function Rx(){throw new Error}var Bg=Rx;function jg(t){Bg(t)}function Vu(t){Bg=t}var Ox=null;function Bu(t,n){let e=Object.create(ya);e.value=t,n!==void 0&&(e.equal=n);let i=()=>Hg(e);return i[Je]=e,ll(e),[i,a=>io(e,a),a=>ju(e,a)]}function Hg(t){return rr(t),t.value}function io(t,n){Pu()||jg(t),t.equal(t.value,n)||(t.value=n,Nx(t))}function ju(t,n){Pu()||jg(t),io(t,n(t.value))}var ya=le(I({},ir),{equal:cl,value:void 0,kind:"signal"});function Nx(t){t.version++,Fg(),Fu(t),Ox?.(t)}var Hu=le(I({},ir),{consumerIsAlwaysLive:!0,consumerAllowSignalWrites:!0,dirty:!0,kind:"effect"});function Uu(t){if(t.dirty=!1,t.version>0&&!to(t))return;t.version++;let n=vi(t);try{t.cleanup(),t.fn()}finally{or(t,n)}}function ce(t){return typeof t=="function"}function ro(t){let e=t(i=>{Error.call(i),i.stack=new Error().stack});return e.prototype=Object.create(Error.prototype),e.prototype.constructor=e,e}var dl=ro(t=>function(e){t(this),this.message=e?`${e.length} errors occurred during unsubscription:
${e.map((i,r)=>`${r+1}) ${i.toString()}`).join(`
  `)}`:"",this.name="UnsubscriptionError",this.errors=e});function ar(t,n){if(t){let e=t.indexOf(n);0<=e&&t.splice(e,1)}}var de=class t{constructor(n){this.initialTeardown=n,this.closed=!1,this._parentage=null,this._finalizers=null}unsubscribe(){let n;if(!this.closed){this.closed=!0;let{_parentage:e}=this;if(e)if(this._parentage=null,Array.isArray(e))for(let o of e)o.remove(this);else e.remove(this);let{initialTeardown:i}=this;if(ce(i))try{i()}catch(o){n=o instanceof dl?o.errors:[o]}let{_finalizers:r}=this;if(r){this._finalizers=null;for(let o of r)try{Ug(o)}catch(a){n=n??[],a instanceof dl?n=[...n,...a.errors]:n.push(a)}}if(n)throw new dl(n)}}add(n){var e;if(n&&n!==this)if(this.closed)Ug(n);else{if(n instanceof t){if(n.closed||n._hasParent(this))return;n._addParent(this)}(this._finalizers=(e=this._finalizers)!==null&&e!==void 0?e:[]).push(n)}}_hasParent(n){let{_parentage:e}=this;return e===n||Array.isArray(e)&&e.includes(n)}_addParent(n){let{_parentage:e}=this;this._parentage=Array.isArray(e)?(e.push(n),e):e?[e,n]:n}_removeParent(n){let{_parentage:e}=this;e===n?this._parentage=null:Array.isArray(e)&&ar(e,n)}remove(n){let{_finalizers:e}=this;e&&ar(e,n),n instanceof t&&n._removeParent(this)}};de.EMPTY=(()=>{let t=new de;return t.closed=!0,t})();var zu=de.EMPTY;function ul(t){return t instanceof de||t&&"closed"in t&&ce(t.remove)&&ce(t.add)&&ce(t.unsubscribe)}function Ug(t){ce(t)?t():t.unsubscribe()}var mn={onUnhandledError:null,onStoppedNotification:null,Promise:void 0,useDeprecatedSynchronousErrorHandling:!1,useDeprecatedNextContext:!1};var oo={setTimeout(t,n,...e){let{delegate:i}=oo;return i?.setTimeout?i.setTimeout(t,n,...e):setTimeout(t,n,...e)},clearTimeout(t){let{delegate:n}=oo;return(n?.clearTimeout||clearTimeout)(t)},delegate:void 0};function fl(t){oo.setTimeout(()=>{let{onUnhandledError:n}=mn;if(n)n(t);else throw t})}function Ca(){}var zg=$u("C",void 0,void 0);function $g(t){return $u("E",void 0,t)}function Wg(t){return $u("N",t,void 0)}function $u(t,n,e){return{kind:t,value:n,error:e}}var sr=null;function ao(t){if(mn.useDeprecatedSynchronousErrorHandling){let n=!sr;if(n&&(sr={errorThrown:!1,error:null}),t(),n){let{errorThrown:e,error:i}=sr;if(sr=null,e)throw i}}else t()}function Gg(t){mn.useDeprecatedSynchronousErrorHandling&&sr&&(sr.errorThrown=!0,sr.error=t)}var lr=class extends de{constructor(n){super(),this.isStopped=!1,n?(this.destination=n,ul(n)&&n.add(this)):this.destination=Lx}static create(n,e,i){return new pn(n,e,i)}next(n){this.isStopped?Gu(Wg(n),this):this._next(n)}error(n){this.isStopped?Gu($g(n),this):(this.isStopped=!0,this._error(n))}complete(){this.isStopped?Gu(zg,this):(this.isStopped=!0,this._complete())}unsubscribe(){this.closed||(this.isStopped=!0,super.unsubscribe(),this.destination=null)}_next(n){this.destination.next(n)}_error(n){try{this.destination.error(n)}finally{this.unsubscribe()}}_complete(){try{this.destination.complete()}finally{this.unsubscribe()}}},Fx=Function.prototype.bind;function Wu(t,n){return Fx.call(t,n)}var Yu=class{constructor(n){this.partialObserver=n}next(n){let{partialObserver:e}=this;if(e.next)try{e.next(n)}catch(i){ml(i)}}error(n){let{partialObserver:e}=this;if(e.error)try{e.error(n)}catch(i){ml(i)}else ml(n)}complete(){let{partialObserver:n}=this;if(n.complete)try{n.complete()}catch(e){ml(e)}}},pn=class extends lr{constructor(n,e,i){super();let r;if(ce(n)||!n)r={next:n??void 0,error:e??void 0,complete:i??void 0};else{let o;this&&mn.useDeprecatedNextContext?(o=Object.create(n),o.unsubscribe=()=>this.unsubscribe(),r={next:n.next&&Wu(n.next,o),error:n.error&&Wu(n.error,o),complete:n.complete&&Wu(n.complete,o)}):r=n}this.destination=new Yu(r)}};function ml(t){mn.useDeprecatedSynchronousErrorHandling?Gg(t):fl(t)}function Px(t){throw t}function Gu(t,n){let{onStoppedNotification:e}=mn;e&&oo.setTimeout(()=>e(t,n))}var Lx={closed:!0,next:Ca,error:Px,complete:Ca};var so=typeof Symbol=="function"&&Symbol.observable||"@@observable";function jt(t){return t}function Yg(t){return t.length===0?jt:t.length===1?t[0]:function(e){return t.reduce((i,r)=>r(i),e)}}var ue=(()=>{class t{constructor(e){e&&(this._subscribe=e)}lift(e){let i=new t;return i.source=this,i.operator=e,i}subscribe(e,i,r){let o=Bx(e)?e:new pn(e,i,r);return ao(()=>{let{operator:a,source:s}=this;o.add(a?a.call(o,s):s?this._subscribe(o):this._trySubscribe(o))}),o}_trySubscribe(e){try{return this._subscribe(e)}catch(i){e.error(i)}}forEach(e,i){return i=qg(i),new i((r,o)=>{let a=new pn({next:s=>{try{e(s)}catch(l){o(l),a.unsubscribe()}},error:o,complete:r});this.subscribe(a)})}_subscribe(e){var i;return(i=this.source)===null||i===void 0?void 0:i.subscribe(e)}[so](){return this}pipe(...e){return Yg(e)(this)}toPromise(e){return e=qg(e),new e((i,r)=>{let o;this.subscribe(a=>o=a,a=>r(a),()=>i(o))})}}return t.create=n=>new t(n),t})();function qg(t){var n;return(n=t??mn.Promise)!==null&&n!==void 0?n:Promise}function Vx(t){return t&&ce(t.next)&&ce(t.error)&&ce(t.complete)}function Bx(t){return t&&t instanceof lr||Vx(t)&&ul(t)}function jx(t){return ce(t?.lift)}function fe(t){return n=>{if(jx(n))return n.lift(function(e){try{return t(e,this)}catch(i){this.error(i)}});throw new TypeError("Unable to lift unknown Observable type")}}function me(t,n,e,i,r){return new qu(t,n,e,i,r)}var qu=class extends lr{constructor(n,e,i,r,o,a){super(n),this.onFinalize=o,this.shouldUnsubscribe=a,this._next=e?function(s){try{e(s)}catch(l){n.error(l)}}:super._next,this._error=r?function(s){try{r(s)}catch(l){n.error(l)}finally{this.unsubscribe()}}:super._error,this._complete=i?function(){try{i()}catch(s){n.error(s)}finally{this.unsubscribe()}}:super._complete}unsubscribe(){var n;if(!this.shouldUnsubscribe||this.shouldUnsubscribe()){let{closed:e}=this;super.unsubscribe(),!e&&((n=this.onFinalize)===null||n===void 0||n.call(this))}}};var Zg=ro(t=>function(){t(this),this.name="ObjectUnsubscribedError",this.message="object unsubscribed"});var M=(()=>{class t extends ue{constructor(){super(),this.closed=!1,this.currentObservers=null,this.observers=[],this.isStopped=!1,this.hasError=!1,this.thrownError=null}lift(e){let i=new pl(this,this);return i.operator=e,i}_throwIfClosed(){if(this.closed)throw new Zg}next(e){ao(()=>{if(this._throwIfClosed(),!this.isStopped){this.currentObservers||(this.currentObservers=Array.from(this.observers));for(let i of this.currentObservers)i.next(e)}})}error(e){ao(()=>{if(this._throwIfClosed(),!this.isStopped){this.hasError=this.isStopped=!0,this.thrownError=e;let{observers:i}=this;for(;i.length;)i.shift().error(e)}})}complete(){ao(()=>{if(this._throwIfClosed(),!this.isStopped){this.isStopped=!0;let{observers:e}=this;for(;e.length;)e.shift().complete()}})}unsubscribe(){this.isStopped=this.closed=!0,this.observers=this.currentObservers=null}get observed(){var e;return((e=this.observers)===null||e===void 0?void 0:e.length)>0}_trySubscribe(e){return this._throwIfClosed(),super._trySubscribe(e)}_subscribe(e){return this._throwIfClosed(),this._checkFinalizedStatuses(e),this._innerSubscribe(e)}_innerSubscribe(e){let{hasError:i,isStopped:r,observers:o}=this;return i||r?zu:(this.currentObservers=null,o.push(e),new de(()=>{this.currentObservers=null,ar(o,e)}))}_checkFinalizedStatuses(e){let{hasError:i,thrownError:r,isStopped:o}=this;i?e.error(r):o&&e.complete()}asObservable(){let e=new ue;return e.source=this,e}}return t.create=(n,e)=>new pl(n,e),t})(),pl=class extends M{constructor(n,e){super(),this.destination=n,this.source=e}next(n){var e,i;(i=(e=this.destination)===null||e===void 0?void 0:e.next)===null||i===void 0||i.call(e,n)}error(n){var e,i;(i=(e=this.destination)===null||e===void 0?void 0:e.error)===null||i===void 0||i.call(e,n)}complete(){var n,e;(e=(n=this.destination)===null||n===void 0?void 0:n.complete)===null||e===void 0||e.call(n)}_subscribe(n){var e,i;return(i=(e=this.source)===null||e===void 0?void 0:e.subscribe(n))!==null&&i!==void 0?i:zu}};var cr=class extends M{constructor(n){super(),this._value=n}get value(){return this.getValue()}_subscribe(n){let e=super._subscribe(n);return!e.closed&&n.next(this._value),e}getValue(){let{hasError:n,thrownError:e,_value:i}=this;if(n)throw e;return this._throwIfClosed(),i}next(n){super.next(this._value=n)}};var Da={now(){return(Da.delegate||Date).now()},delegate:void 0};var Ci=class extends M{constructor(n=1/0,e=1/0,i=Da){super(),this._bufferSize=n,this._windowTime=e,this._timestampProvider=i,this._buffer=[],this._infiniteTimeWindow=!0,this._infiniteTimeWindow=e===1/0,this._bufferSize=Math.max(1,n),this._windowTime=Math.max(1,e)}next(n){let{isStopped:e,_buffer:i,_infiniteTimeWindow:r,_timestampProvider:o,_windowTime:a}=this;e||(i.push(n),!r&&i.push(o.now()+a)),this._trimBuffer(),super.next(n)}_subscribe(n){this._throwIfClosed(),this._trimBuffer();let e=this._innerSubscribe(n),{_infiniteTimeWindow:i,_buffer:r}=this,o=r.slice();for(let a=0;a<o.length&&!n.closed;a+=i?1:2)n.next(o[a]);return this._checkFinalizedStatuses(n),e}_trimBuffer(){let{_bufferSize:n,_timestampProvider:e,_buffer:i,_infiniteTimeWindow:r}=this,o=(r?1:2)*n;if(n<1/0&&o<i.length&&i.splice(0,i.length-o),!r){let a=e.now(),s=0;for(let l=1;l<i.length&&i[l]<=a;l+=2)s=l;s&&i.splice(0,s+1)}}};var hl=class extends de{constructor(n,e){super()}schedule(n,e=0){return this}};var xa={setInterval(t,n,...e){let{delegate:i}=xa;return i?.setInterval?i.setInterval(t,n,...e):setInterval(t,n,...e)},clearInterval(t){let{delegate:n}=xa;return(n?.clearInterval||clearInterval)(t)},delegate:void 0};var gl=class extends hl{constructor(n,e){super(n,e),this.scheduler=n,this.work=e,this.pending=!1}schedule(n,e=0){var i;if(this.closed)return this;this.state=n;let r=this.id,o=this.scheduler;return r!=null&&(this.id=this.recycleAsyncId(o,r,e)),this.pending=!0,this.delay=e,this.id=(i=this.id)!==null&&i!==void 0?i:this.requestAsyncId(o,this.id,e),this}requestAsyncId(n,e,i=0){return xa.setInterval(n.flush.bind(n,this),i)}recycleAsyncId(n,e,i=0){if(i!=null&&this.delay===i&&this.pending===!1)return e;e!=null&&xa.clearInterval(e)}execute(n,e){if(this.closed)return new Error("executing a cancelled action");this.pending=!1;let i=this._execute(n,e);if(i)return i;this.pending===!1&&this.id!=null&&(this.id=this.recycleAsyncId(this.scheduler,this.id,null))}_execute(n,e){let i=!1,r;try{this.work(n)}catch(o){i=!0,r=o||new Error("Scheduled action threw falsy error")}if(i)return this.unsubscribe(),r}unsubscribe(){if(!this.closed){let{id:n,scheduler:e}=this,{actions:i}=e;this.work=this.state=this.scheduler=null,this.pending=!1,ar(i,this),n!=null&&(this.id=this.recycleAsyncId(e,n,null)),this.delay=null,super.unsubscribe()}}};var lo=class t{constructor(n,e=t.now){this.schedulerActionCtor=n,this.now=e}schedule(n,e=0,i){return new this.schedulerActionCtor(this,n).schedule(i,e)}};lo.now=Da.now;var _l=class extends lo{constructor(n,e=lo.now){super(n,e),this.actions=[],this._active=!1}flush(n){let{actions:e}=this;if(this._active){e.push(n);return}let i;this._active=!0;do if(i=n.execute(n.state,n.delay))break;while(n=e.shift());if(this._active=!1,i){for(;n=e.shift();)n.unsubscribe();throw i}}};var wa=new _l(gl),Kg=wa;var dr=new ue(t=>t.complete());function bl(t){return t&&ce(t.schedule)}function Zu(t){return t[t.length-1]}function vl(t){return ce(Zu(t))?t.pop():void 0}function Bn(t){return bl(Zu(t))?t.pop():void 0}function Qg(t,n){return typeof Zu(t)=="number"?t.pop():n}function Jg(t,n,e,i){function r(o){return o instanceof e?o:new e(function(a){a(o)})}return new(e||(e=Promise))(function(o,a){function s(u){try{d(i.next(u))}catch(m){a(m)}}function l(u){try{d(i.throw(u))}catch(m){a(m)}}function d(u){u.done?o(u.value):r(u.value).then(s,l)}d((i=i.apply(t,n||[])).next())})}function Xg(t){var n=typeof Symbol=="function"&&Symbol.iterator,e=n&&t[n],i=0;if(e)return e.call(t);if(t&&typeof t.length=="number")return{next:function(){return t&&i>=t.length&&(t=void 0),{value:t&&t[i++],done:!t}}};throw new TypeError(n?"Object is not iterable.":"Symbol.iterator is not defined.")}function ur(t){return this instanceof ur?(this.v=t,this):new ur(t)}function e_(t,n,e){if(!Symbol.asyncIterator)throw new TypeError("Symbol.asyncIterator is not defined.");var i=e.apply(t,n||[]),r,o=[];return r=Object.create((typeof AsyncIterator=="function"?AsyncIterator:Object).prototype),s("next"),s("throw"),s("return",a),r[Symbol.asyncIterator]=function(){return this},r;function a(g){return function(x){return Promise.resolve(x).then(g,m)}}function s(g,x){i[g]&&(r[g]=function(F){return new Promise(function(z,Q){o.push([g,F,z,Q])>1||l(g,F)})},x&&(r[g]=x(r[g])))}function l(g,x){try{d(i[g](x))}catch(F){_(o[0][3],F)}}function d(g){g.value instanceof ur?Promise.resolve(g.value.v).then(u,m):_(o[0][2],g)}function u(g){l("next",g)}function m(g){l("throw",g)}function _(g,x){g(x),o.shift(),o.length&&l(o[0][0],o[0][1])}}function t_(t){if(!Symbol.asyncIterator)throw new TypeError("Symbol.asyncIterator is not defined.");var n=t[Symbol.asyncIterator],e;return n?n.call(t):(t=typeof Xg=="function"?Xg(t):t[Symbol.iterator](),e={},i("next"),i("throw"),i("return"),e[Symbol.asyncIterator]=function(){return this},e);function i(o){e[o]=t[o]&&function(a){return new Promise(function(s,l){a=t[o](a),r(s,l,a.done,a.value)})}}function r(o,a,s,l){Promise.resolve(l).then(function(d){o({value:d,done:s})},a)}}var yl=t=>t&&typeof t.length=="number"&&typeof t!="function";function Cl(t){return ce(t?.then)}function Dl(t){return ce(t[so])}function xl(t){return Symbol.asyncIterator&&ce(t?.[Symbol.asyncIterator])}function wl(t){return new TypeError(`You provided ${t!==null&&typeof t=="object"?"an invalid object":`'${t}'`} where a stream was expected. You can provide an Observable, Promise, ReadableStream, Array, AsyncIterable, or Iterable.`)}function Hx(){return typeof Symbol!="function"||!Symbol.iterator?"@@iterator":Symbol.iterator}var El=Hx();function Ml(t){return ce(t?.[El])}function Il(t){return e_(this,arguments,function*(){let e=t.getReader();try{for(;;){let{value:i,done:r}=yield ur(e.read());if(r)return yield ur(void 0);yield yield ur(i)}}finally{e.releaseLock()}})}function Sl(t){return ce(t?.getReader)}function Me(t){if(t instanceof ue)return t;if(t!=null){if(Dl(t))return Ux(t);if(yl(t))return zx(t);if(Cl(t))return $x(t);if(xl(t))return n_(t);if(Ml(t))return Wx(t);if(Sl(t))return Gx(t)}throw wl(t)}function Ux(t){return new ue(n=>{let e=t[so]();if(ce(e.subscribe))return e.subscribe(n);throw new TypeError("Provided object does not correctly implement Symbol.observable")})}function zx(t){return new ue(n=>{for(let e=0;e<t.length&&!n.closed;e++)n.next(t[e]);n.complete()})}function $x(t){return new ue(n=>{t.then(e=>{n.closed||(n.next(e),n.complete())},e=>n.error(e)).then(null,fl)})}function Wx(t){return new ue(n=>{for(let e of t)if(n.next(e),n.closed)return;n.complete()})}function n_(t){return new ue(n=>{Yx(t,n).catch(e=>n.error(e))})}function Gx(t){return n_(Il(t))}function Yx(t,n){var e,i,r,o;return Jg(this,void 0,void 0,function*(){try{for(e=t_(t);i=yield e.next(),!i.done;){let a=i.value;if(n.next(a),n.closed)return}}catch(a){r={error:a}}finally{try{i&&!i.done&&(o=e.return)&&(yield o.call(e))}finally{if(r)throw r.error}}n.complete()})}function Nt(t,n,e,i=0,r=!1){let o=n.schedule(function(){e(),r?t.add(this.schedule(null,i)):this.unsubscribe()},i);if(t.add(o),!r)return o}function kl(t,n=0){return fe((e,i)=>{e.subscribe(me(i,r=>Nt(i,t,()=>i.next(r),n),()=>Nt(i,t,()=>i.complete(),n),r=>Nt(i,t,()=>i.error(r),n)))})}function Tl(t,n=0){return fe((e,i)=>{i.add(t.schedule(()=>e.subscribe(i),n))})}function i_(t,n){return Me(t).pipe(Tl(n),kl(n))}function r_(t,n){return Me(t).pipe(Tl(n),kl(n))}function o_(t,n){return new ue(e=>{let i=0;return n.schedule(function(){i===t.length?e.complete():(e.next(t[i++]),e.closed||this.schedule())})})}function a_(t,n){return new ue(e=>{let i;return Nt(e,n,()=>{i=t[El](),Nt(e,n,()=>{let r,o;try{({value:r,done:o}=i.next())}catch(a){e.error(a);return}o?e.complete():e.next(r)},0,!0)}),()=>ce(i?.return)&&i.return()})}function Al(t,n){if(!t)throw new Error("Iterable cannot be null");return new ue(e=>{Nt(e,n,()=>{let i=t[Symbol.asyncIterator]();Nt(e,n,()=>{i.next().then(r=>{r.done?e.complete():e.next(r.value)})},0,!0)})})}function s_(t,n){return Al(Il(t),n)}function l_(t,n){if(t!=null){if(Dl(t))return i_(t,n);if(yl(t))return o_(t,n);if(Cl(t))return r_(t,n);if(xl(t))return Al(t,n);if(Ml(t))return a_(t,n);if(Sl(t))return s_(t,n)}throw wl(t)}function Kt(t,n){return n?l_(t,n):Me(t)}function Ue(...t){let n=Bn(t);return Kt(t,n)}function Ea(t,n){let e=ce(t)?t:()=>t,i=r=>r.error(e());return new ue(n?r=>n.schedule(i,0,r):i)}var c_=ro(t=>function(){t(this),this.name="EmptyError",this.message="no elements in sequence"});function Rl(t,n){let e=typeof n=="object";return new Promise((i,r)=>{let o=new pn({next:a=>{i(a),o.unsubscribe()},error:r,complete:()=>{e?i(n.defaultValue):r(new c_)}});t.subscribe(o)})}function d_(t){return t instanceof Date&&!isNaN(t)}function xe(t,n){return fe((e,i)=>{let r=0;e.subscribe(me(i,o=>{i.next(t.call(n,o,r++))}))})}var{isArray:qx}=Array;function Zx(t,n){return qx(n)?t(...n):t(n)}function Ol(t){return xe(n=>Zx(t,n))}var{isArray:Kx}=Array,{getPrototypeOf:Qx,prototype:Xx,keys:Jx}=Object;function Nl(t){if(t.length===1){let n=t[0];if(Kx(n))return{args:n,keys:null};if(ew(n)){let e=Jx(n);return{args:e.map(i=>n[i]),keys:e}}}return{args:t,keys:null}}function ew(t){return t&&typeof t=="object"&&Qx(t)===Xx}function Fl(t,n){return t.reduce((e,i,r)=>(e[i]=n[r],e),{})}function Ku(...t){let n=Bn(t),e=vl(t),{args:i,keys:r}=Nl(t);if(i.length===0)return Kt([],n);let o=new ue(tw(i,n,r?a=>Fl(r,a):jt));return e?o.pipe(Ol(e)):o}function tw(t,n,e=jt){return i=>{u_(n,()=>{let{length:r}=t,o=new Array(r),a=r,s=r;for(let l=0;l<r;l++)u_(n,()=>{let d=Kt(t[l],n),u=!1;d.subscribe(me(i,m=>{o[l]=m,u||(u=!0,s--),s||i.next(e(o.slice()))},()=>{--a||i.complete()}))},i)},i)}}function u_(t,n,e){t?Nt(e,t,n):n()}function f_(t,n,e,i,r,o,a,s){let l=[],d=0,u=0,m=!1,_=()=>{m&&!l.length&&!d&&n.complete()},g=F=>d<i?x(F):l.push(F),x=F=>{o&&n.next(F),d++;let z=!1;Me(e(F,u++)).subscribe(me(n,Q=>{r?.(Q),o?g(Q):n.next(Q)},()=>{z=!0},void 0,()=>{if(z)try{for(d--;l.length&&d<i;){let Q=l.shift();a?Nt(n,a,()=>x(Q)):x(Q)}_()}catch(Q){n.error(Q)}}))};return t.subscribe(me(n,g,()=>{m=!0,_()})),()=>{s?.()}}function co(t,n,e=1/0){return ce(n)?co((i,r)=>xe((o,a)=>n(i,o,r,a))(Me(t(i,r))),e):(typeof n=="number"&&(e=n),fe((i,r)=>f_(i,r,t,e)))}function Pl(t=1/0){return co(jt,t)}function m_(){return Pl(1)}function uo(...t){return m_()(Kt(t,Bn(t)))}function fr(t){return new ue(n=>{Me(t()).subscribe(n)})}function mr(...t){let n=vl(t),{args:e,keys:i}=Nl(t),r=new ue(o=>{let{length:a}=e;if(!a){o.complete();return}let s=new Array(a),l=a,d=a;for(let u=0;u<a;u++){let m=!1;Me(e[u]).subscribe(me(o,_=>{m||(m=!0,d--),s[u]=_},()=>l--,void 0,()=>{(!l||!m)&&(d||o.next(i?Fl(i,s):s),o.complete())}))}});return n?r.pipe(Ol(n)):r}function pr(t=0,n,e=Kg){let i=-1;return n!=null&&(bl(n)?e=n:i=n),new ue(r=>{let o=d_(t)?+t-e.now():t;o<0&&(o=0);let a=0;return e.schedule(function(){r.closed||(r.next(a++),0<=i?this.schedule(void 0,i):r.complete())},o)})}function _t(...t){let n=Bn(t),e=Qg(t,1/0),i=t;return i.length?i.length===1?Me(i[0]):Pl(e)(Kt(i,n)):dr}function Fe(t,n){return fe((e,i)=>{let r=0;e.subscribe(me(i,o=>t.call(n,o,r++)&&i.next(o)))})}function p_(t){return fe((n,e)=>{let i=!1,r=null,o=null,a=!1,s=()=>{if(o?.unsubscribe(),o=null,i){i=!1;let d=r;r=null,e.next(d)}a&&e.complete()},l=()=>{o=null,a&&e.complete()};n.subscribe(me(e,d=>{i=!0,r=d,o||Me(t(d)).subscribe(o=me(e,s,l))},()=>{a=!0,(!i||!o||o.closed)&&e.complete()}))})}function Ll(t,n=wa){return p_(()=>pr(t,n))}function Vl(t){return fe((n,e)=>{let i=null,r=!1,o;i=n.subscribe(me(e,void 0,void 0,a=>{o=Me(t(a,Vl(t)(n))),i?(i.unsubscribe(),i=null,o.subscribe(e)):r=!0})),r&&(i.unsubscribe(),i=null,o.subscribe(e))})}function Qu(t,n){return ce(n)?co(t,n,1):co(t,1)}function Ma(t,n=wa){return fe((e,i)=>{let r=null,o=null,a=null,s=()=>{if(r){r.unsubscribe(),r=null;let d=o;o=null,i.next(d)}};function l(){let d=a+t,u=n.now();if(u<d){r=this.schedule(void 0,d-u),i.add(r);return}s()}e.subscribe(me(i,d=>{o=d,a=n.now(),r||(r=n.schedule(l,t),i.add(r))},()=>{s(),i.complete()},void 0,()=>{o=r=null}))})}function bt(t){return t<=0?()=>dr:fe((n,e)=>{let i=0;n.subscribe(me(e,r=>{++i<=t&&(e.next(r),t<=i&&e.complete())}))})}function Bl(t,n=jt){return t=t??nw,fe((e,i)=>{let r,o=!0;e.subscribe(me(i,a=>{let s=n(a);(o||!t(r,s))&&(o=!1,r=s,i.next(a))}))})}function nw(t,n){return t===n}function Di(t){return fe((n,e)=>{try{n.subscribe(e)}finally{e.add(t)}})}function jl(){return fe((t,n)=>{let e,i=!1;t.subscribe(me(n,r=>{let o=e;e=r,i&&n.next([o,r]),i=!0}))})}function Xu(t=1/0){let n;t&&typeof t=="object"?n=t:n={count:t};let{count:e=1/0,delay:i,resetOnSuccess:r=!1}=n;return e<=0?jt:fe((o,a)=>{let s=0,l,d=()=>{let u=!1;l=o.subscribe(me(a,m=>{r&&(s=0),a.next(m)},void 0,m=>{if(s++<e){let _=()=>{l?(l.unsubscribe(),l=null,d()):u=!0};if(i!=null){let g=typeof i=="number"?pr(i):Me(i(m,s)),x=me(a,()=>{x.unsubscribe(),_()},()=>{a.complete()});g.subscribe(x)}else _()}else a.error(m)})),u&&(l.unsubscribe(),l=null,d())};d()})}function Ia(t={}){let{connector:n=()=>new M,resetOnError:e=!0,resetOnComplete:i=!0,resetOnRefCountZero:r=!0}=t;return o=>{let a,s,l,d=0,u=!1,m=!1,_=()=>{s?.unsubscribe(),s=void 0},g=()=>{_(),a=l=void 0,u=m=!1},x=()=>{let F=a;g(),F?.unsubscribe()};return fe((F,z)=>{d++,!m&&!u&&_();let Q=l=l??n();z.add(()=>{d--,d===0&&!m&&!u&&(s=Ju(x,r))}),Q.subscribe(z),!a&&d>0&&(a=new pn({next:Ve=>Q.next(Ve),error:Ve=>{m=!0,_(),s=Ju(g,e,Ve),Q.error(Ve)},complete:()=>{u=!0,_(),s=Ju(g,i),Q.complete()}}),Me(F).subscribe(a))})(o)}}function Ju(t,n,...e){if(n===!0){t();return}if(n===!1)return;let i=new pn({next:()=>{i.unsubscribe(),t()}});return Me(n(...e)).subscribe(i)}function Hl(t,n,e){let i,r=!1;return t&&typeof t=="object"?{bufferSize:i=1/0,windowTime:n=1/0,refCount:r=!1,scheduler:e}=t:i=t??1/0,Ia({connector:()=>new Ci(i,n,e),resetOnError:!0,resetOnComplete:!1,resetOnRefCountZero:r})}function Sa(t){return Fe((n,e)=>t<=e)}function Ge(...t){let n=Bn(t);return fe((e,i)=>{(n?uo(t,e,n):uo(t,e)).subscribe(i)})}function jn(t,n){return fe((e,i)=>{let r=null,o=0,a=!1,s=()=>a&&!r&&i.complete();e.subscribe(me(i,l=>{r?.unsubscribe();let d=0,u=o++;Me(t(l,u)).subscribe(r=me(i,m=>i.next(n?n(l,m,u,d++):m),()=>{r=null,s()}))},()=>{a=!0,s()}))})}function Se(t){return fe((n,e)=>{Me(t).subscribe(me(e,()=>e.complete(),Ca)),!e.closed&&n.subscribe(e)})}function ef(t,n=!1){return fe((e,i)=>{let r=0;e.subscribe(me(i,o=>{let a=t(o,r++);(a||n)&&i.next(o),!a&&i.complete()}))})}function Ft(t,n,e){let i=ce(t)||n||e?{next:t,error:n,complete:e}:t;return i?fe((r,o)=>{var a;(a=i.subscribe)===null||a===void 0||a.call(i);let s=!0;r.subscribe(me(o,l=>{var d;(d=i.next)===null||d===void 0||d.call(i,l),o.next(l)},()=>{var l;s=!1,(l=i.complete)===null||l===void 0||l.call(i),o.complete()},l=>{var d;s=!1,(d=i.error)===null||d===void 0||d.call(i,l),o.error(l)},()=>{var l,d;s&&((l=i.unsubscribe)===null||l===void 0||l.call(i)),(d=i.finalize)===null||d===void 0||d.call(i)}))}):jt}var tf;function Ul(){return tf}function Hn(t){let n=tf;return tf=t,n}var h_=Symbol("NotFound");function fo(t){return t===h_||t?.name==="\u0275NotFound"}function g_(t){let n=J(null);try{return t()}finally{J(n)}}var Zl="https://angular.dev/best-practices/security#preventing-cross-site-scripting-xss",X=class extends Error{code;constructor(n,e){super(Mi(n,e)),this.code=n}};function iw(t){return`NG0${Math.abs(t)}`}function Mi(t,n){return`${iw(t)}${n?": "+n:""}`}var Ii=globalThis;function ke(t){for(let n in t)if(t[n]===ke)return n;throw Error("")}function C_(t,n){for(let e in n)n.hasOwnProperty(e)&&!t.hasOwnProperty(e)&&(t[e]=n[e])}function Kl(t){if(typeof t=="string")return t;if(Array.isArray(t))return`[${t.map(Kl).join(", ")}]`;if(t==null)return""+t;let n=t.overriddenName||t.name;if(n)return`${n}`;let e=t.toString();if(e==null)return""+e;let i=e.indexOf(`
`);return i>=0?e.slice(0,i):e}function Ql(t,n){return t?n?`${t} ${n}`:t:n||""}var rw=ke({__forward_ref__:ke});function Ct(t){return t.__forward_ref__=Ct,t}function et(t){return hf(t)?t():t}function hf(t){return typeof t=="function"&&t.hasOwnProperty(rw)&&t.__forward_ref__===Ct}function D(t){return{token:t.token,providedIn:t.providedIn||null,factory:t.factory,value:void 0}}function G(t){return{providers:t.providers||[],imports:t.imports||[]}}function Xl(t){return ow(t,Jl)}function ow(t,n){return t.hasOwnProperty(n)&&t[n]||null}function aw(t){let n=t?.[Jl]??null;return n||null}function rf(t){return t&&t.hasOwnProperty($l)?t[$l]:null}var Jl=ke({\u0275prov:ke}),$l=ke({\u0275inj:ke}),y=class{_desc;ngMetadataName="InjectionToken";\u0275prov;constructor(n,e){this._desc=n,this.\u0275prov=void 0,typeof e=="number"?this.__NG_ELEMENT_ID__=e:e!==void 0&&(this.\u0275prov=D({token:this,providedIn:e.providedIn||"root",factory:e.factory}))}get multi(){return this}toString(){return`InjectionToken ${this._desc}`}};function gf(t){return t&&!!t.\u0275providers}var _f=ke({\u0275cmp:ke}),bf=ke({\u0275dir:ke}),vf=ke({\u0275pipe:ke});var Ta=ke({\u0275fac:ke}),vr=ke({__NG_ELEMENT_ID__:ke}),__=ke({__NG_ENV_ID__:ke});function Si(t){return yf(t,"@Component"),t[_f]||null}function ec(t){return yf(t,"@Directive"),t[bf]||null}function D_(t){return yf(t,"@Pipe"),t[vf]||null}function yf(t,n){if(t==null)throw new X(-919,!1)}function yr(t){return typeof t=="string"?t:t==null?"":String(t)}var x_=ke({ngErrorCode:ke}),sw=ke({ngErrorMessage:ke}),lw=ke({ngTokenPath:ke});function Cf(t,n){return w_("",-200,n)}function tc(t,n){throw new X(-201,!1)}function w_(t,n,e){let i=new X(n,t);return i[x_]=n,i[sw]=t,e&&(i[lw]=e),i}function cw(t){return t[x_]}var of;function E_(){return of}function kt(t){let n=of;return of=t,n}function Df(t,n,e){let i=Xl(t);if(i&&i.providedIn=="root")return i.value===void 0?i.value=i.factory():i.value;if(e&8)return null;if(n!==void 0)return n;tc(t,"")}var dw={},hr=dw,uw="__NG_DI_FLAG__",af=class{injector;constructor(n){this.injector=n}retrieve(n,e){let i=gr(e)||0;try{return this.injector.get(n,i&8?null:hr,i)}catch(r){if(fo(r))return r;throw r}}};function fw(t,n=0){let e=Ul();if(e===void 0)throw new X(-203,!1);if(e===null)return Df(t,void 0,n);{let i=mw(n),r=e.retrieve(t,i);if(fo(r)){if(i.optional)return null;throw r}return r}}function H(t,n=0){return(E_()||fw)(et(t),n)}function c(t,n){return H(t,gr(n))}function gr(t){return typeof t>"u"||typeof t=="number"?t:0|(t.optional&&8)|(t.host&&1)|(t.self&&2)|(t.skipSelf&&4)}function mw(t){return{optional:!!(t&8),host:!!(t&1),self:!!(t&2),skipSelf:!!(t&4)}}function sf(t){let n=[];for(let e=0;e<t.length;e++){let i=et(t[e]);if(Array.isArray(i)){if(i.length===0)throw new X(900,!1);let r,o=0;for(let a=0;a<i.length;a++){let s=i[a],l=pw(s);typeof l=="number"?l===-1?r=s.token:o|=l:r=s}n.push(H(r,o))}else n.push(H(i))}return n}function pw(t){return t[uw]}function xi(t,n){let e=t.hasOwnProperty(Ta);return e?t[Ta]:null}function M_(t,n,e){if(t.length!==n.length)return!1;for(let i=0;i<t.length;i++){let r=t[i],o=n[i];if(e&&(r=e(r),o=e(o)),o!==r)return!1}return!0}function I_(t){return t.flat(Number.POSITIVE_INFINITY)}function nc(t,n){t.forEach(e=>Array.isArray(e)?nc(e,n):n(e))}function xf(t,n,e){n>=t.length?t.push(e):t.splice(n,0,e)}function Fa(t,n){return n>=t.length-1?t.pop():t.splice(n,1)[0]}function S_(t,n){let e=[];for(let i=0;i<t;i++)e.push(n);return e}function k_(t,n,e,i){let r=t.length;if(r==n)t.push(e,i);else if(r===1)t.push(i,t[0]),t[0]=e;else{for(r--,t.push(t[r-1],t[r]);r>n;){let o=r-2;t[r]=t[o],r--}t[n]=e,t[n+1]=i}}function ic(t,n,e){let i=po(t,n);return i>=0?t[i|1]=e:(i=~i,k_(t,i,n,e)),i}function rc(t,n){let e=po(t,n);if(e>=0)return t[e|1]}function po(t,n){return hw(t,n,1)}function hw(t,n,e){let i=0,r=t.length>>e;for(;r!==i;){let o=i+(r-i>>1),a=t[o<<e];if(n===a)return o<<e;a>n?r=o:i=o+1}return~(r<<e)}var hn={},vt=[],Cr=new y(""),wf=new y("",-1),Ef=new y(""),Aa=class{get(n,e=hr){if(e===hr){let r=w_("",-201);throw r.name="\u0275NotFound",r}return e}};function Dr(t){return{\u0275providers:t}}function T_(t){return Dr([{provide:Cr,multi:!0,useValue:t}])}function A_(...t){return{\u0275providers:Mf(!0,t),\u0275fromNgModule:!0}}function Mf(t,...n){let e=[],i=new Set,r,o=a=>{e.push(a)};return nc(n,a=>{let s=a;Wl(s,o,[],i)&&(r||=[],r.push(s))}),r!==void 0&&R_(r,o),e}function R_(t,n){for(let e=0;e<t.length;e++){let{ngModule:i,providers:r}=t[e];If(r,o=>{n(o,i)})}}function Wl(t,n,e,i){if(t=et(t),!t)return!1;let r=null,o=rf(t),a=!o&&Si(t);if(!o&&!a){let l=t.ngModule;if(o=rf(l),o)r=l;else return!1}else{if(a&&!a.standalone)return!1;r=t}let s=i.has(r);if(a){if(s)return!1;if(i.add(r),a.dependencies){let l=typeof a.dependencies=="function"?a.dependencies():a.dependencies;for(let d of l)Wl(d,n,e,i)}}else if(o){if(o.imports!=null&&!s){i.add(r);let d;nc(o.imports,u=>{Wl(u,n,e,i)&&(d||=[],d.push(u))}),d!==void 0&&R_(d,n)}if(!s){let d=xi(r)||(()=>new r);n({provide:r,useFactory:d,deps:vt},r),n({provide:Ef,useValue:r,multi:!0},r),n({provide:Cr,useValue:()=>H(r),multi:!0},r)}let l=o.providers;if(l!=null&&!s){let d=t;If(l,u=>{n(u,d)})}}else return!1;return r!==t&&t.providers!==void 0}function If(t,n){for(let e of t)gf(e)&&(e=e.\u0275providers),Array.isArray(e)?If(e,n):n(e)}var gw=ke({provide:String,useValue:ke});function O_(t){return t!==null&&typeof t=="object"&&gw in t}function _w(t){return!!(t&&t.useExisting)}function bw(t){return!!(t&&t.useFactory)}function _r(t){return typeof t=="function"}function N_(t){return!!t.useClass}var Pa=new y(""),zl={},b_={},nf;function ho(){return nf===void 0&&(nf=new Aa),nf}var Ye=class{},br=class extends Ye{parent;source;scopes;records=new Map;_ngOnDestroyHooks=new Set;_onDestroyHooks=[];get destroyed(){return this._destroyed}_destroyed=!1;injectorDefTypes;constructor(n,e,i,r){super(),this.parent=e,this.source=i,this.scopes=r,cf(n,a=>this.processProvider(a)),this.records.set(wf,mo(void 0,this)),r.has("environment")&&this.records.set(Ye,mo(void 0,this));let o=this.records.get(Pa);o!=null&&typeof o.value=="string"&&this.scopes.add(o.value),this.injectorDefTypes=new Set(this.get(Ef,vt,{self:!0}))}retrieve(n,e){let i=gr(e)||0;try{return this.get(n,hr,i)}catch(r){if(fo(r))return r;throw r}}destroy(){ka(this),this._destroyed=!0;let n=J(null);try{for(let i of this._ngOnDestroyHooks)i.ngOnDestroy();let e=this._onDestroyHooks;this._onDestroyHooks=[];for(let i of e)i()}finally{this.records.clear(),this._ngOnDestroyHooks.clear(),this.injectorDefTypes.clear(),J(n)}}onDestroy(n){return ka(this),this._onDestroyHooks.push(n),()=>this.removeOnDestroy(n)}runInContext(n){ka(this);let e=Hn(this),i=kt(void 0),r;try{return n()}finally{Hn(e),kt(i)}}get(n,e=hr,i){if(ka(this),n.hasOwnProperty(__))return n[__](this);let r=gr(i),o,a=Hn(this),s=kt(void 0);try{if(!(r&4)){let d=this.records.get(n);if(d===void 0){let u=xw(n)&&Xl(n);u&&this.injectableDefInScope(u)?d=mo(lf(n),zl):d=null,this.records.set(n,d)}if(d!=null)return this.hydrate(n,d,r)}let l=r&2?ho():this.parent;return e=r&8&&e===hr?null:e,l.get(n,e)}catch(l){let d=cw(l);throw d===-200||d===-201?new X(d,null):l}finally{kt(s),Hn(a)}}resolveInjectorInitializers(){let n=J(null),e=Hn(this),i=kt(void 0),r;try{let o=this.get(Cr,vt,{self:!0});for(let a of o)a()}finally{Hn(e),kt(i),J(n)}}toString(){return"R3Injector[...]"}processProvider(n){n=et(n);let e=_r(n)?n:et(n&&n.provide),i=yw(n);if(!_r(n)&&n.multi===!0){let r=this.records.get(e);r||(r=mo(void 0,zl,!0),r.factory=()=>sf(r.multi),this.records.set(e,r)),e=n,r.multi.push(n)}this.records.set(e,i)}hydrate(n,e,i){let r=J(null);try{if(e.value===b_)throw Cf("");return e.value===zl&&(e.value=b_,e.value=e.factory(void 0,i)),typeof e.value=="object"&&e.value&&Dw(e.value)&&this._ngOnDestroyHooks.add(e.value),e.value}finally{J(r)}}injectableDefInScope(n){if(!n.providedIn)return!1;let e=et(n.providedIn);return typeof e=="string"?e==="any"||this.scopes.has(e):this.injectorDefTypes.has(e)}removeOnDestroy(n){let e=this._onDestroyHooks.indexOf(n);e!==-1&&this._onDestroyHooks.splice(e,1)}};function lf(t){let n=Xl(t),e=n!==null?n.factory:xi(t);if(e!==null)return e;if(t instanceof y)throw new X(-204,!1);if(t instanceof Function)return vw(t);throw new X(-204,!1)}function vw(t){if(t.length>0)throw new X(-204,!1);let e=aw(t);return e!==null?()=>e.factory(t):()=>new t}function yw(t){if(O_(t))return mo(void 0,t.useValue);{let n=Sf(t);return mo(n,zl)}}function Sf(t,n,e){let i;if(_r(t)){let r=et(t);return xi(r)||lf(r)}else if(O_(t))i=()=>et(t.useValue);else if(bw(t))i=()=>t.useFactory(...sf(t.deps||[]));else if(_w(t))i=(r,o)=>H(et(t.useExisting),o!==void 0&&o&8?8:void 0);else{let r=et(t&&(t.useClass||t.provide));if(Cw(t))i=()=>new r(...sf(t.deps));else return xi(r)||lf(r)}return i}function ka(t){if(t.destroyed)throw new X(-205,!1)}function mo(t,n,e=!1){return{factory:t,value:n,multi:e?[]:void 0}}function Cw(t){return!!t.deps}function Dw(t){return t!==null&&typeof t=="object"&&typeof t.ngOnDestroy=="function"}function xw(t){return typeof t=="function"||typeof t=="object"&&t.ngMetadataName==="InjectionToken"}function cf(t,n){for(let e of t)Array.isArray(e)?cf(e,n):e&&gf(e)?cf(e.\u0275providers,n):n(e)}function go(t,n){let e;t instanceof br?(ka(t),e=t):e=new af(t);let i,r=Hn(e),o=kt(void 0);try{return n()}finally{Hn(r),kt(o)}}function F_(){return E_()!==void 0||Ul()!=null}var gn=0,ee=1,ie=2,tt=3,Qt=4,Tt=5,xr=6,_o=7,qe=8,Jn=9,_n=10,Te=11,bo=12,kf=13,wr=14,At=15,ki=16,Er=17,zn=18,ei=19,Tf=20,Xn=21,oc=22,wi=23,Ht=24,Mr=25,Ti=26,Be=27,P_=1,Af=6,Ai=7,La=8,Ir=9,$e=10;function ti(t){return Array.isArray(t)&&typeof t[P_]=="object"}function bn(t){return Array.isArray(t)&&t[P_]===!0}function Rf(t){return(t.flags&4)!==0}function ni(t){return t.componentOffset>-1}function vo(t){return(t.flags&1)===1}function vn(t){return!!t.template}function yo(t){return(t[ie]&512)!==0}function Sr(t){return(t[ie]&256)===256}var Of="svg",L_="math";function Xt(t){for(;Array.isArray(t);)t=t[gn];return t}function Nf(t,n){return Xt(n[t])}function yn(t,n){return Xt(n[t.index])}function ac(t,n){return t.data[n]}function Ff(t,n){return t[n]}function Pf(t,n,e,i){e>=t.data.length&&(t.data[e]=null,t.blueprint[e]=null),n[e]=i}function Jt(t,n){let e=n[t];return ti(e)?e:e[gn]}function V_(t){return(t[ie]&4)===4}function sc(t){return(t[ie]&128)===128}function B_(t){return bn(t[tt])}function Ut(t,n){return n==null?null:t[n]}function Lf(t){t[Er]=0}function Vf(t){t[ie]&1024||(t[ie]|=1024,sc(t)&&kr(t))}function j_(t,n){for(;t>0;)n=n[wr],t--;return n}function Va(t){return!!(t[ie]&9216||t[Ht]?.dirty)}function lc(t){t[_n].changeDetectionScheduler?.notify(8),t[ie]&64&&(t[ie]|=1024),Va(t)&&kr(t)}function kr(t){t[_n].changeDetectionScheduler?.notify(0);let n=Ei(t);for(;n!==null&&!(n[ie]&8192||(n[ie]|=8192,!sc(n)));)n=Ei(n)}function Bf(t,n){if(Sr(t))throw new X(911,!1);t[Xn]===null&&(t[Xn]=[]),t[Xn].push(n)}function H_(t,n){if(t[Xn]===null)return;let e=t[Xn].indexOf(n);e!==-1&&t[Xn].splice(e,1)}function Ei(t){let n=t[tt];return bn(n)?n[tt]:n}function jf(t){return t[_o]??=[]}function Hf(t){return t.cleanup??=[]}function U_(t,n,e,i){let r=jf(n);r.push(e),t.firstCreatePass&&Hf(t).push(i,r.length-1)}var ae={lFrame:tb(null),bindingsEnabled:!0,skipHydrationRootTNode:null};var df=!1;function z_(){return ae.lFrame.elementDepthCount}function $_(){ae.lFrame.elementDepthCount++}function Uf(){ae.lFrame.elementDepthCount--}function cc(){return ae.bindingsEnabled}function zf(){return ae.skipHydrationRootTNode!==null}function $f(t){return ae.skipHydrationRootTNode===t}function Wf(){ae.skipHydrationRootTNode=null}function ne(){return ae.lFrame.lView}function Pe(){return ae.lFrame.tView}function V(t){return ae.lFrame.contextLView=t,t[qe]}function B(t){return ae.lFrame.contextLView=null,t}function nt(){let t=Gf();for(;t!==null&&t.type===64;)t=t.parent;return t}function Gf(){return ae.lFrame.currentTNode}function W_(){let t=ae.lFrame,n=t.currentTNode;return t.isParent?n:n.parent}function Co(t,n){let e=ae.lFrame;e.currentTNode=t,e.isParent=n}function Yf(){return ae.lFrame.isParent}function qf(){ae.lFrame.isParent=!1}function G_(){return ae.lFrame.contextLView}function Zf(){return df}function Ra(t){let n=df;return df=t,n}function Y_(){let t=ae.lFrame,n=t.bindingRootIndex;return n===-1&&(n=t.bindingRootIndex=t.tView.bindingStartIndex),n}function q_(){return ae.lFrame.bindingIndex}function Z_(t){return ae.lFrame.bindingIndex=t}function Ri(){return ae.lFrame.bindingIndex++}function dc(t){let n=ae.lFrame,e=n.bindingIndex;return n.bindingIndex=n.bindingIndex+t,e}function K_(){return ae.lFrame.inI18n}function Q_(t,n){let e=ae.lFrame;e.bindingIndex=e.bindingRootIndex=t,uc(n)}function X_(){return ae.lFrame.currentDirectiveIndex}function uc(t){ae.lFrame.currentDirectiveIndex=t}function J_(t){let n=ae.lFrame.currentDirectiveIndex;return n===-1?null:t[n]}function fc(){return ae.lFrame.currentQueryIndex}function Ba(t){ae.lFrame.currentQueryIndex=t}function ww(t){let n=t[ee];return n.type===2?n.declTNode:n.type===1?t[Tt]:null}function Kf(t,n,e){if(e&4){let r=n,o=t;for(;r=r.parent,r===null&&!(e&1);)if(r=ww(o),r===null||(o=o[wr],r.type&10))break;if(r===null)return!1;n=r,t=o}let i=ae.lFrame=eb();return i.currentTNode=n,i.lView=t,!0}function mc(t){let n=eb(),e=t[ee];ae.lFrame=n,n.currentTNode=e.firstChild,n.lView=t,n.tView=e,n.contextLView=t,n.bindingIndex=e.bindingStartIndex,n.inI18n=!1}function eb(){let t=ae.lFrame,n=t===null?null:t.child;return n===null?tb(t):n}function tb(t){let n={currentTNode:null,isParent:!0,lView:null,tView:null,selectedIndex:-1,contextLView:null,elementDepthCount:0,currentNamespace:null,currentDirectiveIndex:-1,bindingRootIndex:-1,bindingIndex:-1,currentQueryIndex:0,parent:t,child:null,inI18n:!1};return t!==null&&(t.child=n),n}function nb(){let t=ae.lFrame;return ae.lFrame=t.parent,t.currentTNode=null,t.lView=null,t}var Qf=nb;function pc(){let t=nb();t.isParent=!0,t.tView=null,t.selectedIndex=-1,t.contextLView=null,t.elementDepthCount=0,t.currentDirectiveIndex=-1,t.currentNamespace=null,t.bindingRootIndex=-1,t.bindingIndex=-1,t.currentQueryIndex=0}function ib(t){return(ae.lFrame.contextLView=j_(t,ae.lFrame.contextLView))[qe]}function $n(){return ae.lFrame.selectedIndex}function Oi(t){ae.lFrame.selectedIndex=t}function ja(){let t=ae.lFrame;return ac(t.tView,t.selectedIndex)}function Dt(){ae.lFrame.currentNamespace=Of}function ii(){Ew()}function Ew(){ae.lFrame.currentNamespace=null}function rb(){return ae.lFrame.currentNamespace}var ob=!0;function hc(){return ob}function Ha(t){ob=t}function uf(t,n=null,e=null,i){let r=ab(t,n,e,i);return r.resolveInjectorInitializers(),r}function ab(t,n=null,e=null,i,r=new Set){let o=[e||vt,A_(t)],a;return new br(o,n||ho(),a||null,r)}var W=class t{static THROW_IF_NOT_FOUND=hr;static NULL=new Aa;static create(n,e){if(Array.isArray(n))return uf({name:""},e,n,"");{let i=n.name??"";return uf({name:i},n.parent,n.providers,i)}}static \u0275prov=D({token:t,providedIn:"any",factory:()=>H(wf)});static __NG_ELEMENT_ID__=-1},K=new y(""),zt=(()=>{class t{static __NG_ELEMENT_ID__=Mw;static __NG_ENV_ID__=e=>e}return t})(),Gl=class extends zt{_lView;constructor(n){super(),this._lView=n}get destroyed(){return Sr(this._lView)}onDestroy(n){let e=this._lView;return Bf(e,n),()=>H_(e,n)}};function Mw(){return new Gl(ne())}var sb=!1,lb=new y(""),Tr=(()=>{class t{taskId=0;pendingTasks=new Set;destroyed=!1;pendingTask=new cr(!1);debugTaskTracker=c(lb,{optional:!0});get hasPendingTasks(){return this.destroyed?!1:this.pendingTask.value}get hasPendingTasksObservable(){return this.destroyed?new ue(e=>{e.next(!1),e.complete()}):this.pendingTask}add(){!this.hasPendingTasks&&!this.destroyed&&this.pendingTask.next(!0);let e=this.taskId++;return this.pendingTasks.add(e),this.debugTaskTracker?.add(e),e}has(e){return this.pendingTasks.has(e)}remove(e){this.pendingTasks.delete(e),this.debugTaskTracker?.remove(e),this.pendingTasks.size===0&&this.hasPendingTasks&&this.pendingTask.next(!1)}ngOnDestroy(){this.pendingTasks.clear(),this.hasPendingTasks&&this.pendingTask.next(!1),this.destroyed=!0,this.pendingTask.unsubscribe()}static \u0275prov=D({token:t,providedIn:"root",factory:()=>new t})}return t})(),ff=class extends M{__isAsync;destroyRef=void 0;pendingTasks=void 0;constructor(n=!1){super(),this.__isAsync=n,F_()&&(this.destroyRef=c(zt,{optional:!0})??void 0,this.pendingTasks=c(Tr,{optional:!0})??void 0)}emit(n){let e=J(null);try{super.next(n)}finally{J(e)}}subscribe(n,e,i){let r=n,o=e||(()=>null),a=i;if(n&&typeof n=="object"){let l=n;r=l.next?.bind(l),o=l.error?.bind(l),a=l.complete?.bind(l)}this.__isAsync&&(o=this.wrapInTimeout(o),r&&(r=this.wrapInTimeout(r)),a&&(a=this.wrapInTimeout(a)));let s=super.subscribe({next:r,error:o,complete:a});return n instanceof de&&n.add(s),s}wrapInTimeout(n){return e=>{let i=this.pendingTasks?.add();setTimeout(()=>{try{n(e)}finally{i!==void 0&&this.pendingTasks?.remove(i)}})}}},A=ff;function Yl(...t){}function Xf(t){let n,e;function i(){t=Yl;try{e!==void 0&&typeof cancelAnimationFrame=="function"&&cancelAnimationFrame(e),n!==void 0&&clearTimeout(n)}catch{}}return n=setTimeout(()=>{t(),i()}),typeof requestAnimationFrame=="function"&&(e=requestAnimationFrame(()=>{t(),i()})),()=>i()}function cb(t){return queueMicrotask(()=>t()),()=>{t=Yl}}var Jf="isAngularZone",Oa=Jf+"_ID",Iw=0,j=class t{hasPendingMacrotasks=!1;hasPendingMicrotasks=!1;isStable=!0;onUnstable=new A(!1);onMicrotaskEmpty=new A(!1);onStable=new A(!1);onError=new A(!1);constructor(n){let{enableLongStackTrace:e=!1,shouldCoalesceEventChangeDetection:i=!1,shouldCoalesceRunChangeDetection:r=!1,scheduleInRootZone:o=sb}=n;if(typeof Zone>"u")throw new X(908,!1);Zone.assertZonePatched();let a=this;a._nesting=0,a._outer=a._inner=Zone.current,Zone.TaskTrackingZoneSpec&&(a._inner=a._inner.fork(new Zone.TaskTrackingZoneSpec)),e&&Zone.longStackTraceZoneSpec&&(a._inner=a._inner.fork(Zone.longStackTraceZoneSpec)),a.shouldCoalesceEventChangeDetection=!r&&i,a.shouldCoalesceRunChangeDetection=r,a.callbackScheduled=!1,a.scheduleInRootZone=o,Tw(a)}static isInAngularZone(){return typeof Zone<"u"&&Zone.current.get(Jf)===!0}static assertInAngularZone(){if(!t.isInAngularZone())throw new X(909,!1)}static assertNotInAngularZone(){if(t.isInAngularZone())throw new X(909,!1)}run(n,e,i){return this._inner.run(n,e,i)}runTask(n,e,i,r){let o=this._inner,a=o.scheduleEventTask("NgZoneEvent: "+r,n,Sw,Yl,Yl);try{return o.runTask(a,e,i)}finally{o.cancelTask(a)}}runGuarded(n,e,i){return this._inner.runGuarded(n,e,i)}runOutsideAngular(n){return this._outer.run(n)}},Sw={};function em(t){if(t._nesting==0&&!t.hasPendingMicrotasks&&!t.isStable)try{t._nesting++,t.onMicrotaskEmpty.emit(null)}finally{if(t._nesting--,!t.hasPendingMicrotasks)try{t.runOutsideAngular(()=>t.onStable.emit(null))}finally{t.isStable=!0}}}function kw(t){if(t.isCheckStableRunning||t.callbackScheduled)return;t.callbackScheduled=!0;function n(){Xf(()=>{t.callbackScheduled=!1,mf(t),t.isCheckStableRunning=!0,em(t),t.isCheckStableRunning=!1})}t.scheduleInRootZone?Zone.root.run(()=>{n()}):t._outer.run(()=>{n()}),mf(t)}function Tw(t){let n=()=>{kw(t)},e=Iw++;t._inner=t._inner.fork({name:"angular",properties:{[Jf]:!0,[Oa]:e,[Oa+e]:!0},onInvokeTask:(i,r,o,a,s,l)=>{if(Aw(l))return i.invokeTask(o,a,s,l);try{return v_(t),i.invokeTask(o,a,s,l)}finally{(t.shouldCoalesceEventChangeDetection&&a.type==="eventTask"||t.shouldCoalesceRunChangeDetection)&&n(),y_(t)}},onInvoke:(i,r,o,a,s,l,d)=>{try{return v_(t),i.invoke(o,a,s,l,d)}finally{t.shouldCoalesceRunChangeDetection&&!t.callbackScheduled&&!Rw(l)&&n(),y_(t)}},onHasTask:(i,r,o,a)=>{i.hasTask(o,a),r===o&&(a.change=="microTask"?(t._hasPendingMicrotasks=a.microTask,mf(t),em(t)):a.change=="macroTask"&&(t.hasPendingMacrotasks=a.macroTask))},onHandleError:(i,r,o,a)=>(i.handleError(o,a),t.runOutsideAngular(()=>t.onError.emit(a)),!1)})}function mf(t){t._hasPendingMicrotasks||(t.shouldCoalesceEventChangeDetection||t.shouldCoalesceRunChangeDetection)&&t.callbackScheduled===!0?t.hasPendingMicrotasks=!0:t.hasPendingMicrotasks=!1}function v_(t){t._nesting++,t.isStable&&(t.isStable=!1,t.onUnstable.emit(null))}function y_(t){t._nesting--,em(t)}var Na=class{hasPendingMicrotasks=!1;hasPendingMacrotasks=!1;isStable=!0;onUnstable=new A;onMicrotaskEmpty=new A;onStable=new A;onError=new A;run(n,e,i){return n.apply(e,i)}runGuarded(n,e,i){return n.apply(e,i)}runOutsideAngular(n){return n()}runTask(n,e,i,r){return n.apply(e,i)}};function Aw(t){return db(t,"__ignore_ng_zone__")}function Rw(t){return db(t,"__scheduler_tick__")}function db(t,n){return!Array.isArray(t)||t.length!==1?!1:t[0]?.data?.[n]===!0}var yt=class{_console=console;handleError(n){this._console.error("ERROR",n)}},ri=new y("",{factory:()=>{let t=c(j),n=c(Ye),e;return i=>{t.runOutsideAngular(()=>{n.destroyed&&!e?setTimeout(()=>{throw i}):(e??=n.get(yt),e.handleError(i))})}}}),ub={provide:Cr,useValue:()=>{let t=c(yt,{optional:!0})},multi:!0},Ow=new y("",{factory:()=>{let t=c(K).defaultView;if(!t)return;let n=c(ri),e=o=>{n(o.reason),o.preventDefault()},i=o=>{o.error?n(o.error):n(new Error(o.message,{cause:o})),o.preventDefault()},r=()=>{t.addEventListener("unhandledrejection",e),t.addEventListener("error",i)};typeof Zone<"u"?Zone.root.run(r):r(),c(zt).onDestroy(()=>{t.removeEventListener("error",i),t.removeEventListener("unhandledrejection",e)})}});function tm(){return Dr([T_(()=>{c(Ow)})])}function C(t,n){let[e,i,r]=Bu(t,n?.equal),o=e,a=o[Je];return o.set=i,o.update=r,o.asReadonly=nm.bind(o),o}function nm(){let t=this[Je];if(t.readonlyFn===void 0){let n=()=>this();n[Je]=t,t.readonlyFn=n}return t.readonlyFn}var Do=(()=>{class t{view;node;constructor(e,i){this.view=e,this.node=i}static __NG_ELEMENT_ID__=Nw}return t})();function Nw(){return new Do(ne(),nt())}var Un=class{},Ua=new y("",{factory:()=>!0});var im=new y(""),za=(()=>{class t{internalPendingTasks=c(Tr);scheduler=c(Un);errorHandler=c(ri);add(){let e=this.internalPendingTasks.add();return()=>{this.internalPendingTasks.has(e)&&(this.scheduler.notify(11),this.internalPendingTasks.remove(e))}}run(e){let i=this.add();e().catch(this.errorHandler).finally(i)}static \u0275prov=D({token:t,providedIn:"root",factory:()=>new t})}return t})(),gc=(()=>{class t{static \u0275prov=D({token:t,providedIn:"root",factory:()=>new pf})}return t})(),pf=class{dirtyEffectCount=0;queues=new Map;add(n){this.enqueue(n),this.schedule(n)}schedule(n){n.dirty&&this.dirtyEffectCount++}remove(n){let e=n.zone,i=this.queues.get(e);i.has(n)&&(i.delete(n),n.dirty&&this.dirtyEffectCount--)}enqueue(n){let e=n.zone;this.queues.has(e)||this.queues.set(e,new Set);let i=this.queues.get(e);i.has(n)||i.add(n)}flush(){for(;this.dirtyEffectCount>0;){let n=!1;for(let[e,i]of this.queues)e===null?n||=this.flushQueue(i):n||=e.run(()=>this.flushQueue(i));n||(this.dirtyEffectCount=0)}}flushQueue(n){let e=!1;for(let i of n)i.dirty&&(this.dirtyEffectCount--,e=!0,i.run());return e}},ql=class{[Je];constructor(n){this[Je]=n}destroy(){this[Je].destroy()}};function xt(t,n){let e=n?.injector??c(W),i=n?.manualCleanup!==!0?e.get(zt):null,r,o=e.get(Do,null,{optional:!0}),a=e.get(Un);return o!==null?(r=Lw(o.view,a,t),i instanceof Gl&&i._lView===o.view&&(i=null)):r=Vw(t,e.get(gc),a),r.injector=e,i!==null&&(r.onDestroyFns=[i.onDestroy(()=>r.destroy())]),new ql(r)}var fb=le(I({},Hu),{cleanupFns:void 0,zone:null,onDestroyFns:null,run(){let t=Ra(!1);try{Uu(this)}finally{Ra(t)}},cleanup(){if(!this.cleanupFns?.length)return;let t=J(null);try{for(;this.cleanupFns.length;)this.cleanupFns.pop()()}finally{this.cleanupFns=[],J(t)}}}),Fw=le(I({},fb),{consumerMarkedDirty(){this.scheduler.schedule(this),this.notifier.notify(12)},destroy(){if(yi(this),this.onDestroyFns!==null)for(let t of this.onDestroyFns)t();this.cleanup(),this.scheduler.remove(this)}}),Pw=le(I({},fb),{consumerMarkedDirty(){this.view[ie]|=8192,kr(this.view),this.notifier.notify(13)},destroy(){if(yi(this),this.onDestroyFns!==null)for(let t of this.onDestroyFns)t();this.cleanup(),this.view[wi]?.delete(this)}});function Lw(t,n,e){let i=Object.create(Pw);return i.view=t,i.zone=typeof Zone<"u"?Zone.current:null,i.notifier=n,i.fn=mb(i,e),t[wi]??=new Set,t[wi].add(i),i.consumerMarkedDirty(i),i}function Vw(t,n,e){let i=Object.create(Fw);return i.fn=mb(i,t),i.scheduler=n,i.notifier=e,i.zone=typeof Zone<"u"?Zone.current:null,i.scheduler.add(i),i.notifier.notify(12),i}function mb(t,n){return()=>{n(e=>(t.cleanupFns??=[]).push(e))}}function Ja(t){return{toString:t}.toString()}function Yw(t){return typeof t=="function"}function Yb(t,n,e,i){n!==null?n.applyValueToInputSignal(n,i):t[e]=i}var Mc=class{previousValue;currentValue;firstChange;constructor(n,e,i){this.previousValue=n,this.currentValue=e,this.firstChange=i}isFirstChange(){return this.firstChange}},je=(()=>{let t=()=>qb;return t.ngInherit=!0,t})();function qb(t){return t.type.prototype.ngOnChanges&&(t.setInput=Zw),qw}function qw(){let t=Kb(this),n=t?.current;if(n){let e=t.previous;if(e===hn)t.previous=n;else for(let i in n)e[i]=n[i];t.current=null,this.ngOnChanges(n)}}function Zw(t,n,e,i,r){let o=this.declaredInputs[i],a=Kb(t)||Kw(t,{previous:hn,current:null}),s=a.current||(a.current={}),l=a.previous,d=l[o];s[o]=new Mc(d&&d.currentValue,e,l===hn),Yb(t,n,r,e)}var Zb="__ngSimpleChanges__";function Kb(t){return t[Zb]||null}function Kw(t,n){return t[Zb]=n}var pb=[];var we=function(t,n=null,e){for(let i=0;i<pb.length;i++){let r=pb[i];r(t,n,e)}},ge=(function(t){return t[t.TemplateCreateStart=0]="TemplateCreateStart",t[t.TemplateCreateEnd=1]="TemplateCreateEnd",t[t.TemplateUpdateStart=2]="TemplateUpdateStart",t[t.TemplateUpdateEnd=3]="TemplateUpdateEnd",t[t.LifecycleHookStart=4]="LifecycleHookStart",t[t.LifecycleHookEnd=5]="LifecycleHookEnd",t[t.OutputStart=6]="OutputStart",t[t.OutputEnd=7]="OutputEnd",t[t.BootstrapApplicationStart=8]="BootstrapApplicationStart",t[t.BootstrapApplicationEnd=9]="BootstrapApplicationEnd",t[t.BootstrapComponentStart=10]="BootstrapComponentStart",t[t.BootstrapComponentEnd=11]="BootstrapComponentEnd",t[t.ChangeDetectionStart=12]="ChangeDetectionStart",t[t.ChangeDetectionEnd=13]="ChangeDetectionEnd",t[t.ChangeDetectionSyncStart=14]="ChangeDetectionSyncStart",t[t.ChangeDetectionSyncEnd=15]="ChangeDetectionSyncEnd",t[t.AfterRenderHooksStart=16]="AfterRenderHooksStart",t[t.AfterRenderHooksEnd=17]="AfterRenderHooksEnd",t[t.ComponentStart=18]="ComponentStart",t[t.ComponentEnd=19]="ComponentEnd",t[t.DeferBlockStateStart=20]="DeferBlockStateStart",t[t.DeferBlockStateEnd=21]="DeferBlockStateEnd",t[t.DynamicComponentStart=22]="DynamicComponentStart",t[t.DynamicComponentEnd=23]="DynamicComponentEnd",t[t.HostBindingsUpdateStart=24]="HostBindingsUpdateStart",t[t.HostBindingsUpdateEnd=25]="HostBindingsUpdateEnd",t})(ge||{});function Qw(t,n,e){let{ngOnChanges:i,ngOnInit:r,ngDoCheck:o}=n.type.prototype;if(i){let a=qb(n);(e.preOrderHooks??=[]).push(t,a),(e.preOrderCheckHooks??=[]).push(t,a)}r&&(e.preOrderHooks??=[]).push(0-t,r),o&&((e.preOrderHooks??=[]).push(t,o),(e.preOrderCheckHooks??=[]).push(t,o))}function Qb(t,n){for(let e=n.directiveStart,i=n.directiveEnd;e<i;e++){let o=t.data[e].type.prototype,{ngAfterContentInit:a,ngAfterContentChecked:s,ngAfterViewInit:l,ngAfterViewChecked:d,ngOnDestroy:u}=o;a&&(t.contentHooks??=[]).push(-e,a),s&&((t.contentHooks??=[]).push(e,s),(t.contentCheckHooks??=[]).push(e,s)),l&&(t.viewHooks??=[]).push(-e,l),d&&((t.viewHooks??=[]).push(e,d),(t.viewCheckHooks??=[]).push(e,d)),u!=null&&(t.destroyHooks??=[]).push(e,u)}}function Cc(t,n,e){Xb(t,n,3,e)}function Dc(t,n,e,i){(t[ie]&3)===e&&Xb(t,n,e,i)}function rm(t,n){let e=t[ie];(e&3)===n&&(e&=16383,e+=1,t[ie]=e)}function Xb(t,n,e,i){let r=i!==void 0?t[Er]&65535:0,o=i??-1,a=n.length-1,s=0;for(let l=r;l<a;l++)if(typeof n[l+1]=="number"){if(s=n[l],i!=null&&s>=i)break}else n[l]<0&&(t[Er]+=65536),(s<o||o==-1)&&(Xw(t,e,n,l),t[Er]=(t[Er]&4294901760)+l+2),l++}function hb(t,n){we(ge.LifecycleHookStart,t,n);let e=J(null);try{n.call(t)}finally{J(e),we(ge.LifecycleHookEnd,t,n)}}function Xw(t,n,e,i){let r=e[i]<0,o=e[i+1],a=r?-e[i]:e[i],s=t[a];r?t[ie]>>14<t[Er]>>16&&(t[ie]&3)===n&&(t[ie]+=16384,hb(s,o)):hb(s,o)}var wo=-1,Rr=class{factory;name;injectImpl;resolving=!1;canSeeViewProviders;multi;componentProviders;index;providerFactory;constructor(n,e,i,r){this.factory=n,this.name=r,this.canSeeViewProviders=e,this.injectImpl=i}};function Jw(t){return(t.flags&8)!==0}function eE(t){return(t.flags&16)!==0}function tE(t,n,e){let i=0;for(;i<e.length;){let r=e[i];if(typeof r=="number"){if(r!==0)break;i++;let o=e[i++],a=e[i++],s=e[i++];t.setAttribute(n,a,s,o)}else{let o=r,a=e[++i];nE(o)?t.setProperty(n,o,a):t.setAttribute(n,o,a),i++}}return i}function Jb(t){return t===3||t===4||t===6}function nE(t){return t.charCodeAt(0)===64}function Eo(t,n){if(!(n===null||n.length===0))if(t===null||t.length===0)t=n.slice();else{let e=-1;for(let i=0;i<n.length;i++){let r=n[i];typeof r=="number"?e=r:e===0||(e===-1||e===2?gb(t,e,r,null,n[++i]):gb(t,e,r,null,null))}}return t}function gb(t,n,e,i,r){let o=0,a=t.length;if(n===-1)a=-1;else for(;o<t.length;){let s=t[o++];if(typeof s=="number"){if(s===n){a=-1;break}else if(s>n){a=o-1;break}}}for(;o<t.length;){let s=t[o];if(typeof s=="number")break;if(s===e){r!==null&&(t[o+1]=r);return}o++,r!==null&&o++}a!==-1&&(t.splice(a,0,n),o=a+1),t.splice(o++,0,e),r!==null&&t.splice(o++,0,r)}function ev(t){return t!==wo}function Ic(t){return t&32767}function iE(t){return t>>16}function Sc(t,n){let e=iE(t),i=n;for(;e>0;)i=i[wr],e--;return i}var pm=!0;function kc(t){let n=pm;return pm=t,n}var rE=256,tv=rE-1,nv=5,oE=0,Wn={};function aE(t,n,e){let i;typeof e=="string"?i=e.charCodeAt(0)||0:e.hasOwnProperty(vr)&&(i=e[vr]),i==null&&(i=e[vr]=oE++);let r=i&tv,o=1<<r;n.data[t+(r>>nv)]|=o}function Tc(t,n){let e=iv(t,n);if(e!==-1)return e;let i=n[ee];i.firstCreatePass&&(t.injectorIndex=n.length,om(i.data,t),om(n,null),om(i.blueprint,null));let r=Jm(t,n),o=t.injectorIndex;if(ev(r)){let a=Ic(r),s=Sc(r,n),l=s[ee].data;for(let d=0;d<8;d++)n[o+d]=s[a+d]|l[a+d]}return n[o+8]=r,o}function om(t,n){t.push(0,0,0,0,0,0,0,0,n)}function iv(t,n){return t.injectorIndex===-1||t.parent&&t.parent.injectorIndex===t.injectorIndex||n[t.injectorIndex+8]===null?-1:t.injectorIndex}function Jm(t,n){if(t.parent&&t.parent.injectorIndex!==-1)return t.parent.injectorIndex;let e=0,i=null,r=n;for(;r!==null;){if(i=lv(r),i===null)return wo;if(e++,r=r[wr],i.injectorIndex!==-1)return i.injectorIndex|e<<16}return wo}function hm(t,n,e){aE(t,n,e)}function sE(t,n){if(n==="class")return t.classes;if(n==="style")return t.styles;let e=t.attrs;if(e){let i=e.length,r=0;for(;r<i;){let o=e[r];if(Jb(o))break;if(o===0)r=r+2;else if(typeof o=="number")for(r++;r<i&&typeof e[r]=="string";)r++;else{if(o===n)return e[r+1];r=r+2}}}return null}function rv(t,n,e){if(e&8||t!==void 0)return t;tc(n,"NodeInjector")}function ov(t,n,e,i){if(e&8&&i===void 0&&(i=null),(e&3)===0){let r=t[Jn],o=kt(void 0);try{return r?r.get(n,i,e&8):Df(n,i,e&8)}finally{kt(o)}}return rv(i,n,e)}function av(t,n,e,i=0,r){if(t!==null){if(n[ie]&2048&&!(i&2)){let a=uE(t,n,e,i,Wn);if(a!==Wn)return a}let o=sv(t,n,e,i,Wn);if(o!==Wn)return o}return ov(n,e,i,r)}function sv(t,n,e,i,r){let o=cE(e);if(typeof o=="function"){if(!Kf(n,t,i))return i&1?rv(r,e,i):ov(n,e,i,r);try{let a;if(a=o(i),a==null&&!(i&8))tc(e);else return a}finally{Qf()}}else if(typeof o=="number"){let a=null,s=iv(t,n),l=wo,d=i&1?n[At][Tt]:null;for((s===-1||i&4)&&(l=s===-1?Jm(t,n):n[s+8],l===wo||!bb(i,!1)?s=-1:(a=n[ee],s=Ic(l),n=Sc(l,n)));s!==-1;){let u=n[ee];if(_b(o,s,u.data)){let m=lE(s,n,e,a,i,d);if(m!==Wn)return m}l=n[s+8],l!==wo&&bb(i,n[ee].data[s+8]===d)&&_b(o,s,n)?(a=u,s=Ic(l),n=Sc(l,n)):s=-1}}return r}function lE(t,n,e,i,r,o){let a=n[ee],s=a.data[t+8],l=i==null?ni(s)&&pm:i!=a&&(s.type&3)!==0,d=r&1&&o===s,u=xc(s,a,e,l,d);return u!==null?Ya(n,a,u,s,r):Wn}function xc(t,n,e,i,r){let o=t.providerIndexes,a=n.data,s=o&1048575,l=t.directiveStart,d=t.directiveEnd,u=o>>20,m=i?s:s+u,_=r?s+u:d;for(let g=m;g<_;g++){let x=a[g];if(g<l&&e===x||g>=l&&x.type===e)return g}if(r){let g=a[l];if(g&&vn(g)&&g.type===e)return l}return null}function Ya(t,n,e,i,r){let o=t[e],a=n.data;if(o instanceof Rr){let s=o;if(s.resolving)throw Cf("");let l=kc(s.canSeeViewProviders);s.resolving=!0;let d=a[e].type||a[e],u,m=s.injectImpl?kt(s.injectImpl):null,_=Kf(t,i,0);try{o=t[e]=s.factory(void 0,r,a,t,i),n.firstCreatePass&&e>=i.directiveStart&&Qw(e,a[e],n)}finally{m!==null&&kt(m),kc(l),s.resolving=!1,Qf()}}return o}function cE(t){if(typeof t=="string")return t.charCodeAt(0)||0;let n=t.hasOwnProperty(vr)?t[vr]:void 0;return typeof n=="number"?n>=0?n&tv:dE:n}function _b(t,n,e){let i=1<<t;return!!(e[n+(t>>nv)]&i)}function bb(t,n){return!(t&2)&&!(t&1&&n)}var Ar=class{_tNode;_lView;constructor(n,e){this._tNode=n,this._lView=e}get(n,e,i){return av(this._tNode,this._lView,n,gr(i),e)}};function dE(){return new Ar(nt(),ne())}function $t(t){return Ja(()=>{let n=t.prototype.constructor,e=n[Ta]||gm(n),i=Object.prototype,r=Object.getPrototypeOf(t.prototype).constructor;for(;r&&r!==i;){let o=r[Ta]||gm(r);if(o&&o!==e)return o;r=Object.getPrototypeOf(r)}return o=>new o})}function gm(t){return hf(t)?()=>{let n=gm(et(t));return n&&n()}:xi(t)}function uE(t,n,e,i,r){let o=t,a=n;for(;o!==null&&a!==null&&a[ie]&2048&&!yo(a);){let s=sv(o,a,e,i|2,Wn);if(s!==Wn)return s;let l=o.parent;if(!l){let d=a[Tf];if(d){let u=d.get(e,Wn,i&-5);if(u!==Wn)return u}l=lv(a),a=a[wr]}o=l}return r}function lv(t){let n=t[ee],e=n.type;return e===2?n.declTNode:e===1?t[Tt]:null}function ep(t){return sE(nt(),t)}function fE(){return Ao(nt(),ne())}function Ao(t,n){return new P(yn(t,n))}var P=(()=>{class t{nativeElement;constructor(e){this.nativeElement=e}static __NG_ELEMENT_ID__=fE}return t})();function cv(t){return t instanceof P?t.nativeElement:t}function mE(){return this._results[Symbol.iterator]()}var oi=class{_emitDistinctChangesOnly;dirty=!0;_onDirty=void 0;_results=[];_changesDetected=!1;_changes=void 0;length=0;first=void 0;last=void 0;get changes(){return this._changes??=new M}constructor(n=!1){this._emitDistinctChangesOnly=n}get(n){return this._results[n]}map(n){return this._results.map(n)}filter(n){return this._results.filter(n)}find(n){return this._results.find(n)}reduce(n,e){return this._results.reduce(n,e)}forEach(n){this._results.forEach(n)}some(n){return this._results.some(n)}toArray(){return this._results.slice()}toString(){return this._results.toString()}reset(n,e){this.dirty=!1;let i=I_(n);(this._changesDetected=!M_(this._results,i,e))&&(this._results=i,this.length=i.length,this.last=i[this.length-1],this.first=i[0])}notifyOnChanges(){this._changes!==void 0&&(this._changesDetected||!this._emitDistinctChangesOnly)&&this._changes.next(this)}onDirty(n){this._onDirty=n}setDirty(){this.dirty=!0,this._onDirty?.()}destroy(){this._changes!==void 0&&(this._changes.complete(),this._changes.unsubscribe())}[Symbol.iterator]=mE};function dv(t){return(t.flags&128)===128}var tp=(function(t){return t[t.OnPush=0]="OnPush",t[t.Eager=1]="Eager",t[t.Default=1]="Default",t})(tp||{}),uv=new Map,pE=0;function hE(){return pE++}function gE(t){uv.set(t[ei],t)}function _m(t){uv.delete(t[ei])}var vb="__ngContext__";function Mo(t,n){ti(n)?(t[vb]=n[ei],gE(n)):t[vb]=n}function fv(t){return pv(t[bo])}function mv(t){return pv(t[Qt])}function pv(t){for(;t!==null&&!bn(t);)t=t[Qt];return t}var bm;function np(t){bm=t}function hv(){if(bm!==void 0)return bm;if(typeof document<"u")return document;throw new X(210,!1)}var Pi=new y("",{factory:()=>_E}),_E="ng";var Bc=new y(""),Fr=new y("",{providedIn:"platform",factory:()=>"unknown"}),es=new y(""),Pr=new y("",{factory:()=>c(K).body?.querySelector("[ngCspNonce]")?.getAttribute("ngCspNonce")||null});var gv="r";var _v="di";var bv=!1,vv=new y("",{factory:()=>bv});var bE=(t,n,e,i)=>{};function vE(t,n,e,i){bE(t,n,e,i)}function jc(t){return(t.flags&32)===32}var yE=()=>null;function yv(t,n,e=!1){return yE(t,n,e)}function Cv(t,n){let e=t.contentQueries;if(e!==null){let i=J(null);try{for(let r=0;r<e.length;r+=2){let o=e[r],a=e[r+1];if(a!==-1){let s=t.data[a];Ba(o),s.contentQueries(2,n[a],a)}}}finally{J(i)}}}function vm(t,n,e){Ba(0);let i=J(null);try{n(t,e)}finally{J(i)}}function ip(t,n,e){if(Rf(n)){let i=J(null);try{let r=n.directiveStart,o=n.directiveEnd;for(let a=r;a<o;a++){let s=t.data[a];if(s.contentQueries){let l=e[a];s.contentQueries(1,l,a)}}}finally{J(i)}}}var xn=(function(t){return t[t.Emulated=0]="Emulated",t[t.None=2]="None",t[t.ShadowDom=3]="ShadowDom",t[t.ExperimentalIsolatedShadowDom=4]="ExperimentalIsolatedShadowDom",t})(xn||{});var _c;function CE(){if(_c===void 0&&(_c=null,Ii.trustedTypes))try{_c=Ii.trustedTypes.createPolicy("angular",{createHTML:t=>t,createScript:t=>t,createScriptURL:t=>t})}catch{}return _c}function Hc(t){return CE()?.createHTML(t)||t}var bc;function DE(){if(bc===void 0&&(bc=null,Ii.trustedTypes))try{bc=Ii.trustedTypes.createPolicy("angular#unsafe-bypass",{createHTML:t=>t,createScript:t=>t,createScriptURL:t=>t})}catch{}return bc}function yb(t){return DE()?.createHTML(t)||t}var ai=class{changingThisBreaksApplicationSecurity;constructor(n){this.changingThisBreaksApplicationSecurity=n}toString(){return`SafeValue must use [property]=binding: ${this.changingThisBreaksApplicationSecurity} (see ${Zl})`}},ym=class extends ai{getTypeName(){return"HTML"}},Cm=class extends ai{getTypeName(){return"Style"}},Dm=class extends ai{getTypeName(){return"Script"}},xm=class extends ai{getTypeName(){return"URL"}},wm=class extends ai{getTypeName(){return"ResourceURL"}};function wn(t){return t instanceof ai?t.changingThisBreaksApplicationSecurity:t}function si(t,n){let e=Dv(t);if(e!=null&&e!==n){if(e==="ResourceURL"&&n==="URL")return!0;throw new Error(`Required a safe ${n}, got a ${e} (see ${Zl})`)}return e===n}function Dv(t){return t instanceof ai&&t.getTypeName()||null}function rp(t){return new ym(t)}function op(t){return new Cm(t)}function ap(t){return new Dm(t)}function sp(t){return new xm(t)}function lp(t){return new wm(t)}function xE(t){let n=new Mm(t);return wE()?new Em(n):n}var Em=class{inertDocumentHelper;constructor(n){this.inertDocumentHelper=n}getInertBodyElement(n){n="<body><remove></remove>"+n;try{let e=new window.DOMParser().parseFromString(Hc(n),"text/html").body;return e===null?this.inertDocumentHelper.getInertBodyElement(n):(e.firstChild?.remove(),e)}catch{return null}}},Mm=class{defaultDoc;inertDocument;constructor(n){this.defaultDoc=n,this.inertDocument=this.defaultDoc.implementation.createHTMLDocument("sanitization-inert")}getInertBodyElement(n){let e=this.inertDocument.createElement("template");return e.innerHTML=Hc(n),e}};function wE(){try{return!!new window.DOMParser().parseFromString(Hc(""),"text/html")}catch{return!1}}var EE=/^(?!javascript:)(?:[a-z0-9+.-]+:|[^&:\/?#]*(?:[\/?#]|$))/i;function ts(t){return t=String(t),t.match(EE)?t:"unsafe:"+t}function li(t){let n={};for(let e of t.split(","))n[e]=!0;return n}function ns(...t){let n={};for(let e of t)for(let i in e)e.hasOwnProperty(i)&&(n[i]=!0);return n}var xv=li("area,br,col,hr,img,wbr"),wv=li("colgroup,dd,dt,li,p,tbody,td,tfoot,th,thead,tr"),Ev=li("rp,rt"),ME=ns(Ev,wv),IE=ns(wv,li("address,article,aside,blockquote,caption,center,del,details,dialog,dir,div,dl,figure,figcaption,footer,h1,h2,h3,h4,h5,h6,header,hgroup,hr,ins,main,map,menu,nav,ol,pre,section,summary,table,ul")),SE=ns(Ev,li("a,abbr,acronym,audio,b,bdi,bdo,big,br,cite,code,del,dfn,em,font,i,img,ins,kbd,label,map,mark,picture,q,ruby,rp,rt,s,samp,small,source,span,strike,strong,sub,sup,time,track,tt,u,var,video")),Cb=ns(xv,IE,SE,ME),Mv=li("background,cite,href,itemtype,longdesc,poster,src,xlink:href"),kE=li("abbr,accesskey,align,alt,autoplay,axis,bgcolor,border,cellpadding,cellspacing,class,clear,color,cols,colspan,compact,controls,coords,datetime,default,dir,download,face,headers,height,hidden,hreflang,hspace,ismap,itemscope,itemprop,kind,label,lang,language,loop,media,muted,nohref,nowrap,open,preload,rel,rev,role,rows,rowspan,rules,scope,scrolling,shape,size,sizes,span,srclang,srcset,start,summary,tabindex,target,title,translate,type,usemap,valign,value,vspace,width"),TE=li("aria-activedescendant,aria-atomic,aria-autocomplete,aria-busy,aria-checked,aria-colcount,aria-colindex,aria-colspan,aria-controls,aria-current,aria-describedby,aria-details,aria-disabled,aria-dropeffect,aria-errormessage,aria-expanded,aria-flowto,aria-grabbed,aria-haspopup,aria-hidden,aria-invalid,aria-keyshortcuts,aria-label,aria-labelledby,aria-level,aria-live,aria-modal,aria-multiline,aria-multiselectable,aria-orientation,aria-owns,aria-placeholder,aria-posinset,aria-pressed,aria-readonly,aria-relevant,aria-required,aria-roledescription,aria-rowcount,aria-rowindex,aria-rowspan,aria-selected,aria-setsize,aria-sort,aria-valuemax,aria-valuemin,aria-valuenow,aria-valuetext"),AE=ns(Mv,kE,TE),RE=li("script,style,template");var Im=class{sanitizedSomething=!1;buf=[];sanitizeChildren(n){let e=n.firstChild,i=!0,r=[];for(;e;){if(e.nodeType===Node.ELEMENT_NODE?i=this.startElement(e):e.nodeType===Node.TEXT_NODE?this.chars(e.nodeValue):this.sanitizedSomething=!0,i&&e.firstChild){r.push(e),e=FE(e);continue}for(;e;){e.nodeType===Node.ELEMENT_NODE&&this.endElement(e);let o=NE(e);if(o){e=o;break}e=r.pop()}}return this.buf.join("")}startElement(n){let e=Db(n).toLowerCase();if(!Cb.hasOwnProperty(e))return this.sanitizedSomething=!0,!RE.hasOwnProperty(e);this.buf.push("<"),this.buf.push(e);let i=n.attributes;for(let r=0;r<i.length;r++){let o=i.item(r),a=o.name,s=a.toLowerCase();if(!AE.hasOwnProperty(s)){this.sanitizedSomething=!0;continue}let l=o.value;Mv[s]&&(l=ts(l)),this.buf.push(" ",a,'="',xb(l),'"')}return this.buf.push(">"),!0}endElement(n){let e=Db(n).toLowerCase();Cb.hasOwnProperty(e)&&!xv.hasOwnProperty(e)&&(this.buf.push("</"),this.buf.push(e),this.buf.push(">"))}chars(n){this.buf.push(xb(n))}};function OE(t,n){return(t.compareDocumentPosition(n)&Node.DOCUMENT_POSITION_CONTAINED_BY)!==Node.DOCUMENT_POSITION_CONTAINED_BY}function NE(t){let n=t.nextSibling;if(n&&t!==n.previousSibling)throw Iv(n);return n}function FE(t){let n=t.firstChild;if(n&&OE(t,n))throw Iv(n);return n}function Db(t){let n=t.nodeName;return typeof n=="string"?n:"FORM"}function Iv(t){return new Error(`Failed to sanitize html because the element is clobbered: ${t.outerHTML}`)}var PE=/[\uD800-\uDBFF][\uDC00-\uDFFF]/g,LE=/([^\#-~ |!])/g;function xb(t){return t.replace(/&/g,"&amp;").replace(PE,function(n){let e=n.charCodeAt(0),i=n.charCodeAt(1);return"&#"+((e-55296)*1024+(i-56320)+65536)+";"}).replace(LE,function(n){return"&#"+n.charCodeAt(0)+";"}).replace(/</g,"&lt;").replace(/>/g,"&gt;")}var vc;function Uc(t,n){let e=null;try{vc=vc||xE(t);let i=n?String(n):"";e=vc.getInertBodyElement(i);let r=5,o=i;do{if(r===0)throw new Error("Failed to sanitize html because the input is unstable");r--,i=o,o=e.innerHTML,e=vc.getInertBodyElement(i)}while(i!==o);let s=new Im().sanitizeChildren(wb(e)||e);return Hc(s)}finally{if(e){let i=wb(e)||e;for(;i.firstChild;)i.firstChild.remove()}}}function wb(t){return"content"in t&&VE(t)?t.content:null}function VE(t){return t.nodeType===Node.ELEMENT_NODE&&t.nodeName==="TEMPLATE"}var BE=/^>|^->|<!--|-->|--!>|<!-$/g,jE=/(<|>)/g,HE="\u200B$1\u200B";function UE(t){return t.replace(BE,n=>n.replace(jE,HE))}function zE(t,n){return t.createText(n)}function $E(t,n,e){t.setValue(n,e)}function WE(t,n){return t.createComment(UE(n))}function Sv(t,n,e){return t.createElement(n,e)}function Ac(t,n,e,i,r){t.insertBefore(n,e,i,r)}function kv(t,n,e){t.appendChild(n,e)}function Eb(t,n,e,i,r){i!==null?Ac(t,n,e,i,r):kv(t,n,e)}function Tv(t,n,e,i){t.removeChild(null,n,e,i)}function GE(t,n,e){t.setAttribute(n,"style",e)}function YE(t,n,e){e===""?t.removeAttribute(n,"class"):t.setAttribute(n,"class",e)}function Av(t,n,e){let{mergedAttrs:i,classes:r,styles:o}=e;i!==null&&tE(t,n,i),r!==null&&YE(t,n,r),o!==null&&GE(t,n,o)}var it=(function(t){return t[t.NONE=0]="NONE",t[t.HTML=1]="HTML",t[t.STYLE=2]="STYLE",t[t.SCRIPT=3]="SCRIPT",t[t.URL=4]="URL",t[t.RESOURCE_URL=5]="RESOURCE_URL",t})(it||{});function cp(t){let n=Rv();return n?yb(n.sanitize(it.HTML,t)||""):si(t,"HTML")?yb(wn(t)):Uc(hv(),yr(t))}function is(t){let n=Rv();return n?n.sanitize(it.URL,t)||"":si(t,"URL")?wn(t):ts(yr(t))}function Rv(){let t=ne();return t&&t[_n].sanitizer}function zc(t){return t.ownerDocument}function qE(t,n,e){let i=t.length;for(;;){let r=t.indexOf(n,e);if(r===-1)return r;if(r===0||t.charCodeAt(r-1)<=32){let o=n.length;if(r+o===i||t.charCodeAt(r+o)<=32)return r}e=r+1}}var Ov="ng-template";function ZE(t,n,e,i){let r=0;if(i){for(;r<n.length&&typeof n[r]=="string";r+=2)if(n[r]==="class"&&qE(n[r+1].toLowerCase(),e,0)!==-1)return!0}else if(dp(t))return!1;if(r=n.indexOf(1,r),r>-1){let o;for(;++r<n.length&&typeof(o=n[r])=="string";)if(o.toLowerCase()===e)return!0}return!1}function dp(t){return t.type===4&&t.value!==Ov}function KE(t,n,e){let i=t.type===4&&!e?Ov:t.value;return n===i}function QE(t,n,e){let i=4,r=t.attrs,o=r!==null?eM(r):0,a=!1;for(let s=0;s<n.length;s++){let l=n[s];if(typeof l=="number"){if(!a&&!Cn(i)&&!Cn(l))return!1;if(a&&Cn(l))continue;a=!1,i=l|i&1;continue}if(!a)if(i&4){if(i=2|i&1,l!==""&&!KE(t,l,e)||l===""&&n.length===1){if(Cn(i))return!1;a=!0}}else if(i&8){if(r===null||!ZE(t,r,l,e)){if(Cn(i))return!1;a=!0}}else{let d=n[++s],u=XE(l,r,dp(t),e);if(u===-1){if(Cn(i))return!1;a=!0;continue}if(d!==""){let m;if(u>o?m="":m=r[u+1].toLowerCase(),i&2&&d!==m){if(Cn(i))return!1;a=!0}}}}return Cn(i)||a}function Cn(t){return(t&1)===0}function XE(t,n,e,i){if(n===null)return-1;let r=0;if(i||!e){let o=!1;for(;r<n.length;){let a=n[r];if(a===t)return r;if(a===3||a===6)o=!0;else if(a===1||a===2){let s=n[++r];for(;typeof s=="string";)s=n[++r];continue}else{if(a===4)break;if(a===0){r+=4;continue}}r+=o?1:2}return-1}else return tM(n,t)}function Nv(t,n,e=!1){for(let i=0;i<n.length;i++)if(QE(t,n[i],e))return!0;return!1}function JE(t){let n=t.attrs;if(n!=null){let e=n.indexOf(5);if((e&1)===0)return n[e+1]}return null}function eM(t){for(let n=0;n<t.length;n++){let e=t[n];if(Jb(e))return n}return t.length}function tM(t,n){let e=t.indexOf(4);if(e>-1)for(e++;e<t.length;){let i=t[e];if(typeof i=="number")return-1;if(i===n)return e;e++}return-1}function nM(t,n){e:for(let e=0;e<n.length;e++){let i=n[e];if(t.length===i.length){for(let r=0;r<t.length;r++)if(t[r]!==i[r])continue e;return!0}}return!1}function Mb(t,n){return t?":not("+n.trim()+")":n}function iM(t){let n=t[0],e=1,i=2,r="",o=!1;for(;e<t.length;){let a=t[e];if(typeof a=="string")if(i&2){let s=t[++e];r+="["+a+(s.length>0?'="'+s+'"':"")+"]"}else i&8?r+="."+a:i&4&&(r+=" "+a);else r!==""&&!Cn(a)&&(n+=Mb(o,r),r=""),i=a,o=o||!Cn(i);e++}return r!==""&&(n+=Mb(o,r)),n}function rM(t){return t.map(iM).join(",")}function oM(t){let n=[],e=[],i=1,r=2;for(;i<t.length;){let o=t[i];if(typeof o=="string")r===2?o!==""&&n.push(o,t[++i]):r===8&&e.push(o);else{if(!Cn(r))break;r=o}i++}return e.length&&n.push(1,...e),n}var Pt={};function up(t,n,e,i,r,o,a,s,l,d,u){let m=Be+i,_=m+r,g=aM(m,_),x=typeof d=="function"?d():d;return g[ee]={type:t,blueprint:g,template:e,queries:null,viewQuery:s,declTNode:n,data:g.slice().fill(null,m),bindingStartIndex:m,expandoStartIndex:_,hostBindingOpCodes:null,firstCreatePass:!0,firstUpdatePass:!0,staticViewQueries:!1,staticContentQueries:!1,preOrderHooks:null,preOrderCheckHooks:null,contentHooks:null,contentCheckHooks:null,viewHooks:null,viewCheckHooks:null,destroyHooks:null,cleanup:null,contentQueries:null,components:null,directiveRegistry:typeof o=="function"?o():o,pipeRegistry:typeof a=="function"?a():a,firstChild:null,schemas:l,consts:x,incompleteFirstPass:!1,ssrId:u}}function aM(t,n){let e=[];for(let i=0;i<n;i++)e.push(i<t?null:Pt);return e}function sM(t){let n=t.tView;return n===null||n.incompleteFirstPass?t.tView=up(1,null,t.template,t.decls,t.vars,t.directiveDefs,t.pipeDefs,t.viewQuery,t.schemas,t.consts,t.id):n}function fp(t,n,e,i,r,o,a,s,l,d,u){let m=n.blueprint.slice();return m[gn]=r,m[ie]=i|4|128|8|64|1024,(d!==null||t&&t[ie]&2048)&&(m[ie]|=2048),Lf(m),m[tt]=m[wr]=t,m[qe]=e,m[_n]=a||t&&t[_n],m[Te]=s||t&&t[Te],m[Jn]=l||t&&t[Jn]||null,m[Tt]=o,m[ei]=hE(),m[xr]=u,m[Tf]=d,m[At]=n.type==2?t[At]:m,m}function lM(t,n,e){let i=yn(n,t),r=sM(e),o=t[_n].rendererFactory,a=mp(t,fp(t,r,null,Fv(e),i,n,null,o.createRenderer(i,e),null,null,null));return t[n.index]=a}function Fv(t){let n=16;return t.signals?n=4096:t.onPush&&(n=64),n}function Pv(t,n,e,i){if(e===0)return-1;let r=n.length;for(let o=0;o<e;o++)n.push(i),t.blueprint.push(i),t.data.push(null);return r}function mp(t,n){return t[bo]?t[kf][Qt]=n:t[bo]=n,t[kf]=n,n}function h(t=1){Lv(Pe(),ne(),$n()+t,!1)}function Lv(t,n,e,i){if(!i)if((n[ie]&3)===3){let o=t.preOrderCheckHooks;o!==null&&Cc(n,o,e)}else{let o=t.preOrderHooks;o!==null&&Dc(n,o,0,e)}Oi(e)}var $c=(function(t){return t[t.None=0]="None",t[t.SignalBased=1]="SignalBased",t[t.HasDecoratorInputTransform=2]="HasDecoratorInputTransform",t})($c||{});function Sm(t,n,e,i){let r=J(null);try{let[o,a,s]=t.inputs[e],l=null;(a&$c.SignalBased)!==0&&(l=n[o][Je]),l!==null&&l.transformFn!==void 0?i=l.transformFn(i):s!==null&&(i=s.call(n,i)),t.setInput!==null?t.setInput(n,l,i,e,o):Yb(n,l,o,i)}finally{J(r)}}var Gn=(function(t){return t[t.Important=1]="Important",t[t.DashCase=2]="DashCase",t})(Gn||{}),cM;function pp(t,n){return cM(t,n)}var BH=typeof document<"u"&&typeof document?.documentElement?.getAnimations=="function";var km=new WeakMap,$a=new WeakSet;function dM(t,n){let e=km.get(t);if(!e||e.length===0)return;let i=n.parentNode,r=n.previousSibling;for(let o=e.length-1;o>=0;o--){let a=e[o],s=a.parentNode;a===n?(e.splice(o,1),$a.add(a),a.dispatchEvent(new CustomEvent("animationend",{detail:{cancel:!0}}))):(r&&a===r||s&&i&&s!==i)&&(e.splice(o,1),a.dispatchEvent(new CustomEvent("animationend",{detail:{cancel:!0}})),a.parentNode?.removeChild(a))}}function uM(t,n){let e=km.get(t);e?e.includes(n)||e.push(n):km.set(t,[n])}var Or=new Set,Wc=(function(t){return t[t.CHANGE_DETECTION=0]="CHANGE_DETECTION",t[t.AFTER_NEXT_RENDER=1]="AFTER_NEXT_RENDER",t})(Wc||{}),En=new y(""),Ib=new Set;function Lr(t){Ib.has(t)||(Ib.add(t),performance?.mark?.("mark_feature_usage",{detail:{feature:t}}))}var Gc=(()=>{class t{impl=null;execute(){this.impl?.execute()}static \u0275prov=D({token:t,providedIn:"root",factory:()=>new t})}return t})(),hp=[0,1,2,3],gp=(()=>{class t{ngZone=c(j);scheduler=c(Un);errorHandler=c(yt,{optional:!0});sequences=new Set;deferredRegistrations=new Set;executing=!1;constructor(){c(En,{optional:!0})}execute(){let e=this.sequences.size>0;e&&we(ge.AfterRenderHooksStart),this.executing=!0;for(let i of hp)for(let r of this.sequences)if(!(r.erroredOrDestroyed||!r.hooks[i]))try{r.pipelinedValue=this.ngZone.runOutsideAngular(()=>this.maybeTrace(()=>{let o=r.hooks[i];return o(r.pipelinedValue)},r.snapshot))}catch(o){r.erroredOrDestroyed=!0,this.errorHandler?.handleError(o)}this.executing=!1;for(let i of this.sequences)i.afterRun(),i.once&&(this.sequences.delete(i),i.destroy());for(let i of this.deferredRegistrations)this.sequences.add(i);this.deferredRegistrations.size>0&&this.scheduler.notify(7),this.deferredRegistrations.clear(),e&&we(ge.AfterRenderHooksEnd)}register(e){let{view:i}=e;i!==void 0?((i[Mr]??=[]).push(e),kr(i),i[ie]|=8192):this.executing?this.deferredRegistrations.add(e):this.addSequence(e)}addSequence(e){this.sequences.add(e),this.scheduler.notify(7)}unregister(e){this.executing&&this.sequences.has(e)?(e.erroredOrDestroyed=!0,e.pipelinedValue=void 0,e.once=!0):(this.sequences.delete(e),this.deferredRegistrations.delete(e))}maybeTrace(e,i){return i?i.run(Wc.AFTER_NEXT_RENDER,e):e()}static \u0275prov=D({token:t,providedIn:"root",factory:()=>new t})}return t})(),qa=class{impl;hooks;view;once;snapshot;erroredOrDestroyed=!1;pipelinedValue=void 0;unregisterOnDestroy;constructor(n,e,i,r,o,a=null){this.impl=n,this.hooks=e,this.view=i,this.once=r,this.snapshot=a,this.unregisterOnDestroy=o?.onDestroy(()=>this.destroy())}afterRun(){this.erroredOrDestroyed=!1,this.pipelinedValue=void 0,this.snapshot?.dispose(),this.snapshot=null}destroy(){this.impl.unregister(this),this.unregisterOnDestroy?.();let n=this.view?.[Mr];n&&(this.view[Mr]=n.filter(e=>e!==this))}};function Xe(t,n){let e=n?.injector??c(W);return Lr("NgAfterNextRender"),mM(t,e,n,!0)}function fM(t){return t instanceof Function?[void 0,void 0,t,void 0]:[t.earlyRead,t.write,t.mixedReadWrite,t.read]}function mM(t,n,e,i){let r=n.get(Gc);r.impl??=n.get(gp);let o=n.get(En,null,{optional:!0}),a=e?.manualCleanup!==!0?n.get(zt):null,s=n.get(Do,null,{optional:!0}),l=new qa(r.impl,fM(t),s?.view,i,a,o?.snapshot(null));return r.impl.register(l),l}var Vv=new y("",{factory:()=>({queue:new Set,isScheduled:!1,scheduler:null,injector:c(Ye)})});function Bv(t,n,e){let i=t.get(Vv);if(Array.isArray(n))for(let r of n)i.queue.add(r),e?.detachedLeaveAnimationFns?.push(r);else i.queue.add(n),e?.detachedLeaveAnimationFns?.push(n);i.scheduler&&i.scheduler(t)}function pM(t,n){let e=t.get(Vv);if(n.detachedLeaveAnimationFns){for(let i of n.detachedLeaveAnimationFns)e.queue.delete(i);n.detachedLeaveAnimationFns=void 0}}function hM(t,n){for(let[e,i]of n)Bv(t,i.animateFns)}function Sb(t,n,e,i){let r=t?.[Ti]?.enter;n!==null&&r&&r.has(e.index)&&hM(i,r)}function xo(t,n,e,i,r,o,a,s){if(r!=null){let l,d=!1;bn(r)?l=r:ti(r)&&(d=!0,r=r[gn]);let u=Xt(r);t===0&&i!==null?(Sb(s,i,o,e),a==null?kv(n,i,u):Ac(n,i,u,a||null,!0)):t===1&&i!==null?(Sb(s,i,o,e),Ac(n,i,u,a||null,!0),dM(o,u)):t===2?(s?.[Ti]?.leave?.has(o.index)&&uM(o,u),$a.delete(u),kb(s,o,e,m=>{if($a.has(u)){$a.delete(u);return}Tv(n,u,d,m)})):t===3&&($a.delete(u),kb(s,o,e,()=>{n.destroyNode(u)})),l!=null&&MM(n,t,e,l,o,i,a)}}function gM(t,n){jv(t,n),n[gn]=null,n[Tt]=null}function _M(t,n,e,i,r,o){i[gn]=r,i[Tt]=n,qc(t,i,e,1,r,o)}function jv(t,n){n[_n].changeDetectionScheduler?.notify(9),qc(t,n,n[Te],2,null,null)}function bM(t){let n=t[bo];if(!n)return am(t[ee],t);for(;n;){let e=null;if(ti(n))e=n[bo];else{let i=n[$e];i&&(e=i)}if(!e){for(;n&&!n[Qt]&&n!==t;)ti(n)&&am(n[ee],n),n=n[tt];n===null&&(n=t),ti(n)&&am(n[ee],n),e=n&&n[Qt]}n=e}}function _p(t,n){let e=t[Ir],i=e.indexOf(n);e.splice(i,1)}function Yc(t,n){if(Sr(n))return;let e=n[Te];e.destroyNode&&qc(t,n,e,3,null,null),bM(n)}function am(t,n){if(Sr(n))return;let e=J(null);try{n[ie]&=-129,n[ie]|=256,n[Ht]&&yi(n[Ht]),CM(t,n),yM(t,n),n[ee].type===1&&n[Te].destroy();let i=n[ki];if(i!==null&&bn(n[tt])){i!==n[tt]&&_p(i,n);let r=n[zn];r!==null&&r.detachView(t)}_m(n)}finally{J(e)}}function kb(t,n,e,i){let r=t?.[Ti];if(r==null||r.leave==null||!r.leave.has(n.index))return i(!1);t&&Or.add(t[ei]),Bv(e,()=>{if(r.leave&&r.leave.has(n.index)){let a=r.leave.get(n.index),s=[];if(a){for(let l=0;l<a.animateFns.length;l++){let d=a.animateFns[l],{promise:u}=d();s.push(u)}r.detachedLeaveAnimationFns=void 0}r.running=Promise.allSettled(s),vM(t,i)}else t&&Or.delete(t[ei]),i(!1)},r)}function vM(t,n){let e=t[Ti]?.running;if(e){e.then(()=>{t[Ti].running=void 0,Or.delete(t[ei]),n(!0)});return}n(!1)}function yM(t,n){let e=t.cleanup,i=n[_o];if(e!==null)for(let a=0;a<e.length-1;a+=2)if(typeof e[a]=="string"){let s=e[a+3];s>=0?i[s]():i[-s].unsubscribe(),a+=2}else{let s=i[e[a+1]];e[a].call(s)}i!==null&&(n[_o]=null);let r=n[Xn];if(r!==null){n[Xn]=null;for(let a=0;a<r.length;a++){let s=r[a];s()}}let o=n[wi];if(o!==null){n[wi]=null;for(let a of o)a.destroy()}}function CM(t,n){let e;if(t!=null&&(e=t.destroyHooks)!=null)for(let i=0;i<e.length;i+=2){let r=n[e[i]];if(!(r instanceof Rr)){let o=e[i+1];if(Array.isArray(o))for(let a=0;a<o.length;a+=2){let s=r[o[a]],l=o[a+1];we(ge.LifecycleHookStart,s,l);try{l.call(s)}finally{we(ge.LifecycleHookEnd,s,l)}}else{we(ge.LifecycleHookStart,r,o);try{o.call(r)}finally{we(ge.LifecycleHookEnd,r,o)}}}}}function Hv(t,n,e){return DM(t,n.parent,e)}function DM(t,n,e){let i=n;for(;i!==null&&i.type&168;)n=i,i=n.parent;if(i===null)return e[gn];if(ni(i)){let{encapsulation:r}=t.data[i.directiveStart+i.componentOffset];if(r===xn.None||r===xn.Emulated)return null}return yn(i,e)}function Uv(t,n,e){return wM(t,n,e)}function xM(t,n,e){return t.type&40?yn(t,e):null}var wM=xM,Tb;function bp(t,n,e,i){let r=Hv(t,i,n),o=n[Te],a=i.parent||n[Tt],s=Uv(a,i,n);if(r!=null)if(Array.isArray(e))for(let l=0;l<e.length;l++)Eb(o,r,e[l],s,!1);else Eb(o,r,e,s,!1);Tb!==void 0&&Tb(o,i,n,e,r)}function Wa(t,n){if(n!==null){let e=n.type;if(e&3)return yn(n,t);if(e&4)return Tm(-1,t[n.index]);if(e&8){let i=n.child;if(i!==null)return Wa(t,i);{let r=t[n.index];return bn(r)?Tm(-1,r):Xt(r)}}else{if(e&128)return Wa(t,n.next);if(e&32)return pp(n,t)()||Xt(t[n.index]);{let i=zv(t,n);if(i!==null){if(Array.isArray(i))return i[0];let r=Ei(t[At]);return Wa(r,i)}else return Wa(t,n.next)}}}return null}function zv(t,n){if(n!==null){let i=t[At][Tt],r=n.projection;return i.projection[r]}return null}function Tm(t,n){let e=$e+t+1;if(e<n.length){let i=n[e],r=i[ee].firstChild;if(r!==null)return Wa(i,r)}return n[Ai]}function vp(t,n,e,i,r,o,a){for(;e!=null;){let s=i[Jn];if(e.type===128){e=e.next;continue}let l=i[e.index],d=e.type;if(a&&n===0&&(l&&Mo(Xt(l),i),e.flags|=2),!jc(e))if(d&8)vp(t,n,e.child,i,r,o,!1),xo(n,t,s,r,l,e,o,i);else if(d&32){let u=pp(e,i),m;for(;m=u();)xo(n,t,s,r,m,e,o,i);xo(n,t,s,r,l,e,o,i)}else d&16?$v(t,n,i,e,r,o):xo(n,t,s,r,l,e,o,i);e=a?e.projectionNext:e.next}}function qc(t,n,e,i,r,o){vp(e,i,t.firstChild,n,r,o,!1)}function EM(t,n,e){let i=n[Te],r=Hv(t,e,n),o=e.parent||n[Tt],a=Uv(o,e,n);$v(i,0,n,e,r,a)}function $v(t,n,e,i,r,o){let a=e[At],l=a[Tt].projection[i.projection];if(Array.isArray(l))for(let d=0;d<l.length;d++){let u=l[d];xo(n,t,e[Jn],r,u,i,o,e)}else{let d=l,u=a[tt];dv(i)&&(d.flags|=128),vp(t,n,d,u,r,o,!0)}}function MM(t,n,e,i,r,o,a){let s=i[Ai],l=Xt(i);s!==l&&xo(n,t,e,o,s,r,a);for(let d=$e;d<i.length;d++){let u=i[d];qc(u[ee],u,t,n,o,s)}}function IM(t,n,e,i,r){if(n)r?t.addClass(e,i):t.removeClass(e,i);else{let o=i.indexOf("-")===-1?void 0:Gn.DashCase;r==null?t.removeStyle(e,i,o):(typeof r=="string"&&r.endsWith("!important")&&(r=r.slice(0,-10),o|=Gn.Important),t.setStyle(e,i,r,o))}}function Wv(t,n,e,i,r){let o=$n(),a=i&2;try{Oi(-1),a&&n.length>Be&&Lv(t,n,Be,!1);let s=a?ge.TemplateUpdateStart:ge.TemplateCreateStart;we(s,r,e),e(i,r)}finally{Oi(o);let s=a?ge.TemplateUpdateEnd:ge.TemplateCreateEnd;we(s,r,e)}}function Zc(t,n,e){OM(t,n,e),(e.flags&64)===64&&NM(t,n,e)}function rs(t,n,e=yn){let i=n.localNames;if(i!==null){let r=n.index+1;for(let o=0;o<i.length;o+=2){let a=i[o+1],s=a===-1?e(n,t):t[a];t[r++]=s}}}function SM(t,n,e,i){let o=i.get(vv,bv)||e===xn.ShadowDom||e===xn.ExperimentalIsolatedShadowDom,a=t.selectRootElement(n,o);return kM(a),a}function kM(t){TM(t)}var TM=()=>null;function AM(t){return t==="class"?"className":t==="for"?"htmlFor":t==="formaction"?"formAction":t==="innerHtml"?"innerHTML":t==="readonly"?"readOnly":t==="tabindex"?"tabIndex":t}function Gv(t,n,e,i,r,o){let a=n[ee];if(xp(t,a,n,e,i)){ni(t)&&RM(n,t.index);return}t.type&3&&(e=AM(e)),Yv(t,n,e,i,r,o)}function Yv(t,n,e,i,r,o){if(t.type&3){let a=yn(t,n);i=o!=null?o(i,t.value||"",e):i,r.setProperty(a,e,i)}else t.type&12}function RM(t,n){let e=Jt(n,t);e[ie]&16||(e[ie]|=64)}function OM(t,n,e){let i=e.directiveStart,r=e.directiveEnd;ni(e)&&lM(n,e,t.data[i+e.componentOffset]),t.firstCreatePass||Tc(e,n);let o=e.initialInputs;for(let a=i;a<r;a++){let s=t.data[a],l=Ya(n,t,a,e);if(Mo(l,n),o!==null&&VM(n,a-i,l,s,e,o),vn(s)){let d=Jt(e.index,n);d[qe]=Ya(n,t,a,e)}}}function NM(t,n,e){let i=e.directiveStart,r=e.directiveEnd,o=e.index,a=X_();try{Oi(o);for(let s=i;s<r;s++){let l=t.data[s],d=n[s];uc(s),(l.hostBindings!==null||l.hostVars!==0||l.hostAttrs!==null)&&FM(l,d)}}finally{Oi(-1),uc(a)}}function FM(t,n){t.hostBindings!==null&&t.hostBindings(1,n)}function yp(t,n){let e=t.directiveRegistry,i=null;if(e)for(let r=0;r<e.length;r++){let o=e[r];Nv(n,o.selectors,!1)&&(i??=[],vn(o)?i.unshift(o):i.push(o))}return i}function PM(t,n,e,i,r,o){let a=yn(t,n);LM(n[Te],a,o,t.value,e,i,r)}function LM(t,n,e,i,r,o,a){if(o==null)t.removeAttribute(n,r,e);else{let s=a==null?yr(o):a(o,i||"",r);t.setAttribute(n,r,s,e)}}function VM(t,n,e,i,r,o){let a=o[n];if(a!==null)for(let s=0;s<a.length;s+=2){let l=a[s],d=a[s+1];Sm(i,e,l,d)}}function Cp(t,n,e,i,r){let o=Be+e,a=n[ee],s=r(a,n,t,i,e);n[o]=s,Co(t,!0);let l=t.type===2;return l?(Av(n[Te],s,t),(z_()===0||vo(t))&&Mo(s,n),$_()):Mo(s,n),hc()&&(!l||!jc(t))&&bp(a,n,s,t),t}function Dp(t){let n=t;return Yf()?qf():(n=n.parent,Co(n,!1)),n}function BM(t,n){let e=t[Jn];if(!e)return;let i;try{i=e.get(ri,null)}catch{i=null}i?.(n)}function xp(t,n,e,i,r){let o=t.inputs?.[i],a=t.hostDirectiveInputs?.[i],s=!1;if(a)for(let l=0;l<a.length;l+=2){let d=a[l],u=a[l+1],m=n.data[d];Sm(m,e[d],u,r),s=!0}if(o)for(let l of o){let d=e[l],u=n.data[l];Sm(u,d,i,r),s=!0}return s}function jM(t,n){let e=Jt(n,t),i=e[ee];HM(i,e);let r=e[gn];r!==null&&e[xr]===null&&(e[xr]=yv(r,e[Jn])),we(ge.ComponentStart);try{wp(i,e,e[qe])}finally{we(ge.ComponentEnd,e[qe])}}function HM(t,n){for(let e=n.length;e<t.blueprint.length;e++)n.push(t.blueprint[e])}function wp(t,n,e){mc(n);try{let i=t.viewQuery;i!==null&&vm(1,i,e);let r=t.template;r!==null&&Wv(t,n,r,1,e),t.firstCreatePass&&(t.firstCreatePass=!1),n[zn]?.finishViewCreation(t),t.staticContentQueries&&Cv(t,n),t.staticViewQueries&&vm(2,t.viewQuery,e);let o=t.components;o!==null&&UM(n,o)}catch(i){throw t.firstCreatePass&&(t.incompleteFirstPass=!0,t.firstCreatePass=!1),i}finally{n[ie]&=-5,pc()}}function UM(t,n){for(let e=0;e<n.length;e++)jM(t,n[e])}function os(t,n,e,i){let r=J(null);try{let o=n.tView,s=t[ie]&4096?4096:16,l=fp(t,o,e,s,null,n,null,null,i?.injector??null,i?.embeddedViewInjector??null,i?.dehydratedView??null),d=t[n.index];l[ki]=d;let u=t[zn];return u!==null&&(l[zn]=u.createEmbeddedView(o)),wp(o,l,e),l}finally{J(r)}}function Io(t,n){return!n||n.firstChild===null||dv(t)}function Za(t,n,e,i,r=!1){for(;e!==null;){if(e.type===128){e=r?e.projectionNext:e.next;continue}let o=n[e.index];o!==null&&i.push(Xt(o)),bn(o)&&qv(o,i);let a=e.type;if(a&8)Za(t,n,e.child,i);else if(a&32){let s=pp(e,n),l;for(;l=s();)i.push(l)}else if(a&16){let s=zv(n,e);if(Array.isArray(s))i.push(...s);else{let l=Ei(n[At]);Za(l[ee],l,s,i,!0)}}e=r?e.projectionNext:e.next}return i}function qv(t,n){for(let e=$e;e<t.length;e++){let i=t[e],r=i[ee].firstChild;r!==null&&Za(i[ee],i,r,n)}t[Ai]!==t[gn]&&n.push(t[Ai])}function Zv(t){if(t[Mr]!==null){for(let n of t[Mr])n.impl.addSequence(n);t[Mr].length=0}}var Kv=[];function zM(t){return t[Ht]??$M(t)}function $M(t){let n=Kv.pop()??Object.create(GM);return n.lView=t,n}function WM(t){t.lView[Ht]!==t&&(t.lView=null,Kv.push(t))}var GM=le(I({},ir),{consumerIsAlwaysLive:!0,kind:"template",consumerMarkedDirty:t=>{kr(t.lView)},consumerOnSignalRead(){this.lView[Ht]=this}});function YM(t){let n=t[Ht]??Object.create(qM);return n.lView=t,n}var qM=le(I({},ir),{consumerIsAlwaysLive:!0,kind:"template",consumerMarkedDirty:t=>{let n=Ei(t.lView);for(;n&&!Qv(n[ee]);)n=Ei(n);n&&Vf(n)},consumerOnSignalRead(){this.lView[Ht]=this}});function Qv(t){return t.type!==2}function Xv(t){if(t[wi]===null)return;let n=!0;for(;n;){let e=!1;for(let i of t[wi])i.dirty&&(e=!0,i.zone===null||Zone.current===i.zone?i.run():i.zone.run(()=>i.run()));n=e&&!!(t[ie]&8192)}}var ZM=100;function Jv(t,n=0){let i=t[_n].rendererFactory,r=!1;r||i.begin?.();try{KM(t,n)}finally{r||i.end?.()}}function KM(t,n){let e=Zf();try{Ra(!0),Am(t,n);let i=0;for(;Va(t);){if(i===ZM)throw new X(103,!1);i++,Am(t,1)}}finally{Ra(e)}}function QM(t,n,e,i){if(Sr(n))return;let r=n[ie],o=!1,a=!1;mc(n);let s=!0,l=null,d=null;o||(Qv(t)?(d=zM(n),l=vi(d)):al()===null?(s=!1,d=YM(n),l=vi(d)):n[Ht]&&(yi(n[Ht]),n[Ht]=null));try{Lf(n),Z_(t.bindingStartIndex),e!==null&&Wv(t,n,e,2,i);let u=(r&3)===3;if(!o)if(u){let g=t.preOrderCheckHooks;g!==null&&Cc(n,g,null)}else{let g=t.preOrderHooks;g!==null&&Dc(n,g,0,null),rm(n,0)}if(a||XM(n),Xv(n),ey(n,0),t.contentQueries!==null&&Cv(t,n),!o)if(u){let g=t.contentCheckHooks;g!==null&&Cc(n,g)}else{let g=t.contentHooks;g!==null&&Dc(n,g,1),rm(n,1)}eI(t,n);let m=t.components;m!==null&&ny(n,m,0);let _=t.viewQuery;if(_!==null&&vm(2,_,i),!o)if(u){let g=t.viewCheckHooks;g!==null&&Cc(n,g)}else{let g=t.viewHooks;g!==null&&Dc(n,g,2),rm(n,2)}if(t.firstUpdatePass===!0&&(t.firstUpdatePass=!1),n[oc]){for(let g of n[oc])g();n[oc]=null}o||(Zv(n),n[ie]&=-73)}catch(u){throw o||kr(n),u}finally{d!==null&&(or(d,l),s&&WM(d)),pc()}}function ey(t,n){for(let e=fv(t);e!==null;e=mv(e))for(let i=$e;i<e.length;i++){let r=e[i];ty(r,n)}}function XM(t){for(let n=fv(t);n!==null;n=mv(n)){if(!(n[ie]&2))continue;let e=n[Ir];for(let i=0;i<e.length;i++){let r=e[i];Vf(r)}}}function JM(t,n,e){we(ge.ComponentStart);let i=Jt(n,t);try{ty(i,e)}finally{we(ge.ComponentEnd,i[qe])}}function ty(t,n){sc(t)&&Am(t,n)}function Am(t,n){let i=t[ee],r=t[ie],o=t[Ht],a=!!(n===0&&r&16);if(a||=!!(r&64&&n===0),a||=!!(r&1024),a||=!!(o?.dirty&&to(o)),a||=!1,o&&(o.dirty=!1),t[ie]&=-9217,a)QM(i,t,i.template,t[qe]);else if(r&8192){let s=J(null);try{Xv(t),ey(t,1);let l=i.components;l!==null&&ny(t,l,1),Zv(t)}finally{J(s)}}}function ny(t,n,e){for(let i=0;i<n.length;i++)JM(t,n[i],e)}function eI(t,n){let e=t.hostBindingOpCodes;if(e!==null)try{for(let i=0;i<e.length;i++){let r=e[i];if(r<0)Oi(~r);else{let o=r,a=e[++i],s=e[++i];Q_(a,o);let l=n[o];we(ge.HostBindingsUpdateStart,l);try{s(2,l)}finally{we(ge.HostBindingsUpdateEnd,l)}}}}finally{Oi(-1)}}function Ep(t,n){let e=Zf()?64:1088;for(t[_n].changeDetectionScheduler?.notify(n);t;){t[ie]|=e;let i=Ei(t);if(yo(t)&&!i)return t;t=i}return null}function iy(t,n,e,i){return[t,!0,0,n,null,i,null,e,null,null]}function ry(t,n){let e=$e+n;if(e<t.length)return t[e]}function as(t,n,e,i=!0){let r=n[ee];if(tI(r,n,t,e),i){let a=Tm(e,t),s=n[Te],l=s.parentNode(t[Ai]);l!==null&&_M(r,t[Tt],s,n,l,a)}let o=n[xr];o!==null&&o.firstChild!==null&&(o.firstChild=null)}function oy(t,n){let e=Ka(t,n);return e!==void 0&&Yc(e[ee],e),e}function Ka(t,n){if(t.length<=$e)return;let e=$e+n,i=t[e];if(i){let r=i[ki];r!==null&&r!==t&&_p(r,i),n>0&&(t[e-1][Qt]=i[Qt]);let o=Fa(t,$e+n);gM(i[ee],i);let a=o[zn];a!==null&&a.detachView(o[ee]),i[tt]=null,i[Qt]=null,i[ie]&=-129}return i}function tI(t,n,e,i){let r=$e+i,o=e.length;i>0&&(e[r-1][Qt]=n),i<o-$e?(n[Qt]=e[r],xf(e,$e+i,n)):(e.push(n),n[Qt]=null),n[tt]=e;let a=n[ki];a!==null&&e!==a&&ay(a,n);let s=n[zn];s!==null&&s.insertView(t),lc(n),n[ie]|=128}function ay(t,n){let e=t[Ir],i=n[tt];if(ti(i))t[ie]|=2;else{let r=i[tt][At];n[At]!==r&&(t[ie]|=2)}e===null?t[Ir]=[n]:e.push(n)}var Ni=class{_lView;_cdRefInjectingView;_appRef=null;_attachedToViewContainer=!1;exhaustive;get rootNodes(){let n=this._lView,e=n[ee];return Za(e,n,e.firstChild,[])}constructor(n,e){this._lView=n,this._cdRefInjectingView=e}get context(){return this._lView[qe]}set context(n){this._lView[qe]=n}get destroyed(){return Sr(this._lView)}destroy(){if(this._appRef)this._appRef.detachView(this);else if(this._attachedToViewContainer){let n=this._lView[tt];if(bn(n)){let e=n[La],i=e?e.indexOf(this):-1;i>-1&&(Ka(n,i),Fa(e,i))}this._attachedToViewContainer=!1}Yc(this._lView[ee],this._lView)}onDestroy(n){Bf(this._lView,n)}markForCheck(){Ep(this._cdRefInjectingView||this._lView,4)}detach(){this._lView[ie]&=-129}reattach(){lc(this._lView),this._lView[ie]|=128}detectChanges(){this._lView[ie]|=1024,Jv(this._lView)}checkNoChanges(){}attachToViewContainerRef(){if(this._appRef)throw new X(902,!1);this._attachedToViewContainer=!0}detachFromAppRef(){this._appRef=null;let n=yo(this._lView),e=this._lView[ki];e!==null&&!n&&_p(e,this._lView),jv(this._lView[ee],this._lView)}attachToAppRef(n){if(this._attachedToViewContainer)throw new X(902,!1);this._appRef=n;let e=yo(this._lView),i=this._lView[ki];i!==null&&!e&&ay(i,this._lView),lc(this._lView)}};var ft=(()=>{class t{_declarationLView;_declarationTContainer;elementRef;static __NG_ELEMENT_ID__=nI;constructor(e,i,r){this._declarationLView=e,this._declarationTContainer=i,this.elementRef=r}get ssrId(){return this._declarationTContainer.tView?.ssrId||null}createEmbeddedView(e,i){return this.createEmbeddedViewImpl(e,i)}createEmbeddedViewImpl(e,i,r){let o=os(this._declarationLView,this._declarationTContainer,e,{embeddedViewInjector:i,dehydratedView:r});return new Ni(o)}}return t})();function nI(){return Kc(nt(),ne())}function Kc(t,n){return t.type&4?new ft(n,t,Ao(t,n)):null}function Ro(t,n,e,i,r){let o=t.data[n];if(o===null)o=iI(t,n,e,i,r),K_()&&(o.flags|=32);else if(o.type&64){o.type=e,o.value=i,o.attrs=r;let a=W_();o.injectorIndex=a===null?-1:a.injectorIndex}return Co(o,!0),o}function iI(t,n,e,i,r){let o=Gf(),a=Yf(),s=a?o:o&&o.parent,l=t.data[n]=oI(t,s,e,n,i,r);return rI(t,l,o,a),l}function rI(t,n,e,i){t.firstChild===null&&(t.firstChild=n),e!==null&&(i?e.child==null&&n.parent!==null&&(e.child=n):e.next===null&&(e.next=n,n.prev=e))}function oI(t,n,e,i,r,o){let a=n?n.injectorIndex:-1,s=0;return zf()&&(s|=128),{type:e,index:i,insertBeforeIndex:null,injectorIndex:a,directiveStart:-1,directiveEnd:-1,directiveStylingLast:-1,componentOffset:-1,controlDirectiveIndex:-1,customControlIndex:-1,propertyBindings:null,flags:s,providerIndexes:0,value:r,attrs:o,mergedAttrs:null,localNames:null,initialInputs:null,inputs:null,hostDirectiveInputs:null,outputs:null,hostDirectiveOutputs:null,directiveToIndex:null,tView:null,next:null,prev:null,projectionNext:null,child:null,parent:n,projection:null,styles:null,stylesWithoutHost:null,residualStyles:void 0,classes:null,classesWithoutHost:null,residualClasses:void 0,classBindings:0,styleBindings:0}}function aI(t){let n=t[Af]??[],i=t[tt][Te],r=[];for(let o of n)o.data[_v]!==void 0?r.push(o):sI(o,i);t[Af]=r}function sI(t,n){let e=0,i=t.firstChild;if(i){let r=t.data[gv];for(;e<r;){let o=i.nextSibling;Tv(n,i,!1),i=o,e++}}}var lI=()=>null,cI=()=>null;function Rc(t,n){return lI(t,n)}function sy(t,n,e){return cI(t,n,e)}var ly=class{},Qc=class{},Rm=class{resolveComponentFactory(n){throw new X(917,!1)}},Xc=class{static NULL=new Rm},Qe=class{},Re=(()=>{class t{destroyNode=null;static __NG_ELEMENT_ID__=()=>dI()}return t})();function dI(){let t=ne(),n=nt(),e=Jt(n.index,t);return(ti(e)?e:t)[Te]}var cy=(()=>{class t{static \u0275prov=D({token:t,providedIn:"root",factory:()=>null})}return t})();var wc={},Om=class{injector;parentInjector;constructor(n,e){this.injector=n,this.parentInjector=e}get(n,e,i){let r=this.injector.get(n,wc,i);return r!==wc||e===wc?r:this.parentInjector.get(n,e,i)}};function Oc(t,n,e){let i=e?t.styles:null,r=e?t.classes:null,o=0;if(n!==null)for(let a=0;a<n.length;a++){let s=n[a];if(typeof s=="number")o=s;else if(o==1)r=Ql(r,s);else if(o==2){let l=s,d=n[++a];i=Ql(i,l+": "+d+";")}}e?t.styles=i:t.stylesWithoutHost=i,e?t.classes=r:t.classesWithoutHost=r}function re(t,n=0){let e=ne();if(e===null)return H(t,n);let i=nt();return av(i,e,et(t),n)}function ss(){let t="invalid";throw new Error(t)}function dy(t,n,e,i,r){let o=i===null?null:{"":-1},a=r(t,e);if(a!==null){let s=a,l=null,d=null;for(let u of a)if(u.resolveHostDirectives!==null){[s,l,d]=u.resolveHostDirectives(a);break}mI(t,n,e,s,o,l,d)}o!==null&&i!==null&&uI(e,i,o)}function uI(t,n,e){let i=t.localNames=[];for(let r=0;r<n.length;r+=2){let o=e[n[r+1]];if(o==null)throw new X(-301,!1);i.push(n[r],o)}}function fI(t,n,e){n.componentOffset=e,(t.components??=[]).push(n.index)}function mI(t,n,e,i,r,o,a){let s=i.length,l=null;for(let _=0;_<s;_++){let g=i[_];l===null&&vn(g)&&(l=g,fI(t,e,_)),hm(Tc(e,n),t,g.type)}vI(e,t.data.length,s),l?.viewProvidersResolver&&l.viewProvidersResolver(l);for(let _=0;_<s;_++){let g=i[_];g.providersResolver&&g.providersResolver(g)}let d=!1,u=!1,m=Pv(t,n,s,null);s>0&&(e.directiveToIndex=new Map);for(let _=0;_<s;_++){let g=i[_];if(e.mergedAttrs=Eo(e.mergedAttrs,g.hostAttrs),hI(t,e,n,m,g),bI(m,g,r),a!==null&&a.has(g)){let[F,z]=a.get(g);e.directiveToIndex.set(g.type,[m,F+e.directiveStart,z+e.directiveStart])}else(o===null||!o.has(g))&&e.directiveToIndex.set(g.type,m);g.contentQueries!==null&&(e.flags|=4),(g.hostBindings!==null||g.hostAttrs!==null||g.hostVars!==0)&&(e.flags|=64);let x=g.type.prototype;!d&&(x.ngOnChanges||x.ngOnInit||x.ngDoCheck)&&((t.preOrderHooks??=[]).push(e.index),d=!0),!u&&(x.ngOnChanges||x.ngDoCheck)&&((t.preOrderCheckHooks??=[]).push(e.index),u=!0),m++}pI(t,e,o)}function pI(t,n,e){for(let i=n.directiveStart;i<n.directiveEnd;i++){let r=t.data[i];if(e===null||!e.has(r))Ab(0,n,r,i),Ab(1,n,r,i),Ob(n,i,!1);else{let o=e.get(r);Rb(0,n,o,i),Rb(1,n,o,i),Ob(n,i,!0)}}}function Ab(t,n,e,i){let r=t===0?e.inputs:e.outputs;for(let o in r)if(r.hasOwnProperty(o)){let a;t===0?a=n.inputs??={}:a=n.outputs??={},a[o]??=[],a[o].push(i),uy(n,o)}}function Rb(t,n,e,i){let r=t===0?e.inputs:e.outputs;for(let o in r)if(r.hasOwnProperty(o)){let a=r[o],s;t===0?s=n.hostDirectiveInputs??={}:s=n.hostDirectiveOutputs??={},s[a]??=[],s[a].push(i,o),uy(n,a)}}function uy(t,n){n==="class"?t.flags|=8:n==="style"&&(t.flags|=16)}function Ob(t,n,e){let{attrs:i,inputs:r,hostDirectiveInputs:o}=t;if(i===null||!e&&r===null||e&&o===null||dp(t)){t.initialInputs??=[],t.initialInputs.push(null);return}let a=null,s=0;for(;s<i.length;){let l=i[s];if(l===0){s+=4;continue}else if(l===5){s+=2;continue}else if(typeof l=="number")break;if(!e&&r.hasOwnProperty(l)){let d=r[l];for(let u of d)if(u===n){a??=[],a.push(l,i[s+1]);break}}else if(e&&o.hasOwnProperty(l)){let d=o[l];for(let u=0;u<d.length;u+=2)if(d[u]===n){a??=[],a.push(d[u+1],i[s+1]);break}}s+=2}t.initialInputs??=[],t.initialInputs.push(a)}function hI(t,n,e,i,r){t.data[i]=r;let o=r.factory||(r.factory=xi(r.type,!0)),a=new Rr(o,vn(r),re,null);t.blueprint[i]=a,e[i]=a,gI(t,n,i,Pv(t,e,r.hostVars,Pt),r)}function gI(t,n,e,i,r){let o=r.hostBindings;if(o){let a=t.hostBindingOpCodes;a===null&&(a=t.hostBindingOpCodes=[]);let s=~n.index;_I(a)!=s&&a.push(s),a.push(e,i,o)}}function _I(t){let n=t.length;for(;n>0;){let e=t[--n];if(typeof e=="number"&&e<0)return e}return 0}function bI(t,n,e){if(e){if(n.exportAs)for(let i=0;i<n.exportAs.length;i++)e[n.exportAs[i]]=t;vn(n)&&(e[""]=t)}}function vI(t,n,e){t.flags|=1,t.directiveStart=n,t.directiveEnd=n+e,t.providerIndexes=n}function Mp(t,n,e,i,r,o,a,s){let l=n[ee],d=l.consts,u=Ut(d,a),m=Ro(l,t,e,i,u);return o&&dy(l,n,m,Ut(d,s),r),m.mergedAttrs=Eo(m.mergedAttrs,m.attrs),m.attrs!==null&&Oc(m,m.attrs,!1),m.mergedAttrs!==null&&Oc(m,m.mergedAttrs,!0),l.queries!==null&&l.queries.elementStart(l,m),m}function Ip(t,n){Qb(t,n),Rf(n)&&t.queries.elementEnd(n)}function yI(t,n,e,i,r,o){let a=n.consts,s=Ut(a,r),l=Ro(n,t,e,i,s);if(l.mergedAttrs=Eo(l.mergedAttrs,l.attrs),o!=null){let d=Ut(a,o);l.localNames=[];for(let u=0;u<d.length;u+=2)l.localNames.push(d[u],-1)}return l.attrs!==null&&Oc(l,l.attrs,!1),l.mergedAttrs!==null&&Oc(l,l.mergedAttrs,!0),n.queries!==null&&n.queries.elementStart(n,l),l}function CI(t,n,e){return t[n]=e}function en(t,n,e){if(e===Pt)return!1;let i=t[n];return Object.is(i,e)?!1:(t[n]=e,!0)}function DI(t,n,e,i){let r=en(t,n,e);return en(t,n+1,i)||r}function Ec(t,n,e){return function i(r){let o=ni(t)?Jt(t.index,n):n;Ep(o,5);let a=n[qe],s=Nb(n,a,e,r),l=i.__ngNextListenerFn__;for(;l;)s=Nb(n,a,l,r)&&s,l=l.__ngNextListenerFn__;return s}}function Nb(t,n,e,i){let r=J(null);try{return we(ge.OutputStart,n,e),e(i)!==!1}catch(o){return BM(t,o),!1}finally{we(ge.OutputEnd,n,e),J(r)}}function fy(t,n,e,i,r,o,a,s){let l=vo(t),d=!1,u=null;if(!i&&l&&(u=wI(n,e,o,t.index)),u!==null){let m=u.__ngLastListenerFn__||u;m.__ngNextListenerFn__=a,u.__ngLastListenerFn__=a,d=!0}else{let m=yn(t,e),_=i?i(m):m;vE(e,_,o,s);let g=r.listen(_,o,s);if(!xI(o)){let x=i?F=>i(Xt(F[t.index])):t.index;my(x,n,e,o,s,g,!1)}}return d}function xI(t){return t.startsWith("animation")||t.startsWith("transition")}function wI(t,n,e,i){let r=t.cleanup;if(r!=null)for(let o=0;o<r.length-1;o+=2){let a=r[o];if(a===e&&r[o+1]===i){let s=n[_o],l=r[o+2];return s&&s.length>l?s[l]:null}typeof a=="string"&&(o+=2)}return null}function my(t,n,e,i,r,o,a){let s=n.firstCreatePass?Hf(n):null,l=jf(e),d=l.length;l.push(r,o),s&&s.push(i,t,d,(d+1)*(a?-1:1))}function Fb(t,n,e,i,r,o){let a=n[e],s=n[ee],d=s.data[e].outputs[i],m=a[d].subscribe(o);my(t.index,s,n,r,o,m,!0)}var Nm=Symbol("BINDING");function py(t){return t.debugInfo?.className||t.type.name||null}var Fm=class extends Xc{ngModule;constructor(n){super(),this.ngModule=n}resolveComponentFactory(n){let e=Si(n);return new So(e,this.ngModule)}};function EI(t){return Object.keys(t).map(n=>{let[e,i,r]=t[n],o={propName:e,templateName:n,isSignal:(i&$c.SignalBased)!==0};return r&&(o.transform=r),o})}function MI(t){return Object.keys(t).map(n=>({propName:t[n],templateName:n}))}function II(t,n,e){let i=n instanceof Ye?n:n?.injector;return i&&t.getStandaloneInjector!==null&&(i=t.getStandaloneInjector(i)||i),i?new Om(e,i):e}function SI(t){let n=t.get(Qe,null);if(n===null)throw new X(407,!1);let e=t.get(cy,null),i=t.get(Un,null),r=t.get(En,null,{optional:!0});return{rendererFactory:n,sanitizer:e,changeDetectionScheduler:i,ngReflect:!1,tracingService:r}}function kI(t,n){let e=hy(t);return Sv(n,e,e==="svg"?Of:e==="math"?L_:null)}function hy(t){return(t.selectors[0][0]||"div").toLowerCase()}var So=class extends Qc{componentDef;ngModule;selector;componentType;ngContentSelectors;isBoundToModule;cachedInputs=null;cachedOutputs=null;get inputs(){return this.cachedInputs??=EI(this.componentDef.inputs),this.cachedInputs}get outputs(){return this.cachedOutputs??=MI(this.componentDef.outputs),this.cachedOutputs}constructor(n,e){super(),this.componentDef=n,this.ngModule=e,this.componentType=n.type,this.selector=rM(n.selectors),this.ngContentSelectors=n.ngContentSelectors??[],this.isBoundToModule=!!e}create(n,e,i,r,o,a){we(ge.DynamicComponentStart);let s=J(null);try{let l=this.componentDef,d=II(l,r||this.ngModule,n),u=SI(d),m=u.tracingService;return m&&m.componentCreate?m.componentCreate(py(l),()=>this.createComponentRef(u,d,e,i,o,a)):this.createComponentRef(u,d,e,i,o,a)}finally{J(s)}}createComponentRef(n,e,i,r,o,a){let s=this.componentDef,l=TI(r,s,a,o),d=n.rendererFactory.createRenderer(null,s),u=r?SM(d,r,s.encapsulation,e):kI(s,d),m=a?.some(Pb)||o?.some(x=>typeof x!="function"&&x.bindings.some(Pb)),_=fp(null,l,null,512|Fv(s),null,null,n,d,e,null,yv(u,e,!0));_[Be]=u,mc(_);let g=null;try{let x=Mp(Be,_,2,"#host",()=>l.directiveRegistry,!0,0);Av(d,u,x),Mo(u,_),Zc(l,_,x),ip(l,x,_),Ip(l,x),i!==void 0&&RI(x,this.ngContentSelectors,i),g=Jt(x.index,_),_[qe]=g[qe],wp(l,_,null)}catch(x){throw g!==null&&_m(g),_m(_),x}finally{we(ge.DynamicComponentEnd),pc()}return new Nc(this.componentType,_,!!m)}};function TI(t,n,e,i){let r=t?["ng-version","21.2.10"]:oM(n.selectors[0]),o=null,a=null,s=0;if(e)for(let u of e)s+=u[Nm].requiredVars,u.create&&(u.targetIdx=0,(o??=[]).push(u)),u.update&&(u.targetIdx=0,(a??=[]).push(u));if(i)for(let u=0;u<i.length;u++){let m=i[u];if(typeof m!="function")for(let _ of m.bindings){s+=_[Nm].requiredVars;let g=u+1;_.create&&(_.targetIdx=g,(o??=[]).push(_)),_.update&&(_.targetIdx=g,(a??=[]).push(_))}}let l=[n];if(i)for(let u of i){let m=typeof u=="function"?u:u.type,_=ec(m);l.push(_)}return up(0,null,AI(o,a),1,s,l,null,null,null,[r],null)}function AI(t,n){return!t&&!n?null:e=>{if(e&1&&t)for(let i of t)i.create();if(e&2&&n)for(let i of n)i.update()}}function Pb(t){let n=t[Nm].kind;return n==="input"||n==="twoWay"}var Nc=class extends ly{_rootLView;_hasInputBindings;instance;hostView;changeDetectorRef;componentType;location;previousInputValues=null;_tNode;constructor(n,e,i){super(),this._rootLView=e,this._hasInputBindings=i,this._tNode=ac(e[ee],Be),this.location=Ao(this._tNode,e),this.instance=Jt(this._tNode.index,e)[qe],this.hostView=this.changeDetectorRef=new Ni(e,void 0),this.componentType=n}setInput(n,e){this._hasInputBindings;let i=this._tNode;if(this.previousInputValues??=new Map,this.previousInputValues.has(n)&&Object.is(this.previousInputValues.get(n),e))return;let r=this._rootLView,o=xp(i,r[ee],r,n,e);this.previousInputValues.set(n,e);let a=Jt(i.index,r);Ep(a,1)}get injector(){return new Ar(this._tNode,this._rootLView)}destroy(){this.hostView.destroy()}onDestroy(n){this.hostView.onDestroy(n)}};function RI(t,n,e){let i=t.projection=[];for(let r=0;r<n.length;r++){let o=e[r];i.push(o!=null&&o.length?Array.from(o):null)}}var wt=(()=>{class t{static __NG_ELEMENT_ID__=OI}return t})();function OI(){let t=nt();return gy(t,ne())}var Pm=class t extends wt{_lContainer;_hostTNode;_hostLView;constructor(n,e,i){super(),this._lContainer=n,this._hostTNode=e,this._hostLView=i}get element(){return Ao(this._hostTNode,this._hostLView)}get injector(){return new Ar(this._hostTNode,this._hostLView)}get parentInjector(){let n=Jm(this._hostTNode,this._hostLView);if(ev(n)){let e=Sc(n,this._hostLView),i=Ic(n),r=e[ee].data[i+8];return new Ar(r,e)}else return new Ar(null,this._hostLView)}clear(){for(;this.length>0;)this.remove(this.length-1)}get(n){let e=Lb(this._lContainer);return e!==null&&e[n]||null}get length(){return this._lContainer.length-$e}createEmbeddedView(n,e,i){let r,o;typeof i=="number"?r=i:i!=null&&(r=i.index,o=i.injector);let a=Rc(this._lContainer,n.ssrId),s=n.createEmbeddedViewImpl(e||{},o,a);return this.insertImpl(s,r,Io(this._hostTNode,a)),s}createComponent(n,e,i,r,o,a,s){let l=n&&!Yw(n),d;if(l)d=e;else{let z=e||{};d=z.index,i=z.injector,r=z.projectableNodes,o=z.environmentInjector||z.ngModuleRef,a=z.directives,s=z.bindings}let u=l?n:new So(Si(n)),m=i||this.parentInjector;if(!o&&u.ngModule==null){let Q=(l?m:this.parentInjector).get(Ye,null);Q&&(o=Q)}let _=Si(u.componentType??{}),g=Rc(this._lContainer,_?.id??null),x=g?.firstChild??null,F=u.create(m,r,x,o,a,s);return this.insertImpl(F.hostView,d,Io(this._hostTNode,g)),F}insert(n,e){return this.insertImpl(n,e,!0)}insertImpl(n,e,i){let r=n._lView;if(B_(r)){let s=this.indexOf(n);if(s!==-1)this.detach(s);else{let l=r[tt],d=new t(l,l[Tt],l[tt]);d.detach(d.indexOf(n))}}let o=this._adjustIndex(e),a=this._lContainer;return as(a,r,o,i),n.attachToViewContainerRef(),xf(sm(a),o,n),n}move(n,e){return this.insert(n,e)}indexOf(n){let e=Lb(this._lContainer);return e!==null?e.indexOf(n):-1}remove(n){let e=this._adjustIndex(n,-1),i=Ka(this._lContainer,e);i&&(Fa(sm(this._lContainer),e),Yc(i[ee],i))}detach(n){let e=this._adjustIndex(n,-1),i=Ka(this._lContainer,e);return i&&Fa(sm(this._lContainer),e)!=null?new Ni(i):null}_adjustIndex(n,e=0){return n??this.length+e}};function Lb(t){return t[La]}function sm(t){return t[La]||(t[La]=[])}function gy(t,n){let e,i=n[t.index];return bn(i)?e=i:(e=iy(i,n,null,t),n[t.index]=e,mp(n,e)),FI(e,n,t,i),new Pm(e,t,n)}function NI(t,n){let e=t[Te],i=e.createComment(""),r=yn(n,t),o=e.parentNode(r);return Ac(e,o,i,e.nextSibling(r),!1),i}var FI=VI,PI=()=>!1;function LI(t,n,e){return PI(t,n,e)}function VI(t,n,e,i){if(t[Ai])return;let r;e.type&8?r=Xt(i):r=NI(n,e),t[Ai]=r}var Lm=class t{queryList;matches=null;constructor(n){this.queryList=n}clone(){return new t(this.queryList)}setDirty(){this.queryList.setDirty()}},Vm=class t{queries;constructor(n=[]){this.queries=n}createEmbeddedView(n){let e=n.queries;if(e!==null){let i=n.contentQueries!==null?n.contentQueries[0]:e.length,r=[];for(let o=0;o<i;o++){let a=e.getByIndex(o),s=this.queries[a.indexInDeclarationView];r.push(s.clone())}return new t(r)}return null}insertView(n){this.dirtyQueriesWithMatches(n)}detachView(n){this.dirtyQueriesWithMatches(n)}finishViewCreation(n){this.dirtyQueriesWithMatches(n)}dirtyQueriesWithMatches(n){for(let e=0;e<this.queries.length;e++)kp(n,e).matches!==null&&this.queries[e].setDirty()}},Fc=class{flags;read;predicate;constructor(n,e,i=null){this.flags=e,this.read=i,typeof n=="string"?this.predicate=zI(n):this.predicate=n}},Bm=class t{queries;constructor(n=[]){this.queries=n}elementStart(n,e){for(let i=0;i<this.queries.length;i++)this.queries[i].elementStart(n,e)}elementEnd(n){for(let e=0;e<this.queries.length;e++)this.queries[e].elementEnd(n)}embeddedTView(n){let e=null;for(let i=0;i<this.length;i++){let r=e!==null?e.length:0,o=this.getByIndex(i).embeddedTView(n,r);o&&(o.indexInDeclarationView=i,e!==null?e.push(o):e=[o])}return e!==null?new t(e):null}template(n,e){for(let i=0;i<this.queries.length;i++)this.queries[i].template(n,e)}getByIndex(n){return this.queries[n]}get length(){return this.queries.length}track(n){this.queries.push(n)}},jm=class t{metadata;matches=null;indexInDeclarationView=-1;crossesNgTemplate=!1;_declarationNodeIndex;_appliesToNextNode=!0;constructor(n,e=-1){this.metadata=n,this._declarationNodeIndex=e}elementStart(n,e){this.isApplyingToNode(e)&&this.matchTNode(n,e)}elementEnd(n){this._declarationNodeIndex===n.index&&(this._appliesToNextNode=!1)}template(n,e){this.elementStart(n,e)}embeddedTView(n,e){return this.isApplyingToNode(n)?(this.crossesNgTemplate=!0,this.addMatch(-n.index,e),new t(this.metadata)):null}isApplyingToNode(n){if(this._appliesToNextNode&&(this.metadata.flags&1)!==1){let e=this._declarationNodeIndex,i=n.parent;for(;i!==null&&i.type&8&&i.index!==e;)i=i.parent;return e===(i!==null?i.index:-1)}return this._appliesToNextNode}matchTNode(n,e){let i=this.metadata.predicate;if(Array.isArray(i))for(let r=0;r<i.length;r++){let o=i[r];this.matchTNodeWithReadOption(n,e,BI(e,o)),this.matchTNodeWithReadOption(n,e,xc(e,n,o,!1,!1))}else i===ft?e.type&4&&this.matchTNodeWithReadOption(n,e,-1):this.matchTNodeWithReadOption(n,e,xc(e,n,i,!1,!1))}matchTNodeWithReadOption(n,e,i){if(i!==null){let r=this.metadata.read;if(r!==null)if(r===P||r===wt||r===ft&&e.type&4)this.addMatch(e.index,-2);else{let o=xc(e,n,r,!1,!1);o!==null&&this.addMatch(e.index,o)}else this.addMatch(e.index,i)}}addMatch(n,e){this.matches===null?this.matches=[n,e]:this.matches.push(n,e)}};function BI(t,n){let e=t.localNames;if(e!==null){for(let i=0;i<e.length;i+=2)if(e[i]===n)return e[i+1]}return null}function jI(t,n){return t.type&11?Ao(t,n):t.type&4?Kc(t,n):null}function HI(t,n,e,i){return e===-1?jI(n,t):e===-2?UI(t,n,i):Ya(t,t[ee],e,n)}function UI(t,n,e){if(e===P)return Ao(n,t);if(e===ft)return Kc(n,t);if(e===wt)return gy(n,t)}function _y(t,n,e,i){let r=n[zn].queries[i];if(r.matches===null){let o=t.data,a=e.matches,s=[];for(let l=0;a!==null&&l<a.length;l+=2){let d=a[l];if(d<0)s.push(null);else{let u=o[d];s.push(HI(n,u,a[l+1],e.metadata.read))}}r.matches=s}return r.matches}function Hm(t,n,e,i){let r=t.queries.getByIndex(e),o=r.matches;if(o!==null){let a=_y(t,n,r,e);for(let s=0;s<o.length;s+=2){let l=o[s];if(l>0)i.push(a[s/2]);else{let d=o[s+1],u=n[-l];for(let m=$e;m<u.length;m++){let _=u[m];_[ki]===_[tt]&&Hm(_[ee],_,d,i)}if(u[Ir]!==null){let m=u[Ir];for(let _=0;_<m.length;_++){let g=m[_];Hm(g[ee],g,d,i)}}}}}return i}function Sp(t,n){return t[zn].queries[n].queryList}function by(t,n,e){let i=new oi((e&4)===4);return U_(t,n,i,i.destroy),(n[zn]??=new Vm).queries.push(new Lm(i))-1}function vy(t,n,e){let i=Pe();return i.firstCreatePass&&(Cy(i,new Fc(t,n,e),-1),(n&2)===2&&(i.staticViewQueries=!0)),by(i,ne(),n)}function yy(t,n,e,i){let r=Pe();if(r.firstCreatePass){let o=nt();Cy(r,new Fc(n,e,i),o.index),$I(r,t),(e&2)===2&&(r.staticContentQueries=!0)}return by(r,ne(),e)}function zI(t){return t.split(",").map(n=>n.trim())}function Cy(t,n,e){t.queries===null&&(t.queries=new Bm),t.queries.track(new jm(n,e))}function $I(t,n){let e=t.contentQueries||(t.contentQueries=[]),i=e.length?e[e.length-1]:-1;n!==i&&e.push(t.queries.length-1,n)}function kp(t,n){return t.queries.getByIndex(n)}function Dy(t,n){let e=t[ee],i=kp(e,n);return i.crossesNgTemplate?Hm(e,t,n,[]):_y(e,t,i,n)}function xy(t,n,e){let i,r=va(()=>{i._dirtyCounter();let o=WI(i,t);if(n&&o===void 0)throw new X(-951,!1);return o});return i=r[Je],i._dirtyCounter=C(0),i._flatValue=void 0,r}function Tp(t){return xy(!0,!1,t)}function Ap(t){return xy(!0,!0,t)}function wy(t,n){let e=t[Je];e._lView=ne(),e._queryIndex=n,e._queryList=Sp(e._lView,n),e._queryList.onDirty(()=>e._dirtyCounter.update(i=>i+1))}function WI(t,n){let e=t._lView,i=t._queryIndex;if(e===void 0||i===void 0||e[ie]&4)return n?void 0:vt;let r=Sp(e,i),o=Dy(e,i);return r.reset(o,cv),n?r.first:r._changesDetected||t._flatValue===void 0?t._flatValue=r.toArray():t._flatValue}var Fi=class{};var Qa=class extends Fi{injector;componentFactoryResolver=new Fm(this);instance=null;constructor(n){super();let e=new br([...n.providers,{provide:Fi,useValue:this},{provide:Xc,useValue:this.componentFactoryResolver}],n.parent||ho(),n.debugName,new Set(["environment"]));this.injector=e,n.runEnvironmentInitializers&&e.resolveInjectorInitializers()}destroy(){this.injector.destroy()}onDestroy(n){this.injector.onDestroy(n)}};function Ey(t,n,e=null){return new Qa({providers:t,parent:n,debugName:e,runEnvironmentInitializers:!0}).injector}var GI=(()=>{class t{_injector;cachedInjectors=new Map;constructor(e){this._injector=e}getOrCreateStandaloneInjector(e){if(!e.standalone)return null;if(!this.cachedInjectors.has(e)){let i=Mf(!1,e.type),r=i.length>0?Ey([i],this._injector,""):null;this.cachedInjectors.set(e,r)}return this.cachedInjectors.get(e)}ngOnDestroy(){try{for(let e of this.cachedInjectors.values())e!==null&&e.destroy()}finally{this.cachedInjectors.clear()}}static \u0275prov=D({token:t,providedIn:"environment",factory:()=>new t(H(Ye))})}return t})();function S(t){return Ja(()=>{let n=My(t),e=le(I({},n),{decls:t.decls,vars:t.vars,template:t.template,consts:t.consts||null,ngContentSelectors:t.ngContentSelectors,onPush:t.changeDetection===tp.OnPush,directiveDefs:null,pipeDefs:null,dependencies:n.standalone&&t.dependencies||null,getStandaloneInjector:n.standalone?r=>r.get(GI).getOrCreateStandaloneInjector(e):null,getExternalStyles:null,signals:t.signals??!1,data:t.data||{},encapsulation:t.encapsulation||xn.Emulated,styles:t.styles||vt,_:null,schemas:t.schemas||null,tView:null,id:""});n.standalone&&Lr("NgStandalone"),Iy(e);let i=t.dependencies;return e.directiveDefs=Vb(i,YI),e.pipeDefs=Vb(i,D_),e.id=KI(e),e})}function YI(t){return Si(t)||ec(t)}function Y(t){return Ja(()=>({type:t.type,bootstrap:t.bootstrap||vt,declarations:t.declarations||vt,imports:t.imports||vt,exports:t.exports||vt,transitiveCompileScopes:null,schemas:t.schemas||null,id:t.id||null}))}function qI(t,n){if(t==null)return hn;let e={};for(let i in t)if(t.hasOwnProperty(i)){let r=t[i],o,a,s,l;Array.isArray(r)?(s=r[0],o=r[1],a=r[2]??o,l=r[3]||null):(o=r,a=r,s=$c.None,l=null),e[o]=[i,s,l],n[o]=a}return e}function ZI(t){if(t==null)return hn;let n={};for(let e in t)t.hasOwnProperty(e)&&(n[t[e]]=e);return n}function $(t){return Ja(()=>{let n=My(t);return Iy(n),n})}function Jc(t){return{type:t.type,name:t.name,factory:null,pure:t.pure!==!1,standalone:t.standalone??!0,onDestroy:t.type.prototype.ngOnDestroy||null}}function My(t){let n={};return{type:t.type,providersResolver:null,viewProvidersResolver:null,factory:null,hostBindings:t.hostBindings||null,hostVars:t.hostVars||0,hostAttrs:t.hostAttrs||null,contentQueries:t.contentQueries||null,declaredInputs:n,inputConfig:t.inputs||hn,exportAs:t.exportAs||null,standalone:t.standalone??!0,signals:t.signals===!0,selectors:t.selectors||vt,viewQuery:t.viewQuery||null,features:t.features||null,setInput:null,resolveHostDirectives:null,hostDirectives:null,controlDef:null,inputs:qI(t.inputs,n),outputs:ZI(t.outputs),debugInfo:null}}function Iy(t){t.features?.forEach(n=>n(t))}function Vb(t,n){return t?()=>{let e=typeof t=="function"?t():t,i=[];for(let r of e){let o=n(r);o!==null&&i.push(o)}return i}:null}function KI(t){let n=0,e=typeof t.consts=="function"?"":t.consts,i=[t.selectors,t.ngContentSelectors,t.hostVars,t.hostAttrs,e,t.vars,t.decls,t.encapsulation,t.standalone,t.signals,t.exportAs,JSON.stringify(t.inputs),JSON.stringify(t.outputs),Object.getOwnPropertyNames(t.type.prototype),!!t.contentQueries,!!t.viewQuery];for(let o of i.join("|"))n=Math.imul(31,n)+o.charCodeAt(0)<<0;return n+=2147483648,"c"+n}function Rp(t){let n=e=>{let i=Array.isArray(t);e.hostDirectives===null?(e.resolveHostDirectives=QI,e.hostDirectives=i?t.map(Um):[t]):i?e.hostDirectives.unshift(...t.map(Um)):e.hostDirectives.unshift(t)};return n.ngInherit=!0,n}function QI(t){let n=[],e=!1,i=null,r=null;for(let o=0;o<t.length;o++){let a=t[o];if(a.hostDirectives!==null){let s=n.length;i??=new Map,r??=new Map,Sy(a,n,i),r.set(a,[s,n.length-1])}o===0&&vn(a)&&(e=!0,n.push(a))}for(let o=e?1:0;o<t.length;o++)n.push(t[o]);return[n,i,r]}function Sy(t,n,e){if(t.hostDirectives!==null)for(let i of t.hostDirectives)if(typeof i=="function"){let r=i();for(let o of r)Bb(Um(o),n,e)}else Bb(i,n,e)}function Bb(t,n,e){let i=ec(t.directive);XI(i.declaredInputs,t.inputs),Sy(i,n,e),e.set(i,t),n.push(i)}function Um(t){return typeof t=="function"?{directive:et(t),inputs:hn,outputs:hn}:{directive:et(t.directive),inputs:jb(t.inputs),outputs:jb(t.outputs)}}function jb(t){if(t===void 0||t.length===0)return hn;let n={};for(let e=0;e<t.length;e+=2)n[t[e]]=t[e+1];return n}function XI(t,n){for(let e in n)if(n.hasOwnProperty(e)){let i=n[e],r=t[e];t[i]=r}}function JI(t){return Object.getPrototypeOf(t.prototype).constructor}function Ce(t){let n=JI(t.type),e=!0,i=[t];for(;n;){let r;if(vn(t))r=n.\u0275cmp||n.\u0275dir;else{if(n.\u0275cmp)throw new X(903,!1);r=n.\u0275dir}if(r){if(e){i.push(r);let a=t;a.inputs=lm(t.inputs),a.declaredInputs=lm(t.declaredInputs),a.outputs=lm(t.outputs);let s=r.hostBindings;s&&rS(t,s);let l=r.viewQuery,d=r.contentQueries;if(l&&nS(t,l),d&&iS(t,d),eS(t,r),C_(t.outputs,r.outputs),vn(r)&&r.data.animation){let u=t.data;u.animation=(u.animation||[]).concat(r.data.animation)}}let o=r.features;if(o)for(let a=0;a<o.length;a++){let s=o[a];s&&s.ngInherit&&s(t),s===Ce&&(e=!1)}}n=Object.getPrototypeOf(n)}tS(i)}function eS(t,n){for(let e in n.inputs){if(!n.inputs.hasOwnProperty(e)||t.inputs.hasOwnProperty(e))continue;let i=n.inputs[e];i!==void 0&&(t.inputs[e]=i,t.declaredInputs[e]=n.declaredInputs[e])}}function tS(t){let n=0,e=null;for(let i=t.length-1;i>=0;i--){let r=t[i];r.hostVars=n+=r.hostVars,r.hostAttrs=Eo(r.hostAttrs,e=Eo(e,r.hostAttrs))}}function lm(t){return t===hn?{}:t===vt?[]:t}function nS(t,n){let e=t.viewQuery;e?t.viewQuery=(i,r)=>{n(i,r),e(i,r)}:t.viewQuery=n}function iS(t,n){let e=t.contentQueries;e?t.contentQueries=(i,r,o)=>{n(i,r,o),e(i,r,o)}:t.contentQueries=n}function rS(t,n){let e=t.hostBindings;e?t.hostBindings=(i,r)=>{n(i,r),e(i,r)}:t.hostBindings=n}function ky(t,n,e,i,r,o,a,s){if(e.firstCreatePass){t.mergedAttrs=Eo(t.mergedAttrs,t.attrs);let u=t.tView=up(2,t,r,o,a,e.directiveRegistry,e.pipeRegistry,null,e.schemas,e.consts,null);e.queries!==null&&(e.queries.template(e,t),u.queries=e.queries.embeddedTView(t))}s&&(t.flags|=s),Co(t,!1);let l=aS(e,n,t,i);hc()&&bp(e,n,l,t),Mo(l,n);let d=iy(l,n,l,t);n[i+Be]=d,mp(n,d),LI(d,t,n)}function oS(t,n,e,i,r,o,a,s,l,d,u){let m=e+Be,_;return n.firstCreatePass?(_=Ro(n,m,4,a||null,s||null),cc()&&dy(n,t,_,Ut(n.consts,d),yp),Qb(n,_)):_=n.data[m],ky(_,t,n,e,i,r,o,l),vo(_)&&Zc(n,t,_),d!=null&&rs(t,_,u),_}function ko(t,n,e,i,r,o,a,s,l,d,u){let m=e+Be,_;if(n.firstCreatePass){if(_=Ro(n,m,4,a||null,s||null),d!=null){let g=Ut(n.consts,d);_.localNames=[];for(let x=0;x<g.length;x+=2)_.localNames.push(g[x],-1)}}else _=n.data[m];return ky(_,t,n,e,i,r,o,l),d!=null&&rs(t,_,u),_}function rt(t,n,e,i,r,o,a,s){let l=ne(),d=Pe(),u=Ut(d.consts,o);return oS(l,d,t,n,e,i,r,u,void 0,a,s),rt}function ls(t,n,e,i,r,o,a,s){let l=ne(),d=Pe(),u=Ut(d.consts,o);return ko(l,d,t,n,e,i,r,u,void 0,a,s),ls}var aS=sS;function sS(t,n,e,i){return Ha(!0),n[Te].createComment("")}function Yn(t){return typeof t=="function"&&t[Je]!==void 0}function Op(t){return Yn(t)&&typeof t.set=="function"}var Np=new y("");function Oo(t){return!!t&&typeof t.then=="function"}function Fp(t){return!!t&&typeof t.subscribe=="function"}var Ty=new y("");var Pp=(()=>{class t{resolve;reject;initialized=!1;done=!1;donePromise=new Promise((e,i)=>{this.resolve=e,this.reject=i});appInits=c(Ty,{optional:!0})??[];injector=c(W);constructor(){}runInitializers(){if(this.initialized)return;let e=[];for(let r of this.appInits){let o=go(this.injector,r);if(Oo(o))e.push(o);else if(Fp(o)){let a=new Promise((s,l)=>{o.subscribe({complete:s,error:l})});e.push(a)}}let i=()=>{this.done=!0,this.resolve()};Promise.all(e).then(()=>{i()}).catch(r=>{this.reject(r)}),e.length===0&&i(),this.initialized=!0}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),Ay=new y("");function Ry(){Vu(()=>{let t="";throw new X(600,t)})}function Oy(t){return t.isBoundToModule}var lS=10;var tn=(()=>{class t{_runningTick=!1;_destroyed=!1;_destroyListeners=[];_views=[];internalErrorHandler=c(ri);afterRenderManager=c(Gc);zonelessEnabled=c(Ua);rootEffectScheduler=c(gc);dirtyFlags=0;tracingSnapshot=null;allTestViews=new Set;autoDetectTestViews=new Set;includeAllTestViews=!1;afterTick=new M;get allViews(){return[...(this.includeAllTestViews?this.allTestViews:this.autoDetectTestViews).keys(),...this._views]}get destroyed(){return this._destroyed}componentTypes=[];components=[];internalPendingTask=c(Tr);get isStable(){return this.internalPendingTask.hasPendingTasksObservable.pipe(xe(e=>!e))}constructor(){c(En,{optional:!0})}whenStable(){let e;return new Promise(i=>{e=this.isStable.subscribe({next:r=>{r&&i()}})}).finally(()=>{e.unsubscribe()})}_injector=c(Ye);_rendererFactory=null;get injector(){return this._injector}bootstrap(e,i){return this.bootstrapImpl(e,i)}bootstrapImpl(e,i,r=W.NULL){return this._injector.get(j).run(()=>{we(ge.BootstrapComponentStart);let a=e instanceof Qc;if(!this._injector.get(Pp).done){let x="";throw new X(405,x)}let l;a?l=e:l=this._injector.get(Xc).resolveComponentFactory(e),this.componentTypes.push(l.componentType);let d=Oy(l)?void 0:this._injector.get(Fi),u=i||l.selector,m=l.create(r,[],u,d),_=m.location.nativeElement,g=m.injector.get(Np,null);return g?.registerApplication(_),m.onDestroy(()=>{this.detachView(m.hostView),Ga(this.components,m),g?.unregisterApplication(_)}),this._loadComponent(m),we(ge.BootstrapComponentEnd,m),m})}tick(){this.zonelessEnabled||(this.dirtyFlags|=1),this._tick()}_tick(){we(ge.ChangeDetectionStart),this.tracingSnapshot!==null?this.tracingSnapshot.run(Wc.CHANGE_DETECTION,this.tickImpl):this.tickImpl()}tickImpl=()=>{if(this._runningTick)throw we(ge.ChangeDetectionEnd),new X(101,!1);let e=J(null);try{this._runningTick=!0,this.synchronize()}finally{this._runningTick=!1,this.tracingSnapshot?.dispose(),this.tracingSnapshot=null,J(e),this.afterTick.next(),we(ge.ChangeDetectionEnd)}};synchronize(){this._rendererFactory===null&&!this._injector.destroyed&&(this._rendererFactory=this._injector.get(Qe,null,{optional:!0}));let e=0;for(;this.dirtyFlags!==0&&e++<lS;){we(ge.ChangeDetectionSyncStart);try{this.synchronizeOnce()}finally{we(ge.ChangeDetectionSyncEnd)}}}synchronizeOnce(){this.dirtyFlags&16&&(this.dirtyFlags&=-17,this.rootEffectScheduler.flush());let e=!1;if(this.dirtyFlags&7){let i=!!(this.dirtyFlags&1);this.dirtyFlags&=-8,this.dirtyFlags|=8;for(let{_lView:r}of this.allViews){if(!i&&!Va(r))continue;let o=i&&!this.zonelessEnabled?0:1;Jv(r,o),e=!0}if(this.dirtyFlags&=-5,this.syncDirtyFlagsWithViews(),this.dirtyFlags&23)return}e||(this._rendererFactory?.begin?.(),this._rendererFactory?.end?.()),this.dirtyFlags&8&&(this.dirtyFlags&=-9,this.afterRenderManager.execute()),this.syncDirtyFlagsWithViews()}syncDirtyFlagsWithViews(){if(this.allViews.some(({_lView:e})=>Va(e))){this.dirtyFlags|=2;return}else this.dirtyFlags&=-8}attachView(e){let i=e;this._views.push(i),i.attachToAppRef(this)}detachView(e){let i=e;Ga(this._views,i),i.detachFromAppRef()}_loadComponent(e){this.attachView(e.hostView);try{this.tick()}catch(r){this.internalErrorHandler(r)}this.components.push(e),this._injector.get(Ay,[]).forEach(r=>r(e))}ngOnDestroy(){if(!this._destroyed)try{this._destroyListeners.forEach(e=>e()),this._views.slice().forEach(e=>e.destroy())}finally{this._destroyed=!0,this._views=[],this._destroyListeners=[]}}onDestroy(e){return this._destroyListeners.push(e),()=>Ga(this._destroyListeners,e)}destroy(){if(this._destroyed)throw new X(406,!1);let e=this._injector;e.destroy&&!e.destroyed&&e.destroy()}get viewCount(){return this._views.length}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function Ga(t,n){let e=t.indexOf(n);e>-1&&t.splice(e,1)}function N(t,n,e,i){let r=ne(),o=Ri();if(en(r,o,n)){let a=Pe(),s=ja();PM(s,r,t,n,e,i)}return N}var zm=class{destroy(n){}updateValue(n,e){}swap(n,e){let i=Math.min(n,e),r=Math.max(n,e),o=this.detach(r);if(r-i>1){let a=this.detach(i);this.attach(i,o),this.attach(r,a)}else this.attach(i,o)}move(n,e){this.attach(e,this.detach(n))}};function cm(t,n,e,i,r){return t===e&&Object.is(n,i)?1:Object.is(r(t,n),r(e,i))?-1:0}function cS(t,n,e,i){let r,o,a=0,s=t.length-1,l=void 0;if(Array.isArray(n)){J(i);let d=n.length-1;for(J(null);a<=s&&a<=d;){let u=t.at(a),m=n[a],_=cm(a,u,a,m,e);if(_!==0){_<0&&t.updateValue(a,m),a++;continue}let g=t.at(s),x=n[d],F=cm(s,g,d,x,e);if(F!==0){F<0&&t.updateValue(s,x),s--,d--;continue}let z=e(a,u),Q=e(s,g),Ve=e(a,m);if(Object.is(Ve,Q)){let Bt=e(d,x);Object.is(Bt,z)?(t.swap(a,s),t.updateValue(s,x),d--,s--):t.move(s,a),t.updateValue(a,m),a++;continue}if(r??=new Pc,o??=Ub(t,a,s,e),$m(t,r,a,Ve))t.updateValue(a,m),a++,s++;else if(o.has(Ve))r.set(z,t.detach(a)),s--;else{let Bt=t.create(a,n[a]);t.attach(a,Bt),a++,s++}}for(;a<=d;)Hb(t,r,e,a,n[a]),a++}else if(n!=null){J(i);let d=n[Symbol.iterator]();J(null);let u=d.next();for(;!u.done&&a<=s;){let m=t.at(a),_=u.value,g=cm(a,m,a,_,e);if(g!==0)g<0&&t.updateValue(a,_),a++,u=d.next();else{r??=new Pc,o??=Ub(t,a,s,e);let x=e(a,_);if($m(t,r,a,x))t.updateValue(a,_),a++,s++,u=d.next();else if(!o.has(x))t.attach(a,t.create(a,_)),a++,s++,u=d.next();else{let F=e(a,m);r.set(F,t.detach(a)),s--}}}for(;!u.done;)Hb(t,r,e,t.length,u.value),u=d.next()}for(;a<=s;)t.destroy(t.detach(s--));r?.forEach(d=>{t.destroy(d)})}function $m(t,n,e,i){return n!==void 0&&n.has(i)?(t.attach(e,n.get(i)),n.delete(i),!0):!1}function Hb(t,n,e,i,r){if($m(t,n,i,e(i,r)))t.updateValue(i,r);else{let o=t.create(i,r);t.attach(i,o)}}function Ub(t,n,e,i){let r=new Set;for(let o=n;o<=e;o++)r.add(i(o,t.at(o)));return r}var Pc=class{kvMap=new Map;_vMap=void 0;has(n){return this.kvMap.has(n)}delete(n){if(!this.has(n))return!1;let e=this.kvMap.get(n);return this._vMap!==void 0&&this._vMap.has(e)?(this.kvMap.set(n,this._vMap.get(e)),this._vMap.delete(e)):this.kvMap.delete(n),!0}get(n){return this.kvMap.get(n)}set(n,e){if(this.kvMap.has(n)){let i=this.kvMap.get(n);this._vMap===void 0&&(this._vMap=new Map);let r=this._vMap;for(;r.has(i);)i=r.get(i);r.set(i,e)}else this.kvMap.set(n,e)}forEach(n){for(let[e,i]of this.kvMap)if(n(i,e),this._vMap!==void 0){let r=this._vMap;for(;r.has(i);)i=r.get(i),n(i,e)}}};function k(t,n,e,i,r,o,a,s){Lr("NgControlFlow");let l=ne(),d=Pe(),u=Ut(d.consts,o);return ko(l,d,t,n,e,i,r,u,256,a,s),Lp}function Lp(t,n,e,i,r,o,a,s){Lr("NgControlFlow");let l=ne(),d=Pe(),u=Ut(d.consts,o);return ko(l,d,t,n,e,i,r,u,512,a,s),Lp}function T(t,n){Lr("NgControlFlow");let e=ne(),i=Ri(),r=e[i]!==Pt?e[i]:-1,o=r!==-1?Lc(e,Be+r):void 0,a=0;if(en(e,i,t)){let s=J(null);try{if(o!==void 0&&oy(o,a),t!==-1){let l=Be+t,d=Lc(e,l),u=qm(e[ee],l),m=sy(d,u,e),_=os(e,u,n,{dehydratedView:m});as(d,_,a,Io(u,m))}}finally{J(s)}}else if(o!==void 0){let s=ry(o,a);s!==void 0&&(s[qe]=n)}}var Wm=class{lContainer;$implicit;$index;constructor(n,e,i){this.lContainer=n,this.$implicit=e,this.$index=i}get $count(){return this.lContainer.length-$e}};function Vp(t){return t}function Bp(t,n){return n}var Gm=class{hasEmptyBlock;trackByFn;liveCollection;constructor(n,e,i){this.hasEmptyBlock=n,this.trackByFn=e,this.liveCollection=i}};function ot(t,n,e,i,r,o,a,s,l,d,u,m,_){Lr("NgControlFlow");let g=ne(),x=Pe(),F=l!==void 0,z=ne(),Q=s?a.bind(z[At][qe]):a,Ve=new Gm(F,Q);z[Be+t]=Ve,ko(g,x,t+1,n,e,i,r,Ut(x.consts,o),256),F&&ko(g,x,t+2,l,d,u,m,Ut(x.consts,_),512)}var Ym=class extends zm{lContainer;hostLView;templateTNode;operationsCounter=void 0;needsIndexUpdate=!1;constructor(n,e,i){super(),this.lContainer=n,this.hostLView=e,this.templateTNode=i}get length(){return this.lContainer.length-$e}at(n){return this.getLView(n)[qe].$implicit}attach(n,e){let i=e[xr];this.needsIndexUpdate||=n!==this.length,as(this.lContainer,e,n,Io(this.templateTNode,i)),dS(this.lContainer,n)}detach(n){return this.needsIndexUpdate||=n!==this.length-1,uS(this.lContainer,n),fS(this.lContainer,n)}create(n,e){let i=Rc(this.lContainer,this.templateTNode.tView.ssrId);return os(this.hostLView,this.templateTNode,new Wm(this.lContainer,e,n),{dehydratedView:i})}destroy(n){Yc(n[ee],n)}updateValue(n,e){this.getLView(n)[qe].$implicit=e}reset(){this.needsIndexUpdate=!1}updateIndexes(){if(this.needsIndexUpdate)for(let n=0;n<this.length;n++)this.getLView(n)[qe].$index=n}getLView(n){return mS(this.lContainer,n)}};function at(t){let n=J(null),e=$n();try{let i=ne(),r=i[ee],o=i[e],a=e+1,s=Lc(i,a);if(o.liveCollection===void 0){let d=qm(r,a);o.liveCollection=new Ym(s,i,d)}else o.liveCollection.reset();let l=o.liveCollection;if(cS(l,t,o.trackByFn,n),l.updateIndexes(),o.hasEmptyBlock){let d=Ri(),u=l.length===0;if(en(i,d,u)){let m=e+2,_=Lc(i,m);if(u){let g=qm(r,m),x=sy(_,g,i),F=os(i,g,void 0,{dehydratedView:x});as(_,F,0,Io(g,x))}else r.firstUpdatePass&&aI(_),oy(_,0)}}}finally{J(n)}}function Lc(t,n){return t[n]}function dS(t,n){if(t.length<=$e)return;let e=$e+n,i=t[e],r=i?i[Ti]:void 0;if(i&&r&&r.detachedLeaveAnimationFns&&r.detachedLeaveAnimationFns.length>0){let o=i[Jn];pM(o,r),Or.delete(i[ei]),r.detachedLeaveAnimationFns=void 0}}function uS(t,n){if(t.length<=$e)return;let e=$e+n,i=t[e],r=i?i[Ti]:void 0;r&&r.leave&&r.leave.size>0&&(r.detachedLeaveAnimationFns=[])}function fS(t,n){return Ka(t,n)}function mS(t,n){return ry(t,n)}function qm(t,n){return ac(t,n)}function E(t,n,e){let i=ne(),r=Ri();if(en(i,r,n)){let o=Pe(),a=ja();Gv(a,i,t,n,i[Te],e)}return E}function Zm(t,n,e,i,r){xp(n,t,e,r?"class":"style",i)}function f(t,n,e,i){let r=ne(),o=r[ee],a=t+Be,s=o.firstCreatePass?Mp(a,r,2,n,yp,cc(),e,i):o.data[a];if(ni(s)){let l=r[_n].tracingService;if(l&&l.componentCreate){let d=o.data[s.directiveStart+s.componentOffset];return l.componentCreate(py(d),()=>(zb(t,n,r,s,i),f))}}return zb(t,n,r,s,i),f}function zb(t,n,e,i,r){if(Cp(i,e,t,n,Ny),vo(i)){let o=e[ee];Zc(o,e,i),ip(o,i,e)}r!=null&&rs(e,i)}function p(){let t=Pe(),n=nt(),e=Dp(n);return t.firstCreatePass&&Ip(t,e),$f(e)&&Wf(),Uf(),e.classesWithoutHost!=null&&Jw(e)&&Zm(t,e,ne(),e.classesWithoutHost,!0),e.stylesWithoutHost!=null&&eE(e)&&Zm(t,e,ne(),e.stylesWithoutHost,!1),p}function L(t,n,e,i){return f(t,n,e,i),p(),L}function Le(t,n,e,i){let r=ne(),o=r[ee],a=t+Be,s=o.firstCreatePass?yI(a,o,2,n,e,i):o.data[a];return Cp(s,r,t,n,Ny),i!=null&&rs(r,s),Le}function He(){let t=nt(),n=Dp(t);return $f(n)&&Wf(),Uf(),He}function Et(t,n,e,i){return Le(t,n,e,i),He(),Et}var Ny=(t,n,e,i,r)=>(Ha(!0),Sv(n[Te],i,rb()));function jp(t,n,e){let i=ne(),r=i[ee],o=t+Be,a=r.firstCreatePass?Mp(o,i,8,"ng-container",yp,cc(),n,e):r.data[o];if(Cp(a,i,t,"ng-container",pS),vo(a)){let s=i[ee];Zc(s,i,a),ip(s,a,i)}return e!=null&&rs(i,a),jp}function Hp(){let t=Pe(),n=nt(),e=Dp(n);return t.firstCreatePass&&Ip(t,e),Hp}function No(t,n,e){return jp(t,n,e),Hp(),No}var pS=(t,n,e,i,r)=>(Ha(!0),WE(n[Te],""));function se(){return ne()}function Ze(t,n,e){let i=ne(),r=Ri();if(en(i,r,n)){let o=Pe(),a=ja();Yv(a,i,t,n,i[Te],e)}return Ze}var cs="en-US";var hS=cs;function Fy(t){typeof t=="string"&&(hS=t.toLowerCase().replace(/_/g,"-"))}function w(t,n,e){let i=ne(),r=Pe(),o=nt();return Py(r,i,i[Te],o,t,n,e),w}function Li(t,n,e){let i=ne(),r=Pe(),o=nt();return(o.type&3||e)&&fy(o,r,i,e,i[Te],t,n,Ec(o,i,n)),Li}function Py(t,n,e,i,r,o,a){let s=!0,l=null;if((i.type&3||a)&&(l??=Ec(i,n,o),fy(i,t,n,a,e,r,o,l)&&(s=!1)),s){let d=i.outputs?.[r],u=i.hostDirectiveOutputs?.[r];if(u&&u.length)for(let m=0;m<u.length;m+=2){let _=u[m],g=u[m+1];l??=Ec(i,n,o),Fb(i,n,_,g,r,l)}if(d&&d.length)for(let m of d)l??=Ec(i,n,o),Fb(i,n,m,r,r,l)}}function b(t=1){return ib(t)}function gS(t,n){let e=null,i=JE(t);for(let r=0;r<n.length;r++){let o=n[r];if(o==="*"){e=r;continue}if(i===null?Nv(t,o,!0):nM(i,o))return r}return e}function Ae(t){let n=ne()[At][Tt];if(!n.projection){let e=t?t.length:1,i=n.projection=S_(e,null),r=i.slice(),o=n.child;for(;o!==null;){if(o.type!==128){let a=t?gS(o,t):0;a!==null&&(r[a]?r[a].projectionNext=o:i[a]=o,r[a]=o)}o=o.next}}}function oe(t,n=0,e,i,r,o){let a=ne(),s=Pe(),l=i?t+1:null;l!==null&&ko(a,s,l,i,r,o,null,e);let d=Ro(s,Be+t,16,null,e||null);d.projection===null&&(d.projection=n),qf();let m=!a[xr]||zf();a[At][Tt].projection[d.projection]===null&&l!==null?_S(a,s,l):m&&!jc(d)&&EM(s,a,d)}function _S(t,n,e){let i=Be+e,r=n.data[i],o=t[i],a=Rc(o,r.tView.ssrId),s=os(t,r,void 0,{dehydratedView:a});as(o,s,0,Io(r,a))}function nn(t,n,e,i){return yy(t,n,e,i),nn}function _e(t,n,e){return vy(t,n,e),_e}function q(t){let n=ne(),e=Pe(),i=fc();Ba(i+1);let r=kp(e,i);if(t.dirty&&V_(n)===((r.metadata.flags&2)===2)){if(r.matches===null)t.reset([]);else{let o=Dy(n,i);t.reset(o,cv),t.notifyOnChanges()}return!0}return!1}function Z(){return Sp(ne(),fc())}function ed(t,n,e,i,r){return wy(n,yy(t,e,i,r)),ed}function Vi(t,n,e,i){return wy(t,vy(n,e,i)),Vi}function Bi(t=1){Ba(fc()+t)}function Mt(t){let n=G_();return Ff(n,Be+t)}function yc(t,n){return t<<17|n<<2}function Nr(t){return t>>17&32767}function bS(t){return(t&2)==2}function vS(t,n){return t&131071|n<<17}function Km(t){return t|2}function To(t){return(t&131068)>>2}function dm(t,n){return t&-131069|n<<2}function yS(t){return(t&1)===1}function Qm(t){return t|1}function CS(t,n,e,i,r,o){let a=o?n.classBindings:n.styleBindings,s=Nr(a),l=To(a);t[i]=e;let d=!1,u;if(Array.isArray(e)){let m=e;u=m[1],(u===null||po(m,u)>0)&&(d=!0)}else u=e;if(r)if(l!==0){let _=Nr(t[s+1]);t[i+1]=yc(_,s),_!==0&&(t[_+1]=dm(t[_+1],i)),t[s+1]=vS(t[s+1],i)}else t[i+1]=yc(s,0),s!==0&&(t[s+1]=dm(t[s+1],i)),s=i;else t[i+1]=yc(l,0),s===0?s=i:t[l+1]=dm(t[l+1],i),l=i;d&&(t[i+1]=Km(t[i+1])),$b(t,u,i,!0),$b(t,u,i,!1),DS(n,u,t,i,o),a=yc(s,l),o?n.classBindings=a:n.styleBindings=a}function DS(t,n,e,i,r){let o=r?t.residualClasses:t.residualStyles;o!=null&&typeof n=="string"&&po(o,n)>=0&&(e[i+1]=Qm(e[i+1]))}function $b(t,n,e,i){let r=t[e+1],o=n===null,a=i?Nr(r):To(r),s=!1;for(;a!==0&&(s===!1||o);){let l=t[a],d=t[a+1];xS(l,n)&&(s=!0,t[a+1]=i?Qm(d):Km(d)),a=i?Nr(d):To(d)}s&&(t[e+1]=i?Km(r):Qm(r))}function xS(t,n){return t===null||n==null||(Array.isArray(t)?t[1]:t)===n?!0:Array.isArray(t)&&typeof n=="string"?po(t,n)>=0:!1}var Dn={textEnd:0,key:0,keyEnd:0,value:0,valueEnd:0};function wS(t){return t.substring(Dn.key,Dn.keyEnd)}function ES(t){return MS(t),Ly(t,Vy(t,0,Dn.textEnd))}function Ly(t,n){let e=Dn.textEnd;return e===n?-1:(n=Dn.keyEnd=IS(t,Dn.key=n,e),Vy(t,n,e))}function MS(t){Dn.key=0,Dn.keyEnd=0,Dn.value=0,Dn.valueEnd=0,Dn.textEnd=t.length}function Vy(t,n,e){for(;n<e&&t.charCodeAt(n)<=32;)n++;return n}function IS(t,n,e){for(;n<e&&t.charCodeAt(n)>32;)n++;return n}function mt(t,n,e){return By(t,n,e,!1),mt}function R(t,n){return By(t,n,null,!0),R}function st(t){kS(FS,SS,t,!0)}function SS(t,n){for(let e=ES(n);e>=0;e=Ly(n,e))ic(t,wS(n),!0)}function By(t,n,e,i){let r=ne(),o=Pe(),a=dc(2);if(o.firstUpdatePass&&Hy(o,t,a,i),n!==Pt&&en(r,a,n)){let s=o.data[$n()];Uy(o,s,r,r[Te],t,r[a+1]=LS(n,e),i,a)}}function kS(t,n,e,i){let r=Pe(),o=dc(2);r.firstUpdatePass&&Hy(r,null,o,i);let a=ne();if(e!==Pt&&en(a,o,e)){let s=r.data[$n()];if(zy(s,i)&&!jy(r,o)){let l=i?s.classesWithoutHost:s.stylesWithoutHost;l!==null&&(e=Ql(l,e||"")),Zm(r,s,a,e,i)}else PS(r,s,a,a[Te],a[o+1],a[o+1]=NS(t,n,e),i,o)}}function jy(t,n){return n>=t.expandoStartIndex}function Hy(t,n,e,i){let r=t.data;if(r[e+1]===null){let o=r[$n()],a=jy(t,e);zy(o,i)&&n===null&&!a&&(n=!1),n=TS(r,o,n,i),CS(r,o,n,e,a,i)}}function TS(t,n,e,i){let r=J_(t),o=i?n.residualClasses:n.residualStyles;if(r===null)(i?n.classBindings:n.styleBindings)===0&&(e=um(null,t,n,e,i),e=Xa(e,n.attrs,i),o=null);else{let a=n.directiveStylingLast;if(a===-1||t[a]!==r)if(e=um(r,t,n,e,i),o===null){let l=AS(t,n,i);l!==void 0&&Array.isArray(l)&&(l=um(null,t,n,l[1],i),l=Xa(l,n.attrs,i),RS(t,n,i,l))}else o=OS(t,n,i)}return o!==void 0&&(i?n.residualClasses=o:n.residualStyles=o),e}function AS(t,n,e){let i=e?n.classBindings:n.styleBindings;if(To(i)!==0)return t[Nr(i)]}function RS(t,n,e,i){let r=e?n.classBindings:n.styleBindings;t[Nr(r)]=i}function OS(t,n,e){let i,r=n.directiveEnd;for(let o=1+n.directiveStylingLast;o<r;o++){let a=t[o].hostAttrs;i=Xa(i,a,e)}return Xa(i,n.attrs,e)}function um(t,n,e,i,r){let o=null,a=e.directiveEnd,s=e.directiveStylingLast;for(s===-1?s=e.directiveStart:s++;s<a&&(o=n[s],i=Xa(i,o.hostAttrs,r),o!==t);)s++;return t!==null&&(e.directiveStylingLast=s),i}function Xa(t,n,e){let i=e?1:2,r=-1;if(n!==null)for(let o=0;o<n.length;o++){let a=n[o];typeof a=="number"?r=a:r===i&&(Array.isArray(t)||(t=t===void 0?[]:["",t]),ic(t,a,e?!0:n[++o]))}return t===void 0?null:t}function NS(t,n,e){if(e==null||e==="")return vt;let i=[],r=wn(e);if(Array.isArray(r))for(let o=0;o<r.length;o++)t(i,r[o],!0);else if(r instanceof Set)for(let o of r)t(i,o,!0);else if(typeof r=="object")for(let o in r)r.hasOwnProperty(o)&&t(i,o,r[o]);else typeof r=="string"&&n(i,r);return i}function FS(t,n,e){let i=String(n);i!==""&&!i.includes(" ")&&ic(t,i,e)}function PS(t,n,e,i,r,o,a,s){r===Pt&&(r=vt);let l=0,d=0,u=0<r.length?r[0]:null,m=0<o.length?o[0]:null;for(;u!==null||m!==null;){let _=l<r.length?r[l+1]:void 0,g=d<o.length?o[d+1]:void 0,x=null,F;u===m?(l+=2,d+=2,_!==g&&(x=m,F=g)):m===null||u!==null&&u<m?(l+=2,x=u):(d+=2,x=m,F=g),x!==null&&Uy(t,n,e,i,x,F,a,s),u=l<r.length?r[l]:null,m=d<o.length?o[d]:null}}function Uy(t,n,e,i,r,o,a,s){if(!(n.type&3))return;let l=t.data,d=l[s+1],u=yS(d)?Wb(l,n,e,r,To(d),a):void 0;if(!Vc(u)){Vc(o)||bS(d)&&(o=Wb(l,null,e,r,s,a));let m=Nf($n(),e);IM(i,a,m,r,o)}}function Wb(t,n,e,i,r,o){let a=n===null,s;for(;r>0;){let l=t[r],d=Array.isArray(l),u=d?l[1]:l,m=u===null,_=e[r+1];_===Pt&&(_=m?vt:void 0);let g=m?rc(_,i):u===i?_:void 0;if(d&&!Vc(g)&&(g=rc(l,i)),Vc(g)&&(s=g,a))return s;let x=t[r+1];r=a?Nr(x):To(x)}if(n!==null){let l=o?n.residualClasses:n.residualStyles;l!=null&&(s=rc(l,i))}return s}function Vc(t){return t!==void 0}function LS(t,n){return t==null||t===""||(typeof n=="string"?t=t+n:typeof t=="object"&&(t=Kl(wn(t)))),t}function zy(t,n){return(t.flags&(n?8:16))!==0}function v(t,n=""){let e=ne(),i=Pe(),r=t+Be,o=i.firstCreatePass?Ro(i,r,1,n,null):i.data[r],a=VS(i,e,o,n);e[r]=a,hc()&&bp(i,e,a,o),Co(o,!1)}var VS=(t,n,e,i)=>(Ha(!0),zE(n[Te],i));function BS(t,n,e,i=""){return en(t,Ri(),e)?n+yr(e)+i:Pt}function jS(t,n,e,i,r,o=""){let a=q_(),s=DI(t,a,e,r);return dc(2),s?n+yr(e)+i+yr(r)+o:Pt}function te(t){return Oe("",t),te}function Oe(t,n,e){let i=ne(),r=BS(i,t,n,e);return r!==Pt&&$y(i,$n(),r),Oe}function ds(t,n,e,i,r){let o=ne(),a=jS(o,t,n,e,i,r);return a!==Pt&&$y(o,$n(),a),ds}function $y(t,n,e){let i=Nf(n,t);$E(t[Te],i,e)}function Fo(t,n,e){Op(n)&&(n=n());let i=ne(),r=Ri();if(en(i,r,n)){let o=Pe(),a=ja();Gv(a,i,t,n,i[Te],e)}return Fo}function us(t,n){let e=Op(t);return e&&t.set(n),e}function Po(t,n){let e=ne(),i=Pe(),r=nt();return Py(i,e,e[Te],r,t,n),Po}function Gb(t,n,e){let i=Pe();i.firstCreatePass&&Wy(n,i.data,i.blueprint,vn(t),e)}function Wy(t,n,e,i,r){if(t=et(t),Array.isArray(t))for(let o=0;o<t.length;o++)Wy(t[o],n,e,i,r);else{let o=Pe(),a=ne(),s=nt(),l=_r(t)?t:et(t.provide),d=Sf(t),u=s.providerIndexes&1048575,m=s.directiveStart,_=s.providerIndexes>>20;if(_r(t)||!t.multi){let g=new Rr(d,r,re,null),x=mm(l,n,r?u:u+_,m);x===-1?(hm(Tc(s,a),o,l),fm(o,t,n.length),n.push(l),s.directiveStart++,s.directiveEnd++,r&&(s.providerIndexes+=1048576),e.push(g),a.push(g)):(e[x]=g,a[x]=g)}else{let g=mm(l,n,u+_,m),x=mm(l,n,u,u+_),F=g>=0&&e[g],z=x>=0&&e[x];if(r&&!z||!r&&!F){hm(Tc(s,a),o,l);let Q=zS(r?US:HS,e.length,r,i,d,t);!r&&z&&(e[x].providerFactory=Q),fm(o,t,n.length,0),n.push(l),s.directiveStart++,s.directiveEnd++,r&&(s.providerIndexes+=1048576),e.push(Q),a.push(Q)}else{let Q=Gy(e[r?x:g],d,!r&&i);fm(o,t,g>-1?g:x,Q)}!r&&i&&z&&e[x].componentProviders++}}}function fm(t,n,e,i){let r=_r(n),o=N_(n);if(r||o){let l=(o?et(n.useClass):n).prototype.ngOnDestroy;if(l){let d=t.destroyHooks||(t.destroyHooks=[]);if(!r&&n.multi){let u=d.indexOf(e);u===-1?d.push(e,[i,l]):d[u+1].push(i,l)}else d.push(e,l)}}}function Gy(t,n,e){return e&&t.componentProviders++,t.multi.push(n)-1}function mm(t,n,e,i){for(let r=e;r<i;r++)if(n[r]===t)return r;return-1}function HS(t,n,e,i,r){return Xm(this.multi,[])}function US(t,n,e,i,r){let o=this.multi,a;if(this.providerFactory){let s=this.providerFactory.componentProviders,l=Ya(i,i[ee],this.providerFactory.index,r);a=l.slice(0,s),Xm(o,a);for(let d=s;d<l.length;d++)a.push(l[d])}else a=[],Xm(o,a);return a}function Xm(t,n){for(let e=0;e<t.length;e++){let i=t[e];n.push(i())}return n}function zS(t,n,e,i,r,o){let a=new Rr(t,e,re,null);return a.multi=[],a.index=n,a.componentProviders=0,Gy(a,r,i&&!e),a}function Ie(t,n){return e=>{e.providersResolver=(i,r)=>Gb(i,r?r(t):t,!1),n&&(e.viewProvidersResolver=(i,r)=>Gb(i,r?r(n):n,!0))}}function $S(t,n){let e=t[n];return e===Pt?void 0:e}function WS(t,n,e,i,r,o){let a=n+e;return en(t,a,r)?CI(t,a+1,o?i.call(o,r):i(r)):$S(t,a+1)}function Up(t,n){let e=Pe(),i,r=t+Be;e.firstCreatePass?(i=GS(n,e.pipeRegistry),e.data[r]=i,i.onDestroy&&(e.destroyHooks??=[]).push(r,i.onDestroy)):i=e.data[r];let o=i.factory||(i.factory=xi(i.type,!0)),a,s=kt(re);try{let l=kc(!1),d=o();return kc(l),Pf(e,ne(),r,d),d}finally{kt(s)}}function GS(t,n){if(n)for(let e=n.length-1;e>=0;e--){let i=n[e];if(t===i.name)return i}}function zp(t,n,e){let i=t+Be,r=ne(),o=Ff(r,i);return YS(r,i)?WS(r,Y_(),n,o.transform,e,o):o.transform(e)}function YS(t,n){return t[ee].data[n].pure}function fs(t,n){return Kc(t,n)}var Yy=(()=>{class t{applicationErrorHandler=c(ri);appRef=c(tn);taskService=c(Tr);ngZone=c(j);zonelessEnabled=c(Ua);tracing=c(En,{optional:!0});zoneIsDefined=typeof Zone<"u"&&!!Zone.root.run;schedulerTickApplyArgs=[{data:{__scheduler_tick__:!0}}];subscriptions=new de;angularZoneId=this.zoneIsDefined?this.ngZone._inner?.get(Oa):null;scheduleInRootZone=!this.zonelessEnabled&&this.zoneIsDefined&&(c(im,{optional:!0})??!1);cancelScheduledCallback=null;useMicrotaskScheduler=!1;runningTick=!1;pendingRenderTaskId=null;constructor(){this.subscriptions.add(this.appRef.afterTick.subscribe(()=>{let e=this.taskService.add();if(!this.runningTick&&(this.cleanup(),!this.zonelessEnabled||this.appRef.includeAllTestViews)){this.taskService.remove(e);return}this.switchToMicrotaskScheduler(),this.taskService.remove(e)})),this.subscriptions.add(this.ngZone.onUnstable.subscribe(()=>{this.runningTick||this.cleanup()}))}switchToMicrotaskScheduler(){this.ngZone.runOutsideAngular(()=>{let e=this.taskService.add();this.useMicrotaskScheduler=!0,queueMicrotask(()=>{this.useMicrotaskScheduler=!1,this.taskService.remove(e)})})}notify(e){if(!this.zonelessEnabled&&e===5)return;switch(e){case 0:{this.appRef.dirtyFlags|=2;break}case 3:case 2:case 4:case 5:case 1:{this.appRef.dirtyFlags|=4;break}case 6:{this.appRef.dirtyFlags|=2;break}case 12:{this.appRef.dirtyFlags|=16;break}case 13:{this.appRef.dirtyFlags|=2;break}case 11:break;default:this.appRef.dirtyFlags|=8}if(this.appRef.tracingSnapshot=this.tracing?.snapshot(this.appRef.tracingSnapshot)??null,!this.shouldScheduleTick())return;let i=this.useMicrotaskScheduler?cb:Xf;this.pendingRenderTaskId=this.taskService.add(),this.scheduleInRootZone?this.cancelScheduledCallback=Zone.root.run(()=>i(()=>this.tick())):this.cancelScheduledCallback=this.ngZone.runOutsideAngular(()=>i(()=>this.tick()))}shouldScheduleTick(){return!(this.appRef.destroyed||this.pendingRenderTaskId!==null||this.runningTick||this.appRef._runningTick||!this.zonelessEnabled&&this.zoneIsDefined&&Zone.current.get(Oa+this.angularZoneId))}tick(){if(this.runningTick||this.appRef.destroyed)return;if(this.appRef.dirtyFlags===0){this.cleanup();return}!this.zonelessEnabled&&this.appRef.dirtyFlags&7&&(this.appRef.dirtyFlags|=1);let e=this.taskService.add();try{this.ngZone.run(()=>{this.runningTick=!0,this.appRef._tick()},void 0,this.schedulerTickApplyArgs)}catch(i){this.applicationErrorHandler(i)}finally{this.taskService.remove(e),this.cleanup()}}ngOnDestroy(){this.subscriptions.unsubscribe(),this.cleanup()}cleanup(){if(this.runningTick=!1,this.cancelScheduledCallback?.(),this.cancelScheduledCallback=null,this.pendingRenderTaskId!==null){let e=this.pendingRenderTaskId;this.pendingRenderTaskId=null,this.taskService.remove(e)}}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function qy(){return[{provide:Un,useExisting:Yy},{provide:j,useClass:Na},{provide:Ua,useValue:!0}]}function qS(){return typeof $localize<"u"&&$localize.locale||cs}var Lo=new y("",{factory:()=>c(Lo,{optional:!0,skipSelf:!0})||qS()});var td=class{destroyed=!1;listeners=null;errorHandler=c(yt,{optional:!0});destroyRef=c(zt);constructor(){this.destroyRef.onDestroy(()=>{this.destroyed=!0,this.listeners=null})}subscribe(n){if(this.destroyed)throw new X(953,!1);return(this.listeners??=[]).push(n),{unsubscribe:()=>{let e=this.listeners?.indexOf(n);e!==void 0&&e!==-1&&this.listeners?.splice(e,1)}}}emit(n){if(this.destroyed){console.warn(Mi(953,!1));return}if(this.listeners===null)return;let e=J(null);try{for(let i of this.listeners)try{i(n)}catch(r){this.errorHandler?.handleError(r)}}finally{J(e)}}};function rn(t){return g_(t)}function ve(t,n){return va(t,n?.equal)}var Xy=Symbol("InputSignalNode#UNSET"),lk=le(I({},ya),{transformFn:void 0,applyValueToInputSignal(t,n){io(t,n)}});function Jy(t,n){let e=Object.create(lk);e.value=t,e.transformFn=n?.transform;function i(){if(rr(e),e.value===Xy){let r=null;throw new X(-950,r)}return e.value}return i[Je]=e,i}var on=class{attributeName;constructor(n){this.attributeName=n}__NG_ELEMENT_ID__=()=>ep(this.attributeName);toString(){return`HostAttributeToken ${this.attributeName}`}};function Wt(t){return new td}function Zy(t,n){return Jy(t,n)}function ck(t){return Jy(Xy,t)}var ye=(Zy.required=ck,Zy);function Ky(t,n){return Tp(n)}function dk(t,n){return Ap(n)}var ci=(Ky.required=dk,Ky);function Qy(t,n){return Tp(n)}function uk(t,n){return Ap(n)}var e0=(Qy.required=uk,Qy);var Wp=new y(""),fk=new y("");function ms(t){return!t.moduleRef}function mk(t){let n=ms(t)?t.r3Injector:t.moduleRef.injector,e=n.get(j);return e.run(()=>{ms(t)?t.r3Injector.resolveInjectorInitializers():t.moduleRef.resolveInjectorInitializers();let i=n.get(ri),r;if(e.runOutsideAngular(()=>{r=e.onError.subscribe({next:i})}),ms(t)){let o=()=>n.destroy(),a=t.platformInjector.get(Wp);a.add(o),n.onDestroy(()=>{r.unsubscribe(),a.delete(o)})}else{let o=()=>t.moduleRef.destroy(),a=t.platformInjector.get(Wp);a.add(o),t.moduleRef.onDestroy(()=>{Ga(t.allPlatformModules,t.moduleRef),r.unsubscribe(),a.delete(o)})}return hk(i,e,()=>{let o=n.get(Tr),a=o.add(),s=n.get(Pp);return s.runInitializers(),s.donePromise.then(()=>{let l=n.get(Lo,cs);if(Fy(l||cs),!n.get(fk,!0))return ms(t)?n.get(tn):(t.allPlatformModules.push(t.moduleRef),t.moduleRef);if(ms(t)){let u=n.get(tn);return t.rootComponent!==void 0&&u.bootstrap(t.rootComponent),u}else return pk?.(t.moduleRef,t.allPlatformModules),t.moduleRef}).finally(()=>{o.remove(a)})})})}var pk;function hk(t,n,e){try{let i=e();return Oo(i)?i.catch(r=>{throw n.runOutsideAngular(()=>t(r)),r}):i}catch(i){throw n.runOutsideAngular(()=>t(i)),i}}var nd=null;function gk(t=[],n){return W.create({name:n,providers:[{provide:Pa,useValue:"platform"},{provide:Wp,useValue:new Set([()=>nd=null])},...t]})}function _k(t=[]){if(nd)return nd;let n=gk(t);return nd=n,Ry(),bk(n),n}function bk(t){let n=t.get(Bc,null);go(t,()=>{n?.forEach(e=>e())})}var vk=1e4;var W4=vk-1e3;var be=(()=>{class t{static __NG_ELEMENT_ID__=yk}return t})();function yk(t){return Ck(nt(),ne(),(t&16)===16)}function Ck(t,n,e){if(ni(t)&&!e){let i=Jt(t.index,n);return new Ni(i,i)}else if(t.type&175){let i=n[At];return new Ni(i,n)}return null}function t0(t){let{rootComponent:n,appProviders:e,platformProviders:i,platformRef:r}=t;we(ge.BootstrapApplicationStart);try{let o=r?.injector??_k(i),a=[qy(),ub,...e||[]],s=new Qa({providers:a,parent:o,debugName:"",runEnvironmentInitializers:!1});return mk({r3Injector:s.injector,platformInjector:o,rootComponent:n})}catch(o){return Promise.reject(o)}finally{we(ge.BootstrapApplicationEnd)}}function U(t){return typeof t=="boolean"?t:t!=null&&t!=="false"}function Mn(t,n=NaN){return!isNaN(parseFloat(t))&&!isNaN(Number(t))?Number(t):n}var $p=Symbol("NOT_SET"),n0=new Set,Dk=le(I({},ya),{kind:"afterRenderEffectPhase",consumerIsAlwaysLive:!0,consumerAllowSignalWrites:!0,value:$p,cleanup:null,consumerMarkedDirty(){if(this.sequence.impl.executing){if(this.sequence.lastPhase===null||this.sequence.lastPhase<this.phase)return;this.sequence.erroredOrDestroyed=!0}this.sequence.scheduler.notify(7)},phaseFn(t){if(this.sequence.lastPhase=this.phase,!this.dirty)return this.signal;if(this.dirty=!1,this.value!==$p&&!to(this))return this.signal;try{for(let r of this.cleanup??n0)r()}finally{this.cleanup?.clear()}let n=[];t!==void 0&&n.push(t),n.push(this.registerCleanupFn);let e=vi(this),i;try{i=this.userFn.apply(null,n)}finally{or(this,e)}return(this.value===$p||!this.equal(this.value,i))&&(this.value=i,this.version++),this.signal}}),Gp=class extends qa{scheduler;lastPhase=null;nodes=[void 0,void 0,void 0,void 0];onDestroyFns=null;constructor(n,e,i,r,o,a=null){super(n,[void 0,void 0,void 0,void 0],i,!1,o.get(zt),a),this.scheduler=r;for(let s of hp){let l=e[s];if(l===void 0)continue;let d=Object.create(Dk);d.sequence=this,d.phase=s,d.userFn=l,d.dirty=!0,d.signal=()=>(rr(d),d.value),d.signal[Je]=d,d.registerCleanupFn=u=>(d.cleanup??=new Set).add(u),this.nodes[s]=d,this.hooks[s]=u=>d.phaseFn(u)}}afterRun(){super.afterRun(),this.lastPhase=null}destroy(){if(this.onDestroyFns!==null)for(let n of this.onDestroyFns)n();super.destroy();for(let n of this.nodes)if(n)try{for(let e of n.cleanup??n0)e()}finally{yi(n)}}};function i0(t,n){let e=n?.injector??c(W),i=e.get(Un),r=e.get(Gc),o=e.get(En,null,{optional:!0});r.impl??=e.get(gp);let a=t;typeof a=="function"&&(a={mixedReadWrite:t});let s=e.get(Do,null,{optional:!0}),l=new Gp(r.impl,[a.earlyRead,a.write,a.mixedReadWrite,a.read],s?.view,i,e,o?.snapshot(null));return r.impl.register(l),l}function id(t,n){let e=Si(t),i=n.elementInjector||ho();return new So(e).create(i,n.projectableNodes,n.hostElement,n.environmentInjector,n.directives,n.bindings)}var r0=null;function an(){return r0}function qp(t){r0??=t}var ps=class{},Vo=(()=>{class t{historyGo(e){throw new Error("")}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:()=>c(o0),providedIn:"platform"})}return t})();var o0=(()=>{class t extends Vo{_location;_history;_doc=c(K);constructor(){super(),this._location=window.location,this._history=window.history}getBaseHrefFromDOM(){return an().getBaseHref(this._doc)}onPopState(e){let i=an().getGlobalEventTarget(this._doc,"window");return i.addEventListener("popstate",e,!1),()=>i.removeEventListener("popstate",e)}onHashChange(e){let i=an().getGlobalEventTarget(this._doc,"window");return i.addEventListener("hashchange",e,!1),()=>i.removeEventListener("hashchange",e)}get href(){return this._location.href}get protocol(){return this._location.protocol}get hostname(){return this._location.hostname}get port(){return this._location.port}get pathname(){return this._location.pathname}get search(){return this._location.search}get hash(){return this._location.hash}set pathname(e){this._location.pathname=e}pushState(e,i,r){this._history.pushState(e,i,r)}replaceState(e,i,r){this._history.replaceState(e,i,r)}forward(){this._history.forward()}back(){this._history.back()}historyGo(e=0){this._history.go(e)}getState(){return this._history.state}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:()=>new t,providedIn:"platform"})}return t})();function l0(t,n){return t?n?t.endsWith("/")?n.startsWith("/")?t+n.slice(1):t+n:n.startsWith("/")?t+n:`${t}/${n}`:t:n}function a0(t){let n=t.search(/#|\?|$/);return t[n-1]==="/"?t.slice(0,n-1)+t.slice(n):t}function ji(t){return t&&t[0]!=="?"?`?${t}`:t}var rd=(()=>{class t{historyGo(e){throw new Error("")}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:()=>c(wk),providedIn:"root"})}return t})(),xk=new y(""),wk=(()=>{class t extends rd{_platformLocation;_baseHref;_removeListenerFns=[];constructor(e,i){super(),this._platformLocation=e,this._baseHref=i??this._platformLocation.getBaseHrefFromDOM()??c(K).location?.origin??""}ngOnDestroy(){for(;this._removeListenerFns.length;)this._removeListenerFns.pop()()}onPopState(e){this._removeListenerFns.push(this._platformLocation.onPopState(e),this._platformLocation.onHashChange(e))}getBaseHref(){return this._baseHref}prepareExternalUrl(e){return l0(this._baseHref,e)}path(e=!1){let i=this._platformLocation.pathname+ji(this._platformLocation.search),r=this._platformLocation.hash;return r&&e?`${i}${r}`:i}pushState(e,i,r,o){let a=this.prepareExternalUrl(r+ji(o));this._platformLocation.pushState(e,i,a)}replaceState(e,i,r,o){let a=this.prepareExternalUrl(r+ji(o));this._platformLocation.replaceState(e,i,a)}forward(){this._platformLocation.forward()}back(){this._platformLocation.back()}getState(){return this._platformLocation.getState()}historyGo(e=0){this._platformLocation.historyGo?.(e)}static \u0275fac=function(i){return new(i||t)(H(Vo),H(xk,8))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var od=(()=>{class t{_subject=new M;_basePath;_locationStrategy;_urlChangeListeners=[];_urlChangeSubscription=null;constructor(e){this._locationStrategy=e;let i=this._locationStrategy.getBaseHref();this._basePath=Ik(a0(s0(i))),this._locationStrategy.onPopState(r=>{this._subject.next({url:this.path(!0),pop:!0,state:r.state,type:r.type})})}ngOnDestroy(){this._urlChangeSubscription?.unsubscribe(),this._urlChangeListeners=[]}path(e=!1){return this.normalize(this._locationStrategy.path(e))}getState(){return this._locationStrategy.getState()}isCurrentPathEqualTo(e,i=""){return this.path()==this.normalize(e+ji(i))}normalize(e){return t.stripTrailingSlash(Mk(this._basePath,s0(e)))}prepareExternalUrl(e){return e&&e[0]!=="/"&&(e="/"+e),this._locationStrategy.prepareExternalUrl(e)}go(e,i="",r=null){this._locationStrategy.pushState(r,"",e,i),this._notifyUrlChangeListeners(this.prepareExternalUrl(e+ji(i)),r)}replaceState(e,i="",r=null){this._locationStrategy.replaceState(r,"",e,i),this._notifyUrlChangeListeners(this.prepareExternalUrl(e+ji(i)),r)}forward(){this._locationStrategy.forward()}back(){this._locationStrategy.back()}historyGo(e=0){this._locationStrategy.historyGo?.(e)}onUrlChange(e){return this._urlChangeListeners.push(e),this._urlChangeSubscription??=this.subscribe(i=>{this._notifyUrlChangeListeners(i.url,i.state)}),()=>{let i=this._urlChangeListeners.indexOf(e);this._urlChangeListeners.splice(i,1),this._urlChangeListeners.length===0&&(this._urlChangeSubscription?.unsubscribe(),this._urlChangeSubscription=null)}}_notifyUrlChangeListeners(e="",i){this._urlChangeListeners.forEach(r=>r(e,i))}subscribe(e,i,r){return this._subject.subscribe({next:e,error:i??void 0,complete:r??void 0})}static normalizeQueryParams=ji;static joinWithSlash=l0;static stripTrailingSlash=a0;static \u0275fac=function(i){return new(i||t)(H(rd))};static \u0275prov=D({token:t,factory:()=>Ek(),providedIn:"root"})}return t})();function Ek(){return new od(H(rd))}function Mk(t,n){if(!t||!n.startsWith(t))return n;let e=n.substring(t.length);return e===""||["/",";","?","#"].includes(e[0])?e:n}function s0(t){return t.replace(/\/index.html$/,"")}function Ik(t){if(new RegExp("^(https?:)?//").test(t)){let[,e]=t.split(/\/\/[^\/]+/);return e}return t}var hs=(()=>{class t{_viewContainerRef;_viewRef=null;ngTemplateOutletContext=null;ngTemplateOutlet=null;ngTemplateOutletInjector=null;injector=c(W);constructor(e){this._viewContainerRef=e}ngOnChanges(e){if(this._shouldRecreateView(e)){let i=this._viewContainerRef;if(this._viewRef&&i.remove(i.indexOf(this._viewRef)),!this.ngTemplateOutlet){this._viewRef=null;return}let r=this._createContextForwardProxy();this._viewRef=i.createEmbeddedView(this.ngTemplateOutlet,r,{injector:this._getInjector()})}}_getInjector(){return this.ngTemplateOutletInjector==="outlet"?this.injector:this.ngTemplateOutletInjector??void 0}_shouldRecreateView(e){return!!e.ngTemplateOutlet||!!e.ngTemplateOutletInjector}_createContextForwardProxy(){return new Proxy({},{set:(e,i,r)=>this.ngTemplateOutletContext?Reflect.set(this.ngTemplateOutletContext,i,r):!1,get:(e,i,r)=>{if(this.ngTemplateOutletContext)return Reflect.get(this.ngTemplateOutletContext,i,r)}})}static \u0275fac=function(i){return new(i||t)(re(wt))};static \u0275dir=$({type:t,selectors:[["","ngTemplateOutlet",""]],inputs:{ngTemplateOutletContext:"ngTemplateOutletContext",ngTemplateOutlet:"ngTemplateOutlet",ngTemplateOutletInjector:"ngTemplateOutletInjector"},features:[je]})}return t})();function gs(t,n){n=encodeURIComponent(n);for(let e of t.split(";")){let i=e.indexOf("="),[r,o]=i==-1?[e,""]:[e.slice(0,i),e.slice(i+1)];if(r.trim()===n)return decodeURIComponent(o)}return null}var Vr=class{};var Zp="browser";function c0(t){return t===Zp}var _s=class{_doc;constructor(n){this._doc=n}manager},ad=(()=>{class t extends _s{constructor(e){super(e)}supports(e){return!0}addEventListener(e,i,r,o){return e.addEventListener(i,r,o),()=>this.removeEventListener(e,i,r,o)}removeEventListener(e,i,r,o){return e.removeEventListener(i,r,o)}static \u0275fac=function(i){return new(i||t)(H(K))};static \u0275prov=D({token:t,factory:t.\u0275fac})}return t})(),cd=new y(""),Jp=(()=>{class t{_zone;_plugins;_eventNameToPlugin=new Map;constructor(e,i){this._zone=i,e.forEach(a=>{a.manager=this});let r=e.filter(a=>!(a instanceof ad));this._plugins=r.slice().reverse();let o=e.find(a=>a instanceof ad);o&&this._plugins.push(o)}addEventListener(e,i,r,o){return this._findPluginFor(i).addEventListener(e,i,r,o)}getZone(){return this._zone}_findPluginFor(e){let i=this._eventNameToPlugin.get(e);if(i)return i;if(i=this._plugins.find(o=>o.supports(e)),!i)throw new X(5101,!1);return this._eventNameToPlugin.set(e,i),i}static \u0275fac=function(i){return new(i||t)(H(cd),H(j))};static \u0275prov=D({token:t,factory:t.\u0275fac})}return t})(),Kp="ng-app-id";function d0(t){for(let n of t)n.remove()}function u0(t,n){let e=n.createElement("style");return e.textContent=t,e}function Ak(t,n,e,i){let r=t.head?.querySelectorAll(`style[${Kp}="${n}"],link[${Kp}="${n}"]`);if(r)for(let o of r)o.removeAttribute(Kp),o instanceof HTMLLinkElement?i.set(o.href.slice(o.href.lastIndexOf("/")+1),{usage:0,elements:[o]}):o.textContent&&e.set(o.textContent,{usage:0,elements:[o]})}function Xp(t,n){let e=n.createElement("link");return e.setAttribute("rel","stylesheet"),e.setAttribute("href",t),e}var eh=(()=>{class t{doc;appId;nonce;inline=new Map;external=new Map;hosts=new Set;constructor(e,i,r,o={}){this.doc=e,this.appId=i,this.nonce=r,Ak(e,i,this.inline,this.external),this.hosts.add(e.head)}addStyles(e,i){for(let r of e)this.addUsage(r,this.inline,u0);i?.forEach(r=>this.addUsage(r,this.external,Xp))}removeStyles(e,i){for(let r of e)this.removeUsage(r,this.inline);i?.forEach(r=>this.removeUsage(r,this.external))}addUsage(e,i,r){let o=i.get(e);o?o.usage++:i.set(e,{usage:1,elements:[...this.hosts].map(a=>this.addElement(a,r(e,this.doc)))})}removeUsage(e,i){let r=i.get(e);r&&(r.usage--,r.usage<=0&&(d0(r.elements),i.delete(e)))}ngOnDestroy(){for(let[,{elements:e}]of[...this.inline,...this.external])d0(e);this.hosts.clear()}addHost(e){this.hosts.add(e);for(let[i,{elements:r}]of this.inline)r.push(this.addElement(e,u0(i,this.doc)));for(let[i,{elements:r}]of this.external)r.push(this.addElement(e,Xp(i,this.doc)))}removeHost(e){this.hosts.delete(e)}addElement(e,i){return this.nonce&&i.setAttribute("nonce",this.nonce),e.appendChild(i)}static \u0275fac=function(i){return new(i||t)(H(K),H(Pi),H(Pr,8),H(Fr))};static \u0275prov=D({token:t,factory:t.\u0275fac})}return t})(),Qp={svg:"http://www.w3.org/2000/svg",xhtml:"http://www.w3.org/1999/xhtml",xlink:"http://www.w3.org/1999/xlink",xml:"http://www.w3.org/XML/1998/namespace",xmlns:"http://www.w3.org/2000/xmlns/",math:"http://www.w3.org/1998/Math/MathML"},th=/%COMP%/g;var m0="%COMP%",Rk=`_nghost-${m0}`,Ok=`_ngcontent-${m0}`,Nk=!0,Fk=new y("",{factory:()=>Nk});function Pk(t){return Ok.replace(th,t)}function Lk(t){return Rk.replace(th,t)}function p0(t,n){return n.map(e=>e.replace(th,t))}var nh=(()=>{class t{eventManager;sharedStylesHost;appId;removeStylesOnCompDestroy;doc;ngZone;nonce;tracingService;rendererByCompId=new Map;defaultRenderer;constructor(e,i,r,o,a,s,l=null,d=null){this.eventManager=e,this.sharedStylesHost=i,this.appId=r,this.removeStylesOnCompDestroy=o,this.doc=a,this.ngZone=s,this.nonce=l,this.tracingService=d,this.defaultRenderer=new bs(e,a,s,this.tracingService)}createRenderer(e,i){if(!e||!i)return this.defaultRenderer;let r=this.getOrCreateRenderer(e,i);return r instanceof ld?r.applyToHost(e):r instanceof vs&&r.applyStyles(),r}getOrCreateRenderer(e,i){let r=this.rendererByCompId,o=r.get(i.id);if(!o){let a=this.doc,s=this.ngZone,l=this.eventManager,d=this.sharedStylesHost,u=this.removeStylesOnCompDestroy,m=this.tracingService;switch(i.encapsulation){case xn.Emulated:o=new ld(l,d,i,this.appId,u,a,s,m);break;case xn.ShadowDom:return new sd(l,e,i,a,s,this.nonce,m,d);case xn.ExperimentalIsolatedShadowDom:return new sd(l,e,i,a,s,this.nonce,m);default:o=new vs(l,d,i,u,a,s,m);break}r.set(i.id,o)}return o}ngOnDestroy(){this.rendererByCompId.clear()}componentReplaced(e){this.rendererByCompId.delete(e)}static \u0275fac=function(i){return new(i||t)(H(Jp),H(eh),H(Pi),H(Fk),H(K),H(j),H(Pr),H(En,8))};static \u0275prov=D({token:t,factory:t.\u0275fac})}return t})(),bs=class{eventManager;doc;ngZone;tracingService;data=Object.create(null);throwOnSyntheticProps=!0;constructor(n,e,i,r){this.eventManager=n,this.doc=e,this.ngZone=i,this.tracingService=r}destroy(){}destroyNode=null;createElement(n,e){return e?this.doc.createElementNS(Qp[e]||e,n):this.doc.createElement(n)}createComment(n){return this.doc.createComment(n)}createText(n){return this.doc.createTextNode(n)}appendChild(n,e){(f0(n)?n.content:n).appendChild(e)}insertBefore(n,e,i){n&&(f0(n)?n.content:n).insertBefore(e,i)}removeChild(n,e){e.remove()}selectRootElement(n,e){let i=typeof n=="string"?this.doc.querySelector(n):n;if(!i)throw new X(-5104,!1);return e||(i.textContent=""),i}parentNode(n){return n.parentNode}nextSibling(n){return n.nextSibling}setAttribute(n,e,i,r){if(r){e=r+":"+e;let o=Qp[r];o?n.setAttributeNS(o,e,i):n.setAttribute(e,i)}else n.setAttribute(e,i)}removeAttribute(n,e,i){if(i){let r=Qp[i];r?n.removeAttributeNS(r,e):n.removeAttribute(`${i}:${e}`)}else n.removeAttribute(e)}addClass(n,e){n.classList.add(e)}removeClass(n,e){n.classList.remove(e)}setStyle(n,e,i,r){r&(Gn.DashCase|Gn.Important)?n.style.setProperty(e,i,r&Gn.Important?"important":""):n.style[e]=i}removeStyle(n,e,i){i&Gn.DashCase?n.style.removeProperty(e):n.style[e]=""}setProperty(n,e,i){n!=null&&(n[e]=i)}setValue(n,e){n.nodeValue=e}listen(n,e,i,r){if(typeof n=="string"&&(n=an().getGlobalEventTarget(this.doc,n),!n))throw new X(5102,!1);let o=this.decoratePreventDefault(i);return this.tracingService?.wrapEventListener&&(o=this.tracingService.wrapEventListener(n,e,o)),this.eventManager.addEventListener(n,e,o,r)}decoratePreventDefault(n){return e=>{if(e==="__ngUnwrap__")return n;n(e)===!1&&e.preventDefault()}}};function f0(t){return t.tagName==="TEMPLATE"&&t.content!==void 0}var sd=class extends bs{hostEl;sharedStylesHost;shadowRoot;constructor(n,e,i,r,o,a,s,l){super(n,r,o,s),this.hostEl=e,this.sharedStylesHost=l,this.shadowRoot=e.attachShadow({mode:"open"}),this.sharedStylesHost&&this.sharedStylesHost.addHost(this.shadowRoot);let d=i.styles;d=p0(i.id,d);for(let m of d){let _=document.createElement("style");a&&_.setAttribute("nonce",a),_.textContent=m,this.shadowRoot.appendChild(_)}let u=i.getExternalStyles?.();if(u)for(let m of u){let _=Xp(m,r);a&&_.setAttribute("nonce",a),this.shadowRoot.appendChild(_)}}nodeOrShadowRoot(n){return n===this.hostEl?this.shadowRoot:n}appendChild(n,e){return super.appendChild(this.nodeOrShadowRoot(n),e)}insertBefore(n,e,i){return super.insertBefore(this.nodeOrShadowRoot(n),e,i)}removeChild(n,e){return super.removeChild(null,e)}parentNode(n){return this.nodeOrShadowRoot(super.parentNode(this.nodeOrShadowRoot(n)))}destroy(){this.sharedStylesHost&&this.sharedStylesHost.removeHost(this.shadowRoot)}},vs=class extends bs{sharedStylesHost;removeStylesOnCompDestroy;styles;styleUrls;constructor(n,e,i,r,o,a,s,l){super(n,o,a,s),this.sharedStylesHost=e,this.removeStylesOnCompDestroy=r;let d=i.styles;this.styles=l?p0(l,d):d,this.styleUrls=i.getExternalStyles?.(l)}applyStyles(){this.sharedStylesHost.addStyles(this.styles,this.styleUrls)}destroy(){this.removeStylesOnCompDestroy&&Or.size===0&&this.sharedStylesHost.removeStyles(this.styles,this.styleUrls)}},ld=class extends vs{contentAttr;hostAttr;constructor(n,e,i,r,o,a,s,l){let d=r+"-"+i.id;super(n,e,i,o,a,s,l,d),this.contentAttr=Pk(d),this.hostAttr=Lk(d)}applyToHost(n){this.applyStyles(),this.setAttribute(n,this.hostAttr,"")}createElement(n,e){let i=super.createElement(n,e);return super.setAttribute(i,this.contentAttr,""),i}};var dd=class t extends ps{supportsDOMEvents=!0;static makeCurrent(){qp(new t)}onAndCancel(n,e,i,r){return n.addEventListener(e,i,r),()=>{n.removeEventListener(e,i,r)}}dispatchEvent(n,e){n.dispatchEvent(e)}remove(n){n.remove()}createElement(n,e){return e=e||this.getDefaultDocument(),e.createElement(n)}createHtmlDocument(){return document.implementation.createHTMLDocument("fakeTitle")}getDefaultDocument(){return document}isElementNode(n){return n.nodeType===Node.ELEMENT_NODE}isShadowRoot(n){return n instanceof DocumentFragment}getGlobalEventTarget(n,e){return e==="window"?window:e==="document"?n:e==="body"?n.body:null}getBaseHref(n){let e=Vk();return e==null?null:Bk(e)}resetBaseElement(){ys=null}getUserAgent(){return window.navigator.userAgent}getCookie(n){return gs(document.cookie,n)}},ys=null;function Vk(){return ys=ys||document.head.querySelector("base"),ys?ys.getAttribute("href"):null}function Bk(t){return new URL(t,document.baseURI).pathname}var jk=(()=>{class t{build(){return new XMLHttpRequest}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac})}return t})(),h0=["alt","control","meta","shift"],Hk={"\b":"Backspace","	":"Tab","\x7F":"Delete","\x1B":"Escape",Del:"Delete",Esc:"Escape",Left:"ArrowLeft",Right:"ArrowRight",Up:"ArrowUp",Down:"ArrowDown",Menu:"ContextMenu",Scroll:"ScrollLock",Win:"OS"},Uk={alt:t=>t.altKey,control:t=>t.ctrlKey,meta:t=>t.metaKey,shift:t=>t.shiftKey},g0=(()=>{class t extends _s{constructor(e){super(e)}supports(e){return t.parseEventName(e)!=null}addEventListener(e,i,r,o){let a=t.parseEventName(i),s=t.eventCallback(a.fullKey,r,this.manager.getZone());return this.manager.getZone().runOutsideAngular(()=>an().onAndCancel(e,a.domEventName,s,o))}static parseEventName(e){let i=e.toLowerCase().split("."),r=i.shift();if(i.length===0||!(r==="keydown"||r==="keyup"))return null;let o=t._normalizeKey(i.pop()),a="",s=i.indexOf("code");if(s>-1&&(i.splice(s,1),a="code."),h0.forEach(d=>{let u=i.indexOf(d);u>-1&&(i.splice(u,1),a+=d+".")}),a+=o,i.length!=0||o.length===0)return null;let l={};return l.domEventName=r,l.fullKey=a,l}static matchEventFullKeyCode(e,i){let r=Hk[e.key]||e.key,o="";return i.indexOf("code.")>-1&&(r=e.code,o="code."),r==null||!r?!1:(r=r.toLowerCase(),r===" "?r="space":r==="."&&(r="dot"),h0.forEach(a=>{if(a!==r){let s=Uk[a];s(e)&&(o+=a+".")}}),o+=r,o===i)}static eventCallback(e,i,r){return o=>{t.matchEventFullKeyCode(o,e)&&r.runGuarded(()=>i(o))}}static _normalizeKey(e){return e==="esc"?"escape":e}static \u0275fac=function(i){return new(i||t)(H(K))};static \u0275prov=D({token:t,factory:t.\u0275fac})}return t})();async function ih(t,n,e){let i=I({rootComponent:t},zk(n,e));return t0(i)}function zk(t,n){return{platformRef:n?.platformRef,appProviders:[...qk,...t?.providers??[]],platformProviders:Yk}}function $k(){dd.makeCurrent()}function Wk(){return new yt}function Gk(){return np(document),document}var Yk=[{provide:Fr,useValue:Zp},{provide:Bc,useValue:$k,multi:!0},{provide:K,useFactory:Gk}];var qk=[{provide:Pa,useValue:"root"},{provide:yt,useFactory:Wk},{provide:cd,useClass:ad,multi:!0},{provide:cd,useClass:g0,multi:!0},nh,eh,Jp,{provide:Qe,useExisting:nh},{provide:Vr,useClass:jk},[]];var Ui=class t{headers;normalizedNames=new Map;lazyInit;lazyUpdate=null;constructor(n){n?typeof n=="string"?this.lazyInit=()=>{this.headers=new Map,n.split(`
`).forEach(e=>{let i=e.indexOf(":");if(i>0){let r=e.slice(0,i),o=e.slice(i+1).trim();this.addHeaderEntry(r,o)}})}:typeof Headers<"u"&&n instanceof Headers?(this.headers=new Map,n.forEach((e,i)=>{this.addHeaderEntry(i,e)})):this.lazyInit=()=>{this.headers=new Map,Object.entries(n).forEach(([e,i])=>{this.setHeaderEntries(e,i)})}:this.headers=new Map}has(n){return this.init(),this.headers.has(n.toLowerCase())}get(n){this.init();let e=this.headers.get(n.toLowerCase());return e&&e.length>0?e[0]:null}keys(){return this.init(),Array.from(this.normalizedNames.values())}getAll(n){return this.init(),this.headers.get(n.toLowerCase())||null}append(n,e){return this.clone({name:n,value:e,op:"a"})}set(n,e){return this.clone({name:n,value:e,op:"s"})}delete(n,e){return this.clone({name:n,value:e,op:"d"})}maybeSetNormalizedName(n,e){this.normalizedNames.has(e)||this.normalizedNames.set(e,n)}init(){this.lazyInit&&(this.lazyInit instanceof t?this.copyFrom(this.lazyInit):this.lazyInit(),this.lazyInit=null,this.lazyUpdate&&(this.lazyUpdate.forEach(n=>this.applyUpdate(n)),this.lazyUpdate=null))}copyFrom(n){n.init(),Array.from(n.headers.keys()).forEach(e=>{this.headers.set(e,n.headers.get(e)),this.normalizedNames.set(e,n.normalizedNames.get(e))})}clone(n){let e=new t;return e.lazyInit=this.lazyInit&&this.lazyInit instanceof t?this.lazyInit:this,e.lazyUpdate=(this.lazyUpdate||[]).concat([n]),e}applyUpdate(n){let e=n.name.toLowerCase();switch(n.op){case"a":case"s":let i=n.value;if(typeof i=="string"&&(i=[i]),i.length===0)return;this.maybeSetNormalizedName(n.name,e);let r=(n.op==="a"?this.headers.get(e):void 0)||[];r.push(...i),this.headers.set(e,r);break;case"d":let o=n.value;if(!o)this.headers.delete(e),this.normalizedNames.delete(e);else{let a=this.headers.get(e);if(!a)return;a=a.filter(s=>o.indexOf(s)===-1),a.length===0?(this.headers.delete(e),this.normalizedNames.delete(e)):this.headers.set(e,a)}break}}addHeaderEntry(n,e){let i=n.toLowerCase();this.maybeSetNormalizedName(n,i),this.headers.has(i)?this.headers.get(i).push(e):this.headers.set(i,[e])}setHeaderEntries(n,e){let i=(Array.isArray(e)?e:[e]).map(o=>o.toString()),r=n.toLowerCase();this.headers.set(r,i),this.maybeSetNormalizedName(n,r)}forEach(n){this.init(),Array.from(this.normalizedNames.keys()).forEach(e=>n(this.normalizedNames.get(e),this.headers.get(e)))}};var Cs=class{defaultValue;constructor(n){this.defaultValue=n}},jo=class{map=new Map;set(n,e){return this.map.set(n,e),this}get(n){return this.map.has(n)||this.map.set(n,n.defaultValue()),this.map.get(n)}delete(n){return this.map.delete(n),this}has(n){return this.map.has(n)}keys(){return this.map.keys()}},fd=class{encodeKey(n){return _0(n)}encodeValue(n){return _0(n)}decodeKey(n){return decodeURIComponent(n)}decodeValue(n){return decodeURIComponent(n)}};function Zk(t,n){let e=new Map;return t.length>0&&t.replace(/^\?/,"").split("&").forEach(r=>{let o=r.indexOf("="),[a,s]=o==-1?[n.decodeKey(r),""]:[n.decodeKey(r.slice(0,o)),n.decodeValue(r.slice(o+1))],l=e.get(a)||[];l.push(s),e.set(a,l)}),e}var Kk=/%(\d[a-f0-9])/gi,Qk={40:"@","3A":":",24:"$","2C":",","3B":";","3D":"=","3F":"?","2F":"/"};function _0(t){return encodeURIComponent(t).replace(Kk,(n,e)=>Qk[e]??n)}function ud(t){return`${t}`}var di=class t{map;encoder;updates=null;cloneFrom=null;constructor(n={}){if(this.encoder=n.encoder||new fd,n.fromString){if(n.fromObject)throw new X(2805,!1);this.map=Zk(n.fromString,this.encoder)}else n.fromObject?(this.map=new Map,Object.keys(n.fromObject).forEach(e=>{let i=n.fromObject[e],r=Array.isArray(i)?i.map(ud):[ud(i)];this.map.set(e,r)})):this.map=null}has(n){return this.init(),this.map.has(n)}get(n){this.init();let e=this.map.get(n);return e?e[0]:null}getAll(n){return this.init(),this.map.get(n)||null}keys(){return this.init(),Array.from(this.map.keys())}append(n,e){return this.clone({param:n,value:e,op:"a"})}appendAll(n){let e=[];return Object.keys(n).forEach(i=>{let r=n[i];Array.isArray(r)?r.forEach(o=>{e.push({param:i,value:o,op:"a"})}):e.push({param:i,value:r,op:"a"})}),this.clone(e)}set(n,e){return this.clone({param:n,value:e,op:"s"})}delete(n,e){return this.clone({param:n,value:e,op:"d"})}toString(){return this.init(),this.keys().map(n=>{let e=this.encoder.encodeKey(n);return this.map.get(n).map(i=>e+"="+this.encoder.encodeValue(i)).join("&")}).filter(n=>n!=="").join("&")}clone(n){let e=new t({encoder:this.encoder});return e.cloneFrom=this.cloneFrom||this,e.updates=(this.updates||[]).concat(n),e}init(){this.map===null&&(this.map=new Map),this.cloneFrom!==null&&(this.cloneFrom.init(),this.cloneFrom.keys().forEach(n=>this.map.set(n,this.cloneFrom.map.get(n))),this.updates.forEach(n=>{switch(n.op){case"a":case"s":let e=(n.op==="a"?this.map.get(n.param):void 0)||[];e.push(ud(n.value)),this.map.set(n.param,e);break;case"d":if(n.value!==void 0){let i=this.map.get(n.param)||[],r=i.indexOf(ud(n.value));r!==-1&&i.splice(r,1),i.length>0?this.map.set(n.param,i):this.map.delete(n.param)}else{this.map.delete(n.param);break}}}),this.cloneFrom=this.updates=null)}};function Xk(t){switch(t){case"DELETE":case"GET":case"HEAD":case"OPTIONS":case"JSONP":return!1;default:return!0}}function b0(t){return typeof ArrayBuffer<"u"&&t instanceof ArrayBuffer}function v0(t){return typeof Blob<"u"&&t instanceof Blob}function y0(t){return typeof FormData<"u"&&t instanceof FormData}function Jk(t){return typeof URLSearchParams<"u"&&t instanceof URLSearchParams}var C0="Content-Type",D0="Accept",x0="text/plain",w0="application/json",eT=`${w0}, ${x0}, */*`,Bo=class t{url;body=null;headers;context;reportProgress=!1;withCredentials=!1;credentials;keepalive=!1;cache;priority;mode;redirect;referrer;integrity;referrerPolicy;responseType="json";method;params;urlWithParams;transferCache;timeout;constructor(n,e,i,r){this.url=e,this.method=n.toUpperCase();let o;if(Xk(this.method)||r?(this.body=i!==void 0?i:null,o=r):o=i,o){if(this.reportProgress=!!o.reportProgress,this.withCredentials=!!o.withCredentials,this.keepalive=!!o.keepalive,o.responseType&&(this.responseType=o.responseType),o.headers&&(this.headers=o.headers),o.context&&(this.context=o.context),o.params&&(this.params=o.params),o.priority&&(this.priority=o.priority),o.cache&&(this.cache=o.cache),o.credentials&&(this.credentials=o.credentials),typeof o.timeout=="number"){if(o.timeout<1||!Number.isInteger(o.timeout))throw new X(2822,"");this.timeout=o.timeout}o.mode&&(this.mode=o.mode),o.redirect&&(this.redirect=o.redirect),o.integrity&&(this.integrity=o.integrity),o.referrer&&(this.referrer=o.referrer),o.referrerPolicy&&(this.referrerPolicy=o.referrerPolicy),this.transferCache=o.transferCache}if(this.headers??=new Ui,this.context??=new jo,!this.params)this.params=new di,this.urlWithParams=e;else{let a=this.params.toString();if(a.length===0)this.urlWithParams=e;else{let s=e.indexOf("?"),l=s===-1?"?":s<e.length-1?"&":"";this.urlWithParams=e+l+a}}}serializeBody(){return this.body===null?null:typeof this.body=="string"||b0(this.body)||v0(this.body)||y0(this.body)||Jk(this.body)?this.body:this.body instanceof di?this.body.toString():typeof this.body=="object"||typeof this.body=="boolean"||Array.isArray(this.body)?JSON.stringify(this.body):this.body.toString()}detectContentTypeHeader(){return this.body===null||y0(this.body)?null:v0(this.body)?this.body.type||null:b0(this.body)?null:typeof this.body=="string"?x0:this.body instanceof di?"application/x-www-form-urlencoded;charset=UTF-8":typeof this.body=="object"||typeof this.body=="number"||typeof this.body=="boolean"?w0:null}clone(n={}){let e=n.method||this.method,i=n.url||this.url,r=n.responseType||this.responseType,o=n.keepalive??this.keepalive,a=n.priority||this.priority,s=n.cache||this.cache,l=n.mode||this.mode,d=n.redirect||this.redirect,u=n.credentials||this.credentials,m=n.referrer||this.referrer,_=n.integrity||this.integrity,g=n.referrerPolicy||this.referrerPolicy,x=n.transferCache??this.transferCache,F=n.timeout??this.timeout,z=n.body!==void 0?n.body:this.body,Q=n.withCredentials??this.withCredentials,Ve=n.reportProgress??this.reportProgress,Bt=n.headers||this.headers,lt=n.params||this.params,ga=n.context??this.context;return n.setHeaders!==void 0&&(Bt=Object.keys(n.setHeaders).reduce((_a,nr)=>_a.set(nr,n.setHeaders[nr]),Bt)),n.setParams&&(lt=Object.keys(n.setParams).reduce((_a,nr)=>_a.set(nr,n.setParams[nr]),lt)),new t(e,i,z,{params:lt,headers:Bt,context:ga,reportProgress:Ve,responseType:r,withCredentials:Q,transferCache:x,keepalive:o,cache:s,priority:a,timeout:F,mode:l,redirect:d,credentials:u,referrer:m,integrity:_,referrerPolicy:g})}},Br=(function(t){return t[t.Sent=0]="Sent",t[t.UploadProgress=1]="UploadProgress",t[t.ResponseHeader=2]="ResponseHeader",t[t.DownloadProgress=3]="DownloadProgress",t[t.Response=4]="Response",t[t.User=5]="User",t})(Br||{}),Ho=class{headers;status;statusText;url;ok;type;redirected;responseType;constructor(n,e=200,i="OK"){this.headers=n.headers||new Ui,this.status=n.status!==void 0?n.status:e,this.statusText=n.statusText||i,this.url=n.url||null,this.redirected=n.redirected,this.responseType=n.responseType,this.ok=this.status>=200&&this.status<300}},md=class t extends Ho{constructor(n={}){super(n)}type=Br.ResponseHeader;clone(n={}){return new t({headers:n.headers||this.headers,status:n.status!==void 0?n.status:this.status,statusText:n.statusText||this.statusText,url:n.url||this.url||void 0})}},Ds=class t extends Ho{body;constructor(n={}){super(n),this.body=n.body!==void 0?n.body:null}type=Br.Response;clone(n={}){return new t({body:n.body!==void 0?n.body:this.body,headers:n.headers||this.headers,status:n.status!==void 0?n.status:this.status,statusText:n.statusText||this.statusText,url:n.url||this.url||void 0,redirected:n.redirected??this.redirected,responseType:n.responseType??this.responseType})}},Hi=class extends Ho{name="HttpErrorResponse";message;error;ok=!1;constructor(n){super(n,0,"Unknown Error"),this.status>=200&&this.status<300?this.message=`Http failure during parsing for ${n.url||"(unknown url)"}`:this.message=`Http failure response for ${n.url||"(unknown url)"}: ${n.status} ${n.statusText}`,this.error=n.error||null}},tT=200,nT=204;var iT=new y("");var rT=/^\)\]\}',?\n/;var oh=(()=>{class t{xhrFactory;tracingService=c(En,{optional:!0});constructor(e){this.xhrFactory=e}maybePropagateTrace(e){return this.tracingService?.propagate?this.tracingService.propagate(e):e}handle(e){if(e.method==="JSONP")throw new X(-2800,!1);let i=this.xhrFactory;return Ue(null).pipe(jn(()=>new ue(o=>{let a=i.build();if(a.open(e.method,e.urlWithParams),e.withCredentials&&(a.withCredentials=!0),e.headers.forEach((z,Q)=>a.setRequestHeader(z,Q.join(","))),e.headers.has(D0)||a.setRequestHeader(D0,eT),!e.headers.has(C0)){let z=e.detectContentTypeHeader();z!==null&&a.setRequestHeader(C0,z)}if(e.timeout&&(a.timeout=e.timeout),e.responseType){let z=e.responseType.toLowerCase();a.responseType=z!=="json"?z:"text"}let s=e.serializeBody(),l=null,d=()=>{if(l!==null)return l;let z=a.statusText||"OK",Q=new Ui(a.getAllResponseHeaders()),Ve=a.responseURL||e.url;return l=new md({headers:Q,status:a.status,statusText:z,url:Ve}),l},u=this.maybePropagateTrace(()=>{let{headers:z,status:Q,statusText:Ve,url:Bt}=d(),lt=null;Q!==nT&&(lt=typeof a.response>"u"?a.responseText:a.response),Q===0&&(Q=lt?tT:0);let ga=Q>=200&&Q<300;if(e.responseType==="json"&&typeof lt=="string"){let _a=lt;lt=lt.replace(rT,"");try{lt=lt!==""?JSON.parse(lt):null}catch(nr){lt=_a,ga&&(ga=!1,lt={error:nr,text:lt})}}ga?(o.next(new Ds({body:lt,headers:z,status:Q,statusText:Ve,url:Bt||void 0})),o.complete()):o.error(new Hi({error:lt,headers:z,status:Q,statusText:Ve,url:Bt||void 0}))}),m=this.maybePropagateTrace(z=>{let{url:Q}=d(),Ve=new Hi({error:z,status:a.status||0,statusText:a.statusText||"Unknown Error",url:Q||void 0});o.error(Ve)}),_=m;e.timeout&&(_=this.maybePropagateTrace(z=>{let{url:Q}=d(),Ve=new Hi({error:new DOMException("Request timed out","TimeoutError"),status:a.status||0,statusText:a.statusText||"Request timeout",url:Q||void 0});o.error(Ve)}));let g=!1,x=this.maybePropagateTrace(z=>{g||(o.next(d()),g=!0);let Q={type:Br.DownloadProgress,loaded:z.loaded};z.lengthComputable&&(Q.total=z.total),e.responseType==="text"&&a.responseText&&(Q.partialText=a.responseText),o.next(Q)}),F=this.maybePropagateTrace(z=>{let Q={type:Br.UploadProgress,loaded:z.loaded};z.lengthComputable&&(Q.total=z.total),o.next(Q)});return a.addEventListener("load",u),a.addEventListener("error",m),a.addEventListener("timeout",_),a.addEventListener("abort",m),e.reportProgress&&(a.addEventListener("progress",x),s!==null&&a.upload&&a.upload.addEventListener("progress",F)),a.send(s),o.next({type:Br.Sent}),()=>{a.removeEventListener("error",m),a.removeEventListener("abort",m),a.removeEventListener("load",u),a.removeEventListener("timeout",_),e.reportProgress&&(a.removeEventListener("progress",x),s!==null&&a.upload&&a.upload.removeEventListener("progress",F)),a.readyState!==a.DONE&&a.abort()}})))}static \u0275fac=function(i){return new(i||t)(H(Vr))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function oT(t,n){return n(t)}function aT(t,n,e){return(i,r)=>go(e,()=>n(i,o=>t(o,r)))}var ah=new y("",{factory:()=>[]}),E0=new y(""),M0=new y("",{factory:()=>!0});var sh=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:function(i){let r=null;return i?r=new(i||t):r=H(oh),r},providedIn:"root"})}return t})();var pd=(()=>{class t{backend;injector;chain=null;pendingTasks=c(za);contributeToStability=c(M0);constructor(e,i){this.backend=e,this.injector=i}handle(e){if(this.chain===null){let i=Array.from(new Set([...this.injector.get(ah),...this.injector.get(E0,[])]));this.chain=i.reduceRight((r,o)=>aT(r,o,this.injector),oT)}if(this.contributeToStability){let i=this.pendingTasks.add();return this.chain(e,r=>this.backend.handle(r)).pipe(Di(i))}else return this.chain(e,i=>this.backend.handle(i))}static \u0275fac=function(i){return new(i||t)(H(sh),H(Ye))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),lh=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:function(i){let r=null;return i?r=new(i||t):r=H(pd),r},providedIn:"root"})}return t})();function rh(t,n){return{body:n,headers:t.headers,context:t.context,observe:t.observe,params:t.params,reportProgress:t.reportProgress,responseType:t.responseType,withCredentials:t.withCredentials,credentials:t.credentials,transferCache:t.transferCache,timeout:t.timeout,keepalive:t.keepalive,priority:t.priority,cache:t.cache,mode:t.mode,redirect:t.redirect,integrity:t.integrity,referrer:t.referrer,referrerPolicy:t.referrerPolicy}}var ct=(()=>{class t{handler;constructor(e){this.handler=e}request(e,i,r={}){let o;if(e instanceof Bo)o=e;else{let l;r.headers instanceof Ui?l=r.headers:l=new Ui(r.headers);let d;r.params&&(r.params instanceof di?d=r.params:d=new di({fromObject:r.params})),o=new Bo(e,i,r.body!==void 0?r.body:null,{headers:l,context:r.context,params:d,reportProgress:r.reportProgress,responseType:r.responseType||"json",withCredentials:r.withCredentials,transferCache:r.transferCache,keepalive:r.keepalive,priority:r.priority,cache:r.cache,mode:r.mode,redirect:r.redirect,credentials:r.credentials,referrer:r.referrer,referrerPolicy:r.referrerPolicy,integrity:r.integrity,timeout:r.timeout})}let a=Ue(o).pipe(Qu(l=>this.handler.handle(l)));if(e instanceof Bo||r.observe==="events")return a;let s=a.pipe(Fe(l=>l instanceof Ds));switch(r.observe||"body"){case"body":switch(o.responseType){case"arraybuffer":return s.pipe(xe(l=>{if(l.body!==null&&!(l.body instanceof ArrayBuffer))throw new X(2806,!1);return l.body}));case"blob":return s.pipe(xe(l=>{if(l.body!==null&&!(l.body instanceof Blob))throw new X(2807,!1);return l.body}));case"text":return s.pipe(xe(l=>{if(l.body!==null&&typeof l.body!="string")throw new X(2808,!1);return l.body}));default:return s.pipe(xe(l=>l.body))}case"response":return s;default:throw new X(2809,!1)}}delete(e,i={}){return this.request("DELETE",e,i)}get(e,i={}){return this.request("GET",e,i)}head(e,i={}){return this.request("HEAD",e,i)}jsonp(e,i){return this.request("JSONP",e,{params:new di().append(i,"JSONP_CALLBACK"),observe:"body",responseType:"json"})}options(e,i={}){return this.request("OPTIONS",e,i)}patch(e,i,r={}){return this.request("PATCH",e,rh(r,i))}post(e,i,r={}){return this.request("POST",e,rh(r,i))}put(e,i,r={}){return this.request("PUT",e,rh(r,i))}static \u0275fac=function(i){return new(i||t)(H(lh))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var sT=new y("",{factory:()=>!0}),lT="XSRF-TOKEN",cT=new y("",{factory:()=>lT}),dT="X-XSRF-TOKEN",uT=new y("",{factory:()=>dT}),fT=(()=>{class t{cookieName=c(cT);doc=c(K);lastCookieString="";lastToken=null;parseCount=0;getToken(){let e=this.doc.cookie||"";return e!==this.lastCookieString&&(this.parseCount++,this.lastToken=gs(e,this.cookieName),this.lastCookieString=e),this.lastToken}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),I0=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:function(i){let r=null;return i?r=new(i||t):r=H(fT),r},providedIn:"root"})}return t})();function mT(t,n){if(!c(sT)||t.method==="GET"||t.method==="HEAD")return n(t);try{let r=c(Vo).href,{origin:o}=new URL(r),{origin:a}=new URL(t.url,o);if(o!==a)return n(t)}catch{return n(t)}let e=c(I0).getToken(),i=c(uT);return e!=null&&!t.headers.has(i)&&(t=t.clone({headers:t.headers.set(i,e)})),n(t)}var ch=(function(t){return t[t.Interceptors=0]="Interceptors",t[t.LegacyInterceptors=1]="LegacyInterceptors",t[t.CustomXsrfConfiguration=2]="CustomXsrfConfiguration",t[t.NoXsrfProtection=3]="NoXsrfProtection",t[t.JsonpSupport=4]="JsonpSupport",t[t.RequestsMadeViaParent=5]="RequestsMadeViaParent",t[t.Fetch=6]="Fetch",t})(ch||{});function pT(t,n){return{\u0275kind:t,\u0275providers:n}}function dh(...t){let n=[ct,pd,{provide:lh,useExisting:pd},{provide:sh,useFactory:()=>c(iT,{optional:!0})??c(oh)},{provide:ah,useValue:mT,multi:!0}];for(let e of t)n.push(...e.\u0275providers);return Dr(n)}function uh(t){return pT(ch.Interceptors,t.map(n=>({provide:ah,useValue:n,multi:!0})))}var jr=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:function(i){let r=null;return i?r=new(i||t):r=H(hT),r},providedIn:"root"})}return t})(),hT=(()=>{class t extends jr{_doc;constructor(e){super(),this._doc=e}sanitize(e,i){if(i==null)return null;switch(e){case it.NONE:return i;case it.HTML:return si(i,"HTML")?wn(i):Uc(this._doc,String(i)).toString();case it.STYLE:return si(i,"Style")?wn(i):i;case it.SCRIPT:if(si(i,"Script"))return wn(i);throw new X(5200,!1);case it.URL:return si(i,"URL")?wn(i):ts(String(i));case it.RESOURCE_URL:if(si(i,"ResourceURL"))return wn(i);throw new X(5201,!1);default:throw new X(5202,!1)}}bypassSecurityTrustHtml(e){return rp(e)}bypassSecurityTrustStyle(e){return op(e)}bypassSecurityTrustScript(e){return ap(e)}bypassSecurityTrustUrl(e){return sp(e)}bypassSecurityTrustResourceUrl(e){return lp(e)}static \u0275fac=function(i){return new(i||t)(H(K))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var zo=class t{_notice=C(null);retryNotice=this._notice.asReadonly();setRetrying(n,e){this._notice.set(`The AI is a bit busy right now\u2026 retrying (${n}/${e})`)}clear(){this._notice.set(null)}static \u0275fac=function(e){return new(e||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})};var fh=new Cs(()=>!1),gT=new y("RETRY_502_DELAYS",{providedIn:"root",factory:()=>[3e3,5e3,7e3,1e4]}),k0=(t,n)=>{if(!t.context.get(fh))return n(t);let e=c(gT),i=c(zo);return n(t).pipe(Xu({count:e.length,delay:(r,o)=>!(r instanceof Hi)||r.status!==502?Ea(()=>r):(i.setRetrying(o,e.length),pr(e[o-1]))}),Di(()=>i.clear()))};var T0={providers:[tm(),dh(uh([k0]))]};var mh;try{mh=typeof Intl<"u"&&Intl.v8BreakIterator}catch{mh=!1}var pe=(()=>{class t{_platformId=c(Fr);isBrowser=this._platformId?c0(this._platformId):typeof document=="object"&&!!document;EDGE=this.isBrowser&&/(edge)/i.test(navigator.userAgent);TRIDENT=this.isBrowser&&/(msie|trident)/i.test(navigator.userAgent);BLINK=this.isBrowser&&!!(window.chrome||mh)&&typeof CSS<"u"&&!this.EDGE&&!this.TRIDENT;WEBKIT=this.isBrowser&&/AppleWebKit/i.test(navigator.userAgent)&&!this.BLINK&&!this.EDGE&&!this.TRIDENT;IOS=this.isBrowser&&/iPad|iPhone|iPod/.test(navigator.userAgent)&&!("MSStream"in window);FIREFOX=this.isBrowser&&/(firefox|minefield)/i.test(navigator.userAgent);ANDROID=this.isBrowser&&/android/i.test(navigator.userAgent)&&!this.TRIDENT;SAFARI=this.isBrowser&&/safari/i.test(navigator.userAgent)&&this.WEBKIT;constructor(){}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var ph;function A0(){if(ph==null){let t=typeof document<"u"?document.head:null;ph=!!(t&&(t.createShadowRoot||t.attachShadow))}return ph}function hh(t){if(A0()){let n=t.getRootNode?t.getRootNode():null;if(typeof ShadowRoot<"u"&&ShadowRoot&&n instanceof ShadowRoot)return n}return null}function ui(){let t=typeof document<"u"&&document?document.activeElement:null;for(;t&&t.shadowRoot;){let n=t.shadowRoot.activeElement;if(n===t)break;t=n}return t}function pt(t){return t.composedPath?t.composedPath()[0]:t.target}function gh(){return typeof __karma__<"u"&&!!__karma__||typeof jasmine<"u"&&!!jasmine||typeof jest<"u"&&!!jest||typeof Mocha<"u"&&!!Mocha}var hd=new WeakMap,Ne=(()=>{class t{_appRef;_injector=c(W);_environmentInjector=c(Ye);load(e){let i=this._appRef=this._appRef||this._injector.get(tn),r=hd.get(i);r||(r={loaders:new Set,refs:[]},hd.set(i,r),i.onDestroy(()=>{hd.get(i)?.refs.forEach(o=>o.destroy()),hd.delete(i)})),r.loaders.has(e)||(r.loaders.add(e),r.refs.push(id(e,{environmentInjector:this._environmentInjector})))}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function Ke(t){return t==null?"":typeof t=="string"?t:`${t}px`}function $o(t){return Array.isArray(t)?t:[t]}function fi(t,n=0){return R0(t)?Number(t):arguments.length===2?n:0}function R0(t){return!isNaN(parseFloat(t))&&!isNaN(Number(t))}function Gt(t){return t instanceof P?t.nativeElement:t}var _T=new y("cdk-dir-doc",{providedIn:"root",factory:()=>c(K)}),bT=/^(ar|ckb|dv|he|iw|fa|nqo|ps|sd|ug|ur|yi|.*[-_](Adlm|Arab|Hebr|Nkoo|Rohg|Thaa))(?!.*[-_](Latn|Cyrl)($|-|_))($|-|_)/i;function O0(t){let n=t?.toLowerCase()||"";return n==="auto"&&typeof navigator<"u"&&navigator?.language?bT.test(navigator.language)?"rtl":"ltr":n==="rtl"?"rtl":"ltr"}var ze=(()=>{class t{get value(){return this.valueSignal()}valueSignal=C("ltr");change=new A;constructor(){let e=c(_T,{optional:!0});if(e){let i=e.body?e.body.dir:null,r=e.documentElement?e.documentElement.dir:null;this.valueSignal.set(O0(i||r||"ltr"))}}ngOnDestroy(){this.change.complete()}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var In=(function(t){return t[t.NORMAL=0]="NORMAL",t[t.NEGATED=1]="NEGATED",t[t.INVERTED=2]="INVERTED",t})(In||{}),gd,Hr;function _d(){if(Hr==null){if(typeof document!="object"||!document||typeof Element!="function"||!Element)return Hr=!1,Hr;if(document.documentElement?.style&&"scrollBehavior"in document.documentElement.style)Hr=!0;else{let t=Element.prototype.scrollTo;t?Hr=!/\{\s*\[native code\]\s*\}/.test(t.toString()):Hr=!1}}return Hr}function Wo(){if(typeof document!="object"||!document)return In.NORMAL;if(gd==null){let t=document.createElement("div"),n=t.style;t.dir="rtl",n.width="1px",n.overflow="auto",n.visibility="hidden",n.pointerEvents="none",n.position="absolute";let e=document.createElement("div"),i=e.style;i.width="2px",i.height="1px",t.appendChild(e),document.body.appendChild(t),gd=In.NORMAL,t.scrollLeft===0&&(t.scrollLeft=1,gd=t.scrollLeft===0?In.NEGATED:In.INVERTED),t.remove()}return gd}var he=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({})}return t})();var vT=20,zi=(()=>{class t{_ngZone=c(j);_platform=c(pe);_renderer=c(Qe).createRenderer(null,null);_cleanupGlobalListener;constructor(){}_scrolled=new M;_scrolledCount=0;scrollContainers=new Map;register(e){this.scrollContainers.has(e)||this.scrollContainers.set(e,e.elementScrolled().subscribe(()=>this._scrolled.next(e)))}deregister(e){let i=this.scrollContainers.get(e);i&&(i.unsubscribe(),this.scrollContainers.delete(e))}scrolled(e=vT){return this._platform.isBrowser?new ue(i=>{this._cleanupGlobalListener||(this._cleanupGlobalListener=this._ngZone.runOutsideAngular(()=>this._renderer.listen("document","scroll",()=>this._scrolled.next())));let r=e>0?this._scrolled.pipe(Ll(e)).subscribe(i):this._scrolled.subscribe(i);return this._scrolledCount++,()=>{r.unsubscribe(),this._scrolledCount--,this._scrolledCount||(this._cleanupGlobalListener?.(),this._cleanupGlobalListener=void 0)}}):Ue()}ngOnDestroy(){this._cleanupGlobalListener?.(),this._cleanupGlobalListener=void 0,this.scrollContainers.forEach((e,i)=>this.deregister(i)),this._scrolled.complete()}ancestorScrolled(e,i){let r=this.getAncestorScrollContainers(e);return this.scrolled(i).pipe(Fe(o=>!o||r.indexOf(o)>-1))}getAncestorScrollContainers(e){let i=[];return this.scrollContainers.forEach((r,o)=>{this._scrollableContainsElement(o,e)&&i.push(o)}),i}_scrollableContainsElement(e,i){let r=Gt(i),o=e.getElementRef().nativeElement;do if(r==o)return!0;while(r=r.parentElement);return!1}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),_h=(()=>{class t{elementRef=c(P);scrollDispatcher=c(zi);ngZone=c(j);dir=c(ze,{optional:!0});_scrollElement=this.elementRef.nativeElement;_destroyed=new M;_renderer=c(Re);_cleanupScroll;_elementScrolled=new M;constructor(){}ngOnInit(){this._cleanupScroll=this.ngZone.runOutsideAngular(()=>this._renderer.listen(this._scrollElement,"scroll",e=>this._elementScrolled.next(e))),this.scrollDispatcher.register(this)}ngOnDestroy(){this._cleanupScroll?.(),this._elementScrolled.complete(),this.scrollDispatcher.deregister(this),this._destroyed.next(),this._destroyed.complete()}elementScrolled(){return this._elementScrolled}getElementRef(){return this.elementRef}scrollTo(e){let i=this.elementRef.nativeElement,r=this.dir&&this.dir.value=="rtl";e.left==null&&(e.left=r?e.end:e.start),e.right==null&&(e.right=r?e.start:e.end),e.bottom!=null&&(e.top=i.scrollHeight-i.clientHeight-e.bottom),r&&Wo()!=In.NORMAL?(e.left!=null&&(e.right=i.scrollWidth-i.clientWidth-e.left),Wo()==In.INVERTED?e.left=e.right:Wo()==In.NEGATED&&(e.left=e.right?-e.right:e.right)):e.right!=null&&(e.left=i.scrollWidth-i.clientWidth-e.right),this._applyScrollToOptions(e)}_applyScrollToOptions(e){let i=this.elementRef.nativeElement;_d()?i.scrollTo(e):(e.top!=null&&(i.scrollTop=e.top),e.left!=null&&(i.scrollLeft=e.left))}measureScrollOffset(e){let i="left",r="right",o=this.elementRef.nativeElement;if(e=="top")return o.scrollTop;if(e=="bottom")return o.scrollHeight-o.clientHeight-o.scrollTop;let a=this.dir&&this.dir.value=="rtl";return e=="start"?e=a?r:i:e=="end"&&(e=a?i:r),a&&Wo()==In.INVERTED?e==i?o.scrollWidth-o.clientWidth-o.scrollLeft:o.scrollLeft:a&&Wo()==In.NEGATED?e==i?o.scrollLeft+o.scrollWidth-o.clientWidth:-o.scrollLeft:e==i?o.scrollLeft:o.scrollWidth-o.clientWidth-o.scrollLeft}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","cdk-scrollable",""],["","cdkScrollable",""]]})}return t})(),yT=20,mi=(()=>{class t{_platform=c(pe);_listeners;_viewportSize=null;_change=new M;_document=c(K);constructor(){let e=c(j),i=c(Qe).createRenderer(null,null);e.runOutsideAngular(()=>{if(this._platform.isBrowser){let r=o=>this._change.next(o);this._listeners=[i.listen("window","resize",r),i.listen("window","orientationchange",r)]}this.change().subscribe(()=>this._viewportSize=null)})}ngOnDestroy(){this._listeners?.forEach(e=>e()),this._change.complete()}getViewportSize(){this._viewportSize||this._updateViewportSize();let e={width:this._viewportSize.width,height:this._viewportSize.height};return this._platform.isBrowser||(this._viewportSize=null),e}getViewportRect(){let e=this.getViewportScrollPosition(),{width:i,height:r}=this.getViewportSize();return{top:e.top,left:e.left,bottom:e.top+r,right:e.left+i,height:r,width:i}}getViewportScrollPosition(){if(!this._platform.isBrowser)return{top:0,left:0};let e=this._document,i=this._getWindow(),r=e.documentElement,o=r.getBoundingClientRect(),a=-o.top||e.body?.scrollTop||i.scrollY||r.scrollTop||0,s=-o.left||e.body?.scrollLeft||i.scrollX||r.scrollLeft||0;return{top:a,left:s}}change(e=yT){return e>0?this._change.pipe(Ll(e)):this._change}_getWindow(){return this._document.defaultView||window}_updateViewportSize(){let e=this._getWindow();this._viewportSize=this._platform.isBrowser?{width:e.innerWidth,height:e.innerHeight}:{width:0,height:0}}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var Sn=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({})}return t})(),bh=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[he,Sn,he,Sn]})}return t})();var vh={},De=class t{_appId=c(Pi);static _infix=`a${Math.floor(Math.random()*1e5).toString()}`;getId(n,e=!1){return this._appId!=="ng"&&(n+=this._appId),vh.hasOwnProperty(n)||(vh[n]=0),`${n}${e?t._infix+"-":""}${vh[n]++}`}static \u0275fac=function(e){return new(e||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})};var xs=class{_attachedHost=null;attach(n){return this._attachedHost=n,n.attach(this)}detach(){let n=this._attachedHost;n!=null&&(this._attachedHost=null,n.detach())}get isAttached(){return this._attachedHost!=null}setAttachedHost(n){this._attachedHost=n}},Yt=class extends xs{component;viewContainerRef;injector;projectableNodes;bindings;constructor(n,e,i,r,o){super(),this.component=n,this.viewContainerRef=e,this.injector=i,this.projectableNodes=r,this.bindings=o||null}},sn=class extends xs{templateRef;viewContainerRef;context;injector;constructor(n,e,i,r){super(),this.templateRef=n,this.viewContainerRef=e,this.context=i,this.injector=r}get origin(){return this.templateRef.elementRef}attach(n,e=this.context){return this.context=e,super.attach(n)}detach(){return this.context=void 0,super.detach()}},yh=class extends xs{element;constructor(n){super(),this.element=n instanceof P?n.nativeElement:n}},$i=class{_attachedPortal=null;_disposeFn=null;_isDisposed=!1;hasAttached(){return!!this._attachedPortal}attach(n){if(n instanceof Yt)return this._attachedPortal=n,this.attachComponentPortal(n);if(n instanceof sn)return this._attachedPortal=n,this.attachTemplatePortal(n);if(this.attachDomPortal&&n instanceof yh)return this._attachedPortal=n,this.attachDomPortal(n)}attachDomPortal=null;detach(){this._attachedPortal&&(this._attachedPortal.setAttachedHost(null),this._attachedPortal=null),this._invokeDisposeFn()}dispose(){this.hasAttached()&&this.detach(),this._invokeDisposeFn(),this._isDisposed=!0}setDisposeFn(n){this._disposeFn=n}_invokeDisposeFn(){this._disposeFn&&(this._disposeFn(),this._disposeFn=null)}},ws=class extends $i{outletElement;_appRef;_defaultInjector;constructor(n,e,i){super(),this.outletElement=n,this._appRef=e,this._defaultInjector=i}attachComponentPortal(n){let e;if(n.viewContainerRef){let i=n.injector||n.viewContainerRef.injector,r=i.get(Fi,null,{optional:!0})||void 0;e=n.viewContainerRef.createComponent(n.component,{index:n.viewContainerRef.length,injector:i,ngModuleRef:r,projectableNodes:n.projectableNodes||void 0,bindings:n.bindings||void 0}),this.setDisposeFn(()=>e.destroy())}else{let i=this._appRef,r=n.injector||this._defaultInjector||W.NULL,o=r.get(Ye,i.injector);e=id(n.component,{elementInjector:r,environmentInjector:o,projectableNodes:n.projectableNodes||void 0,bindings:n.bindings||void 0}),i.attachView(e.hostView),this.setDisposeFn(()=>{i.viewCount>0&&i.detachView(e.hostView),e.destroy()})}return this.outletElement.appendChild(this._getComponentRootNode(e)),this._attachedPortal=n,e}attachTemplatePortal(n){let e=n.viewContainerRef,i=e.createEmbeddedView(n.templateRef,n.context,{injector:n.injector});return i.rootNodes.forEach(r=>this.outletElement.appendChild(r)),i.detectChanges(),this.setDisposeFn(()=>{let r=e.indexOf(i);r!==-1&&e.remove(r)}),this._attachedPortal=n,i}attachDomPortal=n=>{let e=n.element;e.parentNode;let i=this.outletElement.ownerDocument.createComment("dom-portal");e.parentNode.insertBefore(i,e),this.outletElement.appendChild(e),this._attachedPortal=n,super.setDisposeFn(()=>{i.parentNode&&i.parentNode.replaceChild(e,i)})};dispose(){super.dispose(),this.outletElement.remove()}_getComponentRootNode(n){return n.hostView.rootNodes[0]}};var kn=(()=>{class t extends $i{_moduleRef=c(Fi,{optional:!0});_document=c(K);_viewContainerRef=c(wt);_isInitialized=!1;_attachedRef=null;constructor(){super()}get portal(){return this._attachedPortal}set portal(e){this.hasAttached()&&!e&&!this._isInitialized||(this.hasAttached()&&super.detach(),e&&super.attach(e),this._attachedPortal=e||null)}attached=new A;get attachedRef(){return this._attachedRef}ngOnInit(){this._isInitialized=!0}ngOnDestroy(){super.dispose(),this._attachedRef=this._attachedPortal=null}attachComponentPortal(e){e.setAttachedHost(this);let i=e.viewContainerRef!=null?e.viewContainerRef:this._viewContainerRef,r=i.createComponent(e.component,{index:i.length,injector:e.injector||i.injector,projectableNodes:e.projectableNodes||void 0,ngModuleRef:this._moduleRef||void 0,bindings:e.bindings||void 0});return i!==this._viewContainerRef&&this._getRootNode().appendChild(r.hostView.rootNodes[0]),super.setDisposeFn(()=>r.destroy()),this._attachedPortal=e,this._attachedRef=r,this.attached.emit(r),r}attachTemplatePortal(e){e.setAttachedHost(this);let i=this._viewContainerRef.createEmbeddedView(e.templateRef,e.context,{injector:e.injector});return super.setDisposeFn(()=>this._viewContainerRef.clear()),this._attachedPortal=e,this._attachedRef=i,this.attached.emit(i),i}attachDomPortal=e=>{let i=e.element;i.parentNode;let r=this._document.createComment("dom-portal");e.setAttachedHost(this),i.parentNode.insertBefore(r,i),this._getRootNode().appendChild(i),this._attachedPortal=e,super.setDisposeFn(()=>{r.parentNode&&r.parentNode.replaceChild(i,r)})};_getRootNode(){let e=this._viewContainerRef.element.nativeElement;return e.nodeType===e.ELEMENT_NODE?e:e.parentNode}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","cdkPortalOutlet",""]],inputs:{portal:[0,"cdkPortalOutlet","portal"]},outputs:{attached:"attached"},exportAs:["cdkPortalOutlet"],features:[Ce]})}return t})(),Zn=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({})}return t})();function We(t,...n){return n.length?n.some(e=>t[e]):t.altKey||t.shiftKey||t.ctrlKey||t.metaKey}var N0=_d();function zr(t){return new bd(t.get(mi),t.get(K))}var bd=class{_viewportRuler;_previousHTMLStyles={top:"",left:""};_previousScrollPosition;_isEnabled=!1;_document;constructor(n,e){this._viewportRuler=n,this._document=e}attach(){}enable(){if(this._canBeEnabled()){let n=this._document.documentElement;this._previousScrollPosition=this._viewportRuler.getViewportScrollPosition(),this._previousHTMLStyles.left=n.style.left||"",this._previousHTMLStyles.top=n.style.top||"",n.style.left=Ke(-this._previousScrollPosition.left),n.style.top=Ke(-this._previousScrollPosition.top),n.classList.add("cdk-global-scrollblock"),this._isEnabled=!0}}disable(){if(this._isEnabled){let n=this._document.documentElement,e=this._document.body,i=n.style,r=e.style,o=i.scrollBehavior||"",a=r.scrollBehavior||"";this._isEnabled=!1,i.left=this._previousHTMLStyles.left,i.top=this._previousHTMLStyles.top,n.classList.remove("cdk-global-scrollblock"),N0&&(i.scrollBehavior=r.scrollBehavior="auto"),window.scroll(this._previousScrollPosition.left,this._previousScrollPosition.top),N0&&(i.scrollBehavior=o,r.scrollBehavior=a)}}_canBeEnabled(){if(this._document.documentElement.classList.contains("cdk-global-scrollblock")||this._isEnabled)return!1;let e=this._document.documentElement,i=this._viewportRuler.getViewportSize();return e.scrollHeight>i.height||e.scrollWidth>i.width}};function H0(t,n){return new vd(t.get(zi),t.get(j),t.get(mi),n)}var vd=class{_scrollDispatcher;_ngZone;_viewportRuler;_config;_scrollSubscription=null;_overlayRef;_initialScrollPosition;constructor(n,e,i,r){this._scrollDispatcher=n,this._ngZone=e,this._viewportRuler=i,this._config=r}attach(n){this._overlayRef,this._overlayRef=n}enable(){if(this._scrollSubscription)return;let n=this._scrollDispatcher.scrolled(0).pipe(Fe(e=>!e||!this._overlayRef.overlayElement.contains(e.getElementRef().nativeElement)));this._config&&this._config.threshold&&this._config.threshold>1?(this._initialScrollPosition=this._viewportRuler.getViewportScrollPosition().top,this._scrollSubscription=n.subscribe(()=>{let e=this._viewportRuler.getViewportScrollPosition().top;Math.abs(e-this._initialScrollPosition)>this._config.threshold?this._detach():this._overlayRef.updatePosition()})):this._scrollSubscription=n.subscribe(this._detach)}disable(){this._scrollSubscription&&(this._scrollSubscription.unsubscribe(),this._scrollSubscription=null)}detach(){this.disable(),this._overlayRef=null}_detach=()=>{this.disable(),this._overlayRef.hasAttached()&&this._ngZone.run(()=>this._overlayRef.detach())}};var Es=class{enable(){}disable(){}attach(){}};function Ch(t,n){return n.some(e=>{let i=t.bottom<e.top,r=t.top>e.bottom,o=t.right<e.left,a=t.left>e.right;return i||r||o||a})}function F0(t,n){return n.some(e=>{let i=t.top<e.top,r=t.bottom>e.bottom,o=t.left<e.left,a=t.right>e.right;return i||r||o||a})}function Kn(t,n){return new yd(t.get(zi),t.get(mi),t.get(j),n)}var yd=class{_scrollDispatcher;_viewportRuler;_ngZone;_config;_scrollSubscription=null;_overlayRef;constructor(n,e,i,r){this._scrollDispatcher=n,this._viewportRuler=e,this._ngZone=i,this._config=r}attach(n){this._overlayRef,this._overlayRef=n}enable(){if(!this._scrollSubscription){let n=this._config?this._config.scrollThrottle:0;this._scrollSubscription=this._scrollDispatcher.scrolled(n).subscribe(()=>{if(this._overlayRef.updatePosition(),this._config&&this._config.autoClose){let e=this._overlayRef.overlayElement.getBoundingClientRect(),{width:i,height:r}=this._viewportRuler.getViewportSize();Ch(e,[{width:i,height:r,bottom:r,right:i,top:0,left:0}])&&(this.disable(),this._ngZone.run(()=>this._overlayRef.detach()))}})}}disable(){this._scrollSubscription&&(this._scrollSubscription.unsubscribe(),this._scrollSubscription=null)}detach(){this.disable(),this._overlayRef=null}},U0=(()=>{class t{_injector=c(W);constructor(){}noop=()=>new Es;close=e=>H0(this._injector,e);block=()=>zr(this._injector);reposition=e=>Kn(this._injector,e);static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),ln=class{positionStrategy;scrollStrategy=new Es;panelClass="";hasBackdrop=!1;backdropClass="cdk-overlay-dark-backdrop";disableAnimations;width;height;minWidth;minHeight;maxWidth;maxHeight;direction;disposeOnNavigation=!1;usePopover;eventPredicate;constructor(n){if(n){let e=Object.keys(n);for(let i of e)n[i]!==void 0&&(this[i]=n[i])}}};var Cd=class{connectionPair;scrollableViewProperties;constructor(n,e){this.connectionPair=n,this.scrollableViewProperties=e}};var z0=(()=>{class t{_attachedOverlays=[];_document=c(K);_isAttached=!1;constructor(){}ngOnDestroy(){this.detach()}add(e){this.remove(e),this._attachedOverlays.push(e)}remove(e){let i=this._attachedOverlays.indexOf(e);i>-1&&this._attachedOverlays.splice(i,1),this._attachedOverlays.length===0&&this.detach()}canReceiveEvent(e,i,r){return r.observers.length<1?!1:e.eventPredicate?e.eventPredicate(i):!0}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),$0=(()=>{class t extends z0{_ngZone=c(j);_renderer=c(Qe).createRenderer(null,null);_cleanupKeydown;add(e){super.add(e),this._isAttached||(this._ngZone.runOutsideAngular(()=>{this._cleanupKeydown=this._renderer.listen("body","keydown",this._keydownListener)}),this._isAttached=!0)}detach(){this._isAttached&&(this._cleanupKeydown?.(),this._isAttached=!1)}_keydownListener=e=>{let i=this._attachedOverlays;for(let r=i.length-1;r>-1;r--){let o=i[r];if(this.canReceiveEvent(o,e,o._keydownEvents)){this._ngZone.run(()=>o._keydownEvents.next(e));break}}};static \u0275fac=(()=>{let e;return function(r){return(e||(e=$t(t)))(r||t)}})();static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),W0=(()=>{class t extends z0{_platform=c(pe);_ngZone=c(j);_renderer=c(Qe).createRenderer(null,null);_cursorOriginalValue;_cursorStyleIsSet=!1;_pointerDownEventTarget=null;_cleanups;add(e){if(super.add(e),!this._isAttached){let i=this._document.body,r={capture:!0},o=this._renderer;this._cleanups=this._ngZone.runOutsideAngular(()=>[o.listen(i,"pointerdown",this._pointerDownListener,r),o.listen(i,"click",this._clickListener,r),o.listen(i,"auxclick",this._clickListener,r),o.listen(i,"contextmenu",this._clickListener,r)]),this._platform.IOS&&!this._cursorStyleIsSet&&(this._cursorOriginalValue=i.style.cursor,i.style.cursor="pointer",this._cursorStyleIsSet=!0),this._isAttached=!0}}detach(){this._isAttached&&(this._cleanups?.forEach(e=>e()),this._cleanups=void 0,this._platform.IOS&&this._cursorStyleIsSet&&(this._document.body.style.cursor=this._cursorOriginalValue,this._cursorStyleIsSet=!1),this._isAttached=!1)}_pointerDownListener=e=>{this._pointerDownEventTarget=pt(e)};_clickListener=e=>{let i=pt(e),r=e.type==="click"&&this._pointerDownEventTarget?this._pointerDownEventTarget:i;this._pointerDownEventTarget=null;let o=this._attachedOverlays.slice();for(let a=o.length-1;a>-1;a--){let s=o[a],l=s._outsidePointerEvents;if(!(!s.hasAttached()||!this.canReceiveEvent(s,e,l))){if(P0(s.overlayElement,i)||P0(s.overlayElement,r))break;this._ngZone?this._ngZone.run(()=>l.next(e)):l.next(e)}}};static \u0275fac=(()=>{let e;return function(r){return(e||(e=$t(t)))(r||t)}})();static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function P0(t,n){let e=typeof ShadowRoot<"u"&&ShadowRoot,i=n;for(;i;){if(i===t)return!0;i=e&&i instanceof ShadowRoot?i.host:i.parentNode}return!1}var G0=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["ng-component"]],hostAttrs:["cdk-overlay-style-loader",""],decls:0,vars:0,template:function(i,r){},styles:[`.cdk-overlay-container, .cdk-global-overlay-wrapper {
  pointer-events: none;
  top: 0;
  left: 0;
  height: 100%;
  width: 100%;
}

.cdk-overlay-container {
  position: fixed;
}
@layer cdk-overlay {
  .cdk-overlay-container {
    z-index: 1000;
  }
}
.cdk-overlay-container:empty {
  display: none;
}

.cdk-global-overlay-wrapper {
  display: flex;
  position: absolute;
}
@layer cdk-overlay {
  .cdk-global-overlay-wrapper {
    z-index: 1000;
  }
}

.cdk-overlay-pane {
  position: absolute;
  pointer-events: auto;
  box-sizing: border-box;
  display: flex;
  max-width: 100%;
  max-height: 100%;
}
@layer cdk-overlay {
  .cdk-overlay-pane {
    z-index: 1000;
  }
}

.cdk-overlay-backdrop {
  position: absolute;
  top: 0;
  bottom: 0;
  left: 0;
  right: 0;
  pointer-events: auto;
  -webkit-tap-highlight-color: transparent;
  opacity: 0;
  touch-action: manipulation;
}
@layer cdk-overlay {
  .cdk-overlay-backdrop {
    z-index: 1000;
    transition: opacity 400ms cubic-bezier(0.25, 0.8, 0.25, 1);
  }
}
@media (prefers-reduced-motion) {
  .cdk-overlay-backdrop {
    transition-duration: 1ms;
  }
}

.cdk-overlay-backdrop-showing {
  opacity: 1;
}
@media (forced-colors: active) {
  .cdk-overlay-backdrop-showing {
    opacity: 0.6;
  }
}

@layer cdk-overlay {
  .cdk-overlay-dark-backdrop {
    background: rgba(0, 0, 0, 0.32);
  }
}

.cdk-overlay-transparent-backdrop {
  transition: visibility 1ms linear, opacity 1ms linear;
  visibility: hidden;
  opacity: 1;
}
.cdk-overlay-transparent-backdrop.cdk-overlay-backdrop-showing, .cdk-high-contrast-active .cdk-overlay-transparent-backdrop {
  opacity: 0;
  visibility: visible;
}

.cdk-overlay-backdrop-noop-animation {
  transition: none;
}

.cdk-overlay-connected-position-bounding-box {
  position: absolute;
  display: flex;
  flex-direction: column;
  min-width: 1px;
  min-height: 1px;
}
@layer cdk-overlay {
  .cdk-overlay-connected-position-bounding-box {
    z-index: 1000;
  }
}

.cdk-global-scrollblock {
  position: fixed;
  width: 100%;
  overflow-y: scroll;
}

.cdk-overlay-popover {
  background: none;
  border: none;
  padding: 0;
  outline: 0;
  overflow: visible;
  position: fixed;
  pointer-events: none;
  white-space: normal;
  color: inherit;
  text-decoration: none;
  width: 100%;
  height: 100%;
  inset: auto;
  top: 0;
  left: 0;
}
.cdk-overlay-popover::backdrop {
  display: none;
}
.cdk-overlay-popover .cdk-overlay-backdrop {
  position: fixed;
  z-index: auto;
}
`],encapsulation:2,changeDetection:0})}return t})(),xd=(()=>{class t{_platform=c(pe);_containerElement;_document=c(K);_styleLoader=c(Ne);constructor(){}ngOnDestroy(){this._containerElement?.remove()}getContainerElement(){return this._loadStyles(),this._containerElement||this._createContainer(),this._containerElement}_createContainer(){let e="cdk-overlay-container";if(this._platform.isBrowser||gh()){let r=this._document.querySelectorAll(`.${e}[platform="server"], .${e}[platform="test"]`);for(let o=0;o<r.length;o++)r[o].remove()}let i=this._document.createElement("div");i.classList.add(e),gh()?i.setAttribute("platform","test"):this._platform.isBrowser||i.setAttribute("platform","server"),this._document.body.appendChild(i),this._containerElement=i}_loadStyles(){this._styleLoader.load(G0)}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),Dh=class{_renderer;_ngZone;element;_cleanupClick;_cleanupTransitionEnd;_fallbackTimeout;constructor(n,e,i,r){this._renderer=e,this._ngZone=i,this.element=n.createElement("div"),this.element.classList.add("cdk-overlay-backdrop"),this._cleanupClick=e.listen(this.element,"click",r)}detach(){this._ngZone.runOutsideAngular(()=>{let n=this.element;clearTimeout(this._fallbackTimeout),this._cleanupTransitionEnd?.(),this._cleanupTransitionEnd=this._renderer.listen(n,"transitionend",this.dispose),this._fallbackTimeout=setTimeout(this.dispose,500),n.style.pointerEvents="none",n.classList.remove("cdk-overlay-backdrop-showing")})}dispose=()=>{clearTimeout(this._fallbackTimeout),this._cleanupClick?.(),this._cleanupTransitionEnd?.(),this._cleanupClick=this._cleanupTransitionEnd=this._fallbackTimeout=void 0,this.element.remove()}};function xh(t){return t&&t.nodeType===1}var Go=class{_portalOutlet;_host;_pane;_config;_ngZone;_keyboardDispatcher;_document;_location;_outsideClickDispatcher;_animationsDisabled;_injector;_renderer;_backdropClick=new M;_attachments=new M;_detachments=new M;_positionStrategy;_scrollStrategy;_locationChanges=de.EMPTY;_backdropRef=null;_detachContentMutationObserver;_detachContentAfterRenderRef;_disposed=!1;_previousHostParent;_keydownEvents=new M;_outsidePointerEvents=new M;_afterNextRenderRef;constructor(n,e,i,r,o,a,s,l,d,u=!1,m,_){this._portalOutlet=n,this._host=e,this._pane=i,this._config=r,this._ngZone=o,this._keyboardDispatcher=a,this._document=s,this._location=l,this._outsideClickDispatcher=d,this._animationsDisabled=u,this._injector=m,this._renderer=_,r.scrollStrategy&&(this._scrollStrategy=r.scrollStrategy,this._scrollStrategy.attach(this)),this._positionStrategy=r.positionStrategy}get overlayElement(){return this._pane}get backdropElement(){return this._backdropRef?.element||null}get hostElement(){return this._host}get eventPredicate(){return this._config?.eventPredicate||null}attach(n){if(this._disposed)return null;this._attachHost();let e=this._portalOutlet.attach(n);return this._positionStrategy?.attach(this),this._updateStackingOrder(),this._updateElementSize(),this._updateElementDirection(),this._scrollStrategy&&this._scrollStrategy.enable(),this._afterNextRenderRef?.destroy(),this._afterNextRenderRef=Xe(()=>{this.hasAttached()&&this.updatePosition()},{injector:this._injector}),this._togglePointerEvents(!0),this._config.hasBackdrop&&this._attachBackdrop(),this._config.panelClass&&this._toggleClasses(this._pane,this._config.panelClass,!0),this._attachments.next(),this._completeDetachContent(),this._keyboardDispatcher.add(this),this._config.disposeOnNavigation&&(this._locationChanges=this._location.subscribe(()=>this.dispose())),this._outsideClickDispatcher.add(this),typeof e?.onDestroy=="function"&&e.onDestroy(()=>{this.hasAttached()&&this._ngZone.runOutsideAngular(()=>Promise.resolve().then(()=>this.detach()))}),e}detach(){if(!this.hasAttached())return;this.detachBackdrop(),this._togglePointerEvents(!1),this._positionStrategy&&this._positionStrategy.detach&&this._positionStrategy.detach(),this._scrollStrategy&&this._scrollStrategy.disable();let n=this._portalOutlet.detach();return this._detachments.next(),this._completeDetachContent(),this._keyboardDispatcher.remove(this),this._detachContentWhenEmpty(),this._locationChanges.unsubscribe(),this._outsideClickDispatcher.remove(this),n}dispose(){if(this._disposed)return;let n=this.hasAttached();this._positionStrategy&&this._positionStrategy.dispose(),this._disposeScrollStrategy(),this._backdropRef?.dispose(),this._locationChanges.unsubscribe(),this._keyboardDispatcher.remove(this),this._portalOutlet.dispose(),this._attachments.complete(),this._backdropClick.complete(),this._keydownEvents.complete(),this._outsidePointerEvents.complete(),this._outsideClickDispatcher.remove(this),this._host?.remove(),this._afterNextRenderRef?.destroy(),this._previousHostParent=this._pane=this._host=this._backdropRef=null,n&&this._detachments.next(),this._detachments.complete(),this._completeDetachContent(),this._disposed=!0}hasAttached(){return this._portalOutlet.hasAttached()}backdropClick(){return this._backdropClick}attachments(){return this._attachments}detachments(){return this._detachments}keydownEvents(){return this._keydownEvents}outsidePointerEvents(){return this._outsidePointerEvents}getConfig(){return this._config}updatePosition(){this._positionStrategy&&this._positionStrategy.apply()}updatePositionStrategy(n){n!==this._positionStrategy&&(this._positionStrategy&&this._positionStrategy.dispose(),this._positionStrategy=n,this.hasAttached()&&(n.attach(this),this.updatePosition()))}updateSize(n){this._config=I(I({},this._config),n),this._updateElementSize()}setDirection(n){this._config=le(I({},this._config),{direction:n}),this._updateElementDirection()}addPanelClass(n){this._pane&&this._toggleClasses(this._pane,n,!0)}removePanelClass(n){this._pane&&this._toggleClasses(this._pane,n,!1)}getDirection(){let n=this._config.direction;return n?typeof n=="string"?n:n.value:"ltr"}updateScrollStrategy(n){n!==this._scrollStrategy&&(this._disposeScrollStrategy(),this._scrollStrategy=n,this.hasAttached()&&(n.attach(this),n.enable()))}_updateElementDirection(){this._host.setAttribute("dir",this.getDirection())}_updateElementSize(){if(!this._pane)return;let n=this._pane.style;n.width=Ke(this._config.width),n.height=Ke(this._config.height),n.minWidth=Ke(this._config.minWidth),n.minHeight=Ke(this._config.minHeight),n.maxWidth=Ke(this._config.maxWidth),n.maxHeight=Ke(this._config.maxHeight)}_togglePointerEvents(n){this._pane.style.pointerEvents=n?"":"none"}_attachHost(){if(!this._host.parentElement){let n=this._config.usePopover?this._positionStrategy?.getPopoverInsertionPoint?.():null;xh(n)?n.after(this._host):n?.type==="parent"?n.element.appendChild(this._host):this._previousHostParent?.appendChild(this._host)}if(this._config.usePopover)try{this._host.showPopover()}catch{}}_attachBackdrop(){let n="cdk-overlay-backdrop-showing";this._backdropRef?.dispose(),this._backdropRef=new Dh(this._document,this._renderer,this._ngZone,e=>{this._backdropClick.next(e)}),this._animationsDisabled&&this._backdropRef.element.classList.add("cdk-overlay-backdrop-noop-animation"),this._config.backdropClass&&this._toggleClasses(this._backdropRef.element,this._config.backdropClass,!0),this._config.usePopover?this._host.prepend(this._backdropRef.element):this._host.parentElement.insertBefore(this._backdropRef.element,this._host),!this._animationsDisabled&&typeof requestAnimationFrame<"u"?this._ngZone.runOutsideAngular(()=>{requestAnimationFrame(()=>this._backdropRef?.element.classList.add(n))}):this._backdropRef.element.classList.add(n)}_updateStackingOrder(){!this._config.usePopover&&this._host.nextSibling&&this._host.parentNode.appendChild(this._host)}detachBackdrop(){this._animationsDisabled?(this._backdropRef?.dispose(),this._backdropRef=null):this._backdropRef?.detach()}_toggleClasses(n,e,i){let r=$o(e||[]).filter(o=>!!o);r.length&&(i?n.classList.add(...r):n.classList.remove(...r))}_detachContentWhenEmpty(){let n=!1;try{this._detachContentAfterRenderRef=Xe(()=>{n=!0,this._detachContent()},{injector:this._injector})}catch(e){if(n)throw e;this._detachContent()}globalThis.MutationObserver&&this._pane&&(this._detachContentMutationObserver||=new globalThis.MutationObserver(()=>{this._detachContent()}),this._detachContentMutationObserver.observe(this._pane,{childList:!0}))}_detachContent(){(!this._pane||!this._host||this._pane.children.length===0)&&(this._pane&&this._config.panelClass&&this._toggleClasses(this._pane,this._config.panelClass,!1),this._host&&this._host.parentElement&&(this._previousHostParent=this._host.parentElement,this._host.remove()),this._completeDetachContent())}_completeDetachContent(){this._detachContentAfterRenderRef?.destroy(),this._detachContentAfterRenderRef=void 0,this._detachContentMutationObserver?.disconnect()}_disposeScrollStrategy(){let n=this._scrollStrategy;n?.disable(),n?.detach?.()}},L0="cdk-overlay-connected-position-bounding-box",DT=/([A-Za-z%]+)$/;function Wi(t,n){return new Ms(n,t.get(mi),t.get(K),t.get(pe),t.get(xd))}var Ms=class{_viewportRuler;_document;_platform;_overlayContainer;_overlayRef;_isInitialRender=!1;_lastBoundingBoxSize={width:0,height:0};_isPushed=!1;_canPush=!0;_growAfterOpen=!1;_hasFlexibleDimensions=!0;_positionLocked=!1;_originRect;_overlayRect;_viewportRect;_containerRect;_viewportMargin=0;_scrollables=[];_preferredPositions=[];_origin;_pane;_isDisposed=!1;_boundingBox=null;_lastPosition=null;_lastScrollVisibility=null;_positionChanges=new M;_resizeSubscription=de.EMPTY;_offsetX=0;_offsetY=0;_transformOriginSelector;_appliedPanelClasses=[];_previousPushAmount=null;_popoverLocation="global";positionChanges=this._positionChanges;get positions(){return this._preferredPositions}constructor(n,e,i,r,o){this._viewportRuler=e,this._document=i,this._platform=r,this._overlayContainer=o,this.setOrigin(n)}attach(n){this._overlayRef&&this._overlayRef,this._validatePositions(),n.hostElement.classList.add(L0),this._overlayRef=n,this._boundingBox=n.hostElement,this._pane=n.overlayElement,this._isDisposed=!1,this._isInitialRender=!0,this._lastPosition=null,this._resizeSubscription.unsubscribe(),this._resizeSubscription=this._viewportRuler.change().subscribe(()=>{this._isInitialRender=!0,this.apply()})}apply(){if(this._isDisposed||!this._platform.isBrowser)return;if(!this._isInitialRender&&this._positionLocked&&this._lastPosition){this.reapplyLastPosition();return}this._clearPanelClasses(),this._resetOverlayElementStyles(),this._resetBoundingBoxStyles(),this._viewportRect=this._getNarrowedViewportRect(),this._originRect=this._getOriginRect(),this._overlayRect=this._pane.getBoundingClientRect(),this._containerRect=this._getContainerRect();let n=this._originRect,e=this._overlayRect,i=this._viewportRect,r=this._containerRect,o=[],a;for(let s of this._preferredPositions){let l=this._getOriginPoint(n,r,s),d=this._getOverlayPoint(l,e,s),u=this._getOverlayFit(d,e,i,s);if(u.isCompletelyWithinViewport){this._isPushed=!1,this._applyPosition(s,l);return}if(this._canFitWithFlexibleDimensions(u,d,i)){o.push({position:s,origin:l,overlayRect:e,boundingBoxRect:this._calculateBoundingBoxRect(l,s)});continue}(!a||a.overlayFit.visibleArea<u.visibleArea)&&(a={overlayFit:u,overlayPoint:d,originPoint:l,position:s,overlayRect:e})}if(o.length){let s=null,l=-1;for(let d of o){let u=d.boundingBoxRect.width*d.boundingBoxRect.height*(d.position.weight||1);u>l&&(l=u,s=d)}this._isPushed=!1,this._applyPosition(s.position,s.origin);return}if(this._canPush){this._isPushed=!0,this._applyPosition(a.position,a.originPoint);return}this._applyPosition(a.position,a.originPoint)}detach(){this._clearPanelClasses(),this._lastPosition=null,this._previousPushAmount=null,this._resizeSubscription.unsubscribe()}dispose(){this._isDisposed||(this._boundingBox&&Ur(this._boundingBox.style,{top:"",left:"",right:"",bottom:"",height:"",width:"",alignItems:"",justifyContent:""}),this._pane&&this._resetOverlayElementStyles(),this._overlayRef&&this._overlayRef.hostElement.classList.remove(L0),this.detach(),this._positionChanges.complete(),this._overlayRef=this._boundingBox=null,this._isDisposed=!0)}reapplyLastPosition(){if(this._isDisposed||!this._platform.isBrowser)return;let n=this._lastPosition;n?(this._originRect=this._getOriginRect(),this._overlayRect=this._pane.getBoundingClientRect(),this._viewportRect=this._getNarrowedViewportRect(),this._containerRect=this._getContainerRect(),this._applyPosition(n,this._getOriginPoint(this._originRect,this._containerRect,n))):this.apply()}withScrollableContainers(n){return this._scrollables=n,this}withPositions(n){return this._preferredPositions=n,n.indexOf(this._lastPosition)===-1&&(this._lastPosition=null),this._validatePositions(),this}withViewportMargin(n){return this._viewportMargin=n,this}withFlexibleDimensions(n=!0){return this._hasFlexibleDimensions=n,this}withGrowAfterOpen(n=!0){return this._growAfterOpen=n,this}withPush(n=!0){return this._canPush=n,this}withLockedPosition(n=!0){return this._positionLocked=n,this}setOrigin(n){return this._origin=n,this}withDefaultOffsetX(n){return this._offsetX=n,this}withDefaultOffsetY(n){return this._offsetY=n,this}withTransformOriginOn(n){return this._transformOriginSelector=n,this}withPopoverLocation(n){return this._popoverLocation=n,this}getPopoverInsertionPoint(){return this._popoverLocation==="global"?null:this._popoverLocation!=="inline"?this._popoverLocation:this._origin instanceof P?this._origin.nativeElement:xh(this._origin)?this._origin:null}_getOriginPoint(n,e,i){let r;if(i.originX=="center")r=n.left+n.width/2;else{let a=this._isRtl()?n.right:n.left,s=this._isRtl()?n.left:n.right;r=i.originX=="start"?a:s}e.left<0&&(r-=e.left);let o;return i.originY=="center"?o=n.top+n.height/2:o=i.originY=="top"?n.top:n.bottom,e.top<0&&(o-=e.top),{x:r,y:o}}_getOverlayPoint(n,e,i){let r;i.overlayX=="center"?r=-e.width/2:i.overlayX==="start"?r=this._isRtl()?-e.width:0:r=this._isRtl()?0:-e.width;let o;return i.overlayY=="center"?o=-e.height/2:o=i.overlayY=="top"?0:-e.height,{x:n.x+r,y:n.y+o}}_getOverlayFit(n,e,i,r){let o=B0(e),{x:a,y:s}=n,l=this._getOffset(r,"x"),d=this._getOffset(r,"y");l&&(a+=l),d&&(s+=d);let u=0-a,m=a+o.width-i.width,_=0-s,g=s+o.height-i.height,x=this._subtractOverflows(o.width,u,m),F=this._subtractOverflows(o.height,_,g),z=x*F;return{visibleArea:z,isCompletelyWithinViewport:o.width*o.height===z,fitsInViewportVertically:F===o.height,fitsInViewportHorizontally:x==o.width}}_canFitWithFlexibleDimensions(n,e,i){if(this._hasFlexibleDimensions){let r=i.bottom-e.y,o=i.right-e.x,a=V0(this._overlayRef.getConfig().minHeight),s=V0(this._overlayRef.getConfig().minWidth),l=n.fitsInViewportVertically||a!=null&&a<=r,d=n.fitsInViewportHorizontally||s!=null&&s<=o;return l&&d}return!1}_pushOverlayOnScreen(n,e,i){if(this._previousPushAmount&&this._positionLocked)return{x:n.x+this._previousPushAmount.x,y:n.y+this._previousPushAmount.y};let r=B0(e),o=this._viewportRect,a=Math.max(n.x+r.width-o.width,0),s=Math.max(n.y+r.height-o.height,0),l=Math.max(o.top-i.top-n.y,0),d=Math.max(o.left-i.left-n.x,0),u=0,m=0;return r.width<=o.width?u=d||-a:u=n.x<this._getViewportMarginStart()?o.left-i.left-n.x:0,r.height<=o.height?m=l||-s:m=n.y<this._getViewportMarginTop()?o.top-i.top-n.y:0,this._previousPushAmount={x:u,y:m},{x:n.x+u,y:n.y+m}}_applyPosition(n,e){if(this._setTransformOrigin(n),this._setOverlayElementStyles(e,n),this._setBoundingBoxStyles(e,n),n.panelClass&&this._addPanelClasses(n.panelClass),this._positionChanges.observers.length){let i=this._getScrollVisibility();if(n!==this._lastPosition||!this._lastScrollVisibility||!xT(this._lastScrollVisibility,i)){let r=new Cd(n,i);this._positionChanges.next(r)}this._lastScrollVisibility=i}this._lastPosition=n,this._isInitialRender=!1}_setTransformOrigin(n){if(!this._transformOriginSelector)return;let e=this._boundingBox.querySelectorAll(this._transformOriginSelector),i,r=n.overlayY;n.overlayX==="center"?i="center":this._isRtl()?i=n.overlayX==="start"?"right":"left":i=n.overlayX==="start"?"left":"right";for(let o=0;o<e.length;o++)e[o].style.transformOrigin=`${i} ${r}`}_calculateBoundingBoxRect(n,e){let i=this._viewportRect,r=this._isRtl(),o,a,s;if(e.overlayY==="top")a=n.y,o=i.height-a+this._getViewportMarginBottom();else if(e.overlayY==="bottom")s=i.height-n.y+this._getViewportMarginTop()+this._getViewportMarginBottom(),o=i.height-s+this._getViewportMarginTop();else{let g=Math.min(i.bottom-n.y+i.top,n.y),x=this._lastBoundingBoxSize.height;o=g*2,a=n.y-g,o>x&&!this._isInitialRender&&!this._growAfterOpen&&(a=n.y-x/2)}let l=e.overlayX==="start"&&!r||e.overlayX==="end"&&r,d=e.overlayX==="end"&&!r||e.overlayX==="start"&&r,u,m,_;if(d)_=i.width-n.x+this._getViewportMarginStart()+this._getViewportMarginEnd(),u=n.x-this._getViewportMarginStart();else if(l)m=n.x,u=i.right-n.x-this._getViewportMarginEnd();else{let g=Math.min(i.right-n.x+i.left,n.x),x=this._lastBoundingBoxSize.width;u=g*2,m=n.x-g,u>x&&!this._isInitialRender&&!this._growAfterOpen&&(m=n.x-x/2)}return{top:a,left:m,bottom:s,right:_,width:u,height:o}}_setBoundingBoxStyles(n,e){let i=this._calculateBoundingBoxRect(n,e);!this._isInitialRender&&!this._growAfterOpen&&(i.height=Math.min(i.height,this._lastBoundingBoxSize.height),i.width=Math.min(i.width,this._lastBoundingBoxSize.width));let r={};if(this._hasExactPosition())r.top=r.left="0",r.bottom=r.right="auto",r.maxHeight=r.maxWidth="",r.width=r.height="100%";else{let o=this._overlayRef.getConfig().maxHeight,a=this._overlayRef.getConfig().maxWidth;r.width=Ke(i.width),r.height=Ke(i.height),r.top=Ke(i.top)||"auto",r.bottom=Ke(i.bottom)||"auto",r.left=Ke(i.left)||"auto",r.right=Ke(i.right)||"auto",e.overlayX==="center"?r.alignItems="center":r.alignItems=e.overlayX==="end"?"flex-end":"flex-start",e.overlayY==="center"?r.justifyContent="center":r.justifyContent=e.overlayY==="bottom"?"flex-end":"flex-start",o&&(r.maxHeight=Ke(o)),a&&(r.maxWidth=Ke(a))}this._lastBoundingBoxSize=i,Ur(this._boundingBox.style,r)}_resetBoundingBoxStyles(){Ur(this._boundingBox.style,{top:"0",left:"0",right:"0",bottom:"0",height:"",width:"",alignItems:"",justifyContent:""})}_resetOverlayElementStyles(){Ur(this._pane.style,{top:"",left:"",bottom:"",right:"",position:"",transform:""})}_setOverlayElementStyles(n,e){let i={},r=this._hasExactPosition(),o=this._hasFlexibleDimensions,a=this._overlayRef.getConfig();if(r){let u=this._viewportRuler.getViewportScrollPosition();Ur(i,this._getExactOverlayY(e,n,u)),Ur(i,this._getExactOverlayX(e,n,u))}else i.position="static";let s="",l=this._getOffset(e,"x"),d=this._getOffset(e,"y");l&&(s+=`translateX(${l}px) `),d&&(s+=`translateY(${d}px)`),i.transform=s.trim(),a.maxHeight&&(r?i.maxHeight=Ke(a.maxHeight):o&&(i.maxHeight="")),a.maxWidth&&(r?i.maxWidth=Ke(a.maxWidth):o&&(i.maxWidth="")),Ur(this._pane.style,i)}_getExactOverlayY(n,e,i){let r={top:"",bottom:""},o=this._getOverlayPoint(e,this._overlayRect,n);if(this._isPushed&&(o=this._pushOverlayOnScreen(o,this._overlayRect,i)),n.overlayY==="bottom"){let a=this._document.documentElement.clientHeight;r.bottom=`${a-(o.y+this._overlayRect.height)}px`}else r.top=Ke(o.y);return r}_getExactOverlayX(n,e,i){let r={left:"",right:""},o=this._getOverlayPoint(e,this._overlayRect,n);this._isPushed&&(o=this._pushOverlayOnScreen(o,this._overlayRect,i));let a;if(this._isRtl()?a=n.overlayX==="end"?"left":"right":a=n.overlayX==="end"?"right":"left",a==="right"){let s=this._document.documentElement.clientWidth;r.right=`${s-(o.x+this._overlayRect.width)}px`}else r.left=Ke(o.x);return r}_getScrollVisibility(){let n=this._getOriginRect(),e=this._pane.getBoundingClientRect(),i=this._scrollables.map(r=>r.getElementRef().nativeElement.getBoundingClientRect());return{isOriginClipped:F0(n,i),isOriginOutsideView:Ch(n,i),isOverlayClipped:F0(e,i),isOverlayOutsideView:Ch(e,i)}}_subtractOverflows(n,...e){return e.reduce((i,r)=>i-Math.max(r,0),n)}_getNarrowedViewportRect(){let n=this._document.documentElement.clientWidth,e=this._document.documentElement.clientHeight,i=this._viewportRuler.getViewportScrollPosition();return{top:i.top+this._getViewportMarginTop(),left:i.left+this._getViewportMarginStart(),right:i.left+n-this._getViewportMarginEnd(),bottom:i.top+e-this._getViewportMarginBottom(),width:n-this._getViewportMarginStart()-this._getViewportMarginEnd(),height:e-this._getViewportMarginTop()-this._getViewportMarginBottom()}}_isRtl(){return this._overlayRef.getDirection()==="rtl"}_hasExactPosition(){return!this._hasFlexibleDimensions||this._isPushed}_getOffset(n,e){return e==="x"?n.offsetX==null?this._offsetX:n.offsetX:n.offsetY==null?this._offsetY:n.offsetY}_validatePositions(){}_addPanelClasses(n){this._pane&&$o(n).forEach(e=>{e!==""&&this._appliedPanelClasses.indexOf(e)===-1&&(this._appliedPanelClasses.push(e),this._pane.classList.add(e))})}_clearPanelClasses(){this._pane&&(this._appliedPanelClasses.forEach(n=>{this._pane.classList.remove(n)}),this._appliedPanelClasses=[])}_getViewportMarginStart(){return typeof this._viewportMargin=="number"?this._viewportMargin:this._viewportMargin?.start??0}_getViewportMarginEnd(){return typeof this._viewportMargin=="number"?this._viewportMargin:this._viewportMargin?.end??0}_getViewportMarginTop(){return typeof this._viewportMargin=="number"?this._viewportMargin:this._viewportMargin?.top??0}_getViewportMarginBottom(){return typeof this._viewportMargin=="number"?this._viewportMargin:this._viewportMargin?.bottom??0}_getOriginRect(){let n=this._origin;if(n instanceof P)return n.nativeElement.getBoundingClientRect();if(n instanceof Element)return n.getBoundingClientRect();let e=n.width||0,i=n.height||0;return{top:n.y,bottom:n.y+i,left:n.x,right:n.x+e,height:i,width:e}}_getContainerRect(){let n=this._overlayRef.getConfig().usePopover&&this._popoverLocation!=="global",e=this._overlayContainer.getContainerElement();n&&(e.style.display="block");let i=e.getBoundingClientRect();return n&&(e.style.display=""),i}};function Ur(t,n){for(let e in n)n.hasOwnProperty(e)&&(t[e]=n[e]);return t}function V0(t){if(typeof t!="number"&&t!=null){let[n,e]=t.split(DT);return!e||e==="px"?parseFloat(n):null}return t||null}function B0(t){return{top:Math.floor(t.top),right:Math.floor(t.right),bottom:Math.floor(t.bottom),left:Math.floor(t.left),width:Math.floor(t.width),height:Math.floor(t.height)}}function xT(t,n){return t===n?!0:t.isOriginClipped===n.isOriginClipped&&t.isOriginOutsideView===n.isOriginOutsideView&&t.isOverlayClipped===n.isOverlayClipped&&t.isOverlayOutsideView===n.isOverlayOutsideView}var j0="cdk-global-overlay-wrapper";function pi(t){return new Dd}var Dd=class{_overlayRef;_cssPosition="static";_topOffset="";_bottomOffset="";_alignItems="";_xPosition="";_xOffset="";_width="";_height="";_isDisposed=!1;attach(n){let e=n.getConfig();this._overlayRef=n,this._width&&!e.width&&n.updateSize({width:this._width}),this._height&&!e.height&&n.updateSize({height:this._height}),n.hostElement.classList.add(j0),this._isDisposed=!1}top(n=""){return this._bottomOffset="",this._topOffset=n,this._alignItems="flex-start",this}left(n=""){return this._xOffset=n,this._xPosition="left",this}bottom(n=""){return this._topOffset="",this._bottomOffset=n,this._alignItems="flex-end",this}right(n=""){return this._xOffset=n,this._xPosition="right",this}start(n=""){return this._xOffset=n,this._xPosition="start",this}end(n=""){return this._xOffset=n,this._xPosition="end",this}width(n=""){return this._overlayRef?this._overlayRef.updateSize({width:n}):this._width=n,this}height(n=""){return this._overlayRef?this._overlayRef.updateSize({height:n}):this._height=n,this}centerHorizontally(n=""){return this.left(n),this._xPosition="center",this}centerVertically(n=""){return this.top(n),this._alignItems="center",this}apply(){if(!this._overlayRef||!this._overlayRef.hasAttached())return;let n=this._overlayRef.overlayElement.style,e=this._overlayRef.hostElement.style,i=this._overlayRef.getConfig(),{width:r,height:o,maxWidth:a,maxHeight:s}=i,l=(r==="100%"||r==="100vw")&&(!a||a==="100%"||a==="100vw"),d=(o==="100%"||o==="100vh")&&(!s||s==="100%"||s==="100vh"),u=this._xPosition,m=this._xOffset,_=this._overlayRef.getConfig().direction==="rtl",g="",x="",F="";l?F="flex-start":u==="center"?(F="center",_?x=m:g=m):_?u==="left"||u==="end"?(F="flex-end",g=m):(u==="right"||u==="start")&&(F="flex-start",x=m):u==="left"||u==="start"?(F="flex-start",g=m):(u==="right"||u==="end")&&(F="flex-end",x=m),n.position=this._cssPosition,n.marginLeft=l?"0":g,n.marginTop=d?"0":this._topOffset,n.marginBottom=this._bottomOffset,n.marginRight=l?"0":x,e.justifyContent=F,e.alignItems=d?"flex-start":this._alignItems}dispose(){if(this._isDisposed||!this._overlayRef)return;let n=this._overlayRef.overlayElement.style,e=this._overlayRef.hostElement,i=e.style;e.classList.remove(j0),i.justifyContent=i.alignItems=n.marginTop=n.marginBottom=n.marginLeft=n.marginRight=n.position="",this._overlayRef=null,this._isDisposed=!0}},Y0=(()=>{class t{_injector=c(W);constructor(){}global(){return pi()}flexibleConnectedTo(e){return Wi(this._injector,e)}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),Is=new y("OVERLAY_DEFAULT_CONFIG");function cn(t,n){t.get(Ne).load(G0);let e=t.get(xd),i=t.get(K),r=t.get(De),o=t.get(tn),a=t.get(ze),s=t.get(Re,null,{optional:!0})||t.get(Qe).createRenderer(null,null),l=new ln(n),d=t.get(Is,null,{optional:!0})?.usePopover??!0;l.direction=l.direction||a.value,"showPopover"in i.body?l.usePopover=n?.usePopover??d:l.usePopover=!1;let u=i.createElement("div"),m=i.createElement("div");u.id=r.getId("cdk-overlay-"),u.classList.add("cdk-overlay-pane"),m.appendChild(u),l.usePopover&&(m.setAttribute("popover","manual"),m.classList.add("cdk-overlay-popover"));let _=l.usePopover?l.positionStrategy?.getPopoverInsertionPoint?.():null;return xh(_)?_.after(m):_?.type==="parent"?_.element.appendChild(m):e.getContainerElement().appendChild(m),new Go(new ws(u,o,t),m,u,l,t.get(j),t.get($0),i,t.get(od),t.get(W0),n?.disableAnimations??t.get(es,null,{optional:!0})==="NoopAnimations",t.get(Ye),s)}var q0=(()=>{class t{scrollStrategies=c(U0);_positionBuilder=c(Y0);_injector=c(W);constructor(){}create(e){return cn(this._injector,e)}position(){return this._positionBuilder}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),wT=[{originX:"start",originY:"bottom",overlayX:"start",overlayY:"top"},{originX:"start",originY:"top",overlayX:"start",overlayY:"bottom"},{originX:"end",originY:"top",overlayX:"end",overlayY:"bottom"},{originX:"end",originY:"bottom",overlayX:"end",overlayY:"top"}],ET=new y("cdk-connected-overlay-scroll-strategy",{providedIn:"root",factory:()=>{let t=c(W);return()=>Kn(t)}}),Yo=(()=>{class t{elementRef=c(P);constructor(){}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","cdk-overlay-origin",""],["","overlay-origin",""],["","cdkOverlayOrigin",""]],exportAs:["cdkOverlayOrigin"]})}return t})(),Z0=new y("cdk-connected-overlay-default-config"),wd=(()=>{class t{_dir=c(ze,{optional:!0});_injector=c(W);_overlayRef;_templatePortal;_backdropSubscription=de.EMPTY;_attachSubscription=de.EMPTY;_detachSubscription=de.EMPTY;_positionSubscription=de.EMPTY;_offsetX;_offsetY;_position;_scrollStrategyFactory=c(ET);_ngZone=c(j);origin;positions;positionStrategy;get offsetX(){return this._offsetX}set offsetX(e){this._offsetX=e,this._position&&this._updatePositionStrategy(this._position)}get offsetY(){return this._offsetY}set offsetY(e){this._offsetY=e,this._position&&this._updatePositionStrategy(this._position)}width;height;minWidth;minHeight;backdropClass;panelClass;viewportMargin=0;scrollStrategy;open=!1;disableClose=!1;transformOriginSelector;hasBackdrop=!1;lockPosition=!1;flexibleDimensions=!1;growAfterOpen=!1;push=!1;disposeOnNavigation=!1;usePopover;matchWidth=!1;set _config(e){typeof e!="string"&&this._assignConfig(e)}backdropClick=new A;positionChange=new A;attach=new A;detach=new A;overlayKeydown=new A;overlayOutsideClick=new A;constructor(){let e=c(ft),i=c(wt),r=c(Z0,{optional:!0}),o=c(Is,{optional:!0});this.usePopover=o?.usePopover===!1?null:"global",this._templatePortal=new sn(e,i),this.scrollStrategy=this._scrollStrategyFactory(),r&&this._assignConfig(r)}get overlayRef(){return this._overlayRef}get dir(){return this._dir?this._dir.value:"ltr"}ngOnDestroy(){this._attachSubscription.unsubscribe(),this._detachSubscription.unsubscribe(),this._backdropSubscription.unsubscribe(),this._positionSubscription.unsubscribe(),this._overlayRef?.dispose()}ngOnChanges(e){this._position&&(this._updatePositionStrategy(this._position),this._overlayRef?.updateSize({width:this._getWidth(),minWidth:this.minWidth,height:this.height,minHeight:this.minHeight}),e.origin&&this.open&&this._position.apply()),e.open&&(this.open?this.attachOverlay():this.detachOverlay())}_createOverlay(){(!this.positions||!this.positions.length)&&(this.positions=wT);let e=this._overlayRef=cn(this._injector,this._buildConfig());this._attachSubscription=e.attachments().subscribe(()=>this.attach.emit()),this._detachSubscription=e.detachments().subscribe(()=>this.detach.emit()),e.keydownEvents().subscribe(i=>{this.overlayKeydown.next(i),i.keyCode===27&&!this.disableClose&&!We(i)&&(i.preventDefault(),this.detachOverlay())}),this._overlayRef.outsidePointerEvents().subscribe(i=>{let r=this._getOriginElement(),o=pt(i);(!r||r!==o&&!r.contains(o))&&this.overlayOutsideClick.next(i)})}_buildConfig(){let e=this._position=this.positionStrategy||this._createPositionStrategy(),i=new ln({direction:this._dir||"ltr",positionStrategy:e,scrollStrategy:this.scrollStrategy,hasBackdrop:this.hasBackdrop,disposeOnNavigation:this.disposeOnNavigation,usePopover:!!this.usePopover});return(this.height||this.height===0)&&(i.height=this.height),(this.minWidth||this.minWidth===0)&&(i.minWidth=this.minWidth),(this.minHeight||this.minHeight===0)&&(i.minHeight=this.minHeight),this.backdropClass&&(i.backdropClass=this.backdropClass),this.panelClass&&(i.panelClass=this.panelClass),i}_updatePositionStrategy(e){let i=this.positions.map(r=>({originX:r.originX,originY:r.originY,overlayX:r.overlayX,overlayY:r.overlayY,offsetX:r.offsetX||this.offsetX,offsetY:r.offsetY||this.offsetY,panelClass:r.panelClass||void 0}));return e.setOrigin(this._getOrigin()).withPositions(i).withFlexibleDimensions(this.flexibleDimensions).withPush(this.push).withGrowAfterOpen(this.growAfterOpen).withViewportMargin(this.viewportMargin).withLockedPosition(this.lockPosition).withTransformOriginOn(this.transformOriginSelector).withPopoverLocation(this.usePopover===null?"global":this.usePopover)}_createPositionStrategy(){let e=Wi(this._injector,this._getOrigin());return this._updatePositionStrategy(e),e}_getOrigin(){return this.origin instanceof Yo?this.origin.elementRef:this.origin}_getOriginElement(){return this.origin instanceof Yo?this.origin.elementRef.nativeElement:this.origin instanceof P?this.origin.nativeElement:typeof Element<"u"&&this.origin instanceof Element?this.origin:null}_getWidth(){return this.width?this.width:this.matchWidth?this._getOriginElement()?.getBoundingClientRect?.().width:void 0}attachOverlay(){this._overlayRef||this._createOverlay();let e=this._overlayRef;e.getConfig().hasBackdrop=this.hasBackdrop,e.updateSize({width:this._getWidth()}),e.hasAttached()||e.attach(this._templatePortal),this.hasBackdrop?this._backdropSubscription=e.backdropClick().subscribe(i=>this.backdropClick.emit(i)):this._backdropSubscription.unsubscribe(),this._positionSubscription.unsubscribe(),this.positionChange.observers.length>0&&(this._positionSubscription=this._position.positionChanges.pipe(ef(()=>this.positionChange.observers.length>0)).subscribe(i=>{this._ngZone.run(()=>this.positionChange.emit(i)),this.positionChange.observers.length===0&&this._positionSubscription.unsubscribe()})),this.open=!0}detachOverlay(){this._overlayRef?.detach(),this._backdropSubscription.unsubscribe(),this._positionSubscription.unsubscribe(),this.open=!1}_assignConfig(e){this.origin=e.origin??this.origin,this.positions=e.positions??this.positions,this.positionStrategy=e.positionStrategy??this.positionStrategy,this.offsetX=e.offsetX??this.offsetX,this.offsetY=e.offsetY??this.offsetY,this.width=e.width??this.width,this.height=e.height??this.height,this.minWidth=e.minWidth??this.minWidth,this.minHeight=e.minHeight??this.minHeight,this.backdropClass=e.backdropClass??this.backdropClass,this.panelClass=e.panelClass??this.panelClass,this.viewportMargin=e.viewportMargin??this.viewportMargin,this.scrollStrategy=e.scrollStrategy??this.scrollStrategy,this.disableClose=e.disableClose??this.disableClose,this.transformOriginSelector=e.transformOriginSelector??this.transformOriginSelector,this.hasBackdrop=e.hasBackdrop??this.hasBackdrop,this.lockPosition=e.lockPosition??this.lockPosition,this.flexibleDimensions=e.flexibleDimensions??this.flexibleDimensions,this.growAfterOpen=e.growAfterOpen??this.growAfterOpen,this.push=e.push??this.push,this.disposeOnNavigation=e.disposeOnNavigation??this.disposeOnNavigation,this.usePopover=e.usePopover??this.usePopover,this.matchWidth=e.matchWidth??this.matchWidth}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","cdk-connected-overlay",""],["","connected-overlay",""],["","cdkConnectedOverlay",""]],inputs:{origin:[0,"cdkConnectedOverlayOrigin","origin"],positions:[0,"cdkConnectedOverlayPositions","positions"],positionStrategy:[0,"cdkConnectedOverlayPositionStrategy","positionStrategy"],offsetX:[0,"cdkConnectedOverlayOffsetX","offsetX"],offsetY:[0,"cdkConnectedOverlayOffsetY","offsetY"],width:[0,"cdkConnectedOverlayWidth","width"],height:[0,"cdkConnectedOverlayHeight","height"],minWidth:[0,"cdkConnectedOverlayMinWidth","minWidth"],minHeight:[0,"cdkConnectedOverlayMinHeight","minHeight"],backdropClass:[0,"cdkConnectedOverlayBackdropClass","backdropClass"],panelClass:[0,"cdkConnectedOverlayPanelClass","panelClass"],viewportMargin:[0,"cdkConnectedOverlayViewportMargin","viewportMargin"],scrollStrategy:[0,"cdkConnectedOverlayScrollStrategy","scrollStrategy"],open:[0,"cdkConnectedOverlayOpen","open"],disableClose:[0,"cdkConnectedOverlayDisableClose","disableClose"],transformOriginSelector:[0,"cdkConnectedOverlayTransformOriginOn","transformOriginSelector"],hasBackdrop:[2,"cdkConnectedOverlayHasBackdrop","hasBackdrop",U],lockPosition:[2,"cdkConnectedOverlayLockPosition","lockPosition",U],flexibleDimensions:[2,"cdkConnectedOverlayFlexibleDimensions","flexibleDimensions",U],growAfterOpen:[2,"cdkConnectedOverlayGrowAfterOpen","growAfterOpen",U],push:[2,"cdkConnectedOverlayPush","push",U],disposeOnNavigation:[2,"cdkConnectedOverlayDisposeOnNavigation","disposeOnNavigation",U],usePopover:[0,"cdkConnectedOverlayUsePopover","usePopover"],matchWidth:[2,"cdkConnectedOverlayMatchWidth","matchWidth",U],_config:[0,"cdkConnectedOverlay","_config"]},outputs:{backdropClick:"backdropClick",positionChange:"positionChange",attach:"attach",detach:"detach",overlayKeydown:"overlayKeydown",overlayOutsideClick:"overlayOutsideClick"},exportAs:["cdkConnectedOverlay"],features:[je]})}return t})(),Lt=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({providers:[q0],imports:[he,Zn,bh,bh]})}return t})();function $r(t){return t.buttons===0||t.detail===0}function Wr(t){let n=t.touches&&t.touches[0]||t.changedTouches&&t.changedTouches[0];return!!n&&n.identifier===-1&&(n.radiusX==null||n.radiusX===1)&&(n.radiusY==null||n.radiusY===1)}var Ss;function K0(){if(Ss==null&&typeof window<"u")try{window.addEventListener("test",null,Object.defineProperty({},"passive",{get:()=>Ss=!0}))}finally{Ss=Ss||!1}return Ss}function qo(t){return K0()?t:!!t.capture}var Q0=new y("cdk-input-modality-detector-options"),X0={ignoreKeys:[18,17,224,91,16]},J0=650,wh={passive:!0,capture:!0},eC=(()=>{class t{_platform=c(pe);_listenerCleanups;modalityDetected;modalityChanged;get mostRecentModality(){return this._modality.value}_mostRecentTarget=null;_modality=new cr(null);_options;_lastTouchMs=0;_onKeydown=e=>{this._options?.ignoreKeys?.some(i=>i===e.keyCode)||(this._modality.next("keyboard"),this._mostRecentTarget=pt(e))};_onMousedown=e=>{Date.now()-this._lastTouchMs<J0||(this._modality.next($r(e)?"keyboard":"mouse"),this._mostRecentTarget=pt(e))};_onTouchstart=e=>{if(Wr(e)){this._modality.next("keyboard");return}this._lastTouchMs=Date.now(),this._modality.next("touch"),this._mostRecentTarget=pt(e)};constructor(){let e=c(j),i=c(K),r=c(Q0,{optional:!0});if(this._options=I(I({},X0),r),this.modalityDetected=this._modality.pipe(Sa(1)),this.modalityChanged=this.modalityDetected.pipe(Bl()),this._platform.isBrowser){let o=c(Qe).createRenderer(null,null);this._listenerCleanups=e.runOutsideAngular(()=>[o.listen(i,"keydown",this._onKeydown,wh),o.listen(i,"mousedown",this._onMousedown,wh),o.listen(i,"touchstart",this._onTouchstart,wh)])}}ngOnDestroy(){this._modality.complete(),this._listenerCleanups?.forEach(e=>e())}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),ks=(function(t){return t[t.IMMEDIATE=0]="IMMEDIATE",t[t.EVENTUAL=1]="EVENTUAL",t})(ks||{}),tC=new y("cdk-focus-monitor-default-options"),Ed=qo({passive:!0,capture:!0}),qt=(()=>{class t{_ngZone=c(j);_platform=c(pe);_inputModalityDetector=c(eC);_origin=null;_lastFocusOrigin=null;_windowFocused=!1;_windowFocusTimeoutId;_originTimeoutId;_originFromTouchInteraction=!1;_elementInfo=new Map;_monitoredElementCount=0;_rootNodeFocusListenerCount=new Map;_detectionMode;_windowFocusListener=()=>{this._windowFocused=!0,this._windowFocusTimeoutId=setTimeout(()=>this._windowFocused=!1)};_document=c(K);_stopInputModalityDetector=new M;constructor(){let e=c(tC,{optional:!0});this._detectionMode=e?.detectionMode||ks.IMMEDIATE}_rootNodeFocusAndBlurListener=e=>{let i=pt(e);for(let r=i;r;r=r.parentElement)e.type==="focus"?this._onFocus(e,r):this._onBlur(e,r)};monitor(e,i=!1){let r=Gt(e);if(!this._platform.isBrowser||r.nodeType!==1)return Ue();let o=hh(r)||this._document,a=this._elementInfo.get(r);if(a)return i&&(a.checkChildren=!0),a.subject;let s={checkChildren:i,subject:new M,rootNode:o};return this._elementInfo.set(r,s),this._registerGlobalListeners(s),s.subject}stopMonitoring(e){let i=Gt(e),r=this._elementInfo.get(i);r&&(r.subject.complete(),this._setClasses(i),this._elementInfo.delete(i),this._removeGlobalListeners(r))}focusVia(e,i,r){let o=Gt(e),a=this._document.activeElement;o===a?this._getClosestElementsInfo(o).forEach(([s,l])=>this._originChanged(s,i,l)):(this._setOrigin(i),typeof o.focus=="function"&&o.focus(r))}ngOnDestroy(){this._elementInfo.forEach((e,i)=>this.stopMonitoring(i))}_getWindow(){return this._document.defaultView||window}_getFocusOrigin(e){return this._origin?this._originFromTouchInteraction?this._shouldBeAttributedToTouch(e)?"touch":"program":this._origin:this._windowFocused&&this._lastFocusOrigin?this._lastFocusOrigin:e&&this._isLastInteractionFromInputLabel(e)?"mouse":"program"}_shouldBeAttributedToTouch(e){return this._detectionMode===ks.EVENTUAL||!!e?.contains(this._inputModalityDetector._mostRecentTarget)}_setClasses(e,i){e.classList.toggle("cdk-focused",!!i),e.classList.toggle("cdk-touch-focused",i==="touch"),e.classList.toggle("cdk-keyboard-focused",i==="keyboard"),e.classList.toggle("cdk-mouse-focused",i==="mouse"),e.classList.toggle("cdk-program-focused",i==="program")}_setOrigin(e,i=!1){this._ngZone.runOutsideAngular(()=>{if(this._origin=e,this._originFromTouchInteraction=e==="touch"&&i,this._detectionMode===ks.IMMEDIATE){clearTimeout(this._originTimeoutId);let r=this._originFromTouchInteraction?J0:1;this._originTimeoutId=setTimeout(()=>this._origin=null,r)}})}_onFocus(e,i){let r=this._elementInfo.get(i),o=pt(e);!r||!r.checkChildren&&i!==o||this._originChanged(i,this._getFocusOrigin(o),r)}_onBlur(e,i){let r=this._elementInfo.get(i);!r||r.checkChildren&&e.relatedTarget instanceof Node&&i.contains(e.relatedTarget)||(this._setClasses(i),this._emitOrigin(r,null))}_emitOrigin(e,i){e.subject.observers.length&&this._ngZone.run(()=>e.subject.next(i))}_registerGlobalListeners(e){if(!this._platform.isBrowser)return;let i=e.rootNode,r=this._rootNodeFocusListenerCount.get(i)||0;r||this._ngZone.runOutsideAngular(()=>{i.addEventListener("focus",this._rootNodeFocusAndBlurListener,Ed),i.addEventListener("blur",this._rootNodeFocusAndBlurListener,Ed)}),this._rootNodeFocusListenerCount.set(i,r+1),++this._monitoredElementCount===1&&(this._ngZone.runOutsideAngular(()=>{this._getWindow().addEventListener("focus",this._windowFocusListener)}),this._inputModalityDetector.modalityDetected.pipe(Se(this._stopInputModalityDetector)).subscribe(o=>{this._setOrigin(o,!0)}))}_removeGlobalListeners(e){let i=e.rootNode;if(this._rootNodeFocusListenerCount.has(i)){let r=this._rootNodeFocusListenerCount.get(i);r>1?this._rootNodeFocusListenerCount.set(i,r-1):(i.removeEventListener("focus",this._rootNodeFocusAndBlurListener,Ed),i.removeEventListener("blur",this._rootNodeFocusAndBlurListener,Ed),this._rootNodeFocusListenerCount.delete(i))}--this._monitoredElementCount||(this._getWindow().removeEventListener("focus",this._windowFocusListener),this._stopInputModalityDetector.next(),clearTimeout(this._windowFocusTimeoutId),clearTimeout(this._originTimeoutId))}_originChanged(e,i,r){this._setClasses(e,i),this._emitOrigin(r,i),this._lastFocusOrigin=i}_getClosestElementsInfo(e){let i=[];return this._elementInfo.forEach((r,o)=>{(o===e||r.checkChildren&&o.contains(e))&&i.push([o,r])}),i}_isLastInteractionFromInputLabel(e){let{_mostRecentTarget:i,mostRecentModality:r}=this._inputModalityDetector;if(r!=="mouse"||!i||i===e||e.nodeName!=="INPUT"&&e.nodeName!=="TEXTAREA"||e.disabled)return!1;let o=e.labels;if(o){for(let a=0;a<o.length;a++)if(o[a].contains(i))return!0}return!1}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),Eh=(()=>{class t{_elementRef=c(P);_focusMonitor=c(qt);_monitorSubscription;_focusOrigin=null;cdkFocusChange=new A;constructor(){}get focusOrigin(){return this._focusOrigin}ngAfterViewInit(){let e=this._elementRef.nativeElement;this._monitorSubscription=this._focusMonitor.monitor(e,e.nodeType===1&&e.hasAttribute("cdkMonitorSubtreeFocus")).subscribe(i=>{this._focusOrigin=i,this.cdkFocusChange.emit(i)})}ngOnDestroy(){this._focusMonitor.stopMonitoring(this._elementRef),this._monitorSubscription?.unsubscribe()}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","cdkMonitorElementFocus",""],["","cdkMonitorSubtreeFocus",""]],outputs:{cdkFocusChange:"cdkFocusChange"},exportAs:["cdkMonitorFocus"]})}return t})();var Qn=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["ng-component"]],exportAs:["cdkVisuallyHidden"],decls:0,vars:0,template:function(i,r){},styles:[`.cdk-visually-hidden {
  border: 0;
  clip: rect(0 0 0 0);
  height: 1px;
  margin: -1px;
  overflow: hidden;
  padding: 0;
  position: absolute;
  width: 1px;
  white-space: nowrap;
  outline: 0;
  -webkit-appearance: none;
  -moz-appearance: none;
  left: 0;
}
[dir=rtl] .cdk-visually-hidden {
  left: auto;
  right: 0;
}
`],encapsulation:2,changeDetection:0})}return t})(),Md;function MT(){if(Md===void 0&&(Md=null,typeof window<"u")){let t=window;t.trustedTypes!==void 0&&(Md=t.trustedTypes.createPolicy("angular#components",{createHTML:n=>n}))}return Md}function Gr(t){return MT()?.createHTML(t)||t}function nC(t,n,e){let i=e.sanitize(it.HTML,n);t.innerHTML=Gr(i||"")}var iC=new Set,Yr,Zo=(()=>{class t{_platform=c(pe);_nonce=c(Pr,{optional:!0});_matchMedia;constructor(){this._matchMedia=this._platform.isBrowser&&window.matchMedia?window.matchMedia.bind(window):ST}matchMedia(e){return(this._platform.WEBKIT||this._platform.BLINK)&&IT(e,this._nonce),this._matchMedia(e)}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function IT(t,n){if(!iC.has(t))try{Yr||(Yr=document.createElement("style"),n&&Yr.setAttribute("nonce",n),Yr.setAttribute("type","text/css"),document.head.appendChild(Yr)),Yr.sheet&&(Yr.sheet.insertRule(`@media ${t} {body{ }}`,0),iC.add(t))}catch(e){console.error(e)}}function ST(t){return{matches:t==="all"||t==="",media:t,addListener:()=>{},removeListener:()=>{}}}var Ts=(()=>{class t{_mediaMatcher=c(Zo);_zone=c(j);_queries=new Map;_destroySubject=new M;constructor(){}ngOnDestroy(){this._destroySubject.next(),this._destroySubject.complete()}isMatched(e){return rC($o(e)).some(r=>this._registerQuery(r).mql.matches)}observe(e){let r=rC($o(e)).map(a=>this._registerQuery(a).observable),o=Ku(r);return o=uo(o.pipe(bt(1)),o.pipe(Sa(1),Ma(0))),o.pipe(xe(a=>{let s={matches:!1,breakpoints:{}};return a.forEach(({matches:l,query:d})=>{s.matches=s.matches||l,s.breakpoints[d]=l}),s}))}_registerQuery(e){if(this._queries.has(e))return this._queries.get(e);let i=this._mediaMatcher.matchMedia(e),o={observable:new ue(a=>{let s=l=>this._zone.run(()=>a.next(l));return i.addListener(s),()=>{i.removeListener(s)}}).pipe(Ge(i),xe(({matches:a})=>({query:e,matches:a})),Se(this._destroySubject)),mql:i};return this._queries.set(e,o),o}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function rC(t){return t.map(n=>n.split(",")).reduce((n,e)=>n.concat(e)).map(n=>n.trim())}var kT=(()=>{class t{create(e){return typeof MutationObserver>"u"?null:new MutationObserver(e)}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var Id=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({providers:[kT]})}return t})();var Sh=(()=>{class t{_platform=c(pe);constructor(){}isDisabled(e){return e.hasAttribute("disabled")}isVisible(e){return AT(e)&&getComputedStyle(e).visibility==="visible"}isTabbable(e){if(!this._platform.isBrowser)return!1;let i=TT(BT(e));if(i&&(oC(i)===-1||!this.isVisible(i)))return!1;let r=e.nodeName.toLowerCase(),o=oC(e);return e.hasAttribute("contenteditable")?o!==-1:r==="iframe"||r==="object"||this._platform.WEBKIT&&this._platform.IOS&&!LT(e)?!1:r==="audio"?e.hasAttribute("controls")?o!==-1:!1:r==="video"?o===-1?!1:o!==null?!0:this._platform.FIREFOX||e.hasAttribute("controls"):e.tabIndex>=0}isFocusable(e,i){return VT(e)&&!this.isDisabled(e)&&(i?.ignoreVisibility||this.isVisible(e))}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function TT(t){try{return t.frameElement}catch{return null}}function AT(t){return!!(t.offsetWidth||t.offsetHeight||typeof t.getClientRects=="function"&&t.getClientRects().length)}function RT(t){let n=t.nodeName.toLowerCase();return n==="input"||n==="select"||n==="button"||n==="textarea"}function OT(t){return FT(t)&&t.type=="hidden"}function NT(t){return PT(t)&&t.hasAttribute("href")}function FT(t){return t.nodeName.toLowerCase()=="input"}function PT(t){return t.nodeName.toLowerCase()=="a"}function lC(t){if(!t.hasAttribute("tabindex")||t.tabIndex===void 0)return!1;let n=t.getAttribute("tabindex");return!!(n&&!isNaN(parseInt(n,10)))}function oC(t){if(!lC(t))return null;let n=parseInt(t.getAttribute("tabindex")||"",10);return isNaN(n)?-1:n}function LT(t){let n=t.nodeName.toLowerCase(),e=n==="input"&&t.type;return e==="text"||e==="password"||n==="select"||n==="textarea"}function VT(t){return OT(t)?!1:RT(t)||NT(t)||t.hasAttribute("contenteditable")||lC(t)}function BT(t){return t.ownerDocument&&t.ownerDocument.defaultView||window}var Ih=class{_element;_checker;_ngZone;_document;_injector;_startAnchor=null;_endAnchor=null;_hasAttached=!1;startAnchorListener=()=>this.focusLastTabbableElement();endAnchorListener=()=>this.focusFirstTabbableElement();get enabled(){return this._enabled}set enabled(n){this._enabled=n,this._startAnchor&&this._endAnchor&&(this._toggleAnchorTabIndex(n,this._startAnchor),this._toggleAnchorTabIndex(n,this._endAnchor))}_enabled=!0;constructor(n,e,i,r,o=!1,a){this._element=n,this._checker=e,this._ngZone=i,this._document=r,this._injector=a,o||this.attachAnchors()}destroy(){let n=this._startAnchor,e=this._endAnchor;n&&(n.removeEventListener("focus",this.startAnchorListener),n.remove()),e&&(e.removeEventListener("focus",this.endAnchorListener),e.remove()),this._startAnchor=this._endAnchor=null,this._hasAttached=!1}attachAnchors(){return this._hasAttached?!0:(this._ngZone.runOutsideAngular(()=>{this._startAnchor||(this._startAnchor=this._createAnchor(),this._startAnchor.addEventListener("focus",this.startAnchorListener)),this._endAnchor||(this._endAnchor=this._createAnchor(),this._endAnchor.addEventListener("focus",this.endAnchorListener))}),this._element.parentNode&&(this._element.parentNode.insertBefore(this._startAnchor,this._element),this._element.parentNode.insertBefore(this._endAnchor,this._element.nextSibling),this._hasAttached=!0),this._hasAttached)}focusInitialElementWhenReady(n){return new Promise(e=>{this._executeOnStable(()=>e(this.focusInitialElement(n)))})}focusFirstTabbableElementWhenReady(n){return new Promise(e=>{this._executeOnStable(()=>e(this.focusFirstTabbableElement(n)))})}focusLastTabbableElementWhenReady(n){return new Promise(e=>{this._executeOnStable(()=>e(this.focusLastTabbableElement(n)))})}_getRegionBoundary(n){let e=this._element.querySelectorAll(`[cdk-focus-region-${n}], [cdkFocusRegion${n}], [cdk-focus-${n}]`);return n=="start"?e.length?e[0]:this._getFirstTabbableElement(this._element):e.length?e[e.length-1]:this._getLastTabbableElement(this._element)}focusInitialElement(n){let e=this._element.querySelector("[cdk-focus-initial], [cdkFocusInitial]");if(e){if(!this._checker.isFocusable(e)){let i=this._getFirstTabbableElement(e);return i?.focus(n),!!i}return e.focus(n),!0}return this.focusFirstTabbableElement(n)}focusFirstTabbableElement(n){let e=this._getRegionBoundary("start");return e&&e.focus(n),!!e}focusLastTabbableElement(n){let e=this._getRegionBoundary("end");return e&&e.focus(n),!!e}hasAttached(){return this._hasAttached}_getFirstTabbableElement(n){if(this._checker.isFocusable(n)&&this._checker.isTabbable(n))return n;let e=n.children;for(let i=0;i<e.length;i++){let r=e[i].nodeType===this._document.ELEMENT_NODE?this._getFirstTabbableElement(e[i]):null;if(r)return r}return null}_getLastTabbableElement(n){if(this._checker.isFocusable(n)&&this._checker.isTabbable(n))return n;let e=n.children;for(let i=e.length-1;i>=0;i--){let r=e[i].nodeType===this._document.ELEMENT_NODE?this._getLastTabbableElement(e[i]):null;if(r)return r}return null}_createAnchor(){let n=this._document.createElement("div");return this._toggleAnchorTabIndex(this._enabled,n),n.classList.add("cdk-visually-hidden"),n.classList.add("cdk-focus-trap-anchor"),n.setAttribute("aria-hidden","true"),n}_toggleAnchorTabIndex(n,e){n?e.setAttribute("tabindex","0"):e.removeAttribute("tabindex")}toggleAnchors(n){this._startAnchor&&this._endAnchor&&(this._toggleAnchorTabIndex(n,this._startAnchor),this._toggleAnchorTabIndex(n,this._endAnchor))}_executeOnStable(n){this._injector?Xe(n,{injector:this._injector}):setTimeout(n)}},Sd=(()=>{class t{_checker=c(Sh);_ngZone=c(j);_document=c(K);_injector=c(W);constructor(){c(Ne).load(Qn)}create(e,i=!1){return new Ih(e,this._checker,this._ngZone,this._document,i,this._injector)}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),kh=(()=>{class t{_elementRef=c(P);_focusTrapFactory=c(Sd);focusTrap=void 0;_previouslyFocusedElement=null;get enabled(){return this.focusTrap?.enabled||!1}set enabled(e){this.focusTrap&&(this.focusTrap.enabled=e)}autoCapture=!1;constructor(){c(pe).isBrowser&&(this.focusTrap=this._focusTrapFactory.create(this._elementRef.nativeElement,!0))}ngOnDestroy(){this.focusTrap?.destroy(),this._previouslyFocusedElement&&(this._previouslyFocusedElement.focus(),this._previouslyFocusedElement=null)}ngAfterContentInit(){this.focusTrap?.attachAnchors(),this.autoCapture&&this._captureFocus()}ngDoCheck(){this.focusTrap&&!this.focusTrap.hasAttached()&&this.focusTrap.attachAnchors()}ngOnChanges(e){let i=e.autoCapture;i&&!i.firstChange&&this.autoCapture&&this.focusTrap?.hasAttached()&&this._captureFocus()}_captureFocus(){this._previouslyFocusedElement=ui(),this.focusTrap?.focusInitialElementWhenReady()}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","cdkTrapFocus",""]],inputs:{enabled:[2,"cdkTrapFocus","enabled",U],autoCapture:[2,"cdkTrapFocusAutoCapture","autoCapture",U]},exportAs:["cdkTrapFocus"],features:[je]})}return t})(),cC=new y("liveAnnouncerElement",{providedIn:"root",factory:()=>null}),dC=new y("LIVE_ANNOUNCER_DEFAULT_OPTIONS"),jT=0,As=(()=>{class t{_ngZone=c(j);_defaultOptions=c(dC,{optional:!0});_liveElement;_document=c(K);_sanitizer=c(jr);_previousTimeout;_currentPromise;_currentResolve;constructor(){let e=c(cC,{optional:!0});this._liveElement=e||this._createLiveElement()}announce(e,...i){let r=this._defaultOptions,o,a;return i.length===1&&typeof i[0]=="number"?a=i[0]:[o,a]=i,this.clear(),clearTimeout(this._previousTimeout),o||(o=r&&r.politeness?r.politeness:"polite"),a==null&&r&&(a=r.duration),this._liveElement.setAttribute("aria-live",o),this._liveElement.id&&this._exposeAnnouncerToModals(this._liveElement.id),this._ngZone.runOutsideAngular(()=>(this._currentPromise||(this._currentPromise=new Promise(s=>this._currentResolve=s)),clearTimeout(this._previousTimeout),this._previousTimeout=setTimeout(()=>{!e||typeof e=="string"?this._liveElement.textContent=e:nC(this._liveElement,e,this._sanitizer),typeof a=="number"&&(this._previousTimeout=setTimeout(()=>this.clear(),a)),this._currentResolve?.(),this._currentPromise=this._currentResolve=void 0},100),this._currentPromise))}clear(){this._liveElement&&(this._liveElement.textContent="")}ngOnDestroy(){clearTimeout(this._previousTimeout),this._liveElement?.remove(),this._liveElement=null,this._currentResolve?.(),this._currentPromise=this._currentResolve=void 0}_createLiveElement(){let e="cdk-live-announcer-element",i=this._document.getElementsByClassName(e),r=this._document.createElement("div");for(let o=0;o<i.length;o++)i[o].remove();return r.classList.add(e),r.classList.add("cdk-visually-hidden"),r.setAttribute("aria-atomic","true"),r.setAttribute("aria-live","polite"),r.id=`cdk-live-announcer-${jT++}`,this._document.body.appendChild(r),r}_exposeAnnouncerToModals(e){let i=this._document.querySelectorAll('body > .cdk-overlay-container [aria-modal="true"]');for(let r=0;r<i.length;r++){let o=i[r],a=o.getAttribute("aria-owns");a?a.indexOf(e)===-1&&o.setAttribute("aria-owns",a+" "+e):o.setAttribute("aria-owns",e)}}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var Gi=(function(t){return t[t.NONE=0]="NONE",t[t.BLACK_ON_WHITE=1]="BLACK_ON_WHITE",t[t.WHITE_ON_BLACK=2]="WHITE_ON_BLACK",t})(Gi||{}),aC="cdk-high-contrast-black-on-white",sC="cdk-high-contrast-white-on-black",Mh="cdk-high-contrast-active",uC=(()=>{class t{_platform=c(pe);_hasCheckedHighContrastMode=!1;_document=c(K);_breakpointSubscription;constructor(){this._breakpointSubscription=c(Ts).observe("(forced-colors: active)").subscribe(()=>{this._hasCheckedHighContrastMode&&(this._hasCheckedHighContrastMode=!1,this._applyBodyHighContrastModeCssClasses())})}getHighContrastMode(){if(!this._platform.isBrowser)return Gi.NONE;let e=this._document.createElement("div");e.style.backgroundColor="rgb(1,2,3)",e.style.position="absolute",this._document.body.appendChild(e);let i=this._document.defaultView||window,r=i&&i.getComputedStyle?i.getComputedStyle(e):null,o=(r&&r.backgroundColor||"").replace(/ /g,"");switch(e.remove(),o){case"rgb(0,0,0)":case"rgb(45,50,54)":case"rgb(32,32,32)":return Gi.WHITE_ON_BLACK;case"rgb(255,255,255)":case"rgb(255,250,239)":return Gi.BLACK_ON_WHITE}return Gi.NONE}ngOnDestroy(){this._breakpointSubscription.unsubscribe()}_applyBodyHighContrastModeCssClasses(){if(!this._hasCheckedHighContrastMode&&this._platform.isBrowser&&this._document.body){let e=this._document.body.classList;e.remove(Mh,aC,sC),this._hasCheckedHighContrastMode=!0;let i=this.getHighContrastMode();i===Gi.BLACK_ON_WHITE?e.add(Mh,aC):i===Gi.WHITE_ON_BLACK&&e.add(Mh,sC)}}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),qr=(()=>{class t{constructor(){c(uC)._applyBodyHighContrastModeCssClasses()}static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[Id]})}return t})();function HT(t,n){}var Yi=class{viewContainerRef;injector;id;role="dialog";panelClass="";hasBackdrop=!0;backdropClass="";disableClose=!1;closePredicate;width="";height="";minWidth;minHeight;maxWidth;maxHeight;positionStrategy;data=null;direction;ariaDescribedBy=null;ariaLabelledBy=null;ariaLabel=null;ariaModal=!1;autoFocus="first-tabbable";restoreFocus=!0;scrollStrategy;closeOnNavigation=!0;closeOnDestroy=!0;closeOnOverlayDetachments=!0;disableAnimations=!1;providers;container;templateContext};var Ah=(()=>{class t extends $i{_elementRef=c(P);_focusTrapFactory=c(Sd);_config;_interactivityChecker=c(Sh);_ngZone=c(j);_focusMonitor=c(qt);_renderer=c(Re);_changeDetectorRef=c(be);_injector=c(W);_platform=c(pe);_document=c(K);_portalOutlet;_focusTrapped=new M;_focusTrap=null;_elementFocusedBeforeDialogWasOpened=null;_closeInteractionType=null;_ariaLabelledByQueue=[];_isDestroyed=!1;constructor(){super(),this._config=c(Yi,{optional:!0})||new Yi,this._config.ariaLabelledBy&&this._ariaLabelledByQueue.push(this._config.ariaLabelledBy)}_addAriaLabelledBy(e){this._ariaLabelledByQueue.push(e),this._changeDetectorRef.markForCheck()}_removeAriaLabelledBy(e){let i=this._ariaLabelledByQueue.indexOf(e);i>-1&&(this._ariaLabelledByQueue.splice(i,1),this._changeDetectorRef.markForCheck())}_contentAttached(){this._initializeFocusTrap(),this._captureInitialFocus()}_captureInitialFocus(){this._trapFocus()}ngOnDestroy(){this._focusTrapped.complete(),this._isDestroyed=!0,this._restoreFocus()}attachComponentPortal(e){this._portalOutlet.hasAttached();let i=this._portalOutlet.attachComponentPortal(e);return this._contentAttached(),i}attachTemplatePortal(e){this._portalOutlet.hasAttached();let i=this._portalOutlet.attachTemplatePortal(e);return this._contentAttached(),i}attachDomPortal=e=>{this._portalOutlet.hasAttached();let i=this._portalOutlet.attachDomPortal(e);return this._contentAttached(),i};_recaptureFocus(){this._containsFocus()||this._trapFocus()}_forceFocus(e,i){this._interactivityChecker.isFocusable(e)||(e.tabIndex=-1,this._ngZone.runOutsideAngular(()=>{let r=()=>{o(),a(),e.removeAttribute("tabindex")},o=this._renderer.listen(e,"blur",r),a=this._renderer.listen(e,"mousedown",r)})),e.focus(i)}_focusByCssSelector(e,i){let r=this._elementRef.nativeElement.querySelector(e);r&&this._forceFocus(r,i)}_trapFocus(e){this._isDestroyed||Xe(()=>{let i=this._elementRef.nativeElement;switch(this._config.autoFocus){case!1:case"dialog":this._containsFocus()||i.focus(e);break;case!0:case"first-tabbable":this._focusTrap?.focusInitialElement(e)||this._focusDialogContainer(e);break;case"first-heading":this._focusByCssSelector('h1, h2, h3, h4, h5, h6, [role="heading"]',e);break;default:this._focusByCssSelector(this._config.autoFocus,e);break}this._focusTrapped.next()},{injector:this._injector})}_restoreFocus(){let e=this._config.restoreFocus,i=null;if(typeof e=="string"?i=this._document.querySelector(e):typeof e=="boolean"?i=e?this._elementFocusedBeforeDialogWasOpened:null:e&&(i=e),this._config.restoreFocus&&i&&typeof i.focus=="function"){let r=ui(),o=this._elementRef.nativeElement;(!r||r===this._document.body||r===o||o.contains(r))&&(this._focusMonitor?(this._focusMonitor.focusVia(i,this._closeInteractionType),this._closeInteractionType=null):i.focus())}this._focusTrap&&this._focusTrap.destroy()}_focusDialogContainer(e){this._elementRef.nativeElement.focus?.(e)}_containsFocus(){let e=this._elementRef.nativeElement,i=ui();return e===i||e.contains(i)}_initializeFocusTrap(){this._platform.isBrowser&&(this._focusTrap=this._focusTrapFactory.create(this._elementRef.nativeElement),this._document&&(this._elementFocusedBeforeDialogWasOpened=ui()))}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["cdk-dialog-container"]],viewQuery:function(i,r){if(i&1&&_e(kn,7),i&2){let o;q(o=Z())&&(r._portalOutlet=o.first)}},hostAttrs:["tabindex","-1",1,"cdk-dialog-container"],hostVars:6,hostBindings:function(i,r){i&2&&N("id",r._config.id||null)("role",r._config.role)("aria-modal",r._config.ariaModal)("aria-labelledby",r._config.ariaLabel?null:r._ariaLabelledByQueue[0])("aria-label",r._config.ariaLabel)("aria-describedby",r._config.ariaDescribedBy||null)},features:[Ce],decls:1,vars:0,consts:[["cdkPortalOutlet",""]],template:function(i,r){i&1&&rt(0,HT,0,0,"ng-template",0)},dependencies:[kn],styles:[`.cdk-dialog-container {
  display: block;
  width: 100%;
  height: 100%;
  min-height: inherit;
  max-height: inherit;
}
`],encapsulation:2})}return t})(),Rs=class{overlayRef;config;componentInstance=null;componentRef=null;containerInstance;disableClose;closed=new M;backdropClick;keydownEvents;outsidePointerEvents;id;_detachSubscription;constructor(n,e){this.overlayRef=n,this.config=e,this.disableClose=e.disableClose,this.backdropClick=n.backdropClick(),this.keydownEvents=n.keydownEvents(),this.outsidePointerEvents=n.outsidePointerEvents(),this.id=e.id,this.keydownEvents.subscribe(i=>{i.keyCode===27&&!this.disableClose&&!We(i)&&(i.preventDefault(),this.close(void 0,{focusOrigin:"keyboard"}))}),this.backdropClick.subscribe(()=>{!this.disableClose&&this._canClose()?this.close(void 0,{focusOrigin:"mouse"}):this.containerInstance._recaptureFocus?.()}),this._detachSubscription=n.detachments().subscribe(()=>{e.closeOnOverlayDetachments!==!1&&this.close()})}close(n,e){if(this._canClose(n)){let i=this.closed;this.containerInstance._closeInteractionType=e?.focusOrigin||"program",this._detachSubscription.unsubscribe(),this.overlayRef.dispose(),i.next(n),i.complete(),this.componentInstance=this.containerInstance=null}}updatePosition(){return this.overlayRef.updatePosition(),this}updateSize(n="",e=""){return this.overlayRef.updateSize({width:n,height:e}),this}addPanelClass(n){return this.overlayRef.addPanelClass(n),this}removePanelClass(n){return this.overlayRef.removePanelClass(n),this}_canClose(n){let e=this.config;return!!this.containerInstance&&(!e.closePredicate||e.closePredicate(n,e,this.componentInstance))}},UT=new y("DialogScrollStrategy",{providedIn:"root",factory:()=>{let t=c(W);return()=>zr(t)}}),zT=new y("DialogData"),$T=new y("DefaultDialogConfig");function WT(t){let n=C(t),e=new A;return{valueSignal:n,get value(){return n()},change:e,ngOnDestroy(){e.complete()}}}var Rh=(()=>{class t{_injector=c(W);_defaultOptions=c($T,{optional:!0});_parentDialog=c(t,{optional:!0,skipSelf:!0});_overlayContainer=c(xd);_idGenerator=c(De);_openDialogsAtThisLevel=[];_afterAllClosedAtThisLevel=new M;_afterOpenedAtThisLevel=new M;_ariaHiddenElements=new Map;_scrollStrategy=c(UT);get openDialogs(){return this._parentDialog?this._parentDialog.openDialogs:this._openDialogsAtThisLevel}get afterOpened(){return this._parentDialog?this._parentDialog.afterOpened:this._afterOpenedAtThisLevel}afterAllClosed=fr(()=>this.openDialogs.length?this._getAfterAllClosed():this._getAfterAllClosed().pipe(Ge(void 0)));constructor(){}open(e,i){let r=this._defaultOptions||new Yi;i=I(I({},r),i),i.id=i.id||this._idGenerator.getId("cdk-dialog-"),i.id&&this.getDialogById(i.id);let o=this._getOverlayConfig(i),a=cn(this._injector,o),s=new Rs(a,i),l=this._attachContainer(a,s,i);if(s.containerInstance=l,!this.openDialogs.length){let d=this._overlayContainer.getContainerElement();l._focusTrapped?l._focusTrapped.pipe(bt(1)).subscribe(()=>{this._hideNonDialogContentFromAssistiveTechnology(d)}):this._hideNonDialogContentFromAssistiveTechnology(d)}return this._attachDialogContent(e,s,l,i),this.openDialogs.push(s),s.closed.subscribe(()=>this._removeOpenDialog(s,!0)),this.afterOpened.next(s),s}closeAll(){Th(this.openDialogs,e=>e.close())}getDialogById(e){return this.openDialogs.find(i=>i.id===e)}ngOnDestroy(){Th(this._openDialogsAtThisLevel,e=>{e.config.closeOnDestroy===!1&&this._removeOpenDialog(e,!1)}),Th(this._openDialogsAtThisLevel,e=>e.close()),this._afterAllClosedAtThisLevel.complete(),this._afterOpenedAtThisLevel.complete(),this._openDialogsAtThisLevel=[]}_getOverlayConfig(e){let i=new ln({positionStrategy:e.positionStrategy||pi().centerHorizontally().centerVertically(),scrollStrategy:e.scrollStrategy||this._scrollStrategy(),panelClass:e.panelClass,hasBackdrop:e.hasBackdrop,direction:e.direction,minWidth:e.minWidth,minHeight:e.minHeight,maxWidth:e.maxWidth,maxHeight:e.maxHeight,width:e.width,height:e.height,disposeOnNavigation:e.closeOnNavigation,disableAnimations:e.disableAnimations});return e.backdropClass&&(i.backdropClass=e.backdropClass),i}_attachContainer(e,i,r){let o=r.injector||r.viewContainerRef?.injector,a=[{provide:Yi,useValue:r},{provide:Rs,useValue:i},{provide:Go,useValue:e}],s;r.container?typeof r.container=="function"?s=r.container:(s=r.container.type,a.push(...r.container.providers(r))):s=Ah;let l=new Yt(s,r.viewContainerRef,W.create({parent:o||this._injector,providers:a}));return e.attach(l).instance}_attachDialogContent(e,i,r,o){if(e instanceof ft){let a=this._createInjector(o,i,r,void 0),s={$implicit:o.data,dialogRef:i};o.templateContext&&(s=I(I({},s),typeof o.templateContext=="function"?o.templateContext():o.templateContext)),r.attachTemplatePortal(new sn(e,null,s,a))}else{let a=this._createInjector(o,i,r,this._injector),s=r.attachComponentPortal(new Yt(e,o.viewContainerRef,a));i.componentRef=s,i.componentInstance=s.instance}}_createInjector(e,i,r,o){let a=e.injector||e.viewContainerRef?.injector,s=[{provide:zT,useValue:e.data},{provide:Rs,useValue:i}];return e.providers&&(typeof e.providers=="function"?s.push(...e.providers(i,e,r)):s.push(...e.providers)),e.direction&&(!a||!a.get(ze,null,{optional:!0}))&&s.push({provide:ze,useValue:WT(e.direction)}),W.create({parent:a||o,providers:s})}_removeOpenDialog(e,i){let r=this.openDialogs.indexOf(e);r>-1&&(this.openDialogs.splice(r,1),this.openDialogs.length||(this._ariaHiddenElements.forEach((o,a)=>{o?a.setAttribute("aria-hidden",o):a.removeAttribute("aria-hidden")}),this._ariaHiddenElements.clear(),i&&this._getAfterAllClosed().next()))}_hideNonDialogContentFromAssistiveTechnology(e){if(e.parentElement){let i=e.parentElement.children;for(let r=i.length-1;r>-1;r--){let o=i[r];o!==e&&o.nodeName!=="SCRIPT"&&o.nodeName!=="STYLE"&&!o.hasAttribute("aria-live")&&!o.hasAttribute("popover")&&(this._ariaHiddenElements.set(o,o.getAttribute("aria-hidden")),o.setAttribute("aria-hidden","true"))}}}_getAfterAllClosed(){let e=this._parentDialog;return e?e._getAfterAllClosed():this._afterAllClosedAtThisLevel}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function Th(t,n){let e=t.length;for(;e--;)n(t[e])}var fC=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({providers:[Rh],imports:[Lt,Zn,qr,Zn]})}return t})();function hi(t){return t!=null&&`${t}`!="false"}var mC={XSmall:"(max-width: 599.98px)",Small:"(min-width: 600px) and (max-width: 959.98px)",Medium:"(min-width: 960px) and (max-width: 1279.98px)",Large:"(min-width: 1280px) and (max-width: 1919.98px)",XLarge:"(min-width: 1920px)",Handset:"(max-width: 599.98px) and (orientation: portrait), (max-width: 959.98px) and (orientation: landscape)",Tablet:"(min-width: 600px) and (max-width: 839.98px) and (orientation: portrait), (min-width: 960px) and (max-width: 1279.98px) and (orientation: landscape)",Web:"(min-width: 840px) and (orientation: portrait), (min-width: 1280px) and (orientation: landscape)",HandsetPortrait:"(max-width: 599.98px) and (orientation: portrait)",TabletPortrait:"(min-width: 600px) and (max-width: 839.98px) and (orientation: portrait)",WebPortrait:"(min-width: 840px) and (orientation: portrait)",HandsetLandscape:"(max-width: 959.98px) and (orientation: landscape)",TabletLandscape:"(min-width: 960px) and (max-width: 1279.98px) and (orientation: landscape)",WebLandscape:"(min-width: 1280px) and (orientation: landscape)"};var GT=new y("MATERIAL_ANIMATIONS"),pC=null;function Oh(){return c(GT,{optional:!0})?.animationsDisabled||c(es,{optional:!0})==="NoopAnimations"?"di-disabled":(pC??=c(Zo).matchMedia("(prefers-reduced-motion)").matches,pC?"reduced-motion":"enabled")}function Ee(){return Oh()!=="enabled"}var YT=200,kd=class{_letterKeyStream=new M;_items=[];_selectedItemIndex=-1;_pressedLetters=[];_skipPredicateFn;_selectedItem=new M;selectedItem=this._selectedItem;constructor(n,e){let i=typeof e?.debounceInterval=="number"?e.debounceInterval:YT;e?.skipPredicate&&(this._skipPredicateFn=e.skipPredicate),this.setItems(n),this._setupKeyHandler(i)}destroy(){this._pressedLetters=[],this._letterKeyStream.complete(),this._selectedItem.complete()}setCurrentSelectedItemIndex(n){this._selectedItemIndex=n}setItems(n){this._items=n}handleKey(n){let e=n.keyCode;n.key&&n.key.length===1?this._letterKeyStream.next(n.key.toLocaleUpperCase()):(e>=65&&e<=90||e>=48&&e<=57)&&this._letterKeyStream.next(String.fromCharCode(e))}isTyping(){return this._pressedLetters.length>0}reset(){this._pressedLetters=[]}_setupKeyHandler(n){this._letterKeyStream.pipe(Ft(e=>this._pressedLetters.push(e)),Ma(n),Fe(()=>this._pressedLetters.length>0),xe(()=>this._pressedLetters.join("").toLocaleUpperCase())).subscribe(e=>{for(let i=1;i<this._items.length+1;i++){let r=(this._selectedItemIndex+i)%this._items.length,o=this._items[r];if(!this._skipPredicateFn?.(o)&&o.getLabel?.().toLocaleUpperCase().trim().indexOf(e)===0){this._selectedItem.next(o);break}}this._pressedLetters=[]})}};var Ko=class{_items;_activeItemIndex=C(-1);_activeItem=C(null);_wrap=!1;_typeaheadSubscription=de.EMPTY;_itemChangesSubscription;_vertical=!0;_horizontal=null;_allowedModifierKeys=[];_homeAndEnd=!1;_pageUpAndDown={enabled:!1,delta:10};_effectRef;_typeahead;_skipPredicateFn=n=>n.disabled;constructor(n,e){this._items=n,n instanceof oi?this._itemChangesSubscription=n.changes.subscribe(i=>this._itemsChanged(i.toArray())):Yn(n)&&(this._effectRef=xt(()=>this._itemsChanged(n()),{injector:e}))}tabOut=new M;change=new M;skipPredicate(n){return this._skipPredicateFn=n,this}withWrap(n=!0){return this._wrap=n,this}withVerticalOrientation(n=!0){return this._vertical=n,this}withHorizontalOrientation(n){return this._horizontal=n,this}withAllowedModifierKeys(n){return this._allowedModifierKeys=n,this}withTypeAhead(n=200){this._typeaheadSubscription.unsubscribe();let e=this._getItemsArray();return this._typeahead=new kd(e,{debounceInterval:typeof n=="number"?n:void 0,skipPredicate:i=>this._skipPredicateFn(i)}),this._typeaheadSubscription=this._typeahead.selectedItem.subscribe(i=>{this.setActiveItem(i)}),this}cancelTypeahead(){return this._typeahead?.reset(),this}withHomeAndEnd(n=!0){return this._homeAndEnd=n,this}withPageUpDown(n=!0,e=10){return this._pageUpAndDown={enabled:n,delta:e},this}setActiveItem(n){let e=this._activeItem();this.updateActiveItem(n),this._activeItem()!==e&&this.change.next(this._activeItemIndex())}onKeydown(n){let e=n.keyCode,r=["altKey","ctrlKey","metaKey","shiftKey"].every(o=>!n[o]||this._allowedModifierKeys.indexOf(o)>-1);switch(e){case 9:this.tabOut.next();return;case 40:if(this._vertical&&r){this.setNextItemActive();break}else return;case 38:if(this._vertical&&r){this.setPreviousItemActive();break}else return;case 39:if(this._horizontal&&r){this._horizontal==="rtl"?this.setPreviousItemActive():this.setNextItemActive();break}else return;case 37:if(this._horizontal&&r){this._horizontal==="rtl"?this.setNextItemActive():this.setPreviousItemActive();break}else return;case 36:if(this._homeAndEnd&&r){this.setFirstItemActive();break}else return;case 35:if(this._homeAndEnd&&r){this.setLastItemActive();break}else return;case 33:if(this._pageUpAndDown.enabled&&r){let o=this._activeItemIndex()-this._pageUpAndDown.delta;this._setActiveItemByIndex(o>0?o:0,1);break}else return;case 34:if(this._pageUpAndDown.enabled&&r){let o=this._activeItemIndex()+this._pageUpAndDown.delta,a=this._getItemsArray().length;this._setActiveItemByIndex(o<a?o:a-1,-1);break}else return;default:(r||We(n,"shiftKey"))&&this._typeahead?.handleKey(n);return}this._typeahead?.reset(),n.preventDefault()}get activeItemIndex(){return this._activeItemIndex()}get activeItem(){return this._activeItem()}isTyping(){return!!this._typeahead&&this._typeahead.isTyping()}setFirstItemActive(){this._setActiveItemByIndex(0,1)}setLastItemActive(){this._setActiveItemByIndex(this._getItemsArray().length-1,-1)}setNextItemActive(){this._activeItemIndex()<0?this.setFirstItemActive():this._setActiveItemByDelta(1)}setPreviousItemActive(){this._activeItemIndex()<0&&this._wrap?this.setLastItemActive():this._setActiveItemByDelta(-1)}updateActiveItem(n){let e=this._getItemsArray(),i=typeof n=="number"?n:e.indexOf(n),r=e[i];this._activeItem.set(r??null),this._activeItemIndex.set(i),this._typeahead?.setCurrentSelectedItemIndex(i)}destroy(){this._typeaheadSubscription.unsubscribe(),this._itemChangesSubscription?.unsubscribe(),this._effectRef?.destroy(),this._typeahead?.destroy(),this.tabOut.complete(),this.change.complete()}_setActiveItemByDelta(n){this._wrap?this._setActiveInWrapMode(n):this._setActiveInDefaultMode(n)}_setActiveInWrapMode(n){let e=this._getItemsArray();for(let i=1;i<=e.length;i++){let r=(this._activeItemIndex()+n*i+e.length)%e.length,o=e[r];if(!this._skipPredicateFn(o)){this.setActiveItem(r);return}}}_setActiveInDefaultMode(n){this._setActiveItemByIndex(this._activeItemIndex()+n,n)}_setActiveItemByIndex(n,e){let i=this._getItemsArray();if(i[n]){for(;this._skipPredicateFn(i[n]);)if(n+=e,!i[n])return;this.setActiveItem(n)}}_getItemsArray(){return Yn(this._items)?this._items():this._items instanceof oi?this._items.toArray():this._items}_itemsChanged(n){this._typeahead?.setItems(n);let e=this._activeItem();if(e){let i=n.indexOf(e);i>-1&&i!==this._activeItemIndex()&&(this._activeItemIndex.set(i),this._typeahead?.setCurrentSelectedItemIndex(i))}}};var Os=class extends Ko{setActiveItem(n){this.activeItem&&this.activeItem.setInactiveStyles(),super.setActiveItem(n),this.activeItem&&this.activeItem.setActiveStyles()}};var Ns=class extends Ko{_origin="program";setFocusOrigin(n){return this._origin=n,this}setActiveItem(n){super.setActiveItem(n),this.activeItem&&this.activeItem.focus(this._origin)}};var _C=" ";function Ph(t,n,e){let i=Fd(t,n);e=e.trim(),!i.some(r=>r.trim()===e)&&(i.push(e),t.setAttribute(n,i.join(_C)))}function Pd(t,n,e){let i=Fd(t,n);e=e.trim();let r=i.filter(o=>o!==e);r.length?t.setAttribute(n,r.join(_C)):t.removeAttribute(n)}function Fd(t,n){return t.getAttribute(n)?.match(/\S+/g)??[]}var bC="cdk-describedby-message",Nd="cdk-describedby-host",Fh=0,vC=(()=>{class t{_platform=c(pe);_document=c(K);_messageRegistry=new Map;_messagesContainer=null;_id=`${Fh++}`;constructor(){c(Ne).load(Qn),this._id=c(Pi)+"-"+Fh++}describe(e,i,r){if(!this._canBeDescribed(e,i))return;let o=Nh(i,r);typeof i!="string"?(gC(i,this._id),this._messageRegistry.set(o,{messageElement:i,referenceCount:0})):this._messageRegistry.has(o)||this._createMessageElement(i,r),this._isElementDescribedByMessage(e,o)||this._addMessageReference(e,o)}removeDescription(e,i,r){if(!i||!this._isElementNode(e))return;let o=Nh(i,r);if(this._isElementDescribedByMessage(e,o)&&this._removeMessageReference(e,o),typeof i=="string"){let a=this._messageRegistry.get(o);a&&a.referenceCount===0&&this._deleteMessageElement(o)}this._messagesContainer?.childNodes.length===0&&(this._messagesContainer.remove(),this._messagesContainer=null)}ngOnDestroy(){let e=this._document.querySelectorAll(`[${Nd}="${this._id}"]`);for(let i=0;i<e.length;i++)this._removeCdkDescribedByReferenceIds(e[i]),e[i].removeAttribute(Nd);this._messagesContainer?.remove(),this._messagesContainer=null,this._messageRegistry.clear()}_createMessageElement(e,i){let r=this._document.createElement("div");gC(r,this._id),r.textContent=e,i&&r.setAttribute("role",i),this._createMessagesContainer(),this._messagesContainer.appendChild(r),this._messageRegistry.set(Nh(e,i),{messageElement:r,referenceCount:0})}_deleteMessageElement(e){this._messageRegistry.get(e)?.messageElement?.remove(),this._messageRegistry.delete(e)}_createMessagesContainer(){if(this._messagesContainer)return;let e="cdk-describedby-message-container",i=this._document.querySelectorAll(`.${e}[platform="server"]`);for(let o=0;o<i.length;o++)i[o].remove();let r=this._document.createElement("div");r.style.visibility="hidden",r.classList.add(e),r.classList.add("cdk-visually-hidden"),this._platform.isBrowser||r.setAttribute("platform","server"),this._document.body.appendChild(r),this._messagesContainer=r}_removeCdkDescribedByReferenceIds(e){let i=Fd(e,"aria-describedby").filter(r=>r.indexOf(bC)!=0);e.setAttribute("aria-describedby",i.join(" "))}_addMessageReference(e,i){let r=this._messageRegistry.get(i);Ph(e,"aria-describedby",r.messageElement.id),e.setAttribute(Nd,this._id),r.referenceCount++}_removeMessageReference(e,i){let r=this._messageRegistry.get(i);r.referenceCount--,Pd(e,"aria-describedby",r.messageElement.id),e.removeAttribute(Nd)}_isElementDescribedByMessage(e,i){let r=Fd(e,"aria-describedby"),o=this._messageRegistry.get(i),a=o&&o.messageElement.id;return!!a&&r.indexOf(a)!=-1}_canBeDescribed(e,i){if(!this._isElementNode(e))return!1;if(i&&typeof i=="object")return!0;let r=i==null?"":`${i}`.trim(),o=e.getAttribute("aria-label");return r?!o||o.trim()!==r:!1}_isElementNode(e){return e.nodeType===this._document.ELEMENT_NODE}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function Nh(t,n){return typeof t=="string"?`${n||""}/${t}`:t}function gC(t,n){t.id||(t.id=`${bC}-${n}-${Fh++}`)}function qT(t,n){}var Vd=class{viewContainerRef;injector;id;role="dialog";panelClass="";hasBackdrop=!0;backdropClass="";disableClose=!1;closePredicate;width="";height="";minWidth;minHeight;maxWidth;maxHeight;position;data=null;direction;ariaDescribedBy=null;ariaLabelledBy=null;ariaLabel=null;ariaModal=!1;autoFocus="first-tabbable";restoreFocus=!0;delayFocusTrap=!0;scrollStrategy;closeOnNavigation=!0;enterAnimationDuration;exitAnimationDuration},Lh="mdc-dialog--open",yC="mdc-dialog--opening",CC="mdc-dialog--closing",ZT=150,KT=75,QT=(()=>{class t extends Ah{_animationStateChanged=new A;_animationsEnabled=!Ee();_actionSectionCount=0;_hostElement=this._elementRef.nativeElement;_enterAnimationDuration=this._animationsEnabled?xC(this._config.enterAnimationDuration)??ZT:0;_exitAnimationDuration=this._animationsEnabled?xC(this._config.exitAnimationDuration)??KT:0;_animationTimer=null;_contentAttached(){super._contentAttached(),this._startOpenAnimation()}_startOpenAnimation(){this._animationStateChanged.emit({state:"opening",totalTime:this._enterAnimationDuration}),this._animationsEnabled?(this._hostElement.style.setProperty(DC,`${this._enterAnimationDuration}ms`),this._requestAnimationFrame(()=>this._hostElement.classList.add(yC,Lh)),this._waitForAnimationToComplete(this._enterAnimationDuration,this._finishDialogOpen)):(this._hostElement.classList.add(Lh),Promise.resolve().then(()=>this._finishDialogOpen()))}_startExitAnimation(){this._animationStateChanged.emit({state:"closing",totalTime:this._exitAnimationDuration}),this._hostElement.classList.remove(Lh),this._animationsEnabled?(this._hostElement.style.setProperty(DC,`${this._exitAnimationDuration}ms`),this._requestAnimationFrame(()=>this._hostElement.classList.add(CC)),this._waitForAnimationToComplete(this._exitAnimationDuration,this._finishDialogClose)):Promise.resolve().then(()=>this._finishDialogClose())}_updateActionSectionCount(e){this._actionSectionCount+=e,this._changeDetectorRef.markForCheck()}_finishDialogOpen=()=>{this._clearAnimationClasses(),this._openAnimationDone(this._enterAnimationDuration)};_finishDialogClose=()=>{this._clearAnimationClasses(),this._animationStateChanged.emit({state:"closed",totalTime:this._exitAnimationDuration})};_clearAnimationClasses(){this._hostElement.classList.remove(yC,CC)}_waitForAnimationToComplete(e,i){this._animationTimer!==null&&clearTimeout(this._animationTimer),this._animationTimer=setTimeout(i,e)}_requestAnimationFrame(e){this._ngZone.runOutsideAngular(()=>{typeof requestAnimationFrame=="function"?requestAnimationFrame(e):e()})}_captureInitialFocus(){this._config.delayFocusTrap||this._trapFocus()}_openAnimationDone(e){this._config.delayFocusTrap&&this._trapFocus(),this._animationStateChanged.next({state:"opened",totalTime:e})}ngOnDestroy(){super.ngOnDestroy(),this._animationTimer!==null&&clearTimeout(this._animationTimer)}attachComponentPortal(e){let i=super.attachComponentPortal(e);return i.location.nativeElement.classList.add("mat-mdc-dialog-component-host"),i}static \u0275fac=(()=>{let e;return function(r){return(e||(e=$t(t)))(r||t)}})();static \u0275cmp=S({type:t,selectors:[["mat-dialog-container"]],hostAttrs:["tabindex","-1",1,"mat-mdc-dialog-container","mdc-dialog"],hostVars:10,hostBindings:function(i,r){i&2&&(Ze("id",r._config.id),N("aria-modal",r._config.ariaModal)("role",r._config.role)("aria-labelledby",r._config.ariaLabel?null:r._ariaLabelledByQueue[0])("aria-label",r._config.ariaLabel)("aria-describedby",r._config.ariaDescribedBy||null),R("_mat-animation-noopable",!r._animationsEnabled)("mat-mdc-dialog-container-with-actions",r._actionSectionCount>0))},features:[Ce],decls:3,vars:0,consts:[[1,"mat-mdc-dialog-inner-container","mdc-dialog__container"],[1,"mat-mdc-dialog-surface","mdc-dialog__surface"],["cdkPortalOutlet",""]],template:function(i,r){i&1&&(f(0,"div",0)(1,"div",1),rt(2,qT,0,0,"ng-template",2),p()())},dependencies:[kn],styles:[`.mat-mdc-dialog-container {
  width: 100%;
  height: 100%;
  display: block;
  box-sizing: border-box;
  max-height: inherit;
  min-height: inherit;
  min-width: inherit;
  max-width: inherit;
  outline: 0;
}

.cdk-overlay-pane.mat-mdc-dialog-panel {
  max-width: var(--mat-dialog-container-max-width, 560px);
  min-width: var(--mat-dialog-container-min-width, 280px);
}
@media (max-width: 599px) {
  .cdk-overlay-pane.mat-mdc-dialog-panel {
    max-width: var(--mat-dialog-container-small-max-width, calc(100vw - 32px));
  }
}

.mat-mdc-dialog-inner-container {
  display: flex;
  flex-direction: row;
  align-items: center;
  justify-content: space-around;
  box-sizing: border-box;
  height: 100%;
  opacity: 0;
  transition: opacity linear var(--mat-dialog-transition-duration, 0ms);
  max-height: inherit;
  min-height: inherit;
  min-width: inherit;
  max-width: inherit;
}
.mdc-dialog--closing .mat-mdc-dialog-inner-container {
  transition: opacity 75ms linear;
  transform: none;
}
.mdc-dialog--open .mat-mdc-dialog-inner-container {
  opacity: 1;
}
._mat-animation-noopable .mat-mdc-dialog-inner-container {
  transition: none;
}

.mat-mdc-dialog-surface {
  display: flex;
  flex-direction: column;
  flex-grow: 0;
  flex-shrink: 0;
  box-sizing: border-box;
  width: 100%;
  height: 100%;
  position: relative;
  overflow-y: auto;
  outline: 0;
  transform: scale(0.8);
  transition: transform var(--mat-dialog-transition-duration, 0ms) cubic-bezier(0, 0, 0.2, 1);
  max-height: inherit;
  min-height: inherit;
  min-width: inherit;
  max-width: inherit;
  box-shadow: var(--mat-dialog-container-elevation-shadow, none);
  border-radius: var(--mat-dialog-container-shape, var(--mat-sys-corner-extra-large, 4px));
  background-color: var(--mat-dialog-container-color, var(--mat-sys-surface, white));
}
[dir=rtl] .mat-mdc-dialog-surface {
  text-align: right;
}
.mdc-dialog--open .mat-mdc-dialog-surface, .mdc-dialog--closing .mat-mdc-dialog-surface {
  transform: none;
}
._mat-animation-noopable .mat-mdc-dialog-surface {
  transition: none;
}
.mat-mdc-dialog-surface::before {
  position: absolute;
  box-sizing: border-box;
  width: 100%;
  height: 100%;
  top: 0;
  left: 0;
  border: 2px solid transparent;
  border-radius: inherit;
  content: "";
  pointer-events: none;
}

.mat-mdc-dialog-title {
  display: block;
  position: relative;
  flex-shrink: 0;
  box-sizing: border-box;
  margin: 0 0 1px;
  padding: var(--mat-dialog-headline-padding, 6px 24px 13px);
}
.mat-mdc-dialog-title::before {
  display: inline-block;
  width: 0;
  height: 40px;
  content: "";
  vertical-align: 0;
}
[dir=rtl] .mat-mdc-dialog-title {
  text-align: right;
}
.mat-mdc-dialog-container .mat-mdc-dialog-title {
  color: var(--mat-dialog-subhead-color, var(--mat-sys-on-surface, rgba(0, 0, 0, 0.87)));
  font-family: var(--mat-dialog-subhead-font, var(--mat-sys-headline-small-font, inherit));
  line-height: var(--mat-dialog-subhead-line-height, var(--mat-sys-headline-small-line-height, 1.5rem));
  font-size: var(--mat-dialog-subhead-size, var(--mat-sys-headline-small-size, 1rem));
  font-weight: var(--mat-dialog-subhead-weight, var(--mat-sys-headline-small-weight, 400));
  letter-spacing: var(--mat-dialog-subhead-tracking, var(--mat-sys-headline-small-tracking, 0.03125em));
}

.mat-mdc-dialog-content {
  display: block;
  flex-grow: 1;
  box-sizing: border-box;
  margin: 0;
  overflow: auto;
  max-height: 65vh;
}
.mat-mdc-dialog-content > :first-child {
  margin-top: 0;
}
.mat-mdc-dialog-content > :last-child {
  margin-bottom: 0;
}
.mat-mdc-dialog-container .mat-mdc-dialog-content {
  color: var(--mat-dialog-supporting-text-color, var(--mat-sys-on-surface-variant, rgba(0, 0, 0, 0.6)));
  font-family: var(--mat-dialog-supporting-text-font, var(--mat-sys-body-medium-font, inherit));
  line-height: var(--mat-dialog-supporting-text-line-height, var(--mat-sys-body-medium-line-height, 1.5rem));
  font-size: var(--mat-dialog-supporting-text-size, var(--mat-sys-body-medium-size, 1rem));
  font-weight: var(--mat-dialog-supporting-text-weight, var(--mat-sys-body-medium-weight, 400));
  letter-spacing: var(--mat-dialog-supporting-text-tracking, var(--mat-sys-body-medium-tracking, 0.03125em));
}
.mat-mdc-dialog-container .mat-mdc-dialog-content {
  padding: var(--mat-dialog-content-padding, 20px 24px);
}
.mat-mdc-dialog-container-with-actions .mat-mdc-dialog-content {
  padding: var(--mat-dialog-with-actions-content-padding, 20px 24px 0);
}
.mat-mdc-dialog-container .mat-mdc-dialog-title + .mat-mdc-dialog-content {
  padding-top: 0;
}

.mat-mdc-dialog-actions {
  display: flex;
  position: relative;
  flex-shrink: 0;
  flex-wrap: wrap;
  align-items: center;
  box-sizing: border-box;
  min-height: 52px;
  margin: 0;
  border-top: 1px solid transparent;
  padding: var(--mat-dialog-actions-padding, 16px 24px);
  justify-content: var(--mat-dialog-actions-alignment, flex-end);
}
@media (forced-colors: active) {
  .mat-mdc-dialog-actions {
    border-top-color: CanvasText;
  }
}
.mat-mdc-dialog-actions.mat-mdc-dialog-actions-align-start, .mat-mdc-dialog-actions[align=start] {
  justify-content: start;
}
.mat-mdc-dialog-actions.mat-mdc-dialog-actions-align-center, .mat-mdc-dialog-actions[align=center] {
  justify-content: center;
}
.mat-mdc-dialog-actions.mat-mdc-dialog-actions-align-end, .mat-mdc-dialog-actions[align=end] {
  justify-content: flex-end;
}
.mat-mdc-dialog-actions .mat-button-base + .mat-button-base,
.mat-mdc-dialog-actions .mat-mdc-button-base + .mat-mdc-button-base {
  margin-left: 8px;
}
[dir=rtl] .mat-mdc-dialog-actions .mat-button-base + .mat-button-base,
[dir=rtl] .mat-mdc-dialog-actions .mat-mdc-button-base + .mat-mdc-button-base {
  margin-left: 0;
  margin-right: 8px;
}

.mat-mdc-dialog-component-host {
  display: contents;
}
`],encapsulation:2})}return t})(),DC="--mat-dialog-transition-duration";function xC(t){return t==null?null:typeof t=="number"?t:t.endsWith("ms")?fi(t.substring(0,t.length-2)):t.endsWith("s")?fi(t.substring(0,t.length-1))*1e3:t==="0"?0:null}var Ld=(function(t){return t[t.OPEN=0]="OPEN",t[t.CLOSING=1]="CLOSING",t[t.CLOSED=2]="CLOSED",t})(Ld||{}),qi=class{_ref;_config;_containerInstance;componentInstance;componentRef=null;disableClose;id;_afterOpened=new Ci(1);_beforeClosed=new Ci(1);_result;_closeFallbackTimeout;_state=Ld.OPEN;_closeInteractionType;constructor(n,e,i){this._ref=n,this._config=e,this._containerInstance=i,this.disableClose=e.disableClose,this.id=n.id,n.addPanelClass("mat-mdc-dialog-panel"),i._animationStateChanged.pipe(Fe(r=>r.state==="opened"),bt(1)).subscribe(()=>{this._afterOpened.next(),this._afterOpened.complete()}),i._animationStateChanged.pipe(Fe(r=>r.state==="closed"),bt(1)).subscribe(()=>{clearTimeout(this._closeFallbackTimeout),this._finishDialogClose()}),n.overlayRef.detachments().subscribe(()=>{this._beforeClosed.next(this._result),this._beforeClosed.complete(),this._finishDialogClose()}),_t(this.backdropClick(),this.keydownEvents().pipe(Fe(r=>r.keyCode===27&&!this.disableClose&&!We(r)))).subscribe(r=>{this.disableClose||(r.preventDefault(),XT(this,r.type==="keydown"?"keyboard":"mouse"))})}close(n){let e=this._config.closePredicate;e&&!e(n,this._config,this.componentInstance)||(this._result=n,this._containerInstance._animationStateChanged.pipe(Fe(i=>i.state==="closing"),bt(1)).subscribe(i=>{this._beforeClosed.next(n),this._beforeClosed.complete(),this._ref.overlayRef.detachBackdrop(),this._closeFallbackTimeout=setTimeout(()=>this._finishDialogClose(),i.totalTime+100)}),this._state=Ld.CLOSING,this._containerInstance._startExitAnimation())}afterOpened(){return this._afterOpened}afterClosed(){return this._ref.closed}beforeClosed(){return this._beforeClosed}backdropClick(){return this._ref.backdropClick}keydownEvents(){return this._ref.keydownEvents}updatePosition(n){let e=this._ref.config.positionStrategy;return n&&(n.left||n.right)?n.left?e.left(n.left):e.right(n.right):e.centerHorizontally(),n&&(n.top||n.bottom)?n.top?e.top(n.top):e.bottom(n.bottom):e.centerVertically(),this._ref.updatePosition(),this}updateSize(n="",e=""){return this._ref.updateSize(n,e),this}addPanelClass(n){return this._ref.addPanelClass(n),this}removePanelClass(n){return this._ref.removePanelClass(n),this}getState(){return this._state}_finishDialogClose(){this._state=Ld.CLOSED,this._ref.close(this._result,{focusOrigin:this._closeInteractionType}),this.componentInstance=null}};function XT(t,n,e){return t._closeInteractionType=n,t.close(e)}var Vh=new y("MatMdcDialogData"),JT=new y("mat-mdc-dialog-default-options"),eA=new y("mat-mdc-dialog-scroll-strategy",{providedIn:"root",factory:()=>{let t=c(W);return()=>zr(t)}}),Bd=(()=>{class t{_defaultOptions=c(JT,{optional:!0});_scrollStrategy=c(eA);_parentDialog=c(t,{optional:!0,skipSelf:!0});_idGenerator=c(De);_injector=c(W);_dialog=c(Rh);_animationsDisabled=Ee();_openDialogsAtThisLevel=[];_afterAllClosedAtThisLevel=new M;_afterOpenedAtThisLevel=new M;dialogConfigClass=Vd;_dialogRefConstructor;_dialogContainerType;_dialogDataToken;get openDialogs(){return this._parentDialog?this._parentDialog.openDialogs:this._openDialogsAtThisLevel}get afterOpened(){return this._parentDialog?this._parentDialog.afterOpened:this._afterOpenedAtThisLevel}_getAfterAllClosed(){let e=this._parentDialog;return e?e._getAfterAllClosed():this._afterAllClosedAtThisLevel}afterAllClosed=fr(()=>this.openDialogs.length?this._getAfterAllClosed():this._getAfterAllClosed().pipe(Ge(void 0)));constructor(){this._dialogRefConstructor=qi,this._dialogContainerType=QT,this._dialogDataToken=Vh}open(e,i){let r;i=I(I({},this._defaultOptions||new Vd),i),i.id=i.id||this._idGenerator.getId("mat-mdc-dialog-"),i.scrollStrategy=i.scrollStrategy||this._scrollStrategy();let o=this._dialog.open(e,le(I({},i),{positionStrategy:pi(this._injector).centerHorizontally().centerVertically(),disableClose:!0,closePredicate:void 0,closeOnDestroy:!1,closeOnOverlayDetachments:!1,disableAnimations:this._animationsDisabled||i.enterAnimationDuration?.toLocaleString()==="0"||i.exitAnimationDuration?.toString()==="0",container:{type:this._dialogContainerType,providers:()=>[{provide:this.dialogConfigClass,useValue:i},{provide:Yi,useValue:i}]},templateContext:()=>({dialogRef:r}),providers:(a,s,l)=>(r=new this._dialogRefConstructor(a,i,l),r.updatePosition(i?.position),[{provide:this._dialogContainerType,useValue:l},{provide:this._dialogDataToken,useValue:s.data},{provide:this._dialogRefConstructor,useValue:r}])}));return r.componentRef=o.componentRef,r.componentInstance=o.componentInstance,this.openDialogs.push(r),this.afterOpened.next(r),r.afterClosed().subscribe(()=>{let a=this.openDialogs.indexOf(r);a>-1&&(this.openDialogs.splice(a,1),this.openDialogs.length||this._getAfterAllClosed().next())}),r}closeAll(){this._closeDialogs(this.openDialogs)}getDialogById(e){return this.openDialogs.find(i=>i.id===e)}ngOnDestroy(){this._closeDialogs(this._openDialogsAtThisLevel),this._afterAllClosedAtThisLevel.complete(),this._afterOpenedAtThisLevel.complete()}_closeDialogs(e){let i=e.length;for(;i--;)e[i].close()}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var wC=(()=>{class t{_dialogRef=c(qi,{optional:!0});_elementRef=c(P);_dialog=c(Bd);constructor(){}ngOnInit(){this._dialogRef||(this._dialogRef=tA(this._elementRef,this._dialog.openDialogs)),this._dialogRef&&Promise.resolve().then(()=>{this._onAdd()})}ngOnDestroy(){this._dialogRef?._containerInstance&&Promise.resolve().then(()=>{this._onRemove()})}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t})}return t})(),jd=(()=>{class t extends wC{id=c(De).getId("mat-mdc-dialog-title-");_onAdd(){this._dialogRef._containerInstance?._addAriaLabelledBy?.(this.id)}_onRemove(){this._dialogRef?._containerInstance?._removeAriaLabelledBy?.(this.id)}static \u0275fac=(()=>{let e;return function(r){return(e||(e=$t(t)))(r||t)}})();static \u0275dir=$({type:t,selectors:[["","mat-dialog-title",""],["","matDialogTitle",""]],hostAttrs:[1,"mat-mdc-dialog-title","mdc-dialog__title"],hostVars:1,hostBindings:function(i,r){i&2&&Ze("id",r.id)},inputs:{id:"id"},exportAs:["matDialogTitle"],features:[Ce]})}return t})(),Hd=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","mat-dialog-content",""],["mat-dialog-content"],["","matDialogContent",""]],hostAttrs:[1,"mat-mdc-dialog-content","mdc-dialog__content"],features:[Rp([_h])]})}return t})(),EC=(()=>{class t extends wC{align;_onAdd(){this._dialogRef._containerInstance?._updateActionSectionCount?.(1)}_onRemove(){this._dialogRef._containerInstance?._updateActionSectionCount?.(-1)}static \u0275fac=(()=>{let e;return function(r){return(e||(e=$t(t)))(r||t)}})();static \u0275dir=$({type:t,selectors:[["","mat-dialog-actions",""],["mat-dialog-actions"],["","matDialogActions",""]],hostAttrs:[1,"mat-mdc-dialog-actions","mdc-dialog__actions"],hostVars:6,hostBindings:function(i,r){i&2&&R("mat-mdc-dialog-actions-align-start",r.align==="start")("mat-mdc-dialog-actions-align-center",r.align==="center")("mat-mdc-dialog-actions-align-end",r.align==="end")},inputs:{align:"align"},features:[Ce]})}return t})();function tA(t,n){let e=t.nativeElement.parentElement;for(;e&&!e.classList.contains("mat-mdc-dialog-container");)e=e.parentElement;return e?n.find(i=>i.id===e.id):null}var Qo=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({providers:[Bd],imports:[fC,Lt,Zn,he]})}return t})();function IC(t){return Error(`Unable to find icon with the name "${t}"`)}function nA(){return Error("Could not find HttpClient for use with Angular Material icons. Please add provideHttpClient() to your providers.")}function SC(t){return Error(`The URL provided to MatIconRegistry was not trusted as a resource URL via Angular's DomSanitizer. Attempted URL was "${t}".`)}function kC(t){return Error(`The literal provided to MatIconRegistry was not trusted as safe HTML by Angular's DomSanitizer. Attempted literal was "${t}".`)}var gi=class{url;svgText;options;svgElement=null;constructor(n,e,i){this.url=n,this.svgText=e,this.options=i}},AC=(()=>{class t{_httpClient;_sanitizer;_errorHandler;_document;_svgIconConfigs=new Map;_iconSetConfigs=new Map;_cachedIconsByUrl=new Map;_inProgressUrlFetches=new Map;_fontCssClassesByAlias=new Map;_resolvers=[];_defaultFontSetClass=["material-icons","mat-ligature-font"];constructor(e,i,r,o){this._httpClient=e,this._sanitizer=i,this._errorHandler=o,this._document=r}addSvgIcon(e,i,r){return this.addSvgIconInNamespace("",e,i,r)}addSvgIconLiteral(e,i,r){return this.addSvgIconLiteralInNamespace("",e,i,r)}addSvgIconInNamespace(e,i,r,o){return this._addSvgIconConfig(e,i,new gi(r,null,o))}addSvgIconResolver(e){return this._resolvers.push(e),this}addSvgIconLiteralInNamespace(e,i,r,o){let a=this._sanitizer.sanitize(it.HTML,r);if(!a)throw kC(r);let s=Gr(a);return this._addSvgIconConfig(e,i,new gi("",s,o))}addSvgIconSet(e,i){return this.addSvgIconSetInNamespace("",e,i)}addSvgIconSetLiteral(e,i){return this.addSvgIconSetLiteralInNamespace("",e,i)}addSvgIconSetInNamespace(e,i,r){return this._addSvgIconSetConfig(e,new gi(i,null,r))}addSvgIconSetLiteralInNamespace(e,i,r){let o=this._sanitizer.sanitize(it.HTML,i);if(!o)throw kC(i);let a=Gr(o);return this._addSvgIconSetConfig(e,new gi("",a,r))}registerFontClassAlias(e,i=e){return this._fontCssClassesByAlias.set(e,i),this}classNameForFontAlias(e){return this._fontCssClassesByAlias.get(e)||e}setDefaultFontSetClass(...e){return this._defaultFontSetClass=e,this}getDefaultFontSetClass(){return this._defaultFontSetClass}getSvgIconFromUrl(e){let i=this._sanitizer.sanitize(it.RESOURCE_URL,e);if(!i)throw SC(e);let r=this._cachedIconsByUrl.get(i);return r?Ue(Ud(r)):this._loadSvgIconFromConfig(new gi(e,null)).pipe(Ft(o=>this._cachedIconsByUrl.set(i,o)),xe(o=>Ud(o)))}getNamedSvgIcon(e,i=""){let r=TC(i,e),o=this._svgIconConfigs.get(r);if(o)return this._getSvgFromConfig(o);if(o=this._getIconConfigFromResolvers(i,e),o)return this._svgIconConfigs.set(r,o),this._getSvgFromConfig(o);let a=this._iconSetConfigs.get(i);return a?this._getSvgFromIconSetConfigs(e,a):Ea(IC(r))}ngOnDestroy(){this._resolvers=[],this._svgIconConfigs.clear(),this._iconSetConfigs.clear(),this._cachedIconsByUrl.clear()}_getSvgFromConfig(e){return e.svgText?Ue(Ud(this._svgElementFromConfig(e))):this._loadSvgIconFromConfig(e).pipe(xe(i=>Ud(i)))}_getSvgFromIconSetConfigs(e,i){let r=this._extractIconWithNameFromAnySet(e,i);if(r)return Ue(r);let o=i.filter(a=>!a.svgText).map(a=>this._loadSvgIconSetFromConfig(a).pipe(Vl(s=>{let d=`Loading icon set URL: ${this._sanitizer.sanitize(it.RESOURCE_URL,a.url)} failed: ${s.message}`;return this._errorHandler.handleError(new Error(d)),Ue(null)})));return mr(o).pipe(xe(()=>{let a=this._extractIconWithNameFromAnySet(e,i);if(!a)throw IC(e);return a}))}_extractIconWithNameFromAnySet(e,i){for(let r=i.length-1;r>=0;r--){let o=i[r];if(o.svgText&&o.svgText.toString().indexOf(e)>-1){let a=this._svgElementFromConfig(o),s=this._extractSvgIconFromSet(a,e,o.options);if(s)return s}}return null}_loadSvgIconFromConfig(e){return this._fetchIcon(e).pipe(Ft(i=>e.svgText=i),xe(()=>this._svgElementFromConfig(e)))}_loadSvgIconSetFromConfig(e){return e.svgText?Ue(null):this._fetchIcon(e).pipe(Ft(i=>e.svgText=i))}_extractSvgIconFromSet(e,i,r){let o=e.querySelector(`[id="${i}"]`);if(!o)return null;let a=o.cloneNode(!0);if(a.removeAttribute("id"),a.nodeName.toLowerCase()==="svg")return this._setSvgAttributes(a,r);if(a.nodeName.toLowerCase()==="symbol")return this._setSvgAttributes(this._toSvgElement(a),r);let s=this._svgElementFromString(Gr("<svg></svg>"));return s.appendChild(a),this._setSvgAttributes(s,r)}_svgElementFromString(e){let i=this._document.createElement("DIV");i.innerHTML=e;let r=i.querySelector("svg");if(!r)throw Error("<svg> tag not found");return r}_toSvgElement(e){let i=this._svgElementFromString(Gr("<svg></svg>")),r=e.attributes;for(let o=0;o<r.length;o++){let{name:a,value:s}=r[o];a!=="id"&&i.setAttribute(a,s)}for(let o=0;o<e.childNodes.length;o++)e.childNodes[o].nodeType===this._document.ELEMENT_NODE&&i.appendChild(e.childNodes[o].cloneNode(!0));return i}_setSvgAttributes(e,i){return e.setAttribute("fit",""),e.setAttribute("height","100%"),e.setAttribute("width","100%"),e.setAttribute("preserveAspectRatio","xMidYMid meet"),e.setAttribute("focusable","false"),i&&i.viewBox&&e.setAttribute("viewBox",i.viewBox),e}_fetchIcon(e){let{url:i,options:r}=e,o=r?.withCredentials??!1;if(!this._httpClient)throw nA();if(i==null)throw Error(`Cannot fetch icon from URL "${i}".`);let a=this._sanitizer.sanitize(it.RESOURCE_URL,i);if(!a)throw SC(i);let s=this._inProgressUrlFetches.get(a);if(s)return s;let l=this._httpClient.get(a,{responseType:"text",withCredentials:o}).pipe(xe(d=>Gr(d)),Di(()=>this._inProgressUrlFetches.delete(a)),Ia());return this._inProgressUrlFetches.set(a,l),l}_addSvgIconConfig(e,i,r){return this._svgIconConfigs.set(TC(e,i),r),this}_addSvgIconSetConfig(e,i){let r=this._iconSetConfigs.get(e);return r?r.push(i):this._iconSetConfigs.set(e,[i]),this}_svgElementFromConfig(e){if(!e.svgElement){let i=this._svgElementFromString(e.svgText);this._setSvgAttributes(i,e.options),e.svgElement=i}return e.svgElement}_getIconConfigFromResolvers(e,i){for(let r=0;r<this._resolvers.length;r++){let o=this._resolvers[r](i,e);if(o)return iA(o)?new gi(o.url,null,o.options):new gi(o,null)}}static \u0275fac=function(i){return new(i||t)(H(ct,8),H(jr),H(K,8),H(yt))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();function Ud(t){return t.cloneNode(!0)}function TC(t,n){return t+":"+n}function iA(t){return!!(t.url&&t.options)}var rA=["*"],oA=new y("MAT_ICON_DEFAULT_OPTIONS"),aA=new y("mat-icon-location",{providedIn:"root",factory:()=>{let t=c(K),n=t?t.location:null;return{getPathname:()=>n?n.pathname+n.search:""}}}),RC=["clip-path","color-profile","src","cursor","fill","filter","marker","marker-start","marker-mid","marker-end","mask","stroke"],sA=RC.map(t=>`[${t}]`).join(", "),lA=/^url\(['"]?#(.*?)['"]?\)$/,dt=(()=>{class t{_elementRef=c(P);_iconRegistry=c(AC);_location=c(aA);_errorHandler=c(yt);_defaultColor;get color(){return this._color||this._defaultColor}set color(e){this._color=e}_color;inline=!1;get svgIcon(){return this._svgIcon}set svgIcon(e){e!==this._svgIcon&&(e?this._updateSvgIcon(e):this._svgIcon&&this._clearSvgElement(),this._svgIcon=e)}_svgIcon;get fontSet(){return this._fontSet}set fontSet(e){let i=this._cleanupFontValue(e);i!==this._fontSet&&(this._fontSet=i,this._updateFontIconClasses())}_fontSet;get fontIcon(){return this._fontIcon}set fontIcon(e){let i=this._cleanupFontValue(e);i!==this._fontIcon&&(this._fontIcon=i,this._updateFontIconClasses())}_fontIcon;_previousFontSetClass=[];_previousFontIconClass;_svgName=null;_svgNamespace=null;_previousPath;_elementsWithExternalReferences;_currentIconFetch=de.EMPTY;constructor(){let e=c(new on("aria-hidden"),{optional:!0}),i=c(oA,{optional:!0});i&&(i.color&&(this.color=this._defaultColor=i.color),i.fontSet&&(this.fontSet=i.fontSet)),e||this._elementRef.nativeElement.setAttribute("aria-hidden","true")}_splitIconName(e){if(!e)return["",""];let i=e.split(":");switch(i.length){case 1:return["",i[0]];case 2:return i;default:throw Error(`Invalid icon name: "${e}"`)}}ngOnInit(){this._updateFontIconClasses()}ngAfterViewChecked(){let e=this._elementsWithExternalReferences;if(e&&e.size){let i=this._location.getPathname();i!==this._previousPath&&(this._previousPath=i,this._prependPathToReferences(i))}}ngOnDestroy(){this._currentIconFetch.unsubscribe(),this._elementsWithExternalReferences&&this._elementsWithExternalReferences.clear()}_usingFontIcon(){return!this.svgIcon}_setSvgElement(e){this._clearSvgElement();let i=this._location.getPathname();this._previousPath=i,this._cacheChildrenWithExternalReferences(e),this._prependPathToReferences(i),this._elementRef.nativeElement.appendChild(e)}_clearSvgElement(){let e=this._elementRef.nativeElement,i=e.childNodes.length;for(this._elementsWithExternalReferences&&this._elementsWithExternalReferences.clear();i--;){let r=e.childNodes[i];(r.nodeType!==1||r.nodeName.toLowerCase()==="svg")&&r.remove()}}_updateFontIconClasses(){if(!this._usingFontIcon())return;let e=this._elementRef.nativeElement,i=(this.fontSet?this._iconRegistry.classNameForFontAlias(this.fontSet).split(/ +/):this._iconRegistry.getDefaultFontSetClass()).filter(r=>r.length>0);this._previousFontSetClass.forEach(r=>e.classList.remove(r)),i.forEach(r=>e.classList.add(r)),this._previousFontSetClass=i,this.fontIcon!==this._previousFontIconClass&&!i.includes("mat-ligature-font")&&(this._previousFontIconClass&&e.classList.remove(this._previousFontIconClass),this.fontIcon&&e.classList.add(this.fontIcon),this._previousFontIconClass=this.fontIcon)}_cleanupFontValue(e){return typeof e=="string"?e.trim().split(" ")[0]:e}_prependPathToReferences(e){let i=this._elementsWithExternalReferences;i&&i.forEach((r,o)=>{r.forEach(a=>{o.setAttribute(a.name,`url('${e}#${a.value}')`)})})}_cacheChildrenWithExternalReferences(e){let i=e.querySelectorAll(sA),r=this._elementsWithExternalReferences=this._elementsWithExternalReferences||new Map;for(let o=0;o<i.length;o++)RC.forEach(a=>{let s=i[o],l=s.getAttribute(a),d=l?l.match(lA):null;if(d){let u=r.get(s);u||(u=[],r.set(s,u)),u.push({name:a,value:d[1]})}})}_updateSvgIcon(e){if(this._svgNamespace=null,this._svgName=null,this._currentIconFetch.unsubscribe(),e){let[i,r]=this._splitIconName(e);i&&(this._svgNamespace=i),r&&(this._svgName=r),this._currentIconFetch=this._iconRegistry.getNamedSvgIcon(r,i).pipe(bt(1)).subscribe(o=>this._setSvgElement(o),o=>{let a=`Error retrieving icon ${i}:${r}! ${o.message}`;this._errorHandler.handleError(new Error(a))})}}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-icon"]],hostAttrs:["role","img",1,"mat-icon","notranslate"],hostVars:10,hostBindings:function(i,r){i&2&&(N("data-mat-icon-type",r._usingFontIcon()?"font":"svg")("data-mat-icon-name",r._svgName||r.fontIcon)("data-mat-icon-namespace",r._svgNamespace||r.fontSet)("fontIcon",r._usingFontIcon()?r.fontIcon:null),st(r.color?"mat-"+r.color:""),R("mat-icon-inline",r.inline)("mat-icon-no-color",r.color!=="primary"&&r.color!=="accent"&&r.color!=="warn"))},inputs:{color:"color",inline:[2,"inline","inline",U],svgIcon:"svgIcon",fontSet:"fontSet",fontIcon:"fontIcon"},exportAs:["matIcon"],ngContentSelectors:rA,decls:1,vars:0,template:function(i,r){i&1&&(Ae(),oe(0))},styles:[`mat-icon, mat-icon.mat-primary, mat-icon.mat-accent, mat-icon.mat-warn {
  color: var(--mat-icon-color, inherit);
}

.mat-icon {
  -webkit-user-select: none;
  user-select: none;
  background-repeat: no-repeat;
  display: inline-block;
  fill: currentColor;
  height: 24px;
  width: 24px;
  overflow: hidden;
}
.mat-icon.mat-icon-inline {
  font-size: inherit;
  height: inherit;
  line-height: inherit;
  width: inherit;
}
.mat-icon.mat-ligature-font[fontIcon]::before {
  content: attr(fontIcon);
}

[dir=rtl] .mat-icon-rtl-mirror {
  transform: scale(-1, 1);
}

.mat-form-field:not(.mat-form-field-appearance-legacy) .mat-form-field-prefix .mat-icon,
.mat-form-field:not(.mat-form-field-appearance-legacy) .mat-form-field-suffix .mat-icon {
  display: block;
}
.mat-form-field:not(.mat-form-field-appearance-legacy) .mat-form-field-prefix .mat-icon-button .mat-icon,
.mat-form-field:not(.mat-form-field-appearance-legacy) .mat-form-field-suffix .mat-icon-button .mat-icon {
  margin: auto;
}
`],encapsulation:2,changeDetection:0})}return t})(),ut=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[he]})}return t})();var zd=class t{constructor(n){this.http=n}getRecommendations(n,e="gemini",i="normal",r,o,a,s="recommend",l){return this.http.post("/api/recommendations",{prompt:n,provider:e,mood:i,locationContext:r??null,weatherContext:o??null,promptSetName:a??null,mode:s,activeTracks:l??null},{context:new jo().set(fh,!0)})}static \u0275fac=function(e){return new(e||t)(H(ct))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})};var Zi=class t{constructor(n){this.http=n}logTrackEvent(n,e,i,r,o){let a={eventType:n,artist:e,album:i,title:r,durationSeconds:o??null,timestamp:new Date().toISOString()};return this.http.post("/api/session/events",a)}getMemoryStatus(){return this.http.get("/api/session/memory")}bustMemory(){return this.http.delete("/api/session/memory")}getHistory(){return this.http.get("/api/session/history")}getEnrichedSuggestions(n){return this.http.get(`/api/session/reply/${n}/suggestions`)}setActiveReply(n){return this.http.post("/api/session/active-reply",{replyId:n})}static \u0275fac=function(e){return new(e||t)(H(ct))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})};var Xo=class t{constructor(n){this.http=n}getSettings(){return this.http.get("/api/settings")}updateSettings(n){return this.http.put("/api/settings",n)}getDefaults(){return this.http.get("/api/settings/defaults")}static \u0275fac=function(e){return new(e||t)(H(ct))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})};var $d=class t{http=c(ct);locationLabel=C(null);locationContext=C(null);weatherContext=C(null);constructor(){this.http.get("/api/environment/context").subscribe({next:n=>{this.locationLabel.set(n.locationLabel??null),this.locationContext.set(n.locationContext??null),this.weatherContext.set(n.weatherContext??null)},error:()=>{}})}static \u0275fac=function(e){return new(e||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})};var Jo=class t{constructor(n){this.http=n}_promptSets=C([]);_activePromptSet=C(null);promptSets=this._promptSets.asReadonly();activePromptSet=this._activePromptSet.asReadonly();loadAll(){return this.http.get("/api/prompt-sets").pipe(Ft(n=>this._promptSets.set(n)))}getActiveName(){return this.http.get("/api/prompt-sets/active")}setActive(n){return this.http.put("/api/prompt-sets/active",{name:n}).pipe(Ft(()=>{let e=this._promptSets().find(i=>i.name===n)??null;this._activePromptSet.set(e)}))}create(n){return this.http.post("/api/prompt-sets",n).pipe(Ft(e=>this._promptSets.update(i=>[...i,e].sort((r,o)=>r.name.localeCompare(o.name)))))}update(n,e){return this.http.put(`/api/prompt-sets/${n}`,e).pipe(Ft(i=>{this._promptSets.update(r=>r.map(o=>o.id===n?i:o)),this._activePromptSet()?.id===n&&this._activePromptSet.set(i)}))}delete(n){return this.http.delete(`/api/prompt-sets/${n}`).pipe(Ft(()=>this._promptSets.update(e=>e.filter(i=>i.id!==n))))}async init(){let[n,e]=await Promise.all([this.http.get("/api/prompt-sets").toPromise(),this.http.get("/api/prompt-sets/active").toPromise()]),i=n??[];this._promptSets.set(i);let r=i.find(o=>o.name===e?.name)??i[0]??null;this._activePromptSet.set(r)}static \u0275fac=function(e){return new(e||t)(H(ct))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})};var UC=(()=>{class t{_renderer;_elementRef;onChange=e=>{};onTouched=()=>{};constructor(e,i){this._renderer=e,this._elementRef=i}setProperty(e,i){this._renderer.setProperty(this._elementRef.nativeElement,e,i)}registerOnTouched(e){this.onTouched=e}registerOnChange(e){this.onChange=e}setDisabledState(e){this.setProperty("disabled",e)}static \u0275fac=function(i){return new(i||t)(re(Re),re(P))};static \u0275dir=$({type:t})}return t})(),uA=(()=>{class t extends UC{static \u0275fac=(()=>{let e;return function(r){return(e||(e=$t(t)))(r||t)}})();static \u0275dir=$({type:t,features:[Ce]})}return t})(),Zr=new y("");var fA={provide:Zr,useExisting:Ct(()=>eu),multi:!0};function mA(){let t=an()?an().getUserAgent():"";return/android (\d+)/.test(t.toLowerCase())}var pA=new y(""),eu=(()=>{class t extends UC{_compositionMode;_composing=!1;constructor(e,i,r){super(e,i),this._compositionMode=r,this._compositionMode==null&&(this._compositionMode=!mA())}writeValue(e){let i=e??"";this.setProperty("value",i)}_handleInput(e){(!this._compositionMode||this._compositionMode&&!this._composing)&&this.onChange(e)}_compositionStart(){this._composing=!0}_compositionEnd(e){this._composing=!1,this._compositionMode&&this.onChange(e)}static \u0275fac=function(i){return new(i||t)(re(Re),re(P),re(pA,8))};static \u0275dir=$({type:t,selectors:[["input","formControlName","",3,"type","checkbox"],["textarea","formControlName",""],["input","formControl","",3,"type","checkbox"],["textarea","formControl",""],["input","ngModel","",3,"type","checkbox"],["textarea","ngModel",""],["","ngDefaultControl",""]],hostBindings:function(i,r){i&1&&w("input",function(a){return r._handleInput(a.target.value)})("blur",function(){return r.onTouched()})("compositionstart",function(){return r._compositionStart()})("compositionend",function(a){return r._compositionEnd(a.target.value)})},standalone:!1,features:[Ie([fA]),Ce]})}return t})();function Uh(t){return t==null||zh(t)===0}function zh(t){return t==null?null:Array.isArray(t)||typeof t=="string"?t.length:t instanceof Set?t.size:null}var oa=new y(""),tu=new y(""),hA=/^(?=.{1,254}$)(?=.{1,64}@)[a-zA-Z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[a-zA-Z0-9!#$%&'*+/=?^_`{|}~-]+)*@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*$/,na=class{static min(n){return gA(n)}static max(n){return _A(n)}static required(n){return bA(n)}static requiredTrue(n){return vA(n)}static email(n){return yA(n)}static minLength(n){return CA(n)}static maxLength(n){return DA(n)}static pattern(n){return xA(n)}static nullValidator(n){return zC()}static compose(n){return ZC(n)}static composeAsync(n){return KC(n)}};function gA(t){return n=>{if(n.value==null||t==null)return null;let e=parseFloat(n.value);return!isNaN(e)&&e<t?{min:{min:t,actual:n.value}}:null}}function _A(t){return n=>{if(n.value==null||t==null)return null;let e=parseFloat(n.value);return!isNaN(e)&&e>t?{max:{max:t,actual:n.value}}:null}}function bA(t){return Uh(t.value)?{required:!0}:null}function vA(t){return t.value===!0?null:{required:!0}}function yA(t){return Uh(t.value)||hA.test(t.value)?null:{email:!0}}function CA(t){return n=>{let e=n.value?.length??zh(n.value);return e===null||e===0?null:e<t?{minlength:{requiredLength:t,actualLength:e}}:null}}function DA(t){return n=>{let e=n.value?.length??zh(n.value);return e!==null&&e>t?{maxlength:{requiredLength:t,actualLength:e}}:null}}function xA(t){if(!t)return zC;let n,e;return typeof t=="string"?(e="",t.charAt(0)!=="^"&&(e+="^"),e+=t,t.charAt(t.length-1)!=="$"&&(e+="$"),n=new RegExp(e)):(e=t.toString(),n=t),i=>{if(Uh(i.value))return null;let r=i.value;return n.test(r)?null:{pattern:{requiredPattern:e,actualValue:r}}}}function zC(t){return null}function $C(t){return t!=null}function WC(t){return Oo(t)?Kt(t):t}function GC(t){let n={};return t.forEach(e=>{n=e!=null?I(I({},n),e):n}),Object.keys(n).length===0?null:n}function YC(t,n){return n.map(e=>e(t))}function wA(t){return!t.validate}function qC(t){return t.map(n=>wA(n)?n:e=>n.validate(e))}function ZC(t){if(!t)return null;let n=t.filter($C);return n.length==0?null:function(e){return GC(YC(e,n))}}function $h(t){return t!=null?ZC(qC(t)):null}function KC(t){if(!t)return null;let n=t.filter($C);return n.length==0?null:function(e){let i=YC(e,n).map(WC);return mr(i).pipe(xe(GC))}}function Wh(t){return t!=null?KC(qC(t)):null}function NC(t,n){return t===null?[n]:Array.isArray(t)?[...t,n]:[t,n]}function QC(t){return t._rawValidators}function XC(t){return t._rawAsyncValidators}function Bh(t){return t?Array.isArray(t)?t:[t]:[]}function Gd(t,n){return Array.isArray(t)?t.includes(n):t===n}function FC(t,n){let e=Bh(n);return Bh(t).forEach(r=>{Gd(e,r)||e.push(r)}),e}function PC(t,n){return Bh(n).filter(e=>!Gd(t,e))}var Yd=class{get value(){return this.control?this.control.value:null}get valid(){return this.control?this.control.valid:null}get invalid(){return this.control?this.control.invalid:null}get pending(){return this.control?this.control.pending:null}get disabled(){return this.control?this.control.disabled:null}get enabled(){return this.control?this.control.enabled:null}get errors(){return this.control?this.control.errors:null}get pristine(){return this.control?this.control.pristine:null}get dirty(){return this.control?this.control.dirty:null}get touched(){return this.control?this.control.touched:null}get status(){return this.control?this.control.status:null}get untouched(){return this.control?this.control.untouched:null}get statusChanges(){return this.control?this.control.statusChanges:null}get valueChanges(){return this.control?this.control.valueChanges:null}get path(){return null}_composedValidatorFn;_composedAsyncValidatorFn;_rawValidators=[];_rawAsyncValidators=[];_setValidators(n){this._rawValidators=n||[],this._composedValidatorFn=$h(this._rawValidators)}_setAsyncValidators(n){this._rawAsyncValidators=n||[],this._composedAsyncValidatorFn=Wh(this._rawAsyncValidators)}get validator(){return this._composedValidatorFn||null}get asyncValidator(){return this._composedAsyncValidatorFn||null}_onDestroyCallbacks=[];_registerOnDestroy(n){this._onDestroyCallbacks.push(n)}_invokeOnDestroyCallbacks(){this._onDestroyCallbacks.forEach(n=>n()),this._onDestroyCallbacks=[]}reset(n=void 0){this.control?.reset(n)}hasError(n,e){return this.control?this.control.hasError(n,e):!1}getError(n,e){return this.control?this.control.getError(n,e):null}},bi=class extends Yd{name;get formDirective(){return null}get path(){return null}},Fn=class extends Yd{_parent=null;name=null;valueAccessor=null},qd=class{_cd;constructor(n){this._cd=n}get isTouched(){return this._cd?.control?._touched?.(),!!this._cd?.control?.touched}get isUntouched(){return!!this._cd?.control?.untouched}get isPristine(){return this._cd?.control?._pristine?.(),!!this._cd?.control?.pristine}get isDirty(){return!!this._cd?.control?.dirty}get isValid(){return this._cd?.control?._status?.(),!!this._cd?.control?.valid}get isInvalid(){return!!this._cd?.control?.invalid}get isPending(){return!!this._cd?.control?.pending}get isSubmitted(){return this._cd?._submitted?.(),!!this._cd?.submitted}};var JC=(()=>{class t extends qd{constructor(e){super(e)}static \u0275fac=function(i){return new(i||t)(re(Fn,2))};static \u0275dir=$({type:t,selectors:[["","formControlName",""],["","ngModel",""],["","formControl",""]],hostVars:14,hostBindings:function(i,r){i&2&&R("ng-untouched",r.isUntouched)("ng-touched",r.isTouched)("ng-pristine",r.isPristine)("ng-dirty",r.isDirty)("ng-valid",r.isValid)("ng-invalid",r.isInvalid)("ng-pending",r.isPending)},standalone:!1,features:[Ce]})}return t})(),eD=(()=>{class t extends qd{constructor(e){super(e)}static \u0275fac=function(i){return new(i||t)(re(bi,10))};static \u0275dir=$({type:t,selectors:[["","formGroupName",""],["","formArrayName",""],["","ngModelGroup",""],["","formGroup",""],["","formArray",""],["form",3,"ngNoForm",""],["","ngForm",""]],hostVars:16,hostBindings:function(i,r){i&2&&R("ng-untouched",r.isUntouched)("ng-touched",r.isTouched)("ng-pristine",r.isPristine)("ng-dirty",r.isDirty)("ng-valid",r.isValid)("ng-invalid",r.isInvalid)("ng-pending",r.isPending)("ng-submitted",r.isSubmitted)},standalone:!1,features:[Ce]})}return t})();var Fs="VALID",Wd="INVALID",ea="PENDING",Ps="DISABLED",Ki=class{},Zd=class extends Ki{value;source;constructor(n,e){super(),this.value=n,this.source=e}},Vs=class extends Ki{pristine;source;constructor(n,e){super(),this.pristine=n,this.source=e}},Bs=class extends Ki{touched;source;constructor(n,e){super(),this.touched=n,this.source=e}},ta=class extends Ki{status;source;constructor(n,e){super(),this.status=n,this.source=e}},Kd=class extends Ki{source;constructor(n){super(),this.source=n}},Hs=class extends Ki{source;constructor(n){super(),this.source=n}};function Gh(t){return(nu(t)?t.validators:t)||null}function EA(t){return Array.isArray(t)?$h(t):t||null}function Yh(t,n){return(nu(n)?n.asyncValidators:t)||null}function MA(t){return Array.isArray(t)?Wh(t):t||null}function nu(t){return t!=null&&!Array.isArray(t)&&typeof t=="object"}function tD(t,n,e){let i=t.controls;if(!(n?Object.keys(i):i).length)throw new X(1e3,"");if(!i[e])throw new X(1001,"")}function nD(t,n,e){t._forEachChild((i,r)=>{if(e[r]===void 0)throw new X(-1002,"")})}var ia=class{_pendingDirty=!1;_hasOwnPendingAsyncValidator=null;_pendingTouched=!1;_onCollectionChange=()=>{};_updateOn;_parent=null;_asyncValidationSubscription;_composedValidatorFn;_composedAsyncValidatorFn;_rawValidators;_rawAsyncValidators;value;constructor(n,e){this._assignValidators(n),this._assignAsyncValidators(e)}get validator(){return this._composedValidatorFn}set validator(n){this._rawValidators=this._composedValidatorFn=n}get asyncValidator(){return this._composedAsyncValidatorFn}set asyncValidator(n){this._rawAsyncValidators=this._composedAsyncValidatorFn=n}get parent(){return this._parent}get status(){return rn(this.statusReactive)}set status(n){rn(()=>this.statusReactive.set(n))}_status=ve(()=>this.statusReactive());statusReactive=C(void 0);get valid(){return this.status===Fs}get invalid(){return this.status===Wd}get pending(){return this.status===ea}get disabled(){return this.status===Ps}get enabled(){return this.status!==Ps}errors;get pristine(){return rn(this.pristineReactive)}set pristine(n){rn(()=>this.pristineReactive.set(n))}_pristine=ve(()=>this.pristineReactive());pristineReactive=C(!0);get dirty(){return!this.pristine}get touched(){return rn(this.touchedReactive)}set touched(n){rn(()=>this.touchedReactive.set(n))}_touched=ve(()=>this.touchedReactive());touchedReactive=C(!1);get untouched(){return!this.touched}_events=new M;events=this._events.asObservable();valueChanges;statusChanges;get updateOn(){return this._updateOn?this._updateOn:this.parent?this.parent.updateOn:"change"}setValidators(n){this._assignValidators(n)}setAsyncValidators(n){this._assignAsyncValidators(n)}addValidators(n){this.setValidators(FC(n,this._rawValidators))}addAsyncValidators(n){this.setAsyncValidators(FC(n,this._rawAsyncValidators))}removeValidators(n){this.setValidators(PC(n,this._rawValidators))}removeAsyncValidators(n){this.setAsyncValidators(PC(n,this._rawAsyncValidators))}hasValidator(n){return Gd(this._rawValidators,n)}hasAsyncValidator(n){return Gd(this._rawAsyncValidators,n)}clearValidators(){this.validator=null}clearAsyncValidators(){this.asyncValidator=null}markAsTouched(n={}){let e=this.touched===!1;this.touched=!0;let i=n.sourceControl??this;n.onlySelf||this._parent?.markAsTouched(le(I({},n),{sourceControl:i})),e&&n.emitEvent!==!1&&this._events.next(new Bs(!0,i))}markAllAsDirty(n={}){this.markAsDirty({onlySelf:!0,emitEvent:n.emitEvent,sourceControl:this}),this._forEachChild(e=>e.markAllAsDirty(n))}markAllAsTouched(n={}){this.markAsTouched({onlySelf:!0,emitEvent:n.emitEvent,sourceControl:this}),this._forEachChild(e=>e.markAllAsTouched(n))}markAsUntouched(n={}){let e=this.touched===!0;this.touched=!1,this._pendingTouched=!1;let i=n.sourceControl??this;this._forEachChild(r=>{r.markAsUntouched({onlySelf:!0,emitEvent:n.emitEvent,sourceControl:i})}),n.onlySelf||this._parent?._updateTouched(n,i),e&&n.emitEvent!==!1&&this._events.next(new Bs(!1,i))}markAsDirty(n={}){let e=this.pristine===!0;this.pristine=!1;let i=n.sourceControl??this;n.onlySelf||this._parent?.markAsDirty(le(I({},n),{sourceControl:i})),e&&n.emitEvent!==!1&&this._events.next(new Vs(!1,i))}markAsPristine(n={}){let e=this.pristine===!1;this.pristine=!0,this._pendingDirty=!1;let i=n.sourceControl??this;this._forEachChild(r=>{r.markAsPristine({onlySelf:!0,emitEvent:n.emitEvent})}),n.onlySelf||this._parent?._updatePristine(n,i),e&&n.emitEvent!==!1&&this._events.next(new Vs(!0,i))}markAsPending(n={}){this.status=ea;let e=n.sourceControl??this;n.emitEvent!==!1&&(this._events.next(new ta(this.status,e)),this.statusChanges.emit(this.status)),n.onlySelf||this._parent?.markAsPending(le(I({},n),{sourceControl:e}))}disable(n={}){let e=this._parentMarkedDirty(n.onlySelf);this.status=Ps,this.errors=null,this._forEachChild(r=>{r.disable(le(I({},n),{onlySelf:!0}))}),this._updateValue();let i=n.sourceControl??this;n.emitEvent!==!1&&(this._events.next(new Zd(this.value,i)),this._events.next(new ta(this.status,i)),this.valueChanges.emit(this.value),this.statusChanges.emit(this.status)),this._updateAncestors(le(I({},n),{skipPristineCheck:e}),this),this._onDisabledChange.forEach(r=>r(!0))}enable(n={}){let e=this._parentMarkedDirty(n.onlySelf);this.status=Fs,this._forEachChild(i=>{i.enable(le(I({},n),{onlySelf:!0}))}),this.updateValueAndValidity({onlySelf:!0,emitEvent:n.emitEvent}),this._updateAncestors(le(I({},n),{skipPristineCheck:e}),this),this._onDisabledChange.forEach(i=>i(!1))}_updateAncestors(n,e){n.onlySelf||(this._parent?.updateValueAndValidity(n),n.skipPristineCheck||this._parent?._updatePristine({},e),this._parent?._updateTouched({},e))}setParent(n){this._parent=n}getRawValue(){return this.value}updateValueAndValidity(n={}){if(this._setInitialStatus(),this._updateValue(),this.enabled){let i=this._cancelExistingSubscription();this.errors=this._runValidator(),this.status=this._calculateStatus(),(this.status===Fs||this.status===ea)&&this._runAsyncValidator(i,n.emitEvent)}let e=n.sourceControl??this;n.emitEvent!==!1&&(this._events.next(new Zd(this.value,e)),this._events.next(new ta(this.status,e)),this.valueChanges.emit(this.value),this.statusChanges.emit(this.status)),n.onlySelf||this._parent?.updateValueAndValidity(le(I({},n),{sourceControl:e}))}_updateTreeValidity(n={emitEvent:!0}){this._forEachChild(e=>e._updateTreeValidity(n)),this.updateValueAndValidity({onlySelf:!0,emitEvent:n.emitEvent})}_setInitialStatus(){this.status=this._allControlsDisabled()?Ps:Fs}_runValidator(){return this.validator?this.validator(this):null}_runAsyncValidator(n,e){if(this.asyncValidator){this.status=ea,this._hasOwnPendingAsyncValidator={emitEvent:e!==!1,shouldHaveEmitted:n!==!1};let i=WC(this.asyncValidator(this));this._asyncValidationSubscription=i.subscribe(r=>{this._hasOwnPendingAsyncValidator=null,this.setErrors(r,{emitEvent:e,shouldHaveEmitted:n})})}}_cancelExistingSubscription(){if(this._asyncValidationSubscription){this._asyncValidationSubscription.unsubscribe();let n=(this._hasOwnPendingAsyncValidator?.emitEvent||this._hasOwnPendingAsyncValidator?.shouldHaveEmitted)??!1;return this._hasOwnPendingAsyncValidator=null,n}return!1}setErrors(n,e={}){this.errors=n,this._updateControlsErrors(e.emitEvent!==!1,this,e.shouldHaveEmitted)}get(n){let e=n;return e==null||(Array.isArray(e)||(e=e.split(".")),e.length===0)?null:e.reduce((i,r)=>i&&i._find(r),this)}getError(n,e){let i=e?this.get(e):this;return i?.errors?i.errors[n]:null}hasError(n,e){return!!this.getError(n,e)}get root(){let n=this;for(;n._parent;)n=n._parent;return n}_updateControlsErrors(n,e,i){this.status=this._calculateStatus(),n&&this.statusChanges.emit(this.status),(n||i)&&this._events.next(new ta(this.status,e)),this._parent&&this._parent._updateControlsErrors(n,e,i)}_initObservables(){this.valueChanges=new A,this.statusChanges=new A}_calculateStatus(){return this._allControlsDisabled()?Ps:this.errors?Wd:this._hasOwnPendingAsyncValidator||this._anyControlsHaveStatus(ea)?ea:this._anyControlsHaveStatus(Wd)?Wd:Fs}_anyControlsHaveStatus(n){return this._anyControls(e=>e.status===n)}_anyControlsDirty(){return this._anyControls(n=>n.dirty)}_anyControlsTouched(){return this._anyControls(n=>n.touched)}_updatePristine(n,e){let i=!this._anyControlsDirty(),r=this.pristine!==i;this.pristine=i,n.onlySelf||this._parent?._updatePristine(n,e),r&&this._events.next(new Vs(this.pristine,e))}_updateTouched(n={},e){this.touched=this._anyControlsTouched(),this._events.next(new Bs(this.touched,e)),n.onlySelf||this._parent?._updateTouched(n,e)}_onDisabledChange=[];_registerOnCollectionChange(n){this._onCollectionChange=n}_setUpdateStrategy(n){nu(n)&&n.updateOn!=null&&(this._updateOn=n.updateOn)}_parentMarkedDirty(n){return!n&&!!this._parent?.dirty&&!this._parent._anyControlsDirty()}_find(n){return null}_assignValidators(n){this._rawValidators=Array.isArray(n)?n.slice():n,this._composedValidatorFn=EA(this._rawValidators)}_assignAsyncValidators(n){this._rawAsyncValidators=Array.isArray(n)?n.slice():n,this._composedAsyncValidatorFn=MA(this._rawAsyncValidators)}},ra=class extends ia{constructor(n,e,i){super(Gh(e),Yh(i,e)),this.controls=n,this._initObservables(),this._setUpdateStrategy(e),this._setUpControls(),this.updateValueAndValidity({onlySelf:!0,emitEvent:!!this.asyncValidator})}controls;registerControl(n,e){return this.controls[n]?this.controls[n]:(this.controls[n]=e,e.setParent(this),e._registerOnCollectionChange(this._onCollectionChange),e)}addControl(n,e,i={}){this.registerControl(n,e),this.updateValueAndValidity({emitEvent:i.emitEvent}),this._onCollectionChange()}removeControl(n,e={}){this.controls[n]&&this.controls[n]._registerOnCollectionChange(()=>{}),delete this.controls[n],this.updateValueAndValidity({emitEvent:e.emitEvent}),this._onCollectionChange()}setControl(n,e,i={}){this.controls[n]&&this.controls[n]._registerOnCollectionChange(()=>{}),delete this.controls[n],e&&this.registerControl(n,e),this.updateValueAndValidity({emitEvent:i.emitEvent}),this._onCollectionChange()}contains(n){return this.controls.hasOwnProperty(n)&&this.controls[n].enabled}setValue(n,e={}){nD(this,!0,n),Object.keys(n).forEach(i=>{tD(this,!0,i),this.controls[i].setValue(n[i],{onlySelf:!0,emitEvent:e.emitEvent})}),this.updateValueAndValidity(e)}patchValue(n,e={}){n!=null&&(Object.keys(n).forEach(i=>{let r=this.controls[i];r&&r.patchValue(n[i],{onlySelf:!0,emitEvent:e.emitEvent})}),this.updateValueAndValidity(e))}reset(n={},e={}){this._forEachChild((i,r)=>{i.reset(n?n[r]:null,le(I({},e),{onlySelf:!0}))}),this._updatePristine(e,this),this._updateTouched(e,this),this.updateValueAndValidity(e),e?.emitEvent!==!1&&this._events.next(new Hs(this))}getRawValue(){return this._reduceChildren({},(n,e,i)=>(n[i]=e.getRawValue(),n))}_syncPendingControls(){let n=this._reduceChildren(!1,(e,i)=>i._syncPendingControls()?!0:e);return n&&this.updateValueAndValidity({onlySelf:!0}),n}_forEachChild(n){Object.keys(this.controls).forEach(e=>{let i=this.controls[e];i&&n(i,e)})}_setUpControls(){this._forEachChild(n=>{n.setParent(this),n._registerOnCollectionChange(this._onCollectionChange)})}_updateValue(){this.value=this._reduceValue()}_anyControls(n){for(let[e,i]of Object.entries(this.controls))if(this.contains(e)&&n(i))return!0;return!1}_reduceValue(){let n={};return this._reduceChildren(n,(e,i,r)=>((i.enabled||this.disabled)&&(e[r]=i.value),e))}_reduceChildren(n,e){let i=n;return this._forEachChild((r,o)=>{i=e(i,r,o)}),i}_allControlsDisabled(){for(let n of Object.keys(this.controls))if(this.controls[n].enabled)return!1;return Object.keys(this.controls).length>0||this.disabled}_find(n){return this.controls.hasOwnProperty(n)?this.controls[n]:null}};var jh=class extends ra{};var Us=new y("",{factory:()=>iu}),iu="always";function iD(t,n){return[...n.path,t]}function Qd(t,n,e=iu){qh(t,n),n.valueAccessor.writeValue(t.value),(t.disabled||e==="always")&&n.valueAccessor.setDisabledState?.(t.disabled),SA(t,n),TA(t,n),kA(t,n),IA(t,n)}function LC(t,n,e=!0){let i=()=>{};n?.valueAccessor?.registerOnChange(i),n?.valueAccessor?.registerOnTouched(i),Jd(t,n),t&&(n._invokeOnDestroyCallbacks(),t._registerOnCollectionChange(()=>{}))}function Xd(t,n){t.forEach(e=>{e.registerOnValidatorChange&&e.registerOnValidatorChange(n)})}function IA(t,n){if(n.valueAccessor.setDisabledState){let e=i=>{n.valueAccessor.setDisabledState(i)};t.registerOnDisabledChange(e),n._registerOnDestroy(()=>{t._unregisterOnDisabledChange(e)})}}function qh(t,n){let e=QC(t);n.validator!==null?t.setValidators(NC(e,n.validator)):typeof e=="function"&&t.setValidators([e]);let i=XC(t);n.asyncValidator!==null?t.setAsyncValidators(NC(i,n.asyncValidator)):typeof i=="function"&&t.setAsyncValidators([i]);let r=()=>t.updateValueAndValidity();Xd(n._rawValidators,r),Xd(n._rawAsyncValidators,r)}function Jd(t,n){let e=!1;if(t!==null){if(n.validator!==null){let r=QC(t);if(Array.isArray(r)&&r.length>0){let o=r.filter(a=>a!==n.validator);o.length!==r.length&&(e=!0,t.setValidators(o))}}if(n.asyncValidator!==null){let r=XC(t);if(Array.isArray(r)&&r.length>0){let o=r.filter(a=>a!==n.asyncValidator);o.length!==r.length&&(e=!0,t.setAsyncValidators(o))}}}let i=()=>{};return Xd(n._rawValidators,i),Xd(n._rawAsyncValidators,i),e}function SA(t,n){n.valueAccessor.registerOnChange(e=>{t._pendingValue=e,t._pendingChange=!0,t._pendingDirty=!0,t.updateOn==="change"&&rD(t,n)})}function kA(t,n){n.valueAccessor.registerOnTouched(()=>{t._pendingTouched=!0,t.updateOn==="blur"&&t._pendingChange&&rD(t,n),t.updateOn!=="submit"&&t.markAsTouched()})}function rD(t,n){t._pendingDirty&&t.markAsDirty(),t.setValue(t._pendingValue,{emitModelToViewChange:!1}),n.viewToModelUpdate(t._pendingValue),t._pendingChange=!1}function TA(t,n){let e=(i,r)=>{n.valueAccessor.writeValue(i),r&&n.viewToModelUpdate(i)};t.registerOnChange(e),n._registerOnDestroy(()=>{t._unregisterOnChange(e)})}function oD(t,n){t==null,qh(t,n)}function AA(t,n){return Jd(t,n)}function aD(t,n){if(!t.hasOwnProperty("model"))return!1;let e=t.model;return e.isFirstChange()?!0:!Object.is(n,e.currentValue)}function RA(t){return Object.getPrototypeOf(t.constructor)===uA}function sD(t,n){t._syncPendingControls(),n.forEach(e=>{let i=e.control;i.updateOn==="submit"&&i._pendingChange&&(e.viewToModelUpdate(i._pendingValue),i._pendingChange=!1)})}function lD(t,n){if(!n)return null;Array.isArray(n);let e,i,r;return n.forEach(o=>{o.constructor===eu?e=o:RA(o)?i=o:r=o}),r||i||e||null}function OA(t,n){let e=t.indexOf(n);e>-1&&t.splice(e,1)}var NA={provide:bi,useExisting:Ct(()=>zs)},Ls=Promise.resolve(),zs=(()=>{class t extends bi{callSetDisabledState;get submitted(){return rn(this.submittedReactive)}_submitted=ve(()=>this.submittedReactive());submittedReactive=C(!1);_directives=new Set;form;ngSubmit=new A;options;constructor(e,i,r){super(),this.callSetDisabledState=r,this.form=new ra({},$h(e),Wh(i))}ngAfterViewInit(){this._setUpdateStrategy()}get formDirective(){return this}get control(){return this.form}get path(){return[]}get controls(){return this.form.controls}addControl(e){Ls.then(()=>{let i=this._findContainer(e.path);e.control=i.registerControl(e.name,e.control),Qd(e.control,e,this.callSetDisabledState),e.control.updateValueAndValidity({emitEvent:!1}),this._directives.add(e)})}getControl(e){return this.form.get(e.path)}removeControl(e){Ls.then(()=>{this._findContainer(e.path)?.removeControl(e.name),this._directives.delete(e)})}addFormGroup(e){Ls.then(()=>{let i=this._findContainer(e.path),r=new ra({});oD(r,e),i.registerControl(e.name,r),r.updateValueAndValidity({emitEvent:!1})})}removeFormGroup(e){Ls.then(()=>{this._findContainer(e.path)?.removeControl?.(e.name)})}getFormGroup(e){return this.form.get(e.path)}updateModel(e,i){Ls.then(()=>{this.form.get(e.path).setValue(i)})}setValue(e){this.control.setValue(e)}onSubmit(e){return this.submittedReactive.set(!0),sD(this.form,this._directives),this.ngSubmit.emit(e),this.form._events.next(new Kd(this.control)),e?.target?.method==="dialog"}onReset(){this.resetForm()}resetForm(e=void 0){this.form.reset(e),this.submittedReactive.set(!1)}_setUpdateStrategy(){this.options&&this.options.updateOn!=null&&(this.form._updateOn=this.options.updateOn)}_findContainer(e){return e.pop(),e.length?this.form.get(e):this.form}static \u0275fac=function(i){return new(i||t)(re(oa,10),re(tu,10),re(Us,8))};static \u0275dir=$({type:t,selectors:[["form",3,"ngNoForm","",3,"formGroup","",3,"formArray",""],["ng-form"],["","ngForm",""]],hostBindings:function(i,r){i&1&&w("submit",function(a){return r.onSubmit(a)})("reset",function(){return r.onReset()})},inputs:{options:[0,"ngFormOptions","options"]},outputs:{ngSubmit:"ngSubmit"},exportAs:["ngForm"],standalone:!1,features:[Ie([NA]),Ce]})}return t})();function VC(t,n){let e=t.indexOf(n);e>-1&&t.splice(e,1)}function BC(t){return typeof t=="object"&&t!==null&&Object.keys(t).length===2&&"value"in t&&"disabled"in t}var js=class extends ia{defaultValue=null;_onChange=[];_pendingValue;_pendingChange=!1;constructor(n=null,e,i){super(Gh(e),Yh(i,e)),this._applyFormState(n),this._setUpdateStrategy(e),this._initObservables(),this.updateValueAndValidity({onlySelf:!0,emitEvent:!!this.asyncValidator}),nu(e)&&(e.nonNullable||e.initialValueIsDefault)&&(BC(n)?this.defaultValue=n.value:this.defaultValue=n)}setValue(n,e={}){this.value=this._pendingValue=n,this._onChange.length&&e.emitModelToViewChange!==!1&&this._onChange.forEach(i=>i(this.value,e.emitViewToModelChange!==!1)),this.updateValueAndValidity(e)}patchValue(n,e={}){this.setValue(n,e)}reset(n=this.defaultValue,e={}){this._applyFormState(n),this.markAsPristine(e),this.markAsUntouched(e),this.setValue(this.value,e),e.overwriteDefaultValue&&(this.defaultValue=this.value),this._pendingChange=!1,e?.emitEvent!==!1&&this._events.next(new Hs(this))}_updateValue(){}_anyControls(n){return!1}_allControlsDisabled(){return this.disabled}registerOnChange(n){this._onChange.push(n)}_unregisterOnChange(n){VC(this._onChange,n)}registerOnDisabledChange(n){this._onDisabledChange.push(n)}_unregisterOnDisabledChange(n){VC(this._onDisabledChange,n)}_forEachChild(n){}_syncPendingControls(){return this.updateOn==="submit"&&(this._pendingDirty&&this.markAsDirty(),this._pendingTouched&&this.markAsTouched(),this._pendingChange)?(this.setValue(this._pendingValue,{onlySelf:!0,emitModelToViewChange:!1}),!0):!1}_applyFormState(n){BC(n)?(this.value=this._pendingValue=n.value,n.disabled?this.disable({onlySelf:!0,emitEvent:!1}):this.enable({onlySelf:!0,emitEvent:!1})):this.value=this._pendingValue=n}};var FA=t=>t instanceof js;var PA={provide:Fn,useExisting:Ct(()=>Zh)},jC=Promise.resolve(),Zh=(()=>{class t extends Fn{_changeDetectorRef;callSetDisabledState;control=new js;static ngAcceptInputType_isDisabled;_registered=!1;viewModel;name="";isDisabled;model;options;update=new A;constructor(e,i,r,o,a,s){super(),this._changeDetectorRef=a,this.callSetDisabledState=s,this._parent=e,this._setValidators(i),this._setAsyncValidators(r),this.valueAccessor=lD(this,o)}ngOnChanges(e){if(this._checkForErrors(),!this._registered||"name"in e){if(this._registered&&(this._checkName(),this.formDirective)){let i=e.name.previousValue;this.formDirective.removeControl({name:i,path:this._getPath(i)})}this._setUpControl()}"isDisabled"in e&&this._updateDisabled(e),aD(e,this.viewModel)&&(this._updateValue(this.model),this.viewModel=this.model)}ngOnDestroy(){this.formDirective?.removeControl(this)}get path(){return this._getPath(this.name)}get formDirective(){return this._parent?this._parent.formDirective:null}viewToModelUpdate(e){this.viewModel=e,this.update.emit(e)}_setUpControl(){this._setUpdateStrategy(),this._isStandalone()?this._setUpStandalone():this.formDirective.addControl(this),this._registered=!0}_setUpdateStrategy(){this.options&&this.options.updateOn!=null&&(this.control._updateOn=this.options.updateOn)}_isStandalone(){return!this._parent||!!(this.options&&this.options.standalone)}_setUpStandalone(){Qd(this.control,this,this.callSetDisabledState),this.control.updateValueAndValidity({emitEvent:!1})}_checkForErrors(){this._checkName()}_checkName(){this.options&&this.options.name&&(this.name=this.options.name),!this._isStandalone()&&this.name}_updateValue(e){jC.then(()=>{this.control.setValue(e,{emitViewToModelChange:!1}),this._changeDetectorRef?.markForCheck()})}_updateDisabled(e){let i=e.isDisabled.currentValue,r=i!==0&&U(i);jC.then(()=>{r&&!this.control.disabled?this.control.disable():!r&&this.control.disabled&&this.control.enable(),this._changeDetectorRef?.markForCheck()})}_getPath(e){return this._parent?iD(e,this._parent):[e]}static \u0275fac=function(i){return new(i||t)(re(bi,9),re(oa,10),re(tu,10),re(Zr,10),re(be,8),re(Us,8))};static \u0275dir=$({type:t,selectors:[["","ngModel","",3,"formControlName","",3,"formControl",""]],inputs:{name:"name",isDisabled:[0,"disabled","isDisabled"],model:[0,"ngModel","model"],options:[0,"ngModelOptions","options"]},outputs:{update:"ngModelChange"},exportAs:["ngModel"],standalone:!1,features:[Ie([PA]),Ce,je]})}return t})();var cD=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["form",3,"ngNoForm","",3,"ngNativeValidate",""]],hostAttrs:["novalidate",""],standalone:!1})}return t})();var Hh=class extends ia{constructor(n,e,i){super(Gh(e),Yh(i,e)),this.controls=n,this._initObservables(),this._setUpdateStrategy(e),this._setUpControls(),this.updateValueAndValidity({onlySelf:!0,emitEvent:!!this.asyncValidator})}controls;at(n){return this.controls[this._adjustIndex(n)]}push(n,e={}){Array.isArray(n)?n.forEach(i=>{this.controls.push(i),this._registerControl(i)}):(this.controls.push(n),this._registerControl(n)),this.updateValueAndValidity({emitEvent:e.emitEvent}),this._onCollectionChange()}insert(n,e,i={}){this.controls.splice(n,0,e),this._registerControl(e),this.updateValueAndValidity({emitEvent:i.emitEvent})}removeAt(n,e={}){let i=this._adjustIndex(n);i<0&&(i=0),this.controls[i]&&this.controls[i]._registerOnCollectionChange(()=>{}),this.controls.splice(i,1),this.updateValueAndValidity({emitEvent:e.emitEvent})}setControl(n,e,i={}){let r=this._adjustIndex(n);r<0&&(r=0),this.controls[r]&&this.controls[r]._registerOnCollectionChange(()=>{}),this.controls.splice(r,1),e&&(this.controls.splice(r,0,e),this._registerControl(e)),this.updateValueAndValidity({emitEvent:i.emitEvent}),this._onCollectionChange()}get length(){return this.controls.length}setValue(n,e={}){nD(this,!1,n),n.forEach((i,r)=>{tD(this,!1,r),this.at(r).setValue(i,{onlySelf:!0,emitEvent:e.emitEvent})}),this.updateValueAndValidity(e)}patchValue(n,e={}){n!=null&&(n.forEach((i,r)=>{this.at(r)&&this.at(r).patchValue(i,{onlySelf:!0,emitEvent:e.emitEvent})}),this.updateValueAndValidity(e))}reset(n=[],e={}){this._forEachChild((i,r)=>{i.reset(n[r],le(I({},e),{onlySelf:!0}))}),this._updatePristine(e,this),this._updateTouched(e,this),this.updateValueAndValidity(e),e?.emitEvent!==!1&&this._events.next(new Hs(this))}getRawValue(){return this.controls.map(n=>n.getRawValue())}clear(n={}){this.controls.length<1||(this._forEachChild(e=>e._registerOnCollectionChange(()=>{})),this.controls.splice(0),this.updateValueAndValidity({emitEvent:n.emitEvent}))}_adjustIndex(n){return n<0?n+this.length:n}_syncPendingControls(){let n=this.controls.reduce((e,i)=>i._syncPendingControls()?!0:e,!1);return n&&this.updateValueAndValidity({onlySelf:!0}),n}_forEachChild(n){this.controls.forEach((e,i)=>{n(e,i)})}_updateValue(){this.value=this.controls.filter(n=>n.enabled||this.disabled).map(n=>n.value)}_anyControls(n){return this.controls.some(e=>e.enabled&&n(e))}_setUpControls(){this._forEachChild(n=>this._registerControl(n))}_allControlsDisabled(){for(let n of this.controls)if(n.enabled)return!1;return this.controls.length>0||this.disabled}_registerControl(n){n.setParent(this),n._registerOnCollectionChange(this._onCollectionChange)}_find(n){return this.at(n)??null}};var LA=(()=>{class t extends bi{callSetDisabledState;get submitted(){return rn(this._submittedReactive)}set submitted(e){this._submittedReactive.set(e)}_submitted=ve(()=>this._submittedReactive());_submittedReactive=C(!1);_oldForm;_onCollectionChange=()=>this._updateDomValue();directives=[];constructor(e,i,r){super(),this.callSetDisabledState=r,this._setValidators(e),this._setAsyncValidators(i)}ngOnChanges(e){this.onChanges(e)}ngOnDestroy(){this.onDestroy()}onChanges(e){this._checkFormPresent(),e.hasOwnProperty("form")&&(this._updateValidators(),this._updateDomValue(),this._updateRegistrations(),this._oldForm=this.form)}onDestroy(){this.form&&(Jd(this.form,this),this.form._onCollectionChange===this._onCollectionChange&&this.form._registerOnCollectionChange(()=>{}))}get formDirective(){return this}get path(){return[]}addControl(e){let i=this.form.get(e.path);return Qd(i,e,this.callSetDisabledState),i.updateValueAndValidity({emitEvent:!1}),this.directives.push(e),i}getControl(e){return this.form.get(e.path)}removeControl(e){LC(e.control||null,e,!1),OA(this.directives,e)}addFormGroup(e){this._setUpFormContainer(e)}removeFormGroup(e){this._cleanUpFormContainer(e)}getFormGroup(e){return this.form.get(e.path)}getFormArray(e){return this.form.get(e.path)}addFormArray(e){this._setUpFormContainer(e)}removeFormArray(e){this._cleanUpFormContainer(e)}updateModel(e,i){this.form.get(e.path).setValue(i)}onReset(){this.resetForm()}resetForm(e=void 0,i={}){this.form.reset(e,i),this._submittedReactive.set(!1)}onSubmit(e){return this.submitted=!0,sD(this.form,this.directives),this.ngSubmit.emit(e),this.form._events.next(new Kd(this.control)),e?.target?.method==="dialog"}_updateDomValue(){this.directives.forEach(e=>{let i=e.control,r=this.form.get(e.path);i!==r&&(LC(i||null,e),FA(r)&&(Qd(r,e,this.callSetDisabledState),e.control=r))}),this.form._updateTreeValidity({emitEvent:!1})}_setUpFormContainer(e){let i=this.form.get(e.path);oD(i,e),i.updateValueAndValidity({emitEvent:!1})}_cleanUpFormContainer(e){let i=this.form?.get(e.path);i&&AA(i,e)&&i.updateValueAndValidity({emitEvent:!1})}_updateRegistrations(){this.form._registerOnCollectionChange(this._onCollectionChange),this._oldForm?._registerOnCollectionChange(()=>{})}_updateValidators(){qh(this.form,this),this._oldForm&&Jd(this._oldForm,this)}_checkFormPresent(){this.form}static \u0275fac=function(i){return new(i||t)(re(oa,10),re(tu,10),re(Us,8))};static \u0275dir=$({type:t,features:[Ce,je]})}return t})();var dD=new y("");var VA={provide:Fn,useExisting:Ct(()=>Kh)},Kh=(()=>{class t extends Fn{_ngModelWarningConfig;_added=!1;viewModel;control;name=null;set isDisabled(e){}model;update=new A;static _ngModelWarningSentOnce=!1;_ngModelWarningSent=!1;constructor(e,i,r,o,a){super(),this._ngModelWarningConfig=a,this._parent=e,this._setValidators(i),this._setAsyncValidators(r),this.valueAccessor=lD(this,o)}ngOnChanges(e){this._added||this._setUpControl(),aD(e,this.viewModel)&&(this.viewModel=this.model,this.formDirective.updateModel(this,this.model))}ngOnDestroy(){this.formDirective?.removeControl(this)}viewToModelUpdate(e){this.viewModel=e,this.update.emit(e)}get path(){return iD(this.name==null?this.name:this.name.toString(),this._parent)}get formDirective(){return this._parent?this._parent.formDirective:null}_setUpControl(){this.control=this.formDirective.addControl(this),this._added=!0}static \u0275fac=function(i){return new(i||t)(re(bi,13),re(oa,10),re(tu,10),re(Zr,10),re(dD,8))};static \u0275dir=$({type:t,selectors:[["","formControlName",""]],inputs:{name:[0,"formControlName","name"],isDisabled:[0,"disabled","isDisabled"],model:[0,"ngModel","model"]},outputs:{update:"ngModelChange"},standalone:!1,features:[Ie([VA]),Ce,je]})}return t})();var BA={provide:bi,useExisting:Ct(()=>Kr)},Kr=(()=>{class t extends LA{form=null;ngSubmit=new A;get control(){return this.form}static \u0275fac=(()=>{let e;return function(r){return(e||(e=$t(t)))(r||t)}})();static \u0275dir=$({type:t,selectors:[["","formGroup",""]],hostBindings:function(i,r){i&1&&w("submit",function(a){return r.onSubmit(a)})("reset",function(){return r.onReset()})},inputs:{form:[0,"formGroup","form"]},outputs:{ngSubmit:"ngSubmit"},exportAs:["ngForm"],standalone:!1,features:[Ie([BA]),Ce]})}return t})();var uD=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({})}return t})();function HC(t){return!!t&&(t.asyncValidators!==void 0||t.validators!==void 0||t.updateOn!==void 0)}var fD=(()=>{class t{useNonNullable=!1;get nonNullable(){let e=new t;return e.useNonNullable=!0,e}group(e,i=null){let r=this._reduceControls(e),o={};return HC(i)?o=i:i!==null&&(o.validators=i.validator,o.asyncValidators=i.asyncValidator),new ra(r,o)}record(e,i=null){let r=this._reduceControls(e);return new jh(r,i)}control(e,i,r){let o={};return this.useNonNullable?(HC(i)?o=i:(o.validators=i,o.asyncValidators=r),new js(e,le(I({},o),{nonNullable:!0}))):new js(e,i,r)}array(e,i,r){let o=e.map(a=>this._createControl(a));return new Hh(o,i,r)}_reduceControls(e){let i={};return Object.keys(e).forEach(r=>{i[r]=this._createControl(e[r])}),i}_createControl(e){if(e instanceof js)return e;if(e instanceof ia)return e;if(Array.isArray(e)){let i=e[0],r=e.length>1?e[1]:null,o=e.length>2?e[2]:null;return this.control(i,r,o)}else return this.control(e)}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var mD=(()=>{class t{static withConfig(e){return{ngModule:t,providers:[{provide:Us,useValue:e.callSetDisabledState??iu}]}}static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[uD]})}return t})(),pD=(()=>{class t{static withConfig(e){return{ngModule:t,providers:[{provide:dD,useValue:e.warnOnNgModelWithFormControl??"always"},{provide:Us,useValue:e.callSetDisabledState??iu}]}}static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[uD]})}return t})();var aa,hD=["color","button","checkbox","date","datetime-local","email","file","hidden","image","month","number","password","radio","range","reset","search","submit","tel","text","time","url","week"];function Qh(){if(aa)return aa;if(typeof document!="object"||!document)return aa=new Set(hD),aa;let t=document.createElement("input");return aa=new Set(hD.filter(n=>(t.setAttribute("type",n),t.type===n))),aa}var dn=(function(t){return t[t.FADING_IN=0]="FADING_IN",t[t.VISIBLE=1]="VISIBLE",t[t.FADING_OUT=2]="FADING_OUT",t[t.HIDDEN=3]="HIDDEN",t})(dn||{}),Xh=class{_renderer;element;config;_animationForciblyDisabledThroughCss;state=dn.HIDDEN;constructor(n,e,i,r=!1){this._renderer=n,this.element=e,this.config=i,this._animationForciblyDisabledThroughCss=r}fadeOut(){this._renderer.fadeOutRipple(this)}},gD=qo({passive:!0,capture:!0}),Jh=class{_events=new Map;addHandler(n,e,i,r){let o=this._events.get(e);if(o){let a=o.get(i);a?a.add(r):o.set(i,new Set([r]))}else this._events.set(e,new Map([[i,new Set([r])]])),n.runOutsideAngular(()=>{document.addEventListener(e,this._delegateEventHandler,gD)})}removeHandler(n,e,i){let r=this._events.get(n);if(!r)return;let o=r.get(e);o&&(o.delete(i),o.size===0&&r.delete(e),r.size===0&&(this._events.delete(n),document.removeEventListener(n,this._delegateEventHandler,gD)))}_delegateEventHandler=n=>{let e=pt(n);e&&this._events.get(n.type)?.forEach((i,r)=>{(r===e||r.contains(e))&&i.forEach(o=>o.handleEvent(n))})}},$s={enterDuration:225,exitDuration:150},HA=800,_D=qo({passive:!0,capture:!0}),bD=["mousedown","touchstart"],vD=["mouseup","mouseleave","touchend","touchcancel"],UA=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["ng-component"]],hostAttrs:["mat-ripple-style-loader",""],decls:0,vars:0,template:function(i,r){},styles:[`.mat-ripple {
  overflow: hidden;
  position: relative;
}
.mat-ripple:not(:empty) {
  transform: translateZ(0);
}

.mat-ripple.mat-ripple-unbounded {
  overflow: visible;
}

.mat-ripple-element {
  position: absolute;
  border-radius: 50%;
  pointer-events: none;
  transition: opacity, transform 0ms cubic-bezier(0, 0, 0.2, 1);
  transform: scale3d(0, 0, 0);
  background-color: var(--mat-ripple-color, color-mix(in srgb, var(--mat-sys-on-surface) 10%, transparent));
}
@media (forced-colors: active) {
  .mat-ripple-element {
    display: none;
  }
}
.cdk-drag-preview .mat-ripple-element, .cdk-drag-placeholder .mat-ripple-element {
  display: none;
}
`],encapsulation:2,changeDetection:0})}return t})(),Ws=class t{_target;_ngZone;_platform;_containerElement;_triggerElement=null;_isPointerDown=!1;_activeRipples=new Map;_mostRecentTransientRipple=null;_lastTouchStartEvent;_pointerUpEventsRegistered=!1;_containerRect=null;static _eventManager=new Jh;constructor(n,e,i,r,o){this._target=n,this._ngZone=e,this._platform=r,r.isBrowser&&(this._containerElement=Gt(i)),o&&o.get(Ne).load(UA)}fadeInRipple(n,e,i={}){let r=this._containerRect=this._containerRect||this._containerElement.getBoundingClientRect(),o=I(I({},$s),i.animation);i.centered&&(n=r.left+r.width/2,e=r.top+r.height/2);let a=i.radius||zA(n,e,r),s=n-r.left,l=e-r.top,d=o.enterDuration,u=document.createElement("div");u.classList.add("mat-ripple-element"),u.style.left=`${s-a}px`,u.style.top=`${l-a}px`,u.style.height=`${a*2}px`,u.style.width=`${a*2}px`,i.color!=null&&(u.style.backgroundColor=i.color),u.style.transitionDuration=`${d}ms`,this._containerElement.appendChild(u);let m=window.getComputedStyle(u),_=m.transitionProperty,g=m.transitionDuration,x=_==="none"||g==="0s"||g==="0s, 0s"||r.width===0&&r.height===0,F=new Xh(this,u,i,x);u.style.transform="scale3d(1, 1, 1)",F.state=dn.FADING_IN,i.persistent||(this._mostRecentTransientRipple=F);let z=null;return!x&&(d||o.exitDuration)&&this._ngZone.runOutsideAngular(()=>{let Q=()=>{z&&(z.fallbackTimer=null),clearTimeout(Bt),this._finishRippleTransition(F)},Ve=()=>this._destroyRipple(F),Bt=setTimeout(Ve,d+100);u.addEventListener("transitionend",Q),u.addEventListener("transitioncancel",Ve),z={onTransitionEnd:Q,onTransitionCancel:Ve,fallbackTimer:Bt}}),this._activeRipples.set(F,z),(x||!d)&&this._finishRippleTransition(F),F}fadeOutRipple(n){if(n.state===dn.FADING_OUT||n.state===dn.HIDDEN)return;let e=n.element,i=I(I({},$s),n.config.animation);e.style.transitionDuration=`${i.exitDuration}ms`,e.style.opacity="0",n.state=dn.FADING_OUT,(n._animationForciblyDisabledThroughCss||!i.exitDuration)&&this._finishRippleTransition(n)}fadeOutAll(){this._getActiveRipples().forEach(n=>n.fadeOut())}fadeOutAllNonPersistent(){this._getActiveRipples().forEach(n=>{n.config.persistent||n.fadeOut()})}setupTriggerEvents(n){let e=Gt(n);!this._platform.isBrowser||!e||e===this._triggerElement||(this._removeTriggerEvents(),this._triggerElement=e,bD.forEach(i=>{t._eventManager.addHandler(this._ngZone,i,e,this)}))}handleEvent(n){n.type==="mousedown"?this._onMousedown(n):n.type==="touchstart"?this._onTouchStart(n):this._onPointerUp(),this._pointerUpEventsRegistered||(this._ngZone.runOutsideAngular(()=>{vD.forEach(e=>{this._triggerElement.addEventListener(e,this,_D)})}),this._pointerUpEventsRegistered=!0)}_finishRippleTransition(n){n.state===dn.FADING_IN?this._startFadeOutTransition(n):n.state===dn.FADING_OUT&&this._destroyRipple(n)}_startFadeOutTransition(n){let e=n===this._mostRecentTransientRipple,{persistent:i}=n.config;n.state=dn.VISIBLE,!i&&(!e||!this._isPointerDown)&&n.fadeOut()}_destroyRipple(n){let e=this._activeRipples.get(n)??null;this._activeRipples.delete(n),this._activeRipples.size||(this._containerRect=null),n===this._mostRecentTransientRipple&&(this._mostRecentTransientRipple=null),n.state=dn.HIDDEN,e!==null&&(n.element.removeEventListener("transitionend",e.onTransitionEnd),n.element.removeEventListener("transitioncancel",e.onTransitionCancel),e.fallbackTimer!==null&&clearTimeout(e.fallbackTimer)),n.element.remove()}_onMousedown(n){let e=$r(n),i=this._lastTouchStartEvent&&Date.now()<this._lastTouchStartEvent+HA;!this._target.rippleDisabled&&!e&&!i&&(this._isPointerDown=!0,this.fadeInRipple(n.clientX,n.clientY,this._target.rippleConfig))}_onTouchStart(n){if(!this._target.rippleDisabled&&!Wr(n)){this._lastTouchStartEvent=Date.now(),this._isPointerDown=!0;let e=n.changedTouches;if(e)for(let i=0;i<e.length;i++)this.fadeInRipple(e[i].clientX,e[i].clientY,this._target.rippleConfig)}}_onPointerUp(){this._isPointerDown&&(this._isPointerDown=!1,this._getActiveRipples().forEach(n=>{let e=n.state===dn.VISIBLE||n.config.terminateOnPointerUp&&n.state===dn.FADING_IN;!n.config.persistent&&e&&n.fadeOut()}))}_getActiveRipples(){return Array.from(this._activeRipples.keys())}_removeTriggerEvents(){let n=this._triggerElement;n&&(bD.forEach(e=>t._eventManager.removeHandler(e,n,this)),this._pointerUpEventsRegistered&&(vD.forEach(e=>n.removeEventListener(e,this,_D)),this._pointerUpEventsRegistered=!1))}};function zA(t,n,e){let i=Math.max(Math.abs(t-e.left),Math.abs(t-e.right)),r=Math.max(Math.abs(n-e.top),Math.abs(n-e.bottom));return Math.sqrt(i*i+r*r)}var eg=new y("mat-ripple-global-options"),Qi=(()=>{class t{_elementRef=c(P);_animationsDisabled=Ee();color;unbounded=!1;centered=!1;radius=0;animation;get disabled(){return this._disabled}set disabled(e){e&&this.fadeOutAllNonPersistent(),this._disabled=e,this._setupTriggerEventsIfEnabled()}_disabled=!1;get trigger(){return this._trigger||this._elementRef.nativeElement}set trigger(e){this._trigger=e,this._setupTriggerEventsIfEnabled()}_trigger;_rippleRenderer;_globalOptions;_isInitialized=!1;constructor(){let e=c(j),i=c(pe),r=c(eg,{optional:!0}),o=c(W);this._globalOptions=r||{},this._rippleRenderer=new Ws(this,e,this._elementRef,i,o)}ngOnInit(){this._isInitialized=!0,this._setupTriggerEventsIfEnabled()}ngOnDestroy(){this._rippleRenderer._removeTriggerEvents()}fadeOutAll(){this._rippleRenderer.fadeOutAll()}fadeOutAllNonPersistent(){this._rippleRenderer.fadeOutAllNonPersistent()}get rippleConfig(){return{centered:this.centered,radius:this.radius,color:this.color,animation:I(I(I({},this._globalOptions.animation),this._animationsDisabled?{enterDuration:0,exitDuration:0}:{}),this.animation),terminateOnPointerUp:this._globalOptions.terminateOnPointerUp}}get rippleDisabled(){return this.disabled||!!this._globalOptions.disabled}_setupTriggerEventsIfEnabled(){!this.disabled&&this._isInitialized&&this._rippleRenderer.setupTriggerEvents(this.trigger)}launch(e,i=0,r){return typeof e=="number"?this._rippleRenderer.fadeInRipple(e,i,I(I({},this.rippleConfig),r)):this._rippleRenderer.fadeInRipple(0,0,I(I({},this.rippleConfig),e))}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","mat-ripple",""],["","matRipple",""]],hostAttrs:[1,"mat-ripple"],hostVars:2,hostBindings:function(i,r){i&2&&R("mat-ripple-unbounded",r.unbounded)},inputs:{color:[0,"matRippleColor","color"],unbounded:[0,"matRippleUnbounded","unbounded"],centered:[0,"matRippleCentered","centered"],radius:[0,"matRippleRadius","radius"],animation:[0,"matRippleAnimation","animation"],disabled:[0,"matRippleDisabled","disabled"],trigger:[0,"matRippleTrigger","trigger"]},exportAs:["matRipple"]})}return t})();var $A={capture:!0},WA=["focus","mousedown","mouseenter","touchstart"],tg="mat-ripple-loader-uninitialized",ng="mat-ripple-loader-class-name",yD="mat-ripple-loader-centered",ru="mat-ripple-loader-disabled",CD=(()=>{class t{_document=c(K);_animationsDisabled=Ee();_globalRippleOptions=c(eg,{optional:!0});_platform=c(pe);_ngZone=c(j);_injector=c(W);_eventCleanups;_hosts=new Map;constructor(){let e=c(Qe).createRenderer(null,null);this._eventCleanups=this._ngZone.runOutsideAngular(()=>WA.map(i=>e.listen(this._document,i,this._onInteraction,$A)))}ngOnDestroy(){let e=this._hosts.keys();for(let i of e)this.destroyRipple(i);this._eventCleanups.forEach(i=>i())}configureRipple(e,i){e.setAttribute(tg,this._globalRippleOptions?.namespace??""),(i.className||!e.hasAttribute(ng))&&e.setAttribute(ng,i.className||""),i.centered&&e.setAttribute(yD,""),i.disabled&&e.setAttribute(ru,"")}setDisabled(e,i){let r=this._hosts.get(e);r?(r.target.rippleDisabled=i,!i&&!r.hasSetUpEvents&&(r.hasSetUpEvents=!0,r.renderer.setupTriggerEvents(e))):i?e.setAttribute(ru,""):e.removeAttribute(ru)}_onInteraction=e=>{let i=pt(e);if(i instanceof HTMLElement){let r=i.closest(`[${tg}="${this._globalRippleOptions?.namespace??""}"]`);r&&this._createRipple(r)}};_createRipple(e){if(!this._document||this._hosts.has(e))return;e.querySelector(".mat-ripple")?.remove();let i=this._document.createElement("span");i.classList.add("mat-ripple",e.getAttribute(ng)),e.append(i);let r=this._globalRippleOptions,o=this._animationsDisabled?0:r?.animation?.enterDuration??$s.enterDuration,a=this._animationsDisabled?0:r?.animation?.exitDuration??$s.exitDuration,s={rippleDisabled:this._animationsDisabled||r?.disabled||e.hasAttribute(ru),rippleConfig:{centered:e.hasAttribute(yD),terminateOnPointerUp:r?.terminateOnPointerUp,animation:{enterDuration:o,exitDuration:a}}},l=new Ws(s,this._ngZone,i,this._platform,this._injector),d=!s.rippleDisabled;d&&l.setupTriggerEvents(e),this._hosts.set(e,{target:s,renderer:l,hasSetUpEvents:d}),e.removeAttribute(tg)}destroyRipple(e){let i=this._hosts.get(e);i&&(i.renderer._removeTriggerEvents(),this._hosts.delete(e))}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var un=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["structural-styles"]],decls:0,vars:0,template:function(i,r){},styles:[`.mat-focus-indicator {
  position: relative;
}
.mat-focus-indicator::before {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  box-sizing: border-box;
  pointer-events: none;
  display: var(--mat-focus-indicator-display, none);
  border-width: var(--mat-focus-indicator-border-width, 3px);
  border-style: var(--mat-focus-indicator-border-style, solid);
  border-color: var(--mat-focus-indicator-border-color, transparent);
  border-radius: var(--mat-focus-indicator-border-radius, 4px);
}
.mat-focus-indicator:focus-visible::before {
  content: "";
}

@media (forced-colors: active) {
  html {
    --mat-focus-indicator-display: block;
  }
}
`],encapsulation:2,changeDetection:0})}return t})();var GA=["mat-icon-button",""],YA=["*"],qA=new y("MAT_BUTTON_CONFIG");function DD(t){return t==null?void 0:Mn(t)}var ou=(()=>{class t{_elementRef=c(P);_ngZone=c(j);_animationsDisabled=Ee();_config=c(qA,{optional:!0});_focusMonitor=c(qt);_cleanupClick;_renderer=c(Re);_rippleLoader=c(CD);_isAnchor;_isFab=!1;color;get disableRipple(){return this._disableRipple}set disableRipple(e){this._disableRipple=e,this._updateRippleDisabled()}_disableRipple=!1;get disabled(){return this._disabled}set disabled(e){this._disabled=e,this._updateRippleDisabled()}_disabled=!1;ariaDisabled;disabledInteractive;tabIndex;set _tabindex(e){this.tabIndex=e}constructor(){c(Ne).load(un);let e=this._elementRef.nativeElement;this._isAnchor=e.tagName==="A",this.disabledInteractive=this._config?.disabledInteractive??!1,this.color=this._config?.color??null,this._rippleLoader?.configureRipple(e,{className:"mat-mdc-button-ripple"})}ngAfterViewInit(){this._focusMonitor.monitor(this._elementRef,!0),this._isAnchor&&this._setupAsAnchor()}ngOnDestroy(){this._cleanupClick?.(),this._focusMonitor.stopMonitoring(this._elementRef),this._rippleLoader?.destroyRipple(this._elementRef.nativeElement)}focus(e="program",i){e?this._focusMonitor.focusVia(this._elementRef.nativeElement,e,i):this._elementRef.nativeElement.focus(i)}_getAriaDisabled(){return this.ariaDisabled!=null?this.ariaDisabled:this._isAnchor?this.disabled||null:this.disabled&&this.disabledInteractive?!0:null}_getDisabledAttribute(){return this.disabledInteractive||!this.disabled?null:!0}_updateRippleDisabled(){this._rippleLoader?.setDisabled(this._elementRef.nativeElement,this.disableRipple||this.disabled)}_getTabIndex(){return this._isAnchor?this.disabled&&!this.disabledInteractive?-1:this.tabIndex:this.tabIndex}_setupAsAnchor(){this._cleanupClick=this._ngZone.runOutsideAngular(()=>this._renderer.listen(this._elementRef.nativeElement,"click",e=>{this.disabled&&(e.preventDefault(),e.stopImmediatePropagation())}))}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,hostAttrs:[1,"mat-mdc-button-base"],hostVars:13,hostBindings:function(i,r){i&2&&(N("disabled",r._getDisabledAttribute())("aria-disabled",r._getAriaDisabled())("tabindex",r._getTabIndex()),st(r.color?"mat-"+r.color:""),R("mat-mdc-button-disabled",r.disabled)("mat-mdc-button-disabled-interactive",r.disabledInteractive)("mat-unthemed",!r.color)("_mat-animation-noopable",r._animationsDisabled))},inputs:{color:"color",disableRipple:[2,"disableRipple","disableRipple",U],disabled:[2,"disabled","disabled",U],ariaDisabled:[2,"aria-disabled","ariaDisabled",U],disabledInteractive:[2,"disabledInteractive","disabledInteractive",U],tabIndex:[2,"tabIndex","tabIndex",DD],_tabindex:[2,"tabindex","_tabindex",DD]}})}return t})(),It=(()=>{class t extends ou{constructor(){super(),this._rippleLoader.configureRipple(this._elementRef.nativeElement,{centered:!0})}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["button","mat-icon-button",""],["a","mat-icon-button",""],["button","matIconButton",""],["a","matIconButton",""]],hostAttrs:[1,"mdc-icon-button","mat-mdc-icon-button"],exportAs:["matButton","matAnchor"],features:[Ce],attrs:GA,ngContentSelectors:YA,decls:4,vars:0,consts:[[1,"mat-mdc-button-persistent-ripple","mdc-icon-button__ripple"],[1,"mat-focus-indicator"],[1,"mat-mdc-button-touch-target"]],template:function(i,r){i&1&&(Ae(),Et(0,"span",0),oe(1),Et(2,"span",1)(3,"span",2))},styles:[`.mat-mdc-icon-button {
  -webkit-user-select: none;
  user-select: none;
  display: inline-block;
  position: relative;
  box-sizing: border-box;
  border: none;
  outline: none;
  background-color: transparent;
  fill: currentColor;
  text-decoration: none;
  cursor: pointer;
  z-index: 0;
  overflow: visible;
  border-radius: var(--mat-icon-button-container-shape, var(--mat-sys-corner-full, 50%));
  flex-shrink: 0;
  text-align: center;
  width: var(--mat-icon-button-state-layer-size, 40px);
  height: var(--mat-icon-button-state-layer-size, 40px);
  padding: calc(calc(var(--mat-icon-button-state-layer-size, 40px) - var(--mat-icon-button-icon-size, 24px)) / 2);
  font-size: var(--mat-icon-button-icon-size, 24px);
  color: var(--mat-icon-button-icon-color, var(--mat-sys-on-surface-variant));
  -webkit-tap-highlight-color: transparent;
}
.mat-mdc-icon-button .mat-mdc-button-ripple,
.mat-mdc-icon-button .mat-mdc-button-persistent-ripple,
.mat-mdc-icon-button .mat-mdc-button-persistent-ripple::before {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  pointer-events: none;
  border-radius: inherit;
}
.mat-mdc-icon-button .mat-mdc-button-ripple {
  overflow: hidden;
}
.mat-mdc-icon-button .mat-mdc-button-persistent-ripple::before {
  content: "";
  opacity: 0;
}
.mat-mdc-icon-button .mdc-button__label,
.mat-mdc-icon-button .mat-icon {
  z-index: 1;
  position: relative;
}
.mat-mdc-icon-button .mat-focus-indicator {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  border-radius: inherit;
}
.mat-mdc-icon-button:focus-visible > .mat-focus-indicator::before {
  content: "";
  border-radius: inherit;
}
.mat-mdc-icon-button .mat-ripple-element {
  background-color: var(--mat-icon-button-ripple-color, color-mix(in srgb, var(--mat-sys-on-surface-variant) calc(var(--mat-sys-pressed-state-layer-opacity) * 100%), transparent));
}
.mat-mdc-icon-button .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-icon-button-state-layer-color, var(--mat-sys-on-surface-variant));
}
.mat-mdc-icon-button.mat-mdc-button-disabled .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-icon-button-disabled-state-layer-color, var(--mat-sys-on-surface-variant));
}
.mat-mdc-icon-button:hover > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-icon-button-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
}
.mat-mdc-icon-button.cdk-program-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-icon-button.cdk-keyboard-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-icon-button.mat-mdc-button-disabled-interactive:focus > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-icon-button-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
}
.mat-mdc-icon-button:active > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-icon-button-pressed-state-layer-opacity, var(--mat-sys-pressed-state-layer-opacity));
}
.mat-mdc-icon-button .mat-mdc-button-touch-target {
  position: absolute;
  top: 50%;
  height: var(--mat-icon-button-touch-target-size, 48px);
  display: var(--mat-icon-button-touch-target-display, block);
  left: 50%;
  width: var(--mat-icon-button-touch-target-size, 48px);
  transform: translate(-50%, -50%);
}
.mat-mdc-icon-button._mat-animation-noopable {
  transition: none !important;
  animation: none !important;
}
.mat-mdc-icon-button[disabled], .mat-mdc-icon-button.mat-mdc-button-disabled {
  cursor: default;
  pointer-events: none;
  color: var(--mat-icon-button-disabled-icon-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-mdc-icon-button.mat-mdc-button-disabled-interactive {
  pointer-events: auto;
}
.mat-mdc-icon-button img,
.mat-mdc-icon-button svg {
  width: var(--mat-icon-button-icon-size, 24px);
  height: var(--mat-icon-button-icon-size, 24px);
  vertical-align: baseline;
}
.mat-mdc-icon-button .mat-mdc-button-persistent-ripple {
  border-radius: var(--mat-icon-button-container-shape, var(--mat-sys-corner-full, 50%));
}
.mat-mdc-icon-button[hidden] {
  display: none;
}
.mat-mdc-icon-button.mat-unthemed:not(.mdc-ripple-upgraded):focus::before, .mat-mdc-icon-button.mat-primary:not(.mdc-ripple-upgraded):focus::before, .mat-mdc-icon-button.mat-accent:not(.mdc-ripple-upgraded):focus::before, .mat-mdc-icon-button.mat-warn:not(.mdc-ripple-upgraded):focus::before {
  background: transparent;
  opacity: 1;
}
`,`@media (forced-colors: active) {
  .mat-mdc-button:not(.mdc-button--outlined),
  .mat-mdc-unelevated-button:not(.mdc-button--outlined),
  .mat-mdc-raised-button:not(.mdc-button--outlined),
  .mat-mdc-outlined-button:not(.mdc-button--outlined),
  .mat-mdc-button-base.mat-tonal-button,
  .mat-mdc-icon-button.mat-mdc-icon-button,
  .mat-mdc-outlined-button .mdc-button__ripple {
    outline: solid 1px;
  }
}
`],encapsulation:2,changeDetection:0})}return t})();var Xi=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[he]})}return t})();var ZA=["matButton",""],wD=[[["",8,"material-icons",3,"iconPositionEnd",""],["mat-icon",3,"iconPositionEnd",""],["","matButtonIcon","",3,"iconPositionEnd",""]],"*",[["","iconPositionEnd","",8,"material-icons"],["mat-icon","iconPositionEnd",""],["","matButtonIcon","","iconPositionEnd",""]]],ED=[".material-icons:not([iconPositionEnd]), mat-icon:not([iconPositionEnd]), [matButtonIcon]:not([iconPositionEnd])","*",".material-icons[iconPositionEnd], mat-icon[iconPositionEnd], [matButtonIcon][iconPositionEnd]"],KA=["mat-fab",""];var xD=new Map([["text",["mat-mdc-button"]],["filled",["mdc-button--unelevated","mat-mdc-unelevated-button"]],["elevated",["mdc-button--raised","mat-mdc-raised-button"]],["outlined",["mdc-button--outlined","mat-mdc-outlined-button"]],["tonal",["mat-tonal-button"]]]),Pn=(()=>{class t extends ou{get appearance(){return this._appearance}set appearance(e){this.setAppearance(e||this._config?.defaultAppearance||"text")}_appearance=null;constructor(){super();let e=QA(this._elementRef.nativeElement);e&&this.setAppearance(e)}setAppearance(e){if(e===this._appearance)return;let i=this._elementRef.nativeElement.classList,r=this._appearance?xD.get(this._appearance):null,o=xD.get(e);r&&i.remove(...r),i.add(...o),this._appearance=e}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["button","matButton",""],["a","matButton",""],["button","mat-button",""],["button","mat-raised-button",""],["button","mat-flat-button",""],["button","mat-stroked-button",""],["a","mat-button",""],["a","mat-raised-button",""],["a","mat-flat-button",""],["a","mat-stroked-button",""]],hostAttrs:[1,"mdc-button"],inputs:{appearance:[0,"matButton","appearance"]},exportAs:["matButton","matAnchor"],features:[Ce],attrs:ZA,ngContentSelectors:ED,decls:7,vars:4,consts:[[1,"mat-mdc-button-persistent-ripple"],[1,"mdc-button__label"],[1,"mat-focus-indicator"],[1,"mat-mdc-button-touch-target"]],template:function(i,r){i&1&&(Ae(wD),Et(0,"span",0),oe(1),Le(2,"span",1),oe(3,1),He(),oe(4,2),Et(5,"span",2)(6,"span",3)),i&2&&R("mdc-button__ripple",!r._isFab)("mdc-fab__ripple",r._isFab)},styles:[`.mat-mdc-button-base {
  text-decoration: none;
}
.mat-mdc-button-base .mat-icon {
  min-height: fit-content;
  flex-shrink: 0;
}
@media (hover: none) {
  .mat-mdc-button-base:hover > span.mat-mdc-button-persistent-ripple::before {
    opacity: 0;
  }
}

.mdc-button {
  -webkit-user-select: none;
  user-select: none;
  position: relative;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  box-sizing: border-box;
  min-width: 64px;
  border: none;
  outline: none;
  line-height: inherit;
  -webkit-appearance: none;
  overflow: visible;
  vertical-align: middle;
  background: transparent;
  padding: 0 8px;
}
.mdc-button::-moz-focus-inner {
  padding: 0;
  border: 0;
}
.mdc-button:active {
  outline: none;
}
.mdc-button:hover {
  cursor: pointer;
}
.mdc-button:disabled {
  cursor: default;
  pointer-events: none;
}
.mdc-button[hidden] {
  display: none;
}
.mdc-button .mdc-button__label {
  position: relative;
}

.mat-mdc-button {
  padding: 0 var(--mat-button-text-horizontal-padding, 12px);
  height: var(--mat-button-text-container-height, 40px);
  font-family: var(--mat-button-text-label-text-font, var(--mat-sys-label-large-font));
  font-size: var(--mat-button-text-label-text-size, var(--mat-sys-label-large-size));
  letter-spacing: var(--mat-button-text-label-text-tracking, var(--mat-sys-label-large-tracking));
  text-transform: var(--mat-button-text-label-text-transform);
  font-weight: var(--mat-button-text-label-text-weight, var(--mat-sys-label-large-weight));
}
.mat-mdc-button, .mat-mdc-button .mdc-button__ripple {
  border-radius: var(--mat-button-text-container-shape, var(--mat-sys-corner-full));
}
.mat-mdc-button:not(:disabled) {
  color: var(--mat-button-text-label-text-color, var(--mat-sys-primary));
}
.mat-mdc-button[disabled], .mat-mdc-button.mat-mdc-button-disabled {
  cursor: default;
  pointer-events: none;
  color: var(--mat-button-text-disabled-label-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-mdc-button.mat-mdc-button-disabled-interactive {
  pointer-events: auto;
}
.mat-mdc-button:has(.material-icons, mat-icon, [matButtonIcon]) {
  padding: 0 var(--mat-button-text-with-icon-horizontal-padding, 16px);
}
.mat-mdc-button > .mat-icon {
  margin-right: var(--mat-button-text-icon-spacing, 8px);
  margin-left: var(--mat-button-text-icon-offset, -4px);
}
[dir=rtl] .mat-mdc-button > .mat-icon {
  margin-right: var(--mat-button-text-icon-offset, -4px);
  margin-left: var(--mat-button-text-icon-spacing, 8px);
}
.mat-mdc-button .mdc-button__label + .mat-icon {
  margin-right: var(--mat-button-text-icon-offset, -4px);
  margin-left: var(--mat-button-text-icon-spacing, 8px);
}
[dir=rtl] .mat-mdc-button .mdc-button__label + .mat-icon {
  margin-right: var(--mat-button-text-icon-spacing, 8px);
  margin-left: var(--mat-button-text-icon-offset, -4px);
}
.mat-mdc-button .mat-ripple-element {
  background-color: var(--mat-button-text-ripple-color, color-mix(in srgb, var(--mat-sys-primary) calc(var(--mat-sys-pressed-state-layer-opacity) * 100%), transparent));
}
.mat-mdc-button .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-button-text-state-layer-color, var(--mat-sys-primary));
}
.mat-mdc-button.mat-mdc-button-disabled .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-button-text-disabled-state-layer-color, var(--mat-sys-on-surface-variant));
}
.mat-mdc-button:hover > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-text-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
}
.mat-mdc-button.cdk-program-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-button.cdk-keyboard-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-button.mat-mdc-button-disabled-interactive:focus > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-text-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
}
.mat-mdc-button:active > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-text-pressed-state-layer-opacity, var(--mat-sys-pressed-state-layer-opacity));
}
.mat-mdc-button .mat-mdc-button-touch-target {
  position: absolute;
  top: 50%;
  height: var(--mat-button-text-touch-target-size, 48px);
  display: var(--mat-button-text-touch-target-display, block);
  left: 0;
  right: 0;
  transform: translateY(-50%);
}

.mat-mdc-unelevated-button {
  transition: box-shadow 280ms cubic-bezier(0.4, 0, 0.2, 1);
  height: var(--mat-button-filled-container-height, 40px);
  font-family: var(--mat-button-filled-label-text-font, var(--mat-sys-label-large-font));
  font-size: var(--mat-button-filled-label-text-size, var(--mat-sys-label-large-size));
  letter-spacing: var(--mat-button-filled-label-text-tracking, var(--mat-sys-label-large-tracking));
  text-transform: var(--mat-button-filled-label-text-transform);
  font-weight: var(--mat-button-filled-label-text-weight, var(--mat-sys-label-large-weight));
  padding: 0 var(--mat-button-filled-horizontal-padding, 24px);
}
.mat-mdc-unelevated-button > .mat-icon {
  margin-right: var(--mat-button-filled-icon-spacing, 8px);
  margin-left: var(--mat-button-filled-icon-offset, -8px);
}
[dir=rtl] .mat-mdc-unelevated-button > .mat-icon {
  margin-right: var(--mat-button-filled-icon-offset, -8px);
  margin-left: var(--mat-button-filled-icon-spacing, 8px);
}
.mat-mdc-unelevated-button .mdc-button__label + .mat-icon {
  margin-right: var(--mat-button-filled-icon-offset, -8px);
  margin-left: var(--mat-button-filled-icon-spacing, 8px);
}
[dir=rtl] .mat-mdc-unelevated-button .mdc-button__label + .mat-icon {
  margin-right: var(--mat-button-filled-icon-spacing, 8px);
  margin-left: var(--mat-button-filled-icon-offset, -8px);
}
.mat-mdc-unelevated-button .mat-ripple-element {
  background-color: var(--mat-button-filled-ripple-color, color-mix(in srgb, var(--mat-sys-on-primary) calc(var(--mat-sys-pressed-state-layer-opacity) * 100%), transparent));
}
.mat-mdc-unelevated-button .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-button-filled-state-layer-color, var(--mat-sys-on-primary));
}
.mat-mdc-unelevated-button.mat-mdc-button-disabled .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-button-filled-disabled-state-layer-color, var(--mat-sys-on-surface-variant));
}
.mat-mdc-unelevated-button:hover > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-filled-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
}
.mat-mdc-unelevated-button.cdk-program-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-unelevated-button.cdk-keyboard-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-unelevated-button.mat-mdc-button-disabled-interactive:focus > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-filled-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
}
.mat-mdc-unelevated-button:active > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-filled-pressed-state-layer-opacity, var(--mat-sys-pressed-state-layer-opacity));
}
.mat-mdc-unelevated-button .mat-mdc-button-touch-target {
  position: absolute;
  top: 50%;
  height: var(--mat-button-filled-touch-target-size, 48px);
  display: var(--mat-button-filled-touch-target-display, block);
  left: 0;
  right: 0;
  transform: translateY(-50%);
}
.mat-mdc-unelevated-button:not(:disabled) {
  color: var(--mat-button-filled-label-text-color, var(--mat-sys-on-primary));
  background-color: var(--mat-button-filled-container-color, var(--mat-sys-primary));
}
.mat-mdc-unelevated-button, .mat-mdc-unelevated-button .mdc-button__ripple {
  border-radius: var(--mat-button-filled-container-shape, var(--mat-sys-corner-full));
}
.mat-mdc-unelevated-button[disabled], .mat-mdc-unelevated-button.mat-mdc-button-disabled {
  cursor: default;
  pointer-events: none;
  color: var(--mat-button-filled-disabled-label-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
  background-color: var(--mat-button-filled-disabled-container-color, color-mix(in srgb, var(--mat-sys-on-surface) 12%, transparent));
}
.mat-mdc-unelevated-button.mat-mdc-button-disabled-interactive {
  pointer-events: auto;
}

.mat-mdc-raised-button {
  transition: box-shadow 280ms cubic-bezier(0.4, 0, 0.2, 1);
  box-shadow: var(--mat-button-protected-container-elevation-shadow, var(--mat-sys-level1));
  height: var(--mat-button-protected-container-height, 40px);
  font-family: var(--mat-button-protected-label-text-font, var(--mat-sys-label-large-font));
  font-size: var(--mat-button-protected-label-text-size, var(--mat-sys-label-large-size));
  letter-spacing: var(--mat-button-protected-label-text-tracking, var(--mat-sys-label-large-tracking));
  text-transform: var(--mat-button-protected-label-text-transform);
  font-weight: var(--mat-button-protected-label-text-weight, var(--mat-sys-label-large-weight));
  padding: 0 var(--mat-button-protected-horizontal-padding, 24px);
}
.mat-mdc-raised-button > .mat-icon {
  margin-right: var(--mat-button-protected-icon-spacing, 8px);
  margin-left: var(--mat-button-protected-icon-offset, -8px);
}
[dir=rtl] .mat-mdc-raised-button > .mat-icon {
  margin-right: var(--mat-button-protected-icon-offset, -8px);
  margin-left: var(--mat-button-protected-icon-spacing, 8px);
}
.mat-mdc-raised-button .mdc-button__label + .mat-icon {
  margin-right: var(--mat-button-protected-icon-offset, -8px);
  margin-left: var(--mat-button-protected-icon-spacing, 8px);
}
[dir=rtl] .mat-mdc-raised-button .mdc-button__label + .mat-icon {
  margin-right: var(--mat-button-protected-icon-spacing, 8px);
  margin-left: var(--mat-button-protected-icon-offset, -8px);
}
.mat-mdc-raised-button .mat-ripple-element {
  background-color: var(--mat-button-protected-ripple-color, color-mix(in srgb, var(--mat-sys-primary) calc(var(--mat-sys-pressed-state-layer-opacity) * 100%), transparent));
}
.mat-mdc-raised-button .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-button-protected-state-layer-color, var(--mat-sys-primary));
}
.mat-mdc-raised-button.mat-mdc-button-disabled .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-button-protected-disabled-state-layer-color, var(--mat-sys-on-surface-variant));
}
.mat-mdc-raised-button:hover > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-protected-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
}
.mat-mdc-raised-button.cdk-program-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-raised-button.cdk-keyboard-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-raised-button.mat-mdc-button-disabled-interactive:focus > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-protected-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
}
.mat-mdc-raised-button:active > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-protected-pressed-state-layer-opacity, var(--mat-sys-pressed-state-layer-opacity));
}
.mat-mdc-raised-button .mat-mdc-button-touch-target {
  position: absolute;
  top: 50%;
  height: var(--mat-button-protected-touch-target-size, 48px);
  display: var(--mat-button-protected-touch-target-display, block);
  left: 0;
  right: 0;
  transform: translateY(-50%);
}
.mat-mdc-raised-button:not(:disabled) {
  color: var(--mat-button-protected-label-text-color, var(--mat-sys-primary));
  background-color: var(--mat-button-protected-container-color, var(--mat-sys-surface));
}
.mat-mdc-raised-button, .mat-mdc-raised-button .mdc-button__ripple {
  border-radius: var(--mat-button-protected-container-shape, var(--mat-sys-corner-full));
}
@media (hover: hover) {
  .mat-mdc-raised-button:hover {
    box-shadow: var(--mat-button-protected-hover-container-elevation-shadow, var(--mat-sys-level2));
  }
}
.mat-mdc-raised-button:focus {
  box-shadow: var(--mat-button-protected-focus-container-elevation-shadow, var(--mat-sys-level1));
}
.mat-mdc-raised-button:active, .mat-mdc-raised-button:focus:active {
  box-shadow: var(--mat-button-protected-pressed-container-elevation-shadow, var(--mat-sys-level1));
}
.mat-mdc-raised-button[disabled], .mat-mdc-raised-button.mat-mdc-button-disabled {
  cursor: default;
  pointer-events: none;
  color: var(--mat-button-protected-disabled-label-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
  background-color: var(--mat-button-protected-disabled-container-color, color-mix(in srgb, var(--mat-sys-on-surface) 12%, transparent));
}
.mat-mdc-raised-button[disabled].mat-mdc-button-disabled, .mat-mdc-raised-button.mat-mdc-button-disabled.mat-mdc-button-disabled {
  box-shadow: var(--mat-button-protected-disabled-container-elevation-shadow, var(--mat-sys-level0));
}
.mat-mdc-raised-button.mat-mdc-button-disabled-interactive {
  pointer-events: auto;
}

.mat-mdc-outlined-button {
  border-style: solid;
  transition: border 280ms cubic-bezier(0.4, 0, 0.2, 1);
  height: var(--mat-button-outlined-container-height, 40px);
  font-family: var(--mat-button-outlined-label-text-font, var(--mat-sys-label-large-font));
  font-size: var(--mat-button-outlined-label-text-size, var(--mat-sys-label-large-size));
  letter-spacing: var(--mat-button-outlined-label-text-tracking, var(--mat-sys-label-large-tracking));
  text-transform: var(--mat-button-outlined-label-text-transform);
  font-weight: var(--mat-button-outlined-label-text-weight, var(--mat-sys-label-large-weight));
  border-radius: var(--mat-button-outlined-container-shape, var(--mat-sys-corner-full));
  border-width: var(--mat-button-outlined-outline-width, 1px);
  padding: 0 var(--mat-button-outlined-horizontal-padding, 24px);
}
.mat-mdc-outlined-button > .mat-icon {
  margin-right: var(--mat-button-outlined-icon-spacing, 8px);
  margin-left: var(--mat-button-outlined-icon-offset, -8px);
}
[dir=rtl] .mat-mdc-outlined-button > .mat-icon {
  margin-right: var(--mat-button-outlined-icon-offset, -8px);
  margin-left: var(--mat-button-outlined-icon-spacing, 8px);
}
.mat-mdc-outlined-button .mdc-button__label + .mat-icon {
  margin-right: var(--mat-button-outlined-icon-offset, -8px);
  margin-left: var(--mat-button-outlined-icon-spacing, 8px);
}
[dir=rtl] .mat-mdc-outlined-button .mdc-button__label + .mat-icon {
  margin-right: var(--mat-button-outlined-icon-spacing, 8px);
  margin-left: var(--mat-button-outlined-icon-offset, -8px);
}
.mat-mdc-outlined-button .mat-ripple-element {
  background-color: var(--mat-button-outlined-ripple-color, color-mix(in srgb, var(--mat-sys-primary) calc(var(--mat-sys-pressed-state-layer-opacity) * 100%), transparent));
}
.mat-mdc-outlined-button .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-button-outlined-state-layer-color, var(--mat-sys-primary));
}
.mat-mdc-outlined-button.mat-mdc-button-disabled .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-button-outlined-disabled-state-layer-color, var(--mat-sys-on-surface-variant));
}
.mat-mdc-outlined-button:hover > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-outlined-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
}
.mat-mdc-outlined-button.cdk-program-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-outlined-button.cdk-keyboard-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-outlined-button.mat-mdc-button-disabled-interactive:focus > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-outlined-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
}
.mat-mdc-outlined-button:active > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-outlined-pressed-state-layer-opacity, var(--mat-sys-pressed-state-layer-opacity));
}
.mat-mdc-outlined-button .mat-mdc-button-touch-target {
  position: absolute;
  top: 50%;
  height: var(--mat-button-outlined-touch-target-size, 48px);
  display: var(--mat-button-outlined-touch-target-display, block);
  left: 0;
  right: 0;
  transform: translateY(-50%);
}
.mat-mdc-outlined-button:not(:disabled) {
  color: var(--mat-button-outlined-label-text-color, var(--mat-sys-primary));
  border-color: var(--mat-button-outlined-outline-color, var(--mat-sys-outline));
}
.mat-mdc-outlined-button[disabled], .mat-mdc-outlined-button.mat-mdc-button-disabled {
  cursor: default;
  pointer-events: none;
  color: var(--mat-button-outlined-disabled-label-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
  border-color: var(--mat-button-outlined-disabled-outline-color, color-mix(in srgb, var(--mat-sys-on-surface) 12%, transparent));
}
.mat-mdc-outlined-button.mat-mdc-button-disabled-interactive {
  pointer-events: auto;
}

.mat-tonal-button {
  transition: box-shadow 280ms cubic-bezier(0.4, 0, 0.2, 1);
  height: var(--mat-button-tonal-container-height, 40px);
  font-family: var(--mat-button-tonal-label-text-font, var(--mat-sys-label-large-font));
  font-size: var(--mat-button-tonal-label-text-size, var(--mat-sys-label-large-size));
  letter-spacing: var(--mat-button-tonal-label-text-tracking, var(--mat-sys-label-large-tracking));
  text-transform: var(--mat-button-tonal-label-text-transform);
  font-weight: var(--mat-button-tonal-label-text-weight, var(--mat-sys-label-large-weight));
  padding: 0 var(--mat-button-tonal-horizontal-padding, 24px);
}
.mat-tonal-button:not(:disabled) {
  color: var(--mat-button-tonal-label-text-color, var(--mat-sys-on-secondary-container));
  background-color: var(--mat-button-tonal-container-color, var(--mat-sys-secondary-container));
}
.mat-tonal-button, .mat-tonal-button .mdc-button__ripple {
  border-radius: var(--mat-button-tonal-container-shape, var(--mat-sys-corner-full));
}
.mat-tonal-button[disabled], .mat-tonal-button.mat-mdc-button-disabled {
  cursor: default;
  pointer-events: none;
  color: var(--mat-button-tonal-disabled-label-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
  background-color: var(--mat-button-tonal-disabled-container-color, color-mix(in srgb, var(--mat-sys-on-surface) 12%, transparent));
}
.mat-tonal-button.mat-mdc-button-disabled-interactive {
  pointer-events: auto;
}
.mat-tonal-button > .mat-icon {
  margin-right: var(--mat-button-tonal-icon-spacing, 8px);
  margin-left: var(--mat-button-tonal-icon-offset, -8px);
}
[dir=rtl] .mat-tonal-button > .mat-icon {
  margin-right: var(--mat-button-tonal-icon-offset, -8px);
  margin-left: var(--mat-button-tonal-icon-spacing, 8px);
}
.mat-tonal-button .mdc-button__label + .mat-icon {
  margin-right: var(--mat-button-tonal-icon-offset, -8px);
  margin-left: var(--mat-button-tonal-icon-spacing, 8px);
}
[dir=rtl] .mat-tonal-button .mdc-button__label + .mat-icon {
  margin-right: var(--mat-button-tonal-icon-spacing, 8px);
  margin-left: var(--mat-button-tonal-icon-offset, -8px);
}
.mat-tonal-button .mat-ripple-element {
  background-color: var(--mat-button-tonal-ripple-color, color-mix(in srgb, var(--mat-sys-on-secondary-container) calc(var(--mat-sys-pressed-state-layer-opacity) * 100%), transparent));
}
.mat-tonal-button .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-button-tonal-state-layer-color, var(--mat-sys-on-secondary-container));
}
.mat-tonal-button.mat-mdc-button-disabled .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-button-tonal-disabled-state-layer-color, var(--mat-sys-on-surface-variant));
}
.mat-tonal-button:hover > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-tonal-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
}
.mat-tonal-button.cdk-program-focused > .mat-mdc-button-persistent-ripple::before, .mat-tonal-button.cdk-keyboard-focused > .mat-mdc-button-persistent-ripple::before, .mat-tonal-button.mat-mdc-button-disabled-interactive:focus > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-tonal-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
}
.mat-tonal-button:active > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-button-tonal-pressed-state-layer-opacity, var(--mat-sys-pressed-state-layer-opacity));
}
.mat-tonal-button .mat-mdc-button-touch-target {
  position: absolute;
  top: 50%;
  height: var(--mat-button-tonal-touch-target-size, 48px);
  display: var(--mat-button-tonal-touch-target-display, block);
  left: 0;
  right: 0;
  transform: translateY(-50%);
}

.mat-mdc-button,
.mat-mdc-unelevated-button,
.mat-mdc-raised-button,
.mat-mdc-outlined-button,
.mat-tonal-button {
  -webkit-tap-highlight-color: transparent;
}
.mat-mdc-button .mat-mdc-button-ripple,
.mat-mdc-button .mat-mdc-button-persistent-ripple,
.mat-mdc-button .mat-mdc-button-persistent-ripple::before,
.mat-mdc-unelevated-button .mat-mdc-button-ripple,
.mat-mdc-unelevated-button .mat-mdc-button-persistent-ripple,
.mat-mdc-unelevated-button .mat-mdc-button-persistent-ripple::before,
.mat-mdc-raised-button .mat-mdc-button-ripple,
.mat-mdc-raised-button .mat-mdc-button-persistent-ripple,
.mat-mdc-raised-button .mat-mdc-button-persistent-ripple::before,
.mat-mdc-outlined-button .mat-mdc-button-ripple,
.mat-mdc-outlined-button .mat-mdc-button-persistent-ripple,
.mat-mdc-outlined-button .mat-mdc-button-persistent-ripple::before,
.mat-tonal-button .mat-mdc-button-ripple,
.mat-tonal-button .mat-mdc-button-persistent-ripple,
.mat-tonal-button .mat-mdc-button-persistent-ripple::before {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  pointer-events: none;
  border-radius: inherit;
}
.mat-mdc-button .mat-mdc-button-ripple,
.mat-mdc-unelevated-button .mat-mdc-button-ripple,
.mat-mdc-raised-button .mat-mdc-button-ripple,
.mat-mdc-outlined-button .mat-mdc-button-ripple,
.mat-tonal-button .mat-mdc-button-ripple {
  overflow: hidden;
}
.mat-mdc-button .mat-mdc-button-persistent-ripple::before,
.mat-mdc-unelevated-button .mat-mdc-button-persistent-ripple::before,
.mat-mdc-raised-button .mat-mdc-button-persistent-ripple::before,
.mat-mdc-outlined-button .mat-mdc-button-persistent-ripple::before,
.mat-tonal-button .mat-mdc-button-persistent-ripple::before {
  content: "";
  opacity: 0;
}
.mat-mdc-button .mdc-button__label,
.mat-mdc-button .mat-icon,
.mat-mdc-unelevated-button .mdc-button__label,
.mat-mdc-unelevated-button .mat-icon,
.mat-mdc-raised-button .mdc-button__label,
.mat-mdc-raised-button .mat-icon,
.mat-mdc-outlined-button .mdc-button__label,
.mat-mdc-outlined-button .mat-icon,
.mat-tonal-button .mdc-button__label,
.mat-tonal-button .mat-icon {
  z-index: 1;
  position: relative;
}
.mat-mdc-button .mat-focus-indicator,
.mat-mdc-unelevated-button .mat-focus-indicator,
.mat-mdc-raised-button .mat-focus-indicator,
.mat-mdc-outlined-button .mat-focus-indicator,
.mat-tonal-button .mat-focus-indicator {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  border-radius: inherit;
}
.mat-mdc-button:focus-visible > .mat-focus-indicator::before,
.mat-mdc-unelevated-button:focus-visible > .mat-focus-indicator::before,
.mat-mdc-raised-button:focus-visible > .mat-focus-indicator::before,
.mat-mdc-outlined-button:focus-visible > .mat-focus-indicator::before,
.mat-tonal-button:focus-visible > .mat-focus-indicator::before {
  content: "";
  border-radius: inherit;
}
.mat-mdc-button._mat-animation-noopable,
.mat-mdc-unelevated-button._mat-animation-noopable,
.mat-mdc-raised-button._mat-animation-noopable,
.mat-mdc-outlined-button._mat-animation-noopable,
.mat-tonal-button._mat-animation-noopable {
  transition: none !important;
  animation: none !important;
}
.mat-mdc-button > .mat-icon,
.mat-mdc-unelevated-button > .mat-icon,
.mat-mdc-raised-button > .mat-icon,
.mat-mdc-outlined-button > .mat-icon,
.mat-tonal-button > .mat-icon {
  display: inline-block;
  position: relative;
  vertical-align: top;
  font-size: 1.125rem;
  height: 1.125rem;
  width: 1.125rem;
}

.mat-mdc-outlined-button .mat-mdc-button-ripple,
.mat-mdc-outlined-button .mdc-button__ripple {
  top: -1px;
  left: -1px;
  bottom: -1px;
  right: -1px;
}

.mat-mdc-unelevated-button .mat-focus-indicator::before,
.mat-tonal-button .mat-focus-indicator::before,
.mat-mdc-raised-button .mat-focus-indicator::before {
  margin: calc(calc(var(--mat-focus-indicator-border-width, 3px) + 2px) * -1);
}

.mat-mdc-outlined-button .mat-focus-indicator::before {
  margin: calc(calc(var(--mat-focus-indicator-border-width, 3px) + 3px) * -1);
}
`,`@media (forced-colors: active) {
  .mat-mdc-button:not(.mdc-button--outlined),
  .mat-mdc-unelevated-button:not(.mdc-button--outlined),
  .mat-mdc-raised-button:not(.mdc-button--outlined),
  .mat-mdc-outlined-button:not(.mdc-button--outlined),
  .mat-mdc-button-base.mat-tonal-button,
  .mat-mdc-icon-button.mat-mdc-icon-button,
  .mat-mdc-outlined-button .mdc-button__ripple {
    outline: solid 1px;
  }
}
`],encapsulation:2,changeDetection:0})}return t})();function QA(t){return t.hasAttribute("mat-raised-button")?"elevated":t.hasAttribute("mat-stroked-button")?"outlined":t.hasAttribute("mat-flat-button")?"filled":t.hasAttribute("mat-button")?"text":null}var XA=new y("mat-mdc-fab-default-options",{providedIn:"root",factory:()=>ig}),ig={color:"accent"},MD=(()=>{class t extends ou{_options=c(XA,{optional:!0});_isFab=!0;extended=!1;constructor(){super(),this._options=this._options||ig,this.color=this._options.color||ig.color}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["button","mat-fab",""],["a","mat-fab",""],["button","matFab",""],["a","matFab",""]],hostAttrs:[1,"mdc-fab","mat-mdc-fab-base","mat-mdc-fab"],hostVars:4,hostBindings:function(i,r){i&2&&R("mdc-fab--extended",r.extended)("mat-mdc-extended-fab",r.extended)},inputs:{extended:[2,"extended","extended",U]},exportAs:["matButton","matAnchor"],features:[Ce],attrs:KA,ngContentSelectors:ED,decls:7,vars:4,consts:[[1,"mat-mdc-button-persistent-ripple"],[1,"mdc-button__label"],[1,"mat-focus-indicator"],[1,"mat-mdc-button-touch-target"]],template:function(i,r){i&1&&(Ae(wD),Et(0,"span",0),oe(1),Le(2,"span",1),oe(3,1),He(),oe(4,2),Et(5,"span",2)(6,"span",3)),i&2&&R("mdc-button__ripple",!r._isFab)("mdc-fab__ripple",r._isFab)},styles:[`.mat-mdc-fab-base {
  -webkit-user-select: none;
  user-select: none;
  position: relative;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  box-sizing: border-box;
  width: 56px;
  height: 56px;
  padding: 0;
  border: none;
  fill: currentColor;
  text-decoration: none;
  cursor: pointer;
  -moz-appearance: none;
  -webkit-appearance: none;
  overflow: visible;
  transition: box-shadow 280ms cubic-bezier(0.4, 0, 0.2, 1), opacity 15ms linear 30ms, transform 270ms 0ms cubic-bezier(0, 0, 0.2, 1);
  flex-shrink: 0;
  -webkit-tap-highlight-color: transparent;
}
.mat-mdc-fab-base .mat-mdc-button-ripple,
.mat-mdc-fab-base .mat-mdc-button-persistent-ripple,
.mat-mdc-fab-base .mat-mdc-button-persistent-ripple::before {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  pointer-events: none;
  border-radius: inherit;
}
.mat-mdc-fab-base .mat-mdc-button-ripple {
  overflow: hidden;
}
.mat-mdc-fab-base .mat-mdc-button-persistent-ripple::before {
  content: "";
  opacity: 0;
}
.mat-mdc-fab-base .mdc-button__label,
.mat-mdc-fab-base .mat-icon {
  z-index: 1;
  position: relative;
}
.mat-mdc-fab-base .mat-focus-indicator {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
}
.mat-mdc-fab-base:focus-visible > .mat-focus-indicator::before {
  content: "";
}
.mat-mdc-fab-base._mat-animation-noopable {
  transition: none !important;
  animation: none !important;
}
.mat-mdc-fab-base::before {
  position: absolute;
  box-sizing: border-box;
  width: 100%;
  height: 100%;
  top: 0;
  left: 0;
  border: 1px solid transparent;
  border-radius: inherit;
  content: "";
  pointer-events: none;
}
.mat-mdc-fab-base[hidden] {
  display: none;
}
.mat-mdc-fab-base::-moz-focus-inner {
  padding: 0;
  border: 0;
}
.mat-mdc-fab-base:active, .mat-mdc-fab-base:focus {
  outline: none;
}
.mat-mdc-fab-base:hover {
  cursor: pointer;
}
.mat-mdc-fab-base > svg {
  width: 100%;
}
.mat-mdc-fab-base .mat-icon, .mat-mdc-fab-base .material-icons {
  transition: transform 180ms 90ms cubic-bezier(0, 0, 0.2, 1);
  fill: currentColor;
  will-change: transform;
}
.mat-mdc-fab-base .mat-focus-indicator::before {
  margin: calc(calc(var(--mat-focus-indicator-border-width, 3px) + 2px) * -1);
}
.mat-mdc-fab-base[disabled], .mat-mdc-fab-base.mat-mdc-button-disabled {
  cursor: default;
  pointer-events: none;
}
.mat-mdc-fab-base[disabled], .mat-mdc-fab-base[disabled]:focus, .mat-mdc-fab-base.mat-mdc-button-disabled, .mat-mdc-fab-base.mat-mdc-button-disabled:focus {
  box-shadow: none;
}
.mat-mdc-fab-base.mat-mdc-button-disabled-interactive {
  pointer-events: auto;
}

.mat-mdc-fab {
  background-color: var(--mat-fab-container-color, var(--mat-sys-primary-container));
  border-radius: var(--mat-fab-container-shape, var(--mat-sys-corner-large));
  color: var(--mat-fab-foreground-color, var(--mat-sys-on-primary-container, inherit));
  box-shadow: var(--mat-fab-container-elevation-shadow, var(--mat-sys-level3));
}
@media (hover: hover) {
  .mat-mdc-fab:hover {
    box-shadow: var(--mat-fab-hover-container-elevation-shadow, var(--mat-sys-level4));
  }
}
.mat-mdc-fab:focus {
  box-shadow: var(--mat-fab-focus-container-elevation-shadow, var(--mat-sys-level3));
}
.mat-mdc-fab:active, .mat-mdc-fab:focus:active {
  box-shadow: var(--mat-fab-pressed-container-elevation-shadow, var(--mat-sys-level3));
}
.mat-mdc-fab[disabled], .mat-mdc-fab.mat-mdc-button-disabled {
  cursor: default;
  pointer-events: none;
  color: var(--mat-fab-disabled-state-foreground-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
  background-color: var(--mat-fab-disabled-state-container-color, color-mix(in srgb, var(--mat-sys-on-surface) 12%, transparent));
}
.mat-mdc-fab.mat-mdc-button-disabled-interactive {
  pointer-events: auto;
}
.mat-mdc-fab .mat-mdc-button-touch-target {
  position: absolute;
  top: 50%;
  height: var(--mat-fab-touch-target-size, 48px);
  display: var(--mat-fab-touch-target-display, block);
  left: 50%;
  width: var(--mat-fab-touch-target-size, 48px);
  transform: translate(-50%, -50%);
}
.mat-mdc-fab .mat-ripple-element {
  background-color: var(--mat-fab-ripple-color, color-mix(in srgb, var(--mat-sys-on-primary-container) calc(var(--mat-sys-pressed-state-layer-opacity) * 100%), transparent));
}
.mat-mdc-fab .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-fab-state-layer-color, var(--mat-sys-on-primary-container));
}
.mat-mdc-fab.mat-mdc-button-disabled .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-fab-disabled-state-layer-color);
}
.mat-mdc-fab:hover > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-fab-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
}
.mat-mdc-fab.cdk-program-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-fab.cdk-keyboard-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-fab.mat-mdc-button-disabled-interactive:focus > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-fab-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
}
.mat-mdc-fab:active > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-fab-pressed-state-layer-opacity, var(--mat-sys-pressed-state-layer-opacity));
}

.mat-mdc-mini-fab {
  width: 40px;
  height: 40px;
  background-color: var(--mat-fab-small-container-color, var(--mat-sys-primary-container));
  border-radius: var(--mat-fab-small-container-shape, var(--mat-sys-corner-medium));
  color: var(--mat-fab-small-foreground-color, var(--mat-sys-on-primary-container, inherit));
  box-shadow: var(--mat-fab-small-container-elevation-shadow, var(--mat-sys-level3));
}
@media (hover: hover) {
  .mat-mdc-mini-fab:hover {
    box-shadow: var(--mat-fab-small-hover-container-elevation-shadow, var(--mat-sys-level4));
  }
}
.mat-mdc-mini-fab:focus {
  box-shadow: var(--mat-fab-small-focus-container-elevation-shadow, var(--mat-sys-level3));
}
.mat-mdc-mini-fab:active, .mat-mdc-mini-fab:focus:active {
  box-shadow: var(--mat-fab-small-pressed-container-elevation-shadow, var(--mat-sys-level3));
}
.mat-mdc-mini-fab[disabled], .mat-mdc-mini-fab.mat-mdc-button-disabled {
  cursor: default;
  pointer-events: none;
  color: var(--mat-fab-small-disabled-state-foreground-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
  background-color: var(--mat-fab-small-disabled-state-container-color, color-mix(in srgb, var(--mat-sys-on-surface) 12%, transparent));
}
.mat-mdc-mini-fab.mat-mdc-button-disabled-interactive {
  pointer-events: auto;
}
.mat-mdc-mini-fab .mat-mdc-button-touch-target {
  position: absolute;
  top: 50%;
  height: var(--mat-fab-small-touch-target-size, 48px);
  display: var(--mat-fab-small-touch-target-display);
  left: 50%;
  width: var(--mat-fab-small-touch-target-size, 48px);
  transform: translate(-50%, -50%);
}
.mat-mdc-mini-fab .mat-ripple-element {
  background-color: var(--mat-fab-small-ripple-color, color-mix(in srgb, var(--mat-sys-on-primary-container) calc(var(--mat-sys-pressed-state-layer-opacity) * 100%), transparent));
}
.mat-mdc-mini-fab .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-fab-small-state-layer-color, var(--mat-sys-on-primary-container));
}
.mat-mdc-mini-fab.mat-mdc-button-disabled .mat-mdc-button-persistent-ripple::before {
  background-color: var(--mat-fab-small-disabled-state-layer-color);
}
.mat-mdc-mini-fab:hover > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-fab-small-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
}
.mat-mdc-mini-fab.cdk-program-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-mini-fab.cdk-keyboard-focused > .mat-mdc-button-persistent-ripple::before, .mat-mdc-mini-fab.mat-mdc-button-disabled-interactive:focus > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-fab-small-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
}
.mat-mdc-mini-fab:active > .mat-mdc-button-persistent-ripple::before {
  opacity: var(--mat-fab-small-pressed-state-layer-opacity, var(--mat-sys-pressed-state-layer-opacity));
}

.mat-mdc-extended-fab {
  -moz-osx-font-smoothing: grayscale;
  -webkit-font-smoothing: antialiased;
  padding-left: 20px;
  padding-right: 20px;
  width: auto;
  max-width: 100%;
  line-height: normal;
  box-shadow: var(--mat-fab-extended-container-elevation-shadow, var(--mat-sys-level3));
  height: var(--mat-fab-extended-container-height, 56px);
  border-radius: var(--mat-fab-extended-container-shape, var(--mat-sys-corner-large));
  font-family: var(--mat-fab-extended-label-text-font, var(--mat-sys-label-large-font));
  font-size: var(--mat-fab-extended-label-text-size, var(--mat-sys-label-large-size));
  font-weight: var(--mat-fab-extended-label-text-weight, var(--mat-sys-label-large-weight));
  letter-spacing: var(--mat-fab-extended-label-text-tracking, var(--mat-sys-label-large-tracking));
}
@media (hover: hover) {
  .mat-mdc-extended-fab:hover {
    box-shadow: var(--mat-fab-extended-hover-container-elevation-shadow, var(--mat-sys-level4));
  }
}
.mat-mdc-extended-fab:focus {
  box-shadow: var(--mat-fab-extended-focus-container-elevation-shadow, var(--mat-sys-level3));
}
.mat-mdc-extended-fab:active, .mat-mdc-extended-fab:focus:active {
  box-shadow: var(--mat-fab-extended-pressed-container-elevation-shadow, var(--mat-sys-level3));
}
.mat-mdc-extended-fab[disabled], .mat-mdc-extended-fab.mat-mdc-button-disabled {
  cursor: default;
  pointer-events: none;
}
.mat-mdc-extended-fab[disabled], .mat-mdc-extended-fab[disabled]:focus, .mat-mdc-extended-fab.mat-mdc-button-disabled, .mat-mdc-extended-fab.mat-mdc-button-disabled:focus {
  box-shadow: none;
}
.mat-mdc-extended-fab.mat-mdc-button-disabled-interactive {
  pointer-events: auto;
}
[dir=rtl] .mat-mdc-extended-fab .mdc-button__label + .mat-icon, [dir=rtl] .mat-mdc-extended-fab .mdc-button__label + .material-icons,
.mat-mdc-extended-fab > .mat-icon,
.mat-mdc-extended-fab > .material-icons {
  margin-left: -8px;
  margin-right: 12px;
}
.mat-mdc-extended-fab .mdc-button__label + .mat-icon,
.mat-mdc-extended-fab .mdc-button__label + .material-icons, [dir=rtl] .mat-mdc-extended-fab > .mat-icon, [dir=rtl] .mat-mdc-extended-fab > .material-icons {
  margin-left: 12px;
  margin-right: -8px;
}
.mat-mdc-extended-fab .mat-mdc-button-touch-target {
  width: 100%;
}
`],encapsulation:2,changeDetection:0})}return t})();var ht=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[Xi,he]})}return t})();var Xr=class{_multiple;_emitChanges;compareWith;_selection=new Set;_deselectedToEmit=[];_selectedToEmit=[];_selected=null;get selected(){return this._selected||(this._selected=Array.from(this._selection.values())),this._selected}changed=new M;constructor(n=!1,e,i=!0,r){this._multiple=n,this._emitChanges=i,this.compareWith=r,e&&e.length&&(n?e.forEach(o=>this._markSelected(o)):this._markSelected(e[0]),this._selectedToEmit.length=0)}select(...n){this._verifyValueAssignment(n),n.forEach(i=>this._markSelected(i));let e=this._hasQueuedChanges();return this._emitChangeEvent(),e}deselect(...n){this._verifyValueAssignment(n),n.forEach(i=>this._unmarkSelected(i));let e=this._hasQueuedChanges();return this._emitChangeEvent(),e}setSelection(...n){this._verifyValueAssignment(n);let e=this.selected,i=new Set(n.map(o=>this._getConcreteValue(o)));n.forEach(o=>this._markSelected(o)),e.filter(o=>!i.has(this._getConcreteValue(o,i))).forEach(o=>this._unmarkSelected(o));let r=this._hasQueuedChanges();return this._emitChangeEvent(),r}toggle(n){return this.isSelected(n)?this.deselect(n):this.select(n)}clear(n=!0){this._unmarkAll();let e=this._hasQueuedChanges();return n&&this._emitChangeEvent(),e}isSelected(n){return this._selection.has(this._getConcreteValue(n))}isEmpty(){return this._selection.size===0}hasValue(){return!this.isEmpty()}sort(n){this._multiple&&this.selected&&this._selected.sort(n)}isMultipleSelection(){return this._multiple}_emitChangeEvent(){this._selected=null,(this._selectedToEmit.length||this._deselectedToEmit.length)&&(this.changed.next({source:this,added:this._selectedToEmit,removed:this._deselectedToEmit}),this._deselectedToEmit=[],this._selectedToEmit=[])}_markSelected(n){n=this._getConcreteValue(n),this.isSelected(n)||(this._multiple||this._unmarkAll(),this.isSelected(n)||this._selection.add(n),this._emitChanges&&this._selectedToEmit.push(n))}_unmarkSelected(n){n=this._getConcreteValue(n),this.isSelected(n)&&(this._selection.delete(n),this._emitChanges&&this._deselectedToEmit.push(n))}_unmarkAll(){this.isEmpty()||this._selection.forEach(n=>this._unmarkSelected(n))}_verifyValueAssignment(n){n.length>1&&this._multiple}_hasQueuedChanges(){return!!(this._deselectedToEmit.length||this._selectedToEmit.length)}_getConcreteValue(n,e){if(this.compareWith){e=e??this._selection;for(let i of e)if(this.compareWith(n,i))return i;return n}else return n}};var au=(()=>{class t{_animationsDisabled=Ee();state="unchecked";disabled=!1;appearance="full";constructor(){}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-pseudo-checkbox"]],hostAttrs:[1,"mat-pseudo-checkbox"],hostVars:12,hostBindings:function(i,r){i&2&&R("mat-pseudo-checkbox-indeterminate",r.state==="indeterminate")("mat-pseudo-checkbox-checked",r.state==="checked")("mat-pseudo-checkbox-disabled",r.disabled)("mat-pseudo-checkbox-minimal",r.appearance==="minimal")("mat-pseudo-checkbox-full",r.appearance==="full")("_mat-animation-noopable",r._animationsDisabled)},inputs:{state:"state",disabled:"disabled",appearance:"appearance"},decls:0,vars:0,template:function(i,r){},styles:[`.mat-pseudo-checkbox {
  border-radius: 2px;
  cursor: pointer;
  display: inline-block;
  vertical-align: middle;
  box-sizing: border-box;
  position: relative;
  flex-shrink: 0;
  transition: border-color 90ms cubic-bezier(0, 0, 0.2, 0.1), background-color 90ms cubic-bezier(0, 0, 0.2, 0.1);
}
.mat-pseudo-checkbox::after {
  position: absolute;
  opacity: 0;
  content: "";
  border-bottom: 2px solid currentColor;
  transition: opacity 90ms cubic-bezier(0, 0, 0.2, 0.1);
}
.mat-pseudo-checkbox._mat-animation-noopable {
  transition: none !important;
  animation: none !important;
}
.mat-pseudo-checkbox._mat-animation-noopable::after {
  transition: none;
}

.mat-pseudo-checkbox-disabled {
  cursor: default;
}

.mat-pseudo-checkbox-indeterminate::after {
  left: 1px;
  opacity: 1;
  border-radius: 2px;
}

.mat-pseudo-checkbox-checked::after {
  left: 1px;
  border-left: 2px solid currentColor;
  transform: rotate(-45deg);
  opacity: 1;
  box-sizing: content-box;
}

.mat-pseudo-checkbox-minimal.mat-pseudo-checkbox-checked::after, .mat-pseudo-checkbox-minimal.mat-pseudo-checkbox-indeterminate::after {
  color: var(--mat-pseudo-checkbox-minimal-selected-checkmark-color, var(--mat-sys-primary));
}
.mat-pseudo-checkbox-minimal.mat-pseudo-checkbox-checked.mat-pseudo-checkbox-disabled::after, .mat-pseudo-checkbox-minimal.mat-pseudo-checkbox-indeterminate.mat-pseudo-checkbox-disabled::after {
  color: var(--mat-pseudo-checkbox-minimal-disabled-selected-checkmark-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}

.mat-pseudo-checkbox-full {
  border-color: var(--mat-pseudo-checkbox-full-unselected-icon-color, var(--mat-sys-on-surface-variant));
  border-width: 2px;
  border-style: solid;
}
.mat-pseudo-checkbox-full.mat-pseudo-checkbox-disabled {
  border-color: var(--mat-pseudo-checkbox-full-disabled-unselected-icon-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-pseudo-checkbox-full.mat-pseudo-checkbox-checked, .mat-pseudo-checkbox-full.mat-pseudo-checkbox-indeterminate {
  background-color: var(--mat-pseudo-checkbox-full-selected-icon-color, var(--mat-sys-primary));
  border-color: transparent;
}
.mat-pseudo-checkbox-full.mat-pseudo-checkbox-checked::after, .mat-pseudo-checkbox-full.mat-pseudo-checkbox-indeterminate::after {
  color: var(--mat-pseudo-checkbox-full-selected-checkmark-color, var(--mat-sys-on-primary));
}
.mat-pseudo-checkbox-full.mat-pseudo-checkbox-checked.mat-pseudo-checkbox-disabled, .mat-pseudo-checkbox-full.mat-pseudo-checkbox-indeterminate.mat-pseudo-checkbox-disabled {
  background-color: var(--mat-pseudo-checkbox-full-disabled-selected-icon-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-pseudo-checkbox-full.mat-pseudo-checkbox-checked.mat-pseudo-checkbox-disabled::after, .mat-pseudo-checkbox-full.mat-pseudo-checkbox-indeterminate.mat-pseudo-checkbox-disabled::after {
  color: var(--mat-pseudo-checkbox-full-disabled-selected-checkmark-color, var(--mat-sys-surface));
}

.mat-pseudo-checkbox {
  width: 18px;
  height: 18px;
}

.mat-pseudo-checkbox-minimal.mat-pseudo-checkbox-checked::after {
  width: 14px;
  height: 6px;
  transform-origin: center;
  top: -4.2426406871px;
  left: 0;
  bottom: 0;
  right: 0;
  margin: auto;
}
.mat-pseudo-checkbox-minimal.mat-pseudo-checkbox-indeterminate::after {
  top: 8px;
  width: 16px;
}

.mat-pseudo-checkbox-full.mat-pseudo-checkbox-checked::after {
  width: 10px;
  height: 4px;
  transform-origin: center;
  top: -2.8284271247px;
  left: 0;
  bottom: 0;
  right: 0;
  margin: auto;
}
.mat-pseudo-checkbox-full.mat-pseudo-checkbox-indeterminate::after {
  top: 6px;
  width: 12px;
}
`],encapsulation:2,changeDetection:0})}return t})();var JA=["button"],eR=["*"];function tR(t,n){if(t&1&&(f(0,"div",2),L(1,"mat-pseudo-checkbox",6),p()),t&2){let e=b();h(),E("disabled",e.disabled)}}var ID=new y("MAT_BUTTON_TOGGLE_DEFAULT_OPTIONS",{providedIn:"root",factory:()=>({hideSingleSelectionIndicator:!1,hideMultipleSelectionIndicator:!1,disabledInteractive:!1})}),SD=new y("MatButtonToggleGroup"),nR={provide:Zr,useExisting:Ct(()=>Gs),multi:!0},su=class{source;value;constructor(n,e){this.source=n,this.value=e}},Gs=(()=>{class t{_changeDetector=c(be);_dir=c(ze,{optional:!0});_multiple=!1;_disabled=!1;_disabledInteractive=!1;_selectionModel;_rawValue;_controlValueAccessorChangeFn=()=>{};_onTouched=()=>{};_buttonToggles;appearance;get name(){return this._name}set name(e){this._name=e,this._markButtonsForCheck()}_name=c(De).getId("mat-button-toggle-group-");vertical=!1;get value(){let e=this._selectionModel?this._selectionModel.selected:[];return this.multiple?e.map(i=>i.value):e[0]?e[0].value:void 0}set value(e){this._setSelectionByValue(e),this.valueChange.emit(this.value)}valueChange=new A;get selected(){let e=this._selectionModel?this._selectionModel.selected:[];return this.multiple?e:e[0]||null}get multiple(){return this._multiple}set multiple(e){this._multiple=e,this._markButtonsForCheck()}get disabled(){return this._disabled}set disabled(e){this._disabled=e,this._markButtonsForCheck()}get disabledInteractive(){return this._disabledInteractive}set disabledInteractive(e){this._disabledInteractive=e,this._markButtonsForCheck()}get dir(){return this._dir&&this._dir.value==="rtl"?"rtl":"ltr"}change=new A;get hideSingleSelectionIndicator(){return this._hideSingleSelectionIndicator}set hideSingleSelectionIndicator(e){this._hideSingleSelectionIndicator=e,this._markButtonsForCheck()}_hideSingleSelectionIndicator;get hideMultipleSelectionIndicator(){return this._hideMultipleSelectionIndicator}set hideMultipleSelectionIndicator(e){this._hideMultipleSelectionIndicator=e,this._markButtonsForCheck()}_hideMultipleSelectionIndicator;constructor(){let e=c(ID,{optional:!0});this.appearance=e&&e.appearance?e.appearance:"standard",this._hideSingleSelectionIndicator=e?.hideSingleSelectionIndicator??!1,this._hideMultipleSelectionIndicator=e?.hideMultipleSelectionIndicator??!1}ngOnInit(){this._selectionModel=new Xr(this.multiple,void 0,!1)}ngAfterContentInit(){this._selectionModel.select(...this._buttonToggles.filter(e=>e.checked)),this.multiple||this._initializeTabIndex()}writeValue(e){this.value=e,this._changeDetector.markForCheck()}registerOnChange(e){this._controlValueAccessorChangeFn=e}registerOnTouched(e){this._onTouched=e}setDisabledState(e){this.disabled=e}_keydown(e){if(this.multiple||this.disabled||We(e))return;let r=e.target.id,o=this._buttonToggles.toArray().findIndex(s=>s.buttonId===r),a=null;switch(e.keyCode){case 32:case 13:a=this._buttonToggles.get(o)||null;break;case 38:a=this._getNextButton(o,-1);break;case 37:a=this._getNextButton(o,this.dir==="ltr"?-1:1);break;case 40:a=this._getNextButton(o,1);break;case 39:a=this._getNextButton(o,this.dir==="ltr"?1:-1);break;default:return}a&&(e.preventDefault(),a._onButtonClick(),a.focus())}_emitChangeEvent(e){let i=new su(e,this.value);this._rawValue=i.value,this._controlValueAccessorChangeFn(i.value),this.change.emit(i)}_syncButtonToggle(e,i,r=!1,o=!1){!this.multiple&&this.selected&&!e.checked&&(this.selected.checked=!1),this._selectionModel?i?this._selectionModel.select(e):this._selectionModel.deselect(e):o=!0,o?Promise.resolve().then(()=>this._updateModelValue(e,r)):this._updateModelValue(e,r)}_isSelected(e){return this._selectionModel&&this._selectionModel.isSelected(e)}_isPrechecked(e){return typeof this._rawValue>"u"?!1:this.multiple&&Array.isArray(this._rawValue)?this._rawValue.some(i=>e.value!=null&&i===e.value):e.value===this._rawValue}_initializeTabIndex(){if(this._buttonToggles.forEach(e=>{e.tabIndex=-1}),this.selected)this.selected.tabIndex=0;else for(let e=0;e<this._buttonToggles.length;e++){let i=this._buttonToggles.get(e);if(!i.disabled){i.tabIndex=0;break}}}_getNextButton(e,i){let r=this._buttonToggles;for(let o=1;o<=r.length;o++){let a=(e+i*o+r.length)%r.length,s=r.get(a);if(s&&!s.disabled)return s}return null}_setSelectionByValue(e){if(this._rawValue=e,!this._buttonToggles)return;let i=this._buttonToggles.toArray();if(this.multiple&&e?(Array.isArray(e),this._clearSelection(),e.forEach(r=>this._selectValue(r,i))):(this._clearSelection(),this._selectValue(e,i)),!this.multiple&&i.every(r=>r.tabIndex===-1)){for(let r of i)if(!r.disabled){r.tabIndex=0;break}}}_clearSelection(){this._selectionModel.clear(),this._buttonToggles.forEach(e=>{e.checked=!1,this.multiple||(e.tabIndex=-1)})}_selectValue(e,i){for(let r of i)if(r.value===e){r.checked=!0,this._selectionModel.select(r),this.multiple||(r.tabIndex=0);break}}_updateModelValue(e,i){i&&this._emitChangeEvent(e),this.valueChange.emit(this.value)}_markButtonsForCheck(){this._buttonToggles?.forEach(e=>e._markForCheck())}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["mat-button-toggle-group"]],contentQueries:function(i,r,o){if(i&1&&nn(o,sa,5),i&2){let a;q(a=Z())&&(r._buttonToggles=a)}},hostAttrs:[1,"mat-button-toggle-group"],hostVars:6,hostBindings:function(i,r){i&1&&w("keydown",function(a){return r._keydown(a)}),i&2&&(N("role",r.multiple?"group":"radiogroup")("aria-disabled",r.disabled),R("mat-button-toggle-vertical",r.vertical)("mat-button-toggle-group-appearance-standard",r.appearance==="standard"))},inputs:{appearance:"appearance",name:"name",vertical:[2,"vertical","vertical",U],value:"value",multiple:[2,"multiple","multiple",U],disabled:[2,"disabled","disabled",U],disabledInteractive:[2,"disabledInteractive","disabledInteractive",U],hideSingleSelectionIndicator:[2,"hideSingleSelectionIndicator","hideSingleSelectionIndicator",U],hideMultipleSelectionIndicator:[2,"hideMultipleSelectionIndicator","hideMultipleSelectionIndicator",U]},outputs:{valueChange:"valueChange",change:"change"},exportAs:["matButtonToggleGroup"],features:[Ie([nR,{provide:SD,useExisting:t}])]})}return t})(),sa=(()=>{class t{_changeDetectorRef=c(be);_elementRef=c(P);_focusMonitor=c(qt);_idGenerator=c(De);_animationDisabled=Ee();_checked=!1;ariaLabel;ariaLabelledby=null;_buttonElement;buttonToggleGroup;get buttonId(){return`${this.id}-button`}id;name;value;get tabIndex(){return this._tabIndex()}set tabIndex(e){this._tabIndex.set(e)}_tabIndex;disableRipple=!1;get appearance(){return this.buttonToggleGroup?this.buttonToggleGroup.appearance:this._appearance}set appearance(e){this._appearance=e}_appearance;get checked(){return this.buttonToggleGroup?this.buttonToggleGroup._isSelected(this):this._checked}set checked(e){e!==this._checked&&(this._checked=e,this.buttonToggleGroup&&this.buttonToggleGroup._syncButtonToggle(this,this._checked),this._changeDetectorRef.markForCheck())}get disabled(){return this._disabled||this.buttonToggleGroup&&this.buttonToggleGroup.disabled}set disabled(e){this._disabled=e}_disabled=!1;get disabledInteractive(){return this._disabledInteractive||this.buttonToggleGroup!==null&&this.buttonToggleGroup.disabledInteractive}set disabledInteractive(e){this._disabledInteractive=e}_disabledInteractive;change=new A;constructor(){c(Ne).load(un);let e=c(SD,{optional:!0}),i=c(new on("tabindex"),{optional:!0})||"",r=c(ID,{optional:!0});this._tabIndex=C(parseInt(i)||0),this.buttonToggleGroup=e,this._appearance=r&&r.appearance?r.appearance:"standard",this._disabledInteractive=r?.disabledInteractive??!1}ngOnInit(){let e=this.buttonToggleGroup;this.id=this.id||this._idGenerator.getId("mat-button-toggle-"),e&&(e._isPrechecked(this)?this.checked=!0:e._isSelected(this)!==this._checked&&e._syncButtonToggle(this,this._checked))}ngAfterViewInit(){this._animationDisabled||this._elementRef.nativeElement.classList.add("mat-button-toggle-animations-enabled"),this._focusMonitor.monitor(this._elementRef,!0)}ngOnDestroy(){let e=this.buttonToggleGroup;this._focusMonitor.stopMonitoring(this._elementRef),e&&e._isSelected(this)&&e._syncButtonToggle(this,!1,!1,!0)}focus(e){this._buttonElement.nativeElement.focus(e)}_onButtonClick(){if(this.disabled)return;let e=this.isSingleSelector()?!0:!this._checked;if(e!==this._checked&&(this._checked=e,this.buttonToggleGroup&&(this.buttonToggleGroup._syncButtonToggle(this,this._checked,!0),this.buttonToggleGroup._onTouched())),this.isSingleSelector()){let i=this.buttonToggleGroup._buttonToggles.find(r=>r.tabIndex===0);i&&(i.tabIndex=-1),this.tabIndex=0}this.change.emit(new su(this,this.value))}_markForCheck(){this._changeDetectorRef.markForCheck()}_getButtonName(){return this.isSingleSelector()?this.buttonToggleGroup.name:this.name||null}isSingleSelector(){return this.buttonToggleGroup&&!this.buttonToggleGroup.multiple}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-button-toggle"]],viewQuery:function(i,r){if(i&1&&_e(JA,5),i&2){let o;q(o=Z())&&(r._buttonElement=o.first)}},hostAttrs:["role","presentation",1,"mat-button-toggle"],hostVars:14,hostBindings:function(i,r){i&1&&w("focus",function(){return r.focus()}),i&2&&(N("aria-label",null)("aria-labelledby",null)("id",r.id)("name",null),R("mat-button-toggle-standalone",!r.buttonToggleGroup)("mat-button-toggle-checked",r.checked)("mat-button-toggle-disabled",r.disabled)("mat-button-toggle-disabled-interactive",r.disabledInteractive)("mat-button-toggle-appearance-standard",r.appearance==="standard"))},inputs:{ariaLabel:[0,"aria-label","ariaLabel"],ariaLabelledby:[0,"aria-labelledby","ariaLabelledby"],id:"id",name:"name",value:"value",tabIndex:"tabIndex",disableRipple:[2,"disableRipple","disableRipple",U],appearance:"appearance",checked:[2,"checked","checked",U],disabled:[2,"disabled","disabled",U],disabledInteractive:[2,"disabledInteractive","disabledInteractive",U]},outputs:{change:"change"},exportAs:["matButtonToggle"],ngContentSelectors:eR,decls:7,vars:13,consts:[["button",""],["type","button",1,"mat-button-toggle-button","mat-focus-indicator",3,"click","id","disabled"],[1,"mat-button-toggle-checkbox-wrapper"],[1,"mat-button-toggle-label-content"],[1,"mat-button-toggle-focus-overlay"],["matRipple","",1,"mat-button-toggle-ripple",3,"matRippleTrigger","matRippleDisabled"],["state","checked","aria-hidden","true","appearance","minimal",3,"disabled"]],template:function(i,r){if(i&1&&(Ae(),f(0,"button",1,0),w("click",function(){return r._onButtonClick()}),k(2,tR,2,1,"div",2),f(3,"span",3),oe(4),p()(),L(5,"span",4)(6,"span",5)),i&2){let o=Mt(1);E("id",r.buttonId)("disabled",r.disabled&&!r.disabledInteractive||null),N("role",r.isSingleSelector()?"radio":"button")("tabindex",r.disabled&&!r.disabledInteractive?-1:r.tabIndex)("aria-pressed",r.isSingleSelector()?null:r.checked)("aria-checked",r.isSingleSelector()?r.checked:null)("name",r._getButtonName())("aria-label",r.ariaLabel)("aria-labelledby",r.ariaLabelledby)("aria-disabled",r.disabled&&r.disabledInteractive?"true":null),h(2),T(r.buttonToggleGroup&&(!r.buttonToggleGroup.multiple&&!r.buttonToggleGroup.hideSingleSelectionIndicator||r.buttonToggleGroup.multiple&&!r.buttonToggleGroup.hideMultipleSelectionIndicator)?2:-1),h(4),E("matRippleTrigger",o)("matRippleDisabled",r.disableRipple||r.disabled)}},dependencies:[Qi,au],styles:[`.mat-button-toggle-standalone,
.mat-button-toggle-group {
  position: relative;
  display: inline-flex;
  flex-direction: row;
  white-space: nowrap;
  overflow: hidden;
  -webkit-tap-highlight-color: transparent;
  border-radius: var(--mat-button-toggle-legacy-shape);
  transform: translateZ(0);
}
.mat-button-toggle-standalone:not([class*=mat-elevation-z]),
.mat-button-toggle-group:not([class*=mat-elevation-z]) {
  box-shadow: 0px 3px 1px -2px rgba(0, 0, 0, 0.2), 0px 2px 2px 0px rgba(0, 0, 0, 0.14), 0px 1px 5px 0px rgba(0, 0, 0, 0.12);
}
@media (forced-colors: active) {
  .mat-button-toggle-standalone,
  .mat-button-toggle-group {
    outline: solid 1px;
  }
}

.mat-button-toggle-standalone.mat-button-toggle-appearance-standard,
.mat-button-toggle-group-appearance-standard {
  border-radius: var(--mat-button-toggle-shape, var(--mat-sys-corner-extra-large));
  border: solid 1px var(--mat-button-toggle-divider-color, var(--mat-sys-outline));
}
.mat-button-toggle-standalone.mat-button-toggle-appearance-standard .mat-pseudo-checkbox,
.mat-button-toggle-group-appearance-standard .mat-pseudo-checkbox {
  --mat-pseudo-checkbox-minimal-selected-checkmark-color: var(--mat-button-toggle-selected-state-text-color, var(--mat-sys-on-secondary-container));
}
.mat-button-toggle-standalone.mat-button-toggle-appearance-standard:not([class*=mat-elevation-z]),
.mat-button-toggle-group-appearance-standard:not([class*=mat-elevation-z]) {
  box-shadow: none;
}
@media (forced-colors: active) {
  .mat-button-toggle-standalone.mat-button-toggle-appearance-standard,
  .mat-button-toggle-group-appearance-standard {
    outline: 0;
  }
}

.mat-button-toggle-vertical {
  flex-direction: column;
}
.mat-button-toggle-vertical .mat-button-toggle-label-content {
  display: block;
}

.mat-button-toggle {
  white-space: nowrap;
  position: relative;
  color: var(--mat-button-toggle-legacy-text-color);
  font-family: var(--mat-button-toggle-legacy-label-text-font);
  font-size: var(--mat-button-toggle-legacy-label-text-size);
  line-height: var(--mat-button-toggle-legacy-label-text-line-height);
  font-weight: var(--mat-button-toggle-legacy-label-text-weight);
  letter-spacing: var(--mat-button-toggle-legacy-label-text-tracking);
  --mat-pseudo-checkbox-minimal-selected-checkmark-color: var(--mat-button-toggle-legacy-selected-state-text-color);
}
.mat-button-toggle.cdk-keyboard-focused .mat-button-toggle-focus-overlay {
  opacity: var(--mat-button-toggle-legacy-focus-state-layer-opacity);
}
.mat-button-toggle .mat-icon svg {
  vertical-align: top;
}

.mat-button-toggle-checkbox-wrapper {
  display: inline-block;
  justify-content: flex-start;
  align-items: center;
  width: 0;
  height: 18px;
  line-height: 18px;
  overflow: hidden;
  box-sizing: border-box;
  position: absolute;
  top: 50%;
  left: 16px;
  transform: translate3d(0, -50%, 0);
}
[dir=rtl] .mat-button-toggle-checkbox-wrapper {
  left: auto;
  right: 16px;
}
.mat-button-toggle-appearance-standard .mat-button-toggle-checkbox-wrapper {
  left: 12px;
}
[dir=rtl] .mat-button-toggle-appearance-standard .mat-button-toggle-checkbox-wrapper {
  left: auto;
  right: 12px;
}
.mat-button-toggle-checked .mat-button-toggle-checkbox-wrapper {
  width: 18px;
}
.mat-button-toggle-animations-enabled .mat-button-toggle-checkbox-wrapper {
  transition: width 150ms 45ms cubic-bezier(0.4, 0, 0.2, 1);
}
.mat-button-toggle-vertical .mat-button-toggle-checkbox-wrapper {
  transition: none;
}

.mat-button-toggle-checked {
  color: var(--mat-button-toggle-legacy-selected-state-text-color);
  background-color: var(--mat-button-toggle-legacy-selected-state-background-color);
}

.mat-button-toggle-disabled {
  pointer-events: none;
  color: var(--mat-button-toggle-legacy-disabled-state-text-color);
  background-color: var(--mat-button-toggle-legacy-disabled-state-background-color);
  --mat-pseudo-checkbox-minimal-disabled-selected-checkmark-color: var(--mat-button-toggle-legacy-disabled-state-text-color);
}
.mat-button-toggle-disabled.mat-button-toggle-checked {
  background-color: var(--mat-button-toggle-legacy-disabled-selected-state-background-color);
}

.mat-button-toggle-disabled-interactive {
  pointer-events: auto;
}

.mat-button-toggle-appearance-standard {
  color: var(--mat-button-toggle-text-color, var(--mat-sys-on-surface));
  background-color: var(--mat-button-toggle-background-color, transparent);
  font-family: var(--mat-button-toggle-label-text-font, var(--mat-sys-label-large-font));
  font-size: var(--mat-button-toggle-label-text-size, var(--mat-sys-label-large-size));
  line-height: var(--mat-button-toggle-label-text-line-height, var(--mat-sys-label-large-line-height));
  font-weight: var(--mat-button-toggle-label-text-weight, var(--mat-sys-label-large-weight));
  letter-spacing: var(--mat-button-toggle-label-text-tracking, var(--mat-sys-label-large-tracking));
}
.mat-button-toggle-group-appearance-standard .mat-button-toggle-appearance-standard + .mat-button-toggle-appearance-standard {
  border-left: solid 1px var(--mat-button-toggle-divider-color, var(--mat-sys-outline));
}
[dir=rtl] .mat-button-toggle-group-appearance-standard .mat-button-toggle-appearance-standard + .mat-button-toggle-appearance-standard {
  border-left: none;
  border-right: solid 1px var(--mat-button-toggle-divider-color, var(--mat-sys-outline));
}
.mat-button-toggle-group-appearance-standard.mat-button-toggle-vertical .mat-button-toggle-appearance-standard + .mat-button-toggle-appearance-standard {
  border-left: none;
  border-right: none;
  border-top: solid 1px var(--mat-button-toggle-divider-color, var(--mat-sys-outline));
}
.mat-button-toggle-appearance-standard.mat-button-toggle-checked {
  color: var(--mat-button-toggle-selected-state-text-color, var(--mat-sys-on-secondary-container));
  background-color: var(--mat-button-toggle-selected-state-background-color, var(--mat-sys-secondary-container));
}
.mat-button-toggle-appearance-standard.mat-button-toggle-disabled {
  color: var(--mat-button-toggle-disabled-state-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
  background-color: var(--mat-button-toggle-disabled-state-background-color, transparent);
}
.mat-button-toggle-appearance-standard.mat-button-toggle-disabled .mat-pseudo-checkbox {
  --mat-pseudo-checkbox-minimal-disabled-selected-checkmark-color: var(--mat-button-toggle-disabled-selected-state-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-button-toggle-appearance-standard.mat-button-toggle-disabled.mat-button-toggle-checked {
  color: var(--mat-button-toggle-disabled-selected-state-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
  background-color: var(--mat-button-toggle-disabled-selected-state-background-color, color-mix(in srgb, var(--mat-sys-on-surface) 12%, transparent));
}
.mat-button-toggle-appearance-standard .mat-button-toggle-focus-overlay {
  background-color: var(--mat-button-toggle-state-layer-color, var(--mat-sys-on-surface));
}
.mat-button-toggle-appearance-standard:hover .mat-button-toggle-focus-overlay {
  opacity: var(--mat-button-toggle-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
}
.mat-button-toggle-appearance-standard.cdk-keyboard-focused .mat-button-toggle-focus-overlay {
  opacity: var(--mat-button-toggle-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
}
@media (hover: none) {
  .mat-button-toggle-appearance-standard:hover .mat-button-toggle-focus-overlay {
    display: none;
  }
}

.mat-button-toggle-label-content {
  -webkit-user-select: none;
  user-select: none;
  display: inline-block;
  padding: 0 16px;
  line-height: var(--mat-button-toggle-legacy-height);
  position: relative;
}
.mat-button-toggle-appearance-standard .mat-button-toggle-label-content {
  padding: 0 12px;
  line-height: var(--mat-button-toggle-height, 40px);
}

.mat-button-toggle-label-content > * {
  vertical-align: middle;
}

.mat-button-toggle-focus-overlay {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  border-radius: inherit;
  pointer-events: none;
  opacity: 0;
  background-color: var(--mat-button-toggle-legacy-state-layer-color);
}

@media (forced-colors: active) {
  .mat-button-toggle-checked .mat-button-toggle-focus-overlay {
    border-bottom: solid 500px;
    opacity: 0.5;
    height: 0;
  }
  .mat-button-toggle-checked:hover .mat-button-toggle-focus-overlay {
    opacity: 0.6;
  }
  .mat-button-toggle-checked.mat-button-toggle-appearance-standard .mat-button-toggle-focus-overlay {
    border-bottom: solid 500px;
  }
}
.mat-button-toggle .mat-button-toggle-ripple {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  pointer-events: none;
}

.mat-button-toggle-button {
  border: 0;
  background: none;
  color: inherit;
  padding: 0;
  margin: 0;
  font: inherit;
  outline: none;
  width: 100%;
  cursor: pointer;
}
.mat-button-toggle-animations-enabled .mat-button-toggle-button {
  transition: padding 150ms 45ms cubic-bezier(0.4, 0, 0.2, 1);
}
.mat-button-toggle-vertical .mat-button-toggle-button {
  transition: none;
}
.mat-button-toggle-disabled .mat-button-toggle-button {
  cursor: default;
}
.mat-button-toggle-button::-moz-focus-inner {
  border: 0;
}
.mat-button-toggle-checked .mat-button-toggle-button:has(.mat-button-toggle-checkbox-wrapper) {
  padding-left: 30px;
}
[dir=rtl] .mat-button-toggle-checked .mat-button-toggle-button:has(.mat-button-toggle-checkbox-wrapper) {
  padding-left: 0;
  padding-right: 30px;
}

.mat-button-toggle-standalone.mat-button-toggle-appearance-standard {
  --mat-focus-indicator-border-radius: var(--mat-button-toggle-shape, var(--mat-sys-corner-extra-large));
}

.mat-button-toggle-group-appearance-standard:not(.mat-button-toggle-vertical) .mat-button-toggle:last-of-type .mat-button-toggle-button::before {
  border-top-right-radius: var(--mat-button-toggle-shape, var(--mat-sys-corner-extra-large));
  border-bottom-right-radius: var(--mat-button-toggle-shape, var(--mat-sys-corner-extra-large));
}
.mat-button-toggle-group-appearance-standard:not(.mat-button-toggle-vertical) .mat-button-toggle:first-of-type .mat-button-toggle-button::before {
  border-top-left-radius: var(--mat-button-toggle-shape, var(--mat-sys-corner-extra-large));
  border-bottom-left-radius: var(--mat-button-toggle-shape, var(--mat-sys-corner-extra-large));
}

.mat-button-toggle-group-appearance-standard.mat-button-toggle-vertical .mat-button-toggle:last-of-type .mat-button-toggle-button::before {
  border-bottom-right-radius: var(--mat-button-toggle-shape, var(--mat-sys-corner-extra-large));
  border-bottom-left-radius: var(--mat-button-toggle-shape, var(--mat-sys-corner-extra-large));
}
.mat-button-toggle-group-appearance-standard.mat-button-toggle-vertical .mat-button-toggle:first-of-type .mat-button-toggle-button::before {
  border-top-right-radius: var(--mat-button-toggle-shape, var(--mat-sys-corner-extra-large));
  border-top-left-radius: var(--mat-button-toggle-shape, var(--mat-sys-corner-extra-large));
}
`],encapsulation:2,changeDetection:0})}return t})(),lu=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[Xi,sa,he]})}return t})();var iR=["mat-internal-form-field",""],rR=["*"],TD=(()=>{class t{labelPosition="after";static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["div","mat-internal-form-field",""]],hostAttrs:[1,"mdc-form-field","mat-internal-form-field"],hostVars:2,hostBindings:function(i,r){i&2&&R("mdc-form-field--align-end",r.labelPosition==="before")},inputs:{labelPosition:"labelPosition"},attrs:iR,ngContentSelectors:rR,decls:1,vars:0,template:function(i,r){i&1&&(Ae(),oe(0))},styles:[`.mat-internal-form-field {
  -moz-osx-font-smoothing: grayscale;
  -webkit-font-smoothing: antialiased;
  display: inline-flex;
  align-items: center;
  vertical-align: middle;
}
.mat-internal-form-field > label {
  margin-left: 0;
  margin-right: auto;
  padding-left: 4px;
  padding-right: 0;
  order: 0;
}
[dir=rtl] .mat-internal-form-field > label {
  margin-left: auto;
  margin-right: 0;
  padding-left: 0;
  padding-right: 4px;
}

.mdc-form-field--align-end > label {
  margin-left: auto;
  margin-right: 0;
  padding-left: 0;
  padding-right: 4px;
  order: -1;
}
[dir=rtl] .mdc-form-field--align-end .mdc-form-field--align-end label {
  margin-left: 0;
  margin-right: auto;
  padding-left: 4px;
  padding-right: 0;
}
`],encapsulation:2,changeDetection:0})}return t})();var oR=["input"],aR=["label"],sR=["*"],rg={color:"accent",clickAction:"check-indeterminate",disabledInteractive:!1},lR=new y("mat-checkbox-default-options",{providedIn:"root",factory:()=>rg}),St=(function(t){return t[t.Init=0]="Init",t[t.Checked=1]="Checked",t[t.Unchecked=2]="Unchecked",t[t.Indeterminate=3]="Indeterminate",t})(St||{}),og=class{source;checked},ag=(()=>{class t{_elementRef=c(P);_changeDetectorRef=c(be);_ngZone=c(j);_animationsDisabled=Ee();_options=c(lR,{optional:!0});focus(){this._inputElement.nativeElement.focus()}_createChangeEvent(e){let i=new og;return i.source=this,i.checked=e,i}_getAnimationTargetElement(){return this._inputElement?.nativeElement}_animationClasses={uncheckedToChecked:"mdc-checkbox--anim-unchecked-checked",uncheckedToIndeterminate:"mdc-checkbox--anim-unchecked-indeterminate",checkedToUnchecked:"mdc-checkbox--anim-checked-unchecked",checkedToIndeterminate:"mdc-checkbox--anim-checked-indeterminate",indeterminateToChecked:"mdc-checkbox--anim-indeterminate-checked",indeterminateToUnchecked:"mdc-checkbox--anim-indeterminate-unchecked"};ariaLabel="";ariaLabelledby=null;ariaDescribedby;ariaExpanded;ariaControls;ariaOwns;_uniqueId;id;get inputId(){return`${this.id||this._uniqueId}-input`}required=!1;labelPosition="after";name=null;change=new A;indeterminateChange=new A;value;disableRipple=!1;_inputElement;_labelElement;tabIndex;color;disabledInteractive;_onTouched=()=>{};_currentAnimationClass="";_currentCheckState=St.Init;_controlValueAccessorChangeFn=()=>{};_validatorChangeFn=()=>{};constructor(){c(Ne).load(un);let e=c(new on("tabindex"),{optional:!0});this._options=this._options||rg,this.color=this._options.color||rg.color,this.tabIndex=e==null?0:parseInt(e)||0,this.id=this._uniqueId=c(De).getId("mat-mdc-checkbox-"),this.disabledInteractive=this._options?.disabledInteractive??!1}ngOnChanges(e){e.required&&this._validatorChangeFn()}ngAfterViewInit(){this._syncIndeterminate(this.indeterminate)}get checked(){return this._checked}set checked(e){e!=this.checked&&(this._checked=e,this._changeDetectorRef.markForCheck())}_checked=!1;get disabled(){return this._disabled}set disabled(e){e!==this.disabled&&(this._disabled=e,this._changeDetectorRef.markForCheck())}_disabled=!1;get indeterminate(){return this._indeterminate()}set indeterminate(e){let i=e!=this._indeterminate();this._indeterminate.set(e),i&&(e?this._transitionCheckState(St.Indeterminate):this._transitionCheckState(this.checked?St.Checked:St.Unchecked),this.indeterminateChange.emit(e)),this._syncIndeterminate(e)}_indeterminate=C(!1);_isRippleDisabled(){return this.disableRipple||this.disabled}_onLabelTextChange(){this._changeDetectorRef.detectChanges()}writeValue(e){this.checked=!!e}registerOnChange(e){this._controlValueAccessorChangeFn=e}registerOnTouched(e){this._onTouched=e}setDisabledState(e){this.disabled=e}validate(e){return this.required&&e.value!==!0?{required:!0}:null}registerOnValidatorChange(e){this._validatorChangeFn=e}_transitionCheckState(e){let i=this._currentCheckState,r=this._getAnimationTargetElement();if(!(i===e||!r)&&(this._currentAnimationClass&&r.classList.remove(this._currentAnimationClass),this._currentAnimationClass=this._getAnimationClassForCheckStateTransition(i,e),this._currentCheckState=e,this._currentAnimationClass.length>0)){r.classList.add(this._currentAnimationClass);let o=this._currentAnimationClass;this._ngZone.runOutsideAngular(()=>{setTimeout(()=>{r.classList.remove(o)},1e3)})}}_emitChangeEvent(){this._controlValueAccessorChangeFn(this.checked),this.change.emit(this._createChangeEvent(this.checked)),this._inputElement&&(this._inputElement.nativeElement.checked=this.checked)}toggle(){this.checked=!this.checked,this._controlValueAccessorChangeFn(this.checked)}_handleInputClick(){let e=this._options?.clickAction;!this.disabled&&e!=="noop"?(this.indeterminate&&e!=="check"&&Promise.resolve().then(()=>{this._indeterminate.set(!1),this.indeterminateChange.emit(!1)}),this._checked=!this._checked,this._transitionCheckState(this._checked?St.Checked:St.Unchecked),this._emitChangeEvent()):(this.disabled&&this.disabledInteractive||!this.disabled&&e==="noop")&&(this._inputElement.nativeElement.checked=this.checked,this._inputElement.nativeElement.indeterminate=this.indeterminate)}_onInteractionEvent(e){e.stopPropagation()}_onBlur(){Promise.resolve().then(()=>{this._onTouched(),this._changeDetectorRef.markForCheck()})}_getAnimationClassForCheckStateTransition(e,i){if(this._animationsDisabled)return"";switch(e){case St.Init:if(i===St.Checked)return this._animationClasses.uncheckedToChecked;if(i==St.Indeterminate)return this._checked?this._animationClasses.checkedToIndeterminate:this._animationClasses.uncheckedToIndeterminate;break;case St.Unchecked:return i===St.Checked?this._animationClasses.uncheckedToChecked:this._animationClasses.uncheckedToIndeterminate;case St.Checked:return i===St.Unchecked?this._animationClasses.checkedToUnchecked:this._animationClasses.checkedToIndeterminate;case St.Indeterminate:return i===St.Checked?this._animationClasses.indeterminateToChecked:this._animationClasses.indeterminateToUnchecked}return""}_syncIndeterminate(e){let i=this._inputElement;i&&(i.nativeElement.indeterminate=e)}_onInputClick(){this._handleInputClick()}_onTouchTargetClick(){this._handleInputClick(),this.disabled||this._inputElement.nativeElement.focus()}_preventBubblingFromLabel(e){e.target&&this._labelElement.nativeElement.contains(e.target)&&e.stopPropagation()}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-checkbox"]],viewQuery:function(i,r){if(i&1&&_e(oR,5)(aR,5),i&2){let o;q(o=Z())&&(r._inputElement=o.first),q(o=Z())&&(r._labelElement=o.first)}},hostAttrs:[1,"mat-mdc-checkbox"],hostVars:16,hostBindings:function(i,r){i&2&&(Ze("id",r.id),N("tabindex",null)("aria-label",null)("aria-labelledby",null),st(r.color?"mat-"+r.color:"mat-accent"),R("_mat-animation-noopable",r._animationsDisabled)("mdc-checkbox--disabled",r.disabled)("mat-mdc-checkbox-disabled",r.disabled)("mat-mdc-checkbox-checked",r.checked)("mat-mdc-checkbox-disabled-interactive",r.disabledInteractive))},inputs:{ariaLabel:[0,"aria-label","ariaLabel"],ariaLabelledby:[0,"aria-labelledby","ariaLabelledby"],ariaDescribedby:[0,"aria-describedby","ariaDescribedby"],ariaExpanded:[2,"aria-expanded","ariaExpanded",U],ariaControls:[0,"aria-controls","ariaControls"],ariaOwns:[0,"aria-owns","ariaOwns"],id:"id",required:[2,"required","required",U],labelPosition:"labelPosition",name:"name",value:"value",disableRipple:[2,"disableRipple","disableRipple",U],tabIndex:[2,"tabIndex","tabIndex",e=>e==null?void 0:Mn(e)],color:"color",disabledInteractive:[2,"disabledInteractive","disabledInteractive",U],checked:[2,"checked","checked",U],disabled:[2,"disabled","disabled",U],indeterminate:[2,"indeterminate","indeterminate",U]},outputs:{change:"change",indeterminateChange:"indeterminateChange"},exportAs:["matCheckbox"],features:[Ie([{provide:Zr,useExisting:Ct(()=>t),multi:!0},{provide:oa,useExisting:t,multi:!0}]),je],ngContentSelectors:sR,decls:15,vars:23,consts:[["checkbox",""],["input",""],["label",""],["mat-internal-form-field","",3,"click","labelPosition"],[1,"mdc-checkbox"],["aria-hidden","true",1,"mat-mdc-checkbox-touch-target",3,"click"],["type","checkbox",1,"mdc-checkbox__native-control",3,"blur","click","change","checked","indeterminate","disabled","id","required","tabIndex"],["aria-hidden","true",1,"mdc-checkbox__ripple"],["aria-hidden","true",1,"mdc-checkbox__background"],["focusable","false","viewBox","0 0 24 24",1,"mdc-checkbox__checkmark"],["fill","none","d","M1.73,12.91 8.1,19.28 22.79,4.59",1,"mdc-checkbox__checkmark-path"],[1,"mdc-checkbox__mixedmark"],["mat-ripple","","aria-hidden","true",1,"mat-mdc-checkbox-ripple","mat-focus-indicator",3,"matRippleTrigger","matRippleDisabled","matRippleCentered"],[1,"mdc-label",3,"for"]],template:function(i,r){if(i&1&&(Ae(),f(0,"div",3),w("click",function(a){return r._preventBubblingFromLabel(a)}),f(1,"div",4,0)(3,"div",5),w("click",function(){return r._onTouchTargetClick()}),p(),f(4,"input",6,1),w("blur",function(){return r._onBlur()})("click",function(){return r._onInputClick()})("change",function(a){return r._onInteractionEvent(a)}),p(),L(6,"div",7),f(7,"div",8),Dt(),f(8,"svg",9),L(9,"path",10),p(),ii(),L(10,"div",11),p(),L(11,"div",12),p(),f(12,"label",13,2),oe(14),p()()),i&2){let o=Mt(2);E("labelPosition",r.labelPosition),h(4),R("mdc-checkbox--selected",r.checked),E("checked",r.checked)("indeterminate",r.indeterminate)("disabled",r.disabled&&!r.disabledInteractive)("id",r.inputId)("required",r.required)("tabIndex",r.disabled&&!r.disabledInteractive?-1:r.tabIndex),N("aria-label",r.ariaLabel||null)("aria-labelledby",r.ariaLabelledby)("aria-describedby",r.ariaDescribedby)("aria-checked",r.indeterminate?"mixed":null)("aria-controls",r.ariaControls)("aria-disabled",r.disabled&&r.disabledInteractive?!0:null)("aria-expanded",r.ariaExpanded)("aria-owns",r.ariaOwns)("name",r.name)("value",r.value),h(7),E("matRippleTrigger",o)("matRippleDisabled",r.disableRipple||r.disabled)("matRippleCentered",!0),h(),E("for",r.inputId)}},dependencies:[Qi,TD],styles:[`.mdc-checkbox {
  display: inline-block;
  position: relative;
  flex: 0 0 18px;
  box-sizing: content-box;
  width: 18px;
  height: 18px;
  line-height: 0;
  white-space: nowrap;
  cursor: pointer;
  vertical-align: bottom;
  padding: calc((var(--mat-checkbox-state-layer-size, 40px) - 18px) / 2);
  margin: calc((var(--mat-checkbox-state-layer-size, 40px) - var(--mat-checkbox-state-layer-size, 40px)) / 2);
}
.mdc-checkbox:hover > .mdc-checkbox__ripple {
  opacity: var(--mat-checkbox-unselected-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
  background-color: var(--mat-checkbox-unselected-hover-state-layer-color, var(--mat-sys-on-surface));
}
.mdc-checkbox:hover > .mat-mdc-checkbox-ripple > .mat-ripple-element {
  background-color: var(--mat-checkbox-unselected-hover-state-layer-color, var(--mat-sys-on-surface));
}
.mdc-checkbox .mdc-checkbox__native-control:focus + .mdc-checkbox__ripple {
  opacity: var(--mat-checkbox-unselected-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
  background-color: var(--mat-checkbox-unselected-focus-state-layer-color, var(--mat-sys-on-surface));
}
.mdc-checkbox .mdc-checkbox__native-control:focus ~ .mat-mdc-checkbox-ripple .mat-ripple-element {
  background-color: var(--mat-checkbox-unselected-focus-state-layer-color, var(--mat-sys-on-surface));
}
.mdc-checkbox:active > .mdc-checkbox__native-control + .mdc-checkbox__ripple {
  opacity: var(--mat-checkbox-unselected-pressed-state-layer-opacity, var(--mat-sys-pressed-state-layer-opacity));
  background-color: var(--mat-checkbox-unselected-pressed-state-layer-color, var(--mat-sys-primary));
}
.mdc-checkbox:active > .mdc-checkbox__native-control ~ .mat-mdc-checkbox-ripple .mat-ripple-element {
  background-color: var(--mat-checkbox-unselected-pressed-state-layer-color, var(--mat-sys-primary));
}
.mdc-checkbox:hover > .mdc-checkbox__native-control:checked + .mdc-checkbox__ripple {
  opacity: var(--mat-checkbox-selected-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
  background-color: var(--mat-checkbox-selected-hover-state-layer-color, var(--mat-sys-primary));
}
.mdc-checkbox:hover > .mdc-checkbox__native-control:checked ~ .mat-mdc-checkbox-ripple .mat-ripple-element {
  background-color: var(--mat-checkbox-selected-hover-state-layer-color, var(--mat-sys-primary));
}
.mdc-checkbox .mdc-checkbox__native-control:focus:checked + .mdc-checkbox__ripple {
  opacity: var(--mat-checkbox-selected-focus-state-layer-opacity, var(--mat-sys-focus-state-layer-opacity));
  background-color: var(--mat-checkbox-selected-focus-state-layer-color, var(--mat-sys-primary));
}
.mdc-checkbox .mdc-checkbox__native-control:focus:checked ~ .mat-mdc-checkbox-ripple .mat-ripple-element {
  background-color: var(--mat-checkbox-selected-focus-state-layer-color, var(--mat-sys-primary));
}
.mdc-checkbox:active > .mdc-checkbox__native-control:checked + .mdc-checkbox__ripple {
  opacity: var(--mat-checkbox-selected-pressed-state-layer-opacity, var(--mat-sys-pressed-state-layer-opacity));
  background-color: var(--mat-checkbox-selected-pressed-state-layer-color, var(--mat-sys-on-surface));
}
.mdc-checkbox:active > .mdc-checkbox__native-control:checked ~ .mat-mdc-checkbox-ripple .mat-ripple-element {
  background-color: var(--mat-checkbox-selected-pressed-state-layer-color, var(--mat-sys-on-surface));
}
.mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox .mdc-checkbox__native-control ~ .mat-mdc-checkbox-ripple .mat-ripple-element,
.mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox .mdc-checkbox__native-control + .mdc-checkbox__ripple {
  background-color: var(--mat-checkbox-unselected-hover-state-layer-color, var(--mat-sys-on-surface));
}
.mdc-checkbox .mdc-checkbox__native-control {
  position: absolute;
  margin: 0;
  padding: 0;
  opacity: 0;
  cursor: inherit;
  z-index: 1;
  width: var(--mat-checkbox-state-layer-size, 40px);
  height: var(--mat-checkbox-state-layer-size, 40px);
  top: calc((var(--mat-checkbox-state-layer-size, 40px) - var(--mat-checkbox-state-layer-size, 40px)) / 2);
  right: calc((var(--mat-checkbox-state-layer-size, 40px) - var(--mat-checkbox-state-layer-size, 40px)) / 2);
  left: calc((var(--mat-checkbox-state-layer-size, 40px) - var(--mat-checkbox-state-layer-size, 40px)) / 2);
}

.mdc-checkbox--disabled {
  cursor: default;
  pointer-events: none;
}

.mdc-checkbox__background {
  display: inline-flex;
  position: absolute;
  align-items: center;
  justify-content: center;
  box-sizing: border-box;
  width: 18px;
  height: 18px;
  border: 2px solid currentColor;
  border-radius: 2px;
  background-color: transparent;
  pointer-events: none;
  will-change: background-color, border-color;
  transition: background-color 90ms cubic-bezier(0.4, 0, 0.6, 1), border-color 90ms cubic-bezier(0.4, 0, 0.6, 1);
  -webkit-print-color-adjust: exact;
  color-adjust: exact;
  border-color: var(--mat-checkbox-unselected-icon-color, var(--mat-sys-on-surface-variant));
  top: calc((var(--mat-checkbox-state-layer-size, 40px) - 18px) / 2);
  left: calc((var(--mat-checkbox-state-layer-size, 40px) - 18px) / 2);
}

.mdc-checkbox__native-control:enabled:checked ~ .mdc-checkbox__background,
.mdc-checkbox__native-control:enabled:indeterminate ~ .mdc-checkbox__background {
  border-color: var(--mat-checkbox-selected-icon-color, var(--mat-sys-primary));
  background-color: var(--mat-checkbox-selected-icon-color, var(--mat-sys-primary));
}

.mdc-checkbox--disabled .mdc-checkbox__background {
  border-color: var(--mat-checkbox-disabled-unselected-icon-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
@media (forced-colors: active) {
  .mdc-checkbox--disabled .mdc-checkbox__background {
    border-color: GrayText;
  }
}

.mdc-checkbox__native-control:disabled:checked ~ .mdc-checkbox__background,
.mdc-checkbox__native-control:disabled:indeterminate ~ .mdc-checkbox__background {
  background-color: var(--mat-checkbox-disabled-selected-icon-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
  border-color: transparent;
}
@media (forced-colors: active) {
  .mdc-checkbox__native-control:disabled:checked ~ .mdc-checkbox__background,
  .mdc-checkbox__native-control:disabled:indeterminate ~ .mdc-checkbox__background {
    border-color: GrayText;
  }
}

.mdc-checkbox:hover > .mdc-checkbox__native-control:not(:checked) ~ .mdc-checkbox__background,
.mdc-checkbox:hover > .mdc-checkbox__native-control:not(:indeterminate) ~ .mdc-checkbox__background {
  border-color: var(--mat-checkbox-unselected-hover-icon-color, var(--mat-sys-on-surface));
  background-color: transparent;
}

.mdc-checkbox:hover > .mdc-checkbox__native-control:checked ~ .mdc-checkbox__background,
.mdc-checkbox:hover > .mdc-checkbox__native-control:indeterminate ~ .mdc-checkbox__background {
  border-color: var(--mat-checkbox-selected-hover-icon-color, var(--mat-sys-primary));
  background-color: var(--mat-checkbox-selected-hover-icon-color, var(--mat-sys-primary));
}

.mdc-checkbox__native-control:focus:focus:not(:checked) ~ .mdc-checkbox__background,
.mdc-checkbox__native-control:focus:focus:not(:indeterminate) ~ .mdc-checkbox__background {
  border-color: var(--mat-checkbox-unselected-focus-icon-color, var(--mat-sys-on-surface));
}

.mdc-checkbox__native-control:focus:focus:checked ~ .mdc-checkbox__background,
.mdc-checkbox__native-control:focus:focus:indeterminate ~ .mdc-checkbox__background {
  border-color: var(--mat-checkbox-selected-focus-icon-color, var(--mat-sys-primary));
  background-color: var(--mat-checkbox-selected-focus-icon-color, var(--mat-sys-primary));
}

.mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox:hover > .mdc-checkbox__native-control ~ .mdc-checkbox__background,
.mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox .mdc-checkbox__native-control:focus ~ .mdc-checkbox__background,
.mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox__background {
  border-color: var(--mat-checkbox-disabled-unselected-icon-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
@media (forced-colors: active) {
  .mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox:hover > .mdc-checkbox__native-control ~ .mdc-checkbox__background,
  .mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox .mdc-checkbox__native-control:focus ~ .mdc-checkbox__background,
  .mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox__background {
    border-color: GrayText;
  }
}
.mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox__native-control:checked ~ .mdc-checkbox__background,
.mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox__native-control:indeterminate ~ .mdc-checkbox__background {
  background-color: var(--mat-checkbox-disabled-selected-icon-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
  border-color: transparent;
}

.mdc-checkbox__checkmark {
  position: absolute;
  top: 0;
  right: 0;
  bottom: 0;
  left: 0;
  width: 100%;
  opacity: 0;
  transition: opacity 180ms cubic-bezier(0.4, 0, 0.6, 1);
  color: var(--mat-checkbox-selected-checkmark-color, var(--mat-sys-on-primary));
}
@media (forced-colors: active) {
  .mdc-checkbox__checkmark {
    color: CanvasText;
  }
}

.mdc-checkbox--disabled .mdc-checkbox__checkmark, .mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox__checkmark {
  color: var(--mat-checkbox-disabled-selected-checkmark-color, var(--mat-sys-surface));
}
@media (forced-colors: active) {
  .mdc-checkbox--disabled .mdc-checkbox__checkmark, .mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox__checkmark {
    color: GrayText;
  }
}

.mdc-checkbox__checkmark-path {
  transition: stroke-dashoffset 180ms cubic-bezier(0.4, 0, 0.6, 1);
  stroke: currentColor;
  stroke-width: 3.12px;
  stroke-dashoffset: 29.7833385;
  stroke-dasharray: 29.7833385;
}

.mdc-checkbox__mixedmark {
  width: 100%;
  height: 0;
  transform: scaleX(0) rotate(0deg);
  border-width: 1px;
  border-style: solid;
  opacity: 0;
  transition: opacity 90ms cubic-bezier(0.4, 0, 0.6, 1), transform 90ms cubic-bezier(0.4, 0, 0.6, 1);
  border-color: var(--mat-checkbox-selected-checkmark-color, var(--mat-sys-on-primary));
}
@media (forced-colors: active) {
  .mdc-checkbox__mixedmark {
    margin: 0 1px;
  }
}

.mdc-checkbox--disabled .mdc-checkbox__mixedmark, .mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox__mixedmark {
  border-color: var(--mat-checkbox-disabled-selected-checkmark-color, var(--mat-sys-surface));
}
@media (forced-colors: active) {
  .mdc-checkbox--disabled .mdc-checkbox__mixedmark, .mdc-checkbox--disabled.mat-mdc-checkbox-disabled-interactive .mdc-checkbox__mixedmark {
    border-color: GrayText;
  }
}

.mdc-checkbox--anim-unchecked-checked .mdc-checkbox__background,
.mdc-checkbox--anim-unchecked-indeterminate .mdc-checkbox__background,
.mdc-checkbox--anim-checked-unchecked .mdc-checkbox__background,
.mdc-checkbox--anim-indeterminate-unchecked .mdc-checkbox__background {
  animation-duration: 180ms;
  animation-timing-function: linear;
}

.mdc-checkbox--anim-unchecked-checked .mdc-checkbox__checkmark-path {
  animation: mdc-checkbox-unchecked-checked-checkmark-path 180ms linear;
  transition: none;
}

.mdc-checkbox--anim-unchecked-indeterminate .mdc-checkbox__mixedmark {
  animation: mdc-checkbox-unchecked-indeterminate-mixedmark 90ms linear;
  transition: none;
}

.mdc-checkbox--anim-checked-unchecked .mdc-checkbox__checkmark-path {
  animation: mdc-checkbox-checked-unchecked-checkmark-path 90ms linear;
  transition: none;
}

.mdc-checkbox--anim-checked-indeterminate .mdc-checkbox__checkmark {
  animation: mdc-checkbox-checked-indeterminate-checkmark 90ms linear;
  transition: none;
}
.mdc-checkbox--anim-checked-indeterminate .mdc-checkbox__mixedmark {
  animation: mdc-checkbox-checked-indeterminate-mixedmark 90ms linear;
  transition: none;
}

.mdc-checkbox--anim-indeterminate-checked .mdc-checkbox__checkmark {
  animation: mdc-checkbox-indeterminate-checked-checkmark 500ms linear;
  transition: none;
}
.mdc-checkbox--anim-indeterminate-checked .mdc-checkbox__mixedmark {
  animation: mdc-checkbox-indeterminate-checked-mixedmark 500ms linear;
  transition: none;
}

.mdc-checkbox--anim-indeterminate-unchecked .mdc-checkbox__mixedmark {
  animation: mdc-checkbox-indeterminate-unchecked-mixedmark 300ms linear;
  transition: none;
}

.mdc-checkbox__native-control:checked ~ .mdc-checkbox__background,
.mdc-checkbox__native-control:indeterminate ~ .mdc-checkbox__background {
  transition: border-color 90ms cubic-bezier(0, 0, 0.2, 1), background-color 90ms cubic-bezier(0, 0, 0.2, 1);
}
.mdc-checkbox__native-control:checked ~ .mdc-checkbox__background > .mdc-checkbox__checkmark > .mdc-checkbox__checkmark-path,
.mdc-checkbox__native-control:indeterminate ~ .mdc-checkbox__background > .mdc-checkbox__checkmark > .mdc-checkbox__checkmark-path {
  stroke-dashoffset: 0;
}

.mdc-checkbox__native-control:checked ~ .mdc-checkbox__background > .mdc-checkbox__checkmark {
  transition: opacity 180ms cubic-bezier(0, 0, 0.2, 1), transform 180ms cubic-bezier(0, 0, 0.2, 1);
  opacity: 1;
}
.mdc-checkbox__native-control:checked ~ .mdc-checkbox__background > .mdc-checkbox__mixedmark {
  transform: scaleX(1) rotate(-45deg);
}

.mdc-checkbox__native-control:indeterminate ~ .mdc-checkbox__background > .mdc-checkbox__checkmark {
  transform: rotate(45deg);
  opacity: 0;
  transition: opacity 90ms cubic-bezier(0.4, 0, 0.6, 1), transform 90ms cubic-bezier(0.4, 0, 0.6, 1);
}
.mdc-checkbox__native-control:indeterminate ~ .mdc-checkbox__background > .mdc-checkbox__mixedmark {
  transform: scaleX(1) rotate(0deg);
  opacity: 1;
}

@keyframes mdc-checkbox-unchecked-checked-checkmark-path {
  0%, 50% {
    stroke-dashoffset: 29.7833385;
  }
  50% {
    animation-timing-function: cubic-bezier(0, 0, 0.2, 1);
  }
  100% {
    stroke-dashoffset: 0;
  }
}
@keyframes mdc-checkbox-unchecked-indeterminate-mixedmark {
  0%, 68.2% {
    transform: scaleX(0);
  }
  68.2% {
    animation-timing-function: cubic-bezier(0, 0, 0, 1);
  }
  100% {
    transform: scaleX(1);
  }
}
@keyframes mdc-checkbox-checked-unchecked-checkmark-path {
  from {
    animation-timing-function: cubic-bezier(0.4, 0, 1, 1);
    opacity: 1;
    stroke-dashoffset: 0;
  }
  to {
    opacity: 0;
    stroke-dashoffset: -29.7833385;
  }
}
@keyframes mdc-checkbox-checked-indeterminate-checkmark {
  from {
    animation-timing-function: cubic-bezier(0, 0, 0.2, 1);
    transform: rotate(0deg);
    opacity: 1;
  }
  to {
    transform: rotate(45deg);
    opacity: 0;
  }
}
@keyframes mdc-checkbox-indeterminate-checked-checkmark {
  from {
    animation-timing-function: cubic-bezier(0.14, 0, 0, 1);
    transform: rotate(45deg);
    opacity: 0;
  }
  to {
    transform: rotate(360deg);
    opacity: 1;
  }
}
@keyframes mdc-checkbox-checked-indeterminate-mixedmark {
  from {
    animation-timing-function: cubic-bezier(0, 0, 0.2, 1);
    transform: rotate(-45deg);
    opacity: 0;
  }
  to {
    transform: rotate(0deg);
    opacity: 1;
  }
}
@keyframes mdc-checkbox-indeterminate-checked-mixedmark {
  from {
    animation-timing-function: cubic-bezier(0.14, 0, 0, 1);
    transform: rotate(0deg);
    opacity: 1;
  }
  to {
    transform: rotate(315deg);
    opacity: 0;
  }
}
@keyframes mdc-checkbox-indeterminate-unchecked-mixedmark {
  0% {
    animation-timing-function: linear;
    transform: scaleX(1);
    opacity: 1;
  }
  32.8%, 100% {
    transform: scaleX(0);
    opacity: 0;
  }
}
.mat-mdc-checkbox {
  display: inline-block;
  position: relative;
  -webkit-tap-highlight-color: transparent;
}
.mat-mdc-checkbox._mat-animation-noopable > .mat-internal-form-field > .mdc-checkbox > .mat-mdc-checkbox-touch-target,
.mat-mdc-checkbox._mat-animation-noopable > .mat-internal-form-field > .mdc-checkbox > .mdc-checkbox__native-control,
.mat-mdc-checkbox._mat-animation-noopable > .mat-internal-form-field > .mdc-checkbox > .mdc-checkbox__ripple,
.mat-mdc-checkbox._mat-animation-noopable > .mat-internal-form-field > .mdc-checkbox > .mat-mdc-checkbox-ripple::before,
.mat-mdc-checkbox._mat-animation-noopable > .mat-internal-form-field > .mdc-checkbox > .mdc-checkbox__background,
.mat-mdc-checkbox._mat-animation-noopable > .mat-internal-form-field > .mdc-checkbox > .mdc-checkbox__background > .mdc-checkbox__checkmark,
.mat-mdc-checkbox._mat-animation-noopable > .mat-internal-form-field > .mdc-checkbox > .mdc-checkbox__background > .mdc-checkbox__checkmark > .mdc-checkbox__checkmark-path,
.mat-mdc-checkbox._mat-animation-noopable > .mat-internal-form-field > .mdc-checkbox > .mdc-checkbox__background > .mdc-checkbox__mixedmark {
  transition: none !important;
  animation: none !important;
}
.mat-mdc-checkbox label {
  cursor: pointer;
}
.mat-mdc-checkbox .mat-internal-form-field {
  color: var(--mat-checkbox-label-text-color, var(--mat-sys-on-surface));
  font-family: var(--mat-checkbox-label-text-font, var(--mat-sys-body-medium-font));
  line-height: var(--mat-checkbox-label-text-line-height, var(--mat-sys-body-medium-line-height));
  font-size: var(--mat-checkbox-label-text-size, var(--mat-sys-body-medium-size));
  letter-spacing: var(--mat-checkbox-label-text-tracking, var(--mat-sys-body-medium-tracking));
  font-weight: var(--mat-checkbox-label-text-weight, var(--mat-sys-body-medium-weight));
}
.mat-mdc-checkbox.mat-mdc-checkbox-disabled.mat-mdc-checkbox-disabled-interactive {
  pointer-events: auto;
}
.mat-mdc-checkbox.mat-mdc-checkbox-disabled.mat-mdc-checkbox-disabled-interactive input {
  cursor: default;
}
.mat-mdc-checkbox.mat-mdc-checkbox-disabled label {
  cursor: default;
  color: var(--mat-checkbox-disabled-label-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
@media (forced-colors: active) {
  .mat-mdc-checkbox.mat-mdc-checkbox-disabled label {
    color: GrayText;
  }
}
.mat-mdc-checkbox label:empty {
  display: none;
}
.mat-mdc-checkbox .mdc-checkbox__ripple {
  opacity: 0;
}

.mat-mdc-checkbox .mat-mdc-checkbox-ripple,
.mdc-checkbox__ripple {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  border-radius: 50%;
  pointer-events: none;
}
.mat-mdc-checkbox .mat-mdc-checkbox-ripple:not(:empty),
.mdc-checkbox__ripple:not(:empty) {
  transform: translateZ(0);
}

.mat-mdc-checkbox-ripple .mat-ripple-element {
  opacity: 0.1;
}

.mat-mdc-checkbox-touch-target {
  position: absolute;
  top: 50%;
  left: 50%;
  height: var(--mat-checkbox-touch-target-size, 48px);
  width: var(--mat-checkbox-touch-target-size, 48px);
  transform: translate(-50%, -50%);
  display: var(--mat-checkbox-touch-target-display, block);
}

.mat-mdc-checkbox .mat-mdc-checkbox-ripple::before {
  border-radius: 50%;
}

.mdc-checkbox__native-control:focus-visible ~ .mat-focus-indicator::before {
  content: "";
}
`],encapsulation:2,changeDetection:0})}return t})(),AD=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[ag,he]})}return t})();var sg=class{_box;_destroyed=new M;_resizeSubject=new M;_resizeObserver;_elementObservables=new Map;constructor(n){this._box=n,typeof ResizeObserver<"u"&&(this._resizeObserver=new ResizeObserver(e=>this._resizeSubject.next(e)))}observe(n){return this._elementObservables.has(n)||this._elementObservables.set(n,new ue(e=>{let i=this._resizeSubject.subscribe(e);return this._resizeObserver?.observe(n,{box:this._box}),()=>{this._resizeObserver?.unobserve(n),i.unsubscribe(),this._elementObservables.delete(n)}}).pipe(Fe(e=>e.some(i=>i.target===n)),Hl({bufferSize:1,refCount:!0}),Se(this._destroyed))),this._elementObservables.get(n)}destroy(){this._destroyed.next(),this._destroyed.complete(),this._resizeSubject.complete(),this._elementObservables.clear()}},RD=(()=>{class t{_cleanupErrorListener;_observers=new Map;_ngZone=c(j);constructor(){typeof ResizeObserver<"u"}ngOnDestroy(){for(let[,e]of this._observers)e.destroy();this._observers.clear(),this._cleanupErrorListener?.()}observe(e,i){let r=i?.box||"content-box";return this._observers.has(r)||this._observers.set(r,new sg(r)),this._observers.get(r).observe(e)}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var dR=["notch"],uR=["matFormFieldNotchedOutline",""],fR=["*"],OD=["iconPrefixContainer"],ND=["textPrefixContainer"],FD=["iconSuffixContainer"],PD=["textSuffixContainer"],mR=["textField"],pR=["*",[["mat-label"]],[["","matPrefix",""],["","matIconPrefix",""]],[["","matTextPrefix",""]],[["","matTextSuffix",""]],[["","matSuffix",""],["","matIconSuffix",""]],[["mat-error"],["","matError",""]],[["mat-hint",3,"align","end"]],[["mat-hint","align","end"]]],hR=["*","mat-label","[matPrefix], [matIconPrefix]","[matTextPrefix]","[matTextSuffix]","[matSuffix], [matIconSuffix]","mat-error, [matError]","mat-hint:not([align='end'])","mat-hint[align='end']"];function gR(t,n){t&1&&L(0,"span",21)}function _R(t,n){if(t&1&&(f(0,"label",20),oe(1,1),k(2,gR,1,0,"span",21),p()),t&2){let e=b(2);E("floating",e._shouldLabelFloat())("monitorResize",e._hasOutline())("id",e._labelId),N("for",e._control.disableAutomaticLabeling?null:e._control.id),h(2),T(!e.hideRequiredMarker&&e._control.required?2:-1)}}function bR(t,n){if(t&1&&k(0,_R,3,5,"label",20),t&2){let e=b();T(e._hasFloatingLabel()?0:-1)}}function vR(t,n){t&1&&L(0,"div",7)}function yR(t,n){}function CR(t,n){if(t&1&&rt(0,yR,0,0,"ng-template",13),t&2){b(2);let e=Mt(1);E("ngTemplateOutlet",e)}}function DR(t,n){if(t&1&&(f(0,"div",9),k(1,CR,1,1,null,13),p()),t&2){let e=b();E("matFormFieldNotchedOutlineOpen",e._shouldLabelFloat()),h(),T(e._forceDisplayInfixLabel()?-1:1)}}function xR(t,n){t&1&&(f(0,"div",10,2),oe(2,2),p())}function wR(t,n){t&1&&(f(0,"div",11,3),oe(2,3),p())}function ER(t,n){}function MR(t,n){if(t&1&&rt(0,ER,0,0,"ng-template",13),t&2){b();let e=Mt(1);E("ngTemplateOutlet",e)}}function IR(t,n){t&1&&(f(0,"div",14,4),oe(2,4),p())}function SR(t,n){t&1&&(f(0,"div",15,5),oe(2,5),p())}function kR(t,n){t&1&&L(0,"div",16)}function TR(t,n){t&1&&(f(0,"div",18),oe(1,6),p())}function AR(t,n){if(t&1&&(f(0,"mat-hint",22),v(1),p()),t&2){let e=b(2);E("id",e._hintLabelId),h(),te(e.hintLabel)}}function RR(t,n){if(t&1&&(f(0,"div",19),k(1,AR,2,2,"mat-hint",22),oe(2,7),L(3,"div",23),oe(4,8),p()),t&2){let e=b();h(),T(e.hintLabel?1:-1)}}var Ys=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["mat-label"]]})}return t})(),OR=new y("MatError");var qs=(()=>{class t{align="start";id=c(De).getId("mat-mdc-hint-");static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["mat-hint"]],hostAttrs:[1,"mat-mdc-form-field-hint","mat-mdc-form-field-bottom-align"],hostVars:4,hostBindings:function(i,r){i&2&&(Ze("id",r.id),N("align",null),R("mat-mdc-form-field-hint-end",r.align==="end"))},inputs:{align:"align",id:"id"}})}return t})(),NR=new y("MatPrefix");var zD=new y("MatSuffix"),lg=(()=>{class t{set _isTextSelector(e){this._isText=!0}_isText=!1;static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","matSuffix",""],["","matIconSuffix",""],["","matTextSuffix",""]],inputs:{_isTextSelector:[0,"matTextSuffix","_isTextSelector"]},features:[Ie([{provide:zD,useExisting:t}])]})}return t})(),$D=new y("FloatingLabelParent"),LD=(()=>{class t{_elementRef=c(P);get floating(){return this._floating}set floating(e){this._floating=e,this.monitorResize&&this._handleResize()}_floating=!1;get monitorResize(){return this._monitorResize}set monitorResize(e){this._monitorResize=e,this._monitorResize?this._subscribeToResize():this._resizeSubscription.unsubscribe()}_monitorResize=!1;_resizeObserver=c(RD);_ngZone=c(j);_parent=c($D);_resizeSubscription=new de;constructor(){}ngOnDestroy(){this._resizeSubscription.unsubscribe()}getWidth(){return FR(this._elementRef.nativeElement)}get element(){return this._elementRef.nativeElement}_handleResize(){setTimeout(()=>this._parent._handleLabelResized())}_subscribeToResize(){this._resizeSubscription.unsubscribe(),this._ngZone.runOutsideAngular(()=>{this._resizeSubscription=this._resizeObserver.observe(this._elementRef.nativeElement,{box:"border-box"}).subscribe(()=>this._handleResize())})}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["label","matFormFieldFloatingLabel",""]],hostAttrs:[1,"mdc-floating-label","mat-mdc-floating-label"],hostVars:2,hostBindings:function(i,r){i&2&&R("mdc-floating-label--float-above",r.floating)},inputs:{floating:"floating",monitorResize:"monitorResize"}})}return t})();function FR(t){let n=t;if(n.offsetParent!==null)return n.scrollWidth;let e=n.cloneNode(!0);e.style.setProperty("position","absolute"),e.style.setProperty("transform","translate(-9999px, -9999px)"),document.documentElement.appendChild(e);let i=e.scrollWidth;return e.remove(),i}var VD="mdc-line-ripple--active",cu="mdc-line-ripple--deactivating",BD=(()=>{class t{_elementRef=c(P);_cleanupTransitionEnd;constructor(){let e=c(j),i=c(Re);e.runOutsideAngular(()=>{this._cleanupTransitionEnd=i.listen(this._elementRef.nativeElement,"transitionend",this._handleTransitionEnd)})}activate(){let e=this._elementRef.nativeElement.classList;e.remove(cu),e.add(VD)}deactivate(){this._elementRef.nativeElement.classList.add(cu)}_handleTransitionEnd=e=>{let i=this._elementRef.nativeElement.classList,r=i.contains(cu);e.propertyName==="opacity"&&r&&i.remove(VD,cu)};ngOnDestroy(){this._cleanupTransitionEnd()}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["div","matFormFieldLineRipple",""]],hostAttrs:[1,"mdc-line-ripple"]})}return t})(),jD=(()=>{class t{_elementRef=c(P);_ngZone=c(j);open=!1;_notch;ngAfterViewInit(){let e=this._elementRef.nativeElement,i=e.querySelector(".mdc-floating-label");i?(e.classList.add("mdc-notched-outline--upgraded"),typeof requestAnimationFrame=="function"&&(i.style.transitionDuration="0s",this._ngZone.runOutsideAngular(()=>{requestAnimationFrame(()=>i.style.transitionDuration="")}))):e.classList.add("mdc-notched-outline--no-label")}_setNotchWidth(e){let i=this._notch.nativeElement;!this.open||!e?i.style.width="":i.style.width=`calc(${e}px * var(--mat-mdc-form-field-floating-label-scale, 0.75) + 9px)`}_setMaxWidth(e){this._notch.nativeElement.style.setProperty("--mat-form-field-notch-max-width",`calc(100% - ${e}px)`)}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["div","matFormFieldNotchedOutline",""]],viewQuery:function(i,r){if(i&1&&_e(dR,5),i&2){let o;q(o=Z())&&(r._notch=o.first)}},hostAttrs:[1,"mdc-notched-outline"],hostVars:2,hostBindings:function(i,r){i&2&&R("mdc-notched-outline--notched",r.open)},inputs:{open:[0,"matFormFieldNotchedOutlineOpen","open"]},attrs:uR,ngContentSelectors:fR,decls:5,vars:0,consts:[["notch",""],[1,"mat-mdc-notch-piece","mdc-notched-outline__leading"],[1,"mat-mdc-notch-piece","mdc-notched-outline__notch"],[1,"mat-mdc-notch-piece","mdc-notched-outline__trailing"]],template:function(i,r){i&1&&(Ae(),Et(0,"div",1),Le(1,"div",2,0),oe(3),He(),Et(4,"div",3))},encapsulation:2,changeDetection:0})}return t})(),Zs=(()=>{class t{value=null;stateChanges;id;placeholder;ngControl=null;focused=!1;empty=!1;shouldLabelFloat=!1;required=!1;disabled=!1;errorState=!1;controlType;autofilled;userAriaDescribedBy;disableAutomaticLabeling;describedByIds;static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t})}return t})();var Ks=new y("MatFormField"),PR=new y("MAT_FORM_FIELD_DEFAULT_OPTIONS"),HD="fill",LR="auto",UD="fixed",VR="translateY(-50%)",Ji=(()=>{class t{_elementRef=c(P);_changeDetectorRef=c(be);_platform=c(pe);_idGenerator=c(De);_ngZone=c(j);_defaults=c(PR,{optional:!0});_currentDirection;_textField;_iconPrefixContainer;_textPrefixContainer;_iconSuffixContainer;_textSuffixContainer;_floatingLabel;_notchedOutline;_lineRipple;_iconPrefixContainerSignal=ci("iconPrefixContainer");_textPrefixContainerSignal=ci("textPrefixContainer");_iconSuffixContainerSignal=ci("iconSuffixContainer");_textSuffixContainerSignal=ci("textSuffixContainer");_prefixSuffixContainers=ve(()=>[this._iconPrefixContainerSignal(),this._textPrefixContainerSignal(),this._iconSuffixContainerSignal(),this._textSuffixContainerSignal()].map(e=>e?.nativeElement).filter(e=>e!==void 0));_formFieldControl;_prefixChildren;_suffixChildren;_errorChildren;_hintChildren;_labelChild=e0(Ys);get hideRequiredMarker(){return this._hideRequiredMarker}set hideRequiredMarker(e){this._hideRequiredMarker=hi(e)}_hideRequiredMarker=!1;color="primary";get floatLabel(){return this._floatLabel||this._defaults?.floatLabel||LR}set floatLabel(e){e!==this._floatLabel&&(this._floatLabel=e,this._changeDetectorRef.markForCheck())}_floatLabel;get appearance(){return this._appearanceSignal()}set appearance(e){let i=e||this._defaults?.appearance||HD;this._appearanceSignal.set(i)}_appearanceSignal=C(HD);get subscriptSizing(){return this._subscriptSizing||this._defaults?.subscriptSizing||UD}set subscriptSizing(e){this._subscriptSizing=e||this._defaults?.subscriptSizing||UD}_subscriptSizing=null;get hintLabel(){return this._hintLabel}set hintLabel(e){this._hintLabel=e,this._processHints()}_hintLabel="";_hasIconPrefix=!1;_hasTextPrefix=!1;_hasIconSuffix=!1;_hasTextSuffix=!1;_labelId=this._idGenerator.getId("mat-mdc-form-field-label-");_hintLabelId=this._idGenerator.getId("mat-mdc-hint-");_describedByIds;get _control(){return this._explicitFormFieldControl||this._formFieldControl}set _control(e){this._explicitFormFieldControl=e}_destroyed=new M;_isFocused=null;_explicitFormFieldControl;_previousControl=null;_previousControlValidatorFn=null;_stateChanges;_valueChanges;_describedByChanges;_outlineLabelOffsetResizeObserver=null;_animationsDisabled=Ee();constructor(){let e=this._defaults,i=c(ze);e&&(e.appearance&&(this.appearance=e.appearance),this._hideRequiredMarker=!!e?.hideRequiredMarker,e.color&&(this.color=e.color)),xt(()=>this._currentDirection=i.valueSignal()),this._syncOutlineLabelOffset()}ngAfterViewInit(){this._updateFocusState(),this._animationsDisabled||this._ngZone.runOutsideAngular(()=>{setTimeout(()=>{this._elementRef.nativeElement.classList.add("mat-form-field-animations-enabled")},300)}),this._changeDetectorRef.detectChanges()}ngAfterContentInit(){this._assertFormFieldControl(),this._initializeSubscript(),this._initializePrefixAndSuffix()}ngAfterContentChecked(){this._assertFormFieldControl(),this._control!==this._previousControl&&(this._initializeControl(this._previousControl),this._control.ngControl&&this._control.ngControl.control&&(this._previousControlValidatorFn=this._control.ngControl.control.validator),this._previousControl=this._control),this._control.ngControl&&this._control.ngControl.control&&this._control.ngControl.control.validator!==this._previousControlValidatorFn&&this._changeDetectorRef.markForCheck()}ngOnDestroy(){this._outlineLabelOffsetResizeObserver?.disconnect(),this._stateChanges?.unsubscribe(),this._valueChanges?.unsubscribe(),this._describedByChanges?.unsubscribe(),this._destroyed.next(),this._destroyed.complete()}getLabelId=ve(()=>this._hasFloatingLabel()?this._labelId:null);getConnectedOverlayOrigin(){return this._textField||this._elementRef}_animateAndLockLabel(){this._hasFloatingLabel()&&(this.floatLabel="always")}_initializeControl(e){let i=this._control,r="mat-mdc-form-field-type-";e&&this._elementRef.nativeElement.classList.remove(r+e.controlType),i.controlType&&this._elementRef.nativeElement.classList.add(r+i.controlType),this._stateChanges?.unsubscribe(),this._stateChanges=i.stateChanges.subscribe(()=>{this._updateFocusState(),this._changeDetectorRef.markForCheck()}),this._describedByChanges?.unsubscribe(),this._describedByChanges=i.stateChanges.pipe(Ge([void 0,void 0]),xe(()=>[i.errorState,i.userAriaDescribedBy]),jl(),Fe(([[o,a],[s,l]])=>o!==s||a!==l)).subscribe(()=>this._syncDescribedByIds()),this._valueChanges?.unsubscribe(),i.ngControl&&i.ngControl.valueChanges&&(this._valueChanges=i.ngControl.valueChanges.pipe(Se(this._destroyed)).subscribe(()=>this._changeDetectorRef.markForCheck()))}_checkPrefixAndSuffixTypes(){this._hasIconPrefix=!!this._prefixChildren.find(e=>!e._isText),this._hasTextPrefix=!!this._prefixChildren.find(e=>e._isText),this._hasIconSuffix=!!this._suffixChildren.find(e=>!e._isText),this._hasTextSuffix=!!this._suffixChildren.find(e=>e._isText)}_initializePrefixAndSuffix(){this._checkPrefixAndSuffixTypes(),_t(this._prefixChildren.changes,this._suffixChildren.changes).subscribe(()=>{this._checkPrefixAndSuffixTypes(),this._changeDetectorRef.markForCheck()})}_initializeSubscript(){this._hintChildren.changes.subscribe(()=>{this._processHints(),this._changeDetectorRef.markForCheck()}),this._errorChildren.changes.subscribe(()=>{this._syncDescribedByIds(),this._changeDetectorRef.markForCheck()}),this._validateHints(),this._syncDescribedByIds()}_assertFormFieldControl(){this._control}_updateFocusState(){let e=this._control.focused;e&&!this._isFocused?(this._isFocused=!0,this._lineRipple?.activate()):!e&&(this._isFocused||this._isFocused===null)&&(this._isFocused=!1,this._lineRipple?.deactivate()),this._elementRef.nativeElement.classList.toggle("mat-focused",e),this._textField?.nativeElement.classList.toggle("mdc-text-field--focused",e)}_syncOutlineLabelOffset(){i0({earlyRead:()=>{if(this._appearanceSignal()!=="outline")return this._outlineLabelOffsetResizeObserver?.disconnect(),null;if(globalThis.ResizeObserver){this._outlineLabelOffsetResizeObserver||=new globalThis.ResizeObserver(()=>{this._writeOutlinedLabelStyles(this._getOutlinedLabelOffset())});for(let e of this._prefixSuffixContainers())this._outlineLabelOffsetResizeObserver.observe(e,{box:"border-box"})}return this._getOutlinedLabelOffset()},write:e=>this._writeOutlinedLabelStyles(e())})}_shouldAlwaysFloat(){return this.floatLabel==="always"}_hasOutline(){return this.appearance==="outline"}_forceDisplayInfixLabel(){return!this._platform.isBrowser&&this._prefixChildren.length&&!this._shouldLabelFloat()}_hasFloatingLabel=ve(()=>!!this._labelChild());_shouldLabelFloat(){return this._hasFloatingLabel()?this._control.shouldLabelFloat||this._shouldAlwaysFloat():!1}_shouldForward(e){let i=this._control?this._control.ngControl:null;return i&&i[e]}_getSubscriptMessageType(){return this._errorChildren&&this._errorChildren.length>0&&this._control.errorState?"error":"hint"}_handleLabelResized(){this._refreshOutlineNotchWidth()}_refreshOutlineNotchWidth(){!this._hasOutline()||!this._floatingLabel||!this._shouldLabelFloat()?this._notchedOutline?._setNotchWidth(0):this._notchedOutline?._setNotchWidth(this._floatingLabel.getWidth())}_processHints(){this._validateHints(),this._syncDescribedByIds()}_validateHints(){this._hintChildren}_syncDescribedByIds(){if(this._control){let e=[];if(this._control.userAriaDescribedBy&&typeof this._control.userAriaDescribedBy=="string"&&e.push(...this._control.userAriaDescribedBy.split(" ")),this._getSubscriptMessageType()==="hint"){let o=this._hintChildren?this._hintChildren.find(s=>s.align==="start"):null,a=this._hintChildren?this._hintChildren.find(s=>s.align==="end"):null;o?e.push(o.id):this._hintLabel&&e.push(this._hintLabelId),a&&e.push(a.id)}else this._errorChildren&&e.push(...this._errorChildren.map(o=>o.id));let i=this._control.describedByIds,r;if(i){let o=this._describedByIds||e;r=e.concat(i.filter(a=>a&&!o.includes(a)))}else r=e;this._control.setDescribedByIds(r),this._describedByIds=e}}_getOutlinedLabelOffset(){if(!this._hasOutline()||!this._floatingLabel)return null;if(!this._iconPrefixContainer&&!this._textPrefixContainer)return["",null];if(!this._isAttachedToDom())return null;let e=this._iconPrefixContainer?.nativeElement,i=this._textPrefixContainer?.nativeElement,r=this._iconSuffixContainer?.nativeElement,o=this._textSuffixContainer?.nativeElement,a=e?.getBoundingClientRect().width??0,s=i?.getBoundingClientRect().width??0,l=r?.getBoundingClientRect().width??0,d=o?.getBoundingClientRect().width??0,u=this._currentDirection==="rtl"?"-1":"1",m=`${a+s}px`,g=`calc(${u} * (${m} + var(--mat-mdc-form-field-label-offset-x, 0px)))`,x=`var(--mat-mdc-form-field-label-transform, ${VR} translateX(${g}))`,F=a+s+l+d;return[x,F]}_writeOutlinedLabelStyles(e){if(e!==null){let[i,r]=e;this._floatingLabel&&(this._floatingLabel.element.style.transform=i),r!==null&&this._notchedOutline?._setMaxWidth(r)}}_isAttachedToDom(){let e=this._elementRef.nativeElement;if(e.getRootNode){let i=e.getRootNode();return i&&i!==e}return document.documentElement.contains(e)}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-form-field"]],contentQueries:function(i,r,o){if(i&1&&(ed(o,r._labelChild,Ys,5),nn(o,Zs,5)(o,NR,5)(o,zD,5)(o,OR,5)(o,qs,5)),i&2){Bi();let a;q(a=Z())&&(r._formFieldControl=a.first),q(a=Z())&&(r._prefixChildren=a),q(a=Z())&&(r._suffixChildren=a),q(a=Z())&&(r._errorChildren=a),q(a=Z())&&(r._hintChildren=a)}},viewQuery:function(i,r){if(i&1&&(Vi(r._iconPrefixContainerSignal,OD,5)(r._textPrefixContainerSignal,ND,5)(r._iconSuffixContainerSignal,FD,5)(r._textSuffixContainerSignal,PD,5),_e(mR,5)(OD,5)(ND,5)(FD,5)(PD,5)(LD,5)(jD,5)(BD,5)),i&2){Bi(4);let o;q(o=Z())&&(r._textField=o.first),q(o=Z())&&(r._iconPrefixContainer=o.first),q(o=Z())&&(r._textPrefixContainer=o.first),q(o=Z())&&(r._iconSuffixContainer=o.first),q(o=Z())&&(r._textSuffixContainer=o.first),q(o=Z())&&(r._floatingLabel=o.first),q(o=Z())&&(r._notchedOutline=o.first),q(o=Z())&&(r._lineRipple=o.first)}},hostAttrs:[1,"mat-mdc-form-field"],hostVars:38,hostBindings:function(i,r){i&2&&R("mat-mdc-form-field-label-always-float",r._shouldAlwaysFloat())("mat-mdc-form-field-has-icon-prefix",r._hasIconPrefix)("mat-mdc-form-field-has-icon-suffix",r._hasIconSuffix)("mat-form-field-invalid",r._control.errorState)("mat-form-field-disabled",r._control.disabled)("mat-form-field-autofilled",r._control.autofilled)("mat-form-field-appearance-fill",r.appearance=="fill")("mat-form-field-appearance-outline",r.appearance=="outline")("mat-form-field-hide-placeholder",r._hasFloatingLabel()&&!r._shouldLabelFloat())("mat-primary",r.color!=="accent"&&r.color!=="warn")("mat-accent",r.color==="accent")("mat-warn",r.color==="warn")("ng-untouched",r._shouldForward("untouched"))("ng-touched",r._shouldForward("touched"))("ng-pristine",r._shouldForward("pristine"))("ng-dirty",r._shouldForward("dirty"))("ng-valid",r._shouldForward("valid"))("ng-invalid",r._shouldForward("invalid"))("ng-pending",r._shouldForward("pending"))},inputs:{hideRequiredMarker:"hideRequiredMarker",color:"color",floatLabel:"floatLabel",appearance:"appearance",subscriptSizing:"subscriptSizing",hintLabel:"hintLabel"},exportAs:["matFormField"],features:[Ie([{provide:Ks,useExisting:t},{provide:$D,useExisting:t}])],ngContentSelectors:hR,decls:18,vars:21,consts:[["labelTemplate",""],["textField",""],["iconPrefixContainer",""],["textPrefixContainer",""],["textSuffixContainer",""],["iconSuffixContainer",""],[1,"mat-mdc-text-field-wrapper","mdc-text-field",3,"click"],[1,"mat-mdc-form-field-focus-overlay"],[1,"mat-mdc-form-field-flex"],["matFormFieldNotchedOutline","",3,"matFormFieldNotchedOutlineOpen"],[1,"mat-mdc-form-field-icon-prefix"],[1,"mat-mdc-form-field-text-prefix"],[1,"mat-mdc-form-field-infix"],[3,"ngTemplateOutlet"],[1,"mat-mdc-form-field-text-suffix"],[1,"mat-mdc-form-field-icon-suffix"],["matFormFieldLineRipple",""],["aria-atomic","true","aria-live","polite",1,"mat-mdc-form-field-subscript-wrapper","mat-mdc-form-field-bottom-align"],[1,"mat-mdc-form-field-error-wrapper"],[1,"mat-mdc-form-field-hint-wrapper"],["matFormFieldFloatingLabel","",3,"floating","monitorResize","id"],["aria-hidden","true",1,"mat-mdc-form-field-required-marker","mdc-floating-label--required"],[3,"id"],[1,"mat-mdc-form-field-hint-spacer"]],template:function(i,r){if(i&1&&(Ae(pR),rt(0,bR,1,1,"ng-template",null,0,fs),f(2,"div",6,1),w("click",function(a){return r._control.onContainerClick(a)}),k(4,vR,1,0,"div",7),f(5,"div",8),k(6,DR,2,2,"div",9),k(7,xR,3,0,"div",10),k(8,wR,3,0,"div",11),f(9,"div",12),k(10,MR,1,1,null,13),oe(11),p(),k(12,IR,3,0,"div",14),k(13,SR,3,0,"div",15),p(),k(14,kR,1,0,"div",16),p(),f(15,"div",17),k(16,TR,2,0,"div",18)(17,RR,5,1,"div",19),p()),i&2){let o;h(2),R("mdc-text-field--filled",!r._hasOutline())("mdc-text-field--outlined",r._hasOutline())("mdc-text-field--no-label",!r._hasFloatingLabel())("mdc-text-field--disabled",r._control.disabled)("mdc-text-field--invalid",r._control.errorState),h(2),T(!r._hasOutline()&&!r._control.disabled?4:-1),h(2),T(r._hasOutline()?6:-1),h(),T(r._hasIconPrefix?7:-1),h(),T(r._hasTextPrefix?8:-1),h(2),T(!r._hasOutline()||r._forceDisplayInfixLabel()?10:-1),h(2),T(r._hasTextSuffix?12:-1),h(),T(r._hasIconSuffix?13:-1),h(),T(r._hasOutline()?-1:14),h(),R("mat-mdc-form-field-subscript-dynamic-size",r.subscriptSizing==="dynamic");let a=r._getSubscriptMessageType();h(),T((o=a)==="error"?16:o==="hint"?17:-1)}},dependencies:[LD,jD,hs,BD,qs],styles:[`.mdc-text-field {
  display: inline-flex;
  align-items: baseline;
  padding: 0 16px;
  position: relative;
  box-sizing: border-box;
  overflow: hidden;
  will-change: opacity, transform, color;
  border-top-left-radius: 4px;
  border-top-right-radius: 4px;
  border-bottom-right-radius: 0;
  border-bottom-left-radius: 0;
}

.mdc-text-field__input {
  width: 100%;
  min-width: 0;
  border: none;
  border-radius: 0;
  background: none;
  padding: 0;
  -moz-appearance: none;
  -webkit-appearance: none;
  height: 28px;
}
.mdc-text-field__input::-webkit-calendar-picker-indicator, .mdc-text-field__input::-webkit-search-cancel-button {
  display: none;
}
.mdc-text-field__input::-ms-clear {
  display: none;
}
.mdc-text-field__input:focus {
  outline: none;
}
.mdc-text-field__input:invalid {
  box-shadow: none;
}
.mdc-text-field__input::placeholder {
  opacity: 0;
}
.mdc-text-field__input::-moz-placeholder {
  opacity: 0;
}
.mdc-text-field__input::-webkit-input-placeholder {
  opacity: 0;
}
.mdc-text-field__input:-ms-input-placeholder {
  opacity: 0;
}
.mdc-text-field--no-label .mdc-text-field__input::placeholder, .mdc-text-field--focused .mdc-text-field__input::placeholder {
  opacity: 1;
}
.mdc-text-field--no-label .mdc-text-field__input::-moz-placeholder, .mdc-text-field--focused .mdc-text-field__input::-moz-placeholder {
  opacity: 1;
}
.mdc-text-field--no-label .mdc-text-field__input::-webkit-input-placeholder, .mdc-text-field--focused .mdc-text-field__input::-webkit-input-placeholder {
  opacity: 1;
}
.mdc-text-field--no-label .mdc-text-field__input:-ms-input-placeholder, .mdc-text-field--focused .mdc-text-field__input:-ms-input-placeholder {
  opacity: 1;
}
.mdc-text-field--disabled:not(.mdc-text-field--no-label) .mdc-text-field__input.mat-mdc-input-disabled-interactive::placeholder {
  opacity: 0;
}
.mdc-text-field--disabled:not(.mdc-text-field--no-label) .mdc-text-field__input.mat-mdc-input-disabled-interactive::-moz-placeholder {
  opacity: 0;
}
.mdc-text-field--disabled:not(.mdc-text-field--no-label) .mdc-text-field__input.mat-mdc-input-disabled-interactive::-webkit-input-placeholder {
  opacity: 0;
}
.mdc-text-field--disabled:not(.mdc-text-field--no-label) .mdc-text-field__input.mat-mdc-input-disabled-interactive:-ms-input-placeholder {
  opacity: 0;
}
.mdc-text-field--outlined .mdc-text-field__input, .mdc-text-field--filled.mdc-text-field--no-label .mdc-text-field__input {
  height: 100%;
}
.mdc-text-field--outlined .mdc-text-field__input {
  display: flex;
  border: none !important;
  background-color: transparent;
}
.mdc-text-field--disabled .mdc-text-field__input {
  pointer-events: auto;
}
.mdc-text-field--filled:not(.mdc-text-field--disabled) .mdc-text-field__input {
  color: var(--mat-form-field-filled-input-text-color, var(--mat-sys-on-surface));
  caret-color: var(--mat-form-field-filled-caret-color, var(--mat-sys-primary));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled) .mdc-text-field__input::placeholder {
  color: var(--mat-form-field-filled-input-text-placeholder-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled) .mdc-text-field__input::-moz-placeholder {
  color: var(--mat-form-field-filled-input-text-placeholder-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled) .mdc-text-field__input::-webkit-input-placeholder {
  color: var(--mat-form-field-filled-input-text-placeholder-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled) .mdc-text-field__input:-ms-input-placeholder {
  color: var(--mat-form-field-filled-input-text-placeholder-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled) .mdc-text-field__input {
  color: var(--mat-form-field-outlined-input-text-color, var(--mat-sys-on-surface));
  caret-color: var(--mat-form-field-outlined-caret-color, var(--mat-sys-primary));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled) .mdc-text-field__input::placeholder {
  color: var(--mat-form-field-outlined-input-text-placeholder-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled) .mdc-text-field__input::-moz-placeholder {
  color: var(--mat-form-field-outlined-input-text-placeholder-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled) .mdc-text-field__input::-webkit-input-placeholder {
  color: var(--mat-form-field-outlined-input-text-placeholder-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled) .mdc-text-field__input:-ms-input-placeholder {
  color: var(--mat-form-field-outlined-input-text-placeholder-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--filled.mdc-text-field--invalid:not(.mdc-text-field--disabled) .mdc-text-field__input {
  caret-color: var(--mat-form-field-filled-error-caret-color, var(--mat-sys-error));
}
.mdc-text-field--outlined.mdc-text-field--invalid:not(.mdc-text-field--disabled) .mdc-text-field__input {
  caret-color: var(--mat-form-field-outlined-error-caret-color, var(--mat-sys-error));
}
.mdc-text-field--filled.mdc-text-field--disabled .mdc-text-field__input {
  color: var(--mat-form-field-filled-disabled-input-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mdc-text-field--outlined.mdc-text-field--disabled .mdc-text-field__input {
  color: var(--mat-form-field-outlined-disabled-input-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
@media (forced-colors: active) {
  .mdc-text-field--disabled .mdc-text-field__input {
    background-color: Window;
  }
}

.mdc-text-field--filled {
  height: 56px;
  border-bottom-right-radius: 0;
  border-bottom-left-radius: 0;
  border-top-left-radius: var(--mat-form-field-filled-container-shape, var(--mat-sys-corner-extra-small));
  border-top-right-radius: var(--mat-form-field-filled-container-shape, var(--mat-sys-corner-extra-small));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled) {
  background-color: var(--mat-form-field-filled-container-color, var(--mat-sys-surface-variant));
}
.mdc-text-field--filled.mdc-text-field--disabled {
  background-color: var(--mat-form-field-filled-disabled-container-color, color-mix(in srgb, var(--mat-sys-on-surface) 4%, transparent));
}

.mdc-text-field--outlined {
  height: 56px;
  overflow: visible;
  padding-right: max(16px, var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small)));
  padding-left: max(16px, var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small)) + 4px);
}
[dir=rtl] .mdc-text-field--outlined {
  padding-right: max(16px, var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small)) + 4px);
  padding-left: max(16px, var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small)));
}

.mdc-floating-label {
  position: absolute;
  left: 0;
  transform-origin: left top;
  line-height: 1.15rem;
  text-align: left;
  text-overflow: ellipsis;
  white-space: nowrap;
  cursor: text;
  overflow: hidden;
  will-change: transform;
}
[dir=rtl] .mdc-floating-label {
  right: 0;
  left: auto;
  transform-origin: right top;
  text-align: right;
}
.mdc-text-field .mdc-floating-label {
  top: 50%;
  transform: translateY(-50%);
  pointer-events: none;
}
.mdc-notched-outline .mdc-floating-label {
  display: inline-block;
  position: relative;
  max-width: 100%;
}
.mdc-text-field--outlined .mdc-floating-label {
  left: 4px;
  right: auto;
}
[dir=rtl] .mdc-text-field--outlined .mdc-floating-label {
  left: auto;
  right: 4px;
}
.mdc-text-field--filled .mdc-floating-label {
  left: 16px;
  right: auto;
}
[dir=rtl] .mdc-text-field--filled .mdc-floating-label {
  left: auto;
  right: 16px;
}
.mdc-text-field--disabled .mdc-floating-label {
  cursor: default;
}
@media (forced-colors: active) {
  .mdc-text-field--disabled .mdc-floating-label {
    z-index: 1;
  }
}
.mdc-text-field--filled.mdc-text-field--no-label .mdc-floating-label {
  display: none;
}
.mdc-text-field--filled:not(.mdc-text-field--disabled) .mdc-floating-label {
  color: var(--mat-form-field-filled-label-text-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled).mdc-text-field--focused .mdc-floating-label {
  color: var(--mat-form-field-filled-focus-label-text-color, var(--mat-sys-primary));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled):not(.mdc-text-field--focused):hover .mdc-floating-label {
  color: var(--mat-form-field-filled-hover-label-text-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--filled.mdc-text-field--disabled .mdc-floating-label {
  color: var(--mat-form-field-filled-disabled-label-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled).mdc-text-field--invalid .mdc-floating-label {
  color: var(--mat-form-field-filled-error-label-text-color, var(--mat-sys-error));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled).mdc-text-field--invalid.mdc-text-field--focused .mdc-floating-label {
  color: var(--mat-form-field-filled-error-focus-label-text-color, var(--mat-sys-error));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled).mdc-text-field--invalid:not(.mdc-text-field--disabled):hover .mdc-floating-label {
  color: var(--mat-form-field-filled-error-hover-label-text-color, var(--mat-sys-on-error-container));
}
.mdc-text-field--filled .mdc-floating-label {
  font-family: var(--mat-form-field-filled-label-text-font, var(--mat-sys-body-large-font));
  font-size: var(--mat-form-field-filled-label-text-size, var(--mat-sys-body-large-size));
  font-weight: var(--mat-form-field-filled-label-text-weight, var(--mat-sys-body-large-weight));
  letter-spacing: var(--mat-form-field-filled-label-text-tracking, var(--mat-sys-body-large-tracking));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled) .mdc-floating-label {
  color: var(--mat-form-field-outlined-label-text-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled).mdc-text-field--focused .mdc-floating-label {
  color: var(--mat-form-field-outlined-focus-label-text-color, var(--mat-sys-primary));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled):not(.mdc-text-field--focused):hover .mdc-floating-label {
  color: var(--mat-form-field-outlined-hover-label-text-color, var(--mat-sys-on-surface));
}
.mdc-text-field--outlined.mdc-text-field--disabled .mdc-floating-label {
  color: var(--mat-form-field-outlined-disabled-label-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled).mdc-text-field--invalid .mdc-floating-label {
  color: var(--mat-form-field-outlined-error-label-text-color, var(--mat-sys-error));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled).mdc-text-field--invalid.mdc-text-field--focused .mdc-floating-label {
  color: var(--mat-form-field-outlined-error-focus-label-text-color, var(--mat-sys-error));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled).mdc-text-field--invalid:not(.mdc-text-field--disabled):hover .mdc-floating-label {
  color: var(--mat-form-field-outlined-error-hover-label-text-color, var(--mat-sys-on-error-container));
}
.mdc-text-field--outlined .mdc-floating-label {
  font-family: var(--mat-form-field-outlined-label-text-font, var(--mat-sys-body-large-font));
  font-size: var(--mat-form-field-outlined-label-text-size, var(--mat-sys-body-large-size));
  font-weight: var(--mat-form-field-outlined-label-text-weight, var(--mat-sys-body-large-weight));
  letter-spacing: var(--mat-form-field-outlined-label-text-tracking, var(--mat-sys-body-large-tracking));
}

.mdc-floating-label--float-above {
  cursor: auto;
  transform: translateY(-106%) scale(0.75);
}
.mdc-text-field--filled .mdc-floating-label--float-above {
  transform: translateY(-106%) scale(0.75);
}
.mdc-text-field--outlined .mdc-floating-label--float-above {
  transform: translateY(-37.25px) scale(1);
  font-size: 0.75rem;
}
.mdc-notched-outline .mdc-floating-label--float-above {
  text-overflow: clip;
}
.mdc-notched-outline--upgraded .mdc-floating-label--float-above {
  max-width: 133.3333333333%;
}
.mdc-text-field--outlined.mdc-notched-outline--upgraded .mdc-floating-label--float-above, .mdc-text-field--outlined .mdc-notched-outline--upgraded .mdc-floating-label--float-above {
  transform: translateY(-34.75px) scale(0.75);
}
.mdc-text-field--outlined.mdc-notched-outline--upgraded .mdc-floating-label--float-above, .mdc-text-field--outlined .mdc-notched-outline--upgraded .mdc-floating-label--float-above {
  font-size: 1rem;
}

.mdc-floating-label--required:not(.mdc-floating-label--hide-required-marker)::after {
  margin-left: 1px;
  margin-right: 0;
  content: "*";
}
[dir=rtl] .mdc-floating-label--required:not(.mdc-floating-label--hide-required-marker)::after {
  margin-left: 0;
  margin-right: 1px;
}

.mdc-notched-outline {
  display: flex;
  position: absolute;
  top: 0;
  right: 0;
  left: 0;
  box-sizing: border-box;
  width: 100%;
  max-width: 100%;
  height: 100%;
  text-align: left;
  pointer-events: none;
}
[dir=rtl] .mdc-notched-outline {
  text-align: right;
}
.mdc-text-field--outlined .mdc-notched-outline {
  z-index: 1;
}

.mat-mdc-notch-piece {
  box-sizing: border-box;
  height: 100%;
  pointer-events: none;
  border: none;
  border-top: 1px solid;
  border-bottom: 1px solid;
}
.mdc-text-field--focused .mat-mdc-notch-piece {
  border-width: 2px;
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled) .mat-mdc-notch-piece {
  border-color: var(--mat-form-field-outlined-outline-color, var(--mat-sys-outline));
  border-width: var(--mat-form-field-outlined-outline-width, 1px);
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled):not(.mdc-text-field--focused):hover .mat-mdc-notch-piece {
  border-color: var(--mat-form-field-outlined-hover-outline-color, var(--mat-sys-on-surface));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled).mdc-text-field--focused .mat-mdc-notch-piece {
  border-color: var(--mat-form-field-outlined-focus-outline-color, var(--mat-sys-primary));
}
.mdc-text-field--outlined.mdc-text-field--disabled .mat-mdc-notch-piece {
  border-color: var(--mat-form-field-outlined-disabled-outline-color, color-mix(in srgb, var(--mat-sys-on-surface) 12%, transparent));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled).mdc-text-field--invalid .mat-mdc-notch-piece {
  border-color: var(--mat-form-field-outlined-error-outline-color, var(--mat-sys-error));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled).mdc-text-field--invalid:not(.mdc-text-field--focused):hover .mdc-notched-outline .mat-mdc-notch-piece {
  border-color: var(--mat-form-field-outlined-error-hover-outline-color, var(--mat-sys-on-error-container));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled).mdc-text-field--invalid.mdc-text-field--focused .mat-mdc-notch-piece {
  border-color: var(--mat-form-field-outlined-error-focus-outline-color, var(--mat-sys-error));
}
.mdc-text-field--outlined:not(.mdc-text-field--disabled).mdc-text-field--focused .mdc-notched-outline .mat-mdc-notch-piece {
  border-width: var(--mat-form-field-outlined-focus-outline-width, 2px);
}

.mdc-notched-outline__leading {
  border-left: 1px solid;
  border-right: none;
  border-top-right-radius: 0;
  border-bottom-right-radius: 0;
  border-top-left-radius: var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small));
  border-bottom-left-radius: var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small));
}
.mdc-text-field--outlined .mdc-notched-outline .mdc-notched-outline__leading {
  width: max(12px, var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small)));
}
[dir=rtl] .mdc-notched-outline__leading {
  border-left: none;
  border-right: 1px solid;
  border-bottom-left-radius: 0;
  border-top-left-radius: 0;
  border-top-right-radius: var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small));
  border-bottom-right-radius: var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small));
}

.mdc-notched-outline__trailing {
  flex-grow: 1;
  border-left: none;
  border-right: 1px solid;
  border-top-left-radius: 0;
  border-bottom-left-radius: 0;
  border-top-right-radius: var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small));
  border-bottom-right-radius: var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small));
}
[dir=rtl] .mdc-notched-outline__trailing {
  border-left: 1px solid;
  border-right: none;
  border-top-right-radius: 0;
  border-bottom-right-radius: 0;
  border-top-left-radius: var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small));
  border-bottom-left-radius: var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small));
}

.mdc-notched-outline__notch {
  flex: 0 0 auto;
  width: auto;
}
.mdc-text-field--outlined .mdc-notched-outline .mdc-notched-outline__notch {
  max-width: min(var(--mat-form-field-notch-max-width, 100%), calc(100% - max(12px, var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small))) * 2));
}
.mdc-text-field--outlined .mdc-notched-outline--notched .mdc-notched-outline__notch {
  max-width: min(100%, calc(100% - max(12px, var(--mat-form-field-outlined-container-shape, var(--mat-sys-corner-extra-small))) * 2));
}
.mdc-text-field--outlined .mdc-notched-outline--notched .mdc-notched-outline__notch {
  padding-top: 1px;
}
.mdc-text-field--focused.mdc-text-field--outlined .mdc-notched-outline--notched .mdc-notched-outline__notch {
  padding-top: 2px;
}
.mdc-notched-outline--notched .mdc-notched-outline__notch {
  padding-left: 0;
  padding-right: 8px;
  border-top: none;
}
[dir=rtl] .mdc-notched-outline--notched .mdc-notched-outline__notch {
  padding-left: 8px;
  padding-right: 0;
}
.mdc-notched-outline--no-label .mdc-notched-outline__notch {
  display: none;
}

.mdc-line-ripple::before, .mdc-line-ripple::after {
  position: absolute;
  bottom: 0;
  left: 0;
  width: 100%;
  border-bottom-style: solid;
  content: "";
}
.mdc-line-ripple::before {
  z-index: 1;
  border-bottom-width: var(--mat-form-field-filled-active-indicator-height, 1px);
}
.mdc-text-field--filled:not(.mdc-text-field--disabled) .mdc-line-ripple::before {
  border-bottom-color: var(--mat-form-field-filled-active-indicator-color, var(--mat-sys-on-surface-variant));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled):not(.mdc-text-field--focused):hover .mdc-line-ripple::before {
  border-bottom-color: var(--mat-form-field-filled-hover-active-indicator-color, var(--mat-sys-on-surface));
}
.mdc-text-field--filled.mdc-text-field--disabled .mdc-line-ripple::before {
  border-bottom-color: var(--mat-form-field-filled-disabled-active-indicator-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled).mdc-text-field--invalid .mdc-line-ripple::before {
  border-bottom-color: var(--mat-form-field-filled-error-active-indicator-color, var(--mat-sys-error));
}
.mdc-text-field--filled:not(.mdc-text-field--disabled).mdc-text-field--invalid:not(.mdc-text-field--focused):hover .mdc-line-ripple::before {
  border-bottom-color: var(--mat-form-field-filled-error-hover-active-indicator-color, var(--mat-sys-on-error-container));
}
.mdc-line-ripple::after {
  transform: scaleX(0);
  opacity: 0;
  z-index: 2;
}
.mdc-text-field--filled .mdc-line-ripple::after {
  border-bottom-width: var(--mat-form-field-filled-focus-active-indicator-height, 2px);
}
.mdc-text-field--filled:not(.mdc-text-field--disabled) .mdc-line-ripple::after {
  border-bottom-color: var(--mat-form-field-filled-focus-active-indicator-color, var(--mat-sys-primary));
}
.mdc-text-field--filled.mdc-text-field--invalid:not(.mdc-text-field--disabled) .mdc-line-ripple::after {
  border-bottom-color: var(--mat-form-field-filled-error-focus-active-indicator-color, var(--mat-sys-error));
}

.mdc-line-ripple--active::after {
  transform: scaleX(1);
  opacity: 1;
}

.mdc-line-ripple--deactivating::after {
  opacity: 0;
}

.mdc-text-field--disabled {
  pointer-events: none;
}

.mat-mdc-form-field-textarea-control {
  vertical-align: middle;
  resize: vertical;
  box-sizing: border-box;
  height: auto;
  margin: 0;
  padding: 0;
  border: none;
  overflow: auto;
}

.mat-mdc-form-field-input-control.mat-mdc-form-field-input-control {
  -moz-osx-font-smoothing: grayscale;
  -webkit-font-smoothing: antialiased;
  font: inherit;
  letter-spacing: inherit;
  text-decoration: inherit;
  text-transform: inherit;
  border: none;
}

.mat-mdc-form-field .mat-mdc-floating-label.mdc-floating-label {
  -moz-osx-font-smoothing: grayscale;
  -webkit-font-smoothing: antialiased;
  line-height: normal;
  pointer-events: all;
  will-change: auto;
}

.mat-mdc-form-field:not(.mat-form-field-disabled) .mat-mdc-floating-label.mdc-floating-label {
  cursor: inherit;
}

.mdc-text-field--no-label:not(.mdc-text-field--textarea) .mat-mdc-form-field-input-control.mdc-text-field__input,
.mat-mdc-text-field-wrapper .mat-mdc-form-field-input-control {
  height: auto;
}

.mat-mdc-text-field-wrapper .mat-mdc-form-field-input-control.mdc-text-field__input[type=color] {
  height: 23px;
}

.mat-mdc-text-field-wrapper {
  height: auto;
  flex: auto;
  will-change: auto;
}

.mat-mdc-form-field-has-icon-prefix .mat-mdc-text-field-wrapper {
  padding-left: 0;
  --mat-mdc-form-field-label-offset-x: -16px;
}

.mat-mdc-form-field-has-icon-suffix .mat-mdc-text-field-wrapper {
  padding-right: 0;
}

[dir=rtl] .mat-mdc-text-field-wrapper {
  padding-left: 16px;
  padding-right: 16px;
}
[dir=rtl] .mat-mdc-form-field-has-icon-suffix .mat-mdc-text-field-wrapper {
  padding-left: 0;
}
[dir=rtl] .mat-mdc-form-field-has-icon-prefix .mat-mdc-text-field-wrapper {
  padding-right: 0;
}

.mat-form-field-disabled .mdc-text-field__input::placeholder {
  color: var(--mat-form-field-disabled-input-text-placeholder-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-form-field-disabled .mdc-text-field__input::-moz-placeholder {
  color: var(--mat-form-field-disabled-input-text-placeholder-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-form-field-disabled .mdc-text-field__input::-webkit-input-placeholder {
  color: var(--mat-form-field-disabled-input-text-placeholder-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-form-field-disabled .mdc-text-field__input:-ms-input-placeholder {
  color: var(--mat-form-field-disabled-input-text-placeholder-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}

.mat-mdc-form-field-label-always-float .mdc-text-field__input::placeholder {
  transition-delay: 40ms;
  transition-duration: 110ms;
  opacity: 1;
}

.mat-mdc-text-field-wrapper .mat-mdc-form-field-infix .mat-mdc-floating-label {
  left: auto;
  right: auto;
}

.mat-mdc-text-field-wrapper.mdc-text-field--outlined .mdc-text-field__input {
  display: inline-block;
}

.mat-mdc-form-field .mat-mdc-text-field-wrapper.mdc-text-field .mdc-notched-outline__notch {
  padding-top: 0;
}

.mat-mdc-form-field.mat-mdc-form-field.mat-mdc-form-field.mat-mdc-form-field.mat-mdc-form-field.mat-mdc-form-field .mdc-notched-outline__notch {
  border-left: 1px solid transparent;
}

[dir=rtl] .mat-mdc-form-field.mat-mdc-form-field.mat-mdc-form-field.mat-mdc-form-field.mat-mdc-form-field.mat-mdc-form-field .mdc-notched-outline__notch {
  border-left: none;
  border-right: 1px solid transparent;
}

.mat-mdc-form-field-infix {
  min-height: var(--mat-form-field-container-height, 56px);
  padding-top: var(--mat-form-field-filled-with-label-container-padding-top, 24px);
  padding-bottom: var(--mat-form-field-filled-with-label-container-padding-bottom, 8px);
}
.mdc-text-field--outlined .mat-mdc-form-field-infix, .mdc-text-field--no-label .mat-mdc-form-field-infix {
  padding-top: var(--mat-form-field-container-vertical-padding, 16px);
  padding-bottom: var(--mat-form-field-container-vertical-padding, 16px);
}

.mat-mdc-text-field-wrapper .mat-mdc-form-field-flex .mat-mdc-floating-label {
  top: calc(var(--mat-form-field-container-height, 56px) / 2);
}

.mdc-text-field--filled .mat-mdc-floating-label {
  display: var(--mat-form-field-filled-label-display, block);
}

.mat-mdc-text-field-wrapper.mdc-text-field--outlined .mdc-notched-outline--upgraded .mdc-floating-label--float-above {
  --mat-mdc-form-field-label-transform: translateY(calc(calc(6.75px + var(--mat-form-field-container-height, 56px) / 2) * -1))
    scale(var(--mat-mdc-form-field-floating-label-scale, 0.75));
  transform: var(--mat-mdc-form-field-label-transform);
}

@keyframes _mat-form-field-subscript-animation {
  from {
    opacity: 0;
    transform: translateY(-5px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}
.mat-mdc-form-field-subscript-wrapper {
  box-sizing: border-box;
  width: 100%;
  position: relative;
}

.mat-mdc-form-field-hint-wrapper,
.mat-mdc-form-field-error-wrapper {
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  padding: 0 16px;
  opacity: 1;
  transform: translateY(0);
  animation: _mat-form-field-subscript-animation 0ms cubic-bezier(0.55, 0, 0.55, 0.2);
}

.mat-mdc-form-field-subscript-dynamic-size .mat-mdc-form-field-hint-wrapper,
.mat-mdc-form-field-subscript-dynamic-size .mat-mdc-form-field-error-wrapper {
  position: static;
}

.mat-mdc-form-field-bottom-align::before {
  content: "";
  display: inline-block;
  height: 16px;
}

.mat-mdc-form-field-bottom-align.mat-mdc-form-field-subscript-dynamic-size::before {
  content: unset;
}

.mat-mdc-form-field-hint-end {
  order: 1;
}

.mat-mdc-form-field-hint-wrapper {
  display: flex;
}

.mat-mdc-form-field-hint-spacer {
  flex: 1 0 1em;
}

.mat-mdc-form-field-error {
  display: block;
  color: var(--mat-form-field-error-text-color, var(--mat-sys-error));
}

.mat-mdc-form-field-subscript-wrapper,
.mat-mdc-form-field-bottom-align::before {
  -moz-osx-font-smoothing: grayscale;
  -webkit-font-smoothing: antialiased;
  font-family: var(--mat-form-field-subscript-text-font, var(--mat-sys-body-small-font));
  line-height: var(--mat-form-field-subscript-text-line-height, var(--mat-sys-body-small-line-height));
  font-size: var(--mat-form-field-subscript-text-size, var(--mat-sys-body-small-size));
  letter-spacing: var(--mat-form-field-subscript-text-tracking, var(--mat-sys-body-small-tracking));
  font-weight: var(--mat-form-field-subscript-text-weight, var(--mat-sys-body-small-weight));
}

.mat-mdc-form-field-focus-overlay {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  opacity: 0;
  pointer-events: none;
  background-color: var(--mat-form-field-state-layer-color, var(--mat-sys-on-surface));
}
.mat-mdc-text-field-wrapper:hover .mat-mdc-form-field-focus-overlay {
  opacity: var(--mat-form-field-hover-state-layer-opacity, var(--mat-sys-hover-state-layer-opacity));
}
.mat-mdc-form-field.mat-focused .mat-mdc-form-field-focus-overlay {
  opacity: var(--mat-form-field-focus-state-layer-opacity, 0);
}

select.mat-mdc-form-field-input-control {
  -moz-appearance: none;
  -webkit-appearance: none;
  background-color: transparent;
  display: inline-flex;
  box-sizing: border-box;
}
select.mat-mdc-form-field-input-control:not(:disabled) {
  cursor: pointer;
}
select.mat-mdc-form-field-input-control:not(.mat-mdc-native-select-inline) option {
  color: var(--mat-form-field-select-option-text-color, var(--mat-sys-neutral10));
}
select.mat-mdc-form-field-input-control:not(.mat-mdc-native-select-inline) option:disabled {
  color: var(--mat-form-field-select-disabled-option-text-color, color-mix(in srgb, var(--mat-sys-neutral10) 38%, transparent));
}

.mat-mdc-form-field-type-mat-native-select .mat-mdc-form-field-infix::after {
  content: "";
  width: 0;
  height: 0;
  border-left: 5px solid transparent;
  border-right: 5px solid transparent;
  border-top: 5px solid;
  position: absolute;
  right: 0;
  top: 50%;
  margin-top: -2.5px;
  pointer-events: none;
  color: var(--mat-form-field-enabled-select-arrow-color, var(--mat-sys-on-surface-variant));
}
[dir=rtl] .mat-mdc-form-field-type-mat-native-select .mat-mdc-form-field-infix::after {
  right: auto;
  left: 0;
}
.mat-mdc-form-field-type-mat-native-select.mat-focused .mat-mdc-form-field-infix::after {
  color: var(--mat-form-field-focus-select-arrow-color, var(--mat-sys-primary));
}
.mat-mdc-form-field-type-mat-native-select.mat-form-field-disabled .mat-mdc-form-field-infix::after {
  color: var(--mat-form-field-disabled-select-arrow-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-mdc-form-field-type-mat-native-select .mat-mdc-form-field-input-control {
  padding-right: 15px;
}
[dir=rtl] .mat-mdc-form-field-type-mat-native-select .mat-mdc-form-field-input-control {
  padding-right: 0;
  padding-left: 15px;
}

@media (forced-colors: active) {
  .mat-form-field-appearance-fill .mat-mdc-text-field-wrapper {
    outline: solid 1px;
  }
}
@media (forced-colors: active) {
  .mat-form-field-appearance-fill.mat-form-field-disabled .mat-mdc-text-field-wrapper {
    outline-color: GrayText;
  }
}

@media (forced-colors: active) {
  .mat-form-field-appearance-fill.mat-focused .mat-mdc-text-field-wrapper {
    outline: dashed 3px;
  }
}

@media (forced-colors: active) {
  .mat-mdc-form-field.mat-focused .mdc-notched-outline {
    border: dashed 3px;
  }
}

.mat-mdc-form-field-input-control[type=date], .mat-mdc-form-field-input-control[type=datetime], .mat-mdc-form-field-input-control[type=datetime-local], .mat-mdc-form-field-input-control[type=month], .mat-mdc-form-field-input-control[type=week], .mat-mdc-form-field-input-control[type=time] {
  line-height: 1;
}
.mat-mdc-form-field-input-control::-webkit-datetime-edit {
  line-height: 1;
  padding: 0;
  margin-bottom: -2px;
}

.mat-mdc-form-field {
  --mat-mdc-form-field-floating-label-scale: 0.75;
  display: inline-flex;
  flex-direction: column;
  min-width: 0;
  text-align: left;
  -moz-osx-font-smoothing: grayscale;
  -webkit-font-smoothing: antialiased;
  font-family: var(--mat-form-field-container-text-font, var(--mat-sys-body-large-font));
  line-height: var(--mat-form-field-container-text-line-height, var(--mat-sys-body-large-line-height));
  font-size: var(--mat-form-field-container-text-size, var(--mat-sys-body-large-size));
  letter-spacing: var(--mat-form-field-container-text-tracking, var(--mat-sys-body-large-tracking));
  font-weight: var(--mat-form-field-container-text-weight, var(--mat-sys-body-large-weight));
}
.mat-mdc-form-field .mdc-text-field--outlined .mdc-floating-label--float-above {
  font-size: calc(var(--mat-form-field-outlined-label-text-populated-size) * var(--mat-mdc-form-field-floating-label-scale));
}
.mat-mdc-form-field .mdc-text-field--outlined .mdc-notched-outline--upgraded .mdc-floating-label--float-above {
  font-size: var(--mat-form-field-outlined-label-text-populated-size);
}
[dir=rtl] .mat-mdc-form-field {
  text-align: right;
}

.mat-mdc-form-field-flex {
  display: inline-flex;
  align-items: baseline;
  box-sizing: border-box;
  width: 100%;
}

.mat-mdc-text-field-wrapper {
  width: 100%;
  z-index: 0;
}

.mat-mdc-form-field-icon-prefix,
.mat-mdc-form-field-icon-suffix {
  align-self: center;
  line-height: 0;
  pointer-events: auto;
  position: relative;
  z-index: 1;
}
.mat-mdc-form-field-icon-prefix > .mat-icon,
.mat-mdc-form-field-icon-suffix > .mat-icon {
  padding: 0 12px;
  box-sizing: content-box;
}

.mat-mdc-form-field-icon-prefix {
  color: var(--mat-form-field-leading-icon-color, var(--mat-sys-on-surface-variant));
}
.mat-form-field-disabled .mat-mdc-form-field-icon-prefix {
  color: var(--mat-form-field-disabled-leading-icon-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}

.mat-mdc-form-field-icon-suffix {
  color: var(--mat-form-field-trailing-icon-color, var(--mat-sys-on-surface-variant));
}
.mat-form-field-disabled .mat-mdc-form-field-icon-suffix {
  color: var(--mat-form-field-disabled-trailing-icon-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-form-field-invalid .mat-mdc-form-field-icon-suffix {
  color: var(--mat-form-field-error-trailing-icon-color, var(--mat-sys-error));
}
.mat-form-field-invalid:not(.mat-focused):not(.mat-form-field-disabled) .mat-mdc-text-field-wrapper:hover .mat-mdc-form-field-icon-suffix {
  color: var(--mat-form-field-error-hover-trailing-icon-color, var(--mat-sys-on-error-container));
}
.mat-form-field-invalid.mat-focused .mat-mdc-text-field-wrapper .mat-mdc-form-field-icon-suffix {
  color: var(--mat-form-field-error-focus-trailing-icon-color, var(--mat-sys-error));
}

.mat-mdc-form-field-icon-prefix,
[dir=rtl] .mat-mdc-form-field-icon-suffix {
  padding: 0 4px 0 0;
}

.mat-mdc-form-field-icon-suffix,
[dir=rtl] .mat-mdc-form-field-icon-prefix {
  padding: 0 0 0 4px;
}

.mat-mdc-form-field-subscript-wrapper .mat-icon,
.mat-mdc-form-field label .mat-icon {
  width: 1em;
  height: 1em;
  font-size: inherit;
}

.mat-mdc-form-field-infix {
  flex: auto;
  min-width: 0;
  width: 180px;
  position: relative;
  box-sizing: border-box;
}
.mat-mdc-form-field-infix:has(textarea[cols]) {
  width: auto;
}

.mat-mdc-form-field .mdc-notched-outline__notch {
  margin-left: -1px;
  -webkit-clip-path: inset(-9em -999em -9em 1px);
  clip-path: inset(-9em -999em -9em 1px);
}
[dir=rtl] .mat-mdc-form-field .mdc-notched-outline__notch {
  margin-left: 0;
  margin-right: -1px;
  -webkit-clip-path: inset(-9em 1px -9em -999em);
  clip-path: inset(-9em 1px -9em -999em);
}

.mat-mdc-form-field.mat-form-field-animations-enabled .mdc-floating-label {
  transition: transform 150ms cubic-bezier(0.4, 0, 0.2, 1), color 150ms cubic-bezier(0.4, 0, 0.2, 1);
}
.mat-mdc-form-field.mat-form-field-animations-enabled .mdc-text-field__input {
  transition: opacity 150ms cubic-bezier(0.4, 0, 0.2, 1);
}
.mat-mdc-form-field.mat-form-field-animations-enabled .mdc-text-field__input::placeholder {
  transition: opacity 67ms cubic-bezier(0.4, 0, 0.2, 1);
}
.mat-mdc-form-field.mat-form-field-animations-enabled .mdc-text-field__input::-moz-placeholder {
  transition: opacity 67ms cubic-bezier(0.4, 0, 0.2, 1);
}
.mat-mdc-form-field.mat-form-field-animations-enabled .mdc-text-field__input::-webkit-input-placeholder {
  transition: opacity 67ms cubic-bezier(0.4, 0, 0.2, 1);
}
.mat-mdc-form-field.mat-form-field-animations-enabled .mdc-text-field__input:-ms-input-placeholder {
  transition: opacity 67ms cubic-bezier(0.4, 0, 0.2, 1);
}
.mat-mdc-form-field.mat-form-field-animations-enabled.mdc-text-field--no-label .mdc-text-field__input::placeholder, .mat-mdc-form-field.mat-form-field-animations-enabled.mdc-text-field--focused .mdc-text-field__input::placeholder {
  transition-delay: 40ms;
  transition-duration: 110ms;
}
.mat-mdc-form-field.mat-form-field-animations-enabled.mdc-text-field--no-label .mdc-text-field__input::-moz-placeholder, .mat-mdc-form-field.mat-form-field-animations-enabled.mdc-text-field--focused .mdc-text-field__input::-moz-placeholder {
  transition-delay: 40ms;
  transition-duration: 110ms;
}
.mat-mdc-form-field.mat-form-field-animations-enabled.mdc-text-field--no-label .mdc-text-field__input::-webkit-input-placeholder, .mat-mdc-form-field.mat-form-field-animations-enabled.mdc-text-field--focused .mdc-text-field__input::-webkit-input-placeholder {
  transition-delay: 40ms;
  transition-duration: 110ms;
}
.mat-mdc-form-field.mat-form-field-animations-enabled.mdc-text-field--no-label .mdc-text-field__input:-ms-input-placeholder, .mat-mdc-form-field.mat-form-field-animations-enabled.mdc-text-field--focused .mdc-text-field__input:-ms-input-placeholder {
  transition-delay: 40ms;
  transition-duration: 110ms;
}
.mat-mdc-form-field.mat-form-field-animations-enabled .mdc-text-field--filled:not(.mdc-ripple-upgraded):focus .mdc-text-field__ripple::before {
  transition-duration: 75ms;
}
.mat-mdc-form-field.mat-form-field-animations-enabled .mdc-line-ripple::after {
  transition: transform 180ms cubic-bezier(0.4, 0, 0.2, 1), opacity 180ms cubic-bezier(0.4, 0, 0.2, 1);
}
.mat-mdc-form-field.mat-form-field-animations-enabled .mat-mdc-form-field-hint-wrapper,
.mat-mdc-form-field.mat-form-field-animations-enabled .mat-mdc-form-field-error-wrapper {
  animation-duration: 300ms;
}

.mdc-notched-outline .mdc-floating-label {
  max-width: calc(100% + 1px);
}

.mdc-notched-outline--upgraded .mdc-floating-label--float-above {
  max-width: calc(133.3333333333% + 1px);
}
`],encapsulation:2,changeDetection:0})}return t})();var Ln=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[Id,Ji,he]})}return t})();var BR=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["ng-component"]],hostAttrs:["cdk-text-field-style-loader",""],decls:0,vars:0,template:function(i,r){},styles:[`textarea.cdk-textarea-autosize {
  resize: none;
}

textarea.cdk-textarea-autosize-measuring {
  padding: 2px 0 !important;
  box-sizing: content-box !important;
  height: auto !important;
  overflow: hidden !important;
}

textarea.cdk-textarea-autosize-measuring-firefox {
  padding: 2px 0 !important;
  box-sizing: content-box !important;
  height: 0 !important;
}

@keyframes cdk-text-field-autofill-start { /*!*/ }
@keyframes cdk-text-field-autofill-end { /*!*/ }
.cdk-text-field-autofill-monitored:-webkit-autofill {
  animation: cdk-text-field-autofill-start 0s 1ms;
}

.cdk-text-field-autofill-monitored:not(:-webkit-autofill) {
  animation: cdk-text-field-autofill-end 0s 1ms;
}
`],encapsulation:2,changeDetection:0})}return t})(),jR={passive:!0},WD=(()=>{class t{_platform=c(pe);_ngZone=c(j);_renderer=c(Qe).createRenderer(null,null);_styleLoader=c(Ne);_monitoredElements=new Map;constructor(){}monitor(e){if(!this._platform.isBrowser)return dr;this._styleLoader.load(BR);let i=Gt(e),r=this._monitoredElements.get(i);if(r)return r.subject;let o=new M,a="cdk-text-field-autofilled",s=d=>{d.animationName==="cdk-text-field-autofill-start"&&!i.classList.contains(a)?(i.classList.add(a),this._ngZone.run(()=>o.next({target:d.target,isAutofilled:!0}))):d.animationName==="cdk-text-field-autofill-end"&&i.classList.contains(a)&&(i.classList.remove(a),this._ngZone.run(()=>o.next({target:d.target,isAutofilled:!1})))},l=this._ngZone.runOutsideAngular(()=>(i.classList.add("cdk-text-field-autofill-monitored"),this._renderer.listen(i,"animationstart",s,jR)));return this._monitoredElements.set(i,{subject:o,unlisten:l}),o}stopMonitoring(e){let i=Gt(e),r=this._monitoredElements.get(i);r&&(r.unlisten(),r.subject.complete(),i.classList.remove("cdk-text-field-autofill-monitored"),i.classList.remove("cdk-text-field-autofilled"),this._monitoredElements.delete(i))}ngOnDestroy(){this._monitoredElements.forEach((e,i)=>this.stopMonitoring(i))}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var GD=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({})}return t})();var YD=new y("MAT_INPUT_VALUE_ACCESSOR");var du=(()=>{class t{isErrorState(e,i){return!!(e&&e.invalid&&(e.touched||i&&i.submitted))}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var la=class{_defaultMatcher;ngControl;_parentFormGroup;_parentForm;_stateChanges;errorState=!1;matcher;constructor(n,e,i,r,o){this._defaultMatcher=n,this.ngControl=e,this._parentFormGroup=i,this._parentForm=r,this._stateChanges=o}updateErrorState(){let n=this.errorState,e=this._parentFormGroup||this._parentForm,i=this.matcher||this._defaultMatcher,r=this.ngControl?this.ngControl.control:null,o=i?.isErrorState(r,e)??!1;o!==n&&(this.errorState=o,this._stateChanges.next())}};var HR=["button","checkbox","file","hidden","image","radio","range","reset","submit"],UR=new y("MAT_INPUT_CONFIG"),uu=(()=>{class t{_elementRef=c(P);_platform=c(pe);ngControl=c(Fn,{optional:!0,self:!0});_autofillMonitor=c(WD);_ngZone=c(j);_formField=c(Ks,{optional:!0});_renderer=c(Re);_uid=c(De).getId("mat-input-");_previousNativeValue;_inputValueAccessor;_signalBasedValueAccessor;_previousPlaceholder=null;_errorStateTracker;_config=c(UR,{optional:!0});_cleanupIosKeyup;_cleanupWebkitWheel;_isServer=!1;_isNativeSelect=!1;_isTextarea=!1;_isInFormField=!1;focused=!1;stateChanges=new M;controlType="mat-input";autofilled=!1;get disabled(){return this._disabled}set disabled(e){this._disabled=hi(e),this.focused&&(this.focused=!1,this.stateChanges.next())}_disabled=!1;get id(){return this._id}set id(e){this._id=e||this._uid}_id;placeholder;name;get required(){return this._required??this.ngControl?.control?.hasValidator(na.required)??!1}set required(e){this._required=hi(e)}_required;get type(){return this._type}set type(e){this._type=e||"text",this._validateType(),!this._isTextarea&&Qh().has(this._type)&&(this._elementRef.nativeElement.type=this._type)}_type="text";get errorStateMatcher(){return this._errorStateTracker.matcher}set errorStateMatcher(e){this._errorStateTracker.matcher=e}userAriaDescribedBy;get value(){return this._signalBasedValueAccessor?this._signalBasedValueAccessor.value():this._inputValueAccessor.value}set value(e){e!==this.value&&(this._signalBasedValueAccessor?this._signalBasedValueAccessor.value.set(e):this._inputValueAccessor.value=e,this.stateChanges.next())}get readonly(){return this._readonly}set readonly(e){this._readonly=hi(e)}_readonly=!1;disabledInteractive;get errorState(){return this._errorStateTracker.errorState}set errorState(e){this._errorStateTracker.errorState=e}_neverEmptyInputTypes=["date","datetime","datetime-local","month","time","week"].filter(e=>Qh().has(e));constructor(){let e=c(zs,{optional:!0}),i=c(Kr,{optional:!0}),r=c(du),o=c(YD,{optional:!0,self:!0}),a=this._elementRef.nativeElement,s=a.nodeName.toLowerCase();o?Yn(o.value)?this._signalBasedValueAccessor=o:this._inputValueAccessor=o:this._inputValueAccessor=a,this._previousNativeValue=this.value,this.id=this.id,this._platform.IOS&&this._ngZone.runOutsideAngular(()=>{this._cleanupIosKeyup=this._renderer.listen(a,"keyup",this._iOSKeyupListener)}),this._errorStateTracker=new la(r,this.ngControl,i,e,this.stateChanges),this._isServer=!this._platform.isBrowser,this._isNativeSelect=s==="select",this._isTextarea=s==="textarea",this._isInFormField=!!this._formField,this.disabledInteractive=this._config?.disabledInteractive||!1,this._isNativeSelect&&(this.controlType=a.multiple?"mat-native-select-multiple":"mat-native-select"),this._signalBasedValueAccessor&&xt(()=>{this._signalBasedValueAccessor.value(),this.stateChanges.next()})}ngAfterViewInit(){this._platform.isBrowser&&this._autofillMonitor.monitor(this._elementRef.nativeElement).subscribe(e=>{this.autofilled=e.isAutofilled,this.stateChanges.next()})}ngOnChanges(){this.stateChanges.next()}ngOnDestroy(){this.stateChanges.complete(),this._platform.isBrowser&&this._autofillMonitor.stopMonitoring(this._elementRef.nativeElement),this._cleanupIosKeyup?.(),this._cleanupWebkitWheel?.()}ngDoCheck(){this.ngControl&&(this.updateErrorState(),this.ngControl.disabled!==null&&this.ngControl.disabled!==this.disabled&&(this.disabled=this.ngControl.disabled,this.stateChanges.next())),this._dirtyCheckNativeValue(),this._dirtyCheckPlaceholder()}focus(e){this._elementRef.nativeElement.focus(e)}updateErrorState(){this._errorStateTracker.updateErrorState()}_focusChanged(e){if(e!==this.focused){if(!this._isNativeSelect&&e&&this.disabled&&this.disabledInteractive){let i=this._elementRef.nativeElement;i.type==="number"?(i.type="text",i.setSelectionRange(0,0),i.type="number"):i.setSelectionRange(0,0)}this.focused=e,this.stateChanges.next()}}_onInput(){}_dirtyCheckNativeValue(){let e=this._elementRef.nativeElement.value;this._previousNativeValue!==e&&(this._previousNativeValue=e,this.stateChanges.next())}_dirtyCheckPlaceholder(){let e=this._getPlaceholder();if(e!==this._previousPlaceholder){let i=this._elementRef.nativeElement;this._previousPlaceholder=e,e?i.setAttribute("placeholder",e):i.removeAttribute("placeholder")}}_getPlaceholder(){return this.placeholder||null}_validateType(){HR.indexOf(this._type)>-1}_isNeverEmpty(){return this._neverEmptyInputTypes.indexOf(this._type)>-1}_isBadInput(){let e=this._elementRef.nativeElement.validity;return e&&e.badInput}get empty(){return!this._isNeverEmpty()&&!this._elementRef.nativeElement.value&&!this._isBadInput()&&!this.autofilled}get shouldLabelFloat(){if(this._isNativeSelect){let e=this._elementRef.nativeElement,i=e.options[0];return this.focused||e.multiple||!this.empty||!!(e.selectedIndex>-1&&i&&i.label)}else return this.focused&&!this.disabled||!this.empty}get describedByIds(){return this._elementRef.nativeElement.getAttribute("aria-describedby")?.split(" ")||[]}setDescribedByIds(e){let i=this._elementRef.nativeElement;e.length?i.setAttribute("aria-describedby",e.join(" ")):i.removeAttribute("aria-describedby")}onContainerClick(){this.focused||this.focus()}_isInlineSelect(){let e=this._elementRef.nativeElement;return this._isNativeSelect&&(e.multiple||e.size>1)}_iOSKeyupListener=e=>{let i=e.target;!i.value&&i.selectionStart===0&&i.selectionEnd===0&&(i.setSelectionRange(1,1),i.setSelectionRange(0,0))};_getReadonlyAttribute(){return this._isNativeSelect?null:this.readonly||this.disabled&&this.disabledInteractive?"true":null}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["input","matInput",""],["textarea","matInput",""],["select","matNativeControl",""],["input","matNativeControl",""],["textarea","matNativeControl",""]],hostAttrs:[1,"mat-mdc-input-element"],hostVars:21,hostBindings:function(i,r){i&1&&w("focus",function(){return r._focusChanged(!0)})("blur",function(){return r._focusChanged(!1)})("input",function(){return r._onInput()}),i&2&&(Ze("id",r.id)("disabled",r.disabled&&!r.disabledInteractive)("required",r.required),N("name",r.name||null)("readonly",r._getReadonlyAttribute())("aria-disabled",r.disabled&&r.disabledInteractive?"true":null)("aria-invalid",r.empty&&r.required?null:r.errorState)("aria-required",r.required)("id",r.id),R("mat-input-server",r._isServer)("mat-mdc-form-field-textarea-control",r._isInFormField&&r._isTextarea)("mat-mdc-form-field-input-control",r._isInFormField)("mat-mdc-input-disabled-interactive",r.disabledInteractive)("mdc-text-field__input",r._isInFormField)("mat-mdc-native-select-inline",r._isInlineSelect()))},inputs:{disabled:"disabled",id:"id",placeholder:"placeholder",name:"name",required:"required",type:"type",errorStateMatcher:"errorStateMatcher",userAriaDescribedBy:[0,"aria-describedby","userAriaDescribedBy"],value:"value",readonly:"readonly",disabledInteractive:[2,"disabledInteractive","disabledInteractive",U]},exportAs:["matInput"],features:[Ie([{provide:Zs,useExisting:t}]),je]})}return t})(),fu=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[Ln,Ln,GD,he]})}return t})();var zR=["determinateSpinner"];function $R(t,n){if(t&1&&(Dt(),f(0,"svg",11),L(1,"circle",12),p()),t&2){let e=b();N("viewBox",e._viewBox()),h(),mt("stroke-dasharray",e._strokeCircumference(),"px")("stroke-dashoffset",e._strokeCircumference()/2,"px")("stroke-width",e._circleStrokeWidth(),"%"),N("r",e._circleRadius())}}var WR=new y("mat-progress-spinner-default-options",{providedIn:"root",factory:()=>({diameter:ZD})}),ZD=100,GR=10,mu=(()=>{class t{_elementRef=c(P);_noopAnimations;get color(){return this._color||this._defaultColor}set color(e){this._color=e}_color;_defaultColor="primary";_determinateCircle;constructor(){let e=c(WR),i=Oh(),r=this._elementRef.nativeElement;this._noopAnimations=i==="di-disabled"&&!!e&&!e._forceAnimations,this.mode=r.nodeName.toLowerCase()==="mat-spinner"?"indeterminate":"determinate",!this._noopAnimations&&i==="reduced-motion"&&r.classList.add("mat-progress-spinner-reduced-motion"),e&&(e.color&&(this.color=this._defaultColor=e.color),e.diameter&&(this.diameter=e.diameter),e.strokeWidth&&(this.strokeWidth=e.strokeWidth))}mode;get value(){return this.mode==="determinate"?this._value:0}set value(e){this._value=Math.max(0,Math.min(100,e||0))}_value=0;get diameter(){return this._diameter}set diameter(e){this._diameter=e||0}_diameter=ZD;get strokeWidth(){return this._strokeWidth??this.diameter/10}set strokeWidth(e){this._strokeWidth=e||0}_strokeWidth;_circleRadius(){return(this.diameter-GR)/2}_viewBox(){let e=this._circleRadius()*2+this.strokeWidth;return`0 0 ${e} ${e}`}_strokeCircumference(){return 2*Math.PI*this._circleRadius()}_strokeDashOffset(){return this.mode==="determinate"?this._strokeCircumference()*(100-this._value)/100:null}_circleStrokeWidth(){return this.strokeWidth/this.diameter*100}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-progress-spinner"],["mat-spinner"]],viewQuery:function(i,r){if(i&1&&_e(zR,5),i&2){let o;q(o=Z())&&(r._determinateCircle=o.first)}},hostAttrs:["role","progressbar","tabindex","-1",1,"mat-mdc-progress-spinner","mdc-circular-progress"],hostVars:18,hostBindings:function(i,r){i&2&&(N("aria-valuemin",0)("aria-valuemax",100)("aria-valuenow",r.mode==="determinate"?r.value:null)("mode",r.mode),st("mat-"+r.color),mt("width",r.diameter,"px")("height",r.diameter,"px")("--mat-progress-spinner-size",r.diameter+"px")("--mat-progress-spinner-active-indicator-width",r.diameter+"px"),R("_mat-animation-noopable",r._noopAnimations)("mdc-circular-progress--indeterminate",r.mode==="indeterminate"))},inputs:{color:"color",mode:"mode",value:[2,"value","value",Mn],diameter:[2,"diameter","diameter",Mn],strokeWidth:[2,"strokeWidth","strokeWidth",Mn]},exportAs:["matProgressSpinner"],decls:14,vars:11,consts:[["circle",""],["determinateSpinner",""],["aria-hidden","true",1,"mdc-circular-progress__determinate-container"],["xmlns","http://www.w3.org/2000/svg","focusable","false",1,"mdc-circular-progress__determinate-circle-graphic"],["cx","50%","cy","50%",1,"mdc-circular-progress__determinate-circle"],["aria-hidden","true",1,"mdc-circular-progress__indeterminate-container"],[1,"mdc-circular-progress__spinner-layer"],[1,"mdc-circular-progress__circle-clipper","mdc-circular-progress__circle-left"],[3,"ngTemplateOutlet"],[1,"mdc-circular-progress__gap-patch"],[1,"mdc-circular-progress__circle-clipper","mdc-circular-progress__circle-right"],["xmlns","http://www.w3.org/2000/svg","focusable","false",1,"mdc-circular-progress__indeterminate-circle-graphic"],["cx","50%","cy","50%"]],template:function(i,r){if(i&1&&(rt(0,$R,2,8,"ng-template",null,0,fs),f(2,"div",2,1),Dt(),f(4,"svg",3),L(5,"circle",4),p()(),ii(),f(6,"div",5)(7,"div",6)(8,"div",7),No(9,8),p(),f(10,"div",9),No(11,8),p(),f(12,"div",10),No(13,8),p()()()),i&2){let o=Mt(1);h(4),N("viewBox",r._viewBox()),h(),mt("stroke-dasharray",r._strokeCircumference(),"px")("stroke-dashoffset",r._strokeDashOffset(),"px")("stroke-width",r._circleStrokeWidth(),"%"),N("r",r._circleRadius()),h(4),E("ngTemplateOutlet",o),h(2),E("ngTemplateOutlet",o),h(2),E("ngTemplateOutlet",o)}},dependencies:[hs],styles:[`.mat-mdc-progress-spinner {
  --mat-progress-spinner-animation-multiplier: 1;
  display: block;
  overflow: hidden;
  line-height: 0;
  position: relative;
  direction: ltr;
  transition: opacity 250ms cubic-bezier(0.4, 0, 0.6, 1);
}
.mat-mdc-progress-spinner circle {
  stroke-width: var(--mat-progress-spinner-active-indicator-width, 4px);
}
.mat-mdc-progress-spinner._mat-animation-noopable, .mat-mdc-progress-spinner._mat-animation-noopable .mdc-circular-progress__determinate-circle {
  transition: none !important;
}
.mat-mdc-progress-spinner._mat-animation-noopable .mdc-circular-progress__indeterminate-circle-graphic,
.mat-mdc-progress-spinner._mat-animation-noopable .mdc-circular-progress__spinner-layer,
.mat-mdc-progress-spinner._mat-animation-noopable .mdc-circular-progress__indeterminate-container {
  animation: none !important;
}
.mat-mdc-progress-spinner._mat-animation-noopable .mdc-circular-progress__indeterminate-container circle {
  stroke-dasharray: 0 !important;
}
@media (forced-colors: active) {
  .mat-mdc-progress-spinner .mdc-circular-progress__indeterminate-circle-graphic,
  .mat-mdc-progress-spinner .mdc-circular-progress__determinate-circle {
    stroke: currentColor;
    stroke: CanvasText;
  }
}

.mat-progress-spinner-reduced-motion {
  --mat-progress-spinner-animation-multiplier: 1.25;
}

.mdc-circular-progress__determinate-container,
.mdc-circular-progress__indeterminate-circle-graphic,
.mdc-circular-progress__indeterminate-container,
.mdc-circular-progress__spinner-layer {
  position: absolute;
  width: 100%;
  height: 100%;
}

.mdc-circular-progress__determinate-container {
  transform: rotate(-90deg);
}
.mdc-circular-progress--indeterminate .mdc-circular-progress__determinate-container {
  opacity: 0;
}

.mdc-circular-progress__indeterminate-container {
  font-size: 0;
  letter-spacing: 0;
  white-space: nowrap;
  opacity: 0;
}
.mdc-circular-progress--indeterminate .mdc-circular-progress__indeterminate-container {
  opacity: 1;
  animation: mdc-circular-progress-container-rotate calc(1568.2352941176ms * var(--mat-progress-spinner-animation-multiplier)) linear infinite;
}

.mdc-circular-progress__determinate-circle-graphic,
.mdc-circular-progress__indeterminate-circle-graphic {
  fill: transparent;
}

.mat-mdc-progress-spinner .mdc-circular-progress__determinate-circle,
.mat-mdc-progress-spinner .mdc-circular-progress__indeterminate-circle-graphic {
  stroke: var(--mat-progress-spinner-active-indicator-color, var(--mat-sys-primary));
}
@media (forced-colors: active) {
  .mat-mdc-progress-spinner .mdc-circular-progress__determinate-circle,
  .mat-mdc-progress-spinner .mdc-circular-progress__indeterminate-circle-graphic {
    stroke: CanvasText;
  }
}

.mdc-circular-progress__determinate-circle {
  transition: stroke-dashoffset 500ms cubic-bezier(0, 0, 0.2, 1);
}

.mdc-circular-progress__gap-patch {
  position: absolute;
  top: 0;
  left: 47.5%;
  box-sizing: border-box;
  width: 5%;
  height: 100%;
  overflow: hidden;
}

.mdc-circular-progress__gap-patch .mdc-circular-progress__indeterminate-circle-graphic {
  left: -900%;
  width: 2000%;
  transform: rotate(180deg);
}
.mdc-circular-progress__circle-clipper .mdc-circular-progress__indeterminate-circle-graphic {
  width: 200%;
}
.mdc-circular-progress__circle-right .mdc-circular-progress__indeterminate-circle-graphic {
  left: -100%;
}
.mdc-circular-progress--indeterminate .mdc-circular-progress__circle-left .mdc-circular-progress__indeterminate-circle-graphic {
  animation: mdc-circular-progress-left-spin calc(1333ms * var(--mat-progress-spinner-animation-multiplier)) cubic-bezier(0.4, 0, 0.2, 1) infinite both;
}
.mdc-circular-progress--indeterminate .mdc-circular-progress__circle-right .mdc-circular-progress__indeterminate-circle-graphic {
  animation: mdc-circular-progress-right-spin calc(1333ms * var(--mat-progress-spinner-animation-multiplier)) cubic-bezier(0.4, 0, 0.2, 1) infinite both;
}

.mdc-circular-progress__circle-clipper {
  display: inline-flex;
  position: relative;
  width: 50%;
  height: 100%;
  overflow: hidden;
}

.mdc-circular-progress--indeterminate .mdc-circular-progress__spinner-layer {
  animation: mdc-circular-progress-spinner-layer-rotate calc(5332ms * var(--mat-progress-spinner-animation-multiplier)) cubic-bezier(0.4, 0, 0.2, 1) infinite both;
}

@keyframes mdc-circular-progress-container-rotate {
  to {
    transform: rotate(360deg);
  }
}
@keyframes mdc-circular-progress-spinner-layer-rotate {
  12.5% {
    transform: rotate(135deg);
  }
  25% {
    transform: rotate(270deg);
  }
  37.5% {
    transform: rotate(405deg);
  }
  50% {
    transform: rotate(540deg);
  }
  62.5% {
    transform: rotate(675deg);
  }
  75% {
    transform: rotate(810deg);
  }
  87.5% {
    transform: rotate(945deg);
  }
  100% {
    transform: rotate(1080deg);
  }
}
@keyframes mdc-circular-progress-left-spin {
  from {
    transform: rotate(265deg);
  }
  50% {
    transform: rotate(130deg);
  }
  to {
    transform: rotate(265deg);
  }
}
@keyframes mdc-circular-progress-right-spin {
  from {
    transform: rotate(-265deg);
  }
  50% {
    transform: rotate(-130deg);
  }
  to {
    transform: rotate(-265deg);
  }
}
`],encapsulation:2,changeDetection:0})}return t})();var pu=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[he]})}return t})();var YR=["tooltip"],qR=20;var ZR=new y("mat-tooltip-scroll-strategy",{providedIn:"root",factory:()=>{let t=c(W);return()=>Kn(t,{scrollThrottle:qR})}}),KR=new y("mat-tooltip-default-options",{providedIn:"root",factory:()=>({showDelay:0,hideDelay:0,touchendHideDelay:1500})});var QD="tooltip-panel",QR={passive:!0},XR=8,JR=8,eO=24,tO=200,Vn=(()=>{class t{_elementRef=c(P);_ngZone=c(j);_platform=c(pe);_ariaDescriber=c(vC);_focusMonitor=c(qt);_dir=c(ze);_injector=c(W);_viewContainerRef=c(wt);_mediaMatcher=c(Zo);_document=c(K);_renderer=c(Re);_animationsDisabled=Ee();_defaultOptions=c(KR,{optional:!0});_overlayRef=null;_tooltipInstance=null;_overlayPanelClass;_portal;_position="below";_positionAtOrigin=!1;_disabled=!1;_tooltipClass;_viewInitialized=!1;_pointerExitEventsInitialized=!1;_tooltipComponent=XD;_viewportMargin=8;_currentPosition;_cssClassPrefix="mat-mdc";_ariaDescriptionPending=!1;_dirSubscribed=!1;get position(){return this._position}set position(e){e!==this._position&&(this._position=e,this._overlayRef&&(this._updatePosition(this._overlayRef),this._tooltipInstance?.show(0),this._overlayRef.updatePosition()))}get positionAtOrigin(){return this._positionAtOrigin}set positionAtOrigin(e){this._positionAtOrigin=hi(e),this._detach(),this._overlayRef=null}get disabled(){return this._disabled}set disabled(e){let i=hi(e);this._disabled!==i&&(this._disabled=i,i?this.hide(0):this._setupPointerEnterEventsIfNeeded(),this._syncAriaDescription(this.message))}get showDelay(){return this._showDelay}set showDelay(e){this._showDelay=fi(e)}_showDelay;get hideDelay(){return this._hideDelay}set hideDelay(e){this._hideDelay=fi(e),this._tooltipInstance&&(this._tooltipInstance._mouseLeaveHideDelay=this._hideDelay)}_hideDelay;touchGestures="auto";get message(){return this._message}set message(e){let i=this._message;this._message=e!=null?String(e).trim():"",!this._message&&this._isTooltipVisible()?this.hide(0):(this._setupPointerEnterEventsIfNeeded(),this._updateTooltipMessage()),this._syncAriaDescription(i)}_message="";get tooltipClass(){return this._tooltipClass}set tooltipClass(e){this._tooltipClass=e,this._tooltipInstance&&this._setTooltipClass(this._tooltipClass)}_eventCleanups=[];_touchstartTimeout=null;_destroyed=new M;_isDestroyed=!1;constructor(){let e=this._defaultOptions;e&&(this._showDelay=e.showDelay,this._hideDelay=e.hideDelay,e.position&&(this.position=e.position),e.positionAtOrigin&&(this.positionAtOrigin=e.positionAtOrigin),e.touchGestures&&(this.touchGestures=e.touchGestures),e.tooltipClass&&(this.tooltipClass=e.tooltipClass)),this._viewportMargin=XR}ngAfterViewInit(){this._viewInitialized=!0,this._setupPointerEnterEventsIfNeeded(),this._focusMonitor.monitor(this._elementRef).pipe(Se(this._destroyed)).subscribe(e=>{e?e==="keyboard"&&this._ngZone.run(()=>this.show()):this._ngZone.run(()=>this.hide(0))})}ngOnDestroy(){let e=this._elementRef.nativeElement;this._touchstartTimeout&&clearTimeout(this._touchstartTimeout),this._overlayRef&&(this._overlayRef.dispose(),this._tooltipInstance=null),this._eventCleanups.forEach(i=>i()),this._eventCleanups.length=0,this._destroyed.next(),this._destroyed.complete(),this._isDestroyed=!0,this._ariaDescriber.removeDescription(e,this.message,"tooltip"),this._focusMonitor.stopMonitoring(e)}show(e=this.showDelay,i){if(this.disabled||!this.message||this._isTooltipVisible()){this._tooltipInstance?._cancelPendingAnimations();return}let r=this._createOverlay(i);this._detach(),this._portal=this._portal||new Yt(this._tooltipComponent,this._viewContainerRef);let o=this._tooltipInstance=r.attach(this._portal).instance;o._triggerElement=this._elementRef.nativeElement,o._mouseLeaveHideDelay=this._hideDelay,o.afterHidden().pipe(Se(this._destroyed)).subscribe(()=>this._detach()),this._setTooltipClass(this._tooltipClass),this._updateTooltipMessage(),o.show(e)}hide(e=this.hideDelay){let i=this._tooltipInstance;i&&(i.isVisible()?i.hide(e):(i._cancelPendingAnimations(),this._detach()))}toggle(e){this._isTooltipVisible()?this.hide():this.show(void 0,e)}_isTooltipVisible(){return!!this._tooltipInstance&&this._tooltipInstance.isVisible()}_createOverlay(e){if(this._overlayRef){let a=this._overlayRef.getConfig().positionStrategy;if((!this.positionAtOrigin||!e)&&a._origin instanceof P)return this._overlayRef;this._detach()}let i=this._injector.get(zi).getAncestorScrollContainers(this._elementRef),r=`${this._cssClassPrefix}-${QD}`,o=Wi(this._injector,this.positionAtOrigin?e||this._elementRef:this._elementRef).withTransformOriginOn(`.${this._cssClassPrefix}-tooltip`).withFlexibleDimensions(!1).withViewportMargin(this._viewportMargin).withScrollableContainers(i).withPopoverLocation("global");return o.positionChanges.pipe(Se(this._destroyed)).subscribe(a=>{this._updateCurrentPositionClass(a.connectionPair),this._tooltipInstance&&a.scrollableViewProperties.isOverlayClipped&&this._tooltipInstance.isVisible()&&this._ngZone.run(()=>this.hide(0))}),this._overlayRef=cn(this._injector,{direction:this._dir,positionStrategy:o,panelClass:this._overlayPanelClass?[...this._overlayPanelClass,r]:r,scrollStrategy:this._injector.get(ZR)(),disableAnimations:this._animationsDisabled,eventPredicate:this._overlayEventPredicate}),this._updatePosition(this._overlayRef),this._overlayRef.detachments().pipe(Se(this._destroyed)).subscribe(()=>this._detach()),this._overlayRef.outsidePointerEvents().pipe(Se(this._destroyed)).subscribe(()=>this._tooltipInstance?._handleBodyInteraction()),this._overlayRef.keydownEvents().pipe(Se(this._destroyed)).subscribe(a=>{a.preventDefault(),a.stopPropagation(),this._ngZone.run(()=>this.hide(0))}),this._defaultOptions?.disableTooltipInteractivity&&this._overlayRef.addPanelClass(`${this._cssClassPrefix}-tooltip-panel-non-interactive`),this._dirSubscribed||(this._dirSubscribed=!0,this._dir.change.pipe(Se(this._destroyed)).subscribe(()=>{this._overlayRef&&this._updatePosition(this._overlayRef)})),this._overlayRef}_detach(){this._overlayRef&&this._overlayRef.hasAttached()&&this._overlayRef.detach(),this._tooltipInstance=null}_updatePosition(e){let i=e.getConfig().positionStrategy,r=this._getOrigin(),o=this._getOverlayPosition();i.withPositions([this._addOffset(I(I({},r.main),o.main)),this._addOffset(I(I({},r.fallback),o.fallback))])}_addOffset(e){let i=JR,r=!this._dir||this._dir.value=="ltr";return e.originY==="top"?e.offsetY=-i:e.originY==="bottom"?e.offsetY=i:e.originX==="start"?e.offsetX=r?-i:i:e.originX==="end"&&(e.offsetX=r?i:-i),e}_getOrigin(){let e=!this._dir||this._dir.value=="ltr",i=this.position,r;i=="above"||i=="below"?r={originX:"center",originY:i=="above"?"top":"bottom"}:i=="before"||i=="left"&&e||i=="right"&&!e?r={originX:"start",originY:"center"}:(i=="after"||i=="right"&&e||i=="left"&&!e)&&(r={originX:"end",originY:"center"});let{x:o,y:a}=this._invertPosition(r.originX,r.originY);return{main:r,fallback:{originX:o,originY:a}}}_getOverlayPosition(){let e=!this._dir||this._dir.value=="ltr",i=this.position,r;i=="above"?r={overlayX:"center",overlayY:"bottom"}:i=="below"?r={overlayX:"center",overlayY:"top"}:i=="before"||i=="left"&&e||i=="right"&&!e?r={overlayX:"end",overlayY:"center"}:(i=="after"||i=="right"&&e||i=="left"&&!e)&&(r={overlayX:"start",overlayY:"center"});let{x:o,y:a}=this._invertPosition(r.overlayX,r.overlayY);return{main:r,fallback:{overlayX:o,overlayY:a}}}_updateTooltipMessage(){this._tooltipInstance&&(this._tooltipInstance.message=this.message,this._tooltipInstance._markForCheck(),Xe(()=>{this._tooltipInstance&&this._overlayRef.updatePosition()},{injector:this._injector}))}_setTooltipClass(e){this._tooltipInstance&&(this._tooltipInstance.tooltipClass=e instanceof Set?Array.from(e):e,this._tooltipInstance._markForCheck())}_invertPosition(e,i){return this.position==="above"||this.position==="below"?i==="top"?i="bottom":i==="bottom"&&(i="top"):e==="end"?e="start":e==="start"&&(e="end"),{x:e,y:i}}_updateCurrentPositionClass(e){let{overlayY:i,originX:r,originY:o}=e,a;if(i==="center"?this._dir&&this._dir.value==="rtl"?a=r==="end"?"left":"right":a=r==="start"?"left":"right":a=i==="bottom"&&o==="top"?"above":"below",a!==this._currentPosition){let s=this._overlayRef;if(s){let l=`${this._cssClassPrefix}-${QD}-`;s.removePanelClass(l+this._currentPosition),s.addPanelClass(l+a)}this._currentPosition=a}}_setupPointerEnterEventsIfNeeded(){this._disabled||!this.message||!this._viewInitialized||this._eventCleanups.length||(this._isTouchPlatform()?this.touchGestures!=="off"&&(this._disableNativeGesturesIfNecessary(),this._addListener("touchstart",e=>{let i=e.targetTouches?.[0],r=i?{x:i.clientX,y:i.clientY}:void 0;this._setupPointerExitEventsIfNeeded(),this._touchstartTimeout&&clearTimeout(this._touchstartTimeout);let o=500;this._touchstartTimeout=setTimeout(()=>{this._touchstartTimeout=null,this.show(void 0,r)},this._defaultOptions?.touchLongPressShowDelay??o)})):this._addListener("mouseenter",e=>{this._setupPointerExitEventsIfNeeded();let i;e.x!==void 0&&e.y!==void 0&&(i=e),this.show(void 0,i)}))}_setupPointerExitEventsIfNeeded(){if(!this._pointerExitEventsInitialized){if(this._pointerExitEventsInitialized=!0,!this._isTouchPlatform())this._addListener("mouseleave",e=>{let i=e.relatedTarget;(!i||!this._overlayRef?.overlayElement.contains(i))&&this.hide()}),this._addListener("wheel",e=>{if(this._isTooltipVisible()){let i=this._document.elementFromPoint(e.clientX,e.clientY),r=this._elementRef.nativeElement;i!==r&&!r.contains(i)&&this.hide()}});else if(this.touchGestures!=="off"){this._disableNativeGesturesIfNecessary();let e=()=>{this._touchstartTimeout&&clearTimeout(this._touchstartTimeout),this.hide(this._defaultOptions?.touchendHideDelay)};this._addListener("touchend",e),this._addListener("touchcancel",e)}}}_addListener(e,i){this._eventCleanups.push(this._renderer.listen(this._elementRef.nativeElement,e,i,QR))}_isTouchPlatform(){let e=this._defaultOptions?.detectHoverCapability;return typeof e=="function"?!e():this._platform.IOS||this._platform.ANDROID?!0:this._platform.isBrowser?!!e&&this._mediaMatcher.matchMedia("(any-hover: none)").matches:!1}_disableNativeGesturesIfNecessary(){let e=this.touchGestures;if(e!=="off"){let i=this._elementRef.nativeElement,r=i.style;(e==="on"||i.nodeName!=="INPUT"&&i.nodeName!=="TEXTAREA")&&(r.userSelect=r.msUserSelect=r.webkitUserSelect=r.MozUserSelect="none"),(e==="on"||!i.draggable)&&(r.webkitUserDrag="none"),r.touchAction="none",r.webkitTapHighlightColor="transparent"}}_syncAriaDescription(e){this._ariaDescriptionPending||(this._ariaDescriptionPending=!0,this._ariaDescriber.removeDescription(this._elementRef.nativeElement,e,"tooltip"),this._isDestroyed||Xe({write:()=>{this._ariaDescriptionPending=!1,this.message&&!this.disabled&&this._ariaDescriber.describe(this._elementRef.nativeElement,this.message,"tooltip")}},{injector:this._injector}))}_overlayEventPredicate=e=>e.type==="keydown"?this._isTooltipVisible()&&e.keyCode===27&&!We(e):!0;static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","matTooltip",""]],hostAttrs:[1,"mat-mdc-tooltip-trigger"],hostVars:2,hostBindings:function(i,r){i&2&&R("mat-mdc-tooltip-disabled",r.disabled)},inputs:{position:[0,"matTooltipPosition","position"],positionAtOrigin:[0,"matTooltipPositionAtOrigin","positionAtOrigin"],disabled:[0,"matTooltipDisabled","disabled"],showDelay:[0,"matTooltipShowDelay","showDelay"],hideDelay:[0,"matTooltipHideDelay","hideDelay"],touchGestures:[0,"matTooltipTouchGestures","touchGestures"],message:[0,"matTooltip","message"],tooltipClass:[0,"matTooltipClass","tooltipClass"]},exportAs:["matTooltip"]})}return t})(),XD=(()=>{class t{_changeDetectorRef=c(be);_elementRef=c(P);_isMultiline=!1;message;tooltipClass;_showTimeoutId;_hideTimeoutId;_triggerElement;_mouseLeaveHideDelay;_animationsDisabled=Ee();_tooltip;_closeOnInteraction=!1;_isVisible=!1;_onHide=new M;_showAnimation="mat-mdc-tooltip-show";_hideAnimation="mat-mdc-tooltip-hide";constructor(){}show(e){this._hideTimeoutId!=null&&clearTimeout(this._hideTimeoutId),this._showTimeoutId=setTimeout(()=>{this._toggleVisibility(!0),this._showTimeoutId=void 0},e)}hide(e){this._showTimeoutId!=null&&clearTimeout(this._showTimeoutId),this._hideTimeoutId=setTimeout(()=>{this._toggleVisibility(!1),this._hideTimeoutId=void 0},e)}afterHidden(){return this._onHide}isVisible(){return this._isVisible}ngOnDestroy(){this._cancelPendingAnimations(),this._onHide.complete(),this._triggerElement=null}_handleBodyInteraction(){this._closeOnInteraction&&this.hide(0)}_markForCheck(){this._changeDetectorRef.markForCheck()}_handleMouseLeave({relatedTarget:e}){(!e||!this._triggerElement.contains(e))&&(this.isVisible()?this.hide(this._mouseLeaveHideDelay):this._finalizeAnimation(!1))}_onShow(){this._isMultiline=this._isTooltipMultiline(),this._markForCheck()}_isTooltipMultiline(){let e=this._elementRef.nativeElement.getBoundingClientRect();return e.height>eO&&e.width>=tO}_handleAnimationEnd({animationName:e}){(e===this._showAnimation||e===this._hideAnimation)&&this._finalizeAnimation(e===this._showAnimation)}_cancelPendingAnimations(){this._showTimeoutId!=null&&clearTimeout(this._showTimeoutId),this._hideTimeoutId!=null&&clearTimeout(this._hideTimeoutId),this._showTimeoutId=this._hideTimeoutId=void 0}_finalizeAnimation(e){e?this._closeOnInteraction=!0:this.isVisible()||this._onHide.next()}_toggleVisibility(e){let i=this._tooltip.nativeElement,r=this._showAnimation,o=this._hideAnimation;if(i.classList.remove(e?o:r),i.classList.add(e?r:o),this._isVisible!==e&&(this._isVisible=e,this._changeDetectorRef.markForCheck()),e&&!this._animationsDisabled&&typeof getComputedStyle=="function"){let a=getComputedStyle(i);(a.getPropertyValue("animation-duration")==="0s"||a.getPropertyValue("animation-name")==="none")&&(this._animationsDisabled=!0)}e&&this._onShow(),this._animationsDisabled&&(i.classList.add("_mat-animation-noopable"),this._finalizeAnimation(e))}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-tooltip-component"]],viewQuery:function(i,r){if(i&1&&_e(YR,7),i&2){let o;q(o=Z())&&(r._tooltip=o.first)}},hostAttrs:["aria-hidden","true"],hostBindings:function(i,r){i&1&&w("mouseleave",function(a){return r._handleMouseLeave(a)})},decls:4,vars:5,consts:[["tooltip",""],[1,"mdc-tooltip","mat-mdc-tooltip",3,"animationend"],[1,"mat-mdc-tooltip-surface","mdc-tooltip__surface"]],template:function(i,r){i&1&&(Le(0,"div",1,0),Li("animationend",function(a){return r._handleAnimationEnd(a)}),Le(2,"div",2),v(3),He()()),i&2&&(st(r.tooltipClass),R("mdc-tooltip--multiline",r._isMultiline),h(3),te(r.message))},styles:[`.mat-mdc-tooltip {
  position: relative;
  transform: scale(0);
  display: inline-flex;
}
.mat-mdc-tooltip::before {
  content: "";
  top: 0;
  right: 0;
  bottom: 0;
  left: 0;
  z-index: -1;
  position: absolute;
}
.mat-mdc-tooltip-panel-below .mat-mdc-tooltip::before {
  top: -8px;
}
.mat-mdc-tooltip-panel-above .mat-mdc-tooltip::before {
  bottom: -8px;
}
.mat-mdc-tooltip-panel-right .mat-mdc-tooltip::before {
  left: -8px;
}
.mat-mdc-tooltip-panel-left .mat-mdc-tooltip::before {
  right: -8px;
}
.mat-mdc-tooltip._mat-animation-noopable {
  animation: none;
  transform: scale(1);
}

.mat-mdc-tooltip-surface {
  word-break: normal;
  overflow-wrap: anywhere;
  padding: 4px 8px;
  min-width: 40px;
  max-width: 200px;
  min-height: 24px;
  max-height: 40vh;
  box-sizing: border-box;
  overflow: hidden;
  text-align: center;
  will-change: transform, opacity;
  background-color: var(--mat-tooltip-container-color, var(--mat-sys-inverse-surface));
  color: var(--mat-tooltip-supporting-text-color, var(--mat-sys-inverse-on-surface));
  border-radius: var(--mat-tooltip-container-shape, var(--mat-sys-corner-extra-small));
  font-family: var(--mat-tooltip-supporting-text-font, var(--mat-sys-body-small-font));
  font-size: var(--mat-tooltip-supporting-text-size, var(--mat-sys-body-small-size));
  font-weight: var(--mat-tooltip-supporting-text-weight, var(--mat-sys-body-small-weight));
  line-height: var(--mat-tooltip-supporting-text-line-height, var(--mat-sys-body-small-line-height));
  letter-spacing: var(--mat-tooltip-supporting-text-tracking, var(--mat-sys-body-small-tracking));
}
.mat-mdc-tooltip-surface::before {
  position: absolute;
  box-sizing: border-box;
  width: 100%;
  height: 100%;
  top: 0;
  left: 0;
  border: 1px solid transparent;
  border-radius: inherit;
  content: "";
  pointer-events: none;
}
.mdc-tooltip--multiline .mat-mdc-tooltip-surface {
  text-align: left;
}
[dir=rtl] .mdc-tooltip--multiline .mat-mdc-tooltip-surface {
  text-align: right;
}

.mat-mdc-tooltip-panel {
  line-height: normal;
}
.mat-mdc-tooltip-panel.mat-mdc-tooltip-panel-non-interactive {
  pointer-events: none;
}

@keyframes mat-mdc-tooltip-show {
  0% {
    opacity: 0;
    transform: scale(0.8);
  }
  100% {
    opacity: 1;
    transform: scale(1);
  }
}
@keyframes mat-mdc-tooltip-hide {
  0% {
    opacity: 1;
    transform: scale(1);
  }
  100% {
    opacity: 0;
    transform: scale(0.8);
  }
}
.mat-mdc-tooltip-show {
  animation: mat-mdc-tooltip-show 150ms cubic-bezier(0, 0, 0.2, 1) forwards;
}

.mat-mdc-tooltip-hide {
  animation: mat-mdc-tooltip-hide 75ms cubic-bezier(0.4, 0, 1, 1) forwards;
}
`],encapsulation:2,changeDetection:0})}return t})();var er=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[qr,Lt,he,Sn]})}return t})();var nO=(t,n)=>n.title,iO=(t,n)=>n.id,rO=(t,n)=>n.key;function oO(t,n){t&1&&(f(0,"div",3),L(1,"mat-spinner",9),f(2,"span"),v(3,"Loading settings\u2026"),p()())}function aO(t,n){t&1&&(f(0,"p",23),v(1,"Loading\u2026"),p())}function sO(t,n){if(t&1){let e=se();f(0,"div",26)(1,"mat-form-field",29)(2,"mat-label"),v(3,"Name"),p(),f(4,"input",30),w("ngModelChange",function(r){V(e);let o=b(4);return B(o.editName.set(r))}),p()(),f(5,"mat-checkbox",31),w("ngModelChange",function(r){V(e);let o=b(4);return B(o.editUseSession.set(r))}),v(6," Use session memory "),p(),f(7,"mat-form-field",32)(8,"mat-label"),v(9,"Recommendation Prompt"),p(),f(10,"textarea",33),w("ngModelChange",function(r){V(e);let o=b(4);return B(o.editPrompt.set(r))}),p()(),f(11,"div",34)(12,"button",7),w("click",function(){V(e);let r=b().$implicit,o=b(3);return B(o.saveEdit(r.id))}),v(13,"Save"),p(),f(14,"button",6),w("click",function(){V(e);let r=b(4);return B(r.cancelEdit())}),v(15,"Cancel"),p()()()}if(t&2){let e=b(4);h(4),E("ngModel",e.editName()),h(),E("ngModel",e.editUseSession()),h(5),E("ngModel",e.editPrompt()),h(2),E("disabled",e.psSaving()),h(2),E("disabled",e.psSaving())}}function lO(t,n){if(t&1){let e=se();f(0,"span",35),v(1),p(),f(2,"mat-icon",36),v(3),p(),f(4,"button",37),w("click",function(){V(e);let r=b().$implicit,o=b(3);return B(o.startEdit(r))}),f(5,"mat-icon"),v(6,"edit"),p()(),f(7,"button",38),w("click",function(){V(e);let r=b().$implicit,o=b(3);return B(o.deletePromptSet(r))}),f(8,"mat-icon"),v(9,"delete"),p()()}if(t&2){let e=b().$implicit;h(),te(e.name),h(),E("matTooltip",e.useSession?"Session enabled":"No session"),h(),Oe(" ",e.useSession?"memory":"memory_off"," ")}}function cO(t,n){if(t&1&&(f(0,"div",25),k(1,sO,16,5,"div",26)(2,lO,10,3),p()),t&2){let e=n.$implicit,i=b(3);h(),T(i.editingId()===e.id?1:2)}}function dO(t,n){if(t&1){let e=se();f(0,"div",26)(1,"mat-form-field",29)(2,"mat-label"),v(3,"Name"),p(),f(4,"input",39),w("ngModelChange",function(r){V(e);let o=b(3);return B(o.editName.set(r))}),p()(),f(5,"mat-checkbox",40),w("ngModelChange",function(r){V(e);let o=b(3);return B(o.editUseSession.set(r))}),v(6," Use session memory "),p(),f(7,"mat-form-field",32)(8,"mat-label"),v(9,"Recommendation Prompt"),p(),f(10,"textarea",41),w("ngModelChange",function(r){V(e);let o=b(3);return B(o.editPrompt.set(r))}),p()(),f(11,"div",34)(12,"button",7),w("click",function(){V(e);let r=b(3);return B(r.saveNew())}),v(13,"Create"),p(),f(14,"button",6),w("click",function(){V(e);let r=b(3);return B(r.cancelEdit())}),v(15,"Cancel"),p()()()}if(t&2){let e=b(3);h(4),E("ngModel",e.editName()),h(),E("ngModel",e.editUseSession()),h(5),E("ngModel",e.editPrompt()),h(2),E("disabled",e.psSaving()),h(2),E("disabled",e.psSaving())}}function uO(t,n){if(t&1){let e=se();f(0,"button",42),w("click",function(){V(e);let r=b(3);return B(r.startAdd())}),f(1,"mat-icon"),v(2,"add"),p(),v(3," Add Prompt Set "),p()}}function fO(t,n){if(t&1&&(f(0,"p",28),v(1),p()),t&2){let e=b(3);h(),te(e.psError())}}function mO(t,n){if(t&1&&(ot(0,cO,3,1,"div",25,iO),k(2,dO,16,5,"div",26)(3,uO,4,0,"button",27),k(4,fO,2,1,"p",28)),t&2){let e=b(2);at(e.promptSets()),h(2),T(e.addingNew()?2:e.editingId()===null?3:-1),h(2),T(e.psError()?4:-1)}}function pO(t,n){if(t&1&&(f(0,"mat-checkbox",45),v(1),p()),t&2){let e=b().$implicit;E("formControlName",e.key),h(),te(e.label)}}function hO(t,n){if(t&1&&L(0,"textarea",49),t&2){let e=b(2).$implicit,i=b(3);E("formControlName",e.key)("placeholder",i.placeholderFor(e))}}function gO(t,n){if(t&1){let e=se();f(0,"button",52),w("click",function(){V(e);let r=b(3).$implicit,o=b(3);return B(o.toggleReveal(r.key))}),f(1,"mat-icon"),v(2),p()()}if(t&2){let e=b(3).$implicit,i=b(3);E("matTooltip",i.isRevealed(e.key)?"Hide":"Show"),N("aria-label",i.isRevealed(e.key)?"Hide value":"Show value"),h(2),te(i.isRevealed(e.key)?"visibility_off":"visibility")}}function _O(t,n){if(t&1&&(L(0,"input",50),k(1,gO,3,3,"button",51)),t&2){let e=b(2).$implicit,i=b(3);E("type",i.fieldType(e))("formControlName",e.key)("placeholder",i.placeholderFor(e)),h(),T(e.type==="password"?1:-1)}}function bO(t,n){t&1&&(f(0,"mat-hint"),v(1,"Leave blank to use environment variable or default"),p())}function vO(t,n){if(t&1&&(f(0,"mat-form-field",46)(1,"mat-label"),v(2),p(),k(3,hO,1,2,"textarea",49)(4,_O,2,4),k(5,bO,2,0,"mat-hint"),p()),t&2){let e=b().$implicit;h(2),te(e.label),h(),T(e.type==="textarea"?3:4),h(2),T(e.clearable?-1:5)}}function yO(t,n){if(t&1){let e=se();f(0,"button",53),w("click",function(){V(e);let r=b().$implicit,o=b(3);return B(o.resetField(r.key))}),f(1,"mat-icon"),v(2,"restart_alt"),p()()}if(t&2){let e=b().$implicit;N("aria-label","Reset "+e.label+" to default")}}function CO(t,n){if(t&1){let e=se();f(0,"button",54),w("click",function(){V(e);let r=b().$implicit,o=b(3);return B(o.clearField(r.key))}),f(1,"mat-icon"),v(2,"clear_all"),p()()}if(t&2){let e=b().$implicit;N("aria-label","Clear "+e.label)}}function DO(t,n){if(t&1&&(f(0,"div",44),k(1,pO,2,2,"mat-checkbox",45)(2,vO,6,3,"mat-form-field",46),k(3,yO,3,1,"button",47),k(4,CO,3,1,"button",48),p()),t&2){let e=n.$implicit;R("field-row--resettable",!e.isSecret),h(),T(e.type==="checkbox"?1:2),h(2),T(!e.isSecret&&!e.clearable?3:-1),h(),T(e.clearable?4:-1)}}function xO(t,n){if(t&1&&(f(0,"section",10)(1,"h3",11),v(2),p(),ot(3,DO,5,5,"div",43,rO),p()),t&2){let e=n.$implicit;h(2),te(e.title),h(),at(e.fields)}}function wO(t,n){if(t&1){let e=se();f(0,"section",10)(1,"h3",11),v(2,"Active Voice"),p(),f(3,"mat-button-toggle-group",12),w("change",function(r){V(e);let o=b();return B(o.selectProvider(r.value))}),f(4,"mat-button-toggle",13),L(5,"img",14),v(6),p(),f(7,"mat-button-toggle",15),L(8,"img",16),v(9),p(),f(10,"mat-button-toggle",17),L(11,"img",18),v(12),p()()(),f(13,"section",10)(14,"h3",11),v(15,"Environmental Context"),p(),f(16,"p",19),v(17," When enabled, your location and/or the current weather are included with each recommendation request so the AI can factor your surroundings into its suggestions. "),p(),f(18,"div",20)(19,"mat-checkbox",21),w("change",function(r){V(e);let o=b();return B(o.useLocation.set(r.checked))}),v(20," Use User Location "),p()(),f(21,"div",20)(22,"mat-checkbox",22),w("change",function(r){V(e);let o=b();return B(o.useWeather.set(r.checked))}),v(23," Use Current Weather "),p()()(),f(24,"section",10)(25,"h3",11),v(26,"Prompt Sets"),p(),f(27,"p",19),v(28,"Each prompt set carries its own recommendation prompt and conversation history."),p(),k(29,aO,2,0,"p",23)(30,mO,5,2),p(),f(31,"form",24),w("submit",function(r){return r.preventDefault()}),ot(32,xO,5,1,"section",10,nO),p()}if(t&2){let e=b();h(3),E("value",e.provider()),h(3),Oe(" ",e.modelLabel("OLLAMA_WHISPER_MODEL","llama3.1:8b")," "),h(3),Oe(" ",e.modelLabel("OLLAMA_SHOUT_MODEL","gemma4:e4b")," "),h(3),Oe(" ",e.modelLabel("GEMINI_MODEL","gemini-2.5-pro")," "),h(7),E("checked",e.useLocation()),h(3),E("checked",e.useWeather()),h(7),T(e.psLoading()?29:30),h(2),E("formGroup",e.form),h(),at(e.groups)}}function EO(t,n){if(t&1&&(f(0,"p",4),v(1),p()),t&2){let e=b();h(),te(e.saveError())}}function MO(t,n){t&1&&L(0,"mat-spinner",8)}var ug=[{title:"Gemini (Cosmic Voice)",fields:[{key:"GEMINI_API_KEY",label:"API Key",type:"password",placeholder:"Gemini API key",isSecret:!0},{key:"GEMINI_MODEL",label:"Model",type:"text"},{key:"GEMINI_BASE_URL",label:"Base URL",type:"text"}]},{title:"Ollama (Inner Voices)",fields:[{key:"OLLAMA_BASE_URL",label:"Base URL",type:"text"},{key:"OLLAMA_WHISPER_MODEL",label:"Inner Whisper model",type:"text"},{key:"OLLAMA_SHOUT_MODEL",label:"Inner Shout model",type:"text"}]},{title:"Last.fm (Album art)",fields:[{key:"LASTFM_API_KEY",label:"API Key",type:"password",placeholder:"Last.fm read API key",isSecret:!0},{key:"LASTFM_BASE_URL",label:"Base URL",type:"text"}]},{title:"Clementine",fields:[{key:"CLEMENTINE_DB_PATH",label:"Database path",type:"text",placeholder:"Path to clementine.db copy"},{key:"CLEMENTINE_EXE_PATH",label:"Executable path",type:"text"},{key:"CLEMENTINE_MATCH_THRESHOLD",label:"Match threshold",type:"number"}]},{title:"Recommendations",fields:[{key:"RECOMMENDATION_MIN_TRACKS",label:"Min tracks",type:"number"},{key:"RECOMMENDATION_MAX_TRACKS",label:"Max tracks",type:"number"},{key:"RECOMMENDATION_SUGGESTION_CACHE_MINUTES",label:"Suggestion cache (min)",type:"number"},{key:"RECOMMENDATION_HISTORY_MAX_ROWS",label:"History cap (rows)",type:"number"},{key:"AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS",label:"Auto-switch to Discuss mode after recommendations load",type:"checkbox"}]},{title:"Session memory",fields:[{key:"SESSION_MEMORY_SIZE",label:"Memory size (replies)",type:"number"},{key:"SESSION_DEFAULT_TRACK_DURATION_SECONDS",label:"Default track duration (s)",type:"number"}]},{title:"AI Settings",fields:[{key:"DIARY_SYSTEM_INSTRUCTION",label:"Diary system instruction",type:"textarea"},{key:"MOOD_ANNOTATION_POETIC",label:"Mood annotation: Poetic",type:"text"},{key:"MOOD_ANNOTATION_HUMOROUS",label:"Mood annotation: Humorous",type:"text"},{key:"MOOD_ANNOTATION_COSMIC",label:"Mood annotation: Cosmic",type:"text"},{key:"MOOD_ANNOTATION_MINIMALIST",label:"Mood annotation: Minimalist",type:"text"},{key:"MOOD_ANNOTATION_ROMANTIC",label:"Mood annotation: Romantic",type:"text"},{key:"MOOD_ANNOTATION_CHAOTIC",label:"Mood annotation: Chaotic",type:"text"},{key:"MOOD_ANNOTATION_NOIR",label:"Mood annotation: Noir",type:"text"},{key:"MOOD_ANNOTATION_PSYCHEDELIC",label:"Mood annotation: Psychedelic",type:"text"}]},{title:"Personalization",fields:[{key:"AVOIDED_ARTISTS",label:"Avoid these artists (one per line)",type:"textarea",placeholder:"Enter artist names, one per line\u2026",clearable:!0}]}],JD="reco-provider",dg=new Set(ug.flatMap(t=>t.fields).filter(t=>t.type==="checkbox").map(t=>t.key)),gu=class t{constructor(n,e,i,r){this.fb=n;this.settingsService=e;this.promptSetService=i;this.dialogRef=r}form;loading=C(!0);saving=C(!1);saveError=C(null);groups=ug;defaults=C({});provider=C(localStorage.getItem(JD)??"gemini");useLocation=C(!1);useWeather=C(!1);revealed=C({});psLoading=C(!1);psSaving=C(!1);psError=C(null);editingId=C(null);addingNew=C(!1);editName=C("");editUseSession=C(!0);editPrompt=C("");ngOnInit(){let n={};for(let e of ug)for(let i of e.fields)n[i.key]=i.type==="checkbox"?!1:"";this.form=this.fb.group(n),this.psLoading.set(!0),this.promptSetService.loadAll().subscribe({error:()=>{}}),mr({settings:this.settingsService.getSettings(),defaults:this.settingsService.getDefaults()}).subscribe({next:({settings:e,defaults:i})=>{this.defaults.set(i);for(let r of dg)this.form.get(r)?.setValue(i[r]==="true");for(let r of e.settings)dg.has(r.key)?r.value!==null&&this.form.get(r.key)?.setValue(r.value==="true"):this.form.contains(r.key)&&this.form.get(r.key)?.setValue(r.value??""),r.key==="USE_USER_LOCATION"&&this.useLocation.set(r.value==="true"),r.key==="USE_CURRENT_WEATHER"&&this.useWeather.set(r.value==="true");this.loading.set(!1),this.psLoading.set(!1)},error:()=>{this.loading.set(!1),this.psLoading.set(!1)}})}selectProvider(n){this.provider.set(n),localStorage.setItem(JD,n)}modelLabel(n,e){return this.form.get(n)?.value?.trim()||e}isRevealed(n){return this.revealed()[n]??!1}toggleReveal(n){this.revealed.update(e=>le(I({},e),{[n]:!e[n]}))}fieldType(n){return n.type==="password"?this.isRevealed(n.key)?"text":"password":"text"}placeholderFor(n){return this.defaults()[n.key]??n.placeholder??""}resetField(n){let e=this.defaults()[n];e!==void 0&&this.form.get(n)?.setValue(dg.has(n)?e==="true":e)}clearField(n){this.form.get(n)?.setValue("")}get promptSets(){return this.promptSetService.promptSets}startEdit(n){this.editingId.set(n.id),this.editName.set(n.name),this.editUseSession.set(n.useSession),this.editPrompt.set(n.recommendationPrompt),this.addingNew.set(!1),this.psError.set(null)}cancelEdit(){this.editingId.set(null),this.addingNew.set(!1),this.psError.set(null)}startAdd(){this.addingNew.set(!0),this.editingId.set(null),this.editName.set(""),this.editUseSession.set(!0),this.editPrompt.set(""),this.psError.set(null)}saveEdit(n){let e=this.editName().trim();if(!e){this.psError.set("Name is required.");return}this.psSaving.set(!0),this.psError.set(null),this.promptSetService.update(n,{name:e,useSession:this.editUseSession(),recommendationPrompt:this.editPrompt()}).subscribe({next:()=>{this.psSaving.set(!1),this.editingId.set(null)},error:i=>{this.psSaving.set(!1),this.psError.set(i?.error?.error??"Could not save.")}})}saveNew(){let n=this.editName().trim();if(!n){this.psError.set("Name is required.");return}this.psSaving.set(!0),this.psError.set(null),this.promptSetService.create({name:n,useSession:this.editUseSession(),recommendationPrompt:this.editPrompt()}).subscribe({next:()=>{this.psSaving.set(!1),this.addingNew.set(!1)},error:e=>{this.psSaving.set(!1),this.psError.set(e?.error?.error??"Could not create.")}})}deletePromptSet(n){confirm(`Delete prompt set "${n.name}"? This cannot be undone.`)&&this.promptSetService.delete(n.id).subscribe({error:()=>{}})}save(){if(this.saving())return;this.saving.set(!0),this.saveError.set(null);let n={},e=this.form.value;for(let i of Object.keys(e)){let r=e[i];typeof r=="boolean"?n[i]=r?"true":"false":n[i]=r.trim()===""?null:r.trim()}n.USE_USER_LOCATION=this.useLocation()?"true":"false",n.USE_CURRENT_WEATHER=this.useWeather()?"true":"false",this.settingsService.updateSettings({settings:n}).subscribe({next:()=>{this.saving.set(!1),this.dialogRef.close(!0)},error:()=>{this.saving.set(!1),this.saveError.set("Could not save settings. Please try again.")}})}cancel(){this.dialogRef.close(!1)}static \u0275fac=function(e){return new(e||t)(re(fD),re(Xo),re(Jo),re(qi))};static \u0275cmp=S({type:t,selectors:[["app-settings-modal"]],decls:14,vars:5,consts:[["mat-dialog-title","",1,"settings-title"],["aria-hidden","true"],[1,"settings-content"],["role","status",1,"settings-loading"],["role","alert",1,"settings-error"],["align","end",1,"settings-actions"],["mat-button","","type","button",3,"click","disabled"],["mat-flat-button","","color","primary","type","button",3,"click","disabled"],["diameter","18",1,"btn-spinner"],["diameter","36"],[1,"settings-group"],[1,"settings-group-title"],["aria-label","AI provider",1,"provider-toggle",3,"change","value"],["value","inner-whisper","aria-label","Inner Whisper"],["src","/icons/llama3-logo.png","alt","","aria-hidden","true",1,"provider-icon"],["value","inner-shout","aria-label","Inner Shout"],["src","/icons/gemma4.png","alt","","aria-hidden","true",1,"provider-icon"],["value","gemini","aria-label","Cosmic Voice"],["src","/icons/gemini.svg","alt","","aria-hidden","true",1,"provider-icon"],[1,"settings-group-hint"],[1,"checkbox-row"],["aria-label","Send user location to AI",3,"change","checked"],["aria-label","Send current weather to AI",3,"change","checked"],[1,"ps-hint"],[1,"settings-form",3,"submit","formGroup"],[1,"ps-row"],[1,"ps-form"],["mat-stroked-button","","type","button",1,"ps-add-btn"],["role","alert",1,"ps-error"],["appearance","outline","floatLabel","always",1,"ps-name-field"],["matInput","","name","psEditName",3,"ngModelChange","ngModel"],["name","psEditSession",3,"ngModelChange","ngModel"],["appearance","outline","floatLabel","always",1,"ps-prompt-field"],["matInput","","name","psEditPrompt","rows","6","placeholder","You are an expert music discovery assistant\u2026",1,"settings-textarea",3,"ngModelChange","ngModel"],[1,"ps-form-actions"],[1,"ps-name"],[1,"ps-session-icon",3,"matTooltip"],["mat-icon-button","","type","button","matTooltip","Edit","aria-label","Edit prompt set",3,"click"],["mat-icon-button","","type","button","matTooltip","Delete","aria-label","Delete prompt set",3,"click"],["matInput","","name","psNewName",3,"ngModelChange","ngModel"],["name","psNewSession",3,"ngModelChange","ngModel"],["matInput","","name","psNewPrompt","rows","6","placeholder","You are an expert music discovery assistant\u2026",1,"settings-textarea",3,"ngModelChange","ngModel"],["mat-stroked-button","","type","button",1,"ps-add-btn",3,"click"],[1,"field-row",3,"field-row--resettable"],[1,"field-row"],[1,"settings-checkbox",3,"formControlName"],["appearance","outline","floatLabel","always",1,"settings-field"],["mat-icon-button","","type","button","matTooltip","Reset to default",1,"reset-field-btn"],["mat-icon-button","","type","button","matTooltip","Clear all",1,"reset-field-btn"],["matInput","","rows","5","autocomplete","off","spellcheck","false",1,"settings-textarea",3,"formControlName","placeholder"],["matInput","","autocomplete","off","spellcheck","false",3,"type","formControlName","placeholder"],["matSuffix","","mat-icon-button","","type","button",3,"matTooltip"],["matSuffix","","mat-icon-button","","type","button",3,"click","matTooltip"],["mat-icon-button","","type","button","matTooltip","Reset to default",1,"reset-field-btn",3,"click"],["mat-icon-button","","type","button","matTooltip","Clear all",1,"reset-field-btn",3,"click"]],template:function(e,i){e&1&&(f(0,"h2",0)(1,"mat-icon",1),v(2,"settings"),p(),v(3,` Settings
`),p(),f(4,"mat-dialog-content",2),k(5,oO,4,0,"div",3)(6,wO,34,8),k(7,EO,2,1,"p",4),p(),f(8,"mat-dialog-actions",5)(9,"button",6),w("click",function(){return i.cancel()}),v(10,"Cancel"),p(),f(11,"button",7),w("click",function(){return i.save()}),k(12,MO,1,0,"mat-spinner",8),v(13," Save "),p()()),e&2&&(h(5),T(i.loading()?5:6),h(2),T(i.saveError()?7:-1),h(2),E("disabled",i.saving()),h(2),E("disabled",i.loading()||i.saving()),h(),T(i.saving()?12:-1))},dependencies:[mD,cD,eu,JC,eD,Zh,pD,Kr,Kh,ht,Pn,It,lu,Gs,sa,AD,ag,Qo,jd,EC,Hd,Ln,Ji,Ys,qs,lg,ut,dt,fu,uu,pu,mu,er,Vn],styles:[".settings-title[_ngcontent-%COMP%]{display:flex;align-items:center;gap:8px;font-family:var(--reco-font);font-size:1.1rem;color:var(--reco-primary)}.settings-title[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:1.2rem;width:1.2rem;height:1.2rem}.settings-content[_ngcontent-%COMP%]{min-width:520px;max-width:680px;max-height:72vh;padding:8px 24px}.settings-loading[_ngcontent-%COMP%]{display:flex;flex-direction:column;align-items:center;gap:12px;padding:32px 0;color:var(--reco-text-muted);font-size:.9rem}.settings-form[_ngcontent-%COMP%]{display:flex;flex-direction:column;gap:20px}.settings-group-hint[_ngcontent-%COMP%]{font-size:.8rem;color:var(--reco-text-muted);margin:0 0 4px;line-height:1.4}.checkbox-row[_ngcontent-%COMP%]{padding:2px 0}.provider-toggle[_ngcontent-%COMP%]{width:100%}.provider-toggle[_ngcontent-%COMP%]   mat-button-toggle[_ngcontent-%COMP%]{flex:1;font-size:.8rem}.provider-toggle[_ngcontent-%COMP%]   .provider-icon[_ngcontent-%COMP%]{width:16px;height:16px;vertical-align:middle;margin-right:4px}.settings-group[_ngcontent-%COMP%]{display:flex;flex-direction:column;gap:8px}.settings-group-title[_ngcontent-%COMP%]{font-family:var(--reco-font);font-size:.75rem;font-weight:700;text-transform:uppercase;letter-spacing:.08em;color:var(--reco-text-muted);margin:0 0 4px;padding-bottom:4px;border-bottom:1px solid var(--reco-border)}.settings-field[_ngcontent-%COMP%]{width:100%}.settings-textarea[_ngcontent-%COMP%]{font-family:var(--reco-font-bubble, monospace);font-size:.8rem;line-height:1.5;resize:vertical;min-height:96px}.field-row[_ngcontent-%COMP%]{display:flex;align-items:flex-start;gap:4px}.field-row--resettable[_ngcontent-%COMP%]   .settings-field[_ngcontent-%COMP%], .settings-checkbox[_ngcontent-%COMP%]{flex:1}.reset-field-btn[_ngcontent-%COMP%]{flex-shrink:0;margin-top:6px;color:var(--reco-text-muted);--mdc-icon-button-state-layer-size: 28px;--mdc-icon-button-icon-size: 18px}.reset-field-btn[_ngcontent-%COMP%]:hover{color:var(--reco-primary)}.ps-row[_ngcontent-%COMP%]{display:flex;align-items:center;gap:4px;padding:4px 0;border-bottom:1px solid var(--reco-border)}.ps-name[_ngcontent-%COMP%]{flex:1;font-size:.88rem;font-family:var(--reco-font);color:var(--reco-text);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.ps-session-icon[_ngcontent-%COMP%]{font-size:1rem;width:1rem;height:1rem;color:var(--reco-text-muted);flex-shrink:0}.ps-form[_ngcontent-%COMP%]{display:flex;flex-direction:column;gap:8px;padding:8px 0;width:100%}.ps-name-field[_ngcontent-%COMP%], .ps-prompt-field[_ngcontent-%COMP%]{width:100%}.ps-form-actions[_ngcontent-%COMP%]{display:flex;gap:8px}.ps-add-btn[_ngcontent-%COMP%]{align-self:flex-start;margin-top:4px;font-size:.82rem}.ps-hint[_ngcontent-%COMP%]{font-size:.82rem;color:var(--reco-text-muted);margin:0}.ps-error[_ngcontent-%COMP%]{color:var(--reco-error);font-size:.82rem;margin:4px 0 0}.settings-actions[_ngcontent-%COMP%]{padding:12px 24px 16px;gap:8px}.settings-error[_ngcontent-%COMP%]{color:var(--reco-error);font-size:.85rem;margin:8px 0 0}.btn-spinner[_ngcontent-%COMP%]{display:inline-block;margin-right:6px;vertical-align:middle}"]})};var fg=new y("MAT_DATE_LOCALE",{providedIn:"root",factory:()=>c(Lo)}),ca="Method not implemented",Vt=class{locale;_localeChanges=new M;localeChanges=this._localeChanges;setTime(n,e,i,r){throw new Error(ca)}getHours(n){throw new Error(ca)}getMinutes(n){throw new Error(ca)}getSeconds(n){throw new Error(ca)}parseTime(n,e){throw new Error(ca)}addSeconds(n,e){throw new Error(ca)}getValidDateOrNull(n){return this.isDateInstance(n)&&this.isValid(n)?n:null}deserialize(n){return n==null||this.isDateInstance(n)&&this.isValid(n)?n:this.invalid()}setLocale(n){this.locale=n,this._localeChanges.next()}compareDate(n,e){return this.getYear(n)-this.getYear(e)||this.getMonth(n)-this.getMonth(e)||this.getDate(n)-this.getDate(e)}compareTime(n,e){return this.getHours(n)-this.getHours(e)||this.getMinutes(n)-this.getMinutes(e)||this.getSeconds(n)-this.getSeconds(e)}sameDate(n,e){if(n&&e){let i=this.isValid(n),r=this.isValid(e);return i&&r?!this.compareDate(n,e):i==r}return n==e}sameTime(n,e){if(n&&e){let i=this.isValid(n),r=this.isValid(e);return i&&r?!this.compareTime(n,e):i==r}return n==e}clampDate(n,e,i){return e&&this.compareDate(n,e)<0?e:i&&this.compareDate(n,i)>0?i:n}},Jr=new y("mat-date-formats");var IO=["mat-calendar-body",""];function SO(t,n){return this._trackRow(n)}var ox=(t,n)=>n.id;function kO(t,n){if(t&1&&(Le(0,"tr",0)(1,"td",3),v(2),He()()),t&2){let e=b();h(),mt("padding-top",e._cellPadding)("padding-bottom",e._cellPadding),N("colspan",e.numCols),h(),Oe(" ",e.label," ")}}function TO(t,n){if(t&1&&(Le(0,"td",3),v(1),He()),t&2){let e=b(2);mt("padding-top",e._cellPadding)("padding-bottom",e._cellPadding),N("colspan",e._firstRowOffset),h(),Oe(" ",e._firstRowOffset>=e.labelMinRequiredCells?e.label:""," ")}}function AO(t,n){if(t&1){let e=se();Le(0,"td",6)(1,"button",7),Li("click",function(r){let o=V(e).$implicit,a=b(2);return B(a._cellClicked(o,r))})("focus",function(r){let o=V(e).$implicit,a=b(2);return B(a._emitActiveDateChange(o,r))}),Le(2,"span",8),v(3),He(),Et(4,"span",9),He()()}if(t&2){let e=n.$implicit,i=n.$index,r=b().$index,o=b();mt("width",o._cellWidth)("padding-top",o._cellPadding)("padding-bottom",o._cellPadding),N("data-mat-row",r)("data-mat-col",i),h(),st(e.cssClasses),R("mat-calendar-body-disabled",!e.enabled)("mat-calendar-body-active",o._isActiveCell(r,i))("mat-calendar-body-range-start",o._isRangeStart(e.compareValue))("mat-calendar-body-range-end",o._isRangeEnd(e.compareValue))("mat-calendar-body-in-range",o._isInRange(e.compareValue))("mat-calendar-body-comparison-bridge-start",o._isComparisonBridgeStart(e.compareValue,r,i))("mat-calendar-body-comparison-bridge-end",o._isComparisonBridgeEnd(e.compareValue,r,i))("mat-calendar-body-comparison-start",o._isComparisonStart(e.compareValue))("mat-calendar-body-comparison-end",o._isComparisonEnd(e.compareValue))("mat-calendar-body-in-comparison-range",o._isInComparisonRange(e.compareValue))("mat-calendar-body-preview-start",o._isPreviewStart(e.compareValue))("mat-calendar-body-preview-end",o._isPreviewEnd(e.compareValue))("mat-calendar-body-in-preview",o._isInPreview(e.compareValue)),Ze("tabIndex",o._isActiveCell(r,i)?0:-1),N("aria-label",e.ariaLabel)("aria-disabled",!e.enabled||null)("aria-pressed",o._isSelected(e.compareValue))("aria-current",o.todayValue===e.compareValue?"date":null)("aria-describedby",o._getDescribedby(e.compareValue)),h(),R("mat-calendar-body-selected",o._isSelected(e.compareValue))("mat-calendar-body-comparison-identical",o._isComparisonIdentical(e.compareValue))("mat-calendar-body-today",o.todayValue===e.compareValue),h(),Oe(" ",e.displayValue," ")}}function RO(t,n){if(t&1&&(Le(0,"tr",1),k(1,TO,2,6,"td",4),ot(2,AO,5,49,"td",5,ox),He()),t&2){let e=n.$implicit,i=n.$index,r=b();h(),T(i===0&&r._firstRowOffset?1:-1),h(),at(e)}}function OO(t,n){if(t&1&&(f(0,"th",2)(1,"span",6),v(2),p(),f(3,"span",3),v(4),p()()),t&2){let e=n.$implicit;h(2),te(e.long),h(2),te(e.narrow)}}var NO=["*"];function FO(t,n){}function PO(t,n){if(t&1){let e=se();f(0,"mat-month-view",4),Po("activeDateChange",function(r){V(e);let o=b();return us(o.activeDate,r)||(o.activeDate=r),B(r)}),w("_userSelection",function(r){V(e);let o=b();return B(o._dateSelected(r))})("dragStarted",function(r){V(e);let o=b();return B(o._dragStarted(r))})("dragEnded",function(r){V(e);let o=b();return B(o._dragEnded(r))}),p()}if(t&2){let e=b();Fo("activeDate",e.activeDate),E("selected",e.selected)("dateFilter",e.dateFilter)("maxDate",e.maxDate)("minDate",e.minDate)("dateClass",e.dateClass)("comparisonStart",e.comparisonStart)("comparisonEnd",e.comparisonEnd)("startDateAccessibleName",e.startDateAccessibleName)("endDateAccessibleName",e.endDateAccessibleName)("activeDrag",e._activeDrag)}}function LO(t,n){if(t&1){let e=se();f(0,"mat-year-view",5),Po("activeDateChange",function(r){V(e);let o=b();return us(o.activeDate,r)||(o.activeDate=r),B(r)}),w("monthSelected",function(r){V(e);let o=b();return B(o._monthSelectedInYearView(r))})("selectedChange",function(r){V(e);let o=b();return B(o._goToDateInView(r,"month"))}),p()}if(t&2){let e=b();Fo("activeDate",e.activeDate),E("selected",e.selected)("dateFilter",e.dateFilter)("maxDate",e.maxDate)("minDate",e.minDate)("dateClass",e.dateClass)}}function VO(t,n){if(t&1){let e=se();f(0,"mat-multi-year-view",6),Po("activeDateChange",function(r){V(e);let o=b();return us(o.activeDate,r)||(o.activeDate=r),B(r)}),w("yearSelected",function(r){V(e);let o=b();return B(o._yearSelectedInMultiYearView(r))})("selectedChange",function(r){V(e);let o=b();return B(o._goToDateInView(r,"year"))}),p()}if(t&2){let e=b();Fo("activeDate",e.activeDate),E("selected",e.selected)("dateFilter",e.dateFilter)("maxDate",e.maxDate)("minDate",e.minDate)("dateClass",e.dateClass)}}function BO(t,n){}var jO=["button"],HO=[[["","matDatepickerToggleIcon",""]]],UO=["[matDatepickerToggleIcon]"];function zO(t,n){t&1&&(Dt(),f(0,"svg",2),L(1,"path",3),p())}var ua=(()=>{class t{changes=new M;calendarLabel="Calendar";openCalendarLabel="Open calendar";closeCalendarLabel="Close calendar";prevMonthLabel="Previous month";nextMonthLabel="Next month";prevYearLabel="Previous year";nextYearLabel="Next year";prevMultiYearLabel="Previous 24 years";nextMultiYearLabel="Next 24 years";switchToMonthViewLabel="Choose date";switchToMultiYearViewLabel="Choose month and year";startDateLabel="Start date";endDateLabel="End date";comparisonDateLabel="Comparison range";formatYearRange(e,i){return`${e} \u2013 ${i}`}formatYearRangeLabel(e,i){return`${e} to ${i}`}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})(),$O=0,Xs=class{value;displayValue;ariaLabel;enabled;compareValue;rawValue;id=$O++;cssClasses;constructor(n,e,i,r,o,a=n,s){this.value=n,this.displayValue=e,this.ariaLabel=i,this.enabled=r,this.compareValue=a,this.rawValue=s,this.cssClasses=o instanceof Set?Array.from(o):o}},WO={passive:!1,capture:!0},_u={passive:!0,capture:!0},ex={passive:!0},da=(()=>{class t{_elementRef=c(P);_ngZone=c(j);_platform=c(pe);_intl=c(ua);_eventCleanups;_skipNextFocus=!1;_focusActiveCellAfterViewChecked=!1;label;rows;todayValue;startValue;endValue;labelMinRequiredCells;numCols=7;activeCell=0;ngAfterViewChecked(){this._focusActiveCellAfterViewChecked&&(this._focusActiveCell(),this._focusActiveCellAfterViewChecked=!1)}isRange=!1;cellAspectRatio=1;comparisonStart=null;comparisonEnd=null;previewStart=null;previewEnd=null;startDateAccessibleName=null;endDateAccessibleName=null;selectedValueChange=new A;previewChange=new A;activeDateChange=new A;dragStarted=new A;dragEnded=new A;_firstRowOffset;_cellPadding;_cellWidth;_startDateLabelId;_endDateLabelId;_comparisonStartDateLabelId;_comparisonEndDateLabelId;_didDragSinceMouseDown=!1;_injector=c(W);comparisonDateAccessibleName=this._intl.comparisonDateLabel;_trackRow=e=>e;constructor(){let e=c(Re),i=c(De);this._startDateLabelId=i.getId("mat-calendar-body-start-"),this._endDateLabelId=i.getId("mat-calendar-body-end-"),this._comparisonStartDateLabelId=i.getId("mat-calendar-body-comparison-start-"),this._comparisonEndDateLabelId=i.getId("mat-calendar-body-comparison-end-"),c(Ne).load(un),this._ngZone.runOutsideAngular(()=>{let r=this._elementRef.nativeElement,o=[e.listen(r,"touchmove",this._touchmoveHandler,WO),e.listen(r,"mouseenter",this._enterHandler,_u),e.listen(r,"focus",this._enterHandler,_u),e.listen(r,"mouseleave",this._leaveHandler,_u),e.listen(r,"blur",this._leaveHandler,_u),e.listen(r,"mousedown",this._mousedownHandler,ex),e.listen(r,"touchstart",this._mousedownHandler,ex)];this._platform.isBrowser&&o.push(e.listen("window","mouseup",this._mouseupHandler),e.listen("window","touchend",this._touchendHandler)),this._eventCleanups=o})}_cellClicked(e,i){this._didDragSinceMouseDown||e.enabled&&this.selectedValueChange.emit({value:e.value,event:i})}_emitActiveDateChange(e,i){e.enabled&&this.activeDateChange.emit({value:e.value,event:i})}_isSelected(e){return this.startValue===e||this.endValue===e}ngOnChanges(e){let i=e.numCols,{rows:r,numCols:o}=this;(e.rows||i)&&(this._firstRowOffset=r&&r.length&&r[0].length?o-r[0].length:0),(e.cellAspectRatio||i||!this._cellPadding)&&(this._cellPadding=`${50*this.cellAspectRatio/o}%`),(i||!this._cellWidth)&&(this._cellWidth=`${100/o}%`)}ngOnDestroy(){this._eventCleanups.forEach(e=>e())}_isActiveCell(e,i){let r=e*this.numCols+i;return e&&(r-=this._firstRowOffset),r==this.activeCell}_focusActiveCell(e=!0){Xe(()=>{setTimeout(()=>{let i=this._elementRef.nativeElement.querySelector(".mat-calendar-body-active");i&&(e||(this._skipNextFocus=!0),i.focus())})},{injector:this._injector})}_scheduleFocusActiveCellAfterViewChecked(){this._focusActiveCellAfterViewChecked=!0}_isRangeStart(e){return hg(e,this.startValue,this.endValue)}_isRangeEnd(e){return gg(e,this.startValue,this.endValue)}_isInRange(e){return _g(e,this.startValue,this.endValue,this.isRange)}_isComparisonStart(e){return hg(e,this.comparisonStart,this.comparisonEnd)}_isComparisonBridgeStart(e,i,r){if(!this._isComparisonStart(e)||this._isRangeStart(e)||!this._isInRange(e))return!1;let o=this.rows[i][r-1];if(!o){let a=this.rows[i-1];o=a&&a[a.length-1]}return o&&!this._isRangeEnd(o.compareValue)}_isComparisonBridgeEnd(e,i,r){if(!this._isComparisonEnd(e)||this._isRangeEnd(e)||!this._isInRange(e))return!1;let o=this.rows[i][r+1];if(!o){let a=this.rows[i+1];o=a&&a[0]}return o&&!this._isRangeStart(o.compareValue)}_isComparisonEnd(e){return gg(e,this.comparisonStart,this.comparisonEnd)}_isInComparisonRange(e){return _g(e,this.comparisonStart,this.comparisonEnd,this.isRange)}_isComparisonIdentical(e){return this.comparisonStart===this.comparisonEnd&&e===this.comparisonStart}_isPreviewStart(e){return hg(e,this.previewStart,this.previewEnd)}_isPreviewEnd(e){return gg(e,this.previewStart,this.previewEnd)}_isInPreview(e){return _g(e,this.previewStart,this.previewEnd,this.isRange)}_getDescribedby(e){if(!this.isRange)return null;if(this.startValue===e&&this.endValue===e)return`${this._startDateLabelId} ${this._endDateLabelId}`;if(this.startValue===e)return this._startDateLabelId;if(this.endValue===e)return this._endDateLabelId;if(this.comparisonStart!==null&&this.comparisonEnd!==null){if(e===this.comparisonStart&&e===this.comparisonEnd)return`${this._comparisonStartDateLabelId} ${this._comparisonEndDateLabelId}`;if(e===this.comparisonStart)return this._comparisonStartDateLabelId;if(e===this.comparisonEnd)return this._comparisonEndDateLabelId}return null}_enterHandler=e=>{if(this._skipNextFocus&&e.type==="focus"){this._skipNextFocus=!1;return}if(e.target&&this.isRange){let i=this._getCellFromElement(e.target);i&&this._ngZone.run(()=>this.previewChange.emit({value:i.enabled?i:null,event:e}))}};_touchmoveHandler=e=>{if(!this.isRange)return;let i=tx(e),r=i?this._getCellFromElement(i):null;i!==e.target&&(this._didDragSinceMouseDown=!0),pg(e.target)&&e.preventDefault(),this._ngZone.run(()=>this.previewChange.emit({value:r?.enabled?r:null,event:e}))};_leaveHandler=e=>{this.previewEnd!==null&&this.isRange&&(e.type!=="blur"&&(this._didDragSinceMouseDown=!0),e.target&&this._getCellFromElement(e.target)&&!(e.relatedTarget&&this._getCellFromElement(e.relatedTarget))&&this._ngZone.run(()=>this.previewChange.emit({value:null,event:e})))};_mousedownHandler=e=>{if(!this.isRange)return;this._didDragSinceMouseDown=!1;let i=e.target&&this._getCellFromElement(e.target);!i||!this._isInRange(i.compareValue)||this._ngZone.run(()=>{this.dragStarted.emit({value:i.rawValue,event:e})})};_mouseupHandler=e=>{if(!this.isRange)return;let i=pg(e.target);if(!i){this._ngZone.run(()=>{this.dragEnded.emit({value:null,event:e})});return}i.closest(".mat-calendar-body")===this._elementRef.nativeElement&&this._ngZone.run(()=>{let r=this._getCellFromElement(i);this.dragEnded.emit({value:r?.rawValue??null,event:e})})};_touchendHandler=e=>{let i=tx(e);i&&this._mouseupHandler({target:i})};_getCellFromElement(e){let i=pg(e);if(i){let r=i.getAttribute("data-mat-row"),o=i.getAttribute("data-mat-col");if(r&&o)return this.rows[parseInt(r)]?.[parseInt(o)]||null}return null}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["","mat-calendar-body",""]],hostAttrs:[1,"mat-calendar-body"],inputs:{label:"label",rows:"rows",todayValue:"todayValue",startValue:"startValue",endValue:"endValue",labelMinRequiredCells:"labelMinRequiredCells",numCols:"numCols",activeCell:"activeCell",isRange:"isRange",cellAspectRatio:"cellAspectRatio",comparisonStart:"comparisonStart",comparisonEnd:"comparisonEnd",previewStart:"previewStart",previewEnd:"previewEnd",startDateAccessibleName:"startDateAccessibleName",endDateAccessibleName:"endDateAccessibleName"},outputs:{selectedValueChange:"selectedValueChange",previewChange:"previewChange",activeDateChange:"activeDateChange",dragStarted:"dragStarted",dragEnded:"dragEnded"},exportAs:["matCalendarBody"],features:[je],attrs:IO,decls:11,vars:11,consts:[["aria-hidden","true"],["role","row"],[1,"mat-calendar-body-hidden-label",3,"id"],[1,"mat-calendar-body-label"],[1,"mat-calendar-body-label",3,"paddingTop","paddingBottom"],["role","gridcell",1,"mat-calendar-body-cell-container",3,"width","paddingTop","paddingBottom"],["role","gridcell",1,"mat-calendar-body-cell-container"],["type","button",1,"mat-calendar-body-cell",3,"click","focus","tabindex"],[1,"mat-calendar-body-cell-content","mat-focus-indicator"],["aria-hidden","true",1,"mat-calendar-body-cell-preview"]],template:function(i,r){i&1&&(k(0,kO,3,6,"tr",0),ot(1,RO,4,1,"tr",1,SO,!0),Le(3,"span",2),v(4),He(),Le(5,"span",2),v(6),He(),Le(7,"span",2),v(8),He(),Le(9,"span",2),v(10),He()),i&2&&(T(r._firstRowOffset<r.labelMinRequiredCells?0:-1),h(),at(r.rows),h(2),Ze("id",r._startDateLabelId),h(),Oe(" ",r.startDateAccessibleName,`
`),h(),Ze("id",r._endDateLabelId),h(),Oe(" ",r.endDateAccessibleName,`
`),h(),Ze("id",r._comparisonStartDateLabelId),h(),ds(" ",r.comparisonDateAccessibleName," ",r.startDateAccessibleName,`
`),h(),Ze("id",r._comparisonEndDateLabelId),h(),ds(" ",r.comparisonDateAccessibleName," ",r.endDateAccessibleName,`
`))},styles:[`.mat-calendar-body {
  min-width: 224px;
}

.mat-calendar-body-today:not(.mat-calendar-body-selected):not(.mat-calendar-body-comparison-identical) {
  border-color: var(--mat-datepicker-calendar-date-today-outline-color, var(--mat-sys-primary));
}

.mat-calendar-body-label {
  height: 0;
  line-height: 0;
  text-align: start;
  padding-left: 4.7142857143%;
  padding-right: 4.7142857143%;
  font-size: var(--mat-datepicker-calendar-body-label-text-size, var(--mat-sys-title-small-size));
  font-weight: var(--mat-datepicker-calendar-body-label-text-weight, var(--mat-sys-title-small-weight));
  color: var(--mat-datepicker-calendar-body-label-text-color, var(--mat-sys-on-surface));
}

.mat-calendar-body-hidden-label {
  display: none;
}

.mat-calendar-body-cell-container {
  position: relative;
  height: 0;
  line-height: 0;
}

.mat-calendar-body-cell {
  position: absolute;
  top: 0;
  left: 0;
  width: 100%;
  height: 100%;
  background: none;
  text-align: center;
  outline: none;
  margin: 0;
  font-family: var(--mat-datepicker-calendar-text-font, var(--mat-sys-body-medium-font));
  font-size: var(--mat-datepicker-calendar-text-size, var(--mat-sys-body-medium-size));
  -webkit-user-select: none;
  user-select: none;
  cursor: pointer;
  outline: none;
  border: none;
  -webkit-tap-highlight-color: transparent;
}
.mat-calendar-body-cell::-moz-focus-inner {
  border: 0;
}

.mat-calendar-body-cell::before,
.mat-calendar-body-cell::after,
.mat-calendar-body-cell-preview {
  content: "";
  position: absolute;
  top: 5%;
  left: 0;
  z-index: 0;
  box-sizing: border-box;
  display: block;
  height: 90%;
  width: 100%;
}

.mat-calendar-body-range-start:not(.mat-calendar-body-in-comparison-range)::before,
.mat-calendar-body-range-start::after,
.mat-calendar-body-comparison-start:not(.mat-calendar-body-comparison-bridge-start)::before,
.mat-calendar-body-comparison-start::after,
.mat-calendar-body-preview-start .mat-calendar-body-cell-preview {
  left: 5%;
  width: 95%;
  border-top-left-radius: 999px;
  border-bottom-left-radius: 999px;
}
[dir=rtl] .mat-calendar-body-range-start:not(.mat-calendar-body-in-comparison-range)::before,
[dir=rtl] .mat-calendar-body-range-start::after,
[dir=rtl] .mat-calendar-body-comparison-start:not(.mat-calendar-body-comparison-bridge-start)::before,
[dir=rtl] .mat-calendar-body-comparison-start::after,
[dir=rtl] .mat-calendar-body-preview-start .mat-calendar-body-cell-preview {
  left: 0;
  border-radius: 0;
  border-top-right-radius: 999px;
  border-bottom-right-radius: 999px;
}

.mat-calendar-body-range-end:not(.mat-calendar-body-in-comparison-range)::before,
.mat-calendar-body-range-end::after,
.mat-calendar-body-comparison-end:not(.mat-calendar-body-comparison-bridge-end)::before,
.mat-calendar-body-comparison-end::after,
.mat-calendar-body-preview-end .mat-calendar-body-cell-preview {
  width: 95%;
  border-top-right-radius: 999px;
  border-bottom-right-radius: 999px;
}
[dir=rtl] .mat-calendar-body-range-end:not(.mat-calendar-body-in-comparison-range)::before,
[dir=rtl] .mat-calendar-body-range-end::after,
[dir=rtl] .mat-calendar-body-comparison-end:not(.mat-calendar-body-comparison-bridge-end)::before,
[dir=rtl] .mat-calendar-body-comparison-end::after,
[dir=rtl] .mat-calendar-body-preview-end .mat-calendar-body-cell-preview {
  left: 5%;
  border-radius: 0;
  border-top-left-radius: 999px;
  border-bottom-left-radius: 999px;
}

[dir=rtl] .mat-calendar-body-comparison-bridge-start.mat-calendar-body-range-end::after,
[dir=rtl] .mat-calendar-body-comparison-bridge-end.mat-calendar-body-range-start::after {
  width: 95%;
  border-top-right-radius: 999px;
  border-bottom-right-radius: 999px;
}

.mat-calendar-body-comparison-start.mat-calendar-body-range-end::after, [dir=rtl] .mat-calendar-body-comparison-start.mat-calendar-body-range-end::after,
.mat-calendar-body-comparison-end.mat-calendar-body-range-start::after,
[dir=rtl] .mat-calendar-body-comparison-end.mat-calendar-body-range-start::after {
  width: 90%;
}

.mat-calendar-body-in-preview {
  color: var(--mat-datepicker-calendar-date-preview-state-outline-color, var(--mat-sys-primary));
}
.mat-calendar-body-in-preview .mat-calendar-body-cell-preview {
  border-top: dashed 1px;
  border-bottom: dashed 1px;
}

.mat-calendar-body-preview-start .mat-calendar-body-cell-preview {
  border-left: dashed 1px;
}
[dir=rtl] .mat-calendar-body-preview-start .mat-calendar-body-cell-preview {
  border-left: 0;
  border-right: dashed 1px;
}

.mat-calendar-body-preview-end .mat-calendar-body-cell-preview {
  border-right: dashed 1px;
}
[dir=rtl] .mat-calendar-body-preview-end .mat-calendar-body-cell-preview {
  border-right: 0;
  border-left: dashed 1px;
}

.mat-calendar-body-disabled {
  cursor: default;
}
.mat-calendar-body-disabled > .mat-calendar-body-cell-content:not(.mat-calendar-body-selected):not(.mat-calendar-body-comparison-identical) {
  color: var(--mat-datepicker-calendar-date-disabled-state-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-calendar-body-disabled > .mat-calendar-body-today:not(.mat-calendar-body-selected):not(.mat-calendar-body-comparison-identical) {
  border-color: var(--mat-datepicker-calendar-date-today-disabled-state-outline-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
@media (forced-colors: active) {
  .mat-calendar-body-disabled {
    opacity: 0.5;
  }
}

.mat-calendar-body-cell-content {
  top: 5%;
  left: 5%;
  z-index: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  box-sizing: border-box;
  width: 90%;
  height: 90%;
  line-height: 1;
  border-width: 1px;
  border-style: solid;
  border-radius: 999px;
  color: var(--mat-datepicker-calendar-date-text-color, var(--mat-sys-on-surface));
  border-color: var(--mat-datepicker-calendar-date-outline-color, transparent);
}
.mat-calendar-body-cell-content.mat-focus-indicator {
  position: absolute;
}
@media (forced-colors: active) {
  .mat-calendar-body-cell-content {
    border: none;
  }
}

.cdk-keyboard-focused .mat-calendar-body-active > .mat-calendar-body-cell-content:not(.mat-calendar-body-selected):not(.mat-calendar-body-comparison-identical), .cdk-program-focused .mat-calendar-body-active > .mat-calendar-body-cell-content:not(.mat-calendar-body-selected):not(.mat-calendar-body-comparison-identical) {
  background-color: var(--mat-datepicker-calendar-date-focus-state-background-color, color-mix(in srgb, var(--mat-sys-on-surface) calc(var(--mat-sys-focus-state-layer-opacity) * 100%), transparent));
}

@media (hover: hover) {
  .mat-calendar-body-cell:not(.mat-calendar-body-disabled):hover > .mat-calendar-body-cell-content:not(.mat-calendar-body-selected):not(.mat-calendar-body-comparison-identical) {
    background-color: var(--mat-datepicker-calendar-date-hover-state-background-color, color-mix(in srgb, var(--mat-sys-on-surface) calc(var(--mat-sys-hover-state-layer-opacity) * 100%), transparent));
  }
}
.mat-calendar-body-selected {
  background-color: var(--mat-datepicker-calendar-date-selected-state-background-color, var(--mat-sys-primary));
  color: var(--mat-datepicker-calendar-date-selected-state-text-color, var(--mat-sys-on-primary));
}
.mat-calendar-body-disabled > .mat-calendar-body-selected {
  background-color: var(--mat-datepicker-calendar-date-selected-disabled-state-background-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-calendar-body-selected.mat-calendar-body-today {
  box-shadow: inset 0 0 0 1px var(--mat-datepicker-calendar-date-today-selected-state-outline-color, var(--mat-sys-primary));
}

.mat-calendar-body-in-range::before {
  background: var(--mat-datepicker-calendar-date-in-range-state-background-color, var(--mat-sys-primary-container));
}

.mat-calendar-body-comparison-identical,
.mat-calendar-body-in-comparison-range::before {
  background: var(--mat-datepicker-calendar-date-in-comparison-range-state-background-color, var(--mat-sys-tertiary-container));
}

.mat-calendar-body-comparison-identical,
.mat-calendar-body-in-comparison-range::before {
  background: var(--mat-datepicker-calendar-date-in-comparison-range-state-background-color, var(--mat-sys-tertiary-container));
}

.mat-calendar-body-comparison-bridge-start::before,
[dir=rtl] .mat-calendar-body-comparison-bridge-end::before {
  background: linear-gradient(to right, var(--mat-datepicker-calendar-date-in-range-state-background-color, var(--mat-sys-primary-container)) 50%, var(--mat-datepicker-calendar-date-in-comparison-range-state-background-color, var(--mat-sys-tertiary-container)) 50%);
}

.mat-calendar-body-comparison-bridge-end::before,
[dir=rtl] .mat-calendar-body-comparison-bridge-start::before {
  background: linear-gradient(to left, var(--mat-datepicker-calendar-date-in-range-state-background-color, var(--mat-sys-primary-container)) 50%, var(--mat-datepicker-calendar-date-in-comparison-range-state-background-color, var(--mat-sys-tertiary-container)) 50%);
}

.mat-calendar-body-in-range > .mat-calendar-body-comparison-identical,
.mat-calendar-body-in-comparison-range.mat-calendar-body-in-range::after {
  background: var(--mat-datepicker-calendar-date-in-overlap-range-state-background-color, var(--mat-sys-secondary-container));
}

.mat-calendar-body-comparison-identical.mat-calendar-body-selected,
.mat-calendar-body-in-comparison-range > .mat-calendar-body-selected {
  background: var(--mat-datepicker-calendar-date-in-overlap-range-selected-state-background-color, var(--mat-sys-secondary));
}

@media (forced-colors: active) {
  .mat-datepicker-popup:not(:empty),
  .mat-calendar-body-cell:not(.mat-calendar-body-in-range) .mat-calendar-body-selected {
    outline: solid 1px;
  }
  .mat-calendar-body-today {
    outline: dotted 1px;
  }
  .mat-calendar-body-cell::before,
  .mat-calendar-body-cell::after,
  .mat-calendar-body-selected {
    background: none;
  }
  .mat-calendar-body-in-range::before,
  .mat-calendar-body-comparison-bridge-start::before,
  .mat-calendar-body-comparison-bridge-end::before {
    border-top: solid 1px;
    border-bottom: solid 1px;
  }
  .mat-calendar-body-range-start::before {
    border-left: solid 1px;
  }
  [dir=rtl] .mat-calendar-body-range-start::before {
    border-left: 0;
    border-right: solid 1px;
  }
  .mat-calendar-body-range-end::before {
    border-right: solid 1px;
  }
  [dir=rtl] .mat-calendar-body-range-end::before {
    border-right: 0;
    border-left: solid 1px;
  }
  .mat-calendar-body-in-comparison-range::before {
    border-top: dashed 1px;
    border-bottom: dashed 1px;
  }
  .mat-calendar-body-comparison-start::before {
    border-left: dashed 1px;
  }
  [dir=rtl] .mat-calendar-body-comparison-start::before {
    border-left: 0;
    border-right: dashed 1px;
  }
  .mat-calendar-body-comparison-end::before {
    border-right: dashed 1px;
  }
  [dir=rtl] .mat-calendar-body-comparison-end::before {
    border-right: 0;
    border-left: dashed 1px;
  }
}
`],encapsulation:2,changeDetection:0})}return t})();function mg(t){return t?.nodeName==="TD"}function pg(t){let n;return mg(t)?n=t:mg(t.parentNode)?n=t.parentNode:mg(t.parentNode?.parentNode)&&(n=t.parentNode.parentNode),n?.getAttribute("data-mat-row")!=null?n:null}function hg(t,n,e){return e!==null&&n!==e&&t<e&&t===n}function gg(t,n,e){return n!==null&&n!==e&&t>=n&&t===e}function _g(t,n,e,i){return i&&n!==null&&e!==null&&n!==e&&t>=n&&t<=e}function tx(t){let n=t.changedTouches[0];return document.elementFromPoint(n.clientX,n.clientY)}var fn=class{start;end;_disableStructuralEquivalency;constructor(n,e){this.start=n,this.end=e}},bu=(()=>{class t{selection;_adapter;_selectionChanged=new M;selectionChanged=this._selectionChanged;constructor(e,i){this.selection=e,this._adapter=i,this.selection=e}updateSelection(e,i){let r=this.selection;this.selection=e,this._selectionChanged.next({selection:e,source:i,oldValue:r})}ngOnDestroy(){this._selectionChanged.complete()}_isValidDateInstance(e){return this._adapter.isDateInstance(e)&&this._adapter.isValid(e)}static \u0275fac=function(i){ss()};static \u0275prov=D({token:t,factory:t.\u0275fac})}return t})(),GO=(()=>{class t extends bu{constructor(e){super(null,e)}add(e){super.updateSelection(e,this)}isValid(){return this.selection!=null&&this._isValidDateInstance(this.selection)}isComplete(){return this.selection!=null}clone(){let e=new t(this._adapter);return e.updateSelection(this.selection,this),e}static \u0275fac=function(i){return new(i||t)(H(Vt))};static \u0275prov=D({token:t,factory:t.\u0275fac})}return t})();var YO={provide:bu,useFactory:()=>c(bu,{optional:!0,skipSelf:!0})||new GO(c(Vt))};var ax=new y("MAT_DATE_RANGE_SELECTION_STRATEGY");var bg=7,qO=0,nx=(()=>{class t{_changeDetectorRef=c(be);_dateFormats=c(Jr,{optional:!0});_dateAdapter=c(Vt,{optional:!0});_dir=c(ze,{optional:!0});_rangeStrategy=c(ax,{optional:!0});_rerenderSubscription=de.EMPTY;_selectionKeyPressed=!1;get activeDate(){return this._activeDate}set activeDate(e){let i=this._activeDate,r=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))||this._dateAdapter.today();this._activeDate=this._dateAdapter.clampDate(r,this.minDate,this.maxDate),this._hasSameMonthAndYear(i,this._activeDate)||this._init()}_activeDate;get selected(){return this._selected}set selected(e){e instanceof fn?this._selected=e:this._selected=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e)),this._setRanges(this._selected)}_selected=null;get minDate(){return this._minDate}set minDate(e){this._minDate=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))}_minDate=null;get maxDate(){return this._maxDate}set maxDate(e){this._maxDate=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))}_maxDate=null;dateFilter;dateClass;comparisonStart=null;comparisonEnd=null;startDateAccessibleName=null;endDateAccessibleName=null;activeDrag=null;selectedChange=new A;_userSelection=new A;dragStarted=new A;dragEnded=new A;activeDateChange=new A;_matCalendarBody;_monthLabel=C("");_weeks=C([]);_firstWeekOffset=C(0);_rangeStart=C(null);_rangeEnd=C(null);_comparisonRangeStart=C(null);_comparisonRangeEnd=C(null);_previewStart=C(null);_previewEnd=C(null);_isRange=C(!1);_todayDate=C(null);_weekdays=C([]);constructor(){c(Ne).load(Qn),this._activeDate=this._dateAdapter.today()}ngAfterContentInit(){this._rerenderSubscription=this._dateAdapter.localeChanges.pipe(Ge(null)).subscribe(()=>this._init())}ngOnChanges(e){let i=e.comparisonStart||e.comparisonEnd;i&&!i.firstChange&&this._setRanges(this.selected),e.activeDrag&&!this.activeDrag&&this._clearPreview()}ngOnDestroy(){this._rerenderSubscription.unsubscribe()}_dateSelected(e){let i=e.value,r=this._getDateFromDayOfMonth(i),o,a;this._selected instanceof fn?(o=this._getDateInCurrentMonth(this._selected.start),a=this._getDateInCurrentMonth(this._selected.end)):o=a=this._getDateInCurrentMonth(this._selected),(o!==i||a!==i)&&this.selectedChange.emit(r),this._userSelection.emit({value:r,event:e.event}),this._clearPreview(),this._changeDetectorRef.markForCheck()}_updateActiveDate(e){let i=e.value,r=this._activeDate;this.activeDate=this._getDateFromDayOfMonth(i),this._dateAdapter.compareDate(r,this.activeDate)&&this.activeDateChange.emit(this._activeDate)}_handleCalendarBodyKeydown(e){let i=this._activeDate,r=this._isRtl();switch(e.keyCode){case 37:this.activeDate=this._dateAdapter.addCalendarDays(this._activeDate,r?1:-1);break;case 39:this.activeDate=this._dateAdapter.addCalendarDays(this._activeDate,r?-1:1);break;case 38:this.activeDate=this._dateAdapter.addCalendarDays(this._activeDate,-7);break;case 40:this.activeDate=this._dateAdapter.addCalendarDays(this._activeDate,7);break;case 36:this.activeDate=this._dateAdapter.addCalendarDays(this._activeDate,1-this._dateAdapter.getDate(this._activeDate));break;case 35:this.activeDate=this._dateAdapter.addCalendarDays(this._activeDate,this._dateAdapter.getNumDaysInMonth(this._activeDate)-this._dateAdapter.getDate(this._activeDate));break;case 33:this.activeDate=e.altKey?this._dateAdapter.addCalendarYears(this._activeDate,-1):this._dateAdapter.addCalendarMonths(this._activeDate,-1);break;case 34:this.activeDate=e.altKey?this._dateAdapter.addCalendarYears(this._activeDate,1):this._dateAdapter.addCalendarMonths(this._activeDate,1);break;case 13:case 32:this._selectionKeyPressed=!0,this._canSelect(this._activeDate)&&e.preventDefault();return;case 27:this._previewEnd()!=null&&!We(e)&&(this._clearPreview(),this.activeDrag?this.dragEnded.emit({value:null,event:e}):(this.selectedChange.emit(null),this._userSelection.emit({value:null,event:e})),e.preventDefault(),e.stopPropagation());return;default:return}this._dateAdapter.compareDate(i,this.activeDate)&&(this.activeDateChange.emit(this.activeDate),this._focusActiveCellAfterViewChecked()),e.preventDefault()}_handleCalendarBodyKeyup(e){(e.keyCode===32||e.keyCode===13)&&(this._selectionKeyPressed&&this._canSelect(this._activeDate)&&this._dateSelected({value:this._dateAdapter.getDate(this._activeDate),event:e}),this._selectionKeyPressed=!1)}_init(){this._setRanges(this.selected),this._todayDate.set(this._getCellCompareValue(this._dateAdapter.today())),this._monthLabel.set(this._dateFormats.display.monthLabel?this._dateAdapter.format(this.activeDate,this._dateFormats.display.monthLabel):this._dateAdapter.getMonthNames("short")[this._dateAdapter.getMonth(this.activeDate)].toLocaleUpperCase());let e=this._dateAdapter.createDate(this._dateAdapter.getYear(this.activeDate),this._dateAdapter.getMonth(this.activeDate),1);this._firstWeekOffset.set((bg+this._dateAdapter.getDayOfWeek(e)-this._dateAdapter.getFirstDayOfWeek())%bg),this._initWeekdays(),this._createWeekCells(),this._changeDetectorRef.markForCheck()}_focusActiveCell(e){this._matCalendarBody._focusActiveCell(e)}_focusActiveCellAfterViewChecked(){this._matCalendarBody._scheduleFocusActiveCellAfterViewChecked()}_previewChanged({event:e,value:i}){if(this._rangeStrategy){let r=i?i.rawValue:null,o=this._rangeStrategy.createPreview(r,this.selected,e);if(this._previewStart.set(this._getCellCompareValue(o.start)),this._previewEnd.set(this._getCellCompareValue(o.end)),this.activeDrag&&r){let a=this._rangeStrategy.createDrag?.(this.activeDrag.value,this.selected,r,e);a&&(this._previewStart.set(this._getCellCompareValue(a.start)),this._previewEnd.set(this._getCellCompareValue(a.end)))}}}_dragEnded(e){if(this.activeDrag)if(e.value){let i=this._rangeStrategy?.createDrag?.(this.activeDrag.value,this.selected,e.value,e.event);this.dragEnded.emit({value:i??null,event:e.event})}else this.dragEnded.emit({value:null,event:e.event})}_getDateFromDayOfMonth(e){return this._dateAdapter.createDate(this._dateAdapter.getYear(this.activeDate),this._dateAdapter.getMonth(this.activeDate),e)}_initWeekdays(){let e=this._dateAdapter.getFirstDayOfWeek(),i=this._dateAdapter.getDayOfWeekNames("narrow"),o=this._dateAdapter.getDayOfWeekNames("long").map((a,s)=>({long:a,narrow:i[s],id:qO++}));this._weekdays.set(o.slice(e).concat(o.slice(0,e)))}_createWeekCells(){let e=this._dateAdapter.getNumDaysInMonth(this.activeDate),i=this._dateAdapter.getDateNames(),r=[[]];for(let o=0,a=this._firstWeekOffset();o<e;o++,a++){a==bg&&(r.push([]),a=0);let s=this._dateAdapter.createDate(this._dateAdapter.getYear(this.activeDate),this._dateAdapter.getMonth(this.activeDate),o+1),l=this._shouldEnableDate(s),d=this._dateAdapter.format(s,this._dateFormats.display.dateA11yLabel),u=this.dateClass?this.dateClass(s,"month"):void 0;r[r.length-1].push(new Xs(o+1,i[o],d,l,u,this._getCellCompareValue(s),s))}this._weeks.set(r)}_shouldEnableDate(e){return!!e&&(!this.minDate||this._dateAdapter.compareDate(e,this.minDate)>=0)&&(!this.maxDate||this._dateAdapter.compareDate(e,this.maxDate)<=0)&&(!this.dateFilter||this.dateFilter(e))}_getDateInCurrentMonth(e){return e&&this._hasSameMonthAndYear(e,this.activeDate)?this._dateAdapter.getDate(e):null}_hasSameMonthAndYear(e,i){return!!(e&&i&&this._dateAdapter.getMonth(e)==this._dateAdapter.getMonth(i)&&this._dateAdapter.getYear(e)==this._dateAdapter.getYear(i))}_getCellCompareValue(e){if(e){let i=this._dateAdapter.getYear(e),r=this._dateAdapter.getMonth(e),o=this._dateAdapter.getDate(e);return new Date(i,r,o).getTime()}return null}_isRtl(){return this._dir&&this._dir.value==="rtl"}_setRanges(e){e instanceof fn?(this._rangeStart.set(this._getCellCompareValue(e.start)),this._rangeEnd.set(this._getCellCompareValue(e.end)),this._isRange.set(!0)):(this._rangeStart.set(this._getCellCompareValue(e)),this._rangeEnd.set(this._rangeStart()),this._isRange.set(!1)),this._comparisonRangeStart.set(this._getCellCompareValue(this.comparisonStart)),this._comparisonRangeEnd.set(this._getCellCompareValue(this.comparisonEnd))}_canSelect(e){return!this.dateFilter||this.dateFilter(e)}_clearPreview(){this._previewStart.set(null),this._previewEnd.set(null)}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-month-view"]],viewQuery:function(i,r){if(i&1&&_e(da,5),i&2){let o;q(o=Z())&&(r._matCalendarBody=o.first)}},inputs:{activeDate:"activeDate",selected:"selected",minDate:"minDate",maxDate:"maxDate",dateFilter:"dateFilter",dateClass:"dateClass",comparisonStart:"comparisonStart",comparisonEnd:"comparisonEnd",startDateAccessibleName:"startDateAccessibleName",endDateAccessibleName:"endDateAccessibleName",activeDrag:"activeDrag"},outputs:{selectedChange:"selectedChange",_userSelection:"_userSelection",dragStarted:"dragStarted",dragEnded:"dragEnded",activeDateChange:"activeDateChange"},exportAs:["matMonthView"],features:[je],decls:8,vars:14,consts:[["role","grid",1,"mat-calendar-table"],[1,"mat-calendar-table-header"],["scope","col"],["aria-hidden","true"],["colspan","7",1,"mat-calendar-table-header-divider"],["mat-calendar-body","",3,"selectedValueChange","activeDateChange","previewChange","dragStarted","dragEnded","keyup","keydown","label","rows","todayValue","startValue","endValue","comparisonStart","comparisonEnd","previewStart","previewEnd","isRange","labelMinRequiredCells","activeCell","startDateAccessibleName","endDateAccessibleName"],[1,"cdk-visually-hidden"]],template:function(i,r){i&1&&(f(0,"table",0)(1,"thead",1)(2,"tr"),ot(3,OO,5,2,"th",2,ox),p(),f(5,"tr",3),L(6,"th",4),p()(),f(7,"tbody",5),w("selectedValueChange",function(a){return r._dateSelected(a)})("activeDateChange",function(a){return r._updateActiveDate(a)})("previewChange",function(a){return r._previewChanged(a)})("dragStarted",function(a){return r.dragStarted.emit(a)})("dragEnded",function(a){return r._dragEnded(a)})("keyup",function(a){return r._handleCalendarBodyKeyup(a)})("keydown",function(a){return r._handleCalendarBodyKeydown(a)}),p()()),i&2&&(h(3),at(r._weekdays()),h(4),E("label",r._monthLabel())("rows",r._weeks())("todayValue",r._todayDate())("startValue",r._rangeStart())("endValue",r._rangeEnd())("comparisonStart",r._comparisonRangeStart())("comparisonEnd",r._comparisonRangeEnd())("previewStart",r._previewStart())("previewEnd",r._previewEnd())("isRange",r._isRange())("labelMinRequiredCells",3)("activeCell",r._dateAdapter.getDate(r.activeDate)-1)("startDateAccessibleName",r.startDateAccessibleName)("endDateAccessibleName",r.endDateAccessibleName))},dependencies:[da],encapsulation:2,changeDetection:0})}return t})(),Zt=24,vg=4,ix=(()=>{class t{_changeDetectorRef=c(be);_dateAdapter=c(Vt,{optional:!0});_dir=c(ze,{optional:!0});_rerenderSubscription=de.EMPTY;_selectionKeyPressed=!1;get activeDate(){return this._activeDate}set activeDate(e){let i=this._activeDate,r=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))||this._dateAdapter.today();this._activeDate=this._dateAdapter.clampDate(r,this.minDate,this.maxDate),sx(this._dateAdapter,i,this._activeDate,this.minDate,this.maxDate)||this._init()}_activeDate;get selected(){return this._selected}set selected(e){e instanceof fn?this._selected=e:this._selected=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e)),this._setSelectedYear(e)}_selected=null;get minDate(){return this._minDate}set minDate(e){this._minDate=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))}_minDate=null;get maxDate(){return this._maxDate}set maxDate(e){this._maxDate=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))}_maxDate=null;dateFilter;dateClass;selectedChange=new A;yearSelected=new A;activeDateChange=new A;_matCalendarBody;_years=C([]);_todayYear=C(0);_selectedYear=C(null);constructor(){this._dateAdapter,this._activeDate=this._dateAdapter.today()}ngAfterContentInit(){this._rerenderSubscription=this._dateAdapter.localeChanges.pipe(Ge(null)).subscribe(()=>this._init())}ngOnDestroy(){this._rerenderSubscription.unsubscribe()}_init(){this._todayYear.set(this._dateAdapter.getYear(this._dateAdapter.today()));let i=this._dateAdapter.getYear(this._activeDate)-Qs(this._dateAdapter,this.activeDate,this.minDate,this.maxDate),r=[];for(let o=0,a=[];o<Zt;o++)a.push(i+o),a.length==vg&&(r.push(a.map(s=>this._createCellForYear(s))),a=[]);this._years.set(r),this._changeDetectorRef.markForCheck()}_yearSelected(e){let i=e.value,r=this._dateAdapter.createDate(i,0,1),o=this._getDateFromYear(i);this.yearSelected.emit(r),this.selectedChange.emit(o)}_updateActiveDate(e){let i=e.value,r=this._activeDate;this.activeDate=this._getDateFromYear(i),this._dateAdapter.compareDate(r,this.activeDate)&&this.activeDateChange.emit(this.activeDate)}_handleCalendarBodyKeydown(e){let i=this._activeDate,r=this._isRtl();switch(e.keyCode){case 37:this.activeDate=this._dateAdapter.addCalendarYears(this._activeDate,r?1:-1);break;case 39:this.activeDate=this._dateAdapter.addCalendarYears(this._activeDate,r?-1:1);break;case 38:this.activeDate=this._dateAdapter.addCalendarYears(this._activeDate,-vg);break;case 40:this.activeDate=this._dateAdapter.addCalendarYears(this._activeDate,vg);break;case 36:this.activeDate=this._dateAdapter.addCalendarYears(this._activeDate,-Qs(this._dateAdapter,this.activeDate,this.minDate,this.maxDate));break;case 35:this.activeDate=this._dateAdapter.addCalendarYears(this._activeDate,Zt-Qs(this._dateAdapter,this.activeDate,this.minDate,this.maxDate)-1);break;case 33:this.activeDate=this._dateAdapter.addCalendarYears(this._activeDate,e.altKey?-Zt*10:-Zt);break;case 34:this.activeDate=this._dateAdapter.addCalendarYears(this._activeDate,e.altKey?Zt*10:Zt);break;case 13:case 32:this._selectionKeyPressed=!0;break;default:return}this._dateAdapter.compareDate(i,this.activeDate)&&this.activeDateChange.emit(this.activeDate),this._focusActiveCellAfterViewChecked(),e.preventDefault()}_handleCalendarBodyKeyup(e){(e.keyCode===32||e.keyCode===13)&&(this._selectionKeyPressed&&this._yearSelected({value:this._dateAdapter.getYear(this._activeDate),event:e}),this._selectionKeyPressed=!1)}_getActiveCell(){return Qs(this._dateAdapter,this.activeDate,this.minDate,this.maxDate)}_focusActiveCell(){this._matCalendarBody._focusActiveCell()}_focusActiveCellAfterViewChecked(){this._matCalendarBody._scheduleFocusActiveCellAfterViewChecked()}_getDateFromYear(e){let i=this._dateAdapter.getMonth(this.activeDate),r=this._dateAdapter.getNumDaysInMonth(this._dateAdapter.createDate(e,i,1));return this._dateAdapter.createDate(e,i,Math.min(this._dateAdapter.getDate(this.activeDate),r))}_createCellForYear(e){let i=this._dateAdapter.createDate(e,0,1),r=this._dateAdapter.getYearName(i),o=this.dateClass?this.dateClass(i,"multi-year"):void 0;return new Xs(e,r,r,this._shouldEnableYear(e),o)}_shouldEnableYear(e){if(e==null||this.maxDate&&e>this._dateAdapter.getYear(this.maxDate)||this.minDate&&e<this._dateAdapter.getYear(this.minDate))return!1;if(!this.dateFilter)return!0;let i=this._dateAdapter.createDate(e,0,1);for(let r=i;this._dateAdapter.getYear(r)==e;r=this._dateAdapter.addCalendarDays(r,1))if(this.dateFilter(r))return!0;return!1}_isRtl(){return this._dir&&this._dir.value==="rtl"}_setSelectedYear(e){if(this._selectedYear.set(null),e instanceof fn){let i=e.start||e.end;i&&this._selectedYear.set(this._dateAdapter.getYear(i))}else e&&this._selectedYear.set(this._dateAdapter.getYear(e))}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-multi-year-view"]],viewQuery:function(i,r){if(i&1&&_e(da,5),i&2){let o;q(o=Z())&&(r._matCalendarBody=o.first)}},inputs:{activeDate:"activeDate",selected:"selected",minDate:"minDate",maxDate:"maxDate",dateFilter:"dateFilter",dateClass:"dateClass"},outputs:{selectedChange:"selectedChange",yearSelected:"yearSelected",activeDateChange:"activeDateChange"},exportAs:["matMultiYearView"],decls:5,vars:7,consts:[["role","grid",1,"mat-calendar-table"],["aria-hidden","true",1,"mat-calendar-table-header"],["colspan","4",1,"mat-calendar-table-header-divider"],["mat-calendar-body","",3,"selectedValueChange","activeDateChange","keyup","keydown","rows","todayValue","startValue","endValue","numCols","cellAspectRatio","activeCell"]],template:function(i,r){i&1&&(f(0,"table",0)(1,"thead",1)(2,"tr"),L(3,"th",2),p()(),f(4,"tbody",3),w("selectedValueChange",function(a){return r._yearSelected(a)})("activeDateChange",function(a){return r._updateActiveDate(a)})("keyup",function(a){return r._handleCalendarBodyKeyup(a)})("keydown",function(a){return r._handleCalendarBodyKeydown(a)}),p()()),i&2&&(h(4),E("rows",r._years())("todayValue",r._todayYear())("startValue",r._selectedYear())("endValue",r._selectedYear())("numCols",4)("cellAspectRatio",4/7)("activeCell",r._getActiveCell()))},dependencies:[da],encapsulation:2,changeDetection:0})}return t})();function sx(t,n,e,i,r){let o=t.getYear(n),a=t.getYear(e),s=lx(t,i,r);return Math.floor((o-s)/Zt)===Math.floor((a-s)/Zt)}function Qs(t,n,e,i){let r=t.getYear(n);return ZO(r-lx(t,e,i),Zt)}function lx(t,n,e){let i=0;return e?i=t.getYear(e)-Zt+1:n&&(i=t.getYear(n)),i}function ZO(t,n){return(t%n+n)%n}var rx=(()=>{class t{_changeDetectorRef=c(be);_dateFormats=c(Jr,{optional:!0});_dateAdapter=c(Vt,{optional:!0});_dir=c(ze,{optional:!0});_rerenderSubscription=de.EMPTY;_selectionKeyPressed=!1;get activeDate(){return this._activeDate}set activeDate(e){let i=this._activeDate,r=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))||this._dateAdapter.today();this._activeDate=this._dateAdapter.clampDate(r,this.minDate,this.maxDate),this._dateAdapter.getYear(i)!==this._dateAdapter.getYear(this._activeDate)&&this._init()}_activeDate;get selected(){return this._selected}set selected(e){e instanceof fn?this._selected=e:this._selected=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e)),this._setSelectedMonth(e)}_selected=null;get minDate(){return this._minDate}set minDate(e){this._minDate=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))}_minDate=null;get maxDate(){return this._maxDate}set maxDate(e){this._maxDate=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))}_maxDate=null;dateFilter;dateClass;selectedChange=new A;monthSelected=new A;activeDateChange=new A;_matCalendarBody;_months=C([]);_yearLabel=C("");_todayMonth=C(null);_selectedMonth=C(null);constructor(){this._activeDate=this._dateAdapter.today()}ngAfterContentInit(){this._rerenderSubscription=this._dateAdapter.localeChanges.pipe(Ge(null)).subscribe(()=>this._init())}ngOnDestroy(){this._rerenderSubscription.unsubscribe()}_monthSelected(e){let i=e.value,r=this._dateAdapter.createDate(this._dateAdapter.getYear(this.activeDate),i,1);this.monthSelected.emit(r);let o=this._getDateFromMonth(i);this.selectedChange.emit(o)}_updateActiveDate(e){let i=e.value,r=this._activeDate;this.activeDate=this._getDateFromMonth(i),this._dateAdapter.compareDate(r,this.activeDate)&&this.activeDateChange.emit(this.activeDate)}_handleCalendarBodyKeydown(e){let i=this._activeDate,r=this._isRtl();switch(e.keyCode){case 37:this.activeDate=this._dateAdapter.addCalendarMonths(this._activeDate,r?1:-1);break;case 39:this.activeDate=this._dateAdapter.addCalendarMonths(this._activeDate,r?-1:1);break;case 38:this.activeDate=this._dateAdapter.addCalendarMonths(this._activeDate,-4);break;case 40:this.activeDate=this._dateAdapter.addCalendarMonths(this._activeDate,4);break;case 36:this.activeDate=this._dateAdapter.addCalendarMonths(this._activeDate,-this._dateAdapter.getMonth(this._activeDate));break;case 35:this.activeDate=this._dateAdapter.addCalendarMonths(this._activeDate,11-this._dateAdapter.getMonth(this._activeDate));break;case 33:this.activeDate=this._dateAdapter.addCalendarYears(this._activeDate,e.altKey?-10:-1);break;case 34:this.activeDate=this._dateAdapter.addCalendarYears(this._activeDate,e.altKey?10:1);break;case 13:case 32:this._selectionKeyPressed=!0;break;default:return}this._dateAdapter.compareDate(i,this.activeDate)&&(this.activeDateChange.emit(this.activeDate),this._focusActiveCellAfterViewChecked()),e.preventDefault()}_handleCalendarBodyKeyup(e){(e.keyCode===32||e.keyCode===13)&&(this._selectionKeyPressed&&this._monthSelected({value:this._dateAdapter.getMonth(this._activeDate),event:e}),this._selectionKeyPressed=!1)}_init(){this._setSelectedMonth(this.selected),this._todayMonth.set(this._getMonthInCurrentYear(this._dateAdapter.today())),this._yearLabel.set(this._dateAdapter.getYearName(this.activeDate));let e=this._dateAdapter.getMonthNames("short");this._months.set([[0,1,2,3],[4,5,6,7],[8,9,10,11]].map(i=>i.map(r=>this._createCellForMonth(r,e[r])))),this._changeDetectorRef.markForCheck()}_focusActiveCell(){this._matCalendarBody._focusActiveCell()}_focusActiveCellAfterViewChecked(){this._matCalendarBody._scheduleFocusActiveCellAfterViewChecked()}_getMonthInCurrentYear(e){return e&&this._dateAdapter.getYear(e)==this._dateAdapter.getYear(this.activeDate)?this._dateAdapter.getMonth(e):null}_getDateFromMonth(e){let i=this._dateAdapter.createDate(this._dateAdapter.getYear(this.activeDate),e,1),r=this._dateAdapter.getNumDaysInMonth(i);return this._dateAdapter.createDate(this._dateAdapter.getYear(this.activeDate),e,Math.min(this._dateAdapter.getDate(this.activeDate),r))}_createCellForMonth(e,i){let r=this._dateAdapter.createDate(this._dateAdapter.getYear(this.activeDate),e,1),o=this._dateAdapter.format(r,this._dateFormats.display.monthYearA11yLabel),a=this.dateClass?this.dateClass(r,"year"):void 0;return new Xs(e,i.toLocaleUpperCase(),o,this._shouldEnableMonth(e),a)}_shouldEnableMonth(e){let i=this._dateAdapter.getYear(this.activeDate);if(e==null||this._isYearAndMonthAfterMaxDate(i,e)||this._isYearAndMonthBeforeMinDate(i,e))return!1;if(!this.dateFilter)return!0;let r=this._dateAdapter.createDate(i,e,1);for(let o=r;this._dateAdapter.getMonth(o)==e;o=this._dateAdapter.addCalendarDays(o,1))if(this.dateFilter(o))return!0;return!1}_isYearAndMonthAfterMaxDate(e,i){if(this.maxDate){let r=this._dateAdapter.getYear(this.maxDate),o=this._dateAdapter.getMonth(this.maxDate);return e>r||e===r&&i>o}return!1}_isYearAndMonthBeforeMinDate(e,i){if(this.minDate){let r=this._dateAdapter.getYear(this.minDate),o=this._dateAdapter.getMonth(this.minDate);return e<r||e===r&&i<o}return!1}_isRtl(){return this._dir&&this._dir.value==="rtl"}_setSelectedMonth(e){e instanceof fn?this._selectedMonth.set(this._getMonthInCurrentYear(e.start)||this._getMonthInCurrentYear(e.end)):this._selectedMonth.set(this._getMonthInCurrentYear(e))}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-year-view"]],viewQuery:function(i,r){if(i&1&&_e(da,5),i&2){let o;q(o=Z())&&(r._matCalendarBody=o.first)}},inputs:{activeDate:"activeDate",selected:"selected",minDate:"minDate",maxDate:"maxDate",dateFilter:"dateFilter",dateClass:"dateClass"},outputs:{selectedChange:"selectedChange",monthSelected:"monthSelected",activeDateChange:"activeDateChange"},exportAs:["matYearView"],decls:5,vars:9,consts:[["role","grid",1,"mat-calendar-table"],["aria-hidden","true",1,"mat-calendar-table-header"],["colspan","4",1,"mat-calendar-table-header-divider"],["mat-calendar-body","",3,"selectedValueChange","activeDateChange","keyup","keydown","label","rows","todayValue","startValue","endValue","labelMinRequiredCells","numCols","cellAspectRatio","activeCell"]],template:function(i,r){i&1&&(f(0,"table",0)(1,"thead",1)(2,"tr"),L(3,"th",2),p()(),f(4,"tbody",3),w("selectedValueChange",function(a){return r._monthSelected(a)})("activeDateChange",function(a){return r._updateActiveDate(a)})("keyup",function(a){return r._handleCalendarBodyKeyup(a)})("keydown",function(a){return r._handleCalendarBodyKeydown(a)}),p()()),i&2&&(h(4),E("label",r._yearLabel())("rows",r._months())("todayValue",r._todayMonth())("startValue",r._selectedMonth())("endValue",r._selectedMonth())("labelMinRequiredCells",2)("numCols",4)("cellAspectRatio",4/7)("activeCell",r._dateAdapter.getMonth(r.activeDate)))},dependencies:[da],encapsulation:2,changeDetection:0})}return t})(),cx=(()=>{class t{_intl=c(ua);calendar=c(Js);_dateAdapter=c(Vt,{optional:!0});_dateFormats=c(Jr,{optional:!0});_periodButtonText;_periodButtonDescription;_periodButtonLabel;_prevButtonLabel;_nextButtonLabel;constructor(){c(Ne).load(Qn);let e=c(be);this._updateLabels(),this.calendar.stateChanges.subscribe(()=>{this._updateLabels(),e.markForCheck()})}get periodButtonText(){return this._periodButtonText}get periodButtonDescription(){return this._periodButtonDescription}get periodButtonLabel(){return this._periodButtonLabel}get prevButtonLabel(){return this._prevButtonLabel}get nextButtonLabel(){return this._nextButtonLabel}currentPeriodClicked(){this.calendar.currentView=this.calendar.currentView=="month"?"multi-year":"month"}previousClicked(){this.previousEnabled()&&(this.calendar.activeDate=this.calendar.currentView=="month"?this._dateAdapter.addCalendarMonths(this.calendar.activeDate,-1):this._dateAdapter.addCalendarYears(this.calendar.activeDate,this.calendar.currentView=="year"?-1:-Zt))}nextClicked(){this.nextEnabled()&&(this.calendar.activeDate=this.calendar.currentView=="month"?this._dateAdapter.addCalendarMonths(this.calendar.activeDate,1):this._dateAdapter.addCalendarYears(this.calendar.activeDate,this.calendar.currentView=="year"?1:Zt))}previousEnabled(){return this.calendar.minDate?!this.calendar.minDate||!this._isSameView(this.calendar.activeDate,this.calendar.minDate):!0}nextEnabled(){return!this.calendar.maxDate||!this._isSameView(this.calendar.activeDate,this.calendar.maxDate)}_updateLabels(){let e=this.calendar,i=this._intl,r=this._dateAdapter;e.currentView==="month"?(this._periodButtonText=r.format(e.activeDate,this._dateFormats.display.monthYearLabel).toLocaleUpperCase(),this._periodButtonDescription=r.format(e.activeDate,this._dateFormats.display.monthYearLabel).toLocaleUpperCase(),this._periodButtonLabel=i.switchToMultiYearViewLabel,this._prevButtonLabel=i.prevMonthLabel,this._nextButtonLabel=i.nextMonthLabel):e.currentView==="year"?(this._periodButtonText=r.getYearName(e.activeDate),this._periodButtonDescription=r.getYearName(e.activeDate),this._periodButtonLabel=i.switchToMonthViewLabel,this._prevButtonLabel=i.prevYearLabel,this._nextButtonLabel=i.nextYearLabel):(this._periodButtonText=i.formatYearRange(...this._formatMinAndMaxYearLabels()),this._periodButtonDescription=i.formatYearRangeLabel(...this._formatMinAndMaxYearLabels()),this._periodButtonLabel=i.switchToMonthViewLabel,this._prevButtonLabel=i.prevMultiYearLabel,this._nextButtonLabel=i.nextMultiYearLabel)}_isSameView(e,i){return this.calendar.currentView=="month"?this._dateAdapter.getYear(e)==this._dateAdapter.getYear(i)&&this._dateAdapter.getMonth(e)==this._dateAdapter.getMonth(i):this.calendar.currentView=="year"?this._dateAdapter.getYear(e)==this._dateAdapter.getYear(i):sx(this._dateAdapter,e,i,this.calendar.minDate,this.calendar.maxDate)}_formatMinAndMaxYearLabels(){let i=this._dateAdapter.getYear(this.calendar.activeDate)-Qs(this._dateAdapter,this.calendar.activeDate,this.calendar.minDate,this.calendar.maxDate),r=i+Zt-1,o=this._dateAdapter.getYearName(this._dateAdapter.createDate(i,0,1)),a=this._dateAdapter.getYearName(this._dateAdapter.createDate(r,0,1));return[o,a]}_periodButtonLabelId=c(De).getId("mat-calendar-period-label-");static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-calendar-header"]],exportAs:["matCalendarHeader"],ngContentSelectors:NO,decls:17,vars:13,consts:[[1,"mat-calendar-header"],[1,"mat-calendar-controls"],["aria-live","polite",1,"cdk-visually-hidden",3,"id"],["matButton","","type","button",1,"mat-calendar-period-button",3,"click"],["aria-hidden","true"],["viewBox","0 0 10 5","focusable","false","aria-hidden","true",1,"mat-calendar-arrow"],["points","0,0 5,5 10,0"],[1,"mat-calendar-spacer"],["matIconButton","","type","button","disabledInteractive","",1,"mat-calendar-previous-button",3,"click","disabled","matTooltip"],["viewBox","0 0 24 24","focusable","false","aria-hidden","true"],["d","M15.41 7.41L14 6l-6 6 6 6 1.41-1.41L10.83 12z"],["matIconButton","","type","button","disabledInteractive","",1,"mat-calendar-next-button",3,"click","disabled","matTooltip"],["d","M10 6L8.59 7.41 13.17 12l-4.58 4.59L10 18l6-6z"]],template:function(i,r){i&1&&(Ae(),f(0,"div",0)(1,"div",1)(2,"span",2),v(3),p(),f(4,"button",3),w("click",function(){return r.currentPeriodClicked()}),f(5,"span",4),v(6),p(),Dt(),f(7,"svg",5),L(8,"polygon",6),p()(),ii(),L(9,"div",7),oe(10),f(11,"button",8),w("click",function(){return r.previousClicked()}),Dt(),f(12,"svg",9),L(13,"path",10),p()(),ii(),f(14,"button",11),w("click",function(){return r.nextClicked()}),Dt(),f(15,"svg",9),L(16,"path",12),p()()()()),i&2&&(h(2),E("id",r._periodButtonLabelId),h(),te(r.periodButtonDescription),h(),N("aria-label",r.periodButtonLabel)("aria-describedby",r._periodButtonLabelId),h(2),te(r.periodButtonText),h(),R("mat-calendar-invert",r.calendar.currentView!=="month"),h(4),E("disabled",!r.previousEnabled())("matTooltip",r.prevButtonLabel),N("aria-label",r.prevButtonLabel),h(3),E("disabled",!r.nextEnabled())("matTooltip",r.nextButtonLabel),N("aria-label",r.nextButtonLabel))},dependencies:[Pn,It,Vn],encapsulation:2,changeDetection:0})}return t})(),Js=(()=>{class t{_dateAdapter=c(Vt,{optional:!0});_dateFormats=c(Jr,{optional:!0});_changeDetectorRef=c(be);_elementRef=c(P);headerComponent;_calendarHeaderPortal;_intlChanges;_moveFocusOnNextTick=!1;get startAt(){return this._startAt}set startAt(e){this._startAt=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))}_startAt=null;startView="month";get selected(){return this._selected}set selected(e){e instanceof fn?this._selected=e:this._selected=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))}_selected=null;get minDate(){return this._minDate}set minDate(e){this._minDate=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))}_minDate=null;get maxDate(){return this._maxDate}set maxDate(e){this._maxDate=this._dateAdapter.getValidDateOrNull(this._dateAdapter.deserialize(e))}_maxDate=null;dateFilter;dateClass;comparisonStart=null;comparisonEnd=null;startDateAccessibleName=null;endDateAccessibleName=null;selectedChange=new A;yearSelected=new A;monthSelected=new A;viewChanged=new A(!0);_userSelection=new A;_userDragDrop=new A;monthView;yearView;multiYearView;get activeDate(){return this._clampedActiveDate}set activeDate(e){this._clampedActiveDate=this._dateAdapter.clampDate(e,this.minDate,this.maxDate),this.stateChanges.next(),this._changeDetectorRef.markForCheck()}_clampedActiveDate;get currentView(){return this._currentView}set currentView(e){let i=this._currentView!==e?e:null;this._currentView=e,this._moveFocusOnNextTick=!0,this._changeDetectorRef.markForCheck(),i&&(this.stateChanges.next(),this.viewChanged.emit(i))}_currentView;_activeDrag=null;stateChanges=new M;constructor(){this._intlChanges=c(ua).changes.subscribe(()=>{this._changeDetectorRef.markForCheck(),this.stateChanges.next()})}ngAfterContentInit(){this._calendarHeaderPortal=new Yt(this.headerComponent||cx),this.activeDate=this.startAt||this._dateAdapter.today(),this._currentView=this.startView}ngAfterViewChecked(){this._moveFocusOnNextTick&&(this._moveFocusOnNextTick=!1,this.focusActiveCell())}ngOnDestroy(){this._intlChanges.unsubscribe(),this.stateChanges.complete()}ngOnChanges(e){let i=e.minDate&&!this._dateAdapter.sameDate(e.minDate.previousValue,e.minDate.currentValue)?e.minDate:void 0,r=e.maxDate&&!this._dateAdapter.sameDate(e.maxDate.previousValue,e.maxDate.currentValue)?e.maxDate:void 0,o=i||r||e.dateFilter;if(o&&!o.firstChange){let a=this._getCurrentViewComponent();a&&(this._elementRef.nativeElement.contains(ui())&&(this._moveFocusOnNextTick=!0),this._changeDetectorRef.detectChanges(),a._init())}this.stateChanges.next()}focusActiveCell(){this._getCurrentViewComponent()?._focusActiveCell(!1)}updateTodaysDate(){this._getCurrentViewComponent()?._init()}_dateSelected(e){let i=e.value;(this.selected instanceof fn||i&&!this._dateAdapter.sameDate(i,this.selected))&&this.selectedChange.emit(i),this._userSelection.emit(e)}_yearSelectedInMultiYearView(e){this.yearSelected.emit(e)}_monthSelectedInYearView(e){this.monthSelected.emit(e)}_goToDateInView(e,i){this.activeDate=e,this.currentView=i}_dragStarted(e){this._activeDrag=e}_dragEnded(e){this._activeDrag&&(e.value&&this._userDragDrop.emit(e),this._activeDrag=null)}_getCurrentViewComponent(){return this.monthView||this.yearView||this.multiYearView}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-calendar"]],viewQuery:function(i,r){if(i&1&&_e(nx,5)(rx,5)(ix,5),i&2){let o;q(o=Z())&&(r.monthView=o.first),q(o=Z())&&(r.yearView=o.first),q(o=Z())&&(r.multiYearView=o.first)}},hostAttrs:[1,"mat-calendar"],inputs:{headerComponent:"headerComponent",startAt:"startAt",startView:"startView",selected:"selected",minDate:"minDate",maxDate:"maxDate",dateFilter:"dateFilter",dateClass:"dateClass",comparisonStart:"comparisonStart",comparisonEnd:"comparisonEnd",startDateAccessibleName:"startDateAccessibleName",endDateAccessibleName:"endDateAccessibleName"},outputs:{selectedChange:"selectedChange",yearSelected:"yearSelected",monthSelected:"monthSelected",viewChanged:"viewChanged",_userSelection:"_userSelection",_userDragDrop:"_userDragDrop"},exportAs:["matCalendar"],features:[Ie([YO]),je],decls:5,vars:2,consts:[[3,"cdkPortalOutlet"],["cdkMonitorSubtreeFocus","","tabindex","-1",1,"mat-calendar-content"],[3,"activeDate","selected","dateFilter","maxDate","minDate","dateClass","comparisonStart","comparisonEnd","startDateAccessibleName","endDateAccessibleName","activeDrag"],[3,"activeDate","selected","dateFilter","maxDate","minDate","dateClass"],[3,"activeDateChange","_userSelection","dragStarted","dragEnded","activeDate","selected","dateFilter","maxDate","minDate","dateClass","comparisonStart","comparisonEnd","startDateAccessibleName","endDateAccessibleName","activeDrag"],[3,"activeDateChange","monthSelected","selectedChange","activeDate","selected","dateFilter","maxDate","minDate","dateClass"],[3,"activeDateChange","yearSelected","selectedChange","activeDate","selected","dateFilter","maxDate","minDate","dateClass"]],template:function(i,r){if(i&1&&(rt(0,FO,0,0,"ng-template",0),f(1,"div",1),k(2,PO,1,11,"mat-month-view",2)(3,LO,1,6,"mat-year-view",3)(4,VO,1,6,"mat-multi-year-view",3),p()),i&2){let o;E("cdkPortalOutlet",r._calendarHeaderPortal),h(2),T((o=r.currentView)==="month"?2:o==="year"?3:o==="multi-year"?4:-1)}},dependencies:[kn,Eh,nx,rx,ix],styles:[`.mat-calendar {
  display: block;
  line-height: normal;
  font-family: var(--mat-datepicker-calendar-text-font, var(--mat-sys-body-medium-font));
  font-size: var(--mat-datepicker-calendar-text-size, var(--mat-sys-body-medium-size));
}

.mat-calendar-header {
  padding: 8px 8px 0 8px;
}

.mat-calendar-content {
  padding: 0 8px 8px 8px;
  outline: none;
}

.mat-calendar-controls {
  display: flex;
  align-items: center;
  margin: 5% calc(4.7142857143% - 16px);
}

.mat-calendar-spacer {
  flex: 1 1 auto;
}

.mat-calendar-period-button {
  min-width: 0;
  margin: 0 8px;
  font-size: var(--mat-datepicker-calendar-period-button-text-size, var(--mat-sys-title-small-size));
  font-weight: var(--mat-datepicker-calendar-period-button-text-weight, var(--mat-sys-title-small-weight));
  --mat-button-text-label-text-color: var(--mat-datepicker-calendar-period-button-text-color, var(--mat-sys-on-surface-variant));
}

.mat-calendar-arrow {
  display: inline-block;
  width: 10px;
  height: 5px;
  margin: 0 0 0 5px;
  vertical-align: middle;
  fill: var(--mat-datepicker-calendar-period-button-icon-color, var(--mat-sys-on-surface-variant));
}
.mat-calendar-arrow.mat-calendar-invert {
  transform: rotate(180deg);
}
[dir=rtl] .mat-calendar-arrow {
  margin: 0 5px 0 0;
}
@media (forced-colors: active) {
  .mat-calendar-arrow {
    fill: CanvasText;
  }
}

.mat-datepicker-content .mat-calendar-previous-button:not(.mat-mdc-button-disabled),
.mat-datepicker-content .mat-calendar-next-button:not(.mat-mdc-button-disabled) {
  color: var(--mat-datepicker-calendar-navigation-button-icon-color, var(--mat-sys-on-surface-variant));
}
[dir=rtl] .mat-calendar-previous-button,
[dir=rtl] .mat-calendar-next-button {
  transform: rotate(180deg);
}

.mat-calendar-table {
  border-spacing: 0;
  border-collapse: collapse;
  width: 100%;
}

.mat-calendar-table-header th {
  text-align: center;
  padding: 0 0 8px 0;
  color: var(--mat-datepicker-calendar-header-text-color, var(--mat-sys-on-surface-variant));
  font-size: var(--mat-datepicker-calendar-header-text-size, var(--mat-sys-title-small-size));
  font-weight: var(--mat-datepicker-calendar-header-text-weight, var(--mat-sys-title-small-weight));
}

.mat-calendar-table-header-divider {
  position: relative;
  height: 1px;
}
.mat-calendar-table-header-divider::after {
  content: "";
  position: absolute;
  top: 0;
  left: -8px;
  right: -8px;
  height: 1px;
  background: var(--mat-datepicker-calendar-header-divider-color, transparent);
}

.mat-calendar-body-cell-content::before {
  margin: calc(calc(var(--mat-focus-indicator-border-width, 3px) + 3px) * -1);
}

.mat-calendar-body-cell:focus-visible .mat-focus-indicator::before {
  content: "";
}
`],encapsulation:2,changeDetection:0})}return t})();var KO=(()=>{class t{_elementRef=c(P);_animationsDisabled=Ee();_changeDetectorRef=c(be);_globalModel=c(bu);_dateAdapter=c(Vt);_ngZone=c(j);_rangeSelectionStrategy=c(ax,{optional:!0});_stateChanges;_model;_eventCleanups;_animationFallback;_calendar;color;datepicker;comparisonStart=null;comparisonEnd=null;startDateAccessibleName=null;endDateAccessibleName=null;_isAbove=!1;_animationDone=new M;_isAnimating=!1;_closeButtonText;_closeButtonFocused=!1;_actionsPortal=null;_dialogLabelId=null;constructor(){if(c(Ne).load(Qn),this._closeButtonText=c(ua).closeCalendarLabel,!this._animationsDisabled){let e=this._elementRef.nativeElement,i=c(Re);this._eventCleanups=this._ngZone.runOutsideAngular(()=>[i.listen(e,"animationstart",this._handleAnimationEvent),i.listen(e,"animationend",this._handleAnimationEvent),i.listen(e,"animationcancel",this._handleAnimationEvent)])}}ngAfterViewInit(){this._stateChanges=this.datepicker.stateChanges.subscribe(()=>{this._changeDetectorRef.markForCheck()}),this._calendar.focusActiveCell()}ngOnDestroy(){clearTimeout(this._animationFallback),this._eventCleanups?.forEach(e=>e()),this._stateChanges?.unsubscribe(),this._animationDone.complete()}_handleUserSelection(e){let i=this._model.selection,r=e.value,o=i instanceof fn;if(o&&this._rangeSelectionStrategy){let a=this._rangeSelectionStrategy.selectionFinished(r,i,e.event);this._model.updateSelection(a,this)}else r&&(o||!this._dateAdapter.sameDate(r,i))&&this._model.add(r);(!this._model||this._model.isComplete())&&!this._actionsPortal&&this.datepicker.close()}_handleUserDragDrop(e){this._model.updateSelection(e.value,this)}_startExitAnimation(){this._elementRef.nativeElement.classList.add("mat-datepicker-content-exit"),this._animationsDisabled?this._animationDone.next():(clearTimeout(this._animationFallback),this._animationFallback=setTimeout(()=>{this._isAnimating||this._animationDone.next()},200))}_handleAnimationEvent=e=>{let i=this._elementRef.nativeElement;e.target!==i||!e.animationName.startsWith("_mat-datepicker-content")||(clearTimeout(this._animationFallback),this._isAnimating=e.type==="animationstart",i.classList.toggle("mat-datepicker-content-animating",this._isAnimating),this._isAnimating||this._animationDone.next())};_getSelected(){return this._model.selection}_applyPendingSelection(){this._model!==this._globalModel&&this._globalModel.updateSelection(this._model.selection,this)}_assignActions(e,i){this._model=e?this._globalModel.clone():this._globalModel,this._actionsPortal=e,i&&this._changeDetectorRef.detectChanges()}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-datepicker-content"]],viewQuery:function(i,r){if(i&1&&_e(Js,5),i&2){let o;q(o=Z())&&(r._calendar=o.first)}},hostAttrs:[1,"mat-datepicker-content"],hostVars:6,hostBindings:function(i,r){i&2&&(st(r.color?"mat-"+r.color:""),R("mat-datepicker-content-touch",r.datepicker.touchUi)("mat-datepicker-content-animations-enabled",!r._animationsDisabled))},inputs:{color:"color"},exportAs:["matDatepickerContent"],decls:5,vars:26,consts:[["cdkTrapFocus","","role","dialog",1,"mat-datepicker-content-container"],[3,"yearSelected","monthSelected","viewChanged","_userSelection","_userDragDrop","id","startAt","startView","minDate","maxDate","dateFilter","headerComponent","selected","dateClass","comparisonStart","comparisonEnd","startDateAccessibleName","endDateAccessibleName"],[3,"cdkPortalOutlet"],["type","button","matButton","elevated",1,"mat-datepicker-close-button",3,"focus","blur","click","color"]],template:function(i,r){i&1&&(f(0,"div",0)(1,"mat-calendar",1),w("yearSelected",function(a){return r.datepicker._selectYear(a)})("monthSelected",function(a){return r.datepicker._selectMonth(a)})("viewChanged",function(a){return r.datepicker._viewChanged(a)})("_userSelection",function(a){return r._handleUserSelection(a)})("_userDragDrop",function(a){return r._handleUserDragDrop(a)}),p(),rt(2,BO,0,0,"ng-template",2),f(3,"button",3),w("focus",function(){return r._closeButtonFocused=!0})("blur",function(){return r._closeButtonFocused=!1})("click",function(){return r.datepicker.close()}),v(4),p()()),i&2&&(R("mat-datepicker-content-container-with-custom-header",r.datepicker.calendarHeaderComponent)("mat-datepicker-content-container-with-actions",r._actionsPortal),N("aria-modal",!0)("aria-labelledby",r._dialogLabelId??void 0),h(),st(r.datepicker.panelClass),E("id",r.datepicker.id)("startAt",r.datepicker.startAt)("startView",r.datepicker.startView)("minDate",r.datepicker._getMinDate())("maxDate",r.datepicker._getMaxDate())("dateFilter",r.datepicker._getDateFilter())("headerComponent",r.datepicker.calendarHeaderComponent)("selected",r._getSelected())("dateClass",r.datepicker.dateClass)("comparisonStart",r.comparisonStart)("comparisonEnd",r.comparisonEnd)("startDateAccessibleName",r.startDateAccessibleName)("endDateAccessibleName",r.endDateAccessibleName),h(),E("cdkPortalOutlet",r._actionsPortal),h(),R("cdk-visually-hidden",!r._closeButtonFocused),E("color",r.color||"primary"),h(),te(r._closeButtonText))},dependencies:[kh,Js,kn,Pn],styles:[`@keyframes _mat-datepicker-content-dropdown-enter {
  from {
    opacity: 0;
    transform: scaleY(0.8);
  }
  to {
    opacity: 1;
    transform: none;
  }
}
@keyframes _mat-datepicker-content-dialog-enter {
  from {
    opacity: 0;
    transform: scale(0.8);
  }
  to {
    opacity: 1;
    transform: none;
  }
}
@keyframes _mat-datepicker-content-exit {
  from {
    opacity: 1;
  }
  to {
    opacity: 0;
  }
}
.mat-datepicker-content {
  display: block;
  background-color: var(--mat-datepicker-calendar-container-background-color, var(--mat-sys-surface-container-high));
  color: var(--mat-datepicker-calendar-container-text-color, var(--mat-sys-on-surface));
  box-shadow: var(--mat-datepicker-calendar-container-elevation-shadow, 0px 0px 0px 0px rgba(0, 0, 0, 0.2), 0px 0px 0px 0px rgba(0, 0, 0, 0.14), 0px 0px 0px 0px rgba(0, 0, 0, 0.12));
  border-radius: var(--mat-datepicker-calendar-container-shape, var(--mat-sys-corner-large));
}
.mat-datepicker-content.mat-datepicker-content-animations-enabled {
  animation: _mat-datepicker-content-dropdown-enter 120ms cubic-bezier(0, 0, 0.2, 1);
}
.mat-datepicker-content .mat-calendar {
  width: 296px;
  height: 354px;
}
.mat-datepicker-content .mat-datepicker-content-container-with-custom-header .mat-calendar {
  height: auto;
}
.mat-datepicker-content .mat-datepicker-close-button {
  position: absolute;
  top: 100%;
  left: 0;
  margin-top: 8px;
}
.mat-datepicker-content-animating .mat-datepicker-content .mat-datepicker-close-button {
  display: none;
}

.mat-datepicker-content-container {
  display: flex;
  flex-direction: column;
  justify-content: space-between;
}

.mat-datepicker-content-touch {
  display: block;
  max-height: 80vh;
  box-shadow: var(--mat-datepicker-calendar-container-touch-elevation-shadow, 0px 0px 0px 0px rgba(0, 0, 0, 0.2), 0px 0px 0px 0px rgba(0, 0, 0, 0.14), 0px 0px 0px 0px rgba(0, 0, 0, 0.12));
  border-radius: var(--mat-datepicker-calendar-container-touch-shape, var(--mat-sys-corner-extra-large));
  position: relative;
  overflow: visible;
}
.mat-datepicker-content-touch.mat-datepicker-content-animations-enabled {
  animation: _mat-datepicker-content-dialog-enter 150ms cubic-bezier(0, 0, 0.2, 1);
}
.mat-datepicker-content-touch .mat-datepicker-content-container {
  min-height: 312px;
  max-height: 788px;
  min-width: 250px;
  max-width: 750px;
}
.mat-datepicker-content-touch .mat-calendar {
  width: 100%;
  height: auto;
}

.mat-datepicker-content-exit.mat-datepicker-content-animations-enabled {
  animation: _mat-datepicker-content-exit 100ms linear;
}

@media all and (orientation: landscape) {
  .mat-datepicker-content-touch .mat-datepicker-content-container {
    width: 64vh;
    height: 80vh;
  }
}
@media all and (orientation: portrait) {
  .mat-datepicker-content-touch .mat-datepicker-content-container {
    width: 80vw;
    height: 100vw;
  }
  .mat-datepicker-content-touch .mat-datepicker-content-container-with-actions {
    height: 115vw;
  }
}
`],encapsulation:2,changeDetection:0})}return t})();var QO=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","matDatepickerToggleIcon",""]]})}return t})(),XO=(()=>{class t{_intl=c(ua);_changeDetectorRef=c(be);_stateChanges=de.EMPTY;datepicker;tabIndex=null;ariaLabel;get disabled(){return this._disabled===void 0&&this.datepicker?this.datepicker.disabled:!!this._disabled}set disabled(e){this._disabled=e}_disabled;disableRipple=!1;_customIcon;_button;constructor(){let e=c(new on("tabindex"),{optional:!0}),i=Number(e);this.tabIndex=i||i===0?i:null}ngOnChanges(e){e.datepicker&&this._watchStateChanges()}ngOnDestroy(){this._stateChanges.unsubscribe()}ngAfterContentInit(){this._watchStateChanges()}_open(e){this.datepicker&&!this.disabled&&(this.datepicker.open(),e.stopPropagation())}_watchStateChanges(){let e=this.datepicker?this.datepicker.stateChanges:Ue(),i=this.datepicker&&this.datepicker.datepickerInput?this.datepicker.datepickerInput.stateChanges:Ue(),r=this.datepicker?_t(this.datepicker.openedStream,this.datepicker.closedStream):Ue();this._stateChanges.unsubscribe(),this._stateChanges=_t(this._intl.changes,e,i,r).subscribe(()=>this._changeDetectorRef.markForCheck())}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-datepicker-toggle"]],contentQueries:function(i,r,o){if(i&1&&nn(o,QO,5),i&2){let a;q(a=Z())&&(r._customIcon=a.first)}},viewQuery:function(i,r){if(i&1&&_e(jO,5),i&2){let o;q(o=Z())&&(r._button=o.first)}},hostAttrs:[1,"mat-datepicker-toggle"],hostVars:8,hostBindings:function(i,r){i&1&&w("click",function(a){return r._open(a)}),i&2&&(N("tabindex",null)("data-mat-calendar",r.datepicker?r.datepicker.id:null),R("mat-datepicker-toggle-active",r.datepicker&&r.datepicker.opened)("mat-accent",r.datepicker&&r.datepicker.color==="accent")("mat-warn",r.datepicker&&r.datepicker.color==="warn"))},inputs:{datepicker:[0,"for","datepicker"],tabIndex:"tabIndex",ariaLabel:[0,"aria-label","ariaLabel"],disabled:[2,"disabled","disabled",U],disableRipple:"disableRipple"},exportAs:["matDatepickerToggle"],features:[je],ngContentSelectors:UO,decls:4,vars:7,consts:[["button",""],["matIconButton","","type","button",3,"tabIndex","disabled","disableRipple"],["viewBox","0 0 24 24","width","24px","height","24px","fill","currentColor","focusable","false","aria-hidden","true",1,"mat-datepicker-toggle-default-icon"],["d","M19 3h-1V1h-2v2H8V1H6v2H5c-1.11 0-1.99.9-1.99 2L3 19c0 1.1.89 2 2 2h14c1.1 0 2-.9 2-2V5c0-1.1-.9-2-2-2zm0 16H5V8h14v11zM7 10h5v5H7z"]],template:function(i,r){i&1&&(Ae(HO),f(0,"button",1,0),k(2,zO,2,0,":svg:svg",2),oe(3),p()),i&2&&(E("tabIndex",r.disabled?-1:r.tabIndex)("disabled",r.disabled)("disableRipple",r.disableRipple),N("aria-haspopup",r.datepicker?"dialog":null)("aria-label",r.ariaLabel||r._intl.openCalendarLabel)("aria-expanded",r.datepicker?r.datepicker.opened:null),h(2),T(r._customIcon?-1:2))},dependencies:[It],styles:[`.mat-datepicker-toggle {
  pointer-events: auto;
  color: var(--mat-datepicker-toggle-icon-color, var(--mat-sys-on-surface-variant));
}
.mat-datepicker-toggle button {
  color: inherit;
}

.mat-datepicker-toggle-active {
  color: var(--mat-datepicker-toggle-active-state-icon-color, var(--mat-sys-primary));
}

@media (forced-colors: active) {
  .mat-datepicker-toggle-default-icon {
    color: CanvasText;
  }
}
`],encapsulation:2,changeDetection:0})}return t})();var dx=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({providers:[ua],imports:[ht,Lt,qr,Zn,KO,XO,cx,he,Sn]})}return t})();var e1=["text"],t1=[[["mat-icon"]],"*"],n1=["mat-icon","*"];function i1(t,n){if(t&1&&L(0,"mat-pseudo-checkbox",1),t&2){let e=b();E("disabled",e.disabled)("state",e.selected?"checked":"unchecked")}}function r1(t,n){if(t&1&&L(0,"mat-pseudo-checkbox",3),t&2){let e=b();E("disabled",e.disabled)}}function o1(t,n){if(t&1&&(f(0,"span",4),v(1),p()),t&2){let e=b();h(),Oe("(",e.group.label,")")}}var Cg=new y("MAT_OPTION_PARENT_COMPONENT"),Dg=new y("MatOptgroup");var yg=class{source;isUserInput;constructor(n,e=!1){this.source=n,this.isUserInput=e}},fa=(()=>{class t{_element=c(P);_changeDetectorRef=c(be);_parent=c(Cg,{optional:!0});group=c(Dg,{optional:!0});_signalDisableRipple=!1;_selected=!1;_active=!1;_mostRecentViewValue="";get multiple(){return this._parent&&this._parent.multiple}get selected(){return this._selected}value;id=c(De).getId("mat-option-");get disabled(){return this.group&&this.group.disabled||this._disabled()}set disabled(e){this._disabled.set(e)}_disabled=C(!1);get disableRipple(){return this._signalDisableRipple?this._parent.disableRipple():!!this._parent?.disableRipple}get hideSingleSelectionIndicator(){return!!(this._parent&&this._parent.hideSingleSelectionIndicator)}onSelectionChange=new A;_text;_stateChanges=new M;constructor(){let e=c(Ne);e.load(un),e.load(Qn),this._signalDisableRipple=!!this._parent&&Yn(this._parent.disableRipple)}get active(){return this._active}get viewValue(){return(this._text?.nativeElement.textContent||"").trim()}select(e=!0){this._selected||(this._selected=!0,this._changeDetectorRef.markForCheck(),e&&this._emitSelectionChangeEvent())}deselect(e=!0){this._selected&&(this._selected=!1,this._changeDetectorRef.markForCheck(),e&&this._emitSelectionChangeEvent())}focus(e,i){let r=this._getHostElement();typeof r.focus=="function"&&r.focus(i)}setActiveStyles(){this._active||(this._active=!0,this._changeDetectorRef.markForCheck())}setInactiveStyles(){this._active&&(this._active=!1,this._changeDetectorRef.markForCheck())}getLabel(){return this.viewValue}_handleKeydown(e){(e.keyCode===13||e.keyCode===32)&&!We(e)&&(this._selectViaInteraction(),e.preventDefault())}_selectViaInteraction(){this.disabled||(this._selected=this.multiple?!this._selected:!0,this._changeDetectorRef.markForCheck(),this._emitSelectionChangeEvent(!0))}_getTabIndex(){return this.disabled?"-1":"0"}_getHostElement(){return this._element.nativeElement}ngAfterViewChecked(){if(this._selected){let e=this.viewValue;e!==this._mostRecentViewValue&&(this._mostRecentViewValue&&this._stateChanges.next(),this._mostRecentViewValue=e)}}ngOnDestroy(){this._stateChanges.complete()}_emitSelectionChangeEvent(e=!1){this.onSelectionChange.emit(new yg(this,e))}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-option"]],viewQuery:function(i,r){if(i&1&&_e(e1,7),i&2){let o;q(o=Z())&&(r._text=o.first)}},hostAttrs:["role","option",1,"mat-mdc-option","mdc-list-item"],hostVars:11,hostBindings:function(i,r){i&1&&w("click",function(){return r._selectViaInteraction()})("keydown",function(a){return r._handleKeydown(a)}),i&2&&(Ze("id",r.id),N("aria-selected",r.selected)("aria-disabled",r.disabled.toString()),R("mdc-list-item--selected",r.selected)("mat-mdc-option-multiple",r.multiple)("mat-mdc-option-active",r.active)("mdc-list-item--disabled",r.disabled))},inputs:{value:"value",id:"id",disabled:[2,"disabled","disabled",U]},outputs:{onSelectionChange:"onSelectionChange"},exportAs:["matOption"],ngContentSelectors:n1,decls:8,vars:5,consts:[["text",""],["aria-hidden","true",1,"mat-mdc-option-pseudo-checkbox",3,"disabled","state"],[1,"mdc-list-item__primary-text"],["state","checked","aria-hidden","true","appearance","minimal",1,"mat-mdc-option-pseudo-checkbox",3,"disabled"],[1,"cdk-visually-hidden"],["aria-hidden","true","mat-ripple","",1,"mat-mdc-option-ripple","mat-focus-indicator",3,"matRippleTrigger","matRippleDisabled"]],template:function(i,r){i&1&&(Ae(t1),k(0,i1,1,2,"mat-pseudo-checkbox",1),oe(1),f(2,"span",2,0),oe(4,1),p(),k(5,r1,1,1,"mat-pseudo-checkbox",3),k(6,o1,2,1,"span",4),L(7,"div",5)),i&2&&(T(r.multiple?0:-1),h(5),T(!r.multiple&&r.selected&&!r.hideSingleSelectionIndicator?5:-1),h(),T(r.group&&r.group._inert?6:-1),h(),E("matRippleTrigger",r._getHostElement())("matRippleDisabled",r.disabled||r.disableRipple))},dependencies:[au,Qi],styles:[`.mat-mdc-option {
  -webkit-user-select: none;
  user-select: none;
  -moz-osx-font-smoothing: grayscale;
  -webkit-font-smoothing: antialiased;
  display: flex;
  position: relative;
  align-items: center;
  justify-content: flex-start;
  overflow: hidden;
  min-height: 48px;
  padding: 0 16px;
  cursor: pointer;
  -webkit-tap-highlight-color: transparent;
  color: var(--mat-option-label-text-color, var(--mat-sys-on-surface));
  font-family: var(--mat-option-label-text-font, var(--mat-sys-label-large-font));
  line-height: var(--mat-option-label-text-line-height, var(--mat-sys-label-large-line-height));
  font-size: var(--mat-option-label-text-size, var(--mat-sys-body-large-size));
  letter-spacing: var(--mat-option-label-text-tracking, var(--mat-sys-label-large-tracking));
  font-weight: var(--mat-option-label-text-weight, var(--mat-sys-body-large-weight));
}
.mat-mdc-option:hover:not(.mdc-list-item--disabled) {
  background-color: var(--mat-option-hover-state-layer-color, color-mix(in srgb, var(--mat-sys-on-surface) calc(var(--mat-sys-hover-state-layer-opacity) * 100%), transparent));
}
.mat-mdc-option:focus.mdc-list-item, .mat-mdc-option.mat-mdc-option-active.mdc-list-item {
  background-color: var(--mat-option-focus-state-layer-color, color-mix(in srgb, var(--mat-sys-on-surface) calc(var(--mat-sys-focus-state-layer-opacity) * 100%), transparent));
  outline: 0;
}
.mat-mdc-option.mdc-list-item--selected:not(.mdc-list-item--disabled):not(.mat-mdc-option-active, .mat-mdc-option-multiple, :focus, :hover) {
  background-color: var(--mat-option-selected-state-layer-color, var(--mat-sys-secondary-container));
}
.mat-mdc-option.mdc-list-item--selected:not(.mdc-list-item--disabled):not(.mat-mdc-option-active, .mat-mdc-option-multiple, :focus, :hover) .mdc-list-item__primary-text {
  color: var(--mat-option-selected-state-label-text-color, var(--mat-sys-on-secondary-container));
}
.mat-mdc-option .mat-pseudo-checkbox {
  --mat-pseudo-checkbox-minimal-selected-checkmark-color: var(--mat-option-selected-state-label-text-color, var(--mat-sys-on-secondary-container));
}
.mat-mdc-option.mdc-list-item {
  align-items: center;
  background: transparent;
}
.mat-mdc-option.mdc-list-item--disabled {
  cursor: default;
  pointer-events: none;
}
.mat-mdc-option.mdc-list-item--disabled .mat-mdc-option-pseudo-checkbox, .mat-mdc-option.mdc-list-item--disabled .mdc-list-item__primary-text, .mat-mdc-option.mdc-list-item--disabled > mat-icon {
  opacity: 0.38;
}
.mat-mdc-optgroup .mat-mdc-option:not(.mat-mdc-option-multiple) {
  padding-left: 32px;
}
[dir=rtl] .mat-mdc-optgroup .mat-mdc-option:not(.mat-mdc-option-multiple) {
  padding-left: 16px;
  padding-right: 32px;
}
.mat-mdc-option .mat-icon,
.mat-mdc-option .mat-pseudo-checkbox-full {
  margin-right: 16px;
  flex-shrink: 0;
}
[dir=rtl] .mat-mdc-option .mat-icon,
[dir=rtl] .mat-mdc-option .mat-pseudo-checkbox-full {
  margin-right: 0;
  margin-left: 16px;
}
.mat-mdc-option .mat-pseudo-checkbox-minimal {
  margin-left: 16px;
  flex-shrink: 0;
}
[dir=rtl] .mat-mdc-option .mat-pseudo-checkbox-minimal {
  margin-right: 16px;
  margin-left: 0;
}
.mat-mdc-option .mat-mdc-option-ripple {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  pointer-events: none;
}
.mat-mdc-option .mdc-list-item__primary-text {
  white-space: normal;
  font-size: inherit;
  font-weight: inherit;
  letter-spacing: inherit;
  line-height: inherit;
  font-family: inherit;
  text-decoration: inherit;
  text-transform: inherit;
  margin-right: auto;
}
[dir=rtl] .mat-mdc-option .mdc-list-item__primary-text {
  margin-right: 0;
  margin-left: auto;
}
@media (forced-colors: active) {
  .mat-mdc-option.mdc-list-item--selected:not(:has(.mat-mdc-option-pseudo-checkbox))::after {
    content: "";
    position: absolute;
    top: 50%;
    right: 16px;
    transform: translateY(-50%);
    width: 10px;
    height: 0;
    border-bottom: solid 10px;
    border-radius: 10px;
  }
  [dir=rtl] .mat-mdc-option.mdc-list-item--selected:not(:has(.mat-mdc-option-pseudo-checkbox))::after {
    right: auto;
    left: 16px;
  }
}

.mat-mdc-option-multiple {
  --mat-list-list-item-selected-container-color: var(--mat-list-list-item-container-color, transparent);
}

.mat-mdc-option-active .mat-focus-indicator::before {
  content: "";
}
`],encapsulation:2,changeDetection:0})}return t})();function ux(t,n,e){if(e.length){let i=n.toArray(),r=e.toArray(),o=0;for(let a=0;a<t+1;a++)i[a].group&&i[a].group===r[o]&&o++;return o}return 0}function fx(t,n,e,i){return t<e?t:t+n>e+i?Math.max(0,t-i+n):e}var mx=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[he]})}return t})();var xg=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[Xi,mx,fa,he]})}return t})();var a1=/^\d{4}-\d{2}-\d{2}(?:T\d{2}:\d{2}:\d{2}(?:\.\d+)?(?:Z|(?:(?:\+|-)\d{2}:\d{2}))?)?$/,s1=/^(\d?\d)[:.](\d?\d)(?:[:.](\d?\d))?\s*(AM|PM)?$/i;function wg(t,n){let e=Array(t);for(let i=0;i<t;i++)e[i]=n(i);return e}var l1=(()=>{class t extends Vt{_matDateLocale=c(fg,{optional:!0});constructor(){super();let e=c(fg,{optional:!0});e!==void 0&&(this._matDateLocale=e),super.setLocale(this._matDateLocale)}getYear(e){return e.getFullYear()}getMonth(e){return e.getMonth()}getDate(e){return e.getDate()}getDayOfWeek(e){return e.getDay()}getMonthNames(e){let i=new Intl.DateTimeFormat(this.locale,{month:e,timeZone:"utc"});return wg(12,r=>this._format(i,new Date(2017,r,1)))}getDateNames(){let e=new Intl.DateTimeFormat(this.locale,{day:"numeric",timeZone:"utc"});return wg(31,i=>this._format(e,new Date(2017,0,i+1)))}getDayOfWeekNames(e){let i=new Intl.DateTimeFormat(this.locale,{weekday:e,timeZone:"utc"});return wg(7,r=>this._format(i,new Date(2017,0,r+1)))}getYearName(e){let i=new Intl.DateTimeFormat(this.locale,{year:"numeric",timeZone:"utc"});return this._format(i,e)}getFirstDayOfWeek(){if(typeof Intl<"u"&&Intl.Locale){let e=new Intl.Locale(this.locale),i=(e.getWeekInfo?.()||e.weekInfo)?.firstDay??0;return i===7?0:i}return 0}getNumDaysInMonth(e){return this.getDate(this._createDateWithOverflow(this.getYear(e),this.getMonth(e)+1,0))}clone(e){return new Date(e.getTime())}createDate(e,i,r){let o=this._createDateWithOverflow(e,i,r);return o.getMonth()!=i,o}today(){return new Date}parse(e,i){return typeof e=="number"?new Date(e):e?new Date(Date.parse(e)):null}format(e,i){if(!this.isValid(e))throw Error("NativeDateAdapter: Cannot format invalid date.");let r=new Intl.DateTimeFormat(this.locale,le(I({},i),{timeZone:"utc"}));return this._format(r,e)}addCalendarYears(e,i){return this.addCalendarMonths(e,i*12)}addCalendarMonths(e,i){let r=this._createDateWithOverflow(this.getYear(e),this.getMonth(e)+i,this.getDate(e));return this.getMonth(r)!=((this.getMonth(e)+i)%12+12)%12&&(r=this._createDateWithOverflow(this.getYear(r),this.getMonth(r),0)),r}addCalendarDays(e,i){return this._createDateWithOverflow(this.getYear(e),this.getMonth(e),this.getDate(e)+i)}toIso8601(e){return[e.getUTCFullYear(),this._2digit(e.getUTCMonth()+1),this._2digit(e.getUTCDate())].join("-")}deserialize(e){if(typeof e=="string"){if(!e)return null;if(a1.test(e)){let i=new Date(e);if(this.isValid(i))return i}}return super.deserialize(e)}isDateInstance(e){return e instanceof Date}isValid(e){return!isNaN(e.getTime())}invalid(){return new Date(NaN)}setTime(e,i,r,o){let a=this.clone(e);return a.setHours(i,r,o,0),a}getHours(e){return e.getHours()}getMinutes(e){return e.getMinutes()}getSeconds(e){return e.getSeconds()}parseTime(e,i){if(typeof e!="string")return e instanceof Date?new Date(e.getTime()):null;let r=e.trim();if(r.length===0)return null;let o=this._parseTimeString(r);if(o===null){let a=r.replace(/[^0-9:(AM|PM)]/gi,"").trim();a.length>0&&(o=this._parseTimeString(a))}return o||this.invalid()}addSeconds(e,i){return new Date(e.getTime()+i*1e3)}_createDateWithOverflow(e,i,r){let o=new Date;return o.setFullYear(e,i,r),o.setHours(0,0,0,0),o}_2digit(e){return("00"+e).slice(-2)}_format(e,i){let r=new Date;return r.setUTCFullYear(i.getFullYear(),i.getMonth(),i.getDate()),r.setUTCHours(i.getHours(),i.getMinutes(),i.getSeconds(),i.getMilliseconds()),e.format(r)}_parseTimeString(e){let i=e.toUpperCase().match(s1);if(i){let r=parseInt(i[1]),o=parseInt(i[2]),a=i[3]==null?void 0:parseInt(i[3]),s=i[4];if(r===12?r=s==="AM"?0:r:s==="PM"&&(r+=12),Eg(r,0,23)&&Eg(o,0,59)&&(a==null||Eg(a,0,59)))return this.setTime(this.today(),r,o,a||0)}return null}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac})}return t})();function Eg(t,n,e){return!isNaN(t)&&t>=n&&t<=e}var c1={parse:{dateInput:null,timeInput:null},display:{dateInput:{year:"numeric",month:"numeric",day:"numeric"},timeInput:{hour:"numeric",minute:"numeric"},monthYearLabel:{year:"numeric",month:"short"},dateA11yLabel:{year:"numeric",month:"long",day:"numeric"},monthYearA11yLabel:{year:"numeric",month:"long"},timeOptionLabel:{hour:"numeric",minute:"numeric"}}};function px(t=c1){return[{provide:Vt,useClass:l1},{provide:Jr,useValue:t}]}var vu=class t{http=c(ct);getActiveDates(){return this.http.get("/api/diary/active-dates")}getOrGenerateEntry(n,e=!1,i){return this.http.post("/api/diary/entry",{date:n,force:e,provider:i})}static \u0275fac=function(e){return new(e||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})};function d1(t,n){t&1&&(f(0,"div",9),L(1,"mat-spinner",16),p())}function u1(t,n){if(t&1){let e=se();f(0,"mat-calendar",17),w("selectedChange",function(r){V(e);let o=b();return B(o.onDateSelected(r))}),p()}if(t&2){let e=b();E("selected",e.selectedDate())("maxDate",e.maxDate())("dateClass",e.dateClass)}}function f1(t,n){t&1&&(f(0,"div",12)(1,"mat-icon",18),v(2,"menu_book"),p(),f(3,"p"),v(4,"Pick a highlighted day from the calendar to read what the music said about you."),p()())}function m1(t,n){t&1&&(f(0,"div",13),L(1,"mat-spinner",19),f(2,"p"),v(3,"Writing your diary entry\u2026"),p()())}function p1(t,n){if(t&1){let e=se();f(0,"div",14)(1,"mat-icon",18),v(2,"error_outline"),p(),f(3,"p"),v(4),p(),f(5,"button",20),w("click",function(){V(e);let r=b();return B(r.regenerate())}),v(6,"Try again"),p()()}if(t&2){let e=b();h(4),te(e.entryError())}}function h1(t,n){t&1&&(f(0,"span",24),v(1,"Cached"),p())}function g1(t,n){if(t&1){let e=se();f(0,"div",15)(1,"div",21)(2,"span",22),v(3),p(),f(4,"button",23),w("click",function(){V(e);let r=b();return B(r.regenerate())}),f(5,"mat-icon"),v(6,"refresh"),p()()(),k(7,h1,2,0,"span",24),f(8,"div",25),v(9),p()()}if(t&2){let e=b();h(3),te(e.selectedDateLabel()),h(4),T(e.isFromCache()?7:-1),h(2),te(e.entryContent())}}function Mg(t){let n=t.getFullYear(),e=String(t.getMonth()+1).padStart(2,"0"),i=String(t.getDate()).padStart(2,"0");return`${n}-${e}-${i}`}var yu=class t{diaryService=c(vu);dialogRef=c(qi);dialogData=c(Vh,{optional:!0});activeDates=C(new Set);selectedDate=C(null);entryContent=C(null);entryLoading=C(!1);entryError=C(null);isFromCache=C(!1);datesLoading=C(!0);maxDate=ve(()=>{let n=new Date;return n.setDate(n.getDate()-1),n});selectedDateLabel=ve(()=>{let n=this.selectedDate();return n?n.toLocaleDateString(void 0,{weekday:"long",year:"numeric",month:"long",day:"numeric"}):null});dateClass=(n,e)=>e!=="month"?"":this.activeDates().has(Mg(n))?"diary-active-day":"";ngOnInit(){this.diaryService.getActiveDates().subscribe({next:n=>{this.activeDates.set(new Set(n)),this.datesLoading.set(!1)},error:()=>this.datesLoading.set(!1)})}onDateSelected(n){if(!n)return;let e=Mg(n);this.activeDates().has(e)&&(this.selectedDate.set(n),this.loadEntry(e,!1))}regenerate(){let n=this.selectedDate();n&&this.loadEntry(Mg(n),!0)}loadEntry(n,e){this.entryLoading.set(!0),this.entryError.set(null),this.entryContent.set(null);let i=this.dialogData?.provider;this.diaryService.getOrGenerateEntry(n,e,i).subscribe({next:r=>{this.entryContent.set(r.content),this.isFromCache.set(r.isFromCache),this.entryLoading.set(!1)},error:()=>{this.entryError.set("Could not generate your diary entry. Please try again."),this.entryLoading.set(!1)}})}close(){this.dialogRef.close()}static \u0275fac=function(e){return new(e||t)};static \u0275cmp=S({type:t,selectors:[["app-musical-diary-modal"]],features:[Ie([px()])],decls:21,vars:2,consts:[[1,"diary-modal"],["mat-dialog-title","",1,"dialog-header"],["aria-hidden","true",1,"header-icon"],[1,"header-title"],["mat-icon-button","","aria-label","Close diary",1,"close-btn",3,"click"],[1,"dialog-body"],[1,"diary-layout"],[1,"calendar-pane"],[1,"calendar-hint"],[1,"calendar-loading"],[3,"selected","maxDate","dateClass"],[1,"entry-pane"],[1,"entry-empty"],[1,"entry-loading"],[1,"entry-error"],[1,"entry-content"],["diameter","32"],[3,"selectedChange","selected","maxDate","dateClass"],["aria-hidden","true"],["diameter","36"],["mat-stroked-button","",3,"click"],[1,"entry-date-row"],[1,"entry-date-label"],["mat-icon-button","","matTooltip","Regenerate this entry","aria-label","Regenerate diary entry",1,"regen-btn",3,"click"],[1,"cache-badge"],[1,"entry-text"]],template:function(e,i){e&1&&(f(0,"div",0)(1,"div",1)(2,"mat-icon",2),v(3,"auto_stories"),p(),f(4,"span",3),v(5,"Musical Diary"),p(),f(6,"button",4),w("click",function(){return i.close()}),f(7,"mat-icon"),v(8,"close"),p()()(),f(9,"mat-dialog-content",5)(10,"div",6)(11,"div",7)(12,"p",8),v(13,"Select a past day to read your diary entry."),p(),k(14,d1,2,0,"div",9)(15,u1,1,3,"mat-calendar",10),p(),f(16,"div",11),k(17,f1,5,0,"div",12)(18,m1,4,0,"div",13)(19,p1,7,1,"div",14)(20,g1,10,3,"div",15),p()()()()),e&2&&(h(14),T(i.datesLoading()?14:15),h(3),T(i.selectedDate()?i.entryLoading()?18:i.entryError()?19:i.entryContent()?20:-1:17))},dependencies:[ht,Pn,It,Qo,jd,Hd,ut,dt,pu,mu,er,Vn,dx,Js],styles:[".diary-modal[_ngcontent-%COMP%]{display:flex;flex-direction:column;max-height:90vh}.dialog-header[_ngcontent-%COMP%]{display:flex;align-items:center;gap:8px;padding:16px 20px 8px;font-family:var(--reco-font);font-size:1.1rem}.header-icon[_ngcontent-%COMP%]{color:var(--reco-accent);font-size:1.3rem;width:1.3rem;height:1.3rem}.header-title[_ngcontent-%COMP%]{flex:1;font-weight:600;background:linear-gradient(90deg,var(--reco-primary),var(--reco-accent));-webkit-background-clip:text;background-clip:text;-webkit-text-fill-color:transparent;color:transparent}.close-btn[_ngcontent-%COMP%]{color:var(--reco-text-muted)}.close-btn[_ngcontent-%COMP%]:hover   mat-icon[_ngcontent-%COMP%]{color:var(--reco-error)}.dialog-body[_ngcontent-%COMP%]{padding:0!important;overflow:hidden}.diary-layout[_ngcontent-%COMP%]{display:flex;min-width:680px;max-width:900px;height:440px}.calendar-pane[_ngcontent-%COMP%]{flex:0 0 300px;padding:12px 16px;border-right:1px solid var(--reco-border);overflow-y:auto;display:flex;flex-direction:column;gap:8px}.calendar-hint[_ngcontent-%COMP%]{margin:0;font-family:var(--reco-font);font-size:.72rem;color:var(--reco-text-muted);font-style:italic}.calendar-loading[_ngcontent-%COMP%]{flex:1;display:flex;align-items:center;justify-content:center}[_nghost-%COMP%]     .diary-active-day .mat-calendar-body-cell-content{background-color:var(--reco-primary-dim)!important;color:var(--reco-primary)!important;font-weight:700}[_nghost-%COMP%]     .diary-active-day.mat-calendar-body-selected .mat-calendar-body-cell-content{background-color:var(--reco-primary)!important;color:#fff!important}.entry-pane[_ngcontent-%COMP%]{flex:1;padding:16px 20px;overflow-y:auto;display:flex;flex-direction:column}.entry-empty[_ngcontent-%COMP%]{flex:1;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:12px;color:var(--reco-text-muted);text-align:center;padding:24px}.entry-empty[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:48px;width:48px;height:48px;opacity:.3}.entry-empty[_ngcontent-%COMP%]   p[_ngcontent-%COMP%]{margin:0;font-family:var(--reco-font);font-size:.88rem;font-style:italic;max-width:260px}.entry-loading[_ngcontent-%COMP%]{flex:1;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:14px;color:var(--reco-text-muted)}.entry-loading[_ngcontent-%COMP%]   p[_ngcontent-%COMP%]{margin:0;font-family:var(--reco-font);font-size:.85rem;font-style:italic}.entry-error[_ngcontent-%COMP%]{flex:1;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:10px;color:var(--reco-error)}.entry-error[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:36px;width:36px;height:36px}.entry-error[_ngcontent-%COMP%]   p[_ngcontent-%COMP%]{margin:0;font-family:var(--reco-font);font-size:.875rem;text-align:center}.entry-content[_ngcontent-%COMP%]{display:flex;flex-direction:column;gap:10px}.entry-date-row[_ngcontent-%COMP%]{display:flex;align-items:center;gap:6px}.entry-date-label[_ngcontent-%COMP%]{flex:1;font-family:var(--reco-font);font-size:.78rem;font-weight:700;text-transform:uppercase;letter-spacing:.06em;color:var(--reco-text-muted)}.regen-btn[_ngcontent-%COMP%]{color:var(--reco-text-muted);--mdc-icon-button-state-layer-size: 28px;--mdc-icon-button-icon-size: 16px}.regen-btn[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:16px;width:16px;height:16px;transition:color .2s ease}.regen-btn[_ngcontent-%COMP%]:hover   mat-icon[_ngcontent-%COMP%]{color:var(--reco-primary)}.cache-badge[_ngcontent-%COMP%]{display:inline-block;padding:2px 8px;background:var(--reco-surface-2);border:1px solid var(--reco-border);border-radius:10px;font-family:var(--reco-font);font-size:.6rem;font-weight:600;text-transform:uppercase;letter-spacing:.06em;color:var(--reco-text-muted);align-self:flex-start}.entry-text[_ngcontent-%COMP%]{font-family:var(--reco-font);font-size:.9rem;line-height:1.75;color:var(--reco-text);white-space:pre-wrap}"]})};function _1(t,n){if(t&1){let e=se();f(0,"div",1)(1,"button",2),w("click",function(){V(e);let r=b();return B(r.action())}),v(2),p()()}if(t&2){let e=b();h(2),Oe(" ",e.data.action," ")}}var b1=["label"];function v1(t,n){}var y1=Math.pow(2,31)-1,el=class{_overlayRef;instance;containerInstance;_afterDismissed=new M;_afterOpened=new M;_onAction=new M;_durationTimeoutId;_dismissedByAction=!1;constructor(n,e){this._overlayRef=e,this.containerInstance=n,n._onExit.subscribe(()=>this._finishDismiss())}dismiss(){this._afterDismissed.closed||this.containerInstance.exit(),clearTimeout(this._durationTimeoutId)}dismissWithAction(){this._onAction.closed||(this._dismissedByAction=!0,this._onAction.next(),this._onAction.complete(),this.dismiss()),clearTimeout(this._durationTimeoutId)}closeWithAction(){this.dismissWithAction()}_dismissAfter(n){this._durationTimeoutId=setTimeout(()=>this.dismiss(),Math.min(n,y1))}_open(){this._afterOpened.closed||(this._afterOpened.next(),this._afterOpened.complete())}_finishDismiss(){this._overlayRef.dispose(),this._onAction.closed||this._onAction.complete(),this._afterDismissed.next({dismissedByAction:this._dismissedByAction}),this._afterDismissed.complete(),this._dismissedByAction=!1}afterDismissed(){return this._afterDismissed}afterOpened(){return this.containerInstance._onEnter}onAction(){return this._onAction}},hx=new y("MatSnackBarData"),ma=class{politeness="polite";announcementMessage="";viewContainerRef;duration=0;panelClass;direction;data=null;horizontalPosition="center";verticalPosition="bottom"},C1=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","matSnackBarLabel",""]],hostAttrs:[1,"mat-mdc-snack-bar-label","mdc-snackbar__label"]})}return t})(),D1=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","matSnackBarActions",""]],hostAttrs:[1,"mat-mdc-snack-bar-actions","mdc-snackbar__actions"]})}return t})(),x1=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","matSnackBarAction",""]],hostAttrs:[1,"mat-mdc-snack-bar-action","mdc-snackbar__action"]})}return t})(),w1=(()=>{class t{snackBarRef=c(el);data=c(hx);constructor(){}action(){this.snackBarRef.dismissWithAction()}get hasAction(){return!!this.data.action}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["simple-snack-bar"]],hostAttrs:[1,"mat-mdc-simple-snack-bar"],exportAs:["matSnackBar"],decls:3,vars:2,consts:[["matSnackBarLabel",""],["matSnackBarActions",""],["matButton","","matSnackBarAction","",3,"click"]],template:function(i,r){i&1&&(f(0,"div",0),v(1),p(),k(2,_1,3,1,"div",1)),i&2&&(h(),Oe(" ",r.data.message,`
`),h(),T(r.hasAction?2:-1))},dependencies:[Pn,C1,D1,x1],styles:[`.mat-mdc-simple-snack-bar {
  display: flex;
}
.mat-mdc-simple-snack-bar .mat-mdc-snack-bar-label {
  max-height: 50vh;
  overflow: auto;
}
`],encapsulation:2,changeDetection:0})}return t})(),Ig="_mat-snack-bar-enter",Sg="_mat-snack-bar-exit",E1=(()=>{class t extends $i{_ngZone=c(j);_elementRef=c(P);_changeDetectorRef=c(be);_platform=c(pe);_animationsDisabled=Ee();snackBarConfig=c(ma);_document=c(K);_trackedModals=new Set;_enterFallback;_exitFallback;_injector=c(W);_announceDelay=150;_announceTimeoutId;_destroyed=!1;_portalOutlet;_onAnnounce=new M;_onExit=new M;_onEnter=new M;_animationState="void";_live;_label;_role;_liveElementId=c(De).getId("mat-snack-bar-container-live-");constructor(){super();let e=this.snackBarConfig;e.politeness==="assertive"&&!e.announcementMessage?this._live="assertive":e.politeness==="off"?this._live="off":this._live="polite",this._platform.FIREFOX&&(this._live==="polite"&&(this._role="status"),this._live==="assertive"&&(this._role="alert"))}attachComponentPortal(e){this._assertNotAttached();let i=this._portalOutlet.attachComponentPortal(e);return this._afterPortalAttached(),i}attachTemplatePortal(e){this._assertNotAttached();let i=this._portalOutlet.attachTemplatePortal(e);return this._afterPortalAttached(),i}attachDomPortal=e=>{this._assertNotAttached();let i=this._portalOutlet.attachDomPortal(e);return this._afterPortalAttached(),i};onAnimationEnd(e){e===Sg?this._completeExit():e===Ig&&(clearTimeout(this._enterFallback),this._ngZone.run(()=>{this._onEnter.next(),this._onEnter.complete()}))}enter(){this._destroyed||(this._animationState="visible",this._changeDetectorRef.markForCheck(),this._changeDetectorRef.detectChanges(),this._screenReaderAnnounce(),this._animationsDisabled?Xe(()=>{this._ngZone.run(()=>queueMicrotask(()=>this.onAnimationEnd(Ig)))},{injector:this._injector}):(clearTimeout(this._enterFallback),this._enterFallback=setTimeout(()=>{this._elementRef.nativeElement.classList.add("mat-snack-bar-fallback-visible"),this.onAnimationEnd(Ig)},200)))}exit(){return this._destroyed?Ue(void 0):(this._ngZone.run(()=>{this._animationState="hidden",this._changeDetectorRef.markForCheck(),this._elementRef.nativeElement.setAttribute("mat-exit",""),clearTimeout(this._announceTimeoutId),this._animationsDisabled?Xe(()=>{this._ngZone.run(()=>queueMicrotask(()=>this.onAnimationEnd(Sg)))},{injector:this._injector}):(clearTimeout(this._exitFallback),this._exitFallback=setTimeout(()=>this.onAnimationEnd(Sg),200))}),this._onExit)}ngOnDestroy(){this._destroyed=!0,this._clearFromModals(),this._completeExit()}_completeExit(){clearTimeout(this._exitFallback),queueMicrotask(()=>{this._onExit.next(),this._onExit.complete()})}_afterPortalAttached(){let e=this._elementRef.nativeElement,i=this.snackBarConfig.panelClass;i&&(Array.isArray(i)?i.forEach(a=>e.classList.add(a)):e.classList.add(i)),this._exposeToModals();let r=this._label.nativeElement,o="mdc-snackbar__label";r.classList.toggle(o,!r.querySelector(`.${o}`))}_exposeToModals(){let e=this._liveElementId,i=this._document.querySelectorAll('body > .cdk-overlay-container [aria-modal="true"]');for(let r=0;r<i.length;r++){let o=i[r],a=o.getAttribute("aria-owns");this._trackedModals.add(o),a?a.indexOf(e)===-1&&o.setAttribute("aria-owns",a+" "+e):o.setAttribute("aria-owns",e)}}_clearFromModals(){this._trackedModals.forEach(e=>{let i=e.getAttribute("aria-owns");if(i){let r=i.replace(this._liveElementId,"").trim();r.length>0?e.setAttribute("aria-owns",r):e.removeAttribute("aria-owns")}}),this._trackedModals.clear()}_assertNotAttached(){this._portalOutlet.hasAttached()}_screenReaderAnnounce(){this._announceTimeoutId||this._ngZone.runOutsideAngular(()=>{this._announceTimeoutId=setTimeout(()=>{if(this._destroyed)return;let e=this._elementRef.nativeElement,i=e.querySelector("[aria-hidden]"),r=e.querySelector("[aria-live]");if(i&&r){let o=null;this._platform.isBrowser&&document.activeElement instanceof HTMLElement&&i.contains(document.activeElement)&&(o=document.activeElement),i.removeAttribute("aria-hidden"),r.appendChild(i),o?.focus(),this._onAnnounce.next(),this._onAnnounce.complete()}},this._announceDelay)})}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-snack-bar-container"]],viewQuery:function(i,r){if(i&1&&_e(kn,7)(b1,7),i&2){let o;q(o=Z())&&(r._portalOutlet=o.first),q(o=Z())&&(r._label=o.first)}},hostAttrs:[1,"mdc-snackbar","mat-mdc-snack-bar-container"],hostVars:6,hostBindings:function(i,r){i&1&&w("animationend",function(a){return r.onAnimationEnd(a.animationName)})("animationcancel",function(a){return r.onAnimationEnd(a.animationName)}),i&2&&R("mat-snack-bar-container-enter",r._animationState==="visible")("mat-snack-bar-container-exit",r._animationState==="hidden")("mat-snack-bar-container-animations-enabled",!r._animationsDisabled)},features:[Ce],decls:6,vars:3,consts:[["label",""],[1,"mdc-snackbar__surface","mat-mdc-snackbar-surface"],[1,"mat-mdc-snack-bar-label"],["aria-hidden","true"],["cdkPortalOutlet",""]],template:function(i,r){i&1&&(f(0,"div",1)(1,"div",2,0)(3,"div",3),rt(4,v1,0,0,"ng-template",4),p(),L(5,"div"),p()()),i&2&&(h(5),N("aria-live",r._live)("role",r._role)("id",r._liveElementId))},dependencies:[kn],styles:[`@keyframes _mat-snack-bar-enter {
  from {
    transform: scale(0.8);
    opacity: 0;
  }
  to {
    transform: scale(1);
    opacity: 1;
  }
}
@keyframes _mat-snack-bar-exit {
  from {
    opacity: 1;
  }
  to {
    opacity: 0;
  }
}
.mat-mdc-snack-bar-container {
  display: flex;
  align-items: center;
  justify-content: center;
  box-sizing: border-box;
  -webkit-tap-highlight-color: rgba(0, 0, 0, 0);
  margin: 8px;
}
.mat-mdc-snack-bar-handset .mat-mdc-snack-bar-container {
  width: 100vw;
}

.mat-snack-bar-container-animations-enabled {
  opacity: 0;
}
.mat-snack-bar-container-animations-enabled.mat-snack-bar-fallback-visible {
  opacity: 1;
}
.mat-snack-bar-container-animations-enabled.mat-snack-bar-container-enter {
  animation: _mat-snack-bar-enter 150ms cubic-bezier(0, 0, 0.2, 1) forwards;
}
.mat-snack-bar-container-animations-enabled.mat-snack-bar-container-exit {
  animation: _mat-snack-bar-exit 75ms cubic-bezier(0.4, 0, 1, 1) forwards;
}

.mat-mdc-snackbar-surface {
  box-shadow: 0px 3px 5px -1px rgba(0, 0, 0, 0.2), 0px 6px 10px 0px rgba(0, 0, 0, 0.14), 0px 1px 18px 0px rgba(0, 0, 0, 0.12);
  display: flex;
  align-items: center;
  justify-content: flex-start;
  box-sizing: border-box;
  padding-left: 0;
  padding-right: 8px;
}
[dir=rtl] .mat-mdc-snackbar-surface {
  padding-right: 0;
  padding-left: 8px;
}
.mat-mdc-snack-bar-container .mat-mdc-snackbar-surface {
  min-width: 344px;
  max-width: 672px;
}
.mat-mdc-snack-bar-handset .mat-mdc-snackbar-surface {
  width: 100%;
  min-width: 0;
}
@media (forced-colors: active) {
  .mat-mdc-snackbar-surface {
    outline: solid 1px;
  }
}
.mat-mdc-snack-bar-container .mat-mdc-snackbar-surface {
  color: var(--mat-snack-bar-supporting-text-color, var(--mat-sys-inverse-on-surface));
  border-radius: var(--mat-snack-bar-container-shape, var(--mat-sys-corner-extra-small));
  background-color: var(--mat-snack-bar-container-color, var(--mat-sys-inverse-surface));
}

.mdc-snackbar__label {
  width: 100%;
  flex-grow: 1;
  box-sizing: border-box;
  margin: 0;
  padding: 14px 8px 14px 16px;
}
[dir=rtl] .mdc-snackbar__label {
  padding-left: 8px;
  padding-right: 16px;
}
.mat-mdc-snack-bar-container .mdc-snackbar__label {
  font-family: var(--mat-snack-bar-supporting-text-font, var(--mat-sys-body-medium-font));
  font-size: var(--mat-snack-bar-supporting-text-size, var(--mat-sys-body-medium-size));
  font-weight: var(--mat-snack-bar-supporting-text-weight, var(--mat-sys-body-medium-weight));
  line-height: var(--mat-snack-bar-supporting-text-line-height, var(--mat-sys-body-medium-line-height));
}

.mat-mdc-snack-bar-actions {
  display: flex;
  flex-shrink: 0;
  align-items: center;
  box-sizing: border-box;
}

.mat-mdc-snack-bar-handset,
.mat-mdc-snack-bar-container,
.mat-mdc-snack-bar-label {
  flex: 1 1 auto;
}

.mat-mdc-snack-bar-container .mat-mdc-button.mat-mdc-snack-bar-action:not(:disabled).mat-unthemed {
  color: var(--mat-snack-bar-button-color, var(--mat-sys-inverse-primary));
}
.mat-mdc-snack-bar-container .mat-mdc-button.mat-mdc-snack-bar-action:not(:disabled) {
  --mat-button-text-state-layer-color: currentColor;
  --mat-button-text-ripple-color: currentColor;
}
.mat-mdc-snack-bar-container .mat-mdc-button.mat-mdc-snack-bar-action:not(:disabled) .mat-ripple-element {
  opacity: 0.1;
}
`],encapsulation:2})}return t})(),M1=new y("mat-snack-bar-default-options",{providedIn:"root",factory:()=>new ma}),Cu=(()=>{class t{_live=c(As);_injector=c(W);_breakpointObserver=c(Ts);_parentSnackBar=c(t,{optional:!0,skipSelf:!0});_defaultConfig=c(M1);_animationsDisabled=Ee();_snackBarRefAtThisLevel=null;simpleSnackBarComponent=w1;snackBarContainerComponent=E1;handsetCssClass="mat-mdc-snack-bar-handset";get _openedSnackBarRef(){let e=this._parentSnackBar;return e?e._openedSnackBarRef:this._snackBarRefAtThisLevel}set _openedSnackBarRef(e){this._parentSnackBar?this._parentSnackBar._openedSnackBarRef=e:this._snackBarRefAtThisLevel=e}constructor(){}openFromComponent(e,i){return this._attach(e,i)}openFromTemplate(e,i){return this._attach(e,i)}open(e,i="",r){let o=I(I({},this._defaultConfig),r);return o.data={message:e,action:i},o.announcementMessage===e&&(o.announcementMessage=void 0),this.openFromComponent(this.simpleSnackBarComponent,o)}dismiss(){this._openedSnackBarRef&&this._openedSnackBarRef.dismiss()}ngOnDestroy(){this._snackBarRefAtThisLevel&&this._snackBarRefAtThisLevel.dismiss()}_attachSnackBarContainer(e,i){let r=i&&i.viewContainerRef&&i.viewContainerRef.injector,o=W.create({parent:r||this._injector,providers:[{provide:ma,useValue:i}]}),a=new Yt(this.snackBarContainerComponent,i.viewContainerRef,o),s=e.attach(a);return s.instance.snackBarConfig=i,s.instance}_attach(e,i){let r=I(I(I({},new ma),this._defaultConfig),i),o=this._createOverlay(r),a=this._attachSnackBarContainer(o,r),s=new el(a,o);if(e instanceof ft){let l=new sn(e,null,{$implicit:r.data,snackBarRef:s});s.instance=a.attachTemplatePortal(l)}else{let l=this._createInjector(r,s),d=new Yt(e,void 0,l),u=a.attachComponentPortal(d);s.instance=u.instance}return this._breakpointObserver.observe(mC.HandsetPortrait).pipe(Se(o.detachments())).subscribe(l=>{o.overlayElement.classList.toggle(this.handsetCssClass,l.matches)}),r.announcementMessage&&a._onAnnounce.subscribe(()=>{this._live.announce(r.announcementMessage,r.politeness)}),this._animateSnackBar(s,r),this._openedSnackBarRef=s,this._openedSnackBarRef}_animateSnackBar(e,i){e.afterDismissed().subscribe(()=>{this._openedSnackBarRef==e&&(this._openedSnackBarRef=null),i.announcementMessage&&this._live.clear()}),i.duration&&i.duration>0&&e.afterOpened().subscribe(()=>e._dismissAfter(i.duration)),this._openedSnackBarRef?(this._openedSnackBarRef.afterDismissed().subscribe(()=>{e.containerInstance.enter()}),this._openedSnackBarRef.dismiss()):e.containerInstance.enter()}_createOverlay(e){let i=new ln;i.direction=e.direction;let r=pi(this._injector),o=e.direction==="rtl",a=e.horizontalPosition==="left"||e.horizontalPosition==="start"&&!o||e.horizontalPosition==="end"&&o,s=!a&&e.horizontalPosition!=="center";return a?r.left("0"):s?r.right("0"):r.centerHorizontally(),e.verticalPosition==="top"?r.top("0"):r.bottom("0"),i.positionStrategy=r,i.disableAnimations=this._animationsDisabled,cn(this._injector,i)}_createInjector(e,i){let r=e&&e.viewContainerRef&&e.viewContainerRef.injector;return W.create({parent:r||this._injector,providers:[{provide:el,useValue:i},{provide:hx,useValue:e.data}]})}static \u0275fac=function(i){return new(i||t)};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})}return t})();var pa=class t{constructor(n){this.http=n}addToPlaylist(n){return this.http.post("/api/clementine/add",{filePaths:n})}static \u0275fac=function(e){return new(e||t)(H(ct))};static \u0275prov=D({token:t,factory:t.\u0275fac,providedIn:"root"})};function I1(t,n){if(t&1){let e=se();f(0,"img",14),w("error",function(){V(e);let r=b();return B(r.onArtError())}),p()}if(t&2){let e=b();E("src",e.suggestion().albumArtUrl,is)("alt",e.suggestion().album||e.suggestion().title)}}function S1(t,n){t&1&&(f(0,"div",3)(1,"mat-icon",15),v(2,"album"),p()())}function k1(t,n){if(t&1){let e=se();f(0,"button",16),w("click",function(r){return V(e),b().copyToClipboard(),B(r.stopPropagation())}),f(1,"mat-icon"),v(2,"content_copy"),p()()}if(t&2){let e=b();N("aria-label","Copy "+e.suggestion().artist+" \u2013 "+e.suggestion().title+" to clipboard")}}function T1(t,n){if(t&1){let e=se();f(0,"a",17),w("click",function(r){return V(e),b().onYouTubeClick(),B(r.stopPropagation())}),L(1,"img",18),f(2,"span"),v(3,"YouTube"),p()()}if(t&2){let e=b();E("href",e.youtubeUrl(),is),N("aria-label","Search "+e.suggestion().artist+" \u2013 "+e.suggestion().title+" on YouTube")}}function A1(t,n){if(t&1){let e=se();f(0,"button",19),w("click",function(r){return V(e),b().addToClementine(),B(r.stopPropagation())}),L(1,"img",20),p()}if(t&2){let e=b();E("disabled",e.addingToPlaylist()),N("aria-label","Add "+e.suggestion().artist+" \u2013 "+e.suggestion().title+" to Clementine playlist")}}var Du=class t{constructor(n,e,i){this.snackBar=n;this.playlistService=e;this.sessionService=i}suggestion=ye.required();clementineUnavailable=ye(!1);addingToPlaylist=C(!1);artFailed=C(!1);hasArt=ve(()=>!!this.suggestion().albumArtUrl&&!this.artFailed());youtubeUrl=ve(()=>`https://www.youtube.com/results?search_query=${encodeURIComponent(`${this.suggestion().artist} ${this.suggestion().title}`)}`);lyricsUrl=ve(()=>{let n=this.suggestion(),e=i=>i.toLowerCase().replace(/&/g,"and").replace(/\s+/g,"-").replace(/[^a-z0-9-]/g,"");return`https://genius.com/${e(n.artist)}-${e(n.title)}-lyrics`});onArtError(){this.artFailed.set(!0)}copyToClipboard(){let n=this.suggestion(),e=`${n.artist} \u2013 ${n.title}`;navigator.clipboard.writeText(e).then(()=>this.snackBar.open(`Copied: ${e}`,void 0,{duration:2e3}),()=>this.snackBar.open("Could not copy to clipboard","Dismiss",{duration:4e3}))}onYouTubeClick(){let n=this.suggestion();this.sessionService.logTrackEvent("track-youtube",n.artist,n.album??null,n.title,n.durationSeconds??null).subscribe({error:()=>{}})}addToClementine(){let n=this.suggestion();if(!n.filePath||this.addingToPlaylist())return;this.addingToPlaylist.set(!0);let e=Date.now(),i=()=>{let r=Date.now()-e;setTimeout(()=>this.addingToPlaylist.set(!1),Math.max(0,1e3-r))};this.playlistService.addToPlaylist([n.filePath]).subscribe({next:()=>{this.snackBar.open(`Added to Clementine: ${n.artist} \u2013 ${n.title}`,void 0,{duration:2e3}),this.sessionService.logTrackEvent("track-added",n.artist,n.album??null,n.title,n.durationSeconds??null).subscribe({error:()=>{}}),i()},error:()=>{this.snackBar.open("Could not add to Clementine playlist","Dismiss",{duration:4e3}),i()}})}static \u0275fac=function(e){return new(e||t)(re(Cu),re(pa),re(Zi))};static \u0275cmp=S({type:t,selectors:[["app-suggestion-card"]],inputs:{suggestion:[1,"suggestion"],clementineUnavailable:[1,"clementineUnavailable"]},decls:18,vars:15,consts:[[1,"tile"],[1,"tile-art"],[1,"art-img",3,"src","alt"],[1,"art-placeholder"],["mat-icon-button","",1,"art-overlay-btn"],[1,"tile-info"],[1,"tile-title"],[1,"tile-artist"],[1,"tile-album"],[1,"tile-footer"],["target","_blank","rel","noopener noreferrer",1,"footer-action","footer-action--link",3,"href"],["mat-icon-button","",1,"footer-action","footer-action--btn",3,"disabled"],["target","_blank","rel","noopener noreferrer",1,"footer-action","footer-action--lyrics",3,"click","href"],[1,"lyrics-icon"],[1,"art-img",3,"error","src","alt"],["aria-hidden","true"],["mat-icon-button","",1,"art-overlay-btn",3,"click"],["target","_blank","rel","noopener noreferrer",1,"footer-action","footer-action--link",3,"click","href"],["src","/icons/youtube.svg","alt","","aria-hidden","true",1,"footer-icon"],["mat-icon-button","",1,"footer-action","footer-action--btn",3,"click","disabled"],["src","/icons/clementine_addmore.png","alt","","aria-hidden","true",1,"footer-icon"]],template:function(e,i){e&1&&(f(0,"div",0)(1,"div",1),k(2,I1,1,2,"img",2)(3,S1,3,0,"div",3),k(4,k1,3,1,"button",4),p(),f(5,"div",5)(6,"span",6),v(7),p(),f(8,"span",7),v(9),p(),f(10,"span",8),v(11),p()(),f(12,"div",9),k(13,T1,4,2,"a",10),k(14,A1,2,2,"button",11),f(15,"a",12),w("click",function(o){return o.stopPropagation()}),f(16,"mat-icon",13),v(17,"lyrics"),p()()()()),e&2&&(R("tile--local",i.suggestion().inLocalLibrary)("tile--discovery",!i.suggestion().inLocalLibrary&&!i.clementineUnavailable()),h(2),T(i.hasArt()?2:3),h(2),T(i.suggestion().inLocalLibrary?4:-1),h(3),te(i.suggestion().title),h(2),te(i.suggestion().artist),h(),mt("visibility",i.suggestion().album?"visible":"hidden"),h(),Oe(" ",i.suggestion().album||"\xA0"," "),h(2),T(i.suggestion().inLocalLibrary?-1:13),h(),T(i.suggestion().inLocalLibrary&&!i.clementineUnavailable()?14:-1),h(),E("href",i.lyricsUrl(),is),N("aria-label","Find lyrics for "+i.suggestion().title+" by "+i.suggestion().artist+" on Genius"))},dependencies:[ut,dt,ht,It],styles:[".tile[_ngcontent-%COMP%]{width:100%;height:100%;display:flex;flex-direction:column;border-radius:10px;overflow:hidden;background:var(--reco-surface-1);border:2px solid var(--reco-accent);transition:transform .18s ease,box-shadow .18s ease;cursor:default}.tile--local[_ngcontent-%COMP%]{box-shadow:0 0 0 0 var(--reco-accent-dim)}.tile--discovery[_ngcontent-%COMP%]{border-color:#c8006b47;box-shadow:0 0 0 0 var(--reco-accent-dim)}.tile--discovery[_ngcontent-%COMP%]   .tile-art[_ngcontent-%COMP%], .tile--discovery[_ngcontent-%COMP%]   .tile-info[_ngcontent-%COMP%]{opacity:.22}.tile[_ngcontent-%COMP%]:hover{transform:translateY(-3px);box-shadow:0 6px 20px var(--reco-accent-dim)}.tile[_ngcontent-%COMP%]:hover   .art-overlay-btn[_ngcontent-%COMP%]{opacity:1}.tile-art[_ngcontent-%COMP%]{position:relative;width:100%;aspect-ratio:1;overflow:hidden;background:var(--reco-surface-2);flex-shrink:0}.art-img[_ngcontent-%COMP%]{width:100%;height:100%;object-fit:cover;display:block}.art-placeholder[_ngcontent-%COMP%]{width:100%;height:100%;display:flex;align-items:center;justify-content:center;color:var(--reco-text-disabled)}.art-placeholder[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:48px;width:48px;height:48px}.art-overlay-btn[_ngcontent-%COMP%]{position:absolute;bottom:4px;left:4px;width:28px;height:28px;border-radius:6px;background:#0000008c;color:var(--reco-accent);opacity:0;transition:opacity .15s ease;--mdc-icon-button-icon-size: 14px;--mdc-icon-button-state-layer-size: 28px}.art-overlay-btn[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:14px;width:14px;height:14px}.tile-info[_ngcontent-%COMP%]{flex:1;display:flex;flex-direction:column;gap:2px;padding:8px 10px 4px;min-height:0}.tile-title[_ngcontent-%COMP%]{font-family:var(--reco-font);font-size:.8rem;font-weight:600;color:var(--reco-accent);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}.tile-artist[_ngcontent-%COMP%]{font-family:var(--reco-font);font-size:.72rem;color:var(--reco-text-muted);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}.tile-album[_ngcontent-%COMP%]{font-family:var(--reco-font);font-size:.68rem;color:var(--reco-text-disabled);font-style:italic;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}.tile-footer[_ngcontent-%COMP%]{display:flex;align-items:center;padding:2px 6px 6px;min-height:32px;gap:4px}.footer-action[_ngcontent-%COMP%]{display:flex;align-items:center;gap:4px;font-family:var(--reco-font);font-size:.68rem;font-weight:500;opacity:.6;transition:opacity .15s ease;text-decoration:none}.footer-action[_ngcontent-%COMP%]:hover{opacity:1}.footer-action--link[_ngcontent-%COMP%]{color:var(--reco-text-muted)}.footer-action--btn[_ngcontent-%COMP%]{color:var(--reco-accent);--mdc-icon-button-icon-size: 16px;--mdc-icon-button-state-layer-size: 28px}.footer-action--btn[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:16px;width:16px;height:16px}.footer-action--btn[disabled][_ngcontent-%COMP%]{opacity:.25}.footer-icon[_ngcontent-%COMP%]{width:16px;height:16px;flex-shrink:0}.footer-action--lyrics[_ngcontent-%COMP%]{margin-left:auto;color:var(--reco-accent);display:flex;align-items:center;opacity:.6;transition:opacity .15s ease}.footer-action--lyrics[_ngcontent-%COMP%]:hover{opacity:1}.lyrics-icon[_ngcontent-%COMP%]{font-size:16px;width:16px;height:16px}"]})};var R1=(t,n)=>n.title+n.artist;function O1(t,n){t&1&&(f(0,"div",4),L(1,"span")(2,"span")(3,"span")(4,"span"),p())}function N1(t,n){if(t&1){let e=se();f(0,"button",9),w("click",function(){V(e);let r=b();return B(r.addAllToClementine())}),L(1,"img",10),v(2),p()}if(t&2){let e=b();E("disabled",e.addingAll()),N("aria-label","Add all "+e.localFilePaths().length+" local tracks to Clementine playlist"),h(2),Oe(" Add ",e.localFilePaths().length," to Clementine ")}}function F1(t,n){if(t&1&&(f(0,"div",6)(1,"span"),v(2),p()()),t&2){let e=b();h(2),te(e.loadingLabel())}}function P1(t,n){t&1&&(f(0,"div",7)(1,"mat-icon",2),v(2,"warning_amber"),p(),f(3,"span"),v(4,"Suggestions unavailable right now."),p()())}function L1(t,n){if(t&1&&(f(0,"div",8)(1,"mat-icon",2),v(2,"search_off"),p(),f(3,"span"),v(4),p()()),t&2){let e=b();h(4),te(e.message())}}function V1(t,n){if(t&1&&(f(0,"div",12),L(1,"app-suggestion-card",14),p()),t&2){let e=n.$implicit,i=b(2);h(),E("suggestion",e)("clementineUnavailable",i.clementineUnavailable())}}function B1(t,n){if(t&1&&(f(0,"p",13),v(1),p()),t&2){let e=b(2);h(),te(e.message())}}function j1(t,n){if(t&1&&(f(0,"div",11),ot(1,V1,2,2,"div",12,R1),p(),k(3,B1,2,1,"p",13)),t&2){let e=b();h(),at(e.suggestions()),h(2),T(e.message()?3:-1)}}var xu=class t{constructor(n,e,i){this.playlistService=n;this.snackBar=e;this.sessionService=i}suggestions=ye([]);loading=ye(!1);error=ye(!1);message=ye(null);loadingLabel=ye("Searching your library\u2026");clementineUnavailable=ye(!1);addingAll=C(!1);localTracks=ve(()=>this.suggestions().filter(n=>n.inLocalLibrary&&n.filePath));localFilePaths=ve(()=>this.localTracks().map(n=>n.filePath));addAllToClementine(){let n=this.localTracks(),e=this.localFilePaths();if(e.length===0||this.addingAll())return;this.addingAll.set(!0);let i=Date.now(),r=()=>{let o=Date.now()-i;setTimeout(()=>this.addingAll.set(!1),Math.max(0,1e3-o))};this.playlistService.addToPlaylist(e).subscribe({next:()=>{this.snackBar.open(`Added ${e.length} track(s) to Clementine`,void 0,{duration:2500});for(let o of n)this.sessionService.logTrackEvent("track-added",o.artist,o.album??null,o.title,o.durationSeconds??null).subscribe({error:()=>{}});r()},error:()=>{this.snackBar.open("Could not add tracks to Clementine","Dismiss",{duration:4e3}),r()}})}static \u0275fac=function(e){return new(e||t)(re(pa),re(Cu),re(Zi))};static \u0275cmp=S({type:t,selectors:[["app-suggestions-panel"]],inputs:{suggestions:[1,"suggestions"],loading:[1,"loading"],error:[1,"error"],message:[1,"message"],loadingLabel:[1,"loadingLabel"],clementineUnavailable:[1,"clementineUnavailable"]},decls:12,vars:3,consts:[["aria-label","Track suggestions",1,"suggestions-panel"],[1,"panel-header"],["aria-hidden","true"],[1,"panel-title"],["role","status","aria-label","Loading suggestions",1,"music-bars"],["mat-stroked-button","",1,"add-all-btn",3,"disabled"],["aria-live","polite",1,"panel-state","panel-state--loading"],["role","alert",1,"panel-state","panel-state--error"],[1,"panel-state","panel-state--empty"],["mat-stroked-button","",1,"add-all-btn",3,"click","disabled"],["src","/icons/clementine_addmore.png","alt","","aria-hidden","true",1,"add-all-icon"],["role","list",1,"track-list"],["role","listitem"],[1,"panel-note"],[3,"suggestion","clementineUnavailable"]],template:function(e,i){e&1&&(f(0,"section",0)(1,"div",1)(2,"mat-icon",2),v(3,"queue_music"),p(),f(4,"span",3),v(5,"What I hear in your words"),p(),k(6,O1,5,0,"div",4),k(7,N1,3,3,"button",5),p(),k(8,F1,3,1,"div",6)(9,P1,5,0,"div",7)(10,L1,5,1,"div",8)(11,j1,4,1),p()),e&2&&(h(6),T(i.loading()?6:-1),h(),T(!i.clementineUnavailable()&&i.localFilePaths().length>0?7:-1),h(),T(i.loading()&&i.suggestions().length===0?8:i.error()?9:i.suggestions().length===0&&i.message()?10:i.suggestions().length>0?11:-1))},dependencies:[ut,dt,ht,Pn,Du],styles:["[_nghost-%COMP%]{display:block;background:var(--reco-surface-0);flex-shrink:0}.suggestions-panel[_ngcontent-%COMP%]{padding:12px 16px 14px}.panel-header[_ngcontent-%COMP%]{display:flex;align-items:center;gap:6px;margin-bottom:12px;color:var(--reco-text);font-family:var(--reco-font);font-size:.84rem;font-weight:700;letter-spacing:.08em;text-transform:uppercase}.panel-title[_ngcontent-%COMP%]{flex:1;background:linear-gradient(90deg,var(--reco-primary),var(--reco-accent));-webkit-background-clip:text;background-clip:text;-webkit-text-fill-color:transparent;color:transparent}.music-bars[_ngcontent-%COMP%]{display:inline-flex;align-items:flex-end;gap:2px;height:14px;margin-left:4px}.music-bars[_ngcontent-%COMP%]   span[_ngcontent-%COMP%]{display:block;width:3px;background:var(--reco-accent);border-radius:1px;animation:_ngcontent-%COMP%_bar-dance .9s ease-in-out infinite}.music-bars[_ngcontent-%COMP%]   span[_ngcontent-%COMP%]:nth-child(1){animation-delay:0s}.music-bars[_ngcontent-%COMP%]   span[_ngcontent-%COMP%]:nth-child(2){animation-delay:.2s}.music-bars[_ngcontent-%COMP%]   span[_ngcontent-%COMP%]:nth-child(3){animation-delay:.4s}.music-bars[_ngcontent-%COMP%]   span[_ngcontent-%COMP%]:nth-child(4){animation-delay:.6s}@keyframes _ngcontent-%COMP%_bar-dance{0%,to{height:3px}50%{height:14px}}.add-all-btn[_ngcontent-%COMP%]{--mat-button-outlined-label-text-color: var(--reco-accent);--mat-button-outlined-outline-color: var(--reco-accent);font-family:var(--reco-font);font-size:.72rem;font-weight:500;height:28px;line-height:28px;padding:0 10px;color:var(--reco-accent);border-color:var(--reco-accent)!important}.add-all-btn[_ngcontent-%COMP%]   .add-all-icon[_ngcontent-%COMP%]{width:15px;height:15px;margin-right:4px;flex-shrink:0;vertical-align:middle}.add-all-btn[disabled][_ngcontent-%COMP%]{opacity:.4}.panel-state[_ngcontent-%COMP%]{display:flex;align-items:center;gap:8px;padding:10px 4px;font-family:var(--reco-font);font-size:.875rem;color:var(--reco-text-muted)}.panel-state--error[_ngcontent-%COMP%]{color:var(--reco-error)}.panel-state--loading[_ngcontent-%COMP%]{font-style:italic;color:var(--reco-primary)}.track-list[_ngcontent-%COMP%]{display:grid;grid-template-columns:repeat(auto-fill,minmax(200px,1fr));gap:12px}.panel-note[_ngcontent-%COMP%]{margin:10px 4px 0;font-family:var(--reco-font);font-size:.72rem;font-style:italic;color:var(--reco-text-muted)}"]})};var H1=["trigger"],U1=["panel"],z1=[[["mat-select-trigger"]],"*"],$1=["mat-select-trigger","*"];function W1(t,n){if(t&1&&(f(0,"span",4),v(1),p()),t&2){let e=b();h(),te(e.placeholder)}}function G1(t,n){t&1&&oe(0)}function Y1(t,n){if(t&1&&(f(0,"span",11),v(1),p()),t&2){let e=b(2);h(),te(e.triggerValue)}}function q1(t,n){if(t&1&&(f(0,"span",5),k(1,G1,1,0)(2,Y1,2,1,"span",11),p()),t&2){let e=b();h(),T(e.customTrigger?1:2)}}function Z1(t,n){if(t&1){let e=se();f(0,"div",12,1),w("keydown",function(r){V(e);let o=b();return B(o._handleKeydown(r))}),oe(2,1),p()}if(t&2){let e=b();st(e.panelClass),R("mat-select-panel-animations-enabled",!e._animationsDisabled)("mat-primary",(e._parentFormField==null?null:e._parentFormField.color)==="primary")("mat-accent",(e._parentFormField==null?null:e._parentFormField.color)==="accent")("mat-warn",(e._parentFormField==null?null:e._parentFormField.color)==="warn")("mat-undefined",!(e._parentFormField!=null&&e._parentFormField.color)),N("id",e.id+"-panel")("aria-multiselectable",e.multiple)("aria-label",e.ariaLabel||null)("aria-labelledby",e._getPanelAriaLabelledby())}}var K1=new y("mat-select-scroll-strategy",{providedIn:"root",factory:()=>{let t=c(W);return()=>Kn(t)}}),Q1=new y("MAT_SELECT_CONFIG"),X1=new y("MatSelectTrigger"),kg=class{source;value;constructor(n,e){this.source=n,this.value=e}},bx=(()=>{class t{_viewportRuler=c(mi);_changeDetectorRef=c(be);_elementRef=c(P);_dir=c(ze,{optional:!0});_idGenerator=c(De);_renderer=c(Re);_parentFormField=c(Ks,{optional:!0});ngControl=c(Fn,{self:!0,optional:!0});_liveAnnouncer=c(As);_defaultOptions=c(Q1,{optional:!0});_animationsDisabled=Ee();_popoverLocation;_initialized=new M;_cleanupDetach;options;optionGroups;customTrigger;_positions=[{originX:"start",originY:"bottom",overlayX:"start",overlayY:"top"},{originX:"end",originY:"bottom",overlayX:"end",overlayY:"top"},{originX:"start",originY:"top",overlayX:"start",overlayY:"bottom",panelClass:"mat-mdc-select-panel-above"},{originX:"end",originY:"top",overlayX:"end",overlayY:"bottom",panelClass:"mat-mdc-select-panel-above"}];_scrollOptionIntoView(e){let i=this.options.toArray()[e];if(i){let r=this.panel.nativeElement,o=ux(e,this.options,this.optionGroups),a=i._getHostElement();e===0&&o===1?r.scrollTop=0:r.scrollTop=fx(a.offsetTop,a.offsetHeight,r.scrollTop,r.offsetHeight)}}_positioningSettled(){this._scrollOptionIntoView(this._keyManager.activeItemIndex||0)}_getChangeEvent(e){return new kg(this,e)}_scrollStrategyFactory=c(K1);_panelOpen=!1;_compareWith=(e,i)=>e===i;_uid=this._idGenerator.getId("mat-select-");_triggerAriaLabelledBy=null;_previousControl;_destroy=new M;_errorStateTracker;stateChanges=new M;disableAutomaticLabeling=!0;userAriaDescribedBy;_selectionModel;_keyManager;_preferredOverlayOrigin;_overlayWidth;_onChange=()=>{};_onTouched=()=>{};_valueId=this._idGenerator.getId("mat-select-value-");_scrollStrategy;_overlayPanelClass=this._defaultOptions?.overlayPanelClass||"";get focused(){return this._focused||this._panelOpen}_focused=!1;controlType="mat-select";trigger;panel;_overlayDir;panelClass;disabled=!1;get disableRipple(){return this._disableRipple()}set disableRipple(e){this._disableRipple.set(e)}_disableRipple=C(!1);tabIndex=0;get hideSingleSelectionIndicator(){return this._hideSingleSelectionIndicator}set hideSingleSelectionIndicator(e){this._hideSingleSelectionIndicator=e,this._syncParentProperties()}_hideSingleSelectionIndicator=this._defaultOptions?.hideSingleSelectionIndicator??!1;get placeholder(){return this._placeholder}set placeholder(e){this._placeholder=e,this.stateChanges.next()}_placeholder;get required(){return this._required??this.ngControl?.control?.hasValidator(na.required)??!1}set required(e){this._required=e,this.stateChanges.next()}_required;get multiple(){return this._multiple}set multiple(e){this._selectionModel,this._multiple=e}_multiple=!1;disableOptionCentering=this._defaultOptions?.disableOptionCentering??!1;get compareWith(){return this._compareWith}set compareWith(e){this._compareWith=e,this._selectionModel&&this._initializeSelection()}get value(){return this._value}set value(e){this._assignValue(e)&&this._onChange(e)}_value;ariaLabel="";ariaLabelledby;get errorStateMatcher(){return this._errorStateTracker.matcher}set errorStateMatcher(e){this._errorStateTracker.matcher=e}typeaheadDebounceInterval;sortComparator;get id(){return this._id}set id(e){this._id=e||this._uid,this.stateChanges.next()}_id;get errorState(){return this._errorStateTracker.errorState}set errorState(e){this._errorStateTracker.errorState=e}panelWidth=this._defaultOptions&&typeof this._defaultOptions.panelWidth<"u"?this._defaultOptions.panelWidth:"auto";canSelectNullableOptions=this._defaultOptions?.canSelectNullableOptions??!1;optionSelectionChanges=fr(()=>{let e=this.options;return e?e.changes.pipe(Ge(e),jn(()=>_t(...e.map(i=>i.onSelectionChange)))):this._initialized.pipe(jn(()=>this.optionSelectionChanges))});openedChange=new A;_openedStream=this.openedChange.pipe(Fe(e=>e),xe(()=>{}));_closedStream=this.openedChange.pipe(Fe(e=>!e),xe(()=>{}));selectionChange=new A;valueChange=new A;constructor(){let e=c(du),i=c(zs,{optional:!0}),r=c(Kr,{optional:!0}),o=c(new on("tabindex"),{optional:!0}),a=c(Is,{optional:!0});this.ngControl&&(this.ngControl.valueAccessor=this),this._defaultOptions?.typeaheadDebounceInterval!=null&&(this.typeaheadDebounceInterval=this._defaultOptions.typeaheadDebounceInterval),this._errorStateTracker=new la(e,this.ngControl,r,i,this.stateChanges),this._scrollStrategy=this._scrollStrategyFactory(),this.tabIndex=o==null?0:parseInt(o)||0,this._popoverLocation=a?.usePopover===!1?null:"inline",this.id=this.id}ngOnInit(){this._selectionModel=new Xr(this.multiple),this.stateChanges.next(),this._viewportRuler.change().pipe(Se(this._destroy)).subscribe(()=>{this.panelOpen&&(this._overlayWidth=this._getOverlayWidth(this._preferredOverlayOrigin),this._changeDetectorRef.detectChanges())})}ngAfterContentInit(){this._initialized.next(),this._initialized.complete(),this._initKeyManager(),this._selectionModel.changed.pipe(Se(this._destroy)).subscribe(e=>{e.added.forEach(i=>i.select()),e.removed.forEach(i=>i.deselect())}),this.options.changes.pipe(Ge(null),Se(this._destroy)).subscribe(()=>{this._resetOptions(),this._initializeSelection()})}ngDoCheck(){let e=this._getTriggerAriaLabelledby(),i=this.ngControl;if(e!==this._triggerAriaLabelledBy){let r=this._elementRef.nativeElement;this._triggerAriaLabelledBy=e,e?r.setAttribute("aria-labelledby",e):r.removeAttribute("aria-labelledby")}i&&(this._previousControl!==i.control&&(this._previousControl!==void 0&&i.disabled!==null&&i.disabled!==this.disabled&&(this.disabled=i.disabled),this._previousControl=i.control),this.updateErrorState())}ngOnChanges(e){(e.disabled||e.userAriaDescribedBy)&&this.stateChanges.next(),e.typeaheadDebounceInterval&&this._keyManager&&this._keyManager.withTypeAhead(this.typeaheadDebounceInterval),e.panelClass&&this.panelClass instanceof Set&&(this.panelClass=Array.from(this.panelClass))}ngOnDestroy(){this._cleanupDetach?.(),this._keyManager?.destroy(),this._destroy.next(),this._destroy.complete(),this.stateChanges.complete(),this._clearFromModal()}toggle(){this.panelOpen?this.close():this.open()}open(){this._canOpen()&&(this._parentFormField&&(this._preferredOverlayOrigin=this._parentFormField.getConnectedOverlayOrigin()),this._cleanupDetach?.(),this._overlayWidth=this._getOverlayWidth(this._preferredOverlayOrigin),this._applyModalPanelOwnership(),this._panelOpen=!0,this._overlayDir.positionChange.pipe(bt(1)).subscribe(()=>{this._changeDetectorRef.detectChanges(),this._positioningSettled()}),this._overlayDir.attachOverlay(),this._keyManager.withHorizontalOrientation(null),this._highlightCorrectOption(),this._changeDetectorRef.markForCheck(),this.stateChanges.next(),Promise.resolve().then(()=>this.openedChange.emit(!0)))}_trackedModal=null;_applyModalPanelOwnership(){let e=this._elementRef.nativeElement.closest('body > .cdk-overlay-container [aria-modal="true"]');if(!e)return;let i=`${this.id}-panel`;this._trackedModal&&Pd(this._trackedModal,"aria-owns",i),Ph(e,"aria-owns",i),this._trackedModal=e}_clearFromModal(){if(!this._trackedModal)return;let e=`${this.id}-panel`;Pd(this._trackedModal,"aria-owns",e),this._trackedModal=null}close(){this._panelOpen&&(this._panelOpen=!1,this._exitAndDetach(),this._keyManager.withHorizontalOrientation(this._isRtl()?"rtl":"ltr"),this._changeDetectorRef.markForCheck(),this._onTouched(),this.stateChanges.next(),Promise.resolve().then(()=>this.openedChange.emit(!1)))}_exitAndDetach(){if(this._animationsDisabled||!this.panel){this._detachOverlay();return}this._cleanupDetach?.(),this._cleanupDetach=()=>{i(),clearTimeout(r),this._cleanupDetach=void 0};let e=this.panel.nativeElement,i=this._renderer.listen(e,"animationend",o=>{o.animationName==="_mat-select-exit"&&(this._cleanupDetach?.(),this._detachOverlay())}),r=setTimeout(()=>{this._cleanupDetach?.(),this._detachOverlay()},200);e.classList.add("mat-select-panel-exit")}_detachOverlay(){this._overlayDir.detachOverlay(),this._changeDetectorRef.markForCheck()}writeValue(e){this._assignValue(e)}registerOnChange(e){this._onChange=e}registerOnTouched(e){this._onTouched=e}setDisabledState(e){this.disabled=e,this._changeDetectorRef.markForCheck(),this.stateChanges.next()}get panelOpen(){return this._panelOpen}get selected(){return this.multiple?this._selectionModel?.selected||[]:this._selectionModel?.selected[0]}get triggerValue(){if(this.empty)return"";if(this._multiple){let e=this._selectionModel.selected.map(i=>i.viewValue);return this._isRtl()&&e.reverse(),e.join(", ")}return this._selectionModel.selected[0].viewValue}updateErrorState(){this._errorStateTracker.updateErrorState()}_isRtl(){return this._dir?this._dir.value==="rtl":!1}_handleKeydown(e){this.disabled||(this.panelOpen?this._handleOpenKeydown(e):this._handleClosedKeydown(e))}_handleClosedKeydown(e){let i=e.keyCode,r=i===40||i===38||i===37||i===39,o=i===13||i===32,a=this._keyManager;if(!a.isTyping()&&o&&!We(e)||(this.multiple||e.altKey)&&r)e.preventDefault(),this.open();else if(!this.multiple){let s=this.selected;a.onKeydown(e);let l=this.selected;l&&s!==l&&this._liveAnnouncer.announce(l.viewValue,1e4)}}_handleOpenKeydown(e){let i=this._keyManager,r=e.keyCode,o=r===40||r===38,a=i.isTyping();if(o&&e.altKey)e.preventDefault(),this.close();else if(!a&&(r===13||r===32)&&i.activeItem&&!We(e))e.preventDefault(),i.activeItem._selectViaInteraction();else if(!a&&this._multiple&&r===65&&e.ctrlKey){e.preventDefault();let s=this.options.some(l=>!l.disabled&&!l.selected);this.options.forEach(l=>{l.disabled||(s?l.select():l.deselect())})}else{let s=i.activeItemIndex;i.onKeydown(e),this._multiple&&o&&e.shiftKey&&i.activeItem&&i.activeItemIndex!==s&&i.activeItem._selectViaInteraction()}}_handleOverlayKeydown(e){e.keyCode===27&&!We(e)&&(e.preventDefault(),this.close())}_onFocus(){this.disabled||(this._focused=!0,this.stateChanges.next())}_onBlur(){this._focused=!1,this._keyManager?.cancelTypeahead(),!this.disabled&&!this.panelOpen&&(this._onTouched(),this._changeDetectorRef.markForCheck(),this.stateChanges.next())}get empty(){return!this._selectionModel||this._selectionModel.isEmpty()}_initializeSelection(){Promise.resolve().then(()=>{this.ngControl&&(this._value=this.ngControl.value),this._setSelectionByValue(this._value),this.stateChanges.next()})}_setSelectionByValue(e){if(this.options.forEach(i=>i.setInactiveStyles()),this._selectionModel.clear(),this.multiple&&e)Array.isArray(e),e.forEach(i=>this._selectOptionByValue(i)),this._sortValues();else{let i=this._selectOptionByValue(e);i?this._keyManager.updateActiveItem(i):this.panelOpen||this._keyManager.updateActiveItem(-1)}this._changeDetectorRef.markForCheck()}_selectOptionByValue(e){let i=this.options.find(r=>{if(this._selectionModel.isSelected(r))return!1;try{return(r.value!=null||this.canSelectNullableOptions)&&this._compareWith(r.value,e)}catch{return!1}});return i&&this._selectionModel.select(i),i}_assignValue(e){return e!==this._value||this._multiple&&Array.isArray(e)?(this.options&&this._setSelectionByValue(e),this._value=e,!0):!1}_skipPredicate=e=>this.panelOpen?!1:e.disabled;_getOverlayWidth(e){return this.panelWidth==="auto"?(e instanceof Yo?e.elementRef:e||this._elementRef).nativeElement.getBoundingClientRect().width:this.panelWidth===null?"":this.panelWidth}_syncParentProperties(){if(this.options)for(let e of this.options)e._changeDetectorRef.markForCheck()}_initKeyManager(){this._keyManager=new Os(this.options).withTypeAhead(this.typeaheadDebounceInterval).withVerticalOrientation().withHorizontalOrientation(this._isRtl()?"rtl":"ltr").withHomeAndEnd().withPageUpDown().withAllowedModifierKeys(["shiftKey"]).skipPredicate(this._skipPredicate),this._keyManager.tabOut.subscribe(()=>{this.panelOpen&&(!this.multiple&&this._keyManager.activeItem&&this._keyManager.activeItem._selectViaInteraction(),this.focus(),this.close())}),this._keyManager.change.subscribe(()=>{this._panelOpen&&this.panel?this._scrollOptionIntoView(this._keyManager.activeItemIndex||0):!this._panelOpen&&!this.multiple&&this._keyManager.activeItem&&this._keyManager.activeItem._selectViaInteraction()})}_resetOptions(){let e=_t(this.options.changes,this._destroy);this.optionSelectionChanges.pipe(Se(e)).subscribe(i=>{this._onSelect(i.source,i.isUserInput),i.isUserInput&&!this.multiple&&this._panelOpen&&(this.close(),this.focus())}),_t(...this.options.map(i=>i._stateChanges)).pipe(Se(e)).subscribe(()=>{this._changeDetectorRef.detectChanges(),this.stateChanges.next()})}_onSelect(e,i){let r=this._selectionModel.isSelected(e);!this.canSelectNullableOptions&&e.value==null&&!this._multiple?(e.deselect(),this._selectionModel.clear(),this.value!=null&&this._propagateChanges(e.value)):(r!==e.selected&&(e.selected?this._selectionModel.select(e):this._selectionModel.deselect(e)),i&&this._keyManager.setActiveItem(e),this.multiple&&(this._sortValues(),i&&this.focus())),r!==this._selectionModel.isSelected(e)&&this._propagateChanges(),this.stateChanges.next()}_sortValues(){if(this.multiple){let e=this.options.toArray();this._selectionModel.sort((i,r)=>this.sortComparator?this.sortComparator(i,r,e):e.indexOf(i)-e.indexOf(r)),this.stateChanges.next()}}_propagateChanges(e){let i;this.multiple?i=this.selected.map(r=>r.value):i=this.selected?this.selected.value:e,this._value=i,this.valueChange.emit(i),this._onChange(i),this.selectionChange.emit(this._getChangeEvent(i)),this._changeDetectorRef.markForCheck()}_highlightCorrectOption(){if(this._keyManager)if(this.empty){let e=-1;for(let i=0;i<this.options.length;i++)if(!this.options.get(i).disabled){e=i;break}this._keyManager.setActiveItem(e)}else this._keyManager.setActiveItem(this._selectionModel.selected[0])}_canOpen(){return!this._panelOpen&&!this.disabled&&this.options?.length>0&&!!this._overlayDir}focus(e){this._elementRef.nativeElement.focus(e)}_getPanelAriaLabelledby(){if(this.ariaLabel)return null;let e=this._parentFormField?.getLabelId()||null,i=e?e+" ":"";return this.ariaLabelledby?i+this.ariaLabelledby:e}_getAriaActiveDescendant(){return this.panelOpen&&this._keyManager&&this._keyManager.activeItem?this._keyManager.activeItem.id:null}_getTriggerAriaLabelledby(){if(this.ariaLabel)return null;let e=this._parentFormField?.getLabelId()||"";return this.ariaLabelledby&&(e+=" "+this.ariaLabelledby),e||(e=this._valueId),e}get describedByIds(){return this._elementRef.nativeElement.getAttribute("aria-describedby")?.split(" ")||[]}setDescribedByIds(e){let i=this._elementRef.nativeElement;e.length?i.setAttribute("aria-describedby",e.join(" ")):i.removeAttribute("aria-describedby")}onContainerClick(e){let i=pt(e);i&&(i.tagName==="MAT-OPTION"||i.classList.contains("cdk-overlay-backdrop")||i.closest(".mat-mdc-select-panel"))||(this.focus(),this.open())}get shouldLabelFloat(){return this.panelOpen||!this.empty||this.focused&&!!this.placeholder}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-select"]],contentQueries:function(i,r,o){if(i&1&&nn(o,X1,5)(o,fa,5)(o,Dg,5),i&2){let a;q(a=Z())&&(r.customTrigger=a.first),q(a=Z())&&(r.options=a),q(a=Z())&&(r.optionGroups=a)}},viewQuery:function(i,r){if(i&1&&_e(H1,5)(U1,5)(wd,5),i&2){let o;q(o=Z())&&(r.trigger=o.first),q(o=Z())&&(r.panel=o.first),q(o=Z())&&(r._overlayDir=o.first)}},hostAttrs:["role","combobox","aria-haspopup","listbox",1,"mat-mdc-select"],hostVars:21,hostBindings:function(i,r){i&1&&w("keydown",function(a){return r._handleKeydown(a)})("focus",function(){return r._onFocus()})("blur",function(){return r._onBlur()}),i&2&&(N("id",r.id)("tabindex",r.disabled?-1:r.tabIndex)("aria-controls",r.panelOpen?r.id+"-panel":null)("aria-expanded",r.panelOpen)("aria-label",r.ariaLabel||null)("aria-required",r.required.toString())("aria-disabled",r.disabled.toString())("aria-invalid",r.errorState)("aria-activedescendant",r._getAriaActiveDescendant()),R("mat-mdc-select-disabled",r.disabled)("mat-mdc-select-invalid",r.errorState)("mat-mdc-select-required",r.required)("mat-mdc-select-empty",r.empty)("mat-mdc-select-multiple",r.multiple)("mat-select-open",r.panelOpen))},inputs:{userAriaDescribedBy:[0,"aria-describedby","userAriaDescribedBy"],panelClass:"panelClass",disabled:[2,"disabled","disabled",U],disableRipple:[2,"disableRipple","disableRipple",U],tabIndex:[2,"tabIndex","tabIndex",e=>e==null?0:Mn(e)],hideSingleSelectionIndicator:[2,"hideSingleSelectionIndicator","hideSingleSelectionIndicator",U],placeholder:"placeholder",required:[2,"required","required",U],multiple:[2,"multiple","multiple",U],disableOptionCentering:[2,"disableOptionCentering","disableOptionCentering",U],compareWith:"compareWith",value:"value",ariaLabel:[0,"aria-label","ariaLabel"],ariaLabelledby:[0,"aria-labelledby","ariaLabelledby"],errorStateMatcher:"errorStateMatcher",typeaheadDebounceInterval:[2,"typeaheadDebounceInterval","typeaheadDebounceInterval",Mn],sortComparator:"sortComparator",id:"id",panelWidth:"panelWidth",canSelectNullableOptions:[2,"canSelectNullableOptions","canSelectNullableOptions",U]},outputs:{openedChange:"openedChange",_openedStream:"opened",_closedStream:"closed",selectionChange:"selectionChange",valueChange:"valueChange"},exportAs:["matSelect"],features:[Ie([{provide:Zs,useExisting:t},{provide:Cg,useExisting:t}]),je],ngContentSelectors:$1,decls:11,vars:10,consts:[["fallbackOverlayOrigin","cdkOverlayOrigin","trigger",""],["panel",""],["cdk-overlay-origin","",1,"mat-mdc-select-trigger",3,"click"],[1,"mat-mdc-select-value"],[1,"mat-mdc-select-placeholder","mat-mdc-select-min-line"],[1,"mat-mdc-select-value-text"],[1,"mat-mdc-select-arrow-wrapper"],[1,"mat-mdc-select-arrow"],["viewBox","0 0 24 24","width","24px","height","24px","focusable","false","aria-hidden","true"],["d","M7 10l5 5 5-5z"],["cdk-connected-overlay","","cdkConnectedOverlayHasBackdrop","","cdkConnectedOverlayBackdropClass","cdk-overlay-transparent-backdrop",3,"detach","backdropClick","overlayKeydown","cdkConnectedOverlayDisableClose","cdkConnectedOverlayPanelClass","cdkConnectedOverlayScrollStrategy","cdkConnectedOverlayOrigin","cdkConnectedOverlayPositions","cdkConnectedOverlayWidth","cdkConnectedOverlayFlexibleDimensions","cdkConnectedOverlayUsePopover"],[1,"mat-mdc-select-min-line"],["role","listbox","tabindex","-1",1,"mat-mdc-select-panel","mdc-menu-surface","mdc-menu-surface--open",3,"keydown"]],template:function(i,r){if(i&1&&(Ae(z1),f(0,"div",2,0),w("click",function(){return r.open()}),f(3,"div",3),k(4,W1,2,1,"span",4)(5,q1,3,1,"span",5),p(),f(6,"div",6)(7,"div",7),Dt(),f(8,"svg",8),L(9,"path",9),p()()()(),rt(10,Z1,3,16,"ng-template",10),w("detach",function(){return r.close()})("backdropClick",function(){return r.close()})("overlayKeydown",function(a){return r._handleOverlayKeydown(a)})),i&2){let o=Mt(1);h(3),N("id",r._valueId),h(),T(r.empty?4:5),h(6),E("cdkConnectedOverlayDisableClose",!0)("cdkConnectedOverlayPanelClass",r._overlayPanelClass)("cdkConnectedOverlayScrollStrategy",r._scrollStrategy)("cdkConnectedOverlayOrigin",r._preferredOverlayOrigin||o)("cdkConnectedOverlayPositions",r._positions)("cdkConnectedOverlayWidth",r._overlayWidth)("cdkConnectedOverlayFlexibleDimensions",!0)("cdkConnectedOverlayUsePopover",r._popoverLocation)}},dependencies:[Yo,wd],styles:[`@keyframes _mat-select-enter {
  from {
    opacity: 0;
    transform: scaleY(0.8);
  }
  to {
    opacity: 1;
    transform: none;
  }
}
@keyframes _mat-select-exit {
  from {
    opacity: 1;
  }
  to {
    opacity: 0;
  }
}
.mat-mdc-select {
  display: inline-block;
  width: 100%;
  outline: none;
  -moz-osx-font-smoothing: grayscale;
  -webkit-font-smoothing: antialiased;
  color: var(--mat-select-enabled-trigger-text-color, var(--mat-sys-on-surface));
  font-family: var(--mat-select-trigger-text-font, var(--mat-sys-body-large-font));
  line-height: var(--mat-select-trigger-text-line-height, var(--mat-sys-body-large-line-height));
  font-size: var(--mat-select-trigger-text-size, var(--mat-sys-body-large-size));
  font-weight: var(--mat-select-trigger-text-weight, var(--mat-sys-body-large-weight));
  letter-spacing: var(--mat-select-trigger-text-tracking, var(--mat-sys-body-large-tracking));
}

div.mat-mdc-select-panel {
  box-shadow: var(--mat-select-container-elevation-shadow, 0px 3px 1px -2px rgba(0, 0, 0, 0.2), 0px 2px 2px 0px rgba(0, 0, 0, 0.14), 0px 1px 5px 0px rgba(0, 0, 0, 0.12));
}

.mat-mdc-select-disabled {
  color: var(--mat-select-disabled-trigger-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-mdc-select-disabled .mat-mdc-select-placeholder {
  color: var(--mat-select-disabled-trigger-text-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}

.mat-mdc-select-trigger {
  display: inline-flex;
  align-items: center;
  cursor: pointer;
  position: relative;
  box-sizing: border-box;
  width: 100%;
}
.mat-mdc-select-disabled .mat-mdc-select-trigger {
  -webkit-user-select: none;
  user-select: none;
  cursor: default;
}

.mat-mdc-select-value {
  width: 100%;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.mat-mdc-select-value-text {
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.mat-mdc-select-arrow-wrapper {
  height: 24px;
  flex-shrink: 0;
  display: inline-flex;
  align-items: center;
}
.mat-form-field-appearance-fill .mdc-text-field--no-label .mat-mdc-select-arrow-wrapper {
  transform: none;
}

.mat-mdc-form-field .mat-mdc-select.mat-mdc-select-invalid .mat-mdc-select-arrow,
.mat-form-field-invalid:not(.mat-form-field-disabled) .mat-mdc-form-field-infix::after {
  color: var(--mat-select-invalid-arrow-color, var(--mat-sys-error));
}

.mat-mdc-select-arrow {
  width: 10px;
  height: 5px;
  position: relative;
  color: var(--mat-select-enabled-arrow-color, var(--mat-sys-on-surface-variant));
}
.mat-mdc-form-field.mat-focused .mat-mdc-select-arrow {
  color: var(--mat-select-focused-arrow-color, var(--mat-sys-primary));
}
.mat-mdc-form-field .mat-mdc-select.mat-mdc-select-disabled .mat-mdc-select-arrow {
  color: var(--mat-select-disabled-arrow-color, color-mix(in srgb, var(--mat-sys-on-surface) 38%, transparent));
}
.mat-select-open .mat-mdc-select-arrow {
  transform: rotate(180deg);
}
.mat-form-field-animations-enabled .mat-mdc-select-arrow {
  transition: transform 80ms linear;
}
.mat-mdc-select-arrow svg {
  fill: currentColor;
  position: absolute;
  top: 50%;
  left: 50%;
  transform: translate(-50%, -50%);
}
@media (forced-colors: active) {
  .mat-mdc-select-arrow svg {
    fill: CanvasText;
  }
  .mat-mdc-select-disabled .mat-mdc-select-arrow svg {
    fill: GrayText;
  }
}

div.mat-mdc-select-panel {
  width: 100%;
  max-height: 275px;
  outline: 0;
  overflow: auto;
  padding: 8px 0;
  box-sizing: border-box;
  transform-origin: top center;
  border-radius: 0 0 4px 4px;
  position: relative;
  background-color: var(--mat-select-panel-background-color, var(--mat-sys-surface-container));
}
.mat-mdc-select-panel-above div.mat-mdc-select-panel {
  border-radius: 4px 4px 0 0;
  transform-origin: bottom center;
}
@media (forced-colors: active) {
  div.mat-mdc-select-panel {
    outline: solid 1px;
  }
}

.mat-select-panel-animations-enabled {
  animation: _mat-select-enter 120ms cubic-bezier(0, 0, 0.2, 1);
}
.mat-select-panel-animations-enabled.mat-select-panel-exit {
  animation: _mat-select-exit 100ms linear;
}

.mat-mdc-select-placeholder {
  transition: color 400ms 133.3333333333ms cubic-bezier(0.25, 0.8, 0.25, 1);
  color: var(--mat-select-placeholder-text-color, var(--mat-sys-on-surface-variant));
}
.mat-mdc-form-field:not(.mat-form-field-animations-enabled) .mat-mdc-select-placeholder, ._mat-animation-noopable .mat-mdc-select-placeholder {
  transition: none;
}
.mat-form-field-hide-placeholder .mat-mdc-select-placeholder {
  color: transparent;
  -webkit-text-fill-color: transparent;
  transition: none;
  display: block;
}

.mat-mdc-form-field-type-mat-select:not(.mat-form-field-disabled) .mat-mdc-text-field-wrapper {
  cursor: pointer;
}
.mat-mdc-form-field-type-mat-select.mat-form-field-appearance-fill .mat-mdc-floating-label {
  max-width: calc(100% - 18px);
}
.mat-mdc-form-field-type-mat-select.mat-form-field-appearance-fill .mdc-floating-label--float-above {
  max-width: calc(100% / 0.75 - 24px);
}
.mat-mdc-form-field-type-mat-select.mat-form-field-appearance-outline .mdc-notched-outline__notch {
  max-width: calc(100% - 60px);
}
.mat-mdc-form-field-type-mat-select.mat-form-field-appearance-outline .mdc-text-field--label-floating .mdc-notched-outline__notch {
  max-width: calc(100% - 24px);
}

.mat-mdc-select-min-line:empty::before {
  content: " ";
  white-space: pre;
  width: 1px;
  display: inline-block;
  visibility: hidden;
}

.mat-form-field-appearance-fill .mat-mdc-select-arrow-wrapper {
  transform: var(--mat-select-arrow-transform, translateY(-8px));
}
`],encapsulation:2,changeDetection:0})}return t})();var vx=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[Lt,xg,he,Sn,Ln,xg]})}return t})();var eN=(t,n)=>n.id;function tN(t,n){if(t&1&&(f(0,"mat-icon",13),v(1,"location_on"),p(),f(2,"span"),v(3),p()),t&2){let e=b();h(3),te(e.locationLabel())}}function nN(t,n){if(t&1&&(f(0,"mat-option",15),v(1),p()),t&2){let e=n.$implicit;E("value",e.name),h(),te(e.name)}}function iN(t,n){if(t&1){let e=se();f(0,"mat-form-field",6)(1,"mat-select",14),w("selectionChange",function(r){V(e);let o=b();return B(o.promptSetChanged.emit(r.value))}),ot(2,nN,2,2,"mat-option",15,eN),p()()}if(t&2){let e=b();h(),E("value",e.activePromptSetName()),h(),at(e.promptSets())}}var wu=class t{locationLabel=ye(null);promptSets=ye([]);activePromptSetName=ye(null);memoryUsed=ye(0);memoryTotal=ye(0);sessionDisabled=ye(!1);promptSetChanged=Wt();bustMemoryClicked=Wt();openDiaryClicked=Wt();openSettingsClicked=Wt();memoryFill=ve(()=>this.memoryTotal()>0?this.memoryUsed()/this.memoryTotal():0);memoryHigh=ve(()=>this.memoryFill()>.8);static \u0275fac=function(e){return new(e||t)};static \u0275cmp=S({type:t,selectors:[["app-chat-header"]],inputs:{locationLabel:[1,"locationLabel"],promptSets:[1,"promptSets"],activePromptSetName:[1,"activePromptSetName"],memoryUsed:[1,"memoryUsed"],memoryTotal:[1,"memoryTotal"],sessionDisabled:[1,"sessionDisabled"]},outputs:{promptSetChanged:"promptSetChanged",bustMemoryClicked:"bustMemoryClicked",openDiaryClicked:"openDiaryClicked",openSettingsClicked:"openSettingsClicked"},decls:23,vars:12,consts:[[1,"chat-header"],["src","logo.png","alt","Reasonic",1,"header-logo"],[1,"chat-title-group"],[1,"chat-title"],[1,"chat-tagline"],["aria-label","Current location","aria-live","polite",1,"location-display"],["appearance","outline","subscriptSizing","dynamic",1,"prompt-set-selector"],["aria-label","Session memory usage",1,"memory-widget"],[1,"memory-label"],["role","progressbar",1,"memory-bar"],["mat-icon-button","","matTooltip","Clear session memory","aria-label","Clear session memory",1,"memory-bust-btn",3,"click","disabled"],["mat-icon-button","","matTooltip","Musical Diary","aria-label","Open musical diary",1,"diary-btn",3,"click"],["mat-icon-button","","matTooltip","Settings","aria-label","Open settings",1,"settings-btn",3,"click"],["aria-hidden","true"],["aria-label","Active prompt set",3,"selectionChange","value"],[3,"value"]],template:function(e,i){e&1&&(f(0,"header",0),L(1,"img",1),f(2,"div",2)(3,"span",3),v(4,"Reasonic"),p(),f(5,"p",4),v(6,"The music hiding in your mind"),p()(),f(7,"div",5),k(8,tN,4,1),p(),k(9,iN,4,1,"mat-form-field",6),f(10,"div",7)(11,"span",8),v(12),p(),L(13,"div",9),f(14,"button",10),w("click",function(){return i.bustMemoryClicked.emit()}),f(15,"mat-icon"),v(16,"delete_sweep"),p()()(),f(17,"button",11),w("click",function(){return i.openDiaryClicked.emit()}),f(18,"mat-icon"),v(19,"auto_stories"),p()(),f(20,"button",12),w("click",function(){return i.openSettingsClicked.emit()}),f(21,"mat-icon"),v(22,"settings"),p()()()),e&2&&(h(8),T(i.locationLabel()?8:-1),h(),T(i.promptSets().length>0?9:-1),h(),R("memory-widget--disabled",i.sessionDisabled()),h(2),te(i.sessionDisabled()?"0/0":i.memoryUsed()+"/"+i.memoryTotal()),h(),mt("--fill",i.sessionDisabled()?0:i.memoryFill()),R("memory-bar--high",i.memoryHigh()&&!i.sessionDisabled()),N("aria-valuenow",i.sessionDisabled()?0:i.memoryUsed())("aria-valuemax",i.sessionDisabled()?0:i.memoryTotal()),h(),E("disabled",i.sessionDisabled()))},dependencies:[ht,It,Ln,Ji,ut,dt,vx,bx,fa,er,Vn],styles:['[_nghost-%COMP%]{display:block;flex-shrink:0}.chat-header[_ngcontent-%COMP%]{display:flex;align-items:center;gap:8px;padding:14px 20px;background-color:var(--reco-surface-0);color:var(--reco-text);border-bottom:1px solid var(--reco-border);flex-shrink:0}.header-logo[_ngcontent-%COMP%]{height:38px;width:auto;object-fit:contain;border-radius:4px;flex-shrink:0}.chat-title-group[_ngcontent-%COMP%]{flex:1;display:flex;flex-direction:column;gap:1px}.chat-title[_ngcontent-%COMP%]{font-size:1.1rem;font-weight:600;font-family:var(--reco-font);letter-spacing:.01em;background:linear-gradient(90deg,var(--reco-primary),var(--reco-accent));-webkit-background-clip:text;background-clip:text;-webkit-text-fill-color:transparent;color:transparent}.chat-tagline[_ngcontent-%COMP%]{margin:0;font-size:.68rem;font-style:italic;font-family:var(--reco-font);color:var(--reco-text-muted);letter-spacing:.01em}.location-display[_ngcontent-%COMP%]{display:flex;align-items:center;gap:4px;font-size:.78rem;font-family:var(--reco-font);color:var(--reco-text-muted);letter-spacing:.02em;white-space:nowrap}.location-display[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:.95rem;width:.95rem;height:.95rem;color:var(--reco-primary)}.prompt-set-selector[_ngcontent-%COMP%]{width:140px;flex-shrink:0}.prompt-set-selector[_ngcontent-%COMP%]     .mat-mdc-form-field-infix{padding-top:4px!important;padding-bottom:4px!important;min-height:0}.prompt-set-selector[_ngcontent-%COMP%]     .mat-mdc-select-value{font-size:.78rem;font-family:var(--reco-font);color:var(--reco-text-muted)}.prompt-set-selector[_ngcontent-%COMP%]     .mdc-notched-outline__leading, .prompt-set-selector[_ngcontent-%COMP%]     .mdc-notched-outline__notch, .prompt-set-selector[_ngcontent-%COMP%]     .mdc-notched-outline__trailing{border-color:var(--reco-border)!important}.memory-widget[_ngcontent-%COMP%]{display:flex;align-items:center;gap:5px;margin-left:8px}.memory-label[_ngcontent-%COMP%]{font-size:.62rem;font-family:var(--reco-font);color:var(--reco-text-muted);white-space:nowrap;min-width:28px;text-align:right}.memory-bar[_ngcontent-%COMP%]{width:52px;height:4px;border-radius:2px;background:var(--reco-border);position:relative;overflow:hidden;flex-shrink:0}.memory-bar[_ngcontent-%COMP%]:after{content:"";position:absolute;inset:0;width:calc(var(--fill, 0) * 100%);border-radius:2px;background:var(--reco-primary);transition:width .4s ease,background .4s ease}.memory-bar--high[_ngcontent-%COMP%]:after{background:var(--reco-accent)}.memory-widget--disabled[_ngcontent-%COMP%]{opacity:.35;pointer-events:none}.memory-bust-btn[_ngcontent-%COMP%]{width:28px;height:28px;flex-shrink:0;align-self:center;display:inline-flex!important;align-items:center;justify-content:center;margin:0;padding:0;color:var(--reco-text-muted);--mdc-icon-button-state-layer-size: 28px;--mdc-icon-button-icon-size: 16px}.memory-bust-btn[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:16px;width:16px;height:16px;transition:color .2s ease}.memory-bust-btn[_ngcontent-%COMP%]:hover   mat-icon[_ngcontent-%COMP%]{color:var(--reco-accent)}.diary-btn[_ngcontent-%COMP%]{width:28px;height:28px;flex-shrink:0;align-self:center;display:inline-flex!important;align-items:center;justify-content:center;margin:0;padding:0;color:var(--reco-text-muted);--mdc-icon-button-state-layer-size: 28px;--mdc-icon-button-icon-size: 16px}.diary-btn[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:16px;width:16px;height:16px;transition:color .2s ease}.diary-btn[_ngcontent-%COMP%]:hover   mat-icon[_ngcontent-%COMP%]{color:var(--reco-accent)}.settings-btn[_ngcontent-%COMP%]{width:28px;height:28px;flex-shrink:0;align-self:center;display:inline-flex!important;align-items:center;justify-content:center;margin:0;padding:0;color:var(--reco-text-muted);--mdc-icon-button-state-layer-size: 28px;--mdc-icon-button-icon-size: 16px}.settings-btn[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:16px;width:16px;height:16px;transition:color .2s ease}.settings-btn[_ngcontent-%COMP%]:hover   mat-icon[_ngcontent-%COMP%]{color:var(--reco-primary)}'],changeDetection:0})};var rN=["mat-menu-item",""],oN=[[["mat-icon"],["","matMenuItemIcon",""]],"*"],aN=["mat-icon, [matMenuItemIcon]","*"];function sN(t,n){t&1&&(Dt(),f(0,"svg",2),L(1,"polygon",3),p())}var lN=["*"];function cN(t,n){if(t&1){let e=se();Le(0,"div",0),Li("click",function(){V(e);let r=b();return B(r.closed.emit("click"))})("animationstart",function(r){V(e);let o=b();return B(o._onAnimationStart(r.animationName))})("animationend",function(r){V(e);let o=b();return B(o._onAnimationDone(r.animationName))})("animationcancel",function(r){V(e);let o=b();return B(o._onAnimationDone(r.animationName))}),Le(1,"div",1),oe(2),He()()}if(t&2){let e=b();st(e._classList),R("mat-menu-panel-animations-disabled",e._animationsDisabled)("mat-menu-panel-exit-animation",e._panelAnimationState==="void")("mat-menu-panel-animating",e._isAnimating()),Ze("id",e.panelId),N("aria-label",e.ariaLabel||null)("aria-labelledby",e.ariaLabelledby||null)("aria-describedby",e.ariaDescribedby||null)}}var Ag=new y("MAT_MENU_PANEL"),eo=(()=>{class t{_elementRef=c(P);_document=c(K);_focusMonitor=c(qt);_parentMenu=c(Ag,{optional:!0});_changeDetectorRef=c(be);role="menuitem";disabled=!1;disableRipple=!1;_hovered=new M;_focused=new M;_highlighted=!1;_triggersSubmenu=!1;constructor(){c(Ne).load(un),this._parentMenu?.addItem?.(this)}focus(e,i){this._focusMonitor&&e?this._focusMonitor.focusVia(this._getHostElement(),e,i):this._getHostElement().focus(i),this._focused.next(this)}ngAfterViewInit(){this._focusMonitor&&this._focusMonitor.monitor(this._elementRef,!1)}ngOnDestroy(){this._focusMonitor&&this._focusMonitor.stopMonitoring(this._elementRef),this._parentMenu&&this._parentMenu.removeItem&&this._parentMenu.removeItem(this),this._hovered.complete(),this._focused.complete()}_getTabIndex(){return this.disabled?"-1":"0"}_getHostElement(){return this._elementRef.nativeElement}_checkDisabled(e){this.disabled&&(e.preventDefault(),e.stopPropagation())}_handleMouseEnter(){this._hovered.next(this)}getLabel(){let e=this._elementRef.nativeElement.cloneNode(!0),i=e.querySelectorAll("mat-icon, .material-icons");for(let r=0;r<i.length;r++)i[r].remove();return e.textContent?.trim()||""}_setHighlighted(e){this._highlighted=e,this._changeDetectorRef.markForCheck()}_setTriggersSubmenu(e){this._triggersSubmenu=e,this._changeDetectorRef.markForCheck()}_hasFocus(){return this._document&&this._document.activeElement===this._getHostElement()}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["","mat-menu-item",""]],hostAttrs:[1,"mat-mdc-menu-item","mat-focus-indicator"],hostVars:8,hostBindings:function(i,r){i&1&&w("click",function(a){return r._checkDisabled(a)})("mouseenter",function(){return r._handleMouseEnter()}),i&2&&(N("role",r.role)("tabindex",r._getTabIndex())("aria-disabled",r.disabled)("disabled",r.disabled||null),R("mat-mdc-menu-item-highlighted",r._highlighted)("mat-mdc-menu-item-submenu-trigger",r._triggersSubmenu))},inputs:{role:"role",disabled:[2,"disabled","disabled",U],disableRipple:[2,"disableRipple","disableRipple",U]},exportAs:["matMenuItem"],attrs:rN,ngContentSelectors:aN,decls:5,vars:3,consts:[[1,"mat-mdc-menu-item-text"],["matRipple","",1,"mat-mdc-menu-ripple",3,"matRippleDisabled","matRippleTrigger"],["viewBox","0 0 5 10","focusable","false","aria-hidden","true",1,"mat-mdc-menu-submenu-icon"],["points","0,0 5,5 0,10"]],template:function(i,r){i&1&&(Ae(oN),oe(0),f(1,"span",0),oe(2,1),p(),L(3,"div",1),k(4,sN,2,0,":svg:svg",2)),i&2&&(h(3),E("matRippleDisabled",r.disableRipple||r.disabled)("matRippleTrigger",r._getHostElement()),h(),T(r._triggersSubmenu?4:-1))},dependencies:[Qi],encapsulation:2,changeDetection:0})}return t})();var dN=new y("MatMenuContent");var uN=new y("mat-menu-default-options",{providedIn:"root",factory:()=>({overlapTrigger:!1,xPosition:"after",yPosition:"below",backdropClass:"cdk-overlay-transparent-backdrop"})}),Tg="_mat-menu-enter",Eu="_mat-menu-exit",tr=(()=>{class t{_elementRef=c(P);_changeDetectorRef=c(be);_injector=c(W);_keyManager;_xPosition;_yPosition;_firstItemFocusRef;_exitFallbackTimeout;_animationsDisabled=Ee();_allItems;_directDescendantItems=new oi;_classList={};_panelAnimationState="void";_animationDone=new M;_isAnimating=C(!1);parentMenu;direction;overlayPanelClass;backdropClass;ariaLabel;ariaLabelledby;ariaDescribedby;get xPosition(){return this._xPosition}set xPosition(e){this._xPosition=e,this.setPositionClasses()}get yPosition(){return this._yPosition}set yPosition(e){this._yPosition=e,this.setPositionClasses()}templateRef;items;lazyContent;overlapTrigger=!1;hasBackdrop;set panelClass(e){let i=this._previousPanelClass,r=I({},this._classList);i&&i.length&&i.split(" ").forEach(o=>{r[o]=!1}),this._previousPanelClass=e,e&&e.length&&(e.split(" ").forEach(o=>{r[o]=!0}),this._elementRef.nativeElement.className=""),this._classList=r}_previousPanelClass;get classList(){return this.panelClass}set classList(e){this.panelClass=e}closed=new A;close=this.closed;panelId=c(De).getId("mat-menu-panel-");constructor(){let e=c(uN);this.overlayPanelClass=e.overlayPanelClass||"",this._xPosition=e.xPosition,this._yPosition=e.yPosition,this.backdropClass=e.backdropClass,this.overlapTrigger=e.overlapTrigger,this.hasBackdrop=e.hasBackdrop}ngOnInit(){this.setPositionClasses()}ngAfterContentInit(){this._updateDirectDescendants(),this._keyManager=new Ns(this._directDescendantItems).withWrap().withTypeAhead().withHomeAndEnd(),this._keyManager.tabOut.subscribe(()=>this.closed.emit("tab")),this._directDescendantItems.changes.pipe(Ge(this._directDescendantItems),jn(e=>_t(...e.map(i=>i._focused)))).subscribe(e=>this._keyManager.updateActiveItem(e)),this._directDescendantItems.changes.subscribe(e=>{let i=this._keyManager;if(this._panelAnimationState==="enter"&&i.activeItem?._hasFocus()){let r=e.toArray(),o=Math.max(0,Math.min(r.length-1,i.activeItemIndex||0));r[o]&&!r[o].disabled?i.setActiveItem(o):i.setNextItemActive()}})}ngOnDestroy(){this._keyManager?.destroy(),this._directDescendantItems.destroy(),this.closed.complete(),this._firstItemFocusRef?.destroy(),clearTimeout(this._exitFallbackTimeout)}_hovered(){return this._directDescendantItems.changes.pipe(Ge(this._directDescendantItems),jn(i=>_t(...i.map(r=>r._hovered))))}addItem(e){}removeItem(e){}_handleKeydown(e){let i=e.keyCode,r=this._keyManager;switch(i){case 27:We(e)||(e.preventDefault(),this.closed.emit("keydown"));break;case 37:this.parentMenu&&this.direction==="ltr"&&this.closed.emit("keydown");break;case 39:this.parentMenu&&this.direction==="rtl"&&this.closed.emit("keydown");break;default:(i===38||i===40)&&r.setFocusOrigin("keyboard"),r.onKeydown(e);return}}focusFirstItem(e="program"){this._firstItemFocusRef?.destroy(),this._firstItemFocusRef=Xe(()=>{let i=this._resolvePanel();if(!i||!i.contains(document.activeElement)){let r=this._keyManager;r.setFocusOrigin(e).setFirstItemActive(),!r.activeItem&&i&&i.focus()}},{injector:this._injector})}resetActiveItem(){this._keyManager.setActiveItem(-1)}setElevation(e){}setPositionClasses(e=this.xPosition,i=this.yPosition){this._classList=le(I({},this._classList),{"mat-menu-before":e==="before","mat-menu-after":e==="after","mat-menu-above":i==="above","mat-menu-below":i==="below"}),this._changeDetectorRef.markForCheck()}_onAnimationDone(e){let i=e===Eu;(i||e===Tg)&&(i&&(clearTimeout(this._exitFallbackTimeout),this._exitFallbackTimeout=void 0),this._animationDone.next(i?"void":"enter"),this._isAnimating.set(!1))}_onAnimationStart(e){(e===Tg||e===Eu)&&this._isAnimating.set(!0)}_setIsOpen(e){if(this._panelAnimationState=e?"enter":"void",e){if(this._keyManager.activeItemIndex===0){let i=this._resolvePanel();i&&(i.scrollTop=0)}}else this._animationsDisabled||(this._exitFallbackTimeout=setTimeout(()=>this._onAnimationDone(Eu),200));this._animationsDisabled&&setTimeout(()=>{this._onAnimationDone(e?Tg:Eu)}),this._changeDetectorRef.markForCheck()}_updateDirectDescendants(){this._allItems.changes.pipe(Ge(this._allItems)).subscribe(e=>{this._directDescendantItems.reset(e.filter(i=>i._parentMenu===this)),this._directDescendantItems.notifyOnChanges()})}_resolvePanel(){let e=null;return this._directDescendantItems.length&&(e=this._directDescendantItems.first._getHostElement().closest('[role="menu"]')),e}static \u0275fac=function(i){return new(i||t)};static \u0275cmp=S({type:t,selectors:[["mat-menu"]],contentQueries:function(i,r,o){if(i&1&&nn(o,dN,5)(o,eo,5)(o,eo,4),i&2){let a;q(a=Z())&&(r.lazyContent=a.first),q(a=Z())&&(r._allItems=a),q(a=Z())&&(r.items=a)}},viewQuery:function(i,r){if(i&1&&_e(ft,5),i&2){let o;q(o=Z())&&(r.templateRef=o.first)}},hostVars:3,hostBindings:function(i,r){i&2&&N("aria-label",null)("aria-labelledby",null)("aria-describedby",null)},inputs:{backdropClass:"backdropClass",ariaLabel:[0,"aria-label","ariaLabel"],ariaLabelledby:[0,"aria-labelledby","ariaLabelledby"],ariaDescribedby:[0,"aria-describedby","ariaDescribedby"],xPosition:"xPosition",yPosition:"yPosition",overlapTrigger:[2,"overlapTrigger","overlapTrigger",U],hasBackdrop:[2,"hasBackdrop","hasBackdrop",e=>e==null?null:U(e)],panelClass:[0,"class","panelClass"],classList:"classList"},outputs:{closed:"closed",close:"close"},exportAs:["matMenu"],features:[Ie([{provide:Ag,useExisting:t}])],ngContentSelectors:lN,decls:1,vars:0,consts:[["tabindex","-1","role","menu",1,"mat-mdc-menu-panel",3,"click","animationstart","animationend","animationcancel","id"],[1,"mat-mdc-menu-content"]],template:function(i,r){i&1&&(Ae(),ls(0,cN,3,12,"ng-template"))},styles:[`mat-menu {
  display: none;
}

.mat-mdc-menu-content {
  margin: 0;
  padding: 8px 0;
  outline: 0;
}
.mat-mdc-menu-content,
.mat-mdc-menu-content .mat-mdc-menu-item .mat-mdc-menu-item-text {
  -moz-osx-font-smoothing: grayscale;
  -webkit-font-smoothing: antialiased;
  flex: 1;
  white-space: normal;
  font-family: var(--mat-menu-item-label-text-font, var(--mat-sys-label-large-font));
  line-height: var(--mat-menu-item-label-text-line-height, var(--mat-sys-label-large-line-height));
  font-size: var(--mat-menu-item-label-text-size, var(--mat-sys-label-large-size));
  letter-spacing: var(--mat-menu-item-label-text-tracking, var(--mat-sys-label-large-tracking));
  font-weight: var(--mat-menu-item-label-text-weight, var(--mat-sys-label-large-weight));
}

@keyframes _mat-menu-enter {
  from {
    opacity: 0;
    transform: scale(0.8);
  }
  to {
    opacity: 1;
    transform: none;
  }
}
@keyframes _mat-menu-exit {
  from {
    opacity: 1;
  }
  to {
    opacity: 0;
  }
}
.mat-mdc-menu-panel {
  min-width: 112px;
  max-width: 280px;
  overflow: auto;
  box-sizing: border-box;
  outline: 0;
  animation: _mat-menu-enter 120ms cubic-bezier(0, 0, 0.2, 1);
  border-radius: var(--mat-menu-container-shape, var(--mat-sys-corner-extra-small));
  background-color: var(--mat-menu-container-color, var(--mat-sys-surface-container));
  box-shadow: var(--mat-menu-container-elevation-shadow, 0px 3px 1px -2px rgba(0, 0, 0, 0.2), 0px 2px 2px 0px rgba(0, 0, 0, 0.14), 0px 1px 5px 0px rgba(0, 0, 0, 0.12));
  will-change: transform, opacity;
}
.mat-mdc-menu-panel.mat-menu-panel-exit-animation {
  animation: _mat-menu-exit 100ms 25ms linear forwards;
}
.mat-mdc-menu-panel.mat-menu-panel-animations-disabled {
  animation: none;
}
.mat-mdc-menu-panel.mat-menu-panel-animating {
  pointer-events: none;
}
.mat-mdc-menu-panel.mat-menu-panel-animating:has(.mat-mdc-menu-content:empty) {
  display: none;
}
@media (forced-colors: active) {
  .mat-mdc-menu-panel {
    outline: solid 1px;
  }
}
.mat-mdc-menu-panel .mat-divider {
  border-top-color: var(--mat-menu-divider-color, var(--mat-sys-surface-variant));
  margin-bottom: var(--mat-menu-divider-bottom-spacing, 8px);
  margin-top: var(--mat-menu-divider-top-spacing, 8px);
}

.mat-mdc-menu-item {
  display: flex;
  position: relative;
  align-items: center;
  justify-content: flex-start;
  overflow: hidden;
  padding: 0;
  cursor: pointer;
  width: 100%;
  text-align: left;
  box-sizing: border-box;
  color: inherit;
  font-size: inherit;
  background: none;
  text-decoration: none;
  margin: 0;
  min-height: 48px;
  padding-left: var(--mat-menu-item-leading-spacing, 12px);
  padding-right: var(--mat-menu-item-trailing-spacing, 12px);
  -webkit-user-select: none;
  user-select: none;
  cursor: pointer;
  outline: none;
  border: none;
  -webkit-tap-highlight-color: transparent;
}
.mat-mdc-menu-item::-moz-focus-inner {
  border: 0;
}
[dir=rtl] .mat-mdc-menu-item {
  padding-left: var(--mat-menu-item-trailing-spacing, 12px);
  padding-right: var(--mat-menu-item-leading-spacing, 12px);
}
.mat-mdc-menu-item:has(.material-icons, mat-icon, [matButtonIcon]) {
  padding-left: var(--mat-menu-item-with-icon-leading-spacing, 12px);
  padding-right: var(--mat-menu-item-with-icon-trailing-spacing, 12px);
}
[dir=rtl] .mat-mdc-menu-item:has(.material-icons, mat-icon, [matButtonIcon]) {
  padding-left: var(--mat-menu-item-with-icon-trailing-spacing, 12px);
  padding-right: var(--mat-menu-item-with-icon-leading-spacing, 12px);
}
.mat-mdc-menu-item, .mat-mdc-menu-item:visited, .mat-mdc-menu-item:link {
  color: var(--mat-menu-item-label-text-color, var(--mat-sys-on-surface));
}
.mat-mdc-menu-item .mat-icon-no-color,
.mat-mdc-menu-item .mat-mdc-menu-submenu-icon {
  color: var(--mat-menu-item-icon-color, var(--mat-sys-on-surface-variant));
}
.mat-mdc-menu-item[disabled] {
  cursor: default;
  opacity: 0.38;
}
.mat-mdc-menu-item[disabled]::after {
  display: block;
  position: absolute;
  content: "";
  top: 0;
  left: 0;
  bottom: 0;
  right: 0;
}
.mat-mdc-menu-item:focus {
  outline: 0;
}
.mat-mdc-menu-item .mat-icon {
  flex-shrink: 0;
  margin-right: var(--mat-menu-item-spacing, 12px);
  height: var(--mat-menu-item-icon-size, 24px);
  width: var(--mat-menu-item-icon-size, 24px);
}
[dir=rtl] .mat-mdc-menu-item {
  text-align: right;
}
[dir=rtl] .mat-mdc-menu-item .mat-icon {
  margin-right: 0;
  margin-left: var(--mat-menu-item-spacing, 12px);
}
.mat-mdc-menu-item:not([disabled]):hover {
  background-color: var(--mat-menu-item-hover-state-layer-color, color-mix(in srgb, var(--mat-sys-on-surface) calc(var(--mat-sys-hover-state-layer-opacity) * 100%), transparent));
}
.mat-mdc-menu-item:not([disabled]).cdk-program-focused, .mat-mdc-menu-item:not([disabled]).cdk-keyboard-focused, .mat-mdc-menu-item:not([disabled]).mat-mdc-menu-item-highlighted {
  background-color: var(--mat-menu-item-focus-state-layer-color, color-mix(in srgb, var(--mat-sys-on-surface) calc(var(--mat-sys-focus-state-layer-opacity) * 100%), transparent));
}
@media (forced-colors: active) {
  .mat-mdc-menu-item {
    margin-top: 1px;
  }
}

.mat-mdc-menu-submenu-icon {
  width: var(--mat-menu-item-icon-size, 24px);
  height: 10px;
  fill: currentColor;
  padding-left: var(--mat-menu-item-spacing, 12px);
}
[dir=rtl] .mat-mdc-menu-submenu-icon {
  padding-right: var(--mat-menu-item-spacing, 12px);
  padding-left: 0;
}
[dir=rtl] .mat-mdc-menu-submenu-icon polygon {
  transform: scaleX(-1);
  transform-origin: center;
}
@media (forced-colors: active) {
  .mat-mdc-menu-submenu-icon {
    fill: CanvasText;
  }
}

.mat-mdc-menu-item .mat-mdc-menu-ripple {
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  position: absolute;
  pointer-events: none;
}
`],encapsulation:2,changeDetection:0})}return t})(),fN=new y("mat-menu-scroll-strategy",{providedIn:"root",factory:()=>{let t=c(W);return()=>Kn(t)}});var ha=new WeakMap,mN=(()=>{class t{_canHaveBackdrop;_element=c(P);_viewContainerRef=c(wt);_menuItemInstance=c(eo,{optional:!0,self:!0});_dir=c(ze,{optional:!0});_focusMonitor=c(qt);_ngZone=c(j);_injector=c(W);_scrollStrategy=c(fN);_changeDetectorRef=c(be);_animationsDisabled=Ee();_portal;_overlayRef=null;_menuOpen=!1;_closingActionsSubscription=de.EMPTY;_menuCloseSubscription=de.EMPTY;_pendingRemoval;_parentMaterialMenu;_parentInnerPadding;_openedBy=void 0;get _menu(){return this._menuInternal}set _menu(e){e!==this._menuInternal&&(this._menuInternal=e,this._menuCloseSubscription.unsubscribe(),e&&(this._parentMaterialMenu,this._menuCloseSubscription=e.close.subscribe(i=>{this._destroyMenu(i),(i==="click"||i==="tab")&&this._parentMaterialMenu&&this._parentMaterialMenu.closed.emit(i)})),this._menuItemInstance?._setTriggersSubmenu(this._triggersSubmenu()))}_menuInternal=null;constructor(e){this._canHaveBackdrop=e;let i=c(Ag,{optional:!0});this._parentMaterialMenu=i instanceof tr?i:void 0}ngOnDestroy(){this._menu&&this._ownsMenu(this._menu)&&ha.delete(this._menu),this._pendingRemoval?.unsubscribe(),this._menuCloseSubscription.unsubscribe(),this._closingActionsSubscription.unsubscribe(),this._overlayRef&&(this._overlayRef.dispose(),this._overlayRef=null)}get menuOpen(){return this._menuOpen}get dir(){return this._dir&&this._dir.value==="rtl"?"rtl":"ltr"}_triggersSubmenu(){return!!(this._menuItemInstance&&this._parentMaterialMenu&&this._menu)}_closeMenu(){this._menu?.close.emit()}_openMenu(e){if(this._triggerIsAriaDisabled())return;let i=this._menu;if(this._menuOpen||!i)return;this._pendingRemoval?.unsubscribe();let r=ha.get(i);ha.set(i,this),r&&r!==this&&r._closeMenu();let o=this._createOverlay(i),a=o.getConfig(),s=a.positionStrategy;this._setPosition(i,s),this._canHaveBackdrop?a.hasBackdrop=i.hasBackdrop==null?!this._triggersSubmenu():i.hasBackdrop:a.hasBackdrop=i.hasBackdrop??!1,o.hasAttached()||(o.attach(this._getPortal(i)),i.lazyContent?.attach(this.menuData)),this._closingActionsSubscription=this._menuClosingActions().subscribe(()=>this._closeMenu()),i.parentMenu=this._triggersSubmenu()?this._parentMaterialMenu:void 0,i.direction=this.dir,e&&i.focusFirstItem(this._openedBy||"program"),this._setIsMenuOpen(!0),i instanceof tr&&(i._setIsOpen(!0),i._directDescendantItems.changes.pipe(Se(i.close)).subscribe(()=>{s.withLockedPosition(!1).reapplyLastPosition(),s.withLockedPosition(!0)}))}focus(e,i){this._focusMonitor&&e?this._focusMonitor.focusVia(this._element,e,i):this._element.nativeElement.focus(i)}_destroyMenu(e){let i=this._overlayRef,r=this._menu;!i||!this.menuOpen||(this._closingActionsSubscription.unsubscribe(),this._pendingRemoval?.unsubscribe(),r instanceof tr&&this._ownsMenu(r)?(this._pendingRemoval=r._animationDone.pipe(bt(1)).subscribe(()=>{i.detach(),ha.has(r)||r.lazyContent?.detach()}),r._setIsOpen(!1)):(i.detach(),r?.lazyContent?.detach()),r&&this._ownsMenu(r)&&ha.delete(r),this.restoreFocus&&(e==="keydown"||!this._openedBy||!this._triggersSubmenu())&&this.focus(this._openedBy),this._openedBy=void 0,this._setIsMenuOpen(!1))}_setIsMenuOpen(e){e!==this._menuOpen&&(this._menuOpen=e,this._menuOpen?this.menuOpened.emit():this.menuClosed.emit(),this._triggersSubmenu()&&this._menuItemInstance._setHighlighted(e),this._changeDetectorRef.markForCheck())}_createOverlay(e){if(!this._overlayRef){let i=this._getOverlayConfig(e);this._subscribeToPositions(e,i.positionStrategy),this._overlayRef=cn(this._injector,i),this._overlayRef.keydownEvents().subscribe(r=>{this._menu instanceof tr&&this._menu._handleKeydown(r)})}return this._overlayRef}_getOverlayConfig(e){return new ln({positionStrategy:Wi(this._injector,this._getOverlayOrigin()).withLockedPosition().withGrowAfterOpen().withTransformOriginOn(".mat-menu-panel, .mat-mdc-menu-panel"),backdropClass:e.backdropClass||"cdk-overlay-transparent-backdrop",panelClass:e.overlayPanelClass,scrollStrategy:this._scrollStrategy(),direction:this._dir||"ltr",disableAnimations:this._animationsDisabled})}_subscribeToPositions(e,i){e.setPositionClasses&&i.positionChanges.subscribe(r=>{this._ngZone.run(()=>{let o=r.connectionPair.overlayX==="start"?"after":"before",a=r.connectionPair.overlayY==="top"?"below":"above";e.setPositionClasses(o,a)})})}_setPosition(e,i){let[r,o]=e.xPosition==="before"?["end","start"]:["start","end"],[a,s]=e.yPosition==="above"?["bottom","top"]:["top","bottom"],[l,d]=[a,s],[u,m]=[r,o],_=0;if(this._triggersSubmenu()){if(m=r=e.xPosition==="before"?"start":"end",o=u=r==="end"?"start":"end",this._parentMaterialMenu){if(this._parentInnerPadding==null){let g=this._parentMaterialMenu.items.first;this._parentInnerPadding=g?g._getHostElement().offsetTop:0}_=a==="bottom"?this._parentInnerPadding:-this._parentInnerPadding}}else e.overlapTrigger||(l=a==="top"?"bottom":"top",d=s==="top"?"bottom":"top");i.withPositions([{originX:r,originY:l,overlayX:u,overlayY:a,offsetY:_},{originX:o,originY:l,overlayX:m,overlayY:a,offsetY:_},{originX:r,originY:d,overlayX:u,overlayY:s,offsetY:-_},{originX:o,originY:d,overlayX:m,overlayY:s,offsetY:-_}])}_menuClosingActions(){let e=this._getOutsideClickStream(this._overlayRef),i=this._overlayRef.detachments(),r=this._parentMaterialMenu?this._parentMaterialMenu.closed:Ue(),o=this._parentMaterialMenu?this._parentMaterialMenu._hovered().pipe(Fe(a=>this._menuOpen&&a!==this._menuItemInstance)):Ue();return _t(e,r,o,i)}_getPortal(e){return(!this._portal||this._portal.templateRef!==e.templateRef)&&(this._portal=new sn(e.templateRef,this._viewContainerRef)),this._portal}_ownsMenu(e){return ha.get(e)===this}_triggerIsAriaDisabled(){return U(this._element.nativeElement.getAttribute("aria-disabled"))}static \u0275fac=function(i){ss()};static \u0275dir=$({type:t})}return t})(),Mu=(()=>{class t extends mN{_cleanupTouchstart;_hoverSubscription=de.EMPTY;get _deprecatedMatMenuTriggerFor(){return this.menu}set _deprecatedMatMenuTriggerFor(e){this.menu=e}get menu(){return this._menu}set menu(e){this._menu=e}menuData;restoreFocus=!0;menuOpened=new A;onMenuOpen=this.menuOpened;menuClosed=new A;onMenuClose=this.menuClosed;constructor(){super(!0);let e=c(Re);this._cleanupTouchstart=e.listen(this._element.nativeElement,"touchstart",i=>{Wr(i)||(this._openedBy="touch")},{passive:!0})}triggersSubmenu(){return super._triggersSubmenu()}toggleMenu(){return this.menuOpen?this.closeMenu():this.openMenu()}openMenu(){this._openMenu(!0)}closeMenu(){this._closeMenu()}updatePosition(){this._overlayRef?.updatePosition()}ngAfterContentInit(){this._handleHover()}ngOnDestroy(){super.ngOnDestroy(),this._cleanupTouchstart(),this._hoverSubscription.unsubscribe()}_getOverlayOrigin(){return this._element}_getOutsideClickStream(e){return e.backdropClick()}_handleMousedown(e){$r(e)||(this._openedBy=e.button===0?"mouse":void 0,this.triggersSubmenu()&&e.preventDefault())}_handleKeydown(e){let i=e.keyCode;(i===13||i===32)&&(this._openedBy="keyboard"),this.triggersSubmenu()&&(i===39&&this.dir==="ltr"||i===37&&this.dir==="rtl")&&(this._openedBy="keyboard",this.openMenu())}_handleClick(e){this.triggersSubmenu()?(e.stopPropagation(),this.openMenu()):this.toggleMenu()}_handleHover(){this.triggersSubmenu()&&this._parentMaterialMenu&&(this._hoverSubscription=this._parentMaterialMenu._hovered().subscribe(e=>{e===this._menuItemInstance&&!e.disabled&&this._parentMaterialMenu?._panelAnimationState!=="void"&&(this._openedBy="mouse",this._openMenu(!1))}))}static \u0275fac=function(i){return new(i||t)};static \u0275dir=$({type:t,selectors:[["","mat-menu-trigger-for",""],["","matMenuTriggerFor",""]],hostAttrs:[1,"mat-mdc-menu-trigger"],hostVars:3,hostBindings:function(i,r){i&1&&w("click",function(a){return r._handleClick(a)})("mousedown",function(a){return r._handleMousedown(a)})("keydown",function(a){return r._handleKeydown(a)}),i&2&&N("aria-haspopup",r.menu?"menu":null)("aria-expanded",r.menuOpen)("aria-controls",r.menuOpen?r.menu==null?null:r.menu.panelId:null)},inputs:{_deprecatedMatMenuTriggerFor:[0,"mat-menu-trigger-for","_deprecatedMatMenuTriggerFor"],menu:[0,"matMenuTriggerFor","menu"],menuData:[0,"matMenuTriggerData","menuData"],restoreFocus:[0,"matMenuTriggerRestoreFocus","restoreFocus"]},outputs:{menuOpened:"menuOpened",onMenuOpen:"onMenuOpen",menuClosed:"menuClosed",onMenuClose:"onMenuClose"},exportAs:["matMenuTrigger"],features:[Ce]})}return t})();var Iu=(()=>{class t{static \u0275fac=function(i){return new(i||t)};static \u0275mod=Y({type:t});static \u0275inj=G({imports:[Xi,Lt,he,Sn]})}return t})();var Cx=[{value:"normal",label:"Normal"},{value:"poetic",label:"Poetic"},{value:"humorous",label:"Humorous"},{value:"cosmic",label:"Cosmic"},{value:"minimalist",label:"Minimalist"},{value:"romantic",label:"Romantic"},{value:"chaotic",label:"Chaotic"},{value:"noir",label:"Noir"},{value:"psychedelic",label:"Psychedelic"}];var pN=(t,n)=>n.value;function hN(t,n){if(t&1){let e=se();f(0,"button",7),w("click",function(){let r=V(e).$implicit,o=b();return B(o.select(r.value))}),f(1,"mat-icon",8),v(2),p(),v(3),p()}if(t&2){let e=n.$implicit,i=b();R("mood-menu-item--active",i.currentMood()===e.value),h(2),te(i.currentMood()===e.value?"check":""),h(),Oe(" ",e.label," ")}}var Su=class t{currentMood=ye("normal");moodSelected=Wt();moods=Cx;moodLabel=ve(()=>{let n=this.currentMood();return n?n.charAt(0).toUpperCase()+n.slice(1):"Normal"});select(n){this.moodSelected.emit(n)}static \u0275fac=function(e){return new(e||t)};static \u0275cmp=S({type:t,selectors:[["app-mood-picker"]],inputs:{currentMood:[1,"currentMood"]},outputs:{moodSelected:"moodSelected"},decls:11,vars:2,consts:[["picker","matMenu"],["aria-label","Change mood",1,"mood-trigger",3,"matMenuTriggerFor"],[1,"mood-trigger-label"],[1,"mood-trigger-icon"],["xPosition","before",1,"mood-menu"],[1,"mood-menu-title",3,"click"],["mat-menu-item","",1,"mood-menu-item",3,"mood-menu-item--active"],["mat-menu-item","",1,"mood-menu-item",3,"click"],[1,"mood-check"]],template:function(e,i){if(e&1&&(f(0,"button",1)(1,"span",2),v(2),p(),f(3,"mat-icon",3),v(4,"expand_circle_down"),p()(),f(5,"mat-menu",4,0)(7,"div",5),w("click",function(o){return o.stopPropagation()}),v(8,"Change my mood"),p(),ot(9,hN,4,4,"button",6,pN),p()),e&2){let r=Mt(6);E("matMenuTriggerFor",r),h(2),te(i.moodLabel()),h(7),at(i.moods)}},dependencies:[ut,dt,Iu,tr,eo,Mu],styles:[`:host{display:inline-flex}.mood-trigger{display:inline-flex;align-items:center;gap:3px;background:none;border:none;padding:0;cursor:pointer;color:#fff9}.mood-trigger:hover{color:#fff}.mood-trigger-label{font-family:var(--reco-font);font-size:.58rem;font-weight:600;line-height:1;letter-spacing:.04em;text-transform:uppercase}.mood-trigger-icon{font-size:12px;width:12px;height:12px;line-height:1}.mood-menu{background:var(--reco-surface-1);border:1px solid var(--reco-border);border-radius:10px;min-width:160px;box-shadow:0 8px 24px #00000040}.mood-menu-title{padding:8px 14px 4px;font-family:var(--reco-font);font-size:.65rem;font-weight:700;letter-spacing:.06em;text-transform:uppercase;color:var(--reco-text-muted);pointer-events:none;-webkit-user-select:none;user-select:none}.mood-menu-item{font-family:var(--reco-font);font-size:.82rem;color:var(--reco-text)}.mood-menu-item--active{color:var(--reco-accent);font-weight:600}.mood-check{font-size:14px;width:14px;height:14px;margin-right:6px;flex-shrink:0}
`],encapsulation:2})};var ku=class t{constructor(n){this.sanitizer=n}transform(n){let i=n.replace(/&/g,"&amp;").replace(/</g,"&lt;").replace(/>/g,"&gt;").replace(/\n/g,"<br>").replace(/\*\*(.+?)\*\*/gs,"<strong>$1</strong>");return this.sanitizer.bypassSecurityTrustHtml(i)}static \u0275fac=function(e){return new(e||t)(re(jr,16))};static \u0275pipe=Jc({name:"boldMarkdown",type:t,pure:!0})};var gN=["messageList"];function _N(t,n){if(t&1&&(f(0,"p",8),v(1),p()),t&2){let e=b(2);h(),te(e.displayHint())}}function bN(t,n){if(t&1&&(f(0,"div",2),L(1,"img",6),f(2,"p",7),v(3,"What does your mind sound like today?"),p(),k(4,_N,2,1,"p",8),p()),t&2){let e=b();h(4),T(e.displayHint()?4:-1)}}function vN(t,n){t&1&&(f(0,"span",12),v(1,"Discuss"),p())}function yN(t,n){t&1&&(f(0,"span",13),v(1,"Recommend"),p())}function CN(t,n){if(t&1){let e=se();f(0,"button",18),w("click",function(){V(e);let r=b(2).$implicit,o=b();return B(o.activateReply.emit(r.eventId))}),f(1,"mat-icon"),v(2,"history"),p()()}}function DN(t,n){if(t&1){let e=se();f(0,"button",19),w("click",function(){V(e);let r=b(2).$index,o=b();return B(o.toggleExpand(r))}),v(1),p()}if(t&2){let e=b(2).$index,i=b();h(),Oe(" ",i.expandedBubbles().has(e)?"Show Less":"Show More..."," ")}}function xN(t,n){if(t&1&&(f(0,"div",10)(1,"div",11),k(2,vN,2,0,"span",12)(3,yN,2,0,"span",13),k(4,CN,3,0,"button",14),L(5,"div",15),Up(6,"boldMarkdown"),f(7,"span",16),v(8),p()(),k(9,DN,2,1,"button",17),p()),t&2){let e=b(),i=e.$implicit,r=e.$index,o=b();h(),R("message-bubble--active",i.eventId!==void 0&&i.eventId===o.activeReplyId())("message-bubble--has-rewind",o.canRewind(i))("message-bubble--clamped",o.isTruncated(r)),N("data-msg-index",r),h(),T(o.isDiscuss(i)?2:3),h(2),T(o.canRewind(i)?4:-1),h(),E("innerHTML",zp(6,12,i.text),cp),h(3),te(o.formatMessageTime(i.timestamp)),h(),T(o.showToggle(r)?9:-1)}}function wN(t,n){if(t&1){let e=se();f(0,"div",11)(1,"app-mood-picker",20),w("moodSelected",function(r){V(e);let o=b().$implicit,a=b();return B(a.moodSelected.emit({mood:r,message:o}))}),p(),f(2,"span"),v(3),p(),f(4,"span",16),v(5),p()()}if(t&2){let e=b().$implicit,i=b();h(),E("currentMood",e.mood??"normal"),h(2),te(e.text),h(2),te(i.formatMessageTime(e.timestamp))}}function EN(t,n){if(t&1&&(f(0,"div",9),k(1,xN,10,14,"div",10)(2,wN,6,3,"div",11),p()),t&2){let e=n.$implicit;R("message--user",e.role==="user")("message--model",e.role==="model"),h(),T(e.role==="model"?1:2)}}function MN(t,n){if(t&1&&(f(0,"span",25),v(1),p()),t&2){let e=b(2);h(),te(e.retryNotice())}}function IN(t,n){if(t&1&&(f(0,"div",4)(1,"div",21)(2,"div",22)(3,"mat-icon",23),v(4,"music_note"),p(),f(5,"span",24),v(6),p()(),k(7,MN,2,1,"span",25),p()()),t&2){let e=b();h(6),te(e.loadingPhrase()),h(),T(e.retryNotice()?7:-1)}}function SN(t,n){if(t&1&&(f(0,"div",26)(1,"mat-icon",27),v(2),p(),f(3,"span"),v(4),p()()),t&2){let e=b();R("error-banner--rate-limit",e.errorIsRateLimit()),h(2),te(e.errorIsRateLimit()?"schedule":"error_outline"),h(2),te(e.error())}}var Tu=class t{messages=ye([]);loading=ye(!1);loadingPhrase=ye("");retryNotice=ye(null);error=ye(null);errorIsRateLimit=ye(!1);activeReplyId=ye(null);displayHint=ye("");moodSelected=Wt();activateReply=Wt();messageList=ci.required("messageList");truncatedBubbles=C(new Set);expandedBubbles=C(new Set);bubbleNaturalHeights=new Map;resizeObserver;previousMessages=[];previousLoading=!1;shouldScroll=!1;constructor(){xt(()=>{let n=this.messages(),e=this.previousMessages;this.previousMessages=n,e.every((i,r)=>n[r]===i)||this.resetTruncation(),n.length>e.length&&(this.shouldScroll=!0)}),xt(()=>{let n=this.loading();n&&!this.previousLoading&&(this.shouldScroll=!0),this.previousLoading=n})}ngAfterViewInit(){typeof ResizeObserver<"u"&&(this.resizeObserver=new ResizeObserver(()=>this.recomputeTruncation()),this.resizeObserver.observe(this.messageList().nativeElement))}ngAfterViewChecked(){this.shouldScroll&&(this.shouldScroll=!1,this.scrollToBottom()),Promise.resolve().then(()=>this.measureNewBubbles())}ngOnDestroy(){this.resizeObserver?.disconnect()}isDiscuss(n){return n.mode==="discuss"}canRewind(n){return!!n.hasSuggestions&&!this.isDiscuss(n)&&n.eventId!==void 0&&n.eventId!==this.activeReplyId()}isTruncated(n){return this.truncatedBubbles().has(n)&&!this.expandedBubbles().has(n)}showToggle(n){return this.truncatedBubbles().has(n)}toggleExpand(n){this.expandedBubbles.update(e=>{let i=new Set(e);return i.has(n)?i.delete(n):i.add(n),i})}formatMessageTime(n){let e=new Date,i=o=>o.toString().padStart(2,"0"),r=`${i(n.getHours())}:${i(n.getMinutes())}`;return n.toDateString()===e.toDateString()?r:`${i(n.getDate())}/${i(n.getMonth()+1)}/${n.getFullYear()} ${r}`}resetTruncation(){this.bubbleNaturalHeights.clear(),this.truncatedBubbles.set(new Set),this.expandedBubbles.set(new Set)}measureNewBubbles(){let n=!1;this.messageList().nativeElement.querySelectorAll("[data-msg-index]").forEach(e=>{let i=Number(e.dataset.msgIndex);this.bubbleNaturalHeights.has(i)||(this.bubbleNaturalHeights.set(i,e.scrollHeight),n=!0)}),n&&this.recomputeTruncation()}recomputeTruncation(){let n=window.innerHeight*.5,e=new Set;for(let[i,r]of this.bubbleNaturalHeights)r>n&&e.add(i);t.setsEqual(e,this.truncatedBubbles())||this.truncatedBubbles.set(e)}static setsEqual(n,e){if(n.size!==e.size)return!1;for(let i of n)if(!e.has(i))return!1;return!0}scrollToBottom(){let n=this.messageList().nativeElement;n.scrollTop=n.scrollHeight}static \u0275fac=function(e){return new(e||t)};static \u0275cmp=S({type:t,selectors:[["app-message-list"]],viewQuery:function(e,i){e&1&&Vi(i.messageList,gN,5),e&2&&Bi()},inputs:{messages:[1,"messages"],loading:[1,"loading"],loadingPhrase:[1,"loadingPhrase"],retryNotice:[1,"retryNotice"],error:[1,"error"],errorIsRateLimit:[1,"errorIsRateLimit"],activeReplyId:[1,"activeReplyId"],displayHint:[1,"displayHint"]},outputs:{moodSelected:"moodSelected",activateReply:"activateReply"},decls:7,vars:3,consts:[["messageList",""],[1,"message-list"],[1,"empty-state"],[1,"message",3,"message--user","message--model"],[1,"message","message--model"],["role","alert",1,"error-banner",3,"error-banner--rate-limit"],["src","logo.png","aria-hidden","true","alt","",1,"empty-logo"],[1,"empty-prompt"],[1,"empty-hint"],[1,"message"],[1,"model-msg-group"],[1,"message-bubble"],[1,"mode-badge","mode-badge--discuss"],[1,"mode-badge","mode-badge--recommend"],["mat-icon-button","","matTooltip","Show these suggestions","aria-label","Show suggestions for this reply",1,"rewind-btn"],[3,"innerHTML"],[1,"message-time"],["type","button",1,"show-more-btn"],["mat-icon-button","","matTooltip","Show these suggestions","aria-label","Show suggestions for this reply",1,"rewind-btn",3,"click"],["type","button",1,"show-more-btn",3,"click"],[1,"mood-badge",3,"moodSelected","currentMood"],["role","status","aria-live","polite",1,"message-bubble","message-bubble--loading"],[1,"loading-row"],["aria-hidden","true",1,"loading-icon"],[1,"loading-phrase"],[1,"retry-notice"],["role","alert",1,"error-banner"],["aria-hidden","true"]],template:function(e,i){e&1&&(f(0,"div",1,0),k(2,bN,5,1,"div",2),ot(3,EN,3,5,"div",3,Vp),k(5,IN,8,2,"div",4),k(6,SN,5,4,"div",5),p()),e&2&&(h(2),T(i.messages().length===0&&!i.loading()?2:-1),h(),at(i.messages()),h(2),T(i.loading()?5:-1),h(),T(i.error()?6:-1))},dependencies:[ht,It,ut,dt,er,Vn,Su,ku],styles:['[_nghost-%COMP%]{flex:1;display:flex;flex-direction:column;min-height:0}.message-list[_ngcontent-%COMP%]{flex:1;overflow-y:auto;padding:16px;display:flex;flex-direction:column;gap:10px;background:var(--reco-bg);scrollbar-width:thin;scrollbar-color:var(--reco-surface-2) transparent}.empty-state[_ngcontent-%COMP%]{flex:1;display:flex;flex-direction:column;align-items:center;justify-content:center;color:var(--reco-text-muted);text-align:center;gap:4px;padding:40px 20px}.empty-logo[_ngcontent-%COMP%]{width:80px;height:80px;object-fit:contain;opacity:.18;margin-bottom:8px}.empty-prompt[_ngcontent-%COMP%]{font-size:1rem;font-weight:500;color:var(--reco-text);margin:0}.empty-hint[_ngcontent-%COMP%]{font-style:italic;font-size:.875rem;color:var(--reco-text-muted);margin:4px 0 0}.message[_ngcontent-%COMP%]{display:flex}.message--user[_ngcontent-%COMP%]{justify-content:flex-end}.message--model[_ngcontent-%COMP%]{justify-content:flex-start}.model-msg-group[_ngcontent-%COMP%]{display:flex;flex-direction:column;align-items:flex-start;gap:4px;max-width:78%}.model-msg-group[_ngcontent-%COMP%]   .message-bubble[_ngcontent-%COMP%]{max-width:100%}.message-bubble[_ngcontent-%COMP%]{max-width:78%;padding:10px 14px;border-radius:18px;line-height:1.7;font-size:.9rem;font-family:var(--reco-font-bubble);position:relative}.message--user[_ngcontent-%COMP%]   .message-bubble[_ngcontent-%COMP%]{background-color:var(--reco-primary);color:#fff;border-bottom-right-radius:4px;font-weight:400;white-space:pre-wrap}.message--model[_ngcontent-%COMP%]   .message-bubble[_ngcontent-%COMP%]{background-color:var(--reco-surface-2);color:var(--reco-text);border-bottom-left-radius:4px;border:1px solid var(--reco-border)}.message--model[_ngcontent-%COMP%]   .message-bubble[_ngcontent-%COMP%]   strong[_ngcontent-%COMP%]{font-weight:700;color:var(--reco-primary)}.message--model[_ngcontent-%COMP%]   .message-bubble--active[_ngcontent-%COMP%]{outline:2px solid var(--reco-primary);outline-offset:2px;background-color:var(--reco-surface-1)}.message-bubble--has-rewind[_ngcontent-%COMP%]{padding-right:36px}.message-bubble--clamped[_ngcontent-%COMP%]{max-height:50vh;overflow:hidden}.message-bubble--clamped[_ngcontent-%COMP%]:after{content:"";position:absolute;bottom:0;left:0;right:0;height:48px;background:linear-gradient(to bottom,transparent,var(--reco-surface-2));pointer-events:none}.message-bubble--loading[_ngcontent-%COMP%]{display:flex;flex-direction:column;gap:6px;font-style:italic;font-size:.875rem;color:var(--reco-text-muted);background-color:var(--reco-surface-1)}.show-more-btn[_ngcontent-%COMP%]{background:none;border:none;cursor:pointer;font-family:var(--reco-font);font-size:.72rem;font-weight:500;color:var(--reco-primary);padding:0 2px;text-decoration:underline;text-underline-offset:2px;line-height:1.4}.show-more-btn[_ngcontent-%COMP%]:hover{color:var(--reco-accent)}.rewind-btn[_ngcontent-%COMP%]{position:absolute;top:4px;right:4px;width:26px;height:26px;color:var(--reco-text-muted);opacity:.4;transition:opacity .2s ease,color .2s ease}.rewind-btn[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:18px;width:18px;height:18px}.rewind-btn[_ngcontent-%COMP%]:hover{opacity:1;color:var(--reco-primary)}.message-time[_ngcontent-%COMP%]{display:block;font-size:.62rem;font-family:var(--reco-font);margin-top:4px}.message--user[_ngcontent-%COMP%]   .message-time[_ngcontent-%COMP%]{color:#ffffff80;text-align:right}.message--model[_ngcontent-%COMP%]   .message-time[_ngcontent-%COMP%]{color:#6b6b6b;opacity:.7}.mode-badge[_ngcontent-%COMP%]{display:inline-block;margin-bottom:4px;padding:0 8px;border-radius:999px;font:600 .68rem/1.6 var(--reco-font);color:var(--reco-primary);background:var(--reco-primary-dim)}.mode-badge--discuss[_ngcontent-%COMP%]{color:var(--reco-accent);background:var(--reco-accent-dim)}.message--user[_ngcontent-%COMP%]   .message-bubble[_ngcontent-%COMP%]{padding-top:24px}.mood-badge[_ngcontent-%COMP%]{position:absolute;top:4px;right:6px}.loading-row[_ngcontent-%COMP%]{display:flex;align-items:center;gap:8px}.retry-notice[_ngcontent-%COMP%]{font-style:normal;font-size:.8rem;font-weight:700;color:var(--reco-primary)}.loading-icon[_ngcontent-%COMP%]{font-size:18px;width:18px;height:18px;flex-shrink:0;color:var(--reco-primary);animation:_ngcontent-%COMP%_note-pulse 1.5s ease-in-out infinite}.loading-phrase[_ngcontent-%COMP%]{min-width:0;color:var(--reco-primary)}@keyframes _ngcontent-%COMP%_note-pulse{0%,to{opacity:.35;transform:scale(.95)}50%{opacity:1;transform:scale(1.05)}}.error-banner[_ngcontent-%COMP%]{display:flex;align-items:center;gap:8px;padding:10px 14px;border-radius:8px;background-color:#ff525226;color:var(--reco-error);font-size:.875rem;font-family:var(--reco-font-bubble);border:1px solid rgba(255,82,82,.3)}.error-banner--rate-limit[_ngcontent-%COMP%]{background-color:var(--reco-accent-dim);color:var(--reco-accent);border-color:#ff2ebe4d}'],changeDetection:0})};var kN=["promptInput"];function TN(t,n){if(t&1){let e=se();f(0,"button",14),w("click",function(){let r=V(e).$implicit,o=b();return B(o.selectSuggestion(r))}),v(1),p()}if(t&2){let e=n.$implicit;h(),te(e)}}var AN=50,RN={recommend:"Speak your mind if you want to hear me",discuss:"Ask about these tracks or chat about music\u2026"};function ON(t){return t==="recommend"||t==="discuss"}var Au=class t{loading=ye(!1);tryLines=ye([]);mode=ye("recommend");promptSubmitted=Wt();modeChange=Wt();placeholder=ve(()=>RN[this.mode()]);promptInput=ci.required("promptInput");prompt=C("");promptHistory=[];historyIndex=-1;currentDraft="";wasLoading=!1;focusTimeout;constructor(){xt(()=>{let n=this.loading();this.wasLoading&&!n&&this.scheduleFocus(),this.wasLoading=n})}ngAfterViewInit(){this.scheduleFocus()}ngOnDestroy(){clearTimeout(this.focusTimeout)}send(){let n=this.prompt().trim();!n||this.loading()||(this.promptHistory[this.promptHistory.length-1]!==n&&(this.promptHistory.push(n),this.promptHistory.length>AN&&this.promptHistory.shift()),this.historyIndex=-1,this.currentDraft="",this.prompt.set(""),this.promptSubmitted.emit(n))}onModeChange(n){let e=n.value;ON(e)&&e!==this.mode()&&this.modeChange.emit(e)}onKeydown(n){if(n.key==="Enter"&&!n.shiftKey){n.preventDefault(),this.send();return}if(n.key==="ArrowUp"){if(this.promptHistory.length===0)return;n.preventDefault(),this.historyIndex===-1&&(this.currentDraft=this.prompt()),this.historyIndex=this.historyIndex===-1?this.promptHistory.length-1:Math.max(0,this.historyIndex-1),this.prompt.set(this.promptHistory[this.historyIndex]);return}if(n.key==="ArrowDown"){if(this.historyIndex===-1)return;n.preventDefault(),this.historyIndex++,this.historyIndex>=this.promptHistory.length?(this.historyIndex=-1,this.prompt.set(this.currentDraft)):this.prompt.set(this.promptHistory[this.historyIndex])}}updatePrompt(n){this.historyIndex=-1,this.prompt.set(n.target.value)}selectSuggestion(n){this.prompt.set(n),this.send()}scheduleFocus(){this.focusTimeout=setTimeout(()=>this.promptInput().nativeElement.focus(),0)}static \u0275fac=function(e){return new(e||t)};static \u0275cmp=S({type:t,selectors:[["app-prompt-input"]],viewQuery:function(e,i){e&1&&Vi(i.promptInput,kN,5),e&2&&Bi()},inputs:{loading:[1,"loading"],tryLines:[1,"tryLines"],mode:[1,"mode"]},outputs:{promptSubmitted:"promptSubmitted",modeChange:"modeChange"},decls:21,vars:8,consts:[["promptInput",""],["suggestionsMenu",""],[1,"input-area"],[1,"mode-bar"],["hideSingleSelectionIndicator","","aria-label","Chat mode",1,"mode-toggle",3,"change","value","disabled"],["value","discuss",1,"mode-discuss"],["value","recommend",1,"mode-recommend"],[1,"input-row"],["appearance","outline","subscriptSizing","dynamic",1,"prompt-field"],["matInput","","aria-label","Music prompt",3,"input","keydown","value","disabled","placeholder"],["mat-icon-button","","aria-label","Browse suggestions",1,"lightbulb-btn",3,"matMenuTriggerFor","disabled"],["yPosition","above"],["mat-menu-item",""],["mat-fab","","aria-label","Send message",3,"click","disabled"],["mat-menu-item","",3,"click"]],template:function(e,i){if(e&1&&(f(0,"div",2)(1,"div",3)(2,"mat-button-toggle-group",4),w("change",function(o){return i.onModeChange(o)}),f(3,"mat-button-toggle",5),v(4,"Discuss"),p(),f(5,"mat-button-toggle",6),v(6,"Recommend"),p()()(),f(7,"div",7)(8,"mat-form-field",8)(9,"input",9,0),w("input",function(o){return i.updatePrompt(o)})("keydown",function(o){return i.onKeydown(o)}),p()(),f(11,"button",10)(12,"mat-icon"),v(13,"lightbulb"),p()(),f(14,"mat-menu",11,1),ot(16,TN,2,1,"button",12,Bp),p(),f(18,"button",13),w("click",function(){return i.send()}),f(19,"mat-icon"),v(20,"send"),p()()()()),e&2){let r=Mt(15);h(2),E("value",i.mode())("disabled",i.loading()),h(7),E("value",i.prompt())("disabled",i.loading())("placeholder",i.placeholder()),h(2),E("matMenuTriggerFor",r)("disabled",i.loading()),h(5),at(i.tryLines()),h(2),E("disabled",!i.prompt().trim()||i.loading())}},dependencies:[ht,It,MD,lu,Gs,sa,Ln,Ji,ut,dt,fu,uu,Iu,tr,eo,Mu],styles:["[_nghost-%COMP%]{display:block;flex-shrink:0}.input-area[_ngcontent-%COMP%]{display:flex;flex-direction:column;gap:8px;padding:8px 16px 10px;border-top:1px solid var(--reco-border);flex-shrink:0;background-color:var(--reco-surface-0);--mdc-outlined-text-field-label-text-font: var(--reco-font-bubble);--mdc-outlined-text-field-input-text-color: var(--reco-text);--mdc-outlined-text-field-label-text-color: var(--reco-text-muted);--mdc-outlined-text-field-focus-label-text-color: var(--reco-primary);--mdc-outlined-text-field-outline-color: var(--reco-border-strong);--mdc-outlined-text-field-focus-outline-color: var(--reco-primary);--mdc-outlined-text-field-hover-outline-color: var(--reco-primary);--mdc-outlined-text-field-caret-color: var(--reco-primary);--mdc-outlined-text-field-disabled-outline-color: var(--reco-border);--mdc-outlined-text-field-input-placeholder-text-color: rgba(255, 255, 255, .28);--mat-form-field-focus-select-arrow-color: var(--reco-primary);--mdc-fab-container-color: var(--reco-primary);--mdc-fab-icon-color: #ffffff;--mat-fab-foreground-color:#ffffff}.input-row[_ngcontent-%COMP%]{display:flex;align-items:center;gap:12px;min-width:0}.prompt-field[_ngcontent-%COMP%]{flex:1;min-width:0}.mode-bar[_ngcontent-%COMP%]{display:flex;min-width:0}.mode-toggle[_ngcontent-%COMP%]{max-width:100%;--mat-button-toggle-height: 28px;--mat-button-toggle-shape: 999px;--mat-button-toggle-label-text-font: var(--reco-font);--mat-button-toggle-label-text-size: .75rem;--mat-button-toggle-label-text-weight: 600;--mat-button-toggle-divider-color: var(--reco-border-strong);--mat-button-toggle-background-color: var(--reco-surface-1);--mat-button-toggle-text-color: var(--reco-text-muted);--mat-button-toggle-disabled-state-background-color: var(--reco-surface-1)}.mode-recommend[_ngcontent-%COMP%]{--mat-button-toggle-selected-state-background-color: var(--reco-primary-dim);--mat-button-toggle-selected-state-text-color: var(--reco-primary);--mat-button-toggle-disabled-selected-state-background-color: var(--reco-primary-dim)}.mode-discuss[_ngcontent-%COMP%]{--mat-button-toggle-selected-state-background-color: var(--reco-accent-dim);--mat-button-toggle-selected-state-text-color: var(--reco-accent);--mat-button-toggle-disabled-selected-state-background-color: var(--reco-accent-dim)}.lightbulb-btn[_ngcontent-%COMP%]{flex-shrink:0;color:var(--reco-text-muted)}.lightbulb-btn[_ngcontent-%COMP%]:hover:not([disabled]){color:var(--reco-primary)}"],changeDetection:0})};var Rg=["Holding the note","Staying on the downbeat","Lingering in the intro","Looping the pre\u2011chorus","Riding the sustain pedal","Tuning up forever","Hovering on the fermata","Chilling in the green room","Stuck in soundcheck mode","Spinning the vinyl before the needle drops","Hanging on the last chord","Paused between tracks","Letting the beat simmer","Idling in the bridge","Waiting for the bass to kick in","Floating in reverb","Queued in the playlist","Stuck in the encore gap","Listening to the orchestra warm up","Waiting for the DJ to unmute"],NN=45,FN=1e3,tl=class t{_phrase=C(Rg[0]);phrase=this._phrase.asReadonly();timeout=null;start(){this.typewriterStart(this.randomPhrase())}stop(){this.timeout!==null&&(clearTimeout(this.timeout),this.timeout=null)}ngOnDestroy(){this.stop()}typewriterStart(n){this.stop(),this.typeChar(n,0)}typeChar(n,e){this._phrase.set(n.slice(0,e)),e<n.length?this.timeout=setTimeout(()=>this.typeChar(n,e+1),NN):this.timeout=setTimeout(()=>this.typewriterStart(this.randomPhrase()),FN)}randomPhrase(){return Rg[Math.floor(Math.random()*Rg.length)]}static \u0275fac=function(e){return new(e||t)};static \u0275prov=D({token:t,factory:t.\u0275fac})};var PN=["splitContainer"];function LN(t,n){t&1&&(f(0,"div",3)(1,"mat-icon",12),v(2,"cloud"),p(),f(3,"span"),v(4,"Inner Voice unavailable \u2014 Cosmic Voice stepped in"),p()())}function VN(t,n){if(t&1&&L(0,"app-suggestions-panel",10),t&2){let e=b();E("suggestions",e.suggestions())("loading",e.suggestionsLoading())("error",e.suggestionsError())("message",e.suggestionsMessage())("loadingLabel",e.loadingPhrase.phrase())("clementineUnavailable",e.clementineUnavailable())}}function BN(t,n){t&1&&(f(0,"div",11)(1,"mat-icon",12),v(2,"queue_music"),p(),f(3,"p"),v(4,"This is where your mind's music will take shape."),p()())}var Dx="reco-provider",jN=220,HN=25,Ru=class t{containerRef;recommendationService=c(zd);sessionService=c(Zi);settingsService=c(Xo);dialog=c(Bd);geoWeatherService=c($d);promptSetService=c(Jo);retryStatus=c(zo);loadingPhrase=c(tl);messages=C([]);loading=C(!1);error=C(null);errorIsRateLimit=C(!1);suggestions=C([]);suggestionsLoading=C(!1);suggestionsError=C(!1);suggestionsMessage=C(null);hasSuggestions=C(!1);activeReplyId=C(null);mode=C("recommend");tryLines=C([]);displayHint=C("");provider=C(localStorage.getItem(Dx)??"gemini");usedFallback=C(!1);useLocation=C(!1);useWeather=C(!1);autoSwitchToDiscuss=C(!1);memoryUsed=C(0);memoryTotal=C(25);sessionDisabled=ve(()=>this.promptSetService.activePromptSet()?.useSession===!1);activePromptSetName=ve(()=>this.promptSetService.activePromptSet()?.name??null);splitPercent=C(40);dragging=!1;containerWidth=0;clementineUnavailable=ve(()=>this.suggestionsMessage()?.includes("local library is currently unavailable")===!0);fallbackTimer=null;constructor(){xt(()=>{this.loading()?this.loadingPhrase.start():this.loadingPhrase.stop()})}async ngOnInit(){await this.promptSetService.init();let n=this.promptSetService.activePromptSet();n?.useSession===!1?(this.memoryUsed.set(0),this.memoryTotal.set(0)):this.refreshMemory(),this.loadEnvSettings();try{let r=(await(await fetch("/trylines.txt")).text()).split(`
`).map(o=>o.trim().replace(/^Try:\s*"/,"").replace(/"$/,"").trim()).filter(o=>o.length>0);r.length>0&&(this.tryLines.set(r),this.displayHint.set(r[Math.floor(Math.random()*r.length)]))}catch{}n?.useSession!==!1&&await this.hydrate()}ngOnDestroy(){this.fallbackTimer!==null&&clearTimeout(this.fallbackTimer)}onDividerMousedown(n){this.dragging=!0,this.containerWidth=this.containerRef.nativeElement.getBoundingClientRect().width,n.preventDefault()}onMouseMove(n){if(!this.dragging||this.containerWidth===0)return;let e=this.containerRef.nativeElement.getBoundingClientRect(),i=(n.clientX-e.left)/this.containerWidth*100,r=(this.containerWidth-jN)/this.containerWidth*100;this.splitPercent.set(Math.min(Math.max(i,HN),r))}onMouseUp(){this.dragging=!1}loadEnvSettings(){this.settingsService.getSettings().subscribe({next:n=>{let e=i=>n.settings.find(r=>r.key===i)?.value??"false";this.useLocation.set(e("USE_USER_LOCATION")==="true"),this.useWeather.set(e("USE_CURRENT_WEATHER")==="true"),this.autoSwitchToDiscuss.set(e("AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS")==="true")},error:()=>{}})}refreshMemory(){if(this.sessionDisabled()){this.memoryUsed.set(0),this.memoryTotal.set(0);return}this.sessionService.getMemoryStatus().subscribe({next:n=>{this.memoryUsed.set(n.used),this.memoryTotal.set(n.total)},error:()=>{}})}bustMemory(){this.sessionDisabled()||confirm("Clear all session memory? The AI will start fresh on your next question.")&&this.sessionService.bustMemory().subscribe({next:()=>{this.memoryUsed.set(0),this.refreshMemory()},error:()=>{}})}async onPromptSetChange(n){try{await Rl(this.promptSetService.setActive(n))}catch{return}let e=this.promptSetService.activePromptSet();if(this.messages.set([]),this.suggestions.set([]),this.hasSuggestions.set(!1),this.suggestionsError.set(!1),this.suggestionsMessage.set(null),this.activeReplyId.set(null),this.mode.set("recommend"),!e||!e.useSession){this.memoryUsed.set(0),this.memoryTotal.set(0);return}this.refreshMemory(),await this.hydrate()}openSettings(){this.dialog.open(gu,{disableClose:!1,autoFocus:!1}).afterClosed().subscribe(n=>{if(n){let e=localStorage.getItem(Dx);e&&this.provider.set(e),this.loadEnvSettings()}})}openDiary(){this.dialog.open(yu,{disableClose:!1,autoFocus:!1,maxWidth:"96vw",data:{provider:this.provider()}})}onModeChange(n){this.mode.set(n)}onPromptSubmitted(n){this._executeRequest(n,"normal",this.mode())}onMoodSelected(n,e){if(n===(e.mood??"normal")||this.loading())return;let i=e.mode??this.mode();this._executeRequest(e.text,n,i)}_executeRequest(n,e,i){let r=i==="discuss";this.messages.update(u=>[...u,{role:"user",text:n,timestamp:new Date,mood:e,mode:i}]),this.loading.set(!0),this.error.set(null),this.errorIsRateLimit.set(!1),this.usedFallback.set(!1);let o=this.hasSuggestions();r||(this.suggestionsLoading.set(!0),this.suggestionsError.set(!1),this.hasSuggestions.set(!0));let a=r?this.toActiveTracks(this.suggestions()):null,s=this.useLocation()?this.geoWeatherService.locationContext():null,l=this.useWeather()?this.geoWeatherService.weatherContext():null,d=this.activePromptSetName();this.recommendationService.getRecommendations(n,this.provider(),e,s,l,d,i,a).subscribe({next:u=>{let m=!r&&u.suggestions.length>0;this.messages.update(_=>[..._,{role:"model",text:u.narrative,timestamp:new Date,eventId:u.aiReplyEventId,hasSuggestions:m,mode:u.mode}]),r||(m?(this.activeReplyId.set(u.aiReplyEventId),this.suggestions.set(u.suggestions),this.suggestionsMessage.set(u.message),this.autoSwitchToDiscuss()&&u.mode!=="discuss"&&this.mode.set("discuss")):this.hasSuggestions.set(o),this.suggestionsLoading.set(!1)),this.loading.set(!1),this.refreshMemory(),u.usedFallback&&(this.usedFallback.set(!0),this.fallbackTimer!==null&&clearTimeout(this.fallbackTimer),this.fallbackTimer=setTimeout(()=>this.usedFallback.set(!1),8e3))},error:u=>{this.errorIsRateLimit.set(u.status===429),this.error.set(u.error?.error??"Something went wrong. Please try again."),this.loading.set(!1),r||(this.suggestionsError.set(!0),this.suggestionsLoading.set(!1))}})}toActiveTracks(n){return n.length===0?null:n.map(e=>({title:e.title,artist:e.artist,album:e.album??null}))}activateReply(n){this.activeReplyId()!==n&&(this.activeReplyId.set(n),this.hasSuggestions.set(!0),this.suggestionsLoading.set(!0),this.suggestionsError.set(!1),this.sessionService.getEnrichedSuggestions(n).subscribe({next:e=>{this.activeReplyId()===n&&(this.suggestions.set(e.suggestions),this.suggestionsMessage.set(e.message),this.suggestionsLoading.set(!1))},error:()=>{this.activeReplyId()===n&&(this.suggestionsLoading.set(!1),this.suggestionsError.set(!0))}}),this.sessionService.setActiveReply(n).subscribe({error:()=>{}}))}async hydrate(){try{let n=await Rl(this.sessionService.getHistory());if(n.turns.length===0)return;this.messages.set(n.turns.map(e=>({role:e.role,text:e.text,timestamp:new Date(e.timestamp),eventId:e.eventId,hasSuggestions:e.hasSuggestions,mood:e.mood??"normal",mode:e.mode}))),this.activeReplyId.set(n.activeReplyId),n.activeReplyId!=null&&(this.hasSuggestions.set(!0),this.suggestionsLoading.set(!0),this.sessionService.getEnrichedSuggestions(n.activeReplyId).subscribe({next:e=>{this.suggestions.set(e.suggestions),this.suggestionsMessage.set(e.message),this.suggestionsLoading.set(!1)},error:()=>{this.suggestionsLoading.set(!1)}}))}catch{}}static \u0275fac=function(e){return new(e||t)};static \u0275cmp=S({type:t,selectors:[["app-chat"]],viewQuery:function(e,i){if(e&1&&_e(PN,5),e&2){let r;q(r=Z())&&(i.containerRef=r.first)}},hostBindings:function(e,i){e&1&&w("mousemove",function(o){return i.onMouseMove(o)},zc)("mouseup",function(){return i.onMouseUp()},zc)},features:[Ie([tl])],decls:12,vars:21,consts:[["splitContainer",""],[1,"page-shell"],[3,"promptSetChanged","bustMemoryClicked","openDiaryClicked","openSettingsClicked","locationLabel","promptSets","activePromptSetName","memoryUsed","memoryTotal","sessionDisabled"],["role","status","aria-live","polite",1,"fallback-chip"],[1,"split-layout"],["aria-label","Conversation",1,"pane","pane--chat"],[3,"moodSelected","activateReply","messages","loading","loadingPhrase","retryNotice","error","errorIsRateLimit","activeReplyId","displayHint"],[3,"modeChange","promptSubmitted","loading","tryLines","mode"],["aria-hidden","true",1,"split-divider",3,"mousedown"],["aria-label","Recommendations",1,"pane","pane--reco"],[3,"suggestions","loading","error","message","loadingLabel","clementineUnavailable"],[1,"reco-empty-state"],["aria-hidden","true"]],template:function(e,i){e&1&&(f(0,"div",1)(1,"app-chat-header",2),w("promptSetChanged",function(o){return i.onPromptSetChange(o)})("bustMemoryClicked",function(){return i.bustMemory()})("openDiaryClicked",function(){return i.openDiary()})("openSettingsClicked",function(){return i.openSettings()}),p(),k(2,LN,5,0,"div",3),f(3,"div",4,0)(5,"section",5)(6,"app-message-list",6),w("moodSelected",function(o){return i.onMoodSelected(o.mood,o.message)})("activateReply",function(o){return i.activateReply(o)}),p(),f(7,"app-prompt-input",7),w("modeChange",function(o){return i.onModeChange(o)})("promptSubmitted",function(o){return i.onPromptSubmitted(o)}),p()(),f(8,"div",8),w("mousedown",function(o){return i.onDividerMousedown(o)}),p(),f(9,"section",9),k(10,VN,1,6,"app-suggestions-panel",10)(11,BN,5,0,"div",11),p()()()),e&2&&(h(),E("locationLabel",i.geoWeatherService.locationLabel())("promptSets",i.promptSetService.promptSets())("activePromptSetName",i.activePromptSetName())("memoryUsed",i.memoryUsed())("memoryTotal",i.memoryTotal())("sessionDisabled",i.sessionDisabled()),h(),T(i.usedFallback()?2:-1),h(),mt("--split-pct",i.splitPercent()+"%"),h(3),E("messages",i.messages())("loading",i.loading())("loadingPhrase",i.loadingPhrase.phrase())("retryNotice",i.retryStatus.retryNotice())("error",i.error())("errorIsRateLimit",i.errorIsRateLimit())("activeReplyId",i.activeReplyId())("displayHint",i.displayHint()),h(),E("loading",i.loading())("tryLines",i.tryLines())("mode",i.mode()),h(3),T(i.hasSuggestions()?10:11))},dependencies:[Qo,ut,dt,xu,wu,Tu,Au],styles:["[_nghost-%COMP%]{display:flex;flex-direction:column;height:100%;overflow:hidden}.page-shell[_ngcontent-%COMP%]{display:flex;flex-direction:column;height:100%;overflow:hidden}.fallback-chip[_ngcontent-%COMP%]{display:flex;align-items:center;gap:6px;padding:6px 16px;background-color:#ffb74d1f;color:var(--reco-warning);font-size:.8rem;font-family:var(--reco-font);flex-shrink:0;animation:_ngcontent-%COMP%_fade-in .3s ease}.fallback-chip[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:16px;width:16px;height:16px}@keyframes _ngcontent-%COMP%_fade-in{0%{opacity:0;transform:translateY(-4px)}to{opacity:1;transform:translateY(0)}}.split-layout[_ngcontent-%COMP%]{flex:1;display:flex;overflow:hidden}.pane[_ngcontent-%COMP%]{display:flex;flex-direction:column;overflow:hidden}.pane--chat[_ngcontent-%COMP%]{flex:0 0 var(--split-pct, 40%);background:var(--reco-bg);border-right:none;font-family:var(--reco-font-bubble)}.pane--reco[_ngcontent-%COMP%]{flex:1;overflow-y:auto;background:var(--reco-surface-0);min-width:220px}.split-divider[_ngcontent-%COMP%]{width:5px;flex-shrink:0;cursor:col-resize;background:var(--reco-border);transition:background .15s ease;z-index:1}.split-divider[_ngcontent-%COMP%]:hover{background:var(--reco-primary)}@media(max-width:767px){.split-layout[_ngcontent-%COMP%]{flex-direction:column}.pane--chat[_ngcontent-%COMP%]{flex:1}.pane--reco[_ngcontent-%COMP%]{flex:0 0 auto;max-height:40vh;order:-1;border-bottom:1px solid var(--reco-border);min-width:unset}.split-divider[_ngcontent-%COMP%]{display:none}}.reco-empty-state[_ngcontent-%COMP%]{flex:1;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:12px;color:var(--reco-text-muted)}.reco-empty-state[_ngcontent-%COMP%]   mat-icon[_ngcontent-%COMP%]{font-size:48px;width:48px;height:48px;opacity:.35}.reco-empty-state[_ngcontent-%COMP%]   p[_ngcontent-%COMP%]{margin:0;font-size:.9rem;font-style:italic;font-family:var(--reco-font)}.reco-empty-state[_ngcontent-%COMP%]   .reco-loading-text[_ngcontent-%COMP%]{font-family:var(--reco-font-bubble);color:var(--reco-primary);animation:_ngcontent-%COMP%_note-pulse 1.5s ease-in-out infinite}@keyframes _ngcontent-%COMP%_note-pulse{0%,to{opacity:.35;transform:scale(.95)}50%{opacity:1;transform:scale(1.05)}}"]})};var Ou=class t{static \u0275fac=function(e){return new(e||t)};static \u0275cmp=S({type:t,selectors:[["app-root"]],decls:1,vars:0,template:function(e,i){e&1&&L(0,"app-chat")},dependencies:[Ru],styles:["[_nghost-%COMP%]{display:block;height:100vh}"]})};ih(Ou,T0).catch(t=>console.error(t));
