(function(){"use strict";try{if(typeof document<"u"){var a=document.createElement("style");a.appendChild(document.createTextNode(".geom-settings[data-v-9b7dab9b]{display:flex;flex-direction:column;gap:var(--gap, 12px);color:var(--text, inherit);font-size:var(--fs-sm, 12px)}.geom-card[data-v-9b7dab9b]{display:flex;flex-direction:column;gap:7px;padding:10px 12px;border:1px solid var(--border, #3a3a3c);border-radius:var(--radius, 8px);background:var(--elevated, #2d2d30)}h3[data-v-9b7dab9b]{margin:0 0 2px;padding-bottom:6px;border-bottom:1px solid color-mix(in srgb,var(--border, #3a3a3c) 60%,transparent);font-size:var(--fs-sm, 12px);font-weight:600;color:var(--accent, #4ea1ff)}p[data-v-9b7dab9b]{margin:0}.geom-row[data-v-9b7dab9b]{display:grid;grid-template-columns:minmax(200px,270px) minmax(160px,240px);align-items:center;gap:10px}.geom-row>span[data-v-9b7dab9b]:first-child{color:var(--muted, #9aa0a6)}label.check[data-v-9b7dab9b]{display:inline-flex;align-items:center;gap:7px;cursor:pointer}input[data-v-9b7dab9b]:not([type=checkbox]):not([type=color]),select[data-v-9b7dab9b]{width:100%;min-width:0;height:26px;padding:3px 8px;background:var(--bg, #1e1e1e);color:var(--text, #e6e6e6);border:1px solid var(--border, #3a3a3c);border-radius:var(--radius-sm, 6px);font:inherit}input[data-v-9b7dab9b]:not([type=checkbox]):not([type=color]):focus,select[data-v-9b7dab9b]:focus{outline:none;border-color:var(--accent, #4ea1ff)}.colour[data-v-9b7dab9b]{display:flex;gap:6px;align-items:center}.colour input[type=color][data-v-9b7dab9b]{width:34px;height:26px;padding:1px;background:var(--bg, #1e1e1e);border:1px solid var(--border, #3a3a3c);border-radius:var(--radius-sm, 6px)}.hint[data-v-9b7dab9b]{color:var(--muted, #9aa0a6);font-size:var(--fs-xs, 11px);margin:-2px 0 2px}.geom-err[data-v-9b7dab9b]{font-size:var(--fs-xs, 11px);color:var(--danger, #e05555)}@media(max-width:600px){.geom-row[data-v-9b7dab9b]{grid-template-columns:1fr;gap:4px}}")),document.head.appendChild(a)}}catch(e){console.error("vite-plugin-css-injected-by-js",e)}})();
/**
* @vue/shared v3.5.42
* (c) 2018-present Yuxi (Evan) You and Vue contributors
* @license MIT
**/
// @__NO_SIDE_EFFECTS__
function Gn(e) {
  const t = /* @__PURE__ */ Object.create(null);
  for (const n of e.split(",")) t[n] = 1;
  return (n) => n in t;
}
const k = {}, ut = [], Ie = () => {
}, Qs = () => !1, un = (e) => e.charCodeAt(0) === 111 && e.charCodeAt(1) === 110 && // uppercase letter
(e.charCodeAt(2) > 122 || e.charCodeAt(2) < 97), an = (e) => e.startsWith("onUpdate:"), re = Object.assign, Yn = (e, t) => {
  const n = e.indexOf(t);
  n > -1 && e.splice(n, 1);
}, fi = Object.prototype.hasOwnProperty, H = (e, t) => fi.call(e, t), I = Array.isArray, Ye = (e) => Ht(e) === "[object Map]", $e = (e) => Ht(e) === "[object Set]", xs = (e) => Ht(e) === "[object Date]", D = (e) => typeof e == "function", X = (e) => typeof e == "string", Re = (e) => typeof e == "symbol", z = (e) => e !== null && typeof e == "object", er = (e) => (z(e) || D(e)) && D(e.then) && D(e.catch), tr = Object.prototype.toString, Ht = (e) => tr.call(e), ui = (e) => Ht(e).slice(8, -1), nr = (e) => Ht(e) === "[object Object]", Xn = (e) => X(e) && e !== "NaN" && e[0] !== "-" && "" + parseInt(e, 10) === e, Tt = /* @__PURE__ */ Gn(
  // the leading comma is intentional so empty string "" is also included
  ",key,ref,ref_for,ref_key,onVnodeBeforeMount,onVnodeMounted,onVnodeBeforeUpdate,onVnodeUpdated,onVnodeBeforeUnmount,onVnodeUnmounted"
), dn = (e) => {
  const t = /* @__PURE__ */ Object.create(null);
  return ((n) => t[n] || (t[n] = e(n)));
}, ai = /-\w/g, ge = dn(
  (e) => e.replace(ai, (t) => t.slice(1).toUpperCase())
), di = /\B([A-Z])/g, ot = dn(
  (e) => e.replace(di, "-$1").toLowerCase()
), sr = dn((e) => e.charAt(0).toUpperCase() + e.slice(1)), Cn = dn(
  (e) => e ? `on${sr(e)}` : ""
), Pe = (e, t) => !Object.is(e, t), Qt = (e, ...t) => {
  for (let n = 0; n < e.length; n++)
    e[n](...t);
}, rr = (e, t, n, s = !1) => {
  Object.defineProperty(e, t, {
    configurable: !0,
    enumerable: !1,
    writable: s,
    value: n
  });
}, pn = (e) => {
  const t = parseFloat(e);
  return isNaN(t) ? e : t;
};
let vs;
const hn = () => vs || (vs = typeof globalThis < "u" ? globalThis : typeof self < "u" ? self : typeof window < "u" ? window : typeof global < "u" ? global : {});
function Zn(e) {
  if (I(e)) {
    const t = {};
    for (let n = 0; n < e.length; n++) {
      const s = e[n], r = X(s) ? mi(s) : Zn(s);
      if (r)
        for (const i in r)
          t[i] = r[i];
    }
    return t;
  } else if (X(e) || z(e))
    return e;
}
const pi = /;(?![^(]*\))/g, hi = /:([^]+)/, gi = /\/\*[^]*?\*\//g;
function mi(e) {
  const t = {};
  return e.replace(gi, "").split(pi).forEach((n) => {
    if (n) {
      const s = n.split(hi);
      s.length > 1 && (t[s[0].trim()] = s[1].trim());
    }
  }), t;
}
function Qn(e) {
  let t = "";
  if (X(e))
    t = e;
  else if (I(e))
    for (let n = 0; n < e.length; n++) {
      const s = Qn(e[n]);
      s && (t += s + " ");
    }
  else if (z(e))
    for (const n in e)
      e[n] && (t += n + " ");
  return t.trim();
}
const _i = "itemscope,allowfullscreen,formnovalidate,ismap,nomodule,novalidate,readonly", bi = /* @__PURE__ */ Gn(_i);
function ir(e) {
  return !!e || e === "";
}
function yi(e, t) {
  if (e.length !== t.length) return !1;
  let n = !0;
  for (let s = 0; n && s < e.length; s++)
    n = Le(e[s], t[s]);
  return n;
}
function ws(e, t) {
  if (e.size !== t.size) return !1;
  const n = Array.from(t), s = new Uint8Array(n.length);
  for (const r of e) {
    let i = -1;
    for (let o = 0; o < n.length; o++)
      if (!s[o] && Le(r, n[o])) {
        i = o;
        break;
      }
    if (i < 0) return !1;
    s[i] = 1;
  }
  return !0;
}
function Le(e, t) {
  if (e === t) return !0;
  let n = xs(e), s = xs(t);
  if (n || s)
    return n && s ? e.getTime() === t.getTime() : !1;
  if (n = Re(e), s = Re(t), n || s)
    return e === t;
  if (n = I(e), s = I(t), n || s)
    return n && s ? yi(e, t) : !1;
  if (n = z(e), s = z(t), n || s) {
    if (!n || !s)
      return !1;
    if (n = Ye(e), s = Ye(t), n || s || (n = $e(e), s = $e(t), n || s))
      return n && s ? ws(e, t) : !1;
    const r = Object.keys(e).length, i = Object.keys(t).length;
    if (r !== i)
      return !1;
    for (const o in e) {
      const l = e.hasOwnProperty(o), f = t.hasOwnProperty(o);
      if (l && !f || !l && f || !Le(e[o], t[o]))
        return !1;
    }
  }
  return String(e) === String(t);
}
function es(e, t) {
  return e.findIndex((n) => Le(n, t));
}
const or = (e) => !!(e && e.__v_isRef === !0), O = (e) => X(e) ? e : e == null ? "" : I(e) || z(e) && (e.toString === tr || !D(e.toString)) ? or(e) ? O(e.value) : JSON.stringify(e, lr, 2) : String(e), lr = (e, t) => or(t) ? lr(e, t.value) : Ye(t) ? {
  [`Map(${t.size})`]: [...t.entries()].reduce(
    (n, [s, r], i) => (n[Tn(s, i) + " =>"] = r, n),
    {}
  )
} : $e(t) ? {
  [`Set(${t.size})`]: [...t.values()].map((n) => Tn(n))
} : Re(t) ? Tn(t) : z(t) && !I(t) && !nr(t) ? String(t) : t, Tn = (e, t = "") => {
  var n;
  return (
    // Symbol.description in es2019+ so we need to cast here to pass
    // the lib: es2016 check
    Re(e) ? `Symbol(${(n = e.description) != null ? n : t})` : e
  );
};
/**
* @vue/reactivity v3.5.42
* (c) 2018-present Yuxi (Evan) You and Vue contributors
* @license MIT
**/
let se;
class xi {
  // TODO isolatedDeclarations "__v_skip"
  constructor(t = !1) {
    this.detached = t, this._active = !0, this._on = 0, this.effects = [], this.cleanups = [], this._isPaused = !1, this._warnOnRun = !0, this.__v_skip = !0, !t && se && (se.active ? (this.parent = se, this.index = (se.scopes || (se.scopes = [])).push(
      this
    ) - 1) : (this._active = !1, this._warnOnRun = !1));
  }
  get active() {
    return this._active;
  }
  pause() {
    if (this._active) {
      this._isPaused = !0;
      let t, n;
      if (this.scopes) {
        const s = this.scopes.slice();
        for (t = 0, n = s.length; t < n; t++)
          s[t].pause();
      }
      for (t = 0, n = this.effects.length; t < n; t++)
        this.effects[t].pause();
    }
  }
  /**
   * Resumes the effect scope, including all child scopes and effects.
   */
  resume() {
    if (this._active && this._isPaused) {
      this._isPaused = !1;
      let t, n;
      if (this.scopes) {
        const r = this.scopes.slice();
        for (t = 0, n = r.length; t < n; t++)
          r[t].resume();
      }
      const s = this.effects.slice();
      for (t = 0, n = s.length; t < n; t++)
        s[t].resume();
    }
  }
  run(t) {
    if (this._active) {
      const n = se;
      try {
        return se = this, t();
      } finally {
        se = n;
      }
    }
  }
  /**
   * This should only be called on non-detached scopes
   * @internal
   */
  on() {
    ++this._on === 1 && (this.prevScope = se, se = this);
  }
  /**
   * This should only be called on non-detached scopes
   * @internal
   */
  off() {
    if (this._on > 0 && --this._on === 0) {
      if (se === this)
        se = this.prevScope;
      else {
        let t = se;
        for (; t; ) {
          if (t.prevScope === this) {
            t.prevScope = this.prevScope;
            break;
          }
          t = t.prevScope;
        }
      }
      this.prevScope = void 0;
    }
  }
  stop(t) {
    if (this._active) {
      this._active = !1;
      let n, s;
      for (n = 0, s = this.effects.length; n < s; n++)
        this.effects[n].stop();
      for (this.effects.length = 0, n = 0, s = this.cleanups.length; n < s; n++)
        this.cleanups[n]();
      if (this.cleanups.length = 0, this.scopes) {
        const r = this.scopes.slice();
        for (n = 0, s = r.length; n < s; n++)
          r[n].stop(!0);
        this.scopes.length = 0;
      }
      if (!this.detached && this.parent && !t) {
        const r = this.parent.scopes.pop();
        r && r !== this && (this.parent.scopes[this.index] = r, r.index = this.index);
      }
      this.parent = void 0;
    }
  }
}
function vi() {
  return se;
}
let J;
const En = /* @__PURE__ */ new WeakSet();
class cr {
  constructor(t) {
    this.fn = t, this.deps = void 0, this.depsTail = void 0, this.flags = 5, this.next = void 0, this.cleanup = void 0, this.scheduler = void 0, se && (se.active ? se.effects.push(this) : this.flags &= -2);
  }
  pause() {
    this.flags |= 64;
  }
  resume() {
    this.flags & 64 && (this.flags &= -65, En.has(this) && (En.delete(this), this.trigger()));
  }
  /**
   * @internal
   */
  notify() {
    this.flags & 2 && !(this.flags & 32) || this.flags & 8 || ur(this);
  }
  run() {
    if (!(this.flags & 1))
      return this.fn();
    this.flags |= 2, Ss(this), ar(this);
    const t = J, n = me;
    J = this, me = !0;
    try {
      return this.fn();
    } finally {
      dr(this), J = t, me = n, this.flags &= -3;
    }
  }
  stop() {
    if (this.flags & 1) {
      for (let t = this.deps; t; t = t.nextDep)
        ss(t);
      this.deps = this.depsTail = void 0, Ss(this), this.onStop && this.onStop(), this.flags &= -2;
    }
  }
  trigger() {
    this.flags & 64 ? En.add(this) : this.scheduler ? this.scheduler() : this.runIfDirty();
  }
  /**
   * @internal
   */
  runIfDirty() {
    Un(this) && this.run();
  }
  get dirty() {
    return Un(this);
  }
}
let fr = 0, Et, Ot;
function ur(e, t = !1) {
  if (e.flags |= 8, t) {
    e.next = Ot, Ot = e;
    return;
  }
  e.next = Et, Et = e;
}
function ts() {
  fr++;
}
function ns() {
  if (--fr > 0)
    return;
  if (Ot) {
    let t = Ot;
    for (Ot = void 0; t; ) {
      const n = t.next;
      t.next = void 0, t.flags &= -9, t = n;
    }
  }
  let e;
  for (; Et; ) {
    let t = Et;
    for (Et = void 0; t; ) {
      const n = t.next;
      if (t.next = void 0, t.flags &= -9, t.flags & 1)
        try {
          t.trigger();
        } catch (s) {
          e || (e = s);
        }
      t = n;
    }
  }
  if (e) throw e;
}
function ar(e) {
  for (let t = e.deps; t; t = t.nextDep)
    t.version = -1, t.prevActiveLink = t.dep.activeLink, t.dep.activeLink = t;
}
function dr(e) {
  let t, n = e.depsTail, s = n;
  for (; s; ) {
    const r = s.prevDep;
    s.version === -1 ? (s === n && (n = r), ss(s), wi(s)) : t = s, s.dep.activeLink = s.prevActiveLink, s.prevActiveLink = void 0, s = r;
  }
  e.deps = t, e.depsTail = n;
}
function Un(e) {
  for (let t = e.deps; t; t = t.nextDep)
    if (t.dep.version !== t.version || t.dep.computed && (pr(t.dep.computed) || t.dep.version !== t.version))
      return !0;
  return !!e._dirty;
}
function pr(e) {
  if (e.flags & 4 && !(e.flags & 16) || (e.flags &= -17, e.globalVersion === It) || (e.globalVersion = It, !e.isSSR && e.flags & 128 && (!e.deps && !e._dirty || !Un(e))))
    return;
  e.flags |= 2;
  const t = e.dep, n = J, s = me;
  J = e, me = !0;
  try {
    ar(e);
    const r = e.fn(e._value);
    (t.version === 0 || Pe(r, e._value)) && (e.flags |= 128, e._value = r, t.version++);
  } catch (r) {
    throw t.version++, r;
  } finally {
    J = n, me = s, dr(e), e.flags &= -3;
  }
}
function ss(e, t = !1) {
  const { dep: n, prevSub: s, nextSub: r } = e;
  if (s && (s.nextSub = r, e.prevSub = void 0), r && (r.prevSub = s, e.nextSub = void 0), n.subs === e && (n.subs = s, !s && n.computed)) {
    n.computed.flags &= -5;
    for (let i = n.computed.deps; i; i = i.nextDep)
      ss(i, !0);
  }
  !t && !--n.sc && n.map && n.map.delete(n.key);
}
function wi(e) {
  const { prevDep: t, nextDep: n } = e;
  t && (t.nextDep = n, e.prevDep = void 0), n && (n.prevDep = t, e.nextDep = void 0);
}
let me = !0;
const hr = [];
function Ke() {
  hr.push(me), me = !1;
}
function We() {
  const e = hr.pop();
  me = e === void 0 ? !0 : e;
}
function Ss(e) {
  const { cleanup: t } = e;
  if (e.cleanup = void 0, t) {
    const n = J;
    J = void 0;
    try {
      t();
    } finally {
      J = n;
    }
  }
}
let It = 0;
class Si {
  constructor(t, n) {
    this.sub = t, this.dep = n, this.version = n.version, this.nextDep = this.prevDep = this.nextSub = this.prevSub = this.prevActiveLink = void 0;
  }
}
class rs {
  // TODO isolatedDeclarations "__v_skip"
  constructor(t) {
    this.computed = t, this.version = 0, this.activeLink = void 0, this.subs = void 0, this.map = void 0, this.key = void 0, this.sc = 0, this.__v_skip = !0;
  }
  track(t) {
    if (!J || !me || J === this.computed)
      return;
    let n = this.activeLink;
    if (n === void 0 || n.sub !== J)
      n = this.activeLink = new Si(J, this), J.deps ? (n.prevDep = J.depsTail, J.depsTail.nextDep = n, J.depsTail = n) : J.deps = J.depsTail = n, gr(n);
    else if (n.version === -1 && (n.version = this.version, n.nextDep)) {
      const s = n.nextDep;
      s.prevDep = n.prevDep, n.prevDep && (n.prevDep.nextDep = s), n.prevDep = J.depsTail, n.nextDep = void 0, J.depsTail.nextDep = n, J.depsTail = n, J.deps === n && (J.deps = s);
    }
    return n;
  }
  trigger(t) {
    this.version++, It++, this.notify(t);
  }
  notify(t) {
    ts();
    try {
      for (let n = this.subs; n; n = n.prevSub)
        n.sub.notify() && n.sub.dep.notify();
    } finally {
      ns();
    }
  }
}
function gr(e) {
  if (e.dep.sc++, e.sub.flags & 4) {
    const t = e.dep.computed;
    if (t && !e.dep.subs) {
      t.flags |= 20;
      for (let s = t.deps; s; s = s.nextDep)
        gr(s);
    }
    const n = e.dep.subs;
    n !== e && (e.prevSub = n, n && (n.nextSub = e)), e.dep.subs = e;
  }
}
const Nn = /* @__PURE__ */ new WeakMap(), rt = /* @__PURE__ */ Symbol(
  ""
), Hn = /* @__PURE__ */ Symbol(
  ""
), Rt = /* @__PURE__ */ Symbol(
  ""
);
function ie(e, t, n) {
  if (me && J) {
    let s = Nn.get(e);
    s || Nn.set(e, s = /* @__PURE__ */ new Map());
    let r = s.get(n);
    r || (s.set(n, r = new rs()), r.map = s, r.key = n), r.track();
  }
}
function Ue(e, t, n, s, r, i) {
  const o = Nn.get(e);
  if (!o) {
    It++;
    return;
  }
  const l = (f) => {
    f && f.trigger();
  };
  if (ts(), t === "clear")
    o.forEach(l);
  else {
    const f = I(e), a = f && Xn(n);
    if (f && n === "length") {
      const u = Number(s);
      o.forEach((g, C) => {
        (C === "length" || C === Rt || !Re(C) && C >= u) && l(g);
      });
    } else
      switch ((n !== void 0 || o.has(void 0)) && l(o.get(n)), a && l(o.get(Rt)), t) {
        case "add":
          f ? a && l(o.get("length")) : (l(o.get(rt)), Ye(e) && l(o.get(Hn)));
          break;
        case "delete":
          f || (l(o.get(rt)), Ye(e) && l(o.get(Hn)));
          break;
        case "set":
          Ye(e) && l(o.get(rt));
          break;
      }
  }
  ns();
}
function lt(e) {
  const t = /* @__PURE__ */ N(e);
  return t === e ? t : (ie(t, "iterate", Rt), /* @__PURE__ */ _e(e) ? t : t.map(Be));
}
function is(e) {
  return ie(e = /* @__PURE__ */ N(e), "iterate", Rt), e;
}
function Oe(e, t) {
  return /* @__PURE__ */ Xe(e) ? Vt(/* @__PURE__ */ at(e) ? Be(t) : t) : Be(t);
}
const Ci = {
  __proto__: null,
  [Symbol.iterator]() {
    return On(this, Symbol.iterator, (e) => Oe(this, e));
  },
  concat(...e) {
    return lt(this).concat(
      ...e.map((t) => I(t) ? lt(t) : t)
    );
  },
  entries() {
    return On(this, "entries", (e) => (e[1] = Oe(this, e[1]), e));
  },
  every(e, t) {
    return Ve(this, "every", e, t, void 0, arguments);
  },
  filter(e, t) {
    return Ve(
      this,
      "filter",
      e,
      t,
      (n) => n.map((s) => Oe(this, s)),
      arguments
    );
  },
  find(e, t) {
    return Ve(
      this,
      "find",
      e,
      t,
      (n) => Oe(this, n),
      arguments
    );
  },
  findIndex(e, t) {
    return Ve(this, "findIndex", e, t, void 0, arguments);
  },
  findLast(e, t) {
    return Ve(
      this,
      "findLast",
      e,
      t,
      (n) => Oe(this, n),
      arguments
    );
  },
  findLastIndex(e, t) {
    return Ve(this, "findLastIndex", e, t, void 0, arguments);
  },
  // flat, flatMap could benefit from ARRAY_ITERATE but are not straight-forward to implement
  forEach(e, t) {
    return Ve(this, "forEach", e, t, void 0, arguments);
  },
  includes(...e) {
    return An(this, "includes", e);
  },
  indexOf(...e) {
    return An(this, "indexOf", e);
  },
  join(e) {
    return lt(this).join(e);
  },
  // keys() iterator only reads `length`, no optimization required
  lastIndexOf(...e) {
    return An(this, "lastIndexOf", e);
  },
  map(e, t) {
    return Ve(this, "map", e, t, void 0, arguments);
  },
  pop() {
    return xt(this, "pop");
  },
  push(...e) {
    return xt(this, "push", e);
  },
  reduce(e, ...t) {
    return Cs(this, "reduce", e, t);
  },
  reduceRight(e, ...t) {
    return Cs(this, "reduceRight", e, t);
  },
  shift() {
    return xt(this, "shift");
  },
  // slice could use ARRAY_ITERATE but also seems to beg for range tracking
  some(e, t) {
    return Ve(this, "some", e, t, void 0, arguments);
  },
  splice(...e) {
    return xt(this, "splice", e);
  },
  toReversed() {
    return lt(this).toReversed();
  },
  toSorted(e) {
    return lt(this).toSorted(e);
  },
  toSpliced(...e) {
    return lt(this).toSpliced(...e);
  },
  unshift(...e) {
    return xt(this, "unshift", e);
  },
  values() {
    return On(this, "values", (e) => Oe(this, e));
  }
};
function On(e, t, n) {
  const s = is(e), r = s[t]();
  return s !== e && !/* @__PURE__ */ _e(e) && (r._next = r.next, r.next = () => {
    const i = r._next();
    return i.done || (i.value = n(i.value)), i;
  }), r;
}
const Ti = Array.prototype;
function Ve(e, t, n, s, r, i) {
  const o = is(e), l = o !== e && !/* @__PURE__ */ _e(e), f = o[t];
  if (f !== Ti[t]) {
    const g = f.apply(e, i);
    return l ? Be(g) : g;
  }
  let a = n;
  o !== e && (l ? a = function(g, C) {
    return n.call(this, Oe(e, g), C, e);
  } : n.length > 2 && (a = function(g, C) {
    return n.call(this, g, C, e);
  }));
  const u = f.call(o, a, s);
  return l && r ? r(u) : u;
}
function Cs(e, t, n, s) {
  const r = is(e), i = r !== e && !/* @__PURE__ */ _e(e);
  let o = n, l = !1;
  r !== e && (i ? (l = s.length === 0, o = function(a, u, g) {
    return l && (l = !1, a = Oe(e, a)), n.call(this, a, Oe(e, u), g, e);
  }) : n.length > 3 && (o = function(a, u, g) {
    return n.call(this, a, u, g, e);
  }));
  const f = r[t](o, ...s);
  return l ? Oe(e, f) : f;
}
function An(e, t, n) {
  const s = /* @__PURE__ */ N(e);
  ie(s, "iterate", Rt);
  const r = s[t](...n);
  return (r === -1 || r === !1) && /* @__PURE__ */ cs(n[0]) ? (n[0] = /* @__PURE__ */ N(n[0]), s[t](...n)) : r;
}
function xt(e, t, n = []) {
  Ke(), ts();
  const s = (/* @__PURE__ */ N(e))[t].apply(e, n);
  return ns(), We(), s;
}
const Ei = /* @__PURE__ */ Gn("__proto__,__v_isRef,__isVue"), mr = new Set(
  /* @__PURE__ */ Object.getOwnPropertyNames(Symbol).filter((e) => e !== "arguments" && e !== "caller").map((e) => Symbol[e]).filter(Re)
);
function Oi(e) {
  Re(e) || (e = String(e));
  const t = /* @__PURE__ */ N(this);
  return ie(t, "has", e), t.hasOwnProperty(e);
}
class _r {
  constructor(t = !1, n = !1) {
    this._isReadonly = t, this._isShallow = n;
  }
  get(t, n, s) {
    if (n === "__v_skip") return t.__v_skip;
    const r = this._isReadonly, i = this._isShallow;
    if (n === "__v_isReactive")
      return !r;
    if (n === "__v_isReadonly")
      return r;
    if (n === "__v_isShallow")
      return i;
    if (n === "__v_raw")
      return s === (r ? i ? Ui : vr : i ? xr : yr).get(t) || // receiver is not the reactive proxy, but has the same prototype
      // this means the receiver is a user proxy of the reactive proxy
      Object.getPrototypeOf(t) === Object.getPrototypeOf(s) ? t : void 0;
    const o = I(t);
    if (!r) {
      let f;
      if (o && (f = Ci[n]))
        return f;
      if (n === "hasOwnProperty")
        return Oi;
    }
    const l = Reflect.get(
      t,
      n,
      // if this is a proxy wrapping a ref, return methods using the raw ref
      // as receiver so that we don't have to call `toRaw` on the ref in all
      // its class methods
      /* @__PURE__ */ oe(t) ? t : s
    );
    if ((Re(n) ? mr.has(n) : Ei(n)) || (r || ie(t, "get", n), i))
      return l;
    if (/* @__PURE__ */ oe(l)) {
      const f = o && Xn(n) ? l : l.value;
      return r && z(f) ? /* @__PURE__ */ Ln(f) : f;
    }
    return z(l) ? r ? /* @__PURE__ */ Ln(l) : /* @__PURE__ */ gn(l) : l;
  }
}
class br extends _r {
  constructor(t = !1) {
    super(!1, t);
  }
  set(t, n, s, r) {
    let i = t[n];
    const o = I(t) && Xn(n);
    if (!this._isShallow) {
      const a = /* @__PURE__ */ Xe(i);
      if (!/* @__PURE__ */ _e(s) && !/* @__PURE__ */ Xe(s) && (i = /* @__PURE__ */ N(i), s = /* @__PURE__ */ N(s)), !o && /* @__PURE__ */ oe(i) && !/* @__PURE__ */ oe(s))
        return a || (i.value = s), !0;
    }
    const l = o ? Number(n) < t.length : H(t, n), f = Reflect.set(
      t,
      n,
      s,
      /* @__PURE__ */ oe(t) ? t : r
    );
    return t === /* @__PURE__ */ N(r) && f && (l ? Pe(s, i) && Ue(t, "set", n, s) : Ue(t, "add", n, s)), f;
  }
  deleteProperty(t, n) {
    const s = H(t, n);
    t[n];
    const r = Reflect.deleteProperty(t, n);
    return r && s && Ue(t, "delete", n, void 0), r;
  }
  has(t, n) {
    const s = Reflect.has(t, n);
    return (!Re(n) || !mr.has(n)) && ie(t, "has", n), s;
  }
  ownKeys(t) {
    return ie(
      t,
      "iterate",
      I(t) ? "length" : rt
    ), Reflect.ownKeys(t);
  }
}
class Ai extends _r {
  constructor(t = !1) {
    super(!0, t);
  }
  set(t, n) {
    return !0;
  }
  deleteProperty(t, n) {
    return !0;
  }
}
const Pi = /* @__PURE__ */ new br(), Mi = /* @__PURE__ */ new Ai(), Ii = /* @__PURE__ */ new br(!0);
const $n = (e) => e, qt = (e) => Reflect.getPrototypeOf(e);
function Ri(e, t, n) {
  return function(...s) {
    const r = this.__v_raw, i = /* @__PURE__ */ N(r), o = Ye(i), l = e === "entries" || e === Symbol.iterator && o, f = e === "keys" && o, a = r[e](...s), u = n ? $n : t ? Vt : Be;
    return !t && ie(
      i,
      "iterate",
      f ? Hn : rt
    ), re(
      // inheriting all iterator properties
      Object.create(a),
      {
        // iterator protocol
        next() {
          const { value: g, done: C } = a.next();
          return C ? { value: g, done: C } : {
            value: l ? [u(g[0]), u(g[1])] : u(g),
            done: C
          };
        }
      }
    );
  };
}
function Jt(e) {
  return function(...t) {
    return e === "delete" ? !1 : e === "clear" ? void 0 : this;
  };
}
function Vi(e, t) {
  const n = {
    get(r) {
      const i = this.__v_raw, o = /* @__PURE__ */ N(i), l = /* @__PURE__ */ N(r);
      e || (Pe(r, l) && ie(o, "get", r), ie(o, "get", l));
      const { has: f } = qt(o), a = t ? $n : e ? Vt : Be;
      if (f.call(o, r))
        return a(i.get(r));
      if (f.call(o, l))
        return a(i.get(l));
      i !== o && i.get(r);
    },
    get size() {
      const r = this.__v_raw;
      return !e && ie(/* @__PURE__ */ N(r), "iterate", rt), r.size;
    },
    has(r) {
      const i = this.__v_raw, o = /* @__PURE__ */ N(i), l = /* @__PURE__ */ N(r);
      return e || (Pe(r, l) && ie(o, "has", r), ie(o, "has", l)), r === l ? i.has(r) : i.has(r) || i.has(l);
    },
    forEach(r, i) {
      const o = this, l = o.__v_raw, f = /* @__PURE__ */ N(l), a = t ? $n : e ? Vt : Be;
      return !e && ie(f, "iterate", rt), l.forEach((u, g) => r.call(i, a(u), a(g), o));
    }
  };
  return re(
    n,
    e ? {
      add: Jt("add"),
      set: Jt("set"),
      delete: Jt("delete"),
      clear: Jt("clear")
    } : {
      add(r) {
        const i = /* @__PURE__ */ N(this), o = qt(i), l = /* @__PURE__ */ N(r), f = !t && !/* @__PURE__ */ _e(r) && !/* @__PURE__ */ Xe(r) ? l : r;
        return o.has.call(i, f) || Pe(r, f) && o.has.call(i, r) || Pe(l, f) && o.has.call(i, l) || (i.add(f), Ue(i, "add", f, f)), this;
      },
      set(r, i) {
        !t && !/* @__PURE__ */ _e(i) && !/* @__PURE__ */ Xe(i) && (i = /* @__PURE__ */ N(i));
        const o = /* @__PURE__ */ N(this), { has: l, get: f } = qt(o);
        let a = l.call(o, r);
        a || (r = /* @__PURE__ */ N(r), a = l.call(o, r));
        const u = f.call(o, r);
        return o.set(r, i), a ? Pe(i, u) && Ue(o, "set", r, i) : Ue(o, "add", r, i), this;
      },
      delete(r) {
        const i = /* @__PURE__ */ N(this), { has: o, get: l } = qt(i);
        let f = o.call(i, r);
        f || (r = /* @__PURE__ */ N(r), f = o.call(i, r)), l && l.call(i, r);
        const a = i.delete(r);
        return f && Ue(i, "delete", r, void 0), a;
      },
      clear() {
        const r = /* @__PURE__ */ N(this), i = r.size !== 0, o = r.clear();
        return i && Ue(
          r,
          "clear",
          void 0,
          void 0
        ), o;
      }
    }
  ), [
    "keys",
    "values",
    "entries",
    Symbol.iterator
  ].forEach((r) => {
    n[r] = Ri(r, e, t);
  }), n;
}
function os(e, t) {
  const n = Vi(e, t);
  return (s, r, i) => r === "__v_isReactive" ? !e : r === "__v_isReadonly" ? e : r === "__v_raw" ? s : Reflect.get(
    H(n, r) && r in s ? n : s,
    r,
    i
  );
}
const Fi = {
  get: /* @__PURE__ */ os(!1, !1)
}, Di = {
  get: /* @__PURE__ */ os(!1, !0)
}, ji = {
  get: /* @__PURE__ */ os(!0, !1)
};
const yr = /* @__PURE__ */ new WeakMap(), xr = /* @__PURE__ */ new WeakMap(), vr = /* @__PURE__ */ new WeakMap(), Ui = /* @__PURE__ */ new WeakMap();
function Ni(e) {
  switch (e) {
    case "Object":
    case "Array":
      return 1;
    case "Map":
    case "Set":
    case "WeakMap":
    case "WeakSet":
      return 2;
    default:
      return 0;
  }
}
// @__NO_SIDE_EFFECTS__
function gn(e) {
  return /* @__PURE__ */ Xe(e) ? e : ls(
    e,
    !1,
    Pi,
    Fi,
    yr
  );
}
// @__NO_SIDE_EFFECTS__
function Hi(e) {
  return ls(
    e,
    !1,
    Ii,
    Di,
    xr
  );
}
// @__NO_SIDE_EFFECTS__
function Ln(e) {
  return ls(
    e,
    !0,
    Mi,
    ji,
    vr
  );
}
function ls(e, t, n, s, r) {
  if (!z(e) || e.__v_raw && !(t && e.__v_isReactive) || e.__v_skip || !Object.isExtensible(e))
    return e;
  const i = r.get(e);
  if (i)
    return i;
  const o = Ni(ui(e));
  if (o === 0)
    return e;
  const l = new Proxy(
    e,
    o === 2 ? s : n
  );
  return r.set(e, l), l;
}
// @__NO_SIDE_EFFECTS__
function at(e) {
  return /* @__PURE__ */ Xe(e) ? /* @__PURE__ */ at(e.__v_raw) : !!(e && e.__v_isReactive);
}
// @__NO_SIDE_EFFECTS__
function Xe(e) {
  return !!(e && e.__v_isReadonly);
}
// @__NO_SIDE_EFFECTS__
function _e(e) {
  return !!(e && e.__v_isShallow);
}
// @__NO_SIDE_EFFECTS__
function cs(e) {
  return e ? !!e.__v_raw : !1;
}
// @__NO_SIDE_EFFECTS__
function N(e) {
  const t = e && e.__v_raw;
  return t ? /* @__PURE__ */ N(t) : e;
}
function $i(e) {
  return !H(e, "__v_skip") && Object.isExtensible(e) && rr(e, "__v_skip", !0), e;
}
const Be = (e) => z(e) ? /* @__PURE__ */ gn(e) : e, Vt = (e) => z(e) ? /* @__PURE__ */ Ln(e) : e;
// @__NO_SIDE_EFFECTS__
function oe(e) {
  return e ? e.__v_isRef === !0 : !1;
}
// @__NO_SIDE_EFFECTS__
function Li(e) {
  return Ki(e, !1);
}
function Ki(e, t) {
  return /* @__PURE__ */ oe(e) ? e : new Wi(e, t);
}
class Wi {
  constructor(t, n) {
    this.dep = new rs(), this.__v_isRef = !0, this.__v_isShallow = !1, this._rawValue = n ? t : /* @__PURE__ */ N(t), this._value = n ? t : Be(t), this.__v_isShallow = n;
  }
  get value() {
    return this.dep.track(), this._value;
  }
  set value(t) {
    const n = this._rawValue, s = this.__v_isShallow || /* @__PURE__ */ _e(t) || /* @__PURE__ */ Xe(t);
    t = s ? t : /* @__PURE__ */ N(t), Pe(t, n) && (this._rawValue = t, this._value = s ? t : Be(t), this.dep.trigger());
  }
}
function A(e) {
  return /* @__PURE__ */ oe(e) ? e.value : e;
}
const Bi = {
  get: (e, t, n) => t === "__v_raw" ? e : A(Reflect.get(e, t, n)),
  set: (e, t, n, s) => {
    const r = e[t];
    return /* @__PURE__ */ oe(r) && !/* @__PURE__ */ oe(n) ? (r.value = n, !0) : Reflect.set(e, t, n, s);
  }
};
function wr(e) {
  return /* @__PURE__ */ at(e) ? e : new Proxy(e, Bi);
}
class ki {
  constructor(t, n, s) {
    this.fn = t, this.setter = n, this._value = void 0, this.dep = new rs(this), this.__v_isRef = !0, this.deps = void 0, this.depsTail = void 0, this.flags = 16, this.globalVersion = It - 1, this.next = void 0, this.effect = this, this.__v_isReadonly = !n, this.isSSR = s;
  }
  /**
   * @internal
   */
  notify() {
    if (this.flags |= 16, !(this.flags & 8) && // avoid infinite self recursion
    J !== this)
      return ur(this, !0), !0;
  }
  get value() {
    const t = this.dep.track();
    return pr(this), t && (t.version = this.dep.version), this._value;
  }
  set value(t) {
    this.setter && this.setter(t);
  }
}
// @__NO_SIDE_EFFECTS__
function zi(e, t, n = !1) {
  let s, r;
  return D(e) ? s = e : (s = e.get, r = e.set), new ki(s, r, n);
}
const Gt = {}, nn = /* @__PURE__ */ new WeakMap();
let st;
function qi(e, t = !1, n = st) {
  if (n) {
    let s = nn.get(n);
    s || nn.set(n, s = []), s.push(e);
  }
}
function Ji(e, t, n = k) {
  const { immediate: s, deep: r, once: i, scheduler: o, augmentJob: l, call: f } = n, a = (R) => r ? R : /* @__PURE__ */ _e(R) || r === !1 || r === 0 ? Ne(R, 1) : Ne(R);
  let u, g, C, T, $ = !1, F = !1;
  if (/* @__PURE__ */ oe(e) ? (g = () => e.value, $ = /* @__PURE__ */ _e(e)) : /* @__PURE__ */ at(e) ? (g = () => a(e), $ = !0) : I(e) ? (F = !0, $ = e.some((R) => /* @__PURE__ */ at(R) || /* @__PURE__ */ _e(R)), g = () => e.map((R) => {
    if (/* @__PURE__ */ oe(R))
      return R.value;
    if (/* @__PURE__ */ at(R))
      return a(R);
    if (D(R))
      return f ? f(R, 2) : R();
  })) : D(e) ? t ? g = f ? () => f(e, 2) : e : g = () => {
    if (C) {
      Ke();
      try {
        C();
      } finally {
        We();
      }
    }
    const R = st;
    st = u;
    try {
      return f ? f(e, 3, [T]) : e(T);
    } finally {
      st = R;
    }
  } : g = Ie, t && r) {
    const R = g, ee = r === !0 ? 1 / 0 : r;
    g = () => Ne(R(), ee);
  }
  const Z = vi(), G = () => {
    u.stop(), Z && Z.active && Yn(Z.effects, u);
  };
  if (i && t) {
    const R = t;
    t = (...ee) => {
      const ye = R(...ee);
      return G(), ye;
    };
  }
  let U = F ? new Array(e.length).fill(Gt) : Gt;
  const L = (R) => {
    if (!(!(u.flags & 1) || !u.dirty && !R))
      if (t) {
        const ee = u.run();
        if (R || r || $ || (F ? ee.some((ye, xe) => Pe(ye, U[xe])) : Pe(ee, U))) {
          C && C();
          const ye = st;
          st = u;
          try {
            const xe = [
              ee,
              // pass undefined as the old value when it's changed for the first time
              U === Gt ? void 0 : F && U[0] === Gt ? [] : U,
              T
            ];
            U = ee, f ? f(t, 3, xe) : (
              // @ts-expect-error
              t(...xe)
            );
          } finally {
            st = ye;
          }
        }
      } else
        u.run();
  };
  return l && l(L), u = new cr(g), u.scheduler = o ? () => o(L, !1) : L, T = (R) => qi(R, !1, u), C = u.onStop = () => {
    const R = nn.get(u);
    if (R) {
      if (f)
        f(R, 4);
      else
        for (const ee of R) ee();
      nn.delete(u);
    }
  }, t ? s ? L(!0) : U = u.run() : o ? o(L.bind(null, !0), !0) : u.run(), G.pause = u.pause.bind(u), G.resume = u.resume.bind(u), G.stop = G, G;
}
function Ne(e, t = 1 / 0, n) {
  if (t <= 0 || !z(e) || e.__v_skip || (n = n || /* @__PURE__ */ new Map(), (n.get(e) || 0) >= t))
    return e;
  if (n.set(e, t), t--, /* @__PURE__ */ oe(e))
    Ne(e.value, t, n);
  else if (I(e))
    for (let s = 0; s < e.length; s++)
      Ne(e[s], t, n);
  else if ($e(e) || Ye(e))
    e.forEach((s) => {
      Ne(s, t, n);
    });
  else if (nr(e)) {
    for (const s in e)
      Ne(e[s], t, n);
    for (const s of Object.getOwnPropertySymbols(e))
      Object.prototype.propertyIsEnumerable.call(e, s) && Ne(e[s], t, n);
  }
  return e;
}
/**
* @vue/runtime-core v3.5.42
* (c) 2018-present Yuxi (Evan) You and Vue contributors
* @license MIT
**/
function $t(e, t, n, s) {
  try {
    return s ? e(...s) : e();
  } catch (r) {
    mn(r, t, n);
  }
}
function be(e, t, n, s) {
  if (D(e)) {
    const r = $t(e, t, n, s);
    return r && er(r) && r.catch((i) => {
      mn(i, t, n);
    }), r;
  }
  if (I(e)) {
    const r = [];
    for (let i = 0; i < e.length; i++)
      r.push(be(e[i], t, n, s));
    return r;
  }
}
function mn(e, t, n, s = !0) {
  const r = t ? t.vnode : null, { errorHandler: i, throwUnhandledErrorInProduction: o } = t && t.appContext.config || k;
  if (t) {
    let l = t.parent;
    const f = t.proxy, a = `https://vuejs.org/error-reference/#runtime-${n}`;
    for (; l; ) {
      const u = l.ec;
      if (u) {
        for (let g = 0; g < u.length; g++)
          if (u[g](e, f, a) === !1)
            return;
      }
      l = l.parent;
    }
    if (i) {
      Ke(), $t(i, null, 10, [
        e,
        f,
        a
      ]), We();
      return;
    }
  }
  Gi(e, n, r, s, o);
}
function Gi(e, t, n, s = !0, r = !1) {
  if (r)
    throw e;
  console.error(e);
}
const fe = [];
let Ee = -1;
const dt = [];
let Je = null, ct = 0;
const Sr = /* @__PURE__ */ Promise.resolve();
let sn = null;
function Cr(e) {
  const t = sn || Sr;
  return e ? t.then(this ? e.bind(this) : e) : t;
}
function Yi(e) {
  let t = Ee + 1, n = fe.length;
  for (; t < n; ) {
    const s = t + n >>> 1, r = fe[s], i = Ft(r);
    i < e || i === e && r.flags & 2 ? t = s + 1 : n = s;
  }
  return t;
}
function fs(e) {
  if (!(e.flags & 1)) {
    const t = Ft(e), n = fe[fe.length - 1];
    !n || // fast path when the job id is larger than the tail
    !(e.flags & 2) && t >= Ft(n) ? fe.push(e) : fe.splice(Yi(t), 0, e), e.flags |= 1, Tr();
  }
}
function Tr() {
  sn || (sn = Sr.then(Or));
}
function Xi(e) {
  if (!I(e))
    Je && e.id === -1 ? Je.splice(ct + 1, 0, e) : e.flags & 1 || (dt.push(e), e.flags |= 1);
  else
    for (let t = 0; t < e.length; t++)
      dt.push(e[t]);
  Tr();
}
function Ts(e, t, n = Ee + 1) {
  for (; n < fe.length; n++) {
    const s = fe[n];
    if (s && s.flags & 2) {
      if (e && s.id !== e.uid)
        continue;
      fe.splice(n, 1), n--, s.flags & 4 && (s.flags &= -2), s(), s.flags & 4 || (s.flags &= -2);
    }
  }
}
function Er(e) {
  if (dt.length) {
    const t = [...new Set(dt)].sort(
      (n, s) => Ft(n) - Ft(s)
    );
    if (dt.length = 0, Je) {
      for (let n = 0; n < t.length; n++)
        Je.push(t[n]);
      return;
    }
    for (Je = t, ct = 0; ct < Je.length; ct++) {
      const n = Je[ct];
      n.flags & 4 && (n.flags &= -2), n.flags & 8 || n(), n.flags &= -2;
    }
    Je = null, ct = 0;
  }
}
const Ft = (e) => e.id == null ? e.flags & 2 ? -1 : 1 / 0 : e.id;
function Or(e) {
  try {
    for (Ee = 0; Ee < fe.length; Ee++) {
      const t = fe[Ee];
      t && !(t.flags & 8) && (t.flags & 4 && (t.flags &= -2), $t(
        t,
        t.i,
        t.i ? 15 : 14
      ), t.flags & 4 || (t.flags &= -2));
    }
  } finally {
    for (; Ee < fe.length; Ee++) {
      const t = fe[Ee];
      t && (t.flags &= -2);
    }
    Ee = -1, fe.length = 0, Er(), sn = null, (fe.length || dt.length) && Or();
  }
}
let he = null, Ar = null;
function rn(e) {
  const t = he;
  return he = e, Ar = e && e.type.__scopeId || null, t;
}
function Zi(e, t = he, n) {
  if (!t || e._n)
    return e;
  const s = (...r) => {
    s._d && js(-1);
    const i = rn(t), o = it.length;
    let l;
    try {
      l = e(...r);
    } finally {
      for (let f = it.length; f > o; f--) Zr();
      rn(i), s._d && js(1);
    }
    return l;
  };
  return s._n = !0, s._c = !0, s._d = !0, s;
}
function B(e, t) {
  if (he === null)
    return e;
  const n = vn(he), s = e.dirs || (e.dirs = []);
  for (let r = 0; r < t.length; r++) {
    let [i, o, l, f = k] = t[r];
    i && (D(i) && (i = {
      mounted: i,
      updated: i
    }), i.deep && Ne(o), s.push({
      dir: i,
      instance: n,
      value: o,
      oldValue: void 0,
      arg: l,
      modifiers: f
    }));
  }
  return e;
}
function tt(e, t, n, s) {
  const r = e.dirs, i = t && t.dirs;
  for (let o = 0; o < r.length; o++) {
    const l = r[o];
    i && (l.oldValue = i[o].value);
    let f = l.dir[s];
    f && (Ke(), be(f, n, 8, [
      e.el,
      l,
      e,
      t
    ]), We());
  }
}
function Qi(e, t) {
  if (ue) {
    let n = ue.provides;
    const s = ue.parent && ue.parent.provides;
    s === n && (n = ue.provides = Object.create(s)), n[e] = t;
  }
}
function en(e, t, n = !1) {
  const s = el();
  if (s || pt) {
    let r = pt ? pt._context.provides : s ? s.parent == null || s.ce ? s.vnode.appContext && s.vnode.appContext.provides : s.parent.provides : void 0;
    if (r && e in r)
      return r[e];
    if (arguments.length > 1)
      return n && D(t) ? t.call(s && s.proxy) : t;
  }
}
const eo = /* @__PURE__ */ Symbol.for("v-scx"), to = () => en(eo);
function Pn(e, t, n) {
  return Pr(e, t, n);
}
function Pr(e, t, n = k) {
  const { immediate: s, deep: r, flush: i, once: o } = n, l = re({}, n), f = t && s || !t && i !== "post";
  let a;
  if (Ut) {
    if (i === "sync") {
      const T = to();
      a = T.__watcherHandles || (T.__watcherHandles = []);
    } else if (!f) {
      const T = () => {
      };
      return T.stop = Ie, T.resume = Ie, T.pause = Ie, T;
    }
  }
  const u = ue;
  l.call = (T, $, F) => be(T, u, $, F);
  let g = !1;
  i === "post" ? l.scheduler = (T) => {
    ae(T, u && u.suspense);
  } : i !== "sync" && (g = !0, l.scheduler = (T, $) => {
    $ ? T() : fs(T);
  }), l.augmentJob = (T) => {
    t && (T.flags |= 4), g && (T.flags |= 2, u && (T.id = u.uid, T.i = u));
  };
  const C = Ji(e, t, l);
  return Ut && (a ? a.push(C) : f && C()), C;
}
function no(e, t, n) {
  const s = this.proxy, r = X(e) ? e.includes(".") ? Mr(s, e) : () => s[e] : e.bind(s, s);
  let i;
  D(t) ? i = t : (i = t.handler, n = t);
  const o = Lt(this), l = Pr(r, i.bind(s), n);
  return o(), l;
}
function Mr(e, t) {
  const n = t.split(".");
  return () => {
    let s = e;
    for (let r = 0; r < n.length && s; r++)
      s = s[n[r]];
    return s;
  };
}
const so = /* @__PURE__ */ Symbol("_vte"), _n = (e) => e.__isTeleport, Mn = /* @__PURE__ */ Symbol("_leaveCb");
function ro(e) {
  let t = e[0];
  if (e.length > 1) {
    for (const n of e)
      if (n.type !== ke) {
        t = n;
        break;
      }
  }
  return t;
}
function Ir(e) {
  if (!as(e))
    return _n(e.type) && e.children ? ro(e.children) : e;
  if (e.component)
    return e.component.subTree;
  const { shapeFlag: t, children: n } = e;
  if (n) {
    if (t & 16)
      return n[0];
    if (t & 32 && D(n.default))
      return n.default();
  }
}
function us(e, t) {
  if (e.shapeFlag & 6 && e.component) {
    e.transition = t;
    const n = e.component.subTree;
    us(
      _n(n.type) && Ir(n) || n,
      t
    );
  } else e.shapeFlag & 128 ? (e.ssContent.transition = t.clone(e.ssContent), e.ssFallback.transition = t.clone(e.ssFallback)) : e.transition = t;
}
// @__NO_SIDE_EFFECTS__
function io(e, t) {
  return D(e) ? (
    // #8236: extend call and options.name access are considered side-effects
    // by Rollup, so we have to wrap it in a pure-annotated IIFE.
    re({ name: e.name }, t, { setup: e })
  ) : e;
}
function Rr(e) {
  e.ids = [e.ids[0] + e.ids[2]++ + "-", 0, 0];
}
function Es(e, t) {
  let n;
  return !!((n = Object.getOwnPropertyDescriptor(e, t)) && !n.configurable);
}
const on = /* @__PURE__ */ new WeakMap();
function At(e, t, n, s, r = !1) {
  if (I(e)) {
    e.forEach(
      (F, Z) => At(
        F,
        t && (I(t) ? t[Z] : t),
        n,
        s,
        r
      )
    );
    return;
  }
  if (Pt(s) && !r) {
    s.shapeFlag & 512 && s.type.__asyncResolved && s.component.subTree.component && At(e, t, n, s.component.subTree);
    return;
  }
  const i = s.shapeFlag & 4 ? vn(s.component) : s.el, o = r ? null : i, { i: l, r: f } = e, a = t && t.r, u = l.refs === k ? l.refs = {} : l.refs, g = l.setupState, C = /* @__PURE__ */ N(g), T = g === k ? Qs : (F) => Es(u, F) ? !1 : H(C, F), $ = (F, Z) => !(Z && Es(u, Z));
  if (a != null && a !== f) {
    if (Os(t), X(a))
      u[a] = null, T(a) && (g[a] = null);
    else if (/* @__PURE__ */ oe(a)) {
      const F = t;
      $(a, F.k) && (a.value = null), F.k && (u[F.k] = null);
    }
  }
  if (D(f))
    $t(f, l, 12, [o, u]);
  else {
    const F = X(f), Z = /* @__PURE__ */ oe(f);
    if (F || Z) {
      const G = () => {
        if (e.f) {
          const U = F ? T(f) ? g[f] : u[f] : $() || !e.k ? f.value : u[e.k];
          if (r)
            I(U) && Yn(U, i);
          else if (I(U))
            U.includes(i) || U.push(i);
          else if (F)
            u[f] = [i], T(f) && (g[f] = u[f]);
          else {
            const L = [i];
            $(f, e.k) && (f.value = L), e.k && (u[e.k] = L);
          }
        } else F ? (u[f] = o, T(f) && (g[f] = o)) : Z && ($(f, e.k) && (f.value = o), e.k && (u[e.k] = o));
      };
      if (o) {
        const U = () => {
          G(), on.delete(e);
        };
        U.id = -1, on.set(e, U), ae(U, n);
      } else
        Os(e), G();
    }
  }
}
function Os(e) {
  const t = on.get(e);
  t && (t.flags |= 8, on.delete(e));
}
hn().requestIdleCallback;
hn().cancelIdleCallback;
const Pt = (e) => !!e.type.__asyncLoader, as = (e) => e.type.__isKeepAlive;
function oo(e, t) {
  Vr(e, "a", t);
}
function lo(e, t) {
  Vr(e, "da", t);
}
function Vr(e, t, n = ue) {
  const s = e.__wdc || (e.__wdc = () => {
    let r = n;
    for (; r; ) {
      if (r.isDeactivated)
        return;
      r = r.parent;
    }
    return e();
  });
  if (bn(t, s, n), n) {
    let r = n.parent;
    for (; r && r.parent; )
      as(r.parent.vnode) && co(s, t, n, r), r = r.parent;
  }
}
function co(e, t, n, s) {
  const r = bn(
    t,
    e,
    s,
    !0
    /* prepend */
  );
  Fr(() => {
    Yn(s[t], r);
  }, n);
}
function bn(e, t, n = ue, s = !1) {
  if (n) {
    const r = n[e] || (n[e] = []), i = t.__weh || (t.__weh = (...o) => {
      Ke();
      const l = Lt(n), f = be(t, n, e, o);
      return l(), We(), f;
    });
    return s ? r.unshift(i) : r.push(i), i;
  }
}
const ze = (e) => (t, n = ue) => {
  (!Ut || e === "sp") && bn(e, (...s) => t(...s), n);
}, fo = ze("bm"), uo = ze("m"), ao = ze(
  "bu"
), po = ze("u"), ho = ze(
  "bum"
), Fr = ze("um"), go = ze(
  "sp"
), mo = ze("rtg"), _o = ze("rtc");
function bo(e, t = ue) {
  bn("ec", e, t);
}
const yo = /* @__PURE__ */ Symbol.for("v-ndc"), Kn = (e) => e ? ni(e) ? vn(e) : Kn(e.parent) : null, Mt = (
  // Move PURE marker to new line to workaround compiler discarding it
  // due to type annotation
  /* @__PURE__ */ re(/* @__PURE__ */ Object.create(null), {
    $: (e) => e,
    $el: (e) => e.vnode.el,
    $data: (e) => e.data,
    $props: (e) => e.props,
    $attrs: (e) => e.attrs,
    $slots: (e) => e.slots,
    $refs: (e) => e.refs,
    $parent: (e) => Kn(e.parent),
    $root: (e) => Kn(e.root),
    $host: (e) => e.ce,
    $emit: (e) => e.emit,
    $options: (e) => jr(e),
    $forceUpdate: (e) => e.f || (e.f = () => {
      fs(e.update);
    }),
    $nextTick: (e) => e.n || (e.n = Cr.bind(e.proxy)),
    $watch: (e) => no.bind(e)
  })
), In = (e, t) => e !== k && !e.__isScriptSetup && H(e, t), xo = {
  get({ _: e }, t) {
    if (t === "__v_skip")
      return !0;
    const { ctx: n, setupState: s, data: r, props: i, accessCache: o, type: l, appContext: f } = e;
    if (t[0] !== "$") {
      const C = o[t];
      if (C !== void 0)
        switch (C) {
          case 1:
            return s[t];
          case 2:
            return r[t];
          case 4:
            return n[t];
          case 3:
            return i[t];
        }
      else {
        if (In(s, t))
          return o[t] = 1, s[t];
        if (r !== k && H(r, t))
          return o[t] = 2, r[t];
        if (H(i, t))
          return o[t] = 3, i[t];
        if (n !== k && H(n, t))
          return o[t] = 4, n[t];
        Wn && (o[t] = 0);
      }
    }
    const a = Mt[t];
    let u, g;
    if (a)
      return t === "$attrs" && ie(e.attrs, "get", ""), a(e);
    if (
      // css module (injected by vue-loader)
      (u = l.__cssModules) && (u = u[t])
    )
      return u;
    if (n !== k && H(n, t))
      return o[t] = 4, n[t];
    if (
      // global properties
      g = f.config.globalProperties, H(g, t)
    )
      return g[t];
  },
  set({ _: e }, t, n) {
    const { data: s, setupState: r, ctx: i } = e;
    return In(r, t) ? (r[t] = n, !0) : s !== k && H(s, t) ? (s[t] = n, !0) : H(e.props, t) || t[0] === "$" && t.slice(1) in e ? !1 : (i[t] = n, !0);
  },
  has({
    _: { data: e, setupState: t, accessCache: n, ctx: s, appContext: r, props: i, type: o }
  }, l) {
    let f;
    return !!(n[l] || e !== k && l[0] !== "$" && H(e, l) || In(t, l) || H(i, l) || H(s, l) || H(Mt, l) || H(r.config.globalProperties, l) || (f = o.__cssModules) && f[l]);
  },
  defineProperty(e, t, n) {
    return n.get != null ? e._.accessCache[t] = 0 : H(n, "value") && this.set(e, t, n.value, null), Reflect.defineProperty(e, t, n);
  }
};
function As(e) {
  return I(e) ? e.reduce(
    (t, n) => (t[n] = null, t),
    {}
  ) : e;
}
let Wn = !0;
function vo(e) {
  const t = jr(e), n = e.proxy, s = e.ctx;
  Wn = !1, t.beforeCreate && Ps(t.beforeCreate, e, "bc");
  const {
    // state
    data: r,
    computed: i,
    methods: o,
    watch: l,
    provide: f,
    inject: a,
    // lifecycle
    created: u,
    beforeMount: g,
    mounted: C,
    beforeUpdate: T,
    updated: $,
    activated: F,
    deactivated: Z,
    beforeDestroy: G,
    beforeUnmount: U,
    destroyed: L,
    unmounted: R,
    render: ee,
    renderTracked: ye,
    renderTriggered: xe,
    errorCaptured: qe,
    serverPrefetch: Kt,
    // public API
    expose: Ze,
    inheritAttrs: mt,
    // assets
    components: Wt,
    directives: Bt,
    filters: wn
  } = t;
  if (a && wo(a, s, null), o)
    for (const Y in o) {
      const q = o[Y];
      D(q) && (s[Y] = q.bind(n));
    }
  if (r) {
    const Y = r.call(n, n);
    z(Y) && (e.data = /* @__PURE__ */ gn(Y));
  }
  if (Wn = !0, i)
    for (const Y in i) {
      const q = i[Y], Qe = D(q) ? q.bind(n, n) : D(q.get) ? q.get.bind(n, n) : Ie, kt = !D(q) && D(q.set) ? q.set.bind(n) : Ie, et = ri({
        get: Qe,
        set: kt
      });
      Object.defineProperty(s, Y, {
        enumerable: !0,
        configurable: !0,
        get: () => et.value,
        set: (ve) => et.value = ve
      });
    }
  if (l)
    for (const Y in l)
      Dr(l[Y], s, n, Y);
  if (f) {
    const Y = D(f) ? f.call(n) : f;
    Reflect.ownKeys(Y).forEach((q) => {
      Qi(q, Y[q]);
    });
  }
  u && Ps(u, e, "c");
  function le(Y, q) {
    I(q) ? q.forEach((Qe) => Y(Qe.bind(n))) : q && Y(q.bind(n));
  }
  if (le(fo, g), le(uo, C), le(ao, T), le(po, $), le(oo, F), le(lo, Z), le(bo, qe), le(_o, ye), le(mo, xe), le(ho, U), le(Fr, R), le(go, Kt), I(Ze))
    if (Ze.length) {
      const Y = e.exposed || (e.exposed = {});
      Ze.forEach((q) => {
        Object.defineProperty(Y, q, {
          get: () => n[q],
          set: (Qe) => n[q] = Qe,
          enumerable: !0
        });
      });
    } else e.exposed || (e.exposed = {});
  ee && e.render === Ie && (e.render = ee), mt != null && (e.inheritAttrs = mt), Wt && (e.components = Wt), Bt && (e.directives = Bt), Kt && Rr(e);
}
function wo(e, t, n = Ie) {
  I(e) && (e = Bn(e));
  for (const s in e) {
    const r = e[s];
    let i;
    z(r) ? "default" in r ? i = en(
      r.from || s,
      r.default,
      !0
    ) : i = en(r.from || s) : i = en(r), /* @__PURE__ */ oe(i) ? Object.defineProperty(t, s, {
      enumerable: !0,
      configurable: !0,
      get: () => i.value,
      set: (o) => i.value = o
    }) : t[s] = i;
  }
}
function Ps(e, t, n) {
  be(
    I(e) ? e.map((s) => s.bind(t.proxy)) : e.bind(t.proxy),
    t,
    n
  );
}
function Dr(e, t, n, s) {
  let r = s.includes(".") ? Mr(n, s) : () => n[s];
  if (X(e)) {
    const i = t[e];
    D(i) && Pn(r, i);
  } else if (D(e))
    Pn(r, e.bind(n));
  else if (z(e))
    if (I(e))
      e.forEach((i) => Dr(i, t, n, s));
    else {
      const i = D(e.handler) ? e.handler.bind(n) : t[e.handler];
      D(i) && Pn(r, i, e);
    }
}
function jr(e) {
  const t = e.type, { mixins: n, extends: s } = t, {
    mixins: r,
    optionsCache: i,
    config: { optionMergeStrategies: o }
  } = e.appContext, l = i.get(t);
  let f;
  return l ? f = l : !r.length && !n && !s ? f = t : (f = {}, r.length && r.forEach(
    (a) => ln(f, a, o, !0)
  ), ln(f, t, o)), z(t) && i.set(t, f), f;
}
function ln(e, t, n, s = !1) {
  const { mixins: r, extends: i } = t;
  i && ln(e, i, n, !0), r && r.forEach(
    (o) => ln(e, o, n, !0)
  );
  for (const o in t)
    if (!(s && o === "expose")) {
      const l = So[o] || n && n[o];
      e[o] = l ? l(e[o], t[o]) : t[o];
    }
  return e;
}
const So = {
  data: Ms,
  props: Is,
  emits: Is,
  // objects
  methods: St,
  computed: St,
  // lifecycle
  beforeCreate: ce,
  created: ce,
  beforeMount: ce,
  mounted: ce,
  beforeUpdate: ce,
  updated: ce,
  beforeDestroy: ce,
  beforeUnmount: ce,
  destroyed: ce,
  unmounted: ce,
  activated: ce,
  deactivated: ce,
  errorCaptured: ce,
  serverPrefetch: ce,
  // assets
  components: St,
  directives: St,
  // watch
  watch: To,
  // provide / inject
  provide: Ms,
  inject: Co
};
function Ms(e, t) {
  return t ? e ? function() {
    return re(
      D(e) ? e.call(this, this) : e,
      D(t) ? t.call(this, this) : t
    );
  } : t : e;
}
function Co(e, t) {
  return St(Bn(e), Bn(t));
}
function Bn(e) {
  if (I(e)) {
    const t = {};
    for (let n = 0; n < e.length; n++)
      t[e[n]] = e[n];
    return t;
  }
  return e;
}
function ce(e, t) {
  return e ? [...new Set([].concat(e, t))] : t;
}
function St(e, t) {
  return e ? re(/* @__PURE__ */ Object.create(null), e, t) : t;
}
function Is(e, t) {
  return e ? I(e) && I(t) ? [.../* @__PURE__ */ new Set([...e, ...t])] : re(
    /* @__PURE__ */ Object.create(null),
    As(e),
    As(t ?? {})
  ) : t;
}
function To(e, t) {
  if (!e) return t;
  if (!t) return e;
  const n = re(/* @__PURE__ */ Object.create(null), e);
  for (const s in t)
    n[s] = ce(e[s], t[s]);
  return n;
}
function Ur() {
  return {
    app: null,
    config: {
      isNativeTag: Qs,
      performance: !1,
      globalProperties: {},
      optionMergeStrategies: {},
      errorHandler: void 0,
      warnHandler: void 0,
      compilerOptions: {}
    },
    mixins: [],
    components: {},
    directives: {},
    provides: /* @__PURE__ */ Object.create(null),
    optionsCache: /* @__PURE__ */ new WeakMap(),
    propsCache: /* @__PURE__ */ new WeakMap(),
    emitsCache: /* @__PURE__ */ new WeakMap()
  };
}
let Eo = 0;
function Oo(e, t) {
  return function(s, r = null) {
    D(s) || (s = re({}, s)), r != null && !z(r) && (r = null);
    const i = Ur(), o = /* @__PURE__ */ new WeakSet(), l = [];
    let f = !1;
    const a = i.app = {
      _uid: Eo++,
      _component: s,
      _props: r,
      _container: null,
      _context: i,
      _instance: null,
      version: ol,
      get config() {
        return i.config;
      },
      set config(u) {
      },
      use(u, ...g) {
        return o.has(u) || (u && D(u.install) ? (o.add(u), u.install(a, ...g)) : D(u) && (o.add(u), u(a, ...g))), a;
      },
      mixin(u) {
        return i.mixins.includes(u) || i.mixins.push(u), a;
      },
      component(u, g) {
        return g ? (i.components[u] = g, a) : i.components[u];
      },
      directive(u, g) {
        return g ? (i.directives[u] = g, a) : i.directives[u];
      },
      mount(u, g, C) {
        if (!f) {
          const T = a._ceVNode || He(s, r);
          return T.appContext = i, C === !0 ? C = "svg" : C === !1 && (C = void 0), e(T, u, C), f = !0, a._container = u, u.__vue_app__ = a, vn(T.component);
        }
      },
      onUnmount(u) {
        l.push(u);
      },
      unmount() {
        f && (be(
          l,
          a._instance,
          16
        ), e(null, a._container), delete a._container.__vue_app__);
      },
      provide(u, g) {
        return i.provides[u] = g, a;
      },
      runWithContext(u) {
        const g = pt;
        pt = a;
        try {
          return u();
        } finally {
          pt = g;
        }
      }
    };
    return a;
  };
}
let pt = null;
const Ao = (e, t) => t === "modelValue" || t === "model-value" ? e.modelModifiers : e[`${t}Modifiers`] || e[`${ge(t)}Modifiers`] || e[`${ot(t)}Modifiers`];
function Po(e, t, ...n) {
  if (e.isUnmounted) return;
  const s = e.vnode.props || k;
  let r = n;
  const i = t.startsWith("update:"), o = i && Ao(s, t.slice(7));
  o && (o.trim && (r = n.map((u) => X(u) ? u.trim() : u)), o.number && (r = r.map(pn)));
  let l, f = s[l = Cn(t)] || // also try camelCase event handler (#2249)
  s[l = Cn(ge(t))];
  !f && i && (f = s[l = Cn(ot(t))]), f && be(
    f,
    e,
    6,
    r
  );
  const a = s[l + "Once"];
  if (a) {
    if (!e.emitted)
      e.emitted = {};
    else if (e.emitted[l])
      return;
    e.emitted[l] = !0, be(
      a,
      e,
      6,
      r
    );
  }
}
const Mo = /* @__PURE__ */ new WeakMap();
function Nr(e, t, n = !1) {
  const s = n ? Mo : t.emitsCache, r = s.get(e);
  if (r !== void 0)
    return r;
  const i = e.emits;
  let o = {}, l = !1;
  if (!D(e)) {
    const f = (a) => {
      const u = Nr(a, t, !0);
      u && (l = !0, re(o, u));
    };
    !n && t.mixins.length && t.mixins.forEach(f), e.extends && f(e.extends), e.mixins && e.mixins.forEach(f);
  }
  return !i && !l ? (z(e) && s.set(e, null), null) : (I(i) ? i.forEach((f) => o[f] = null) : re(o, i), z(e) && s.set(e, o), o);
}
function yn(e, t) {
  return !e || !un(t) ? !1 : (t = t.slice(2), t = t === "Once" ? t : t.replace(/Once$/, ""), H(e, t[0].toLowerCase() + t.slice(1)) || H(e, ot(t)) || H(e, t));
}
function Rs(e) {
  const {
    type: t,
    vnode: n,
    proxy: s,
    withProxy: r,
    propsOptions: [i],
    slots: o,
    attrs: l,
    emit: f,
    render: a,
    renderCache: u,
    props: g,
    data: C,
    setupState: T,
    ctx: $,
    inheritAttrs: F
  } = e, Z = rn(e);
  let G, U;
  try {
    if (n.shapeFlag & 4) {
      const R = r || s, ee = R;
      G = Ae(
        a.call(
          ee,
          R,
          u,
          g,
          T,
          C,
          $
        )
      ), U = l;
    } else {
      const R = t;
      G = Ae(
        R.length > 1 ? R(
          g,
          { attrs: l, slots: o, emit: f }
        ) : R(
          g,
          null
        )
      ), U = t.props ? l : Io(l);
    }
  } catch (R) {
    it.length = 0, mn(R, e, 1), G = He(ke);
  }
  let L = G;
  if (U && F !== !1) {
    const R = Object.keys(U), { shapeFlag: ee } = L;
    R.length && ee & 7 && (i && R.some(an) && (U = Ro(
      U,
      i
    )), L = ht(L, U, !1, !0));
  }
  if (n.dirs && (L = ht(L, null, !1, !0), L.dirs = L.dirs ? L.dirs.concat(n.dirs) : n.dirs), n.transition) {
    const R = _n(L.type) && Ir(L) || L;
    us(R, n.transition);
  }
  return G = L, rn(Z), G;
}
const Io = (e) => {
  let t;
  for (const n in e)
    (n === "class" || n === "style" || un(n)) && ((t || (t = {}))[n] = e[n]);
  return t;
}, Ro = (e, t) => {
  const n = {};
  for (const s in e)
    (!an(s) || !(s.slice(9) in t)) && (n[s] = e[s]);
  return n;
};
function Vo(e, t, n) {
  const { props: s, children: r, component: i } = e, { props: o, children: l, patchFlag: f } = t, a = i.emitsOptions;
  if (t.dirs || t.transition)
    return !0;
  if (n && f >= 0) {
    if (f & 1024)
      return !0;
    if (f & 16)
      return s ? Vs(s, o, a) : !!o;
    if (f & 8) {
      const u = t.dynamicProps;
      for (let g = 0; g < u.length; g++) {
        const C = u[g];
        if (Hr(o, s, C) && !yn(a, C))
          return !0;
      }
    }
  } else
    return (r || l) && (!l || !l.$stable) ? !0 : s === o ? !1 : s ? o ? Vs(s, o, a) : !0 : !!o;
  return !1;
}
function Vs(e, t, n) {
  const s = Object.keys(t);
  if (s.length !== Object.keys(e).length)
    return !0;
  for (let r = 0; r < s.length; r++) {
    const i = s[r];
    if (Hr(t, e, i) && !yn(n, i))
      return !0;
  }
  return !1;
}
function Hr(e, t, n) {
  const s = e[n], r = t[n];
  return n === "style" && z(s) && z(r) ? !Le(s, r) : s !== r;
}
function Fo({ vnode: e, parent: t, suspense: n }, s) {
  for (; t; ) {
    const r = t.subTree;
    if (r.suspense && r.suspense.activeBranch === e && (r.suspense.vnode.el = r.el = s, e = r), r === e)
      (e = t.vnode).el = s, t = t.parent;
    else
      break;
  }
  n && n.activeBranch === e && (n.vnode.el = s);
}
const $r = {}, Lr = () => Object.create($r), Kr = (e) => Object.getPrototypeOf(e) === $r;
function Do(e, t, n, s = !1) {
  const r = {}, i = Lr();
  e.propsDefaults = /* @__PURE__ */ Object.create(null), Wr(e, t, r, i);
  for (const o in e.propsOptions[0])
    o in r || (r[o] = void 0);
  n ? e.props = s ? r : /* @__PURE__ */ Hi(r) : e.type.props ? e.props = r : e.props = i, e.attrs = i;
}
function jo(e, t, n, s) {
  const {
    props: r,
    attrs: i,
    vnode: { patchFlag: o }
  } = e, l = /* @__PURE__ */ N(r), [f] = e.propsOptions;
  let a = !1;
  if (
    // always force full diff in dev
    // - #1942 if hmr is enabled with sfc component
    // - vite#872 non-sfc component used by sfc component
    (s || o > 0) && !(o & 16)
  ) {
    if (o & 8) {
      const u = e.vnode.dynamicProps;
      for (let g = 0; g < u.length; g++) {
        let C = u[g];
        if (yn(e.emitsOptions, C))
          continue;
        const T = t[C];
        if (f)
          if (H(i, C))
            T !== i[C] && (i[C] = T, a = !0);
          else {
            const $ = ge(C);
            r[$] = kn(
              f,
              l,
              $,
              T,
              e,
              !1
            );
          }
        else
          T !== i[C] && (i[C] = T, a = !0);
      }
    }
  } else {
    Wr(e, t, r, i) && (a = !0);
    let u;
    for (const g in l)
      (!t || // for camelCase
      !H(t, g) && // it's possible the original props was passed in as kebab-case
      // and converted to camelCase (#955)
      ((u = ot(g)) === g || !H(t, u))) && (f ? n && // for camelCase
      (n[g] !== void 0 || // for kebab-case
      n[u] !== void 0) && (r[g] = kn(
        f,
        l,
        g,
        void 0,
        e,
        !0
      )) : delete r[g]);
    if (i !== l)
      for (const g in i)
        (!t || !H(t, g)) && (delete i[g], a = !0);
  }
  a && Ue(e.attrs, "set", "");
}
function Wr(e, t, n, s) {
  const [r, i] = e.propsOptions;
  let o = !1, l;
  if (t)
    for (let f in t) {
      if (Tt(f))
        continue;
      const a = t[f];
      let u;
      r && H(r, u = ge(f)) ? !i || !i.includes(u) ? n[u] = a : (l || (l = {}))[u] = a : yn(e.emitsOptions, f) || (!(f in s) || a !== s[f]) && (s[f] = a, o = !0);
    }
  if (i) {
    const f = /* @__PURE__ */ N(n), a = l || k;
    for (let u = 0; u < i.length; u++) {
      const g = i[u];
      n[g] = kn(
        r,
        f,
        g,
        a[g],
        e,
        !H(a, g)
      );
    }
  }
  return o;
}
function kn(e, t, n, s, r, i) {
  const o = e[n];
  if (o != null) {
    const l = H(o, "default");
    if (l && s === void 0) {
      const f = o.default;
      if (o.type !== Function && !o.skipFactory && D(f)) {
        const { propsDefaults: a } = r;
        if (n in a)
          s = a[n];
        else {
          const u = Lt(r);
          s = a[n] = f.call(
            null,
            t
          ), u();
        }
      } else
        s = f;
      r.ce && r.ce._setProp(n, s);
    }
    o[
      0
      /* shouldCast */
    ] && (i && !l ? s = !1 : o[
      1
      /* shouldCastTrue */
    ] && (s === "" || s === ot(n)) && (s = !0));
  }
  return s;
}
const Uo = /* @__PURE__ */ new WeakMap();
function Br(e, t, n = !1) {
  const s = n ? Uo : t.propsCache, r = s.get(e);
  if (r)
    return r;
  const i = e.props, o = {}, l = [];
  let f = !1;
  if (!D(e)) {
    const u = (g) => {
      f = !0;
      const [C, T] = Br(g, t, !0);
      re(o, C), T && l.push(...T);
    };
    !n && t.mixins.length && t.mixins.forEach(u), e.extends && u(e.extends), e.mixins && e.mixins.forEach(u);
  }
  if (!i && !f)
    return z(e) && s.set(e, ut), ut;
  if (I(i))
    for (let u = 0; u < i.length; u++) {
      const g = ge(i[u]);
      Fs(g) && (o[g] = k);
    }
  else if (i)
    for (const u in i) {
      const g = ge(u);
      if (Fs(g)) {
        const C = i[u], T = o[g] = I(C) || D(C) ? { type: C } : re({}, C), $ = T.type;
        let F = !1, Z = !0;
        if (I($))
          for (let G = 0; G < $.length; ++G) {
            const U = $[G], L = D(U) && U.name;
            if (L === "Boolean") {
              F = !0;
              break;
            } else L === "String" && (Z = !1);
          }
        else
          F = D($) && $.name === "Boolean";
        T[
          0
          /* shouldCast */
        ] = F, T[
          1
          /* shouldCastTrue */
        ] = Z, (F || H(T, "default")) && l.push(g);
      }
    }
  const a = [o, l];
  return z(e) && s.set(e, a), a;
}
function Fs(e) {
  return e[0] !== "$" && !Tt(e);
}
const ds = (e) => e === "_" || e === "_ctx" || e === "$stable", ps = (e) => I(e) ? e.map(Ae) : [Ae(e)], No = (e, t, n) => {
  if (t._n)
    return t;
  const s = Zi((...r) => ps(t(...r)), n);
  return s._c = !1, s;
}, kr = (e, t, n) => {
  const s = e._ctx;
  for (const r in e) {
    if (ds(r)) continue;
    const i = e[r];
    if (D(i))
      t[r] = No(r, i, s);
    else if (i != null) {
      const o = ps(i);
      t[r] = () => o;
    }
  }
}, zr = (e, t) => {
  const n = ps(t);
  e.slots.default = () => n;
}, qr = (e, t, n) => {
  for (const s in t)
    (n || !ds(s)) && (e[s] = t[s]);
}, Ho = (e, t, n) => {
  const s = e.slots = Lr();
  if (e.vnode.shapeFlag & 32) {
    const r = t._;
    r ? (qr(s, t, n), n && rr(s, "_", r, !0)) : kr(t, s);
  } else t && zr(e, t);
}, $o = (e, t, n) => {
  const { vnode: s, slots: r } = e;
  let i = !0, o = k;
  if (s.shapeFlag & 32) {
    const l = t._;
    l ? n && l === 1 ? i = !1 : qr(r, t, n) : (i = !t.$stable, kr(t, r)), o = t;
  } else t && (zr(e, t), o = { default: 1 });
  if (i)
    for (const l in r)
      !ds(l) && o[l] == null && delete r[l];
}, ae = ko;
function Lo(e) {
  return Ko(e);
}
function Ko(e, t) {
  const n = hn();
  n.__VUE__ = !0;
  const {
    insert: s,
    remove: r,
    patchProp: i,
    createElement: o,
    createText: l,
    createComment: f,
    setText: a,
    setElementText: u,
    parentNode: g,
    nextSibling: C,
    setScopeId: T = Ie,
    insertStaticContent: $
  } = e, F = (c, d, p, y = null, b = null, m = null, w = void 0, v = null, x = !!d.dynamicChildren) => {
    if (c === d)
      return;
    c && !vt(c, d) && (y = zt(c), ve(c, b, m, !0), c = null), d.patchFlag === -2 && (x = !1, d.dynamicChildren = null);
    const { type: _, ref: P, shapeFlag: S } = d;
    switch (_) {
      case xn:
        Z(c, d, p, y);
        break;
      case ke:
        G(c, d, p, y);
        break;
      case Vn:
        c == null && U(d, p, y, w);
        break;
      case De:
        Wt(
          c,
          d,
          p,
          y,
          b,
          m,
          w,
          v,
          x
        );
        break;
      default:
        S & 1 ? ee(
          c,
          d,
          p,
          y,
          b,
          m,
          w,
          v,
          x
        ) : S & 6 ? Bt(
          c,
          d,
          p,
          y,
          b,
          m,
          w,
          v,
          x
        ) : (S & 64 || S & 128) && _.process(
          c,
          d,
          p,
          y,
          b,
          m,
          w,
          v,
          x,
          bt
        );
    }
    P != null && b ? At(P, c && c.ref, m, d || c, !d) : P == null && c && c.ref != null && At(c.ref, null, m, c, !0);
  }, Z = (c, d, p, y) => {
    if (c == null)
      s(
        d.el = l(d.children),
        p,
        y
      );
    else {
      const b = d.el = c.el;
      d.children !== c.children && a(b, d.children);
    }
  }, G = (c, d, p, y) => {
    c == null ? s(
      d.el = f(d.children || ""),
      p,
      y
    ) : d.el = c.el;
  }, U = (c, d, p, y) => {
    [c.el, c.anchor] = $(
      c.children,
      d,
      p,
      y,
      c.el,
      c.anchor
    );
  }, L = ({ el: c, anchor: d }, p, y) => {
    let b;
    for (; c && c !== d; )
      b = C(c), s(c, p, y), c = b;
    s(d, p, y);
  }, R = ({ el: c, anchor: d }) => {
    let p;
    for (; c && c !== d; )
      p = C(c), r(c), c = p;
    r(d);
  }, ee = (c, d, p, y, b, m, w, v, x) => {
    if (d.type === "svg" ? w = "svg" : d.type === "math" && (w = "mathml"), c == null)
      ye(
        d,
        p,
        y,
        b,
        m,
        w,
        v,
        x
      );
    else {
      const _ = c.el && c.el._isVueCE ? c.el : null;
      try {
        _ && _._beginPatch(), Kt(
          c,
          d,
          b,
          m,
          w,
          v,
          x
        );
      } finally {
        _ && _._endPatch();
      }
    }
  }, ye = (c, d, p, y, b, m, w, v) => {
    let x, _;
    const { props: P, shapeFlag: S, transition: E, dirs: V } = c;
    if (x = c.el = o(
      c.type,
      m,
      P && P.is,
      P
    ), S & 8 ? u(x, c.children) : S & 16 && qe(
      c.children,
      x,
      null,
      y,
      b,
      Rn(c, m),
      w,
      v
    ), V && tt(c, null, y, "created"), xe(x, c, c.scopeId, w, y), P) {
      for (const W in P)
        W !== "value" && !Tt(W) && i(x, W, null, P[W], m, y);
      "value" in P && i(x, "value", null, P.value, m), (_ = P.onVnodeBeforeMount) && Te(_, y, c);
    }
    V && tt(c, null, y, "beforeMount");
    const j = Wo(b, E);
    j && E.beforeEnter(x), s(x, d, p), ((_ = P && P.onVnodeMounted) || j || V) && ae(() => {
      try {
        _ && Te(_, y, c), j && E.enter(x), V && tt(c, null, y, "mounted");
      } finally {
      }
    }, b);
  }, xe = (c, d, p, y, b) => {
    if (p && T(c, p), y)
      for (let m = 0; m < y.length; m++)
        T(c, y[m]);
    if (b) {
      let m = b.subTree;
      if (d === m || Xr(m.type) && (m.ssContent === d || m.ssFallback === d)) {
        const w = b.vnode;
        xe(
          c,
          w,
          w.scopeId,
          w.slotScopeIds,
          b.parent
        );
      }
    }
  }, qe = (c, d, p, y, b, m, w, v, x = 0) => {
    for (let _ = x; _ < c.length; _++) {
      const P = c[_] = v ? je(c[_]) : Ae(c[_]);
      F(
        null,
        P,
        d,
        p,
        y,
        b,
        m,
        w,
        v
      );
    }
  }, Kt = (c, d, p, y, b, m, w) => {
    const v = d.el = c.el;
    let { patchFlag: x, dynamicChildren: _, dirs: P } = d;
    x |= c.patchFlag & 16;
    const S = c.props || k, E = d.props || k;
    let V;
    if (p && nt(p, !1), (V = E.onVnodeBeforeUpdate) && Te(V, p, d, c), P && tt(d, c, p, "beforeUpdate"), p && nt(p, !0), // #6385 the old vnode may be a user-wrapped non-isomorphic block
    // Force full diff when block metadata is unstable.
    _ && (!c.dynamicChildren || c.dynamicChildren.length !== _.length) && (x = 0, w = !1, _ = null), (S.innerHTML && E.innerHTML == null || S.textContent && E.textContent == null) && u(v, ""), _ ? Ze(
      c.dynamicChildren,
      _,
      v,
      p,
      y,
      Rn(d, b),
      m
    ) : w || q(
      c,
      d,
      v,
      null,
      p,
      y,
      Rn(d, b),
      m,
      !1
    ), x > 0) {
      if (x & 16)
        mt(v, S, E, p, b);
      else if (x & 2 && S.class !== E.class && i(v, "class", null, E.class, b), x & 4 && i(v, "style", S.style, E.style, b), x & 8) {
        const j = d.dynamicProps;
        for (let W = 0; W < j.length; W++) {
          const K = j[W], Q = S[K], ne = E[K];
          (ne !== Q || K === "value") && i(v, K, Q, ne, b, p);
        }
      }
      x & 1 && c.children !== d.children && u(v, d.children);
    } else !w && _ == null && mt(v, S, E, p, b);
    ((V = E.onVnodeUpdated) || P) && ae(() => {
      V && Te(V, p, d, c), P && tt(d, c, p, "updated");
    }, y);
  }, Ze = (c, d, p, y, b, m, w) => {
    for (let v = 0; v < d.length; v++) {
      const x = c[v], _ = d[v], P = (
        // oldVNode may be an errored async setup() component inside Suspense
        // which will not have a mounted element
        x.el && // - In the case of a Fragment, we need to provide the actual parent
        // of the Fragment itself so it can move its children.
        (x.type === De || // - In the case of different nodes, there is going to be a replacement
        // which also requires the correct parent container
        !vt(x, _) || // - In the case of a component, it could contain anything.
        x.shapeFlag & 198) ? g(x.el) : (
          // In other cases, the parent container is not actually used so we
          // just pass the block element here to avoid a DOM parentNode call.
          p
        )
      );
      F(
        x,
        _,
        P,
        null,
        y,
        b,
        m,
        w,
        !0
      );
    }
  }, mt = (c, d, p, y, b) => {
    if (d !== p) {
      if (d !== k)
        for (const m in d)
          !Tt(m) && !(m in p) && i(
            c,
            m,
            d[m],
            null,
            b,
            y
          );
      for (const m in p) {
        if (Tt(m)) continue;
        const w = p[m], v = d[m];
        w !== v && m !== "value" && i(c, m, v, w, b, y);
      }
      "value" in p && i(c, "value", d.value, p.value, b);
    }
  }, Wt = (c, d, p, y, b, m, w, v, x) => {
    const _ = d.el = c ? c.el : l(""), P = d.anchor = c ? c.anchor : l("");
    let { patchFlag: S, dynamicChildren: E, slotScopeIds: V } = d;
    V && (v = v ? v.concat(V) : V), c == null ? (s(_, p, y), s(P, p, y), qe(
      // #10007
      // such fragment like `<></>` will be compiled into
      // a fragment which doesn't have a children.
      // In this case fallback to an empty array
      d.children || [],
      p,
      P,
      b,
      m,
      w,
      v,
      x
    )) : S > 0 && S & 64 && E && // #2715 the previous fragment could've been a BAILed one as a result
    // of renderSlot() with no valid children
    c.dynamicChildren && c.dynamicChildren.length === E.length ? (Ze(
      c.dynamicChildren,
      E,
      p,
      b,
      m,
      w,
      v
    ), // #2080 if the stable fragment has a key, it's a <template v-for> that may
    //  get moved around. Make sure all root level vnodes inherit el.
    // #2134 or if it's a component root, it may also get moved around
    // as the component is being moved.
    (d.key != null || b && d === b.subTree) && Jr(
      c,
      d,
      !0
      /* shallow */
    )) : q(
      c,
      d,
      p,
      P,
      b,
      m,
      w,
      v,
      x
    );
  }, Bt = (c, d, p, y, b, m, w, v, x) => {
    d.slotScopeIds = v, c == null ? d.shapeFlag & 512 ? b.ctx.activate(
      d,
      p,
      y,
      w,
      x
    ) : wn(
      d,
      p,
      y,
      b,
      m,
      w,
      x
    ) : hs(c, d, x);
  }, wn = (c, d, p, y, b, m, w) => {
    const v = c.component = Qo(
      c,
      y,
      b
    );
    if (as(c) && (v.ctx.renderer = bt), tl(v, !1, w), v.asyncDep) {
      if (b && b.registerDep(v, le, w), !c.el) {
        const x = v.subTree = He(ke);
        G(null, x, d, p), c.placeholder = x.el;
      }
    } else
      le(
        v,
        c,
        d,
        p,
        b,
        m,
        w
      );
  }, hs = (c, d, p) => {
    const y = d.component = c.component;
    if (Vo(c, d, p))
      if (y.asyncDep && !y.asyncResolved) {
        Y(y, d, p);
        return;
      } else
        y.next = d, y.update();
    else
      d.el = c.el, y.vnode = d;
  }, le = (c, d, p, y, b, m, w) => {
    const v = () => {
      if (c.isMounted) {
        let { next: S, bu: E, u: V, parent: j, vnode: W } = c;
        {
          const Se = Gr(c);
          if (Se) {
            S && (S.el = W.el, Y(c, S, w)), Se.asyncDep.then(() => {
              ae(() => {
                c.isUnmounted || _();
              }, b);
            });
            return;
          }
        }
        let K = S, Q;
        nt(c, !1), S ? (S.el = W.el, Y(c, S, w)) : S = W, E && Qt(E), (Q = S.props && S.props.onVnodeBeforeUpdate) && Te(Q, j, S, W), nt(c, !0);
        const ne = Rs(c), we = c.subTree;
        c.subTree = ne, F(
          we,
          ne,
          // parent may have changed if it's in a teleport
          g(we.el),
          // anchor may have changed if it's in a fragment
          zt(we),
          c,
          b,
          m
        ), S.el = ne.el, K === null && Fo(c, ne.el), V && ae(V, b), (Q = S.props && S.props.onVnodeUpdated) && ae(
          () => Te(Q, j, S, W),
          b
        );
      } else {
        let S;
        const { el: E, props: V } = d, { bm: j, m: W, parent: K, root: Q, type: ne } = c, we = Pt(d);
        nt(c, !1), j && Qt(j), !we && (S = V && V.onVnodeBeforeMount) && Te(S, K, d), nt(c, !0);
        {
          Q.ce && Q.ce._hasShadowRoot() && Q.ce._injectChildStyle(
            ne,
            c.parent ? c.parent.type : void 0
          );
          const Se = c.subTree = Rs(c);
          F(
            null,
            Se,
            p,
            y,
            c,
            b,
            m
          ), d.el = Se.el;
        }
        if (W && ae(W, b), !we && (S = V && V.onVnodeMounted)) {
          const Se = d;
          ae(
            () => Te(S, K, Se),
            b
          );
        }
        (d.shapeFlag & 256 || K && Pt(K.vnode) && K.vnode.shapeFlag & 256) && c.a && ae(c.a, b), c.isMounted = !0, d = p = y = null;
      }
    };
    c.scope.on();
    const x = c.effect = new cr(v);
    c.scope.off();
    const _ = c.update = x.run.bind(x), P = c.job = x.runIfDirty.bind(x);
    P.i = c, P.id = c.uid, x.scheduler = () => fs(P), nt(c, !0), _();
  }, Y = (c, d, p) => {
    d.component = c;
    const y = c.vnode.props;
    c.vnode = d, c.next = null, jo(c, d.props, y, p), $o(c, d.children, p), Ke(), Ts(c), We();
  }, q = (c, d, p, y, b, m, w, v, x = !1) => {
    const _ = c && c.children, P = c ? c.shapeFlag : 0, S = d.children, { patchFlag: E, shapeFlag: V } = d;
    if (E > 0) {
      if (E & 128) {
        kt(
          _,
          S,
          p,
          y,
          b,
          m,
          w,
          v,
          x
        );
        return;
      } else if (E & 256) {
        Qe(
          _,
          S,
          p,
          y,
          b,
          m,
          w,
          v,
          x
        );
        return;
      }
    }
    V & 8 ? (P & 16 && _t(_, b, m), S !== _ && u(p, S)) : P & 16 ? V & 16 ? kt(
      _,
      S,
      p,
      y,
      b,
      m,
      w,
      v,
      x
    ) : _t(_, b, m, !0) : (P & 8 && u(p, ""), V & 16 && qe(
      S,
      p,
      y,
      b,
      m,
      w,
      v,
      x
    ));
  }, Qe = (c, d, p, y, b, m, w, v, x) => {
    c = c || ut, d = d || ut;
    const _ = c.length, P = d.length, S = Math.min(_, P);
    let E;
    for (E = 0; E < S; E++) {
      const V = d[E] = x ? je(d[E]) : Ae(d[E]);
      F(
        c[E],
        V,
        p,
        null,
        b,
        m,
        w,
        v,
        x
      );
    }
    _ > P ? _t(
      c,
      b,
      m,
      !0,
      !1,
      S
    ) : qe(
      d,
      p,
      y,
      b,
      m,
      w,
      v,
      x,
      S
    );
  }, kt = (c, d, p, y, b, m, w, v, x) => {
    let _ = 0;
    const P = d.length;
    let S = c.length - 1, E = P - 1;
    for (; _ <= S && _ <= E; ) {
      const V = c[_], j = d[_] = x ? je(d[_]) : Ae(d[_]);
      if (vt(V, j))
        F(
          V,
          j,
          p,
          null,
          b,
          m,
          w,
          v,
          x
        );
      else
        break;
      _++;
    }
    for (; _ <= S && _ <= E; ) {
      const V = c[S], j = d[E] = x ? je(d[E]) : Ae(d[E]);
      if (vt(V, j))
        F(
          V,
          j,
          p,
          null,
          b,
          m,
          w,
          v,
          x
        );
      else
        break;
      S--, E--;
    }
    if (_ > S) {
      if (_ <= E) {
        const V = E + 1, j = V < P ? d[V].el : y;
        for (; _ <= E; )
          F(
            null,
            d[_] = x ? je(d[_]) : Ae(d[_]),
            p,
            j,
            b,
            m,
            w,
            v,
            x
          ), _++;
      }
    } else if (_ > E)
      for (; _ <= S; )
        ve(c[_], b, m, !0), _++;
    else {
      const V = _, j = _, W = /* @__PURE__ */ new Map();
      for (_ = j; _ <= E; _++) {
        const de = d[_] = x ? je(d[_]) : Ae(d[_]);
        de.key != null && W.set(de.key, _);
      }
      let K, Q = 0;
      const ne = E - j + 1;
      let we = !1, Se = 0;
      const yt = new Array(ne);
      for (_ = 0; _ < ne; _++) yt[_] = 0;
      for (_ = V; _ <= S; _++) {
        const de = c[_];
        if (Q >= ne) {
          ve(de, b, m, !0);
          continue;
        }
        let Ce;
        if (de.key != null)
          Ce = W.get(de.key);
        else
          for (K = j; K <= E; K++)
            if (yt[K - j] === 0 && vt(de, d[K])) {
              Ce = K;
              break;
            }
        Ce === void 0 ? ve(de, b, m, !0) : (yt[Ce - j] = _ + 1, Ce >= Se ? Se = Ce : we = !0, F(
          de,
          d[Ce],
          p,
          null,
          b,
          m,
          w,
          v,
          x
        ), Q++);
      }
      const _s = we ? Bo(yt) : ut;
      for (K = _s.length - 1, _ = ne - 1; _ >= 0; _--) {
        const de = j + _, Ce = d[de], bs = d[de + 1], ys = de + 1 < P ? (
          // #13559, #14173 fallback to el placeholder for unresolved async component
          bs.el || Yr(bs)
        ) : y;
        yt[_] === 0 ? F(
          null,
          Ce,
          p,
          ys,
          b,
          m,
          w,
          v,
          x
        ) : we && (K < 0 || _ !== _s[K] ? et(Ce, p, ys, 2) : K--);
      }
    }
  }, et = (c, d, p, y, b = null) => {
    const { el: m, type: w, transition: v, children: x, shapeFlag: _ } = c;
    if (_ & 6) {
      et(c.component.subTree, d, p, y);
      return;
    }
    if (_ & 128) {
      c.suspense.move(d, p, y);
      return;
    }
    if (_ & 64) {
      w.move(c, d, p, bt);
      return;
    }
    if (w === De) {
      s(m, d, p);
      for (let S = 0; S < x.length; S++)
        et(x[S], d, p, y);
      s(c.anchor, d, p);
      return;
    }
    if (w === Vn) {
      L(c, d, p);
      return;
    }
    if (y !== 2 && _ & 1 && v)
      if (y === 0)
        v.persisted && !m[Mn] ? s(m, d, p) : (v.beforeEnter(m), s(m, d, p), ae(() => v.enter(m), b));
      else {
        const { leave: S, delayLeave: E, afterLeave: V } = v, j = () => {
          c.ctx.isUnmounted ? r(m) : s(m, d, p);
        }, W = () => {
          const K = m._isLeaving || !!m[Mn];
          m._isLeaving && m[Mn](
            !0
            /* cancelled */
          ), v.persisted && !K ? j() : S(m, () => {
            j(), V && V();
          });
        };
        E ? E(m, j, W) : W();
      }
    else
      s(m, d, p);
  }, ve = (c, d, p, y = !1, b = !1) => {
    const {
      type: m,
      props: w,
      ref: v,
      children: x,
      dynamicChildren: _,
      shapeFlag: P,
      patchFlag: S,
      dirs: E,
      cacheIndex: V,
      memo: j
    } = c;
    if (S === -2 && (b = !1), v != null && (Ke(), At(v, null, p, c, !0), We()), V != null && (d.renderCache[V] = void 0), P & 256) {
      d.ctx.deactivate(c);
      return;
    }
    const W = P & 1 && E, K = !Pt(c);
    let Q;
    if (K && (Q = w && w.onVnodeBeforeUnmount) && Te(Q, d, c), P & 6)
      ci(c.component, p, y);
    else {
      if (P & 128) {
        c.suspense.unmount(p, y);
        return;
      }
      W && tt(c, null, d, "beforeUnmount"), P & 64 ? c.type.remove(
        c,
        d,
        p,
        bt,
        y
      ) : _ && // #5154
      // when v-once is used inside a block, setBlockTracking(-1) marks the
      // parent block with hasOnce: true
      // so that it doesn't take the fast path during unmount - otherwise
      // components nested in v-once are never unmounted.
      !_.hasOnce && // #1153: fast path should not be taken for non-stable (v-for) fragments
      (m !== De || S > 0 && S & 64) ? _t(
        _,
        d,
        p,
        !1,
        !0
      ) : (m === De && S & 384 || !b && P & 16) && _t(x, d, p), y && gs(c);
    }
    const ne = j != null && V == null;
    (K && (Q = w && w.onVnodeUnmounted) || W || ne) && ae(() => {
      Q && Te(Q, d, c), W && tt(c, null, d, "unmounted"), ne && (c.el = null);
    }, p);
  }, gs = (c) => {
    const { type: d, el: p, anchor: y, transition: b } = c;
    if (d === De) {
      li(p, y);
      return;
    }
    if (d === Vn) {
      R(c);
      return;
    }
    const m = () => {
      r(p), b && !b.persisted && b.afterLeave && b.afterLeave();
    };
    if (c.shapeFlag & 1 && b && !b.persisted) {
      const { leave: w, delayLeave: v } = b, x = () => w(p, m);
      v ? v(c.el, m, x) : x();
    } else
      m();
  }, li = (c, d) => {
    let p;
    for (; c !== d; )
      p = C(c), r(c), c = p;
    r(d);
  }, ci = (c, d, p) => {
    const { bum: y, scope: b, job: m, subTree: w, um: v, m: x, a: _ } = c;
    Ds(x), Ds(_), y && Qt(y), b.stop(), m && (m.flags |= 8, ve(w, c, d, p)), v && ae(v, d), ae(() => {
      c.isUnmounted = !0;
    }, d);
  }, _t = (c, d, p, y = !1, b = !1, m = 0) => {
    for (let w = m; w < c.length; w++)
      ve(c[w], d, p, y, b);
  }, zt = (c) => {
    if (c.shapeFlag & 6)
      return zt(c.component.subTree);
    if (c.shapeFlag & 128)
      return c.suspense.next();
    const d = C(c.anchor || c.el), p = d && d[so];
    return p ? C(p) : d;
  };
  let Sn = !1;
  const ms = (c, d, p) => {
    let y;
    c == null ? d._vnode && (ve(d._vnode, null, null, !0), y = d._vnode.component) : F(
      d._vnode || null,
      c,
      d,
      null,
      null,
      null,
      p
    ), d._vnode = c, Sn || (Sn = !0, Ts(y), Er(), Sn = !1);
  }, bt = {
    p: F,
    um: ve,
    m: et,
    r: gs,
    mt: wn,
    mc: qe,
    pc: q,
    pbc: Ze,
    n: zt,
    o: e
  };
  return {
    render: ms,
    hydrate: void 0,
    createApp: Oo(ms)
  };
}
function Rn({ type: e, props: t }, n) {
  return n === "svg" && e === "foreignObject" || n === "mathml" && e === "annotation-xml" && t && t.encoding && t.encoding.includes("html") ? void 0 : n;
}
function nt({ effect: e, job: t }, n) {
  n ? (e.flags |= 32, t.flags |= 4) : (e.flags &= -33, t.flags &= -5);
}
function Wo(e, t) {
  return (!e || e && !e.pendingBranch) && t && !t.persisted;
}
function Jr(e, t, n = !1) {
  const s = e.children, r = t.children;
  if (I(s) && I(r))
    for (let i = 0; i < s.length; i++) {
      const o = s[i];
      let l = r[i];
      l.shapeFlag & 1 && !l.dynamicChildren && ((l.patchFlag <= 0 || l.patchFlag === 32) && (l = r[i] = je(r[i]), l.el = o.el), !n && l.patchFlag !== -2 && Jr(o, l)), l.type === xn && (l.patchFlag === -1 && (l = r[i] = je(l)), l.el = o.el), l.type === ke && !l.el && (l.el = o.el);
    }
}
function Bo(e) {
  const t = e.slice(), n = [0];
  let s, r, i, o, l;
  const f = e.length;
  for (s = 0; s < f; s++) {
    const a = e[s];
    if (a !== 0) {
      if (r = n[n.length - 1], e[r] < a) {
        t[s] = r, n.push(s);
        continue;
      }
      for (i = 0, o = n.length - 1; i < o; )
        l = i + o >> 1, e[n[l]] < a ? i = l + 1 : o = l;
      a < e[n[i]] && (i > 0 && (t[s] = n[i - 1]), n[i] = s);
    }
  }
  for (i = n.length, o = n[i - 1]; i-- > 0; )
    n[i] = o, o = t[o];
  return n;
}
function Gr(e) {
  const t = e.subTree.component;
  if (t)
    return t.asyncDep && !t.asyncResolved ? t : Gr(t);
}
function Ds(e) {
  if (e)
    for (let t = 0; t < e.length; t++)
      e[t].flags |= 8;
}
function Yr(e) {
  if (e.placeholder)
    return e.placeholder;
  const t = e.component;
  return t ? Yr(t.subTree) : null;
}
const Xr = (e) => e.__isSuspense;
function ko(e, t) {
  t && t.pendingBranch ? I(e) ? t.effects.push(...e) : t.effects.push(e) : Xi(e);
}
const De = /* @__PURE__ */ Symbol.for("v-fgt"), xn = /* @__PURE__ */ Symbol.for("v-txt"), ke = /* @__PURE__ */ Symbol.for("v-cmt"), Vn = /* @__PURE__ */ Symbol.for("v-stc"), it = [];
let pe = null;
function zn(e = !1) {
  it.push(pe = e ? null : []);
}
function Zr() {
  it.pop(), pe = it[it.length - 1] || null;
}
let Dt = 1;
function js(e, t = !1) {
  Dt += e, e < 0 && pe && t && (pe.hasOnce = !0);
}
function Qr(e) {
  return e.dynamicChildren = Dt > 0 ? pe || ut : null, Zr(), Dt > 0 && pe && pe.push(e), e;
}
function Us(e, t, n, s, r, i) {
  return Qr(
    h(
      e,
      t,
      n,
      s,
      r,
      i,
      !0
    )
  );
}
function zo(e, t, n, s, r) {
  return Qr(
    He(
      e,
      t,
      n,
      s,
      r,
      !0
    )
  );
}
function ei(e) {
  return e ? e.__v_isVNode === !0 : !1;
}
function vt(e, t) {
  return e.type === t.type && e.key === t.key;
}
const ti = ({ key: e }) => e ?? null, tn = ({
  ref: e,
  ref_key: t,
  ref_for: n
}) => (typeof e == "number" && (e = "" + e), e != null ? X(e) || /* @__PURE__ */ oe(e) || D(e) ? { i: he, r: e, k: t, f: !!n } : e : null);
function h(e, t = null, n = null, s = 0, r = null, i = e === De ? 0 : 1, o = !1, l = !1) {
  const f = {
    __v_isVNode: !0,
    __v_skip: !0,
    type: e,
    props: t,
    key: t && ti(t),
    ref: t && tn(t),
    scopeId: Ar,
    slotScopeIds: null,
    children: n,
    component: null,
    suspense: null,
    ssContent: null,
    ssFallback: null,
    dirs: null,
    transition: null,
    el: null,
    anchor: null,
    target: null,
    targetStart: null,
    targetAnchor: null,
    staticCount: 0,
    shapeFlag: i,
    patchFlag: s,
    dynamicProps: r,
    dynamicChildren: null,
    appContext: null,
    ctx: he
  };
  return l ? (cn(f, n), i & 128 && e.normalize(f)) : n && (f.shapeFlag |= X(n) ? 8 : 16), Dt > 0 && // avoid a block node from tracking itself
  !o && // has current parent block
  pe && // presence of a patch flag indicates this node needs patching on updates.
  // component nodes also should always be patched, because even if the
  // component doesn't need to update, it needs to persist the instance on to
  // the next vnode so that it can be properly unmounted later.
  (f.patchFlag > 0 || i & 6) && // the EVENTS flag is only for hydration and if it is the only flag, the
  // vnode should not be considered dynamic due to handler caching.
  f.patchFlag !== 32 && pe.push(f), f;
}
const He = qo;
function qo(e, t = null, n = null, s = 0, r = null, i = !1) {
  if ((!e || e === yo) && (e = ke), ei(e)) {
    const l = ht(
      e,
      t,
      !0
      /* mergeRef: true */
    );
    return n && cn(l, n), Dt > 0 && !i && pe && (l.shapeFlag & 6 ? pe[pe.indexOf(e)] = l : pe.push(l)), l.patchFlag = -2, l;
  }
  if (il(e) && (e = e.__vccOpts), t) {
    t = Jo(t);
    let { class: l, style: f } = t;
    l && !X(l) && (t.class = Qn(l)), z(f) && (/* @__PURE__ */ cs(f) && !I(f) && (f = re({}, f)), t.style = Zn(f));
  }
  const o = X(e) ? 1 : Xr(e) ? 128 : _n(e) ? 64 : z(e) ? 4 : D(e) ? 2 : 0;
  return h(
    e,
    t,
    n,
    s,
    r,
    o,
    i,
    !0
  );
}
function Jo(e) {
  return e ? /* @__PURE__ */ cs(e) || Kr(e) ? re({}, e) : e : null;
}
function ht(e, t, n = !1, s = !1) {
  const { props: r, ref: i, patchFlag: o, children: l, transition: f } = e, a = t ? Yo(r || {}, t) : r, u = {
    __v_isVNode: !0,
    __v_skip: !0,
    type: e.type,
    props: a,
    key: a && ti(a),
    ref: t && t.ref ? (
      // #2078 in the case of <component :is="vnode" ref="extra"/>
      // if the vnode itself already has a ref, cloneVNode will need to merge
      // the refs so the single vnode can be set on multiple refs
      n && i ? I(i) ? i.concat(tn(t)) : [i, tn(t)] : tn(t)
    ) : i,
    scopeId: e.scopeId,
    slotScopeIds: e.slotScopeIds,
    children: l,
    target: e.target,
    targetStart: e.targetStart,
    targetAnchor: e.targetAnchor,
    staticCount: e.staticCount,
    shapeFlag: e.shapeFlag,
    // if the vnode is cloned with extra props, we can no longer assume its
    // existing patch flag to be reliable and need to add the FULL_PROPS flag.
    // note: preserve flag for fragments since they use the flag for children
    // fast paths only.
    patchFlag: t && e.type !== De ? o === -1 ? 16 : o | 16 : o,
    dynamicProps: e.dynamicProps,
    dynamicChildren: e.dynamicChildren,
    appContext: e.appContext,
    dirs: e.dirs,
    transition: f,
    // These should technically only be non-null on mounted VNodes. However,
    // they *should* be copied for kept-alive vnodes. So we just always copy
    // them since them being non-null during a mount doesn't affect the logic as
    // they will simply be overwritten.
    component: e.component,
    suspense: e.suspense,
    ssContent: e.ssContent && ht(e.ssContent),
    ssFallback: e.ssFallback && ht(e.ssFallback),
    placeholder: e.placeholder,
    el: e.el,
    anchor: e.anchor,
    ctx: e.ctx,
    ce: e.ce
  };
  return f && s && us(
    u,
    f.clone(u)
  ), u;
}
function ft(e = " ", t = 0) {
  return He(xn, null, e, t);
}
function Go(e = "", t = !1) {
  return t ? (zn(), zo(ke, null, e)) : He(ke, null, e);
}
function Ae(e) {
  return e == null || typeof e == "boolean" ? He(ke) : I(e) ? He(
    De,
    null,
    // #3666, avoid reference pollution when reusing vnode
    e.slice()
  ) : ei(e) ? je(e) : He(xn, null, String(e));
}
function je(e) {
  return e.el === null && e.patchFlag !== -1 || e.memo ? e : ht(e);
}
function cn(e, t) {
  let n = 0;
  const { shapeFlag: s } = e;
  if (t == null)
    t = null;
  else if (I(t))
    n = 16;
  else if (typeof t == "object")
    if (s & 65) {
      const r = t.default;
      r && (r._c && (r._d = !1), cn(e, r()), r._c && (r._d = !0));
      return;
    } else {
      n = 32;
      const r = t._;
      !r && !Kr(t) ? t._ctx = he : r === 3 && he && (he.slots._ === 1 ? t._ = 1 : (t._ = 2, e.patchFlag |= 1024));
    }
  else if (D(t)) {
    if (s & 65) {
      cn(e, { default: t });
      return;
    }
    t = { default: t, _ctx: he }, n = 32;
  } else
    t = String(t), s & 64 ? (n = 16, t = [ft(t)]) : n = 8;
  e.children = t, e.shapeFlag |= n;
}
function Yo(...e) {
  const t = {};
  for (let n = 0; n < e.length; n++) {
    const s = e[n];
    for (const r in s)
      if (r === "class")
        t.class !== s.class && (t.class = Qn([t.class, s.class]));
      else if (r === "style")
        t.style = Zn([t.style, s.style]);
      else if (un(r)) {
        const i = t[r], o = s[r];
        o && i !== o && !(I(i) && i.includes(o)) ? t[r] = i ? [].concat(i, o) : o : o == null && i == null && // mergeProps({ 'onUpdate:modelValue': undefined }) should not retain
        // the model listener.
        !an(r) && (t[r] = o);
      } else r !== "" && (t[r] = s[r]);
  }
  return t;
}
function Te(e, t, n, s = null) {
  be(e, t, 7, [
    n,
    s
  ]);
}
const Xo = Ur();
let Zo = 0;
function Qo(e, t, n) {
  const s = e.type, r = (t ? t.appContext : e.appContext) || Xo, i = {
    uid: Zo++,
    vnode: e,
    type: s,
    parent: t,
    appContext: r,
    root: null,
    // to be immediately set
    next: null,
    subTree: null,
    // will be set synchronously right after creation
    effect: null,
    update: null,
    // will be set synchronously right after creation
    job: null,
    scope: new xi(
      !0
      /* detached */
    ),
    render: null,
    proxy: null,
    exposed: null,
    exposeProxy: null,
    withProxy: null,
    provides: t ? t.provides : Object.create(r.provides),
    ids: t ? t.ids : ["", 0, 0],
    accessCache: null,
    renderCache: [],
    // local resolved assets
    components: null,
    directives: null,
    // resolved props and emits options
    propsOptions: Br(s, r),
    emitsOptions: Nr(s, r),
    // emit
    emit: null,
    // to be set immediately
    emitted: null,
    // props default value
    propsDefaults: k,
    // inheritAttrs
    inheritAttrs: s.inheritAttrs,
    // state
    ctx: k,
    data: k,
    props: k,
    attrs: k,
    slots: k,
    refs: k,
    setupState: k,
    setupContext: null,
    // suspense related
    suspense: n,
    suspenseId: n ? n.pendingId : 0,
    asyncDep: null,
    asyncResolved: !1,
    // lifecycle hooks
    // not using enums here because it results in computed properties
    isMounted: !1,
    isUnmounted: !1,
    isDeactivated: !1,
    bc: null,
    c: null,
    bm: null,
    m: null,
    bu: null,
    u: null,
    um: null,
    bum: null,
    da: null,
    a: null,
    rtg: null,
    rtc: null,
    ec: null,
    sp: null
  };
  return i.ctx = { _: i }, i.root = t ? t.root : i, i.emit = Po.bind(null, i), e.ce && e.ce(i), i;
}
let ue = null;
const el = () => ue || he;
let fn, jt;
{
  const e = hn(), t = (n, s) => {
    let r;
    return (r = e[n]) || (r = e[n] = []), r.push(s), (i) => {
      r.length > 1 ? r.forEach((o) => o(i)) : r[0](i);
    };
  };
  fn = t(
    "__VUE_INSTANCE_SETTERS__",
    (n) => ue = n
  ), jt = t(
    "__VUE_SSR_SETTERS__",
    (n) => Ut = n
  );
}
const Lt = (e) => {
  const t = ue;
  return fn(e), e.scope.on(), () => {
    e.scope.off(), fn(t);
  };
}, Ns = () => {
  ue && ue.scope.off(), fn(null);
};
function ni(e) {
  return e.vnode.shapeFlag & 4;
}
let Ut = !1;
function tl(e, t = !1, n = !1) {
  t && jt(t);
  const { props: s, children: r } = e.vnode, i = ni(e);
  Do(e, s, i, t), Ho(e, r, n || t);
  const o = i ? nl(e, t) : void 0;
  return t && jt(!1), o;
}
function nl(e, t) {
  const n = e.type;
  e.accessCache = /* @__PURE__ */ Object.create(null), e.proxy = new Proxy(e.ctx, xo);
  const { setup: s } = n;
  if (s) {
    Ke();
    const r = e.setupContext = s.length > 1 ? rl(e) : null, i = Lt(e), o = $t(
      s,
      e,
      0,
      [
        e.props,
        r
      ]
    ), l = er(o);
    if (We(), i(), (l || e.sp) && !Pt(e) && Rr(e), l) {
      if (o.then(Ns, Ns), t)
        return o.then((f) => {
          jt(!0);
          try {
            Hs(e, f, t);
          } finally {
            jt(!1);
          }
        }).catch((f) => {
          mn(f, e, 0);
        });
      e.asyncDep = o;
    } else
      Hs(e, o);
  } else
    si(e);
}
function Hs(e, t, n) {
  D(t) ? e.type.__ssrInlineRender ? e.ssrRender = t : e.render = t : z(t) && (e.setupState = wr(t)), si(e);
}
function si(e, t, n) {
  const s = e.type;
  e.render || (e.render = s.render || Ie);
  {
    const r = Lt(e);
    Ke();
    try {
      vo(e);
    } finally {
      We(), r();
    }
  }
}
const sl = {
  get(e, t) {
    return ie(e, "get", ""), e[t];
  }
};
function rl(e) {
  const t = (n) => {
    e.exposed = n || {};
  };
  return {
    attrs: new Proxy(e.attrs, sl),
    slots: e.slots,
    emit: e.emit,
    expose: t
  };
}
function vn(e) {
  return e.exposed ? e.exposeProxy || (e.exposeProxy = new Proxy(wr($i(e.exposed)), {
    get(t, n) {
      if (n in t)
        return t[n];
      if (n in Mt)
        return Mt[n](e);
    },
    has(t, n) {
      return n in t || n in Mt;
    }
  })) : e.proxy;
}
function il(e) {
  return D(e) && "__vccOpts" in e;
}
const ri = (e, t) => /* @__PURE__ */ zi(e, t, Ut), ol = "3.5.42";
/**
* @vue/runtime-dom v3.5.42
* (c) 2018-present Yuxi (Evan) You and Vue contributors
* @license MIT
**/
let qn;
const $s = typeof window < "u" && window.trustedTypes;
if ($s)
  try {
    qn = /* @__PURE__ */ $s.createPolicy("vue", {
      createHTML: (e) => e
    });
  } catch {
  }
const ii = qn ? (e) => qn.createHTML(e) : (e) => e, ll = "http://www.w3.org/2000/svg", cl = "http://www.w3.org/1998/Math/MathML", Fe = typeof document < "u" ? document : null, Ls = Fe && /* @__PURE__ */ Fe.createElement("template"), fl = {
  insert: (e, t, n) => {
    t.insertBefore(e, n || null);
  },
  remove: (e) => {
    const t = e.parentNode;
    t && t.removeChild(e);
  },
  createElement: (e, t, n, s) => {
    const r = t === "svg" ? Fe.createElementNS(ll, e) : t === "mathml" ? Fe.createElementNS(cl, e) : n ? Fe.createElement(e, { is: n }) : Fe.createElement(e);
    return e === "select" && s && s.multiple != null && r.setAttribute("multiple", s.multiple), r;
  },
  createText: (e) => Fe.createTextNode(e),
  createComment: (e) => Fe.createComment(e),
  setText: (e, t) => {
    e.nodeValue = t;
  },
  setElementText: (e, t) => {
    e.textContent = t;
  },
  parentNode: (e) => e.parentNode,
  nextSibling: (e) => e.nextSibling,
  querySelector: (e) => Fe.querySelector(e),
  setScopeId(e, t) {
    e.setAttribute(t, "");
  },
  // __UNSAFE__
  // Reason: innerHTML.
  // Static content here can only come from compiled templates.
  // As long as the user only uses trusted templates, this is safe.
  insertStaticContent(e, t, n, s, r, i) {
    const o = n ? n.previousSibling : t.lastChild;
    if (r && (r === i || r.nextSibling))
      for (; t.insertBefore(r.cloneNode(!0), n), !(r === i || !(r = r.nextSibling)); )
        ;
    else {
      Ls.innerHTML = ii(
        s === "svg" ? `<svg>${e}</svg>` : s === "mathml" ? `<math>${e}</math>` : e
      );
      const l = Ls.content;
      if (s === "svg" || s === "mathml") {
        const f = l.firstChild;
        for (; f.firstChild; )
          l.appendChild(f.firstChild);
        l.removeChild(f);
      }
      t.insertBefore(l, n);
    }
    return [
      // first
      o ? o.nextSibling : t.firstChild,
      // last
      n ? n.previousSibling : t.lastChild
    ];
  }
}, ul = /* @__PURE__ */ Symbol("_vtc");
function al(e, t, n) {
  const s = e[ul];
  s && (t = (t ? [t, ...s] : [...s]).join(" ")), t == null ? e.removeAttribute("class") : n ? e.setAttribute("class", t) : e.className = t;
}
const Ks = /* @__PURE__ */ Symbol("_vod"), dl = /* @__PURE__ */ Symbol("_vsh"), pl = /* @__PURE__ */ Symbol(""), hl = /(?:^|;)\s*display\s*:/;
function gl(e, t, n) {
  const s = e.style, r = X(n);
  let i = !1;
  if (n && !r) {
    if (t)
      if (X(t))
        for (const o of t.split(";")) {
          const l = o.slice(0, o.indexOf(":")).trim();
          n[l] == null && Ct(s, l, "");
        }
      else
        for (const o in t)
          n[o] == null && Ct(s, o, "");
    for (const o in n) {
      o === "display" && (i = !0);
      const l = n[o];
      l != null ? _l(
        e,
        o,
        !X(t) && t ? t[o] : void 0,
        l
      ) || Ct(s, o, l) : Ct(s, o, "");
    }
  } else if (r) {
    if (t !== n) {
      const o = s[pl];
      o && (n += ";" + o), s.cssText = n, i = hl.test(n);
    }
  } else t && e.removeAttribute("style");
  Ks in e && (e[Ks] = i ? s.display : "", e[dl] && (s.display = "none"));
}
const Yt = /\s*!important$/;
function Ct(e, t, n) {
  if (I(n))
    n.forEach((s) => Ct(e, t, s));
  else if (n == null && (n = ""), t.startsWith("--"))
    Yt.test(n) ? e.setProperty(t, n.replace(Yt, ""), "important") : e.setProperty(t, n);
  else {
    const s = ml(e, t);
    Yt.test(n) ? e.setProperty(
      ot(s),
      n.replace(Yt, ""),
      "important"
    ) : e[s] = n;
  }
}
const Ws = ["Webkit", "Moz", "ms"], Fn = {};
function ml(e, t) {
  const n = Fn[t];
  if (n)
    return n;
  let s = ge(t);
  if (s !== "filter" && s in e)
    return Fn[t] = s;
  s = sr(s);
  for (let r = 0; r < Ws.length; r++) {
    const i = Ws[r] + s;
    if (i in e)
      return Fn[t] = i;
  }
  return t;
}
function _l(e, t, n, s) {
  return e.tagName === "TEXTAREA" && (t === "width" || t === "height") && X(s) && n === s;
}
const Bs = "http://www.w3.org/1999/xlink";
function ks(e, t, n, s, r, i = bi(t)) {
  s && t.startsWith("xlink:") ? n == null ? e.removeAttributeNS(Bs, t.slice(6, t.length)) : e.setAttributeNS(Bs, t, n) : n == null || i && !ir(n) ? e.removeAttribute(t) : e.setAttribute(
    t,
    i ? "" : Re(n) ? String(n) : n
  );
}
function zs(e, t, n, s, r) {
  if (t === "innerHTML" || t === "textContent") {
    n != null && (e[t] = t === "innerHTML" ? ii(n) : n);
    return;
  }
  const i = e.tagName;
  if (t === "value" && i !== "PROGRESS" && // custom elements may use _value internally
  !i.includes("-")) {
    const l = i === "OPTION" ? e.getAttribute("value") || "" : e.value, f = n == null ? (
      // #11647: value should be set as empty string for null and undefined,
      // but <input type="checkbox"> should be set as 'on'.
      e.type === "checkbox" ? "on" : ""
    ) : String(n);
    (l !== f || !("_value" in e)) && (e.value = f), n == null && e.removeAttribute(t), e._value = n;
    return;
  }
  let o = !1;
  if (n === "" || n == null) {
    const l = typeof e[t];
    l === "boolean" ? n = ir(n) : n == null && l === "string" ? (n = "", o = !0) : l === "number" && (n = 0, o = !0);
  }
  try {
    e[t] = n;
  } catch {
  }
  o && e.removeAttribute(r || t);
}
function Ge(e, t, n, s) {
  e.addEventListener(t, n, s);
}
function bl(e, t, n, s) {
  e.removeEventListener(t, n, s);
}
const qs = /* @__PURE__ */ Symbol("_vei");
function yl(e, t, n, s, r = null) {
  const i = e[qs] || (e[qs] = {}), o = i[t];
  if (s && o)
    o.value = s;
  else {
    const [l, f] = wl(t);
    if (s) {
      const a = i[t] = Tl(
        s,
        r
      );
      Ge(e, l, a, f);
    } else o && (bl(e, l, o, f), i[t] = void 0);
  }
}
const xl = /(Once|Passive|Capture)$/, vl = /^on:?(?:Once|Passive|Capture)$/;
function wl(e) {
  let t, n;
  for (; (n = e.match(xl)) && !vl.test(e); )
    t || (t = {}), e = e.slice(0, e.length - n[1].length), t[n[1].toLowerCase()] = !0;
  return [e[2] === ":" ? e.slice(3) : ot(e.slice(2)), t];
}
let Dn = 0;
const Sl = /* @__PURE__ */ Promise.resolve(), Cl = () => Dn || (Sl.then(() => Dn = 0), Dn = Date.now());
function Tl(e, t) {
  const n = (s) => {
    if (!s._vts)
      s._vts = Date.now();
    else if (s._vts <= n.attached)
      return;
    const r = n.value;
    if (I(r)) {
      const i = s.stopImmediatePropagation;
      s.stopImmediatePropagation = () => {
        i.call(s), s._stopped = !0;
      };
      const o = r.slice(), l = [s];
      for (let f = 0; f < o.length && !s._stopped; f++) {
        const a = o[f];
        a && be(
          a,
          t,
          5,
          l
        );
      }
    } else
      be(
        r,
        t,
        5,
        [s]
      );
  };
  return n.value = e, n.attached = Cl(), n;
}
const Js = (e) => e.charCodeAt(0) === 111 && e.charCodeAt(1) === 110 && // lowercase letter
e.charCodeAt(2) > 96 && e.charCodeAt(2) < 123, El = (e, t, n, s, r, i) => {
  const o = r === "svg";
  t === "class" ? al(e, s, o) : t === "style" ? gl(e, n, s) : un(t) ? an(t) || yl(e, t, n, s, i) : (t[0] === "." ? (t = t.slice(1), !0) : t[0] === "^" ? (t = t.slice(1), !1) : Ol(e, t, s, o)) ? (zs(e, t, s), !e.tagName.includes("-") && (t === "value" || t === "checked" || t === "selected") && ks(e, t, s, o, i, t !== "value")) : /* #11081 force set props for possible async custom element */ e._isVueCE && // #12408 check if it's declared prop or it's async custom element
  (Al(e, t) || // @ts-expect-error _def is private
  e._def.__asyncLoader && (/[A-Z]/.test(t) || !X(s))) ? zs(e, ge(t), s, i, t) : (t === "true-value" ? e._trueValue = s : t === "false-value" && (e._falseValue = s), ks(e, t, s, o));
};
function Ol(e, t, n, s) {
  if (s)
    return !!(t === "innerHTML" || t === "textContent" || t in e && Js(t) && D(n));
  if (t === "spellcheck" || t === "draggable" || t === "translate" || t === "autocorrect" || t === "sandbox" && e.tagName === "IFRAME" || t === "form" || t === "list" && e.tagName === "INPUT" || t === "type" && e.tagName === "TEXTAREA")
    return !1;
  if (t === "width" || t === "height") {
    const r = e.tagName;
    if (r === "IMG" || r === "VIDEO" || r === "CANVAS" || r === "SOURCE")
      return !1;
  }
  return Js(t) && X(n) ? !1 : t in e;
}
function Al(e, t) {
  const n = (
    // @ts-expect-error _def is private
    e._def.props
  );
  if (!n)
    return !1;
  const s = ge(t);
  return Array.isArray(n) ? n.some((r) => ge(r) === s) : Object.keys(n).some((r) => ge(r) === s);
}
const gt = (e) => {
  const t = e.props["onUpdate:modelValue"] || !1;
  return I(t) ? (n) => Qt(t, n) : t;
};
function Pl(e) {
  e.target.composing = !0;
}
function Gs(e) {
  const t = e.target;
  t.composing && (t.composing = !1, t.dispatchEvent(new Event("input")));
}
const Me = /* @__PURE__ */ Symbol("_assign"), Xt = /* @__PURE__ */ Symbol("_initialValue");
function jn(e, t, n) {
  return t && (e = e.trim()), n && (e = pn(e)), e;
}
const te = {
  created(e, { modifiers: { lazy: t, trim: n, number: s } }, r) {
    e.parentNode && (e.type === "text" ? e[Xt] = e.defaultValue.replace(/[\r\n]/g, "") : e.type === "textarea" && (e[Xt] = e.defaultValue.replace(/\r\n?/g, `
`))), e[Me] = gt(r);
    const i = s || r.props && r.props.type === "number";
    Ge(e, t ? "change" : "input", (o) => {
      o.target.composing || e[Me](jn(e.value, n, i));
    }), (n || i) && Ge(e, "change", () => {
      e.value = jn(e.value, n, i);
    }), t || (Ge(e, "compositionstart", Pl), Ge(e, "compositionend", Gs), Ge(e, "change", Gs));
  },
  // set value on mounted so it's after min/max for type="range"
  mounted(e, { value: t, modifiers: { trim: n, number: s } }) {
    const r = t ?? "", i = e[Xt];
    delete e[Xt], i !== void 0 && (e.type === "text" || e.type === "textarea") && e.value !== i ? e[Me](jn(e.value, n, s)) : e.value = r;
  },
  beforeUpdate(e, { value: t, oldValue: n, modifiers: { lazy: s, trim: r, number: i } }, o) {
    if (e[Me] = gt(o), e.composing) return;
    const l = (i || e.type === "number") && !/^0\d/.test(e.value) ? pn(e.value) : e.value, f = t ?? "";
    if (l === f)
      return;
    const a = e.getRootNode();
    (a instanceof Document || a instanceof ShadowRoot) && a.activeElement === e && e.type !== "range" && (s && t === n || r && e.value.trim() === f) || (e.value = f);
  }
}, wt = {
  // #4096 array checkboxes need to be deep traversed
  deep: !0,
  created(e, t, n) {
    e[Me] = gt(n), Ge(e, "change", () => {
      const s = e._modelValue, r = Nt(e), i = e.checked, o = e[Me];
      if (I(s)) {
        const l = es(s, r), f = l !== -1;
        if (i && !f)
          o(s.concat(r));
        else if (!i && f) {
          const a = [...s];
          a.splice(l, 1), o(a);
        }
      } else if ($e(s)) {
        const l = new Set(s);
        i ? l.add(r) : l.delete(r), o(l);
      } else
        o(oi(e, i));
    });
  },
  // set initial checked on mount to wait for true-value/false-value
  mounted: Ys,
  beforeUpdate(e, t, n) {
    e[Me] = gt(n), Ys(e, t, n);
  }
};
function Ys(e, { value: t, oldValue: n }, s) {
  e._modelValue = t;
  let r;
  if (I(t))
    r = es(t, s.props.value) > -1;
  else if ($e(t))
    r = t.has(s.props.value);
  else {
    if (t === n) return;
    r = Le(t, oi(e, !0));
  }
  e.checked !== r && (e.checked = r);
}
const Zt = {
  // <select multiple> value need to be deep traversed
  deep: !0,
  created(e, { value: t, modifiers: { number: n } }, s) {
    e._modelValue = t, Ge(e, "change", () => {
      const r = Array.prototype.filter.call(e.options, (f) => f.selected).map(
        (f) => n ? pn(Nt(f)) : Nt(f)
      ), i = e.multiple, o = i ? $e(e._modelValue) ? new Set(r) : r : r[0], l = e._pendingValue = [
        i,
        i ? I(o) ? r.slice() : r : o
      ];
      try {
        e[Me](o);
      } finally {
        Cr(() => {
          e._pendingValue === l && (e._pendingValue = void 0);
        });
      }
    }), e[Me] = gt(s);
  },
  // set value in mounted & updated because <select> relies on its children
  // <option>s.
  mounted(e, { value: t }) {
    Xs(e, t);
  },
  beforeUpdate(e, { value: t }, n) {
    e._modelValue = t, e[Me] = gt(n);
  },
  updated(e, { value: t }) {
    const n = e._pendingValue;
    e._pendingValue = void 0, (!n || n[0] !== e.multiple || !Ml(t, n[1], n[0])) && Xs(e, t);
  }
};
function Ml(e, t, n) {
  if (!n || I(e)) return Le(e, t);
  if ($e(e)) {
    if (e.size !== t.length) return !1;
    for (const s of t)
      if (!e.has(s)) return !1;
    return !0;
  }
  return !1;
}
function Xs(e, t) {
  const n = e.multiple, s = I(t);
  if (!(n && !s && !$e(t))) {
    for (let r = 0, i = e.options.length; r < i; r++) {
      const o = e.options[r], l = Nt(o);
      if (n)
        if (s) {
          const f = typeof l;
          f === "string" || f === "number" ? o.selected = t.some((a) => String(a) === String(l)) : o.selected = es(t, l) > -1;
        } else
          o.selected = t.has(l);
      else if (Le(Nt(o), t)) {
        e.selectedIndex !== r && (e.selectedIndex = r);
        return;
      }
    }
    !n && e.selectedIndex !== -1 && (e.selectedIndex = -1);
  }
}
function Nt(e) {
  return "_value" in e ? e._value : e.value;
}
function oi(e, t) {
  const n = t ? "_trueValue" : "_falseValue";
  return n in e ? e[n] : t;
}
const Il = /* @__PURE__ */ re({ patchProp: El }, fl);
let Zs;
function Rl() {
  return Zs || (Zs = Lo(Il));
}
const Vl = ((...e) => {
  const t = Rl().createApp(...e), { mount: n } = t;
  return t.mount = (s) => {
    const r = Dl(s);
    if (!r) return;
    const i = t._component;
    !D(i) && !i.render && !i.template && (i.template = r.innerHTML), r.nodeType === 1 && (r.textContent = "");
    const o = n(r, !1, Fl(r));
    return r instanceof Element && (r.removeAttribute("v-cloak"), r.setAttribute("data-v-app", "")), o;
  }, t;
});
function Fl(e) {
  if (e instanceof SVGElement)
    return "svg";
  if (typeof MathMLElement == "function" && e instanceof MathMLElement)
    return "mathml";
}
function Dl(e) {
  return X(e) ? document.querySelector(e) : e;
}
let Jn = null;
function jl(e) {
  Jn = e ?? null;
}
function M(e, t) {
  return Jn ? Jn(e, t) : e;
}
const Ul = { class: "geom-settings" }, Nl = { class: "geom-card" }, Hl = { class: "geom-row" }, $l = { class: "hint" }, Ll = { class: "geom-row" }, Kl = { class: "geom-row" }, Wl = { class: "hint" }, Bl = { class: "geom-row" }, kl = { class: "geom-row" }, zl = { class: "geom-row" }, ql = { class: "geom-card" }, Jl = { class: "check" }, Gl = { class: "geom-row" }, Yl = { class: "geom-row" }, Xl = { class: "hint" }, Zl = { class: "geom-row" }, Ql = { class: "hint" }, ec = { class: "geom-row" }, tc = { class: "geom-row" }, nc = { class: "hint" }, sc = { class: "geom-row" }, rc = { class: "colour" }, ic = ["value"], oc = { class: "geom-card" }, lc = { class: "check" }, cc = { class: "check" }, fc = { class: "geom-row" }, uc = { class: "hint" }, ac = { class: "geom-card" }, dc = { class: "geom-row" }, pc = { value: "ring" }, hc = { value: "dot" }, gc = { value: "badge" }, mc = { value: "bare" }, _c = { class: "geom-row" }, bc = { value: "plate" }, yc = { value: "outline" }, xc = { value: "dark" }, vc = { class: "geom-row" }, wc = { value: "mono" }, Sc = { value: "edge" }, Cc = { class: "geom-row" }, Tc = { value: "grid" }, Ec = { value: "jitter" }, Oc = { class: "geom-row" }, Ac = { class: "geom-row" }, Pc = { class: "hint" }, Mc = { class: "geom-row" }, Ic = { class: "geom-row" }, Rc = { class: "geom-row" }, Vc = { class: "hint" }, Fc = { class: "check" }, Dc = { class: "check" }, jc = {
  key: 0,
  class: "geom-err",
  role: "alert"
}, Uc = /* @__PURE__ */ io({
  __name: "SettingsPanel",
  props: {
    api: {}
  },
  setup(e, { expose: t }) {
    const n = e, s = /* @__PURE__ */ gn({
      render_max_side: 1024,
      line_width: 3,
      font_size: 16,
      crop_padding: 0.05,
      jpeg_quality: 0,
      render_history: 5,
      grid: !0,
      grid_step: 0,
      grid_min_step: 32,
      grid_lines: 24,
      grid_major_every: 4,
      grid_transparency: 10,
      grid_color: "#141414",
      edge_rulers: !0,
      ruler_labels: !0,
      ruler_transparency: 10,
      probe_marker: "ring",
      probe_label: "plate",
      probe_color: "mono",
      probe_layout: "grid",
      probe_spacing: 48,
      probe_scan_spacing: 96,
      probe_rows: 3,
      probe_tolerance: 4,
      probe_font_size: 12,
      probe_show_box: !1,
      probe_veil: !0
    }), r = /* @__PURE__ */ Li("");
    try {
      Object.assign(s, JSON.parse(n.api.getJson() || "{}"));
    } catch (f) {
      r.value = String(f);
    }
    const i = ri(() => /^#[0-9a-fA-F]{6}$/.test(s.grid_color) ? s.grid_color : "#141414");
    function o(f) {
      s.grid_color = f;
    }
    function l() {
      return JSON.stringify(s);
    }
    return t({ toJson: l }), (f, a) => (zn(), Us("div", Ul, [
      h("section", Nl, [
        h("h3", null, O(A(M)("Render")), 1),
        h("label", Hl, [
          h("span", null, O(A(M)("Working size (longest side, px)")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[0] || (a[0] = (u) => s.render_max_side = u),
            min: "256",
            max: "4096"
          }, null, 512), [
            [
              te,
              s.render_max_side,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("p", $l, O(A(M)("Every render is delivered at this size, and every coordinate the model passes is read in it.")), 1),
        h("label", Ll, [
          h("span", null, O(A(M)("Outline width (px)")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[1] || (a[1] = (u) => s.line_width = u),
            min: "1",
            max: "16"
          }, null, 512), [
            [
              te,
              s.line_width,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("label", Kl, [
          h("span", null, O(A(M)("Font size")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[2] || (a[2] = (u) => s.font_size = u),
            min: "8",
            max: "48"
          }, null, 512), [
            [
              te,
              s.font_size,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("p", Wl, O(A(M)("Object names and every ruler number. A digit too small to read is read anyway, wrongly.")), 1),
        h("label", Bl, [
          h("span", null, O(A(M)("Crop padding (fraction of the box)")), 1),
          B(h("input", {
            type: "number",
            step: "0.01",
            "onUpdate:modelValue": a[3] || (a[3] = (u) => s.crop_padding = u),
            min: "0",
            max: "1"
          }, null, 512), [
            [
              te,
              s.crop_padding,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("label", kl, [
          h("span", null, O(A(M)("JPEG quality (0 = PNG)")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[4] || (a[4] = (u) => s.jpeg_quality = u),
            min: "0",
            max: "100"
          }, null, 512), [
            [
              te,
              s.jpeg_quality,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("label", zl, [
          h("span", null, O(A(M)("Renders kept per chat")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[5] || (a[5] = (u) => s.render_history = u),
            min: "1",
            max: "20"
          }, null, 512), [
            [
              te,
              s.render_history,
              void 0,
              { number: !0 }
            ]
          ])
        ])
      ]),
      h("section", ql, [
        h("h3", null, O(A(M)("View grid")), 1),
        h("label", Jl, [
          B(h("input", {
            type: "checkbox",
            "onUpdate:modelValue": a[6] || (a[6] = (u) => s.grid = u)
          }, null, 512), [
            [wt, s.grid]
          ]),
          a[28] || (a[28] = ft()),
          h("span", null, O(A(M)("Draw the grid by default")), 1)
        ]),
        h("label", Gl, [
          h("span", null, O(A(M)("Spacing (px, 0 = derive from the frame)")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[7] || (a[7] = (u) => s.grid_step = u),
            min: "0",
            max: "500"
          }, null, 512), [
            [
              te,
              s.grid_step,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("label", Yl, [
          h("span", null, O(A(M)("Finest step (px)")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[8] || (a[8] = (u) => s.grid_min_step = u),
            min: "4",
            max: "256"
          }, null, 512), [
            [
              te,
              s.grid_min_step,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("p", Xl, O(A(M)("The lattice everything stands on, rulers included. The model reads the frame in patches of roughly this size, so lines closer together than one patch cost legibility and measure nothing.")), 1),
        h("label", Zl, [
          h("span", null, O(A(M)("Fine lines across the frame")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[9] || (a[9] = (u) => s.grid_lines = u),
            min: "4",
            max: "100"
          }, null, 512), [
            [
              te,
              s.grid_lines,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("p", Ql, O(A(M)("What stays constant as the view is cropped: the density of the ruler, not its spacing.")), 1),
        h("label", ec, [
          h("span", null, O(A(M)("Every Nth line is major and labelled")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[10] || (a[10] = (u) => s.grid_major_every = u),
            min: "1",
            max: "20"
          }, null, 512), [
            [
              te,
              s.grid_major_every,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("label", tc, [
          h("span", null, O(A(M)("Transparency (%)")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[11] || (a[11] = (u) => s.grid_transparency = u),
            min: "0",
            max: "95"
          }, null, 512), [
            [
              te,
              s.grid_transparency,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("p", nc, O(A(M)("An instrument you have to hunt for gets guessed past instead of read. If the grid hides too much, coarsen the step rather than fade the line.")), 1),
        h("label", sc, [
          h("span", null, O(A(M)("Colour")), 1),
          h("span", rc, [
            h("input", {
              type: "color",
              value: i.value,
              onInput: a[12] || (a[12] = (u) => o(u.target.value))
            }, null, 40, ic),
            B(h("input", {
              "onUpdate:modelValue": a[13] || (a[13] = (u) => s.grid_color = u),
              spellcheck: "false"
            }, null, 512), [
              [te, s.grid_color]
            ])
          ])
        ])
      ]),
      h("section", oc, [
        h("h3", null, O(A(M)("Edge rulers")), 1),
        h("label", lc, [
          B(h("input", {
            type: "checkbox",
            "onUpdate:modelValue": a[14] || (a[14] = (u) => s.edge_rulers = u)
          }, null, 512), [
            [wt, s.edge_rulers]
          ]),
          a[29] || (a[29] = ft()),
          h("span", null, O(A(M)("Draw the rulers by default")), 1)
        ]),
        h("label", cc, [
          B(h("input", {
            type: "checkbox",
            "onUpdate:modelValue": a[15] || (a[15] = (u) => s.ruler_labels = u)
          }, null, 512), [
            [wt, s.ruler_labels]
          ]),
          a[30] || (a[30] = ft()),
          h("span", null, O(A(M)("Number every ruler line")), 1)
        ]),
        h("label", fc, [
          h("span", null, O(A(M)("Transparency (%)")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[16] || (a[16] = (u) => s.ruler_transparency = u),
            min: "0",
            max: "95"
          }, null, 512), [
            [
              te,
              s.ruler_transparency,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("p", uc, O(A(M)("Dashed lines are inside the box, solid ones outside it; both step on the finest step above. Their spacing is not a setting — it is computed from the box.")), 1)
      ]),
      h("section", ac, [
        h("h3", null, O(A(M)("Probes")), 1),
        h("label", dc, [
          h("span", null, O(A(M)("Marker")), 1),
          B(h("select", {
            "onUpdate:modelValue": a[17] || (a[17] = (u) => s.probe_marker = u)
          }, [
            h("option", pc, O(A(M)("Hollow ring, number beside it")), 1),
            h("option", hc, O(A(M)("Translucent dot, number beside it")), 1),
            h("option", gc, O(A(M)("Disc with the number inside")), 1),
            h("option", mc, O(A(M)("The number alone")), 1)
          ], 512), [
            [Zt, s.probe_marker]
          ])
        ]),
        h("label", _c, [
          h("span", null, O(A(M)("Number beside a ring or dot")), 1),
          B(h("select", {
            "onUpdate:modelValue": a[18] || (a[18] = (u) => s.probe_label = u)
          }, [
            h("option", bc, O(A(M)("On a dark plate")), 1),
            h("option", yc, O(A(M)("White with a dark outline")), 1),
            h("option", xc, O(A(M)("Dark with a white outline")), 1)
          ], 512), [
            [Zt, s.probe_label]
          ])
        ]),
        h("label", vc, [
          h("span", null, O(A(M)("Colour")), 1),
          B(h("select", {
            "onUpdate:modelValue": a[19] || (a[19] = (u) => s.probe_color = u)
          }, [
            h("option", wc, O(A(M)("One colour for all")), 1),
            h("option", Sc, O(A(M)("The colour of the edge it answers for")), 1)
          ], 512), [
            [Zt, s.probe_color]
          ])
        ]),
        h("label", Cc, [
          h("span", null, O(A(M)("Layout")), 1),
          B(h("select", {
            "onUpdate:modelValue": a[20] || (a[20] = (u) => s.probe_layout = u)
          }, [
            h("option", Tc, O(A(M)("On the lattice")), 1),
            h("option", Ec, O(A(M)("Shifted randomly within the slot")), 1)
          ], 512), [
            [Zt, s.probe_layout]
          ])
        ]),
        h("label", Oc, [
          h("span", null, O(A(M)("One probe per (px) along an edge")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[21] || (a[21] = (u) => s.probe_spacing = u),
            min: "16",
            max: "256"
          }, null, 512), [
            [
              te,
              s.probe_spacing,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("label", Ac, [
          h("span", null, O(A(M)("Scan spacing (px)")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[22] || (a[22] = (u) => s.probe_scan_spacing = u),
            min: "24",
            max: "512"
          }, null, 512), [
            [
              te,
              s.probe_scan_spacing,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("p", Pc, O(A(M)("Covers the whole picture when there is no box yet. Coarser than the edge spacing: every probe is a number the model has to list.")), 1),
        h("label", Mc, [
          h("span", null, O(A(M)("Rows across a narrow band")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[23] || (a[23] = (u) => s.probe_rows = u),
            min: "1",
            max: "8"
          }, null, 512), [
            [
              te,
              s.probe_rows,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("label", Ic, [
          h("span", null, O(A(M)("Settled when the band is within (px)")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[24] || (a[24] = (u) => s.probe_tolerance = u),
            min: "1",
            max: "64"
          }, null, 512), [
            [
              te,
              s.probe_tolerance,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("label", Rc, [
          h("span", null, O(A(M)("Number size")), 1),
          B(h("input", {
            type: "number",
            "onUpdate:modelValue": a[25] || (a[25] = (u) => s.probe_font_size = u),
            min: "8",
            max: "48"
          }, null, 512), [
            [
              te,
              s.probe_font_size,
              void 0,
              { number: !0 }
            ]
          ])
        ]),
        h("p", Vc, O(A(M)("geom_probe_legibility finds the smallest size a model reads and uses it for the image being marked.")), 1),
        h("label", Fc, [
          B(h("input", {
            type: "checkbox",
            "onUpdate:modelValue": a[26] || (a[26] = (u) => s.probe_show_box = u)
          }, null, 512), [
            [wt, s.probe_show_box]
          ]),
          a[31] || (a[31] = ft()),
          h("span", null, O(A(M)("Draw the box under the probes")), 1)
        ]),
        h("label", Dc, [
          B(h("input", {
            type: "checkbox",
            "onUpdate:modelValue": a[27] || (a[27] = (u) => s.probe_veil = u)
          }, null, 512), [
            [wt, s.probe_veil]
          ]),
          a[32] || (a[32] = ft()),
          h("span", null, O(A(M)("Veil accepted objects")), 1)
        ])
      ]),
      r.value ? (zn(), Us("p", jc, O(r.value), 1)) : Go("", !0)
    ]));
  }
}), Nc = (e, t) => {
  const n = e.__vccOpts || e;
  for (const [s, r] of t)
    n[s] = r;
  return n;
}, Hc = /* @__PURE__ */ Nc(Uc, [["__scopeId", "data-v-9b7dab9b"]]);
function Lc(e, t) {
  var r;
  jl((r = t.t) == null ? void 0 : r.bind(t));
  const n = Vl(Hc, { api: t }), s = n.mount(e);
  return { save: () => s.toJson(), destroy: () => n.unmount() };
}
export {
  Lc as mount
};
