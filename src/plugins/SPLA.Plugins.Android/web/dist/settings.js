(function(){"use strict";try{if(typeof document<"u"){var a=document.createElement("style");a.appendChild(document.createTextNode(".android-settings[data-v-0819029f]{display:flex;flex-direction:column;gap:var(--gap, 12px);color:var(--text, inherit);font-size:var(--fs-sm, 12px)}.and-toolbar[data-v-0819029f]{display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap}.muted[data-v-0819029f]{color:var(--muted, #9aa0a6);font-size:var(--fs-xs, 11px)}.and-card[data-v-0819029f]{display:flex;flex-direction:column;gap:8px;padding:10px 12px;border:1px solid var(--border, #3a3a3c);border-radius:var(--radius, 8px);background:var(--elevated, #2d2d30)}.and-card-head[data-v-0819029f]{display:flex;align-items:center;justify-content:space-between;gap:8px;flex-wrap:wrap;padding-bottom:6px;border-bottom:1px solid color-mix(in srgb,var(--border, #3a3a3c) 60%,transparent)}h3[data-v-0819029f]{margin:0;font-size:var(--fs-sm, 12px);font-weight:600;color:var(--accent, #4ea1ff)}.and-badge[data-v-0819029f]{font-size:var(--fs-xs, 11px);color:var(--muted, #9aa0a6);border:1px solid var(--border, #3a3a3c);border-radius:999px;padding:1px 8px}.and-badge.ok[data-v-0819029f]{color:var(--ok, #2e9e5b);border-color:color-mix(in srgb,var(--ok, #2e9e5b) 50%,transparent)}.and-row[data-v-0819029f]{display:grid;grid-template-columns:minmax(180px,240px) 150px;align-items:center;gap:10px}.and-row.and-row-wide[data-v-0819029f]{grid-template-columns:minmax(180px,240px) minmax(220px,1fr)}.and-label[data-v-0819029f]{color:var(--muted, #9aa0a6)}input[data-v-0819029f]:not([type=checkbox]){width:100%;min-width:0;height:26px;padding:3px 8px;background:var(--bg, #1e1e1e);color:var(--text, #e6e6e6);border:1px solid var(--border, #3a3a3c);border-radius:var(--radius-sm, 6px);font:inherit}input[data-v-0819029f]:not([type=checkbox]):focus{outline:none;border-color:var(--accent, #4ea1ff)}.and-checks[data-v-0819029f]{display:flex;flex-wrap:wrap;gap:16px;padding-top:4px}.and-check[data-v-0819029f]{display:inline-flex;align-items:center;gap:6px;cursor:pointer}.actions[data-v-0819029f]{display:flex;gap:8px;flex-wrap:wrap}.and-btn[data-v-0819029f]{padding:4px 10px;background:var(--bg, #1e1e1e);color:var(--text, #e6e6e6);border:1px solid var(--border, #3a3a3c);border-radius:var(--radius-sm, 6px);font:inherit;font-size:var(--fs-sm, 12px);cursor:pointer}.and-btn[data-v-0819029f]:hover:not(:disabled){border-color:var(--accent, #4ea1ff);background:var(--accent-soft, rgba(78,161,255,.14));color:var(--accent, #4ea1ff)}.and-btn[data-v-0819029f]:disabled{opacity:.5;cursor:default}.and-folder[data-v-0819029f]{font-family:var(--mono, monospace);font-size:var(--fs-xs, 11px);color:var(--muted, #9aa0a6);overflow-wrap:anywhere}.and-job[data-v-0819029f]{margin:0;font-size:var(--fs-xs, 11px);color:var(--muted, #9aa0a6)}.and-err[data-v-0819029f]{margin:0;font-size:var(--fs-xs, 11px);color:var(--danger, #e05555)}@media(max-width:600px){.and-row[data-v-0819029f],.and-row.and-row-wide[data-v-0819029f]{grid-template-columns:1fr;gap:4px}}")),document.head.appendChild(a)}}catch(r){console.error("vite-plugin-css-injected-by-js",r)}})();
/**
* @vue/shared v3.5.39
* (c) 2018-present Yuxi (Evan) You and Vue contributors
* @license MIT
**/
// @__NO_SIDE_EFFECTS__
function Ws(e) {
  const t = /* @__PURE__ */ Object.create(null);
  for (const s of e.split(",")) t[s] = 1;
  return (s) => s in t;
}
const B = {}, ft = [], De = () => {
}, Yn = () => !1, ls = (e) => e.charCodeAt(0) === 111 && e.charCodeAt(1) === 110 && // uppercase letter
(e.charCodeAt(2) > 122 || e.charCodeAt(2) < 97), os = (e) => e.startsWith("onUpdate:"), ee = Object.assign, ks = (e, t) => {
  const s = e.indexOf(t);
  s > -1 && e.splice(s, 1);
}, nr = Object.prototype.hasOwnProperty, H = (e, t) => nr.call(e, t), M = Array.isArray, ut = (e) => Ht(e) === "[object Map]", cs = (e) => Ht(e) === "[object Set]", pn = (e) => Ht(e) === "[object Date]", F = (e) => typeof e == "function", z = (e) => typeof e == "string", je = (e) => typeof e == "symbol", $ = (e) => e !== null && typeof e == "object", zn = (e) => ($(e) || F(e)) && F(e.then) && F(e.catch), Xn = Object.prototype.toString, Ht = (e) => Xn.call(e), ir = (e) => Ht(e).slice(8, -1), Zn = (e) => Ht(e) === "[object Object]", Js = (e) => z(e) && e !== "NaN" && e[0] !== "-" && "" + parseInt(e, 10) === e, Ct = /* @__PURE__ */ Ws(
  // the leading comma is intentional so empty string "" is also included
  ",key,ref,ref_for,ref_key,onVnodeBeforeMount,onVnodeMounted,onVnodeBeforeUpdate,onVnodeUpdated,onVnodeBeforeUnmount,onVnodeUnmounted"
), fs = (e) => {
  const t = /* @__PURE__ */ Object.create(null);
  return ((s) => t[s] || (t[s] = e(s)));
}, rr = /-\w/g, xe = fs(
  (e) => e.replace(rr, (t) => t.slice(1).toUpperCase())
), lr = /\B([A-Z])/g, lt = fs(
  (e) => e.replace(lr, "-$1").toLowerCase()
), Qn = fs((e) => e.charAt(0).toUpperCase() + e.slice(1)), ys = fs(
  (e) => e ? `on${Qn(e)}` : ""
), Fe = (e, t) => !Object.is(e, t), Yt = (e, ...t) => {
  for (let s = 0; s < e.length; s++)
    e[s](...t);
}, ei = (e, t, s, n = !1) => {
  Object.defineProperty(e, t, {
    configurable: !0,
    enumerable: !1,
    writable: n,
    value: s
  });
}, qs = (e) => {
  const t = parseFloat(e);
  return isNaN(t) ? e : t;
};
let gn;
const us = () => gn || (gn = typeof globalThis < "u" ? globalThis : typeof self < "u" ? self : typeof window < "u" ? window : typeof global < "u" ? global : {});
function Gs(e) {
  if (M(e)) {
    const t = {};
    for (let s = 0; s < e.length; s++) {
      const n = e[s], i = z(n) ? ur(n) : Gs(n);
      if (i)
        for (const r in i)
          t[r] = i[r];
    }
    return t;
  } else if (z(e) || $(e))
    return e;
}
const or = /;(?![^(]*\))/g, cr = /:([^]+)/, fr = /\/\*[^]*?\*\//g;
function ur(e) {
  const t = {};
  return e.replace(fr, "").split(or).forEach((s) => {
    if (s) {
      const n = s.split(cr);
      n.length > 1 && (t[n[0].trim()] = n[1].trim());
    }
  }), t;
}
function as(e) {
  let t = "";
  if (z(e))
    t = e;
  else if (M(e))
    for (let s = 0; s < e.length; s++) {
      const n = as(e[s]);
      n && (t += n + " ");
    }
  else if ($(e))
    for (const s in e)
      e[s] && (t += s + " ");
  return t.trim();
}
const ar = "itemscope,allowfullscreen,formnovalidate,ismap,nomodule,novalidate,readonly", dr = /* @__PURE__ */ Ws(ar);
function ti(e) {
  return !!e || e === "";
}
function hr(e, t) {
  if (e.length !== t.length) return !1;
  let s = !0;
  for (let n = 0; s && n < e.length; n++)
    s = Vt(e[n], t[n]);
  return s;
}
function Vt(e, t) {
  if (e === t) return !0;
  let s = pn(e), n = pn(t);
  if (s || n)
    return s && n ? e.getTime() === t.getTime() : !1;
  if (s = je(e), n = je(t), s || n)
    return e === t;
  if (s = M(e), n = M(t), s || n)
    return s && n ? hr(e, t) : !1;
  if (s = $(e), n = $(t), s || n) {
    if (!s || !n)
      return !1;
    const i = Object.keys(e).length, r = Object.keys(t).length;
    if (i !== r)
      return !1;
    for (const o in e) {
      const l = e.hasOwnProperty(o), f = t.hasOwnProperty(o);
      if (l && !f || !l && f || !Vt(e[o], t[o]))
        return !1;
    }
  }
  return String(e) === String(t);
}
function si(e, t) {
  return e.findIndex((s) => Vt(s, t));
}
const ni = (e) => !!(e && e.__v_isRef === !0), q = (e) => z(e) ? e : e == null ? "" : M(e) || $(e) && (e.toString === Xn || !F(e.toString)) ? ni(e) ? q(e.value) : JSON.stringify(e, ii, 2) : String(e), ii = (e, t) => ni(t) ? ii(e, t.value) : ut(t) ? {
  [`Map(${t.size})`]: [...t.entries()].reduce(
    (s, [n, i], r) => (s[xs(n, r) + " =>"] = i, s),
    {}
  )
} : cs(t) ? {
  [`Set(${t.size})`]: [...t.values()].map((s) => xs(s))
} : je(t) ? xs(t) : $(t) && !M(t) && !Zn(t) ? String(t) : t, xs = (e, t = "") => {
  var s;
  return (
    // Symbol.description in es2019+ so we need to cast here to pass
    // the lib: es2016 check
    je(e) ? `Symbol(${(s = e.description) != null ? s : t})` : e
  );
};
/**
* @vue/reactivity v3.5.39
* (c) 2018-present Yuxi (Evan) You and Vue contributors
* @license MIT
**/
let Q;
class pr {
  // TODO isolatedDeclarations "__v_skip"
  constructor(t = !1) {
    this.detached = t, this._active = !0, this._on = 0, this.effects = [], this.cleanups = [], this._isPaused = !1, this._warnOnRun = !0, this.__v_skip = !0, !t && Q && (Q.active ? (this.parent = Q, this.index = (Q.scopes || (Q.scopes = [])).push(
      this
    ) - 1) : (this._active = !1, this._warnOnRun = !1));
  }
  get active() {
    return this._active;
  }
  pause() {
    if (this._active) {
      this._isPaused = !0;
      let t, s;
      if (this.scopes)
        for (t = 0, s = this.scopes.length; t < s; t++)
          this.scopes[t].pause();
      for (t = 0, s = this.effects.length; t < s; t++)
        this.effects[t].pause();
    }
  }
  /**
   * Resumes the effect scope, including all child scopes and effects.
   */
  resume() {
    if (this._active && this._isPaused) {
      this._isPaused = !1;
      let t, s;
      if (this.scopes)
        for (t = 0, s = this.scopes.length; t < s; t++)
          this.scopes[t].resume();
      for (t = 0, s = this.effects.length; t < s; t++)
        this.effects[t].resume();
    }
  }
  run(t) {
    if (this._active) {
      const s = Q;
      try {
        return Q = this, t();
      } finally {
        Q = s;
      }
    }
  }
  /**
   * This should only be called on non-detached scopes
   * @internal
   */
  on() {
    ++this._on === 1 && (this.prevScope = Q, Q = this);
  }
  /**
   * This should only be called on non-detached scopes
   * @internal
   */
  off() {
    if (this._on > 0 && --this._on === 0) {
      if (Q === this)
        Q = this.prevScope;
      else {
        let t = Q;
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
      let s, n;
      for (s = 0, n = this.effects.length; s < n; s++)
        this.effects[s].stop();
      for (this.effects.length = 0, s = 0, n = this.cleanups.length; s < n; s++)
        this.cleanups[s]();
      if (this.cleanups.length = 0, this.scopes) {
        for (s = 0, n = this.scopes.length; s < n; s++)
          this.scopes[s].stop(!0);
        this.scopes.length = 0;
      }
      if (!this.detached && this.parent && !t) {
        const i = this.parent.scopes.pop();
        i && i !== this && (this.parent.scopes[this.index] = i, i.index = this.index);
      }
      this.parent = void 0;
    }
  }
}
function gr() {
  return Q;
}
let J;
const Ss = /* @__PURE__ */ new WeakSet();
class ri {
  constructor(t) {
    this.fn = t, this.deps = void 0, this.depsTail = void 0, this.flags = 5, this.next = void 0, this.cleanup = void 0, this.scheduler = void 0, Q && (Q.active ? Q.effects.push(this) : this.flags &= -2);
  }
  pause() {
    this.flags |= 64;
  }
  resume() {
    this.flags & 64 && (this.flags &= -65, Ss.has(this) && (Ss.delete(this), this.trigger()));
  }
  /**
   * @internal
   */
  notify() {
    this.flags & 2 && !(this.flags & 32) || this.flags & 8 || oi(this);
  }
  run() {
    if (!(this.flags & 1))
      return this.fn();
    this.flags |= 2, _n(this), ci(this);
    const t = J, s = Se;
    J = this, Se = !0;
    try {
      return this.fn();
    } finally {
      fi(this), J = t, Se = s, this.flags &= -3;
    }
  }
  stop() {
    if (this.flags & 1) {
      for (let t = this.deps; t; t = t.nextDep)
        Xs(t);
      this.deps = this.depsTail = void 0, _n(this), this.onStop && this.onStop(), this.flags &= -2;
    }
  }
  trigger() {
    this.flags & 64 ? Ss.add(this) : this.scheduler ? this.scheduler() : this.runIfDirty();
  }
  /**
   * @internal
   */
  runIfDirty() {
    Fs(this) && this.run();
  }
  get dirty() {
    return Fs(this);
  }
}
let li = 0, Tt, Et;
function oi(e, t = !1) {
  if (e.flags |= 8, t) {
    e.next = Et, Et = e;
    return;
  }
  e.next = Tt, Tt = e;
}
function Ys() {
  li++;
}
function zs() {
  if (--li > 0)
    return;
  if (Et) {
    let t = Et;
    for (Et = void 0; t; ) {
      const s = t.next;
      t.next = void 0, t.flags &= -9, t = s;
    }
  }
  let e;
  for (; Tt; ) {
    let t = Tt;
    for (Tt = void 0; t; ) {
      const s = t.next;
      if (t.next = void 0, t.flags &= -9, t.flags & 1)
        try {
          t.trigger();
        } catch (n) {
          e || (e = n);
        }
      t = s;
    }
  }
  if (e) throw e;
}
function ci(e) {
  for (let t = e.deps; t; t = t.nextDep)
    t.version = -1, t.prevActiveLink = t.dep.activeLink, t.dep.activeLink = t;
}
function fi(e) {
  let t, s = e.depsTail, n = s;
  for (; n; ) {
    const i = n.prevDep;
    n.version === -1 ? (n === s && (s = i), Xs(n), _r(n)) : t = n, n.dep.activeLink = n.prevActiveLink, n.prevActiveLink = void 0, n = i;
  }
  e.deps = t, e.depsTail = s;
}
function Fs(e) {
  for (let t = e.deps; t; t = t.nextDep)
    if (t.dep.version !== t.version || t.dep.computed && (ui(t.dep.computed) || t.dep.version !== t.version))
      return !0;
  return !!e._dirty;
}
function ui(e) {
  if (e.flags & 4 && !(e.flags & 16) || (e.flags &= -17, e.globalVersion === It) || (e.globalVersion = It, !e.isSSR && e.flags & 128 && (!e.deps && !e._dirty || !Fs(e))))
    return;
  e.flags |= 2;
  const t = e.dep, s = J, n = Se;
  J = e, Se = !0;
  try {
    ci(e);
    const i = e.fn(e._value);
    (t.version === 0 || Fe(i, e._value)) && (e.flags |= 128, e._value = i, t.version++);
  } catch (i) {
    throw t.version++, i;
  } finally {
    J = s, Se = n, fi(e), e.flags &= -3;
  }
}
function Xs(e, t = !1) {
  const { dep: s, prevSub: n, nextSub: i } = e;
  if (n && (n.nextSub = i, e.prevSub = void 0), i && (i.prevSub = n, e.nextSub = void 0), s.subs === e && (s.subs = n, !n && s.computed)) {
    s.computed.flags &= -5;
    for (let r = s.computed.deps; r; r = r.nextDep)
      Xs(r, !0);
  }
  !t && !--s.sc && s.map && s.map.delete(s.key);
}
function _r(e) {
  const { prevDep: t, nextDep: s } = e;
  t && (t.nextDep = s, e.prevDep = void 0), s && (s.prevDep = t, e.nextDep = void 0);
}
let Se = !0;
const ai = [];
function Ne() {
  ai.push(Se), Se = !1;
}
function He() {
  const e = ai.pop();
  Se = e === void 0 ? !0 : e;
}
function _n(e) {
  const { cleanup: t } = e;
  if (e.cleanup = void 0, t) {
    const s = J;
    J = void 0;
    try {
      t();
    } finally {
      J = s;
    }
  }
}
let It = 0;
class mr {
  constructor(t, s) {
    this.sub = t, this.dep = s, this.version = s.version, this.nextDep = this.prevDep = this.nextSub = this.prevSub = this.prevActiveLink = void 0;
  }
}
class Zs {
  // TODO isolatedDeclarations "__v_skip"
  constructor(t) {
    this.computed = t, this.version = 0, this.activeLink = void 0, this.subs = void 0, this.map = void 0, this.key = void 0, this.sc = 0, this.__v_skip = !0;
  }
  track(t) {
    if (!J || !Se || J === this.computed)
      return;
    let s = this.activeLink;
    if (s === void 0 || s.sub !== J)
      s = this.activeLink = new mr(J, this), J.deps ? (s.prevDep = J.depsTail, J.depsTail.nextDep = s, J.depsTail = s) : J.deps = J.depsTail = s, di(s);
    else if (s.version === -1 && (s.version = this.version, s.nextDep)) {
      const n = s.nextDep;
      n.prevDep = s.prevDep, s.prevDep && (s.prevDep.nextDep = n), s.prevDep = J.depsTail, s.nextDep = void 0, J.depsTail.nextDep = s, J.depsTail = s, J.deps === s && (J.deps = n);
    }
    return s;
  }
  trigger(t) {
    this.version++, It++, this.notify(t);
  }
  notify(t) {
    Ys();
    try {
      for (let s = this.subs; s; s = s.prevSub)
        s.sub.notify() && s.sub.dep.notify();
    } finally {
      zs();
    }
  }
}
function di(e) {
  if (e.dep.sc++, e.sub.flags & 4) {
    const t = e.dep.computed;
    if (t && !e.dep.subs) {
      t.flags |= 20;
      for (let n = t.deps; n; n = n.nextDep)
        di(n);
    }
    const s = e.dep.subs;
    s !== e && (e.prevSub = s, s && (s.nextSub = e)), e.dep.subs = e;
  }
}
const Ds = /* @__PURE__ */ new WeakMap(), it = /* @__PURE__ */ Symbol(
  ""
), js = /* @__PURE__ */ Symbol(
  ""
), Rt = /* @__PURE__ */ Symbol(
  ""
);
function te(e, t, s) {
  if (Se && J) {
    let n = Ds.get(e);
    n || Ds.set(e, n = /* @__PURE__ */ new Map());
    let i = n.get(s);
    i || (n.set(s, i = new Zs()), i.map = n, i.key = s), i.track();
  }
}
function Ue(e, t, s, n, i, r) {
  const o = Ds.get(e);
  if (!o) {
    It++;
    return;
  }
  const l = (f) => {
    f && f.trigger();
  };
  if (Ys(), t === "clear")
    o.forEach(l);
  else {
    const f = M(e), d = f && Js(s);
    if (f && s === "length") {
      const a = Number(n);
      o.forEach((p, C) => {
        (C === "length" || C === Rt || !je(C) && C >= a) && l(p);
      });
    } else
      switch ((s !== void 0 || o.has(void 0)) && l(o.get(s)), d && l(o.get(Rt)), t) {
        case "add":
          f ? d && l(o.get("length")) : (l(o.get(it)), ut(e) && l(o.get(js)));
          break;
        case "delete":
          f || (l(o.get(it)), ut(e) && l(o.get(js)));
          break;
        case "set":
          ut(e) && l(o.get(it));
          break;
      }
  }
  zs();
}
function ot(e) {
  const t = /* @__PURE__ */ N(e);
  return t === e ? t : (te(t, "iterate", Rt), /* @__PURE__ */ me(e) ? t : t.map(we));
}
function ds(e) {
  return te(e = /* @__PURE__ */ N(e), "iterate", Rt), e;
}
function Ie(e, t) {
  return /* @__PURE__ */ We(e) ? pt(/* @__PURE__ */ rt(e) ? we(t) : t) : we(t);
}
const br = {
  __proto__: null,
  [Symbol.iterator]() {
    return ws(this, Symbol.iterator, (e) => Ie(this, e));
  },
  concat(...e) {
    return ot(this).concat(
      ...e.map((t) => M(t) ? ot(t) : t)
    );
  },
  entries() {
    return ws(this, "entries", (e) => (e[1] = Ie(this, e[1]), e));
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
      (s) => s.map((n) => Ie(this, n)),
      arguments
    );
  },
  find(e, t) {
    return Ve(
      this,
      "find",
      e,
      t,
      (s) => Ie(this, s),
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
      (s) => Ie(this, s),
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
    return Cs(this, "includes", e);
  },
  indexOf(...e) {
    return Cs(this, "indexOf", e);
  },
  join(e) {
    return ot(this).join(e);
  },
  // keys() iterator only reads `length`, no optimization required
  lastIndexOf(...e) {
    return Cs(this, "lastIndexOf", e);
  },
  map(e, t) {
    return Ve(this, "map", e, t, void 0, arguments);
  },
  pop() {
    return yt(this, "pop");
  },
  push(...e) {
    return yt(this, "push", e);
  },
  reduce(e, ...t) {
    return mn(this, "reduce", e, t);
  },
  reduceRight(e, ...t) {
    return mn(this, "reduceRight", e, t);
  },
  shift() {
    return yt(this, "shift");
  },
  // slice could use ARRAY_ITERATE but also seems to beg for range tracking
  some(e, t) {
    return Ve(this, "some", e, t, void 0, arguments);
  },
  splice(...e) {
    return yt(this, "splice", e);
  },
  toReversed() {
    return ot(this).toReversed();
  },
  toSorted(e) {
    return ot(this).toSorted(e);
  },
  toSpliced(...e) {
    return ot(this).toSpliced(...e);
  },
  unshift(...e) {
    return yt(this, "unshift", e);
  },
  values() {
    return ws(this, "values", (e) => Ie(this, e));
  }
};
function ws(e, t, s) {
  const n = ds(e), i = n[t]();
  return n !== e && !/* @__PURE__ */ me(e) && (i._next = i.next, i.next = () => {
    const r = i._next();
    return r.done || (r.value = s(r.value)), r;
  }), i;
}
const vr = Array.prototype;
function Ve(e, t, s, n, i, r) {
  const o = ds(e), l = o !== e && !/* @__PURE__ */ me(e), f = o[t];
  if (f !== vr[t]) {
    const p = f.apply(e, r);
    return l ? we(p) : p;
  }
  let d = s;
  o !== e && (l ? d = function(p, C) {
    return s.call(this, Ie(e, p), C, e);
  } : s.length > 2 && (d = function(p, C) {
    return s.call(this, p, C, e);
  }));
  const a = f.call(o, d, n);
  return l && i ? i(a) : a;
}
function mn(e, t, s, n) {
  const i = ds(e), r = i !== e && !/* @__PURE__ */ me(e);
  let o = s, l = !1;
  i !== e && (r ? (l = n.length === 0, o = function(d, a, p) {
    return l && (l = !1, d = Ie(e, d)), s.call(this, d, Ie(e, a), p, e);
  }) : s.length > 3 && (o = function(d, a, p) {
    return s.call(this, d, a, p, e);
  }));
  const f = i[t](o, ...n);
  return l ? Ie(e, f) : f;
}
function Cs(e, t, s) {
  const n = /* @__PURE__ */ N(e);
  te(n, "iterate", Rt);
  const i = n[t](...s);
  return (i === -1 || i === !1) && /* @__PURE__ */ tn(s[0]) ? (s[0] = /* @__PURE__ */ N(s[0]), n[t](...s)) : i;
}
function yt(e, t, s = []) {
  Ne(), Ys();
  const n = (/* @__PURE__ */ N(e))[t].apply(e, s);
  return zs(), He(), n;
}
const yr = /* @__PURE__ */ Ws("__proto__,__v_isRef,__isVue"), hi = new Set(
  /* @__PURE__ */ Object.getOwnPropertyNames(Symbol).filter((e) => e !== "arguments" && e !== "caller").map((e) => Symbol[e]).filter(je)
);
function xr(e) {
  je(e) || (e = String(e));
  const t = /* @__PURE__ */ N(this);
  return te(t, "has", e), t.hasOwnProperty(e);
}
class pi {
  constructor(t = !1, s = !1) {
    this._isReadonly = t, this._isShallow = s;
  }
  get(t, s, n) {
    if (s === "__v_skip") return t.__v_skip;
    const i = this._isReadonly, r = this._isShallow;
    if (s === "__v_isReactive")
      return !i;
    if (s === "__v_isReadonly")
      return i;
    if (s === "__v_isShallow")
      return r;
    if (s === "__v_raw")
      return n === (i ? r ? Ir : bi : r ? mi : _i).get(t) || // receiver is not the reactive proxy, but has the same prototype
      // this means the receiver is a user proxy of the reactive proxy
      Object.getPrototypeOf(t) === Object.getPrototypeOf(n) ? t : void 0;
    const o = M(t);
    if (!i) {
      let f;
      if (o && (f = br[s]))
        return f;
      if (s === "hasOwnProperty")
        return xr;
    }
    const l = Reflect.get(
      t,
      s,
      // if this is a proxy wrapping a ref, return methods using the raw ref
      // as receiver so that we don't have to call `toRaw` on the ref in all
      // its class methods
      /* @__PURE__ */ se(t) ? t : n
    );
    if ((je(s) ? hi.has(s) : yr(s)) || (i || te(t, "get", s), r))
      return l;
    if (/* @__PURE__ */ se(l)) {
      const f = o && Js(s) ? l : l.value;
      return i && $(f) ? /* @__PURE__ */ Hs(f) : f;
    }
    return $(l) ? i ? /* @__PURE__ */ Hs(l) : /* @__PURE__ */ Ft(l) : l;
  }
}
class gi extends pi {
  constructor(t = !1) {
    super(!1, t);
  }
  set(t, s, n, i) {
    let r = t[s];
    const o = M(t) && Js(s);
    if (!this._isShallow) {
      const d = /* @__PURE__ */ We(r);
      if (!/* @__PURE__ */ me(n) && !/* @__PURE__ */ We(n) && (r = /* @__PURE__ */ N(r), n = /* @__PURE__ */ N(n)), !o && /* @__PURE__ */ se(r) && !/* @__PURE__ */ se(n))
        return d || (r.value = n), !0;
    }
    const l = o ? Number(s) < t.length : H(t, s), f = Reflect.set(
      t,
      s,
      n,
      /* @__PURE__ */ se(t) ? t : i
    );
    return t === /* @__PURE__ */ N(i) && f && (l ? Fe(n, r) && Ue(t, "set", s, n) : Ue(t, "add", s, n)), f;
  }
  deleteProperty(t, s) {
    const n = H(t, s);
    t[s];
    const i = Reflect.deleteProperty(t, s);
    return i && n && Ue(t, "delete", s, void 0), i;
  }
  has(t, s) {
    const n = Reflect.has(t, s);
    return (!je(s) || !hi.has(s)) && te(t, "has", s), n;
  }
  ownKeys(t) {
    return te(
      t,
      "iterate",
      M(t) ? "length" : it
    ), Reflect.ownKeys(t);
  }
}
class Sr extends pi {
  constructor(t = !1) {
    super(!0, t);
  }
  set(t, s) {
    return !0;
  }
  deleteProperty(t, s) {
    return !0;
  }
}
const wr = /* @__PURE__ */ new gi(), Cr = /* @__PURE__ */ new Sr(), Tr = /* @__PURE__ */ new gi(!0);
const Ns = (e) => e, kt = (e) => Reflect.getPrototypeOf(e);
function Er(e, t, s) {
  return function(...n) {
    const i = this.__v_raw, r = /* @__PURE__ */ N(i), o = ut(r), l = e === "entries" || e === Symbol.iterator && o, f = e === "keys" && o, d = i[e](...n), a = s ? Ns : t ? pt : we;
    return !t && te(
      r,
      "iterate",
      f ? js : it
    ), ee(
      // inheriting all iterator properties
      Object.create(d),
      {
        // iterator protocol
        next() {
          const { value: p, done: C } = d.next();
          return C ? { value: p, done: C } : {
            value: l ? [a(p[0]), a(p[1])] : a(p),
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
function Or(e, t) {
  const s = {
    get(i) {
      const r = this.__v_raw, o = /* @__PURE__ */ N(r), l = /* @__PURE__ */ N(i);
      e || (Fe(i, l) && te(o, "get", i), te(o, "get", l));
      const { has: f } = kt(o), d = t ? Ns : e ? pt : we;
      if (f.call(o, i))
        return d(r.get(i));
      if (f.call(o, l))
        return d(r.get(l));
      r !== o && r.get(i);
    },
    get size() {
      const i = this.__v_raw;
      return !e && te(/* @__PURE__ */ N(i), "iterate", it), i.size;
    },
    has(i) {
      const r = this.__v_raw, o = /* @__PURE__ */ N(r), l = /* @__PURE__ */ N(i);
      return e || (Fe(i, l) && te(o, "has", i), te(o, "has", l)), i === l ? r.has(i) : r.has(i) || r.has(l);
    },
    forEach(i, r) {
      const o = this, l = o.__v_raw, f = /* @__PURE__ */ N(l), d = t ? Ns : e ? pt : we;
      return !e && te(f, "iterate", it), l.forEach((a, p) => i.call(r, d(a), d(p), o));
    }
  };
  return ee(
    s,
    e ? {
      add: Jt("add"),
      set: Jt("set"),
      delete: Jt("delete"),
      clear: Jt("clear")
    } : {
      add(i) {
        const r = /* @__PURE__ */ N(this), o = kt(r), l = /* @__PURE__ */ N(i), f = !t && !/* @__PURE__ */ me(i) && !/* @__PURE__ */ We(i) ? l : i;
        return o.has.call(r, f) || Fe(i, f) && o.has.call(r, i) || Fe(l, f) && o.has.call(r, l) || (r.add(f), Ue(r, "add", f, f)), this;
      },
      set(i, r) {
        !t && !/* @__PURE__ */ me(r) && !/* @__PURE__ */ We(r) && (r = /* @__PURE__ */ N(r));
        const o = /* @__PURE__ */ N(this), { has: l, get: f } = kt(o);
        let d = l.call(o, i);
        d || (i = /* @__PURE__ */ N(i), d = l.call(o, i));
        const a = f.call(o, i);
        return o.set(i, r), d ? Fe(r, a) && Ue(o, "set", i, r) : Ue(o, "add", i, r), this;
      },
      delete(i) {
        const r = /* @__PURE__ */ N(this), { has: o, get: l } = kt(r);
        let f = o.call(r, i);
        f || (i = /* @__PURE__ */ N(i), f = o.call(r, i)), l && l.call(r, i);
        const d = r.delete(i);
        return f && Ue(r, "delete", i, void 0), d;
      },
      clear() {
        const i = /* @__PURE__ */ N(this), r = i.size !== 0, o = i.clear();
        return r && Ue(
          i,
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
  ].forEach((i) => {
    s[i] = Er(i, e, t);
  }), s;
}
function Qs(e, t) {
  const s = Or(e, t);
  return (n, i, r) => i === "__v_isReactive" ? !e : i === "__v_isReadonly" ? e : i === "__v_raw" ? n : Reflect.get(
    H(s, i) && i in n ? s : n,
    i,
    r
  );
}
const Ar = {
  get: /* @__PURE__ */ Qs(!1, !1)
}, Pr = {
  get: /* @__PURE__ */ Qs(!1, !0)
}, Mr = {
  get: /* @__PURE__ */ Qs(!0, !1)
};
const _i = /* @__PURE__ */ new WeakMap(), mi = /* @__PURE__ */ new WeakMap(), bi = /* @__PURE__ */ new WeakMap(), Ir = /* @__PURE__ */ new WeakMap();
function Rr(e) {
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
function Ft(e) {
  return /* @__PURE__ */ We(e) ? e : en(
    e,
    !1,
    wr,
    Ar,
    _i
  );
}
// @__NO_SIDE_EFFECTS__
function Fr(e) {
  return en(
    e,
    !1,
    Tr,
    Pr,
    mi
  );
}
// @__NO_SIDE_EFFECTS__
function Hs(e) {
  return en(
    e,
    !0,
    Cr,
    Mr,
    bi
  );
}
function en(e, t, s, n, i) {
  if (!$(e) || e.__v_raw && !(t && e.__v_isReactive) || e.__v_skip || !Object.isExtensible(e))
    return e;
  const r = i.get(e);
  if (r)
    return r;
  const o = Rr(ir(e));
  if (o === 0)
    return e;
  const l = new Proxy(
    e,
    o === 2 ? n : s
  );
  return i.set(e, l), l;
}
// @__NO_SIDE_EFFECTS__
function rt(e) {
  return /* @__PURE__ */ We(e) ? /* @__PURE__ */ rt(e.__v_raw) : !!(e && e.__v_isReactive);
}
// @__NO_SIDE_EFFECTS__
function We(e) {
  return !!(e && e.__v_isReadonly);
}
// @__NO_SIDE_EFFECTS__
function me(e) {
  return !!(e && e.__v_isShallow);
}
// @__NO_SIDE_EFFECTS__
function tn(e) {
  return e ? !!e.__v_raw : !1;
}
// @__NO_SIDE_EFFECTS__
function N(e) {
  const t = e && e.__v_raw;
  return t ? /* @__PURE__ */ N(t) : e;
}
function Dr(e) {
  return !H(e, "__v_skip") && Object.isExtensible(e) && ei(e, "__v_skip", !0), e;
}
const we = (e) => $(e) ? /* @__PURE__ */ Ft(e) : e, pt = (e) => $(e) ? /* @__PURE__ */ Hs(e) : e;
// @__NO_SIDE_EFFECTS__
function se(e) {
  return e ? e.__v_isRef === !0 : !1;
}
// @__NO_SIDE_EFFECTS__
function Ts(e) {
  return jr(e, !1);
}
function jr(e, t) {
  return /* @__PURE__ */ se(e) ? e : new Nr(e, t);
}
class Nr {
  constructor(t, s) {
    this.dep = new Zs(), this.__v_isRef = !0, this.__v_isShallow = !1, this._rawValue = s ? t : /* @__PURE__ */ N(t), this._value = s ? t : we(t), this.__v_isShallow = s;
  }
  get value() {
    return this.dep.track(), this._value;
  }
  set value(t) {
    const s = this._rawValue, n = this.__v_isShallow || /* @__PURE__ */ me(t) || /* @__PURE__ */ We(t);
    t = n ? t : /* @__PURE__ */ N(t), Fe(t, s) && (this._rawValue = t, this._value = n ? t : we(t), this.dep.trigger());
  }
}
function oe(e) {
  return /* @__PURE__ */ se(e) ? e.value : e;
}
const Hr = {
  get: (e, t, s) => t === "__v_raw" ? e : oe(Reflect.get(e, t, s)),
  set: (e, t, s, n) => {
    const i = e[t];
    return /* @__PURE__ */ se(i) && !/* @__PURE__ */ se(s) ? (i.value = s, !0) : Reflect.set(e, t, s, n);
  }
};
function vi(e) {
  return /* @__PURE__ */ rt(e) ? e : new Proxy(e, Hr);
}
class Vr {
  constructor(t, s, n) {
    this.fn = t, this.setter = s, this._value = void 0, this.dep = new Zs(this), this.__v_isRef = !0, this.deps = void 0, this.depsTail = void 0, this.flags = 16, this.globalVersion = It - 1, this.next = void 0, this.effect = this, this.__v_isReadonly = !s, this.isSSR = n;
  }
  /**
   * @internal
   */
  notify() {
    if (this.flags |= 16, !(this.flags & 8) && // avoid infinite self recursion
    J !== this)
      return oi(this, !0), !0;
  }
  get value() {
    const t = this.dep.track();
    return ui(this), t && (t.version = this.dep.version), this._value;
  }
  set value(t) {
    this.setter && this.setter(t);
  }
}
// @__NO_SIDE_EFFECTS__
function $r(e, t, s = !1) {
  let n, i;
  return F(e) ? n = e : (n = e.get, i = e.set), new Vr(n, i, s);
}
const qt = {}, Zt = /* @__PURE__ */ new WeakMap();
let tt;
function Lr(e, t = !1, s = tt) {
  if (s) {
    let n = Zt.get(s);
    n || Zt.set(s, n = []), n.push(e);
  }
}
function Ur(e, t, s = B) {
  const { immediate: n, deep: i, once: r, scheduler: o, augmentJob: l, call: f } = s, d = (g) => i ? g : /* @__PURE__ */ me(g) || i === !1 || i === 0 ? Ke(g, 1) : Ke(g);
  let a, p, C, T, j = !1, P = !1;
  if (/* @__PURE__ */ se(e) ? (p = () => e.value, j = /* @__PURE__ */ me(e)) : /* @__PURE__ */ rt(e) ? (p = () => d(e), j = !0) : M(e) ? (P = !0, j = e.some((g) => /* @__PURE__ */ rt(g) || /* @__PURE__ */ me(g)), p = () => e.map((g) => {
    if (/* @__PURE__ */ se(g))
      return g.value;
    if (/* @__PURE__ */ rt(g))
      return d(g);
    if (F(g))
      return f ? f(g, 2) : g();
  })) : F(e) ? t ? p = f ? () => f(e, 2) : e : p = () => {
    if (C) {
      Ne();
      try {
        C();
      } finally {
        He();
      }
    }
    const g = tt;
    tt = a;
    try {
      return f ? f(e, 3, [T]) : e(T);
    } finally {
      tt = g;
    }
  } : p = De, t && i) {
    const g = p, L = i === !0 ? 1 / 0 : i;
    p = () => Ke(g(), L);
  }
  const G = gr(), W = () => {
    a.stop(), G && G.active && ks(G.effects, a);
  };
  if (r && t) {
    const g = t;
    t = (...L) => {
      const fe = g(...L);
      return W(), fe;
    };
  }
  let O = P ? new Array(e.length).fill(qt) : qt;
  const R = (g) => {
    if (!(!(a.flags & 1) || !a.dirty && !g))
      if (t) {
        const L = a.run();
        if (g || i || j || (P ? L.some((fe, ue) => Fe(fe, O[ue])) : Fe(L, O))) {
          C && C();
          const fe = tt;
          tt = a;
          try {
            const ue = [
              L,
              // pass undefined as the old value when it's changed for the first time
              O === qt ? void 0 : P && O[0] === qt ? [] : O,
              T
            ];
            O = L, f ? f(t, 3, ue) : (
              // @ts-expect-error
              t(...ue)
            );
          } finally {
            tt = fe;
          }
        }
      } else
        a.run();
  };
  return l && l(R), a = new ri(p), a.scheduler = o ? () => o(R, !1) : R, T = (g) => Lr(g, !1, a), C = a.onStop = () => {
    const g = Zt.get(a);
    if (g) {
      if (f)
        f(g, 4);
      else
        for (const L of g) L();
      Zt.delete(a);
    }
  }, t ? n ? R(!0) : O = a.run() : o ? o(R.bind(null, !0), !0) : a.run(), W.pause = a.pause.bind(a), W.resume = a.resume.bind(a), W.stop = W, W;
}
function Ke(e, t = 1 / 0, s) {
  if (t <= 0 || !$(e) || e.__v_skip || (s = s || /* @__PURE__ */ new Map(), (s.get(e) || 0) >= t))
    return e;
  if (s.set(e, t), t--, /* @__PURE__ */ se(e))
    Ke(e.value, t, s);
  else if (M(e))
    for (let n = 0; n < e.length; n++)
      Ke(e[n], t, s);
  else if (cs(e) || ut(e))
    e.forEach((n) => {
      Ke(n, t, s);
    });
  else if (Zn(e)) {
    for (const n in e)
      Ke(e[n], t, s);
    for (const n of Object.getOwnPropertySymbols(e))
      Object.prototype.propertyIsEnumerable.call(e, n) && Ke(e[n], t, s);
  }
  return e;
}
/**
* @vue/runtime-core v3.5.39
* (c) 2018-present Yuxi (Evan) You and Vue contributors
* @license MIT
**/
function $t(e, t, s, n) {
  try {
    return n ? e(...n) : e();
  } catch (i) {
    hs(i, t, s);
  }
}
function Ce(e, t, s, n) {
  if (F(e)) {
    const i = $t(e, t, s, n);
    return i && zn(i) && i.catch((r) => {
      hs(r, t, s);
    }), i;
  }
  if (M(e)) {
    const i = [];
    for (let r = 0; r < e.length; r++)
      i.push(Ce(e[r], t, s, n));
    return i;
  }
}
function hs(e, t, s, n = !0) {
  const i = t ? t.vnode : null, { errorHandler: r, throwUnhandledErrorInProduction: o } = t && t.appContext.config || B;
  if (t) {
    let l = t.parent;
    const f = t.proxy, d = `https://vuejs.org/error-reference/#runtime-${s}`;
    for (; l; ) {
      const a = l.ec;
      if (a) {
        for (let p = 0; p < a.length; p++)
          if (a[p](e, f, d) === !1)
            return;
      }
      l = l.parent;
    }
    if (r) {
      Ne(), $t(r, null, 10, [
        e,
        f,
        d
      ]), He();
      return;
    }
  }
  Kr(e, s, i, n, o);
}
function Kr(e, t, s, n = !0, i = !1) {
  if (i)
    throw e;
  console.error(e);
}
const re = [];
let Me = -1;
const at = [];
let Ge = null, ct = 0;
const yi = /* @__PURE__ */ Promise.resolve();
let Qt = null;
function Br(e) {
  const t = Qt || yi;
  return e ? t.then(this ? e.bind(this) : e) : t;
}
function Wr(e) {
  let t = Me + 1, s = re.length;
  for (; t < s; ) {
    const n = t + s >>> 1, i = re[n], r = Dt(i);
    r < e || r === e && i.flags & 2 ? t = n + 1 : s = n;
  }
  return t;
}
function sn(e) {
  if (!(e.flags & 1)) {
    const t = Dt(e), s = re[re.length - 1];
    !s || // fast path when the job id is larger than the tail
    !(e.flags & 2) && t >= Dt(s) ? re.push(e) : re.splice(Wr(t), 0, e), e.flags |= 1, xi();
  }
}
function xi() {
  Qt || (Qt = yi.then(wi));
}
function kr(e) {
  M(e) ? at.push(...e) : Ge && e.id === -1 ? Ge.splice(ct + 1, 0, e) : e.flags & 1 || (at.push(e), e.flags |= 1), xi();
}
function bn(e, t, s = Me + 1) {
  for (; s < re.length; s++) {
    const n = re[s];
    if (n && n.flags & 2) {
      if (e && n.id !== e.uid)
        continue;
      re.splice(s, 1), s--, n.flags & 4 && (n.flags &= -2), n(), n.flags & 4 || (n.flags &= -2);
    }
  }
}
function Si(e) {
  if (at.length) {
    const t = [...new Set(at)].sort(
      (s, n) => Dt(s) - Dt(n)
    );
    if (at.length = 0, Ge) {
      Ge.push(...t);
      return;
    }
    for (Ge = t, ct = 0; ct < Ge.length; ct++) {
      const s = Ge[ct];
      s.flags & 4 && (s.flags &= -2), s.flags & 8 || s(), s.flags &= -2;
    }
    Ge = null, ct = 0;
  }
}
const Dt = (e) => e.id == null ? e.flags & 2 ? -1 : 1 / 0 : e.id;
function wi(e) {
  try {
    for (Me = 0; Me < re.length; Me++) {
      const t = re[Me];
      t && !(t.flags & 8) && (t.flags & 4 && (t.flags &= -2), $t(
        t,
        t.i,
        t.i ? 15 : 14
      ), t.flags & 4 || (t.flags &= -2));
    }
  } finally {
    for (; Me < re.length; Me++) {
      const t = re[Me];
      t && (t.flags &= -2);
    }
    Me = -1, re.length = 0, Si(), Qt = null, (re.length || at.length) && wi();
  }
}
let _e = null, Ci = null;
function es(e) {
  const t = _e;
  return _e = e, Ci = e && e.type.__scopeId || null, t;
}
function Jr(e, t = _e, s) {
  if (!t || e._n)
    return e;
  const n = (...i) => {
    n._d && Mn(-1);
    const r = es(t);
    let o;
    try {
      o = e(...i);
    } finally {
      es(r), n._d && Mn(1);
    }
    return o;
  };
  return n._n = !0, n._c = !0, n._d = !0, n;
}
function Gt(e, t) {
  if (_e === null)
    return e;
  const s = ms(_e), n = e.dirs || (e.dirs = []);
  for (let i = 0; i < t.length; i++) {
    let [r, o, l, f = B] = t[i];
    r && (F(r) && (r = {
      mounted: r,
      updated: r
    }), r.deep && Ke(o), n.push({
      dir: r,
      instance: s,
      value: o,
      oldValue: void 0,
      arg: l,
      modifiers: f
    }));
  }
  return e;
}
function Qe(e, t, s, n) {
  const i = e.dirs, r = t && t.dirs;
  for (let o = 0; o < i.length; o++) {
    const l = i[o];
    r && (l.oldValue = r[o].value);
    let f = l.dir[n];
    f && (Ne(), Ce(f, s, 8, [
      e.el,
      l,
      e,
      t
    ]), He());
  }
}
function qr(e, t) {
  if (le) {
    let s = le.provides;
    const n = le.parent && le.parent.provides;
    n === s && (s = le.provides = Object.create(n)), s[e] = t;
  }
}
function zt(e, t, s = !1) {
  const n = Jl();
  if (n || dt) {
    let i = dt ? dt._context.provides : n ? n.parent == null || n.ce ? n.vnode.appContext && n.vnode.appContext.provides : n.parent.provides : void 0;
    if (i && e in i)
      return i[e];
    if (arguments.length > 1)
      return s && F(t) ? t.call(n && n.proxy) : t;
  }
}
const Gr = /* @__PURE__ */ Symbol.for("v-scx"), Yr = () => zt(Gr);
function Es(e, t, s) {
  return Ti(e, t, s);
}
function Ti(e, t, s = B) {
  const { immediate: n, deep: i, flush: r, once: o } = s, l = ee({}, s), f = t && n || !t && r !== "post";
  let d;
  if (Nt) {
    if (r === "sync") {
      const T = Yr();
      d = T.__watcherHandles || (T.__watcherHandles = []);
    } else if (!f) {
      const T = () => {
      };
      return T.stop = De, T.resume = De, T.pause = De, T;
    }
  }
  const a = le;
  l.call = (T, j, P) => Ce(T, a, j, P);
  let p = !1;
  r === "post" ? l.scheduler = (T) => {
    ce(T, a && a.suspense);
  } : r !== "sync" && (p = !0, l.scheduler = (T, j) => {
    j ? T() : sn(T);
  }), l.augmentJob = (T) => {
    t && (T.flags |= 4), p && (T.flags |= 2, a && (T.id = a.uid, T.i = a));
  };
  const C = Ur(e, t, l);
  return Nt && (d ? d.push(C) : f && C()), C;
}
function zr(e, t, s) {
  const n = this.proxy, i = z(e) ? e.includes(".") ? Ei(n, e) : () => n[e] : e.bind(n, n);
  let r;
  F(t) ? r = t : (r = t.handler, s = t);
  const o = Lt(this), l = Ti(i, r.bind(n), s);
  return o(), l;
}
function Ei(e, t) {
  const s = t.split(".");
  return () => {
    let n = e;
    for (let i = 0; i < s.length && n; i++)
      n = n[s[i]];
    return n;
  };
}
const Xr = /* @__PURE__ */ Symbol("_vte"), Zr = (e) => e.__isTeleport, Os = /* @__PURE__ */ Symbol("_leaveCb");
function nn(e, t) {
  e.shapeFlag & 6 && e.component ? (e.transition = t, nn(e.component.subTree, t)) : e.shapeFlag & 128 ? (e.ssContent.transition = t.clone(e.ssContent), e.ssFallback.transition = t.clone(e.ssFallback)) : e.transition = t;
}
// @__NO_SIDE_EFFECTS__
function Qr(e, t) {
  return F(e) ? (
    // #8236: extend call and options.name access are considered side-effects
    // by Rollup, so we have to wrap it in a pure-annotated IIFE.
    ee({ name: e.name }, t, { setup: e })
  ) : e;
}
function Oi(e) {
  e.ids = [e.ids[0] + e.ids[2]++ + "-", 0, 0];
}
function vn(e, t) {
  let s;
  return !!((s = Object.getOwnPropertyDescriptor(e, t)) && !s.configurable);
}
const ts = /* @__PURE__ */ new WeakMap();
function Ot(e, t, s, n, i = !1) {
  if (M(e)) {
    e.forEach(
      (P, G) => Ot(
        P,
        t && (M(t) ? t[G] : t),
        s,
        n,
        i
      )
    );
    return;
  }
  if (At(n) && !i) {
    n.shapeFlag & 512 && n.type.__asyncResolved && n.component.subTree.component && Ot(e, t, s, n.component.subTree);
    return;
  }
  const r = n.shapeFlag & 4 ? ms(n.component) : n.el, o = i ? null : r, { i: l, r: f } = e, d = t && t.r, a = l.refs === B ? l.refs = {} : l.refs, p = l.setupState, C = /* @__PURE__ */ N(p), T = p === B ? Yn : (P) => vn(a, P) ? !1 : H(C, P), j = (P, G) => !(G && vn(a, G));
  if (d != null && d !== f) {
    if (yn(t), z(d))
      a[d] = null, T(d) && (p[d] = null);
    else if (/* @__PURE__ */ se(d)) {
      const P = t;
      j(d, P.k) && (d.value = null), P.k && (a[P.k] = null);
    }
  }
  if (F(f)) {
    Ne();
    try {
      $t(f, l, 12, [o, a]);
    } finally {
      He();
    }
  } else {
    const P = z(f), G = /* @__PURE__ */ se(f);
    if (P || G) {
      const W = () => {
        if (e.f) {
          const O = P ? T(f) ? p[f] : a[f] : j() || !e.k ? f.value : a[e.k];
          if (i)
            M(O) && ks(O, r);
          else if (M(O))
            O.includes(r) || O.push(r);
          else if (P)
            a[f] = [r], T(f) && (p[f] = a[f]);
          else {
            const R = [r];
            j(f, e.k) && (f.value = R), e.k && (a[e.k] = R);
          }
        } else P ? (a[f] = o, T(f) && (p[f] = o)) : G && (j(f, e.k) && (f.value = o), e.k && (a[e.k] = o));
      };
      if (o) {
        const O = () => {
          W(), ts.delete(e);
        };
        O.id = -1, ts.set(e, O), ce(O, s);
      } else
        yn(e), W();
    }
  }
}
function yn(e) {
  const t = ts.get(e);
  t && (t.flags |= 8, ts.delete(e));
}
us().requestIdleCallback;
us().cancelIdleCallback;
const At = (e) => !!e.type.__asyncLoader, Ai = (e) => e.type.__isKeepAlive;
function el(e, t) {
  Pi(e, "a", t);
}
function tl(e, t) {
  Pi(e, "da", t);
}
function Pi(e, t, s = le) {
  const n = e.__wdc || (e.__wdc = () => {
    let i = s;
    for (; i; ) {
      if (i.isDeactivated)
        return;
      i = i.parent;
    }
    return e();
  });
  if (ps(t, n, s), s) {
    let i = s.parent;
    for (; i && i.parent; )
      Ai(i.parent.vnode) && sl(n, t, s, i), i = i.parent;
  }
}
function sl(e, t, s, n) {
  const i = ps(
    t,
    e,
    n,
    !0
    /* prepend */
  );
  rn(() => {
    ks(n[t], i);
  }, s);
}
function ps(e, t, s = le, n = !1) {
  if (s) {
    const i = s[e] || (s[e] = []), r = t.__weh || (t.__weh = (...o) => {
      Ne();
      const l = Lt(s), f = Ce(t, s, e, o);
      return l(), He(), f;
    });
    return n ? i.unshift(r) : i.push(r), r;
  }
}
const ke = (e) => (t, s = le) => {
  (!Nt || e === "sp") && ps(e, (...n) => t(...n), s);
}, nl = ke("bm"), Mi = ke("m"), il = ke(
  "bu"
), rl = ke("u"), ll = ke(
  "bum"
), rn = ke("um"), ol = ke(
  "sp"
), cl = ke("rtg"), fl = ke("rtc");
function ul(e, t = le) {
  ps("ec", e, t);
}
const al = /* @__PURE__ */ Symbol.for("v-ndc");
function xn(e, t, s, n) {
  let i;
  const r = s, o = M(e);
  if (o || z(e)) {
    const l = o && /* @__PURE__ */ rt(e);
    let f = !1, d = !1;
    l && (f = !/* @__PURE__ */ me(e), d = /* @__PURE__ */ We(e), e = ds(e)), i = new Array(e.length);
    for (let a = 0, p = e.length; a < p; a++)
      i[a] = t(
        f ? d ? pt(we(e[a])) : we(e[a]) : e[a],
        a,
        void 0,
        r
      );
  } else if (typeof e == "number") {
    i = new Array(e);
    for (let l = 0; l < e; l++)
      i[l] = t(l + 1, l, void 0, r);
  } else if ($(e))
    if (e[Symbol.iterator])
      i = Array.from(
        e,
        (l, f) => t(l, f, void 0, r)
      );
    else {
      const l = Object.keys(e);
      i = new Array(l.length);
      for (let f = 0, d = l.length; f < d; f++) {
        const a = l[f];
        i[f] = t(e[a], a, f, r);
      }
    }
  else
    i = [];
  return i;
}
const Vs = (e) => e ? Xi(e) ? ms(e) : Vs(e.parent) : null, Pt = (
  // Move PURE marker to new line to workaround compiler discarding it
  // due to type annotation
  /* @__PURE__ */ ee(/* @__PURE__ */ Object.create(null), {
    $: (e) => e,
    $el: (e) => e.vnode.el,
    $data: (e) => e.data,
    $props: (e) => e.props,
    $attrs: (e) => e.attrs,
    $slots: (e) => e.slots,
    $refs: (e) => e.refs,
    $parent: (e) => Vs(e.parent),
    $root: (e) => Vs(e.root),
    $host: (e) => e.ce,
    $emit: (e) => e.emit,
    $options: (e) => Ri(e),
    $forceUpdate: (e) => e.f || (e.f = () => {
      sn(e.update);
    }),
    $nextTick: (e) => e.n || (e.n = Br.bind(e.proxy)),
    $watch: (e) => zr.bind(e)
  })
), As = (e, t) => e !== B && !e.__isScriptSetup && H(e, t), dl = {
  get({ _: e }, t) {
    if (t === "__v_skip")
      return !0;
    const { ctx: s, setupState: n, data: i, props: r, accessCache: o, type: l, appContext: f } = e;
    if (t[0] !== "$") {
      const C = o[t];
      if (C !== void 0)
        switch (C) {
          case 1:
            return n[t];
          case 2:
            return i[t];
          case 4:
            return s[t];
          case 3:
            return r[t];
        }
      else {
        if (As(n, t))
          return o[t] = 1, n[t];
        if (i !== B && H(i, t))
          return o[t] = 2, i[t];
        if (H(r, t))
          return o[t] = 3, r[t];
        if (s !== B && H(s, t))
          return o[t] = 4, s[t];
        $s && (o[t] = 0);
      }
    }
    const d = Pt[t];
    let a, p;
    if (d)
      return t === "$attrs" && te(e.attrs, "get", ""), d(e);
    if (
      // css module (injected by vue-loader)
      (a = l.__cssModules) && (a = a[t])
    )
      return a;
    if (s !== B && H(s, t))
      return o[t] = 4, s[t];
    if (
      // global properties
      p = f.config.globalProperties, H(p, t)
    )
      return p[t];
  },
  set({ _: e }, t, s) {
    const { data: n, setupState: i, ctx: r } = e;
    return As(i, t) ? (i[t] = s, !0) : n !== B && H(n, t) ? (n[t] = s, !0) : H(e.props, t) || t[0] === "$" && t.slice(1) in e ? !1 : (r[t] = s, !0);
  },
  has({
    _: { data: e, setupState: t, accessCache: s, ctx: n, appContext: i, props: r, type: o }
  }, l) {
    let f;
    return !!(s[l] || e !== B && l[0] !== "$" && H(e, l) || As(t, l) || H(r, l) || H(n, l) || H(Pt, l) || H(i.config.globalProperties, l) || (f = o.__cssModules) && f[l]);
  },
  defineProperty(e, t, s) {
    return s.get != null ? e._.accessCache[t] = 0 : H(s, "value") && this.set(e, t, s.value, null), Reflect.defineProperty(e, t, s);
  }
};
function Sn(e) {
  return M(e) ? e.reduce(
    (t, s) => (t[s] = null, t),
    {}
  ) : e;
}
let $s = !0;
function hl(e) {
  const t = Ri(e), s = e.proxy, n = e.ctx;
  $s = !1, t.beforeCreate && wn(t.beforeCreate, e, "bc");
  const {
    // state
    data: i,
    computed: r,
    methods: o,
    watch: l,
    provide: f,
    inject: d,
    // lifecycle
    created: a,
    beforeMount: p,
    mounted: C,
    beforeUpdate: T,
    updated: j,
    activated: P,
    deactivated: G,
    beforeDestroy: W,
    beforeUnmount: O,
    destroyed: R,
    unmounted: g,
    render: L,
    renderTracked: fe,
    renderTriggered: ue,
    errorCaptured: be,
    serverPrefetch: ze,
    // public API
    expose: ve,
    inheritAttrs: _t,
    // assets
    components: Ut,
    directives: Kt,
    filters: bs
  } = t;
  if (d && pl(d, n, null), o)
    for (const Y in o) {
      const k = o[Y];
      F(k) && (n[Y] = k.bind(s));
    }
  if (i) {
    const Y = i.call(s, s);
    $(Y) && (e.data = /* @__PURE__ */ Ft(Y));
  }
  if ($s = !0, r)
    for (const Y in r) {
      const k = r[Y], Xe = F(k) ? k.bind(s, s) : F(k.get) ? k.get.bind(s, s) : De, Bt = !F(k) && F(k.set) ? k.set.bind(s) : De, Ze = Zl({
        get: Xe,
        set: Bt
      });
      Object.defineProperty(n, Y, {
        enumerable: !0,
        configurable: !0,
        get: () => Ze.value,
        set: (Te) => Ze.value = Te
      });
    }
  if (l)
    for (const Y in l)
      Ii(l[Y], n, s, Y);
  if (f) {
    const Y = F(f) ? f.call(s) : f;
    Reflect.ownKeys(Y).forEach((k) => {
      qr(k, Y[k]);
    });
  }
  a && wn(a, e, "c");
  function ne(Y, k) {
    M(k) ? k.forEach((Xe) => Y(Xe.bind(s))) : k && Y(k.bind(s));
  }
  if (ne(nl, p), ne(Mi, C), ne(il, T), ne(rl, j), ne(el, P), ne(tl, G), ne(ul, be), ne(fl, fe), ne(cl, ue), ne(ll, O), ne(rn, g), ne(ol, ze), M(ve))
    if (ve.length) {
      const Y = e.exposed || (e.exposed = {});
      ve.forEach((k) => {
        Object.defineProperty(Y, k, {
          get: () => s[k],
          set: (Xe) => s[k] = Xe,
          enumerable: !0
        });
      });
    } else e.exposed || (e.exposed = {});
  L && e.render === De && (e.render = L), _t != null && (e.inheritAttrs = _t), Ut && (e.components = Ut), Kt && (e.directives = Kt), ze && Oi(e);
}
function pl(e, t, s = De) {
  M(e) && (e = Ls(e));
  for (const n in e) {
    const i = e[n];
    let r;
    $(i) ? "default" in i ? r = zt(
      i.from || n,
      i.default,
      !0
    ) : r = zt(i.from || n) : r = zt(i), /* @__PURE__ */ se(r) ? Object.defineProperty(t, n, {
      enumerable: !0,
      configurable: !0,
      get: () => r.value,
      set: (o) => r.value = o
    }) : t[n] = r;
  }
}
function wn(e, t, s) {
  Ce(
    M(e) ? e.map((n) => n.bind(t.proxy)) : e.bind(t.proxy),
    t,
    s
  );
}
function Ii(e, t, s, n) {
  let i = n.includes(".") ? Ei(s, n) : () => s[n];
  if (z(e)) {
    const r = t[e];
    F(r) && Es(i, r);
  } else if (F(e))
    Es(i, e.bind(s));
  else if ($(e))
    if (M(e))
      e.forEach((r) => Ii(r, t, s, n));
    else {
      const r = F(e.handler) ? e.handler.bind(s) : t[e.handler];
      F(r) && Es(i, r, e);
    }
}
function Ri(e) {
  const t = e.type, { mixins: s, extends: n } = t, {
    mixins: i,
    optionsCache: r,
    config: { optionMergeStrategies: o }
  } = e.appContext, l = r.get(t);
  let f;
  return l ? f = l : !i.length && !s && !n ? f = t : (f = {}, i.length && i.forEach(
    (d) => ss(f, d, o, !0)
  ), ss(f, t, o)), $(t) && r.set(t, f), f;
}
function ss(e, t, s, n = !1) {
  const { mixins: i, extends: r } = t;
  r && ss(e, r, s, !0), i && i.forEach(
    (o) => ss(e, o, s, !0)
  );
  for (const o in t)
    if (!(n && o === "expose")) {
      const l = gl[o] || s && s[o];
      e[o] = l ? l(e[o], t[o]) : t[o];
    }
  return e;
}
const gl = {
  data: Cn,
  props: Tn,
  emits: Tn,
  // objects
  methods: St,
  computed: St,
  // lifecycle
  beforeCreate: ie,
  created: ie,
  beforeMount: ie,
  mounted: ie,
  beforeUpdate: ie,
  updated: ie,
  beforeDestroy: ie,
  beforeUnmount: ie,
  destroyed: ie,
  unmounted: ie,
  activated: ie,
  deactivated: ie,
  errorCaptured: ie,
  serverPrefetch: ie,
  // assets
  components: St,
  directives: St,
  // watch
  watch: ml,
  // provide / inject
  provide: Cn,
  inject: _l
};
function Cn(e, t) {
  return t ? e ? function() {
    return ee(
      F(e) ? e.call(this, this) : e,
      F(t) ? t.call(this, this) : t
    );
  } : t : e;
}
function _l(e, t) {
  return St(Ls(e), Ls(t));
}
function Ls(e) {
  if (M(e)) {
    const t = {};
    for (let s = 0; s < e.length; s++)
      t[e[s]] = e[s];
    return t;
  }
  return e;
}
function ie(e, t) {
  return e ? [...new Set([].concat(e, t))] : t;
}
function St(e, t) {
  return e ? ee(/* @__PURE__ */ Object.create(null), e, t) : t;
}
function Tn(e, t) {
  return e ? M(e) && M(t) ? [.../* @__PURE__ */ new Set([...e, ...t])] : ee(
    /* @__PURE__ */ Object.create(null),
    Sn(e),
    Sn(t ?? {})
  ) : t;
}
function ml(e, t) {
  if (!e) return t;
  if (!t) return e;
  const s = ee(/* @__PURE__ */ Object.create(null), e);
  for (const n in t)
    s[n] = ie(e[n], t[n]);
  return s;
}
function Fi() {
  return {
    app: null,
    config: {
      isNativeTag: Yn,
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
let bl = 0;
function vl(e, t) {
  return function(n, i = null) {
    F(n) || (n = ee({}, n)), i != null && !$(i) && (i = null);
    const r = Fi(), o = /* @__PURE__ */ new WeakSet(), l = [];
    let f = !1;
    const d = r.app = {
      _uid: bl++,
      _component: n,
      _props: i,
      _container: null,
      _context: r,
      _instance: null,
      version: Ql,
      get config() {
        return r.config;
      },
      set config(a) {
      },
      use(a, ...p) {
        return o.has(a) || (a && F(a.install) ? (o.add(a), a.install(d, ...p)) : F(a) && (o.add(a), a(d, ...p))), d;
      },
      mixin(a) {
        return r.mixins.includes(a) || r.mixins.push(a), d;
      },
      component(a, p) {
        return p ? (r.components[a] = p, d) : r.components[a];
      },
      directive(a, p) {
        return p ? (r.directives[a] = p, d) : r.directives[a];
      },
      mount(a, p, C) {
        if (!f) {
          const T = d._ceVNode || Be(n, i);
          return T.appContext = r, C === !0 ? C = "svg" : C === !1 && (C = void 0), e(T, a, C), f = !0, d._container = a, a.__vue_app__ = d, ms(T.component);
        }
      },
      onUnmount(a) {
        l.push(a);
      },
      unmount() {
        f && (Ce(
          l,
          d._instance,
          16
        ), e(null, d._container), delete d._container.__vue_app__);
      },
      provide(a, p) {
        return r.provides[a] = p, d;
      },
      runWithContext(a) {
        const p = dt;
        dt = d;
        try {
          return a();
        } finally {
          dt = p;
        }
      }
    };
    return d;
  };
}
let dt = null;
const yl = (e, t) => t === "modelValue" || t === "model-value" ? e.modelModifiers : e[`${t}Modifiers`] || e[`${xe(t)}Modifiers`] || e[`${lt(t)}Modifiers`];
function xl(e, t, ...s) {
  if (e.isUnmounted) return;
  const n = e.vnode.props || B;
  let i = s;
  const r = t.startsWith("update:"), o = r && yl(n, t.slice(7));
  o && (o.trim && (i = s.map((a) => z(a) ? a.trim() : a)), o.number && (i = s.map(qs)));
  let l, f = n[l = ys(t)] || // also try camelCase event handler (#2249)
  n[l = ys(xe(t))];
  !f && r && (f = n[l = ys(lt(t))]), f && Ce(
    f,
    e,
    6,
    i
  );
  const d = n[l + "Once"];
  if (d) {
    if (!e.emitted)
      e.emitted = {};
    else if (e.emitted[l])
      return;
    e.emitted[l] = !0, Ce(
      d,
      e,
      6,
      i
    );
  }
}
const Sl = /* @__PURE__ */ new WeakMap();
function Di(e, t, s = !1) {
  const n = s ? Sl : t.emitsCache, i = n.get(e);
  if (i !== void 0)
    return i;
  const r = e.emits;
  let o = {}, l = !1;
  if (!F(e)) {
    const f = (d) => {
      const a = Di(d, t, !0);
      a && (l = !0, ee(o, a));
    };
    !s && t.mixins.length && t.mixins.forEach(f), e.extends && f(e.extends), e.mixins && e.mixins.forEach(f);
  }
  return !r && !l ? ($(e) && n.set(e, null), null) : (M(r) ? r.forEach((f) => o[f] = null) : ee(o, r), $(e) && n.set(e, o), o);
}
function gs(e, t) {
  return !e || !ls(t) ? !1 : (t = t.slice(2), t = t === "Once" ? t : t.replace(/Once$/, ""), H(e, t[0].toLowerCase() + t.slice(1)) || H(e, lt(t)) || H(e, t));
}
function En(e) {
  const {
    type: t,
    vnode: s,
    proxy: n,
    withProxy: i,
    propsOptions: [r],
    slots: o,
    attrs: l,
    emit: f,
    render: d,
    renderCache: a,
    props: p,
    data: C,
    setupState: T,
    ctx: j,
    inheritAttrs: P
  } = e, G = es(e);
  let W, O;
  try {
    if (s.shapeFlag & 4) {
      const g = i || n, L = g;
      W = Re(
        d.call(
          L,
          g,
          a,
          p,
          T,
          C,
          j
        )
      ), O = l;
    } else {
      const g = t;
      W = Re(
        g.length > 1 ? g(
          p,
          { attrs: l, slots: o, emit: f }
        ) : g(
          p,
          null
        )
      ), O = t.props ? l : wl(l);
    }
  } catch (g) {
    Mt.length = 0, hs(g, e, 1), W = Be(Ye);
  }
  let R = W;
  if (O && P !== !1) {
    const g = Object.keys(O), { shapeFlag: L } = R;
    g.length && L & 7 && (r && g.some(os) && (O = Cl(
      O,
      r
    )), R = gt(R, O, !1, !0));
  }
  return s.dirs && (R = gt(R, null, !1, !0), R.dirs = R.dirs ? R.dirs.concat(s.dirs) : s.dirs), s.transition && nn(R, s.transition), W = R, es(G), W;
}
const wl = (e) => {
  let t;
  for (const s in e)
    (s === "class" || s === "style" || ls(s)) && ((t || (t = {}))[s] = e[s]);
  return t;
}, Cl = (e, t) => {
  const s = {};
  for (const n in e)
    (!os(n) || !(n.slice(9) in t)) && (s[n] = e[n]);
  return s;
};
function Tl(e, t, s) {
  const { props: n, children: i, component: r } = e, { props: o, children: l, patchFlag: f } = t, d = r.emitsOptions;
  if (t.dirs || t.transition)
    return !0;
  if (s && f >= 0) {
    if (f & 1024)
      return !0;
    if (f & 16)
      return n ? On(n, o, d) : !!o;
    if (f & 8) {
      const a = t.dynamicProps;
      for (let p = 0; p < a.length; p++) {
        const C = a[p];
        if (ji(o, n, C) && !gs(d, C))
          return !0;
      }
    }
  } else
    return (i || l) && (!l || !l.$stable) ? !0 : n === o ? !1 : n ? o ? On(n, o, d) : !0 : !!o;
  return !1;
}
function On(e, t, s) {
  const n = Object.keys(t);
  if (n.length !== Object.keys(e).length)
    return !0;
  for (let i = 0; i < n.length; i++) {
    const r = n[i];
    if (ji(t, e, r) && !gs(s, r))
      return !0;
  }
  return !1;
}
function ji(e, t, s) {
  const n = e[s], i = t[s];
  return s === "style" && $(n) && $(i) ? !Vt(n, i) : n !== i;
}
function El({ vnode: e, parent: t, suspense: s }, n) {
  for (; t; ) {
    const i = t.subTree;
    if (i.suspense && i.suspense.activeBranch === e && (i.suspense.vnode.el = i.el = n, e = i), i === e)
      (e = t.vnode).el = n, t = t.parent;
    else
      break;
  }
  s && s.activeBranch === e && (s.vnode.el = n);
}
const Ni = {}, Hi = () => Object.create(Ni), Vi = (e) => Object.getPrototypeOf(e) === Ni;
function Ol(e, t, s, n = !1) {
  const i = {}, r = Hi();
  e.propsDefaults = /* @__PURE__ */ Object.create(null), $i(e, t, i, r);
  for (const o in e.propsOptions[0])
    o in i || (i[o] = void 0);
  s ? e.props = n ? i : /* @__PURE__ */ Fr(i) : e.type.props ? e.props = i : e.props = r, e.attrs = r;
}
function Al(e, t, s, n) {
  const {
    props: i,
    attrs: r,
    vnode: { patchFlag: o }
  } = e, l = /* @__PURE__ */ N(i), [f] = e.propsOptions;
  let d = !1;
  if (
    // always force full diff in dev
    // - #1942 if hmr is enabled with sfc component
    // - vite#872 non-sfc component used by sfc component
    (n || o > 0) && !(o & 16)
  ) {
    if (o & 8) {
      const a = e.vnode.dynamicProps;
      for (let p = 0; p < a.length; p++) {
        let C = a[p];
        if (gs(e.emitsOptions, C))
          continue;
        const T = t[C];
        if (f)
          if (H(r, C))
            T !== r[C] && (r[C] = T, d = !0);
          else {
            const j = xe(C);
            i[j] = Us(
              f,
              l,
              j,
              T,
              e,
              !1
            );
          }
        else
          T !== r[C] && (r[C] = T, d = !0);
      }
    }
  } else {
    $i(e, t, i, r) && (d = !0);
    let a;
    for (const p in l)
      (!t || // for camelCase
      !H(t, p) && // it's possible the original props was passed in as kebab-case
      // and converted to camelCase (#955)
      ((a = lt(p)) === p || !H(t, a))) && (f ? s && // for camelCase
      (s[p] !== void 0 || // for kebab-case
      s[a] !== void 0) && (i[p] = Us(
        f,
        l,
        p,
        void 0,
        e,
        !0
      )) : delete i[p]);
    if (r !== l)
      for (const p in r)
        (!t || !H(t, p)) && (delete r[p], d = !0);
  }
  d && Ue(e.attrs, "set", "");
}
function $i(e, t, s, n) {
  const [i, r] = e.propsOptions;
  let o = !1, l;
  if (t)
    for (let f in t) {
      if (Ct(f))
        continue;
      const d = t[f];
      let a;
      i && H(i, a = xe(f)) ? !r || !r.includes(a) ? s[a] = d : (l || (l = {}))[a] = d : gs(e.emitsOptions, f) || (!(f in n) || d !== n[f]) && (n[f] = d, o = !0);
    }
  if (r) {
    const f = /* @__PURE__ */ N(s), d = l || B;
    for (let a = 0; a < r.length; a++) {
      const p = r[a];
      s[p] = Us(
        i,
        f,
        p,
        d[p],
        e,
        !H(d, p)
      );
    }
  }
  return o;
}
function Us(e, t, s, n, i, r) {
  const o = e[s];
  if (o != null) {
    const l = H(o, "default");
    if (l && n === void 0) {
      const f = o.default;
      if (o.type !== Function && !o.skipFactory && F(f)) {
        const { propsDefaults: d } = i;
        if (s in d)
          n = d[s];
        else {
          const a = Lt(i);
          n = d[s] = f.call(
            null,
            t
          ), a();
        }
      } else
        n = f;
      i.ce && i.ce._setProp(s, n);
    }
    o[
      0
      /* shouldCast */
    ] && (r && !l ? n = !1 : o[
      1
      /* shouldCastTrue */
    ] && (n === "" || n === lt(s)) && (n = !0));
  }
  return n;
}
const Pl = /* @__PURE__ */ new WeakMap();
function Li(e, t, s = !1) {
  const n = s ? Pl : t.propsCache, i = n.get(e);
  if (i)
    return i;
  const r = e.props, o = {}, l = [];
  let f = !1;
  if (!F(e)) {
    const a = (p) => {
      f = !0;
      const [C, T] = Li(p, t, !0);
      ee(o, C), T && l.push(...T);
    };
    !s && t.mixins.length && t.mixins.forEach(a), e.extends && a(e.extends), e.mixins && e.mixins.forEach(a);
  }
  if (!r && !f)
    return $(e) && n.set(e, ft), ft;
  if (M(r))
    for (let a = 0; a < r.length; a++) {
      const p = xe(r[a]);
      An(p) && (o[p] = B);
    }
  else if (r)
    for (const a in r) {
      const p = xe(a);
      if (An(p)) {
        const C = r[a], T = o[p] = M(C) || F(C) ? { type: C } : ee({}, C), j = T.type;
        let P = !1, G = !0;
        if (M(j))
          for (let W = 0; W < j.length; ++W) {
            const O = j[W], R = F(O) && O.name;
            if (R === "Boolean") {
              P = !0;
              break;
            } else R === "String" && (G = !1);
          }
        else
          P = F(j) && j.name === "Boolean";
        T[
          0
          /* shouldCast */
        ] = P, T[
          1
          /* shouldCastTrue */
        ] = G, (P || H(T, "default")) && l.push(p);
      }
    }
  const d = [o, l];
  return $(e) && n.set(e, d), d;
}
function An(e) {
  return e[0] !== "$" && !Ct(e);
}
const ln = (e) => e === "_" || e === "_ctx" || e === "$stable", on = (e) => M(e) ? e.map(Re) : [Re(e)], Ml = (e, t, s) => {
  if (t._n)
    return t;
  const n = Jr((...i) => on(t(...i)), s);
  return n._c = !1, n;
}, Ui = (e, t, s) => {
  const n = e._ctx;
  for (const i in e) {
    if (ln(i)) continue;
    const r = e[i];
    if (F(r))
      t[i] = Ml(i, r, n);
    else if (r != null) {
      const o = on(r);
      t[i] = () => o;
    }
  }
}, Ki = (e, t) => {
  const s = on(t);
  e.slots.default = () => s;
}, Bi = (e, t, s) => {
  for (const n in t)
    (s || !ln(n)) && (e[n] = t[n]);
}, Il = (e, t, s) => {
  const n = e.slots = Hi();
  if (e.vnode.shapeFlag & 32) {
    const i = t._;
    i ? (Bi(n, t, s), s && ei(n, "_", i, !0)) : Ui(t, n);
  } else t && Ki(e, t);
}, Rl = (e, t, s) => {
  const { vnode: n, slots: i } = e;
  let r = !0, o = B;
  if (n.shapeFlag & 32) {
    const l = t._;
    l ? s && l === 1 ? r = !1 : Bi(i, t, s) : (r = !t.$stable, Ui(t, i)), o = t;
  } else t && (Ki(e, t), o = { default: 1 });
  if (r)
    for (const l in i)
      !ln(l) && o[l] == null && delete i[l];
}, ce = Hl;
function Fl(e) {
  return Dl(e);
}
function Dl(e, t) {
  const s = us();
  s.__VUE__ = !0;
  const {
    insert: n,
    remove: i,
    patchProp: r,
    createElement: o,
    createText: l,
    createComment: f,
    setText: d,
    setElementText: a,
    parentNode: p,
    nextSibling: C,
    setScopeId: T = De,
    insertStaticContent: j
  } = e, P = (c, u, h, v = null, b = null, _ = null, S = void 0, x = null, y = !!u.dynamicChildren) => {
    if (c === u)
      return;
    c && !xt(c, u) && (v = Wt(c), Te(c, b, _, !0), c = null), u.patchFlag === -2 && (y = !1, u.dynamicChildren = null);
    const { type: m, ref: A, shapeFlag: w } = u;
    switch (m) {
      case _s:
        G(c, u, h, v);
        break;
      case Ye:
        W(c, u, h, v);
        break;
      case Ms:
        c == null && O(u, h, v, S);
        break;
      case he:
        Ut(
          c,
          u,
          h,
          v,
          b,
          _,
          S,
          x,
          y
        );
        break;
      default:
        w & 1 ? L(
          c,
          u,
          h,
          v,
          b,
          _,
          S,
          x,
          y
        ) : w & 6 ? Kt(
          c,
          u,
          h,
          v,
          b,
          _,
          S,
          x,
          y
        ) : (w & 64 || w & 128) && m.process(
          c,
          u,
          h,
          v,
          b,
          _,
          S,
          x,
          y,
          bt
        );
    }
    A != null && b ? Ot(A, c && c.ref, _, u || c, !u) : A == null && c && c.ref != null && Ot(c.ref, null, _, c, !0);
  }, G = (c, u, h, v) => {
    if (c == null)
      n(
        u.el = l(u.children),
        h,
        v
      );
    else {
      const b = u.el = c.el;
      u.children !== c.children && d(b, u.children);
    }
  }, W = (c, u, h, v) => {
    c == null ? n(
      u.el = f(u.children || ""),
      h,
      v
    ) : u.el = c.el;
  }, O = (c, u, h, v) => {
    [c.el, c.anchor] = j(
      c.children,
      u,
      h,
      v,
      c.el,
      c.anchor
    );
  }, R = ({ el: c, anchor: u }, h, v) => {
    let b;
    for (; c && c !== u; )
      b = C(c), n(c, h, v), c = b;
    n(u, h, v);
  }, g = ({ el: c, anchor: u }) => {
    let h;
    for (; c && c !== u; )
      h = C(c), i(c), c = h;
    i(u);
  }, L = (c, u, h, v, b, _, S, x, y) => {
    if (u.type === "svg" ? S = "svg" : u.type === "math" && (S = "mathml"), c == null)
      fe(
        u,
        h,
        v,
        b,
        _,
        S,
        x,
        y
      );
    else {
      const m = c.el && c.el._isVueCE ? c.el : null;
      try {
        m && m._beginPatch(), ze(
          c,
          u,
          b,
          _,
          S,
          x,
          y
        );
      } finally {
        m && m._endPatch();
      }
    }
  }, fe = (c, u, h, v, b, _, S, x) => {
    let y, m;
    const { props: A, shapeFlag: w, transition: E, dirs: I } = c;
    if (y = c.el = o(
      c.type,
      _,
      A && A.is,
      A
    ), w & 8 ? a(y, c.children) : w & 16 && be(
      c.children,
      y,
      null,
      v,
      b,
      Ps(c, _),
      S,
      x
    ), I && Qe(c, null, v, "created"), ue(y, c, c.scopeId, S, v), A) {
      for (const U in A)
        U !== "value" && !Ct(U) && r(y, U, null, A[U], _, v);
      "value" in A && r(y, "value", null, A.value, _), (m = A.onVnodeBeforeMount) && Pe(m, v, c);
    }
    I && Qe(c, null, v, "beforeMount");
    const D = jl(b, E);
    D && E.beforeEnter(y), n(y, u, h), ((m = A && A.onVnodeMounted) || D || I) && ce(() => {
      try {
        m && Pe(m, v, c), D && E.enter(y), I && Qe(c, null, v, "mounted");
      } finally {
      }
    }, b);
  }, ue = (c, u, h, v, b) => {
    if (h && T(c, h), v)
      for (let _ = 0; _ < v.length; _++)
        T(c, v[_]);
    if (b) {
      let _ = b.subTree;
      if (u === _ || qi(_.type) && (_.ssContent === u || _.ssFallback === u)) {
        const S = b.vnode;
        ue(
          c,
          S,
          S.scopeId,
          S.slotScopeIds,
          b.parent
        );
      }
    }
  }, be = (c, u, h, v, b, _, S, x, y = 0) => {
    for (let m = y; m < c.length; m++) {
      const A = c[m] = x ? Le(c[m]) : Re(c[m]);
      P(
        null,
        A,
        u,
        h,
        v,
        b,
        _,
        S,
        x
      );
    }
  }, ze = (c, u, h, v, b, _, S) => {
    const x = u.el = c.el;
    let { patchFlag: y, dynamicChildren: m, dirs: A } = u;
    y |= c.patchFlag & 16;
    const w = c.props || B, E = u.props || B;
    let I;
    if (h && et(h, !1), (I = E.onVnodeBeforeUpdate) && Pe(I, h, u, c), A && Qe(u, c, h, "beforeUpdate"), h && et(h, !0), // #6385 the old vnode may be a user-wrapped non-isomorphic block
    // Force full diff when block metadata is unstable.
    m && (!c.dynamicChildren || c.dynamicChildren.length !== m.length) && (y = 0, S = !1, m = null), (w.innerHTML && E.innerHTML == null || w.textContent && E.textContent == null) && a(x, ""), m ? ve(
      c.dynamicChildren,
      m,
      x,
      h,
      v,
      Ps(u, b),
      _
    ) : S || k(
      c,
      u,
      x,
      null,
      h,
      v,
      Ps(u, b),
      _,
      !1
    ), y > 0) {
      if (y & 16)
        _t(x, w, E, h, b);
      else if (y & 2 && w.class !== E.class && r(x, "class", null, E.class, b), y & 4 && r(x, "style", w.style, E.style, b), y & 8) {
        const D = u.dynamicProps;
        for (let U = 0; U < D.length; U++) {
          const V = D[U], X = w[V], Z = E[V];
          (Z !== X || V === "value") && r(x, V, X, Z, b, h);
        }
      }
      y & 1 && c.children !== u.children && a(x, u.children);
    } else !S && m == null && _t(x, w, E, h, b);
    ((I = E.onVnodeUpdated) || A) && ce(() => {
      I && Pe(I, h, u, c), A && Qe(u, c, h, "updated");
    }, v);
  }, ve = (c, u, h, v, b, _, S) => {
    for (let x = 0; x < u.length; x++) {
      const y = c[x], m = u[x], A = (
        // oldVNode may be an errored async setup() component inside Suspense
        // which will not have a mounted element
        y.el && // - In the case of a Fragment, we need to provide the actual parent
        // of the Fragment itself so it can move its children.
        (y.type === he || // - In the case of different nodes, there is going to be a replacement
        // which also requires the correct parent container
        !xt(y, m) || // - In the case of a component, it could contain anything.
        y.shapeFlag & 198) ? p(y.el) : (
          // In other cases, the parent container is not actually used so we
          // just pass the block element here to avoid a DOM parentNode call.
          h
        )
      );
      P(
        y,
        m,
        A,
        null,
        v,
        b,
        _,
        S,
        !0
      );
    }
  }, _t = (c, u, h, v, b) => {
    if (u !== h) {
      if (u !== B)
        for (const _ in u)
          !Ct(_) && !(_ in h) && r(
            c,
            _,
            u[_],
            null,
            b,
            v
          );
      for (const _ in h) {
        if (Ct(_)) continue;
        const S = h[_], x = u[_];
        S !== x && _ !== "value" && r(c, _, x, S, b, v);
      }
      "value" in h && r(c, "value", u.value, h.value, b);
    }
  }, Ut = (c, u, h, v, b, _, S, x, y) => {
    const m = u.el = c ? c.el : l(""), A = u.anchor = c ? c.anchor : l("");
    let { patchFlag: w, dynamicChildren: E, slotScopeIds: I } = u;
    I && (x = x ? x.concat(I) : I), c == null ? (n(m, h, v), n(A, h, v), be(
      // #10007
      // such fragment like `<></>` will be compiled into
      // a fragment which doesn't have a children.
      // In this case fallback to an empty array
      u.children || [],
      h,
      A,
      b,
      _,
      S,
      x,
      y
    )) : w > 0 && w & 64 && E && // #2715 the previous fragment could've been a BAILed one as a result
    // of renderSlot() with no valid children
    c.dynamicChildren && c.dynamicChildren.length === E.length ? (ve(
      c.dynamicChildren,
      E,
      h,
      b,
      _,
      S,
      x
    ), // #2080 if the stable fragment has a key, it's a <template v-for> that may
    //  get moved around. Make sure all root level vnodes inherit el.
    // #2134 or if it's a component root, it may also get moved around
    // as the component is being moved.
    (u.key != null || b && u === b.subTree) && Wi(
      c,
      u,
      !0
      /* shallow */
    )) : k(
      c,
      u,
      h,
      A,
      b,
      _,
      S,
      x,
      y
    );
  }, Kt = (c, u, h, v, b, _, S, x, y) => {
    u.slotScopeIds = x, c == null ? u.shapeFlag & 512 ? b.ctx.activate(
      u,
      h,
      v,
      S,
      y
    ) : bs(
      u,
      h,
      v,
      b,
      _,
      S,
      y
    ) : cn(c, u, y);
  }, bs = (c, u, h, v, b, _, S) => {
    const x = c.component = kl(
      c,
      v,
      b
    );
    if (Ai(c) && (x.ctx.renderer = bt), ql(x, !1, S), x.asyncDep) {
      if (b && b.registerDep(x, ne, S), !c.el) {
        const y = x.subTree = Be(Ye);
        W(null, y, u, h), c.placeholder = y.el;
      }
    } else
      ne(
        x,
        c,
        u,
        h,
        b,
        _,
        S
      );
  }, cn = (c, u, h) => {
    const v = u.component = c.component;
    if (Tl(c, u, h))
      if (v.asyncDep && !v.asyncResolved) {
        Y(v, u, h);
        return;
      } else
        v.next = u, v.update();
    else
      u.el = c.el, v.vnode = u;
  }, ne = (c, u, h, v, b, _, S) => {
    const x = () => {
      if (c.isMounted) {
        let { next: w, bu: E, u: I, parent: D, vnode: U } = c;
        {
          const Oe = ki(c);
          if (Oe) {
            w && (w.el = U.el, Y(c, w, S)), Oe.asyncDep.then(() => {
              ce(() => {
                c.isUnmounted || m();
              }, b);
            });
            return;
          }
        }
        let V = w, X;
        et(c, !1), w ? (w.el = U.el, Y(c, w, S)) : w = U, E && Yt(E), (X = w.props && w.props.onVnodeBeforeUpdate) && Pe(X, D, w, U), et(c, !0);
        const Z = En(c), Ee = c.subTree;
        c.subTree = Z, P(
          Ee,
          Z,
          // parent may have changed if it's in a teleport
          p(Ee.el),
          // anchor may have changed if it's in a fragment
          Wt(Ee),
          c,
          b,
          _
        ), w.el = Z.el, V === null && El(c, Z.el), I && ce(I, b), (X = w.props && w.props.onVnodeUpdated) && ce(
          () => Pe(X, D, w, U),
          b
        );
      } else {
        let w;
        const { el: E, props: I } = u, { bm: D, m: U, parent: V, root: X, type: Z } = c, Ee = At(u);
        et(c, !1), D && Yt(D), !Ee && (w = I && I.onVnodeBeforeMount) && Pe(w, V, u), et(c, !0);
        {
          X.ce && X.ce._hasShadowRoot() && X.ce._injectChildStyle(
            Z,
            c.parent ? c.parent.type : void 0
          );
          const Oe = c.subTree = En(c);
          P(
            null,
            Oe,
            h,
            v,
            c,
            b,
            _
          ), u.el = Oe.el;
        }
        if (U && ce(U, b), !Ee && (w = I && I.onVnodeMounted)) {
          const Oe = u;
          ce(
            () => Pe(w, V, Oe),
            b
          );
        }
        (u.shapeFlag & 256 || V && At(V.vnode) && V.vnode.shapeFlag & 256) && c.a && ce(c.a, b), c.isMounted = !0, u = h = v = null;
      }
    };
    c.scope.on();
    const y = c.effect = new ri(x);
    c.scope.off();
    const m = c.update = y.run.bind(y), A = c.job = y.runIfDirty.bind(y);
    A.i = c, A.id = c.uid, y.scheduler = () => sn(A), et(c, !0), m();
  }, Y = (c, u, h) => {
    u.component = c;
    const v = c.vnode.props;
    c.vnode = u, c.next = null, Al(c, u.props, v, h), Rl(c, u.children, h), Ne(), bn(c), He();
  }, k = (c, u, h, v, b, _, S, x, y = !1) => {
    const m = c && c.children, A = c ? c.shapeFlag : 0, w = u.children, { patchFlag: E, shapeFlag: I } = u;
    if (E > 0) {
      if (E & 128) {
        Bt(
          m,
          w,
          h,
          v,
          b,
          _,
          S,
          x,
          y
        );
        return;
      } else if (E & 256) {
        Xe(
          m,
          w,
          h,
          v,
          b,
          _,
          S,
          x,
          y
        );
        return;
      }
    }
    I & 8 ? (A & 16 && mt(m, b, _), w !== m && a(h, w)) : A & 16 ? I & 16 ? Bt(
      m,
      w,
      h,
      v,
      b,
      _,
      S,
      x,
      y
    ) : mt(m, b, _, !0) : (A & 8 && a(h, ""), I & 16 && be(
      w,
      h,
      v,
      b,
      _,
      S,
      x,
      y
    ));
  }, Xe = (c, u, h, v, b, _, S, x, y) => {
    c = c || ft, u = u || ft;
    const m = c.length, A = u.length, w = Math.min(m, A);
    let E;
    for (E = 0; E < w; E++) {
      const I = u[E] = y ? Le(u[E]) : Re(u[E]);
      P(
        c[E],
        I,
        h,
        null,
        b,
        _,
        S,
        x,
        y
      );
    }
    m > A ? mt(
      c,
      b,
      _,
      !0,
      !1,
      w
    ) : be(
      u,
      h,
      v,
      b,
      _,
      S,
      x,
      y,
      w
    );
  }, Bt = (c, u, h, v, b, _, S, x, y) => {
    let m = 0;
    const A = u.length;
    let w = c.length - 1, E = A - 1;
    for (; m <= w && m <= E; ) {
      const I = c[m], D = u[m] = y ? Le(u[m]) : Re(u[m]);
      if (xt(I, D))
        P(
          I,
          D,
          h,
          null,
          b,
          _,
          S,
          x,
          y
        );
      else
        break;
      m++;
    }
    for (; m <= w && m <= E; ) {
      const I = c[w], D = u[E] = y ? Le(u[E]) : Re(u[E]);
      if (xt(I, D))
        P(
          I,
          D,
          h,
          null,
          b,
          _,
          S,
          x,
          y
        );
      else
        break;
      w--, E--;
    }
    if (m > w) {
      if (m <= E) {
        const I = E + 1, D = I < A ? u[I].el : v;
        for (; m <= E; )
          P(
            null,
            u[m] = y ? Le(u[m]) : Re(u[m]),
            h,
            D,
            b,
            _,
            S,
            x,
            y
          ), m++;
      }
    } else if (m > E)
      for (; m <= w; )
        Te(c[m], b, _, !0), m++;
    else {
      const I = m, D = m, U = /* @__PURE__ */ new Map();
      for (m = D; m <= E; m++) {
        const ae = u[m] = y ? Le(u[m]) : Re(u[m]);
        ae.key != null && U.set(ae.key, m);
      }
      let V, X = 0;
      const Z = E - D + 1;
      let Ee = !1, Oe = 0;
      const vt = new Array(Z);
      for (m = 0; m < Z; m++) vt[m] = 0;
      for (m = I; m <= w; m++) {
        const ae = c[m];
        if (X >= Z) {
          Te(ae, b, _, !0);
          continue;
        }
        let Ae;
        if (ae.key != null)
          Ae = U.get(ae.key);
        else
          for (V = D; V <= E; V++)
            if (vt[V - D] === 0 && xt(ae, u[V])) {
              Ae = V;
              break;
            }
        Ae === void 0 ? Te(ae, b, _, !0) : (vt[Ae - D] = m + 1, Ae >= Oe ? Oe = Ae : Ee = !0, P(
          ae,
          u[Ae],
          h,
          null,
          b,
          _,
          S,
          x,
          y
        ), X++);
      }
      const an = Ee ? Nl(vt) : ft;
      for (V = an.length - 1, m = Z - 1; m >= 0; m--) {
        const ae = D + m, Ae = u[ae], dn = u[ae + 1], hn = ae + 1 < A ? (
          // #13559, #14173 fallback to el placeholder for unresolved async component
          dn.el || Ji(dn)
        ) : v;
        vt[m] === 0 ? P(
          null,
          Ae,
          h,
          hn,
          b,
          _,
          S,
          x,
          y
        ) : Ee && (V < 0 || m !== an[V] ? Ze(Ae, h, hn, 2) : V--);
      }
    }
  }, Ze = (c, u, h, v, b = null) => {
    const { el: _, type: S, transition: x, children: y, shapeFlag: m } = c;
    if (m & 6) {
      Ze(c.component.subTree, u, h, v);
      return;
    }
    if (m & 128) {
      c.suspense.move(u, h, v);
      return;
    }
    if (m & 64) {
      S.move(c, u, h, bt);
      return;
    }
    if (S === he) {
      n(_, u, h);
      for (let w = 0; w < y.length; w++)
        Ze(y[w], u, h, v);
      n(c.anchor, u, h);
      return;
    }
    if (S === Ms) {
      R(c, u, h);
      return;
    }
    if (v !== 2 && m & 1 && x)
      if (v === 0)
        x.persisted && !_[Os] ? n(_, u, h) : (x.beforeEnter(_), n(_, u, h), ce(() => x.enter(_), b));
      else {
        const { leave: w, delayLeave: E, afterLeave: I } = x, D = () => {
          c.ctx.isUnmounted ? i(_) : n(_, u, h);
        }, U = () => {
          const V = _._isLeaving || !!_[Os];
          _._isLeaving && _[Os](
            !0
            /* cancelled */
          ), x.persisted && !V ? D() : w(_, () => {
            D(), I && I();
          });
        };
        E ? E(_, D, U) : U();
      }
    else
      n(_, u, h);
  }, Te = (c, u, h, v = !1, b = !1) => {
    const {
      type: _,
      props: S,
      ref: x,
      children: y,
      dynamicChildren: m,
      shapeFlag: A,
      patchFlag: w,
      dirs: E,
      cacheIndex: I,
      memo: D
    } = c;
    if (w === -2 && (b = !1), x != null && (Ne(), Ot(x, null, h, c, !0), He()), I != null && (u.renderCache[I] = void 0), A & 256) {
      u.ctx.deactivate(c);
      return;
    }
    const U = A & 1 && E, V = !At(c);
    let X;
    if (V && (X = S && S.onVnodeBeforeUnmount) && Pe(X, u, c), A & 6)
      sr(c.component, h, v);
    else {
      if (A & 128) {
        c.suspense.unmount(h, v);
        return;
      }
      U && Qe(c, null, u, "beforeUnmount"), A & 64 ? c.type.remove(
        c,
        u,
        h,
        bt,
        v
      ) : m && // #5154
      // when v-once is used inside a block, setBlockTracking(-1) marks the
      // parent block with hasOnce: true
      // so that it doesn't take the fast path during unmount - otherwise
      // components nested in v-once are never unmounted.
      !m.hasOnce && // #1153: fast path should not be taken for non-stable (v-for) fragments
      (_ !== he || w > 0 && w & 64) ? mt(
        m,
        u,
        h,
        !1,
        !0
      ) : (_ === he && w & 384 || !b && A & 16) && mt(y, u, h), v && fn(c);
    }
    const Z = D != null && I == null;
    (V && (X = S && S.onVnodeUnmounted) || U || Z) && ce(() => {
      X && Pe(X, u, c), U && Qe(c, null, u, "unmounted"), Z && (c.el = null);
    }, h);
  }, fn = (c) => {
    const { type: u, el: h, anchor: v, transition: b } = c;
    if (u === he) {
      tr(h, v);
      return;
    }
    if (u === Ms) {
      g(c);
      return;
    }
    const _ = () => {
      i(h), b && !b.persisted && b.afterLeave && b.afterLeave();
    };
    if (c.shapeFlag & 1 && b && !b.persisted) {
      const { leave: S, delayLeave: x } = b, y = () => S(h, _);
      x ? x(c.el, _, y) : y();
    } else
      _();
  }, tr = (c, u) => {
    let h;
    for (; c !== u; )
      h = C(c), i(c), c = h;
    i(u);
  }, sr = (c, u, h) => {
    const { bum: v, scope: b, job: _, subTree: S, um: x, m: y, a: m } = c;
    Pn(y), Pn(m), v && Yt(v), b.stop(), _ && (_.flags |= 8, Te(S, c, u, h)), x && ce(x, u), ce(() => {
      c.isUnmounted = !0;
    }, u);
  }, mt = (c, u, h, v = !1, b = !1, _ = 0) => {
    for (let S = _; S < c.length; S++)
      Te(c[S], u, h, v, b);
  }, Wt = (c) => {
    if (c.shapeFlag & 6)
      return Wt(c.component.subTree);
    if (c.shapeFlag & 128)
      return c.suspense.next();
    const u = C(c.anchor || c.el), h = u && u[Xr];
    return h ? C(h) : u;
  };
  let vs = !1;
  const un = (c, u, h) => {
    let v;
    c == null ? u._vnode && (Te(u._vnode, null, null, !0), v = u._vnode.component) : P(
      u._vnode || null,
      c,
      u,
      null,
      null,
      null,
      h
    ), u._vnode = c, vs || (vs = !0, bn(v), Si(), vs = !1);
  }, bt = {
    p: P,
    um: Te,
    m: Ze,
    r: fn,
    mt: bs,
    mc: be,
    pc: k,
    pbc: ve,
    n: Wt,
    o: e
  };
  return {
    render: un,
    hydrate: void 0,
    createApp: vl(un)
  };
}
function Ps({ type: e, props: t }, s) {
  return s === "svg" && e === "foreignObject" || s === "mathml" && e === "annotation-xml" && t && t.encoding && t.encoding.includes("html") ? void 0 : s;
}
function et({ effect: e, job: t }, s) {
  s ? (e.flags |= 32, t.flags |= 4) : (e.flags &= -33, t.flags &= -5);
}
function jl(e, t) {
  return (!e || e && !e.pendingBranch) && t && !t.persisted;
}
function Wi(e, t, s = !1) {
  const n = e.children, i = t.children;
  if (M(n) && M(i))
    for (let r = 0; r < n.length; r++) {
      const o = n[r];
      let l = i[r];
      l.shapeFlag & 1 && !l.dynamicChildren && ((l.patchFlag <= 0 || l.patchFlag === 32) && (l = i[r] = Le(i[r]), l.el = o.el), !s && l.patchFlag !== -2 && Wi(o, l)), l.type === _s && (l.patchFlag === -1 && (l = i[r] = Le(l)), l.el = o.el), l.type === Ye && !l.el && (l.el = o.el);
    }
}
function Nl(e) {
  const t = e.slice(), s = [0];
  let n, i, r, o, l;
  const f = e.length;
  for (n = 0; n < f; n++) {
    const d = e[n];
    if (d !== 0) {
      if (i = s[s.length - 1], e[i] < d) {
        t[n] = i, s.push(n);
        continue;
      }
      for (r = 0, o = s.length - 1; r < o; )
        l = r + o >> 1, e[s[l]] < d ? r = l + 1 : o = l;
      d < e[s[r]] && (r > 0 && (t[n] = s[r - 1]), s[r] = n);
    }
  }
  for (r = s.length, o = s[r - 1]; r-- > 0; )
    s[r] = o, o = t[o];
  return s;
}
function ki(e) {
  const t = e.subTree.component;
  if (t)
    return t.asyncDep && !t.asyncResolved ? t : ki(t);
}
function Pn(e) {
  if (e)
    for (let t = 0; t < e.length; t++)
      e[t].flags |= 8;
}
function Ji(e) {
  if (e.placeholder)
    return e.placeholder;
  const t = e.component;
  return t ? Ji(t.subTree) : null;
}
const qi = (e) => e.__isSuspense;
function Hl(e, t) {
  t && t.pendingBranch ? M(e) ? t.effects.push(...e) : t.effects.push(e) : kr(e);
}
const he = /* @__PURE__ */ Symbol.for("v-fgt"), _s = /* @__PURE__ */ Symbol.for("v-txt"), Ye = /* @__PURE__ */ Symbol.for("v-cmt"), Ms = /* @__PURE__ */ Symbol.for("v-stc"), Mt = [];
let pe = null;
function ge(e = !1) {
  Mt.push(pe = e ? null : []);
}
function Vl() {
  Mt.pop(), pe = Mt[Mt.length - 1] || null;
}
let jt = 1;
function Mn(e, t = !1) {
  jt += e, e < 0 && pe && t && (pe.hasOnce = !0);
}
function Gi(e) {
  return e.dynamicChildren = jt > 0 ? pe || ft : null, Vl(), jt > 0 && pe && pe.push(e), e;
}
function ye(e, t, s, n, i, r) {
  return Gi(
    K(
      e,
      t,
      s,
      n,
      i,
      r,
      !0
    )
  );
}
function $l(e, t, s, n, i) {
  return Gi(
    Be(
      e,
      t,
      s,
      n,
      i,
      !0
    )
  );
}
function Yi(e) {
  return e ? e.__v_isVNode === !0 : !1;
}
function xt(e, t) {
  return e.type === t.type && e.key === t.key;
}
const zi = ({ key: e }) => e ?? null, Xt = ({
  ref: e,
  ref_key: t,
  ref_for: s
}) => (typeof e == "number" && (e = "" + e), e != null ? z(e) || /* @__PURE__ */ se(e) || F(e) ? { i: _e, r: e, k: t, f: !!s } : e : null);
function K(e, t = null, s = null, n = 0, i = null, r = e === he ? 0 : 1, o = !1, l = !1) {
  const f = {
    __v_isVNode: !0,
    __v_skip: !0,
    type: e,
    props: t,
    key: t && zi(t),
    ref: t && Xt(t),
    scopeId: Ci,
    slotScopeIds: null,
    children: s,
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
    shapeFlag: r,
    patchFlag: n,
    dynamicProps: i,
    dynamicChildren: null,
    appContext: null,
    ctx: _e
  };
  return l ? (ns(f, s), r & 128 && e.normalize(f)) : s && (f.shapeFlag |= z(s) ? 8 : 16), jt > 0 && // avoid a block node from tracking itself
  !o && // has current parent block
  pe && // presence of a patch flag indicates this node needs patching on updates.
  // component nodes also should always be patched, because even if the
  // component doesn't need to update, it needs to persist the instance on to
  // the next vnode so that it can be properly unmounted later.
  (f.patchFlag > 0 || r & 6) && // the EVENTS flag is only for hydration and if it is the only flag, the
  // vnode should not be considered dynamic due to handler caching.
  f.patchFlag !== 32 && pe.push(f), f;
}
const Be = Ll;
function Ll(e, t = null, s = null, n = 0, i = null, r = !1) {
  if ((!e || e === al) && (e = Ye), Yi(e)) {
    const l = gt(
      e,
      t,
      !0
      /* mergeRef: true */
    );
    return s && ns(l, s), jt > 0 && !r && pe && (l.shapeFlag & 6 ? pe[pe.indexOf(e)] = l : pe.push(l)), l.patchFlag = -2, l;
  }
  if (Xl(e) && (e = e.__vccOpts), t) {
    t = Ul(t);
    let { class: l, style: f } = t;
    l && !z(l) && (t.class = as(l)), $(f) && (/* @__PURE__ */ tn(f) && !M(f) && (f = ee({}, f)), t.style = Gs(f));
  }
  const o = z(e) ? 1 : qi(e) ? 128 : Zr(e) ? 64 : $(e) ? 4 : F(e) ? 2 : 0;
  return K(
    e,
    t,
    s,
    n,
    i,
    o,
    r,
    !0
  );
}
function Ul(e) {
  return e ? /* @__PURE__ */ tn(e) || Vi(e) ? ee({}, e) : e : null;
}
function gt(e, t, s = !1, n = !1) {
  const { props: i, ref: r, patchFlag: o, children: l, transition: f } = e, d = t ? Kl(i || {}, t) : i, a = {
    __v_isVNode: !0,
    __v_skip: !0,
    type: e.type,
    props: d,
    key: d && zi(d),
    ref: t && t.ref ? (
      // #2078 in the case of <component :is="vnode" ref="extra"/>
      // if the vnode itself already has a ref, cloneVNode will need to merge
      // the refs so the single vnode can be set on multiple refs
      s && r ? M(r) ? r.concat(Xt(t)) : [r, Xt(t)] : Xt(t)
    ) : r,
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
    patchFlag: t && e.type !== he ? o === -1 ? 16 : o | 16 : o,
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
    ssContent: e.ssContent && gt(e.ssContent),
    ssFallback: e.ssFallback && gt(e.ssFallback),
    placeholder: e.placeholder,
    el: e.el,
    anchor: e.anchor,
    ctx: e.ctx,
    ce: e.ce
  };
  return f && n && nn(
    a,
    f.clone(a)
  ), a;
}
function qe(e = " ", t = 0) {
  return Be(_s, null, e, t);
}
function Je(e = "", t = !1) {
  return t ? (ge(), $l(Ye, null, e)) : Be(Ye, null, e);
}
function Re(e) {
  return e == null || typeof e == "boolean" ? Be(Ye) : M(e) ? Be(
    he,
    null,
    // #3666, avoid reference pollution when reusing vnode
    e.slice()
  ) : Yi(e) ? Le(e) : Be(_s, null, String(e));
}
function Le(e) {
  return e.el === null && e.patchFlag !== -1 || e.memo ? e : gt(e);
}
function ns(e, t) {
  let s = 0;
  const { shapeFlag: n } = e;
  if (t == null)
    t = null;
  else if (M(t))
    s = 16;
  else if (typeof t == "object")
    if (n & 65) {
      const i = t.default;
      i && (i._c && (i._d = !1), ns(e, i()), i._c && (i._d = !0));
      return;
    } else {
      s = 32;
      const i = t._;
      !i && !Vi(t) ? t._ctx = _e : i === 3 && _e && (_e.slots._ === 1 ? t._ = 1 : (t._ = 2, e.patchFlag |= 1024));
    }
  else if (F(t)) {
    if (n & 65) {
      ns(e, { default: t });
      return;
    }
    t = { default: t, _ctx: _e }, s = 32;
  } else
    t = String(t), n & 64 ? (s = 16, t = [qe(t)]) : s = 8;
  e.children = t, e.shapeFlag |= s;
}
function Kl(...e) {
  const t = {};
  for (let s = 0; s < e.length; s++) {
    const n = e[s];
    for (const i in n)
      if (i === "class")
        t.class !== n.class && (t.class = as([t.class, n.class]));
      else if (i === "style")
        t.style = Gs([t.style, n.style]);
      else if (ls(i)) {
        const r = t[i], o = n[i];
        o && r !== o && !(M(r) && r.includes(o)) ? t[i] = r ? [].concat(r, o) : o : o == null && r == null && // mergeProps({ 'onUpdate:modelValue': undefined }) should not retain
        // the model listener.
        !os(i) && (t[i] = o);
      } else i !== "" && (t[i] = n[i]);
  }
  return t;
}
function Pe(e, t, s, n = null) {
  Ce(e, t, 7, [
    s,
    n
  ]);
}
const Bl = Fi();
let Wl = 0;
function kl(e, t, s) {
  const n = e.type, i = (t ? t.appContext : e.appContext) || Bl, r = {
    uid: Wl++,
    vnode: e,
    type: n,
    parent: t,
    appContext: i,
    root: null,
    // to be immediately set
    next: null,
    subTree: null,
    // will be set synchronously right after creation
    effect: null,
    update: null,
    // will be set synchronously right after creation
    job: null,
    scope: new pr(
      !0
      /* detached */
    ),
    render: null,
    proxy: null,
    exposed: null,
    exposeProxy: null,
    withProxy: null,
    provides: t ? t.provides : Object.create(i.provides),
    ids: t ? t.ids : ["", 0, 0],
    accessCache: null,
    renderCache: [],
    // local resolved assets
    components: null,
    directives: null,
    // resolved props and emits options
    propsOptions: Li(n, i),
    emitsOptions: Di(n, i),
    // emit
    emit: null,
    // to be set immediately
    emitted: null,
    // props default value
    propsDefaults: B,
    // inheritAttrs
    inheritAttrs: n.inheritAttrs,
    // state
    ctx: B,
    data: B,
    props: B,
    attrs: B,
    slots: B,
    refs: B,
    setupState: B,
    setupContext: null,
    // suspense related
    suspense: s,
    suspenseId: s ? s.pendingId : 0,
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
  return r.ctx = { _: r }, r.root = t ? t.root : r, r.emit = xl.bind(null, r), e.ce && e.ce(r), r;
}
let le = null;
const Jl = () => le || _e;
let is, Ks;
{
  const e = us(), t = (s, n) => {
    let i;
    return (i = e[s]) || (i = e[s] = []), i.push(n), (r) => {
      i.length > 1 ? i.forEach((o) => o(r)) : i[0](r);
    };
  };
  is = t(
    "__VUE_INSTANCE_SETTERS__",
    (s) => le = s
  ), Ks = t(
    "__VUE_SSR_SETTERS__",
    (s) => Nt = s
  );
}
const Lt = (e) => {
  const t = le;
  return is(e), e.scope.on(), () => {
    e.scope.off(), is(t);
  };
}, In = () => {
  le && le.scope.off(), is(null);
};
function Xi(e) {
  return e.vnode.shapeFlag & 4;
}
let Nt = !1;
function ql(e, t = !1, s = !1) {
  t && Ks(t);
  const { props: n, children: i } = e.vnode, r = Xi(e);
  Ol(e, n, r, t), Il(e, i, s || t);
  const o = r ? Gl(e, t) : void 0;
  return t && Ks(!1), o;
}
function Gl(e, t) {
  const s = e.type;
  e.accessCache = /* @__PURE__ */ Object.create(null), e.proxy = new Proxy(e.ctx, dl);
  const { setup: n } = s;
  if (n) {
    Ne();
    const i = e.setupContext = n.length > 1 ? zl(e) : null, r = Lt(e), o = $t(
      n,
      e,
      0,
      [
        e.props,
        i
      ]
    ), l = zn(o);
    if (He(), r(), (l || e.sp) && !At(e) && Oi(e), l) {
      if (o.then(In, In), t)
        return o.then((f) => {
          Rn(e, f);
        }).catch((f) => {
          hs(f, e, 0);
        });
      e.asyncDep = o;
    } else
      Rn(e, o);
  } else
    Zi(e);
}
function Rn(e, t, s) {
  F(t) ? e.type.__ssrInlineRender ? e.ssrRender = t : e.render = t : $(t) && (e.setupState = vi(t)), Zi(e);
}
function Zi(e, t, s) {
  const n = e.type;
  e.render || (e.render = n.render || De);
  {
    const i = Lt(e);
    Ne();
    try {
      hl(e);
    } finally {
      He(), i();
    }
  }
}
const Yl = {
  get(e, t) {
    return te(e, "get", ""), e[t];
  }
};
function zl(e) {
  const t = (s) => {
    e.exposed = s || {};
  };
  return {
    attrs: new Proxy(e.attrs, Yl),
    slots: e.slots,
    emit: e.emit,
    expose: t
  };
}
function ms(e) {
  return e.exposed ? e.exposeProxy || (e.exposeProxy = new Proxy(vi(Dr(e.exposed)), {
    get(t, s) {
      if (s in t)
        return t[s];
      if (s in Pt)
        return Pt[s](e);
    },
    has(t, s) {
      return s in t || s in Pt;
    }
  })) : e.proxy;
}
function Xl(e) {
  return F(e) && "__vccOpts" in e;
}
const Zl = (e, t) => /* @__PURE__ */ $r(e, t, Nt), Ql = "3.5.39";
/**
* @vue/runtime-dom v3.5.39
* (c) 2018-present Yuxi (Evan) You and Vue contributors
* @license MIT
**/
let Bs;
const Fn = typeof window < "u" && window.trustedTypes;
if (Fn)
  try {
    Bs = /* @__PURE__ */ Fn.createPolicy("vue", {
      createHTML: (e) => e
    });
  } catch {
  }
const Qi = Bs ? (e) => Bs.createHTML(e) : (e) => e, eo = "http://www.w3.org/2000/svg", to = "http://www.w3.org/1998/Math/MathML", $e = typeof document < "u" ? document : null, Dn = $e && /* @__PURE__ */ $e.createElement("template"), so = {
  insert: (e, t, s) => {
    t.insertBefore(e, s || null);
  },
  remove: (e) => {
    const t = e.parentNode;
    t && t.removeChild(e);
  },
  createElement: (e, t, s, n) => {
    const i = t === "svg" ? $e.createElementNS(eo, e) : t === "mathml" ? $e.createElementNS(to, e) : s ? $e.createElement(e, { is: s }) : $e.createElement(e);
    return e === "select" && n && n.multiple != null && i.setAttribute("multiple", n.multiple), i;
  },
  createText: (e) => $e.createTextNode(e),
  createComment: (e) => $e.createComment(e),
  setText: (e, t) => {
    e.nodeValue = t;
  },
  setElementText: (e, t) => {
    e.textContent = t;
  },
  parentNode: (e) => e.parentNode,
  nextSibling: (e) => e.nextSibling,
  querySelector: (e) => $e.querySelector(e),
  setScopeId(e, t) {
    e.setAttribute(t, "");
  },
  // __UNSAFE__
  // Reason: innerHTML.
  // Static content here can only come from compiled templates.
  // As long as the user only uses trusted templates, this is safe.
  insertStaticContent(e, t, s, n, i, r) {
    const o = s ? s.previousSibling : t.lastChild;
    if (i && (i === r || i.nextSibling))
      for (; t.insertBefore(i.cloneNode(!0), s), !(i === r || !(i = i.nextSibling)); )
        ;
    else {
      Dn.innerHTML = Qi(
        n === "svg" ? `<svg>${e}</svg>` : n === "mathml" ? `<math>${e}</math>` : e
      );
      const l = Dn.content;
      if (n === "svg" || n === "mathml") {
        const f = l.firstChild;
        for (; f.firstChild; )
          l.appendChild(f.firstChild);
        l.removeChild(f);
      }
      t.insertBefore(l, s);
    }
    return [
      // first
      o ? o.nextSibling : t.firstChild,
      // last
      s ? s.previousSibling : t.lastChild
    ];
  }
}, no = /* @__PURE__ */ Symbol("_vtc");
function io(e, t, s) {
  const n = e[no];
  n && (t = (t ? [t, ...n] : [...n]).join(" ")), t == null ? e.removeAttribute("class") : s ? e.setAttribute("class", t) : e.className = t;
}
const jn = /* @__PURE__ */ Symbol("_vod"), ro = /* @__PURE__ */ Symbol("_vsh"), lo = /* @__PURE__ */ Symbol(""), oo = /(?:^|;)\s*display\s*:/;
function co(e, t, s) {
  const n = e.style, i = z(s);
  let r = !1;
  if (s && !i) {
    if (t)
      if (z(t))
        for (const o of t.split(";")) {
          const l = o.slice(0, o.indexOf(":")).trim();
          s[l] == null && wt(n, l, "");
        }
      else
        for (const o in t)
          s[o] == null && wt(n, o, "");
    for (const o in s) {
      o === "display" && (r = !0);
      const l = s[o];
      l != null ? uo(
        e,
        o,
        !z(t) && t ? t[o] : void 0,
        l
      ) || wt(n, o, l) : wt(n, o, "");
    }
  } else if (i) {
    if (t !== s) {
      const o = n[lo];
      o && (s += ";" + o), n.cssText = s, r = oo.test(s);
    }
  } else t && e.removeAttribute("style");
  jn in e && (e[jn] = r ? n.display : "", e[ro] && (n.display = "none"));
}
const Nn = /\s*!important$/;
function wt(e, t, s) {
  if (M(s))
    s.forEach((n) => wt(e, t, n));
  else if (s == null && (s = ""), t.startsWith("--"))
    e.setProperty(t, s);
  else {
    const n = fo(e, t);
    Nn.test(s) ? e.setProperty(
      lt(n),
      s.replace(Nn, ""),
      "important"
    ) : e[n] = s;
  }
}
const Hn = ["Webkit", "Moz", "ms"], Is = {};
function fo(e, t) {
  const s = Is[t];
  if (s)
    return s;
  let n = xe(t);
  if (n !== "filter" && n in e)
    return Is[t] = n;
  n = Qn(n);
  for (let i = 0; i < Hn.length; i++) {
    const r = Hn[i] + n;
    if (r in e)
      return Is[t] = r;
  }
  return t;
}
function uo(e, t, s, n) {
  return e.tagName === "TEXTAREA" && (t === "width" || t === "height") && z(n) && s === n;
}
const Vn = "http://www.w3.org/1999/xlink";
function $n(e, t, s, n, i, r = dr(t)) {
  n && t.startsWith("xlink:") ? s == null ? e.removeAttributeNS(Vn, t.slice(6, t.length)) : e.setAttributeNS(Vn, t, s) : s == null || r && !ti(s) ? e.removeAttribute(t) : e.setAttribute(
    t,
    r ? "" : je(s) ? String(s) : s
  );
}
function Ln(e, t, s, n, i) {
  if (t === "innerHTML" || t === "textContent") {
    s != null && (e[t] = t === "innerHTML" ? Qi(s) : s);
    return;
  }
  const r = e.tagName;
  if (t === "value" && r !== "PROGRESS" && // custom elements may use _value internally
  !r.includes("-")) {
    const l = r === "OPTION" ? e.getAttribute("value") || "" : e.value, f = s == null ? (
      // #11647: value should be set as empty string for null and undefined,
      // but <input type="checkbox"> should be set as 'on'.
      e.type === "checkbox" ? "on" : ""
    ) : String(s);
    (l !== f || !("_value" in e)) && (e.value = f), s == null && e.removeAttribute(t), e._value = s;
    return;
  }
  let o = !1;
  if (s === "" || s == null) {
    const l = typeof e[t];
    l === "boolean" ? s = ti(s) : s == null && l === "string" ? (s = "", o = !0) : l === "number" && (s = 0, o = !0);
  }
  try {
    e[t] = s;
  } catch {
  }
  o && e.removeAttribute(i || t);
}
function nt(e, t, s, n) {
  e.addEventListener(t, s, n);
}
function ao(e, t, s, n) {
  e.removeEventListener(t, s, n);
}
const Un = /* @__PURE__ */ Symbol("_vei");
function ho(e, t, s, n, i = null) {
  const r = e[Un] || (e[Un] = {}), o = r[t];
  if (n && o)
    o.value = n;
  else {
    const [l, f] = _o(t);
    if (n) {
      const d = r[t] = vo(
        n,
        i
      );
      nt(e, l, d, f);
    } else o && (ao(e, l, o, f), r[t] = void 0);
  }
}
const po = /(Once|Passive|Capture)$/, go = /^on:?(?:Once|Passive|Capture)$/;
function _o(e) {
  let t, s;
  for (; (s = e.match(po)) && !go.test(e); )
    t || (t = {}), e = e.slice(0, e.length - s[1].length), t[s[1].toLowerCase()] = !0;
  return [e[2] === ":" ? e.slice(3) : lt(e.slice(2)), t];
}
let Rs = 0;
const mo = /* @__PURE__ */ Promise.resolve(), bo = () => Rs || (mo.then(() => Rs = 0), Rs = Date.now());
function vo(e, t) {
  const s = (n) => {
    if (!n._vts)
      n._vts = Date.now();
    else if (n._vts <= s.attached)
      return;
    const i = s.value;
    if (M(i)) {
      const r = n.stopImmediatePropagation;
      n.stopImmediatePropagation = () => {
        r.call(n), n._stopped = !0;
      };
      const o = i.slice(), l = [n];
      for (let f = 0; f < o.length && !n._stopped; f++) {
        const d = o[f];
        d && Ce(
          d,
          t,
          5,
          l
        );
      }
    } else
      Ce(
        i,
        t,
        5,
        [n]
      );
  };
  return s.value = e, s.attached = bo(), s;
}
const Kn = (e) => e.charCodeAt(0) === 111 && e.charCodeAt(1) === 110 && // lowercase letter
e.charCodeAt(2) > 96 && e.charCodeAt(2) < 123, yo = (e, t, s, n, i, r) => {
  const o = i === "svg";
  t === "class" ? io(e, n, o) : t === "style" ? co(e, s, n) : ls(t) ? os(t) || ho(e, t, s, n, r) : (t[0] === "." ? (t = t.slice(1), !0) : t[0] === "^" ? (t = t.slice(1), !1) : xo(e, t, n, o)) ? (Ln(e, t, n), !e.tagName.includes("-") && (t === "value" || t === "checked" || t === "selected") && $n(e, t, n, o, r, t !== "value")) : /* #11081 force set props for possible async custom element */ e._isVueCE && // #12408 check if it's declared prop or it's async custom element
  (So(e, t) || // @ts-expect-error _def is private
  e._def.__asyncLoader && (/[A-Z]/.test(t) || !z(n))) ? Ln(e, xe(t), n, r, t) : (t === "true-value" ? e._trueValue = n : t === "false-value" && (e._falseValue = n), $n(e, t, n, o));
};
function xo(e, t, s, n) {
  if (n)
    return !!(t === "innerHTML" || t === "textContent" || t in e && Kn(t) && F(s));
  if (t === "spellcheck" || t === "draggable" || t === "translate" || t === "autocorrect" || t === "sandbox" && e.tagName === "IFRAME" || t === "form" || t === "list" && e.tagName === "INPUT" || t === "type" && e.tagName === "TEXTAREA")
    return !1;
  if (t === "width" || t === "height") {
    const i = e.tagName;
    if (i === "IMG" || i === "VIDEO" || i === "CANVAS" || i === "SOURCE")
      return !1;
  }
  return Kn(t) && z(s) ? !1 : t in e;
}
function So(e, t) {
  const s = (
    // @ts-expect-error _def is private
    e._def.props
  );
  if (!s)
    return !1;
  const n = xe(t);
  return Array.isArray(s) ? s.some((i) => xe(i) === n) : Object.keys(s).some((i) => xe(i) === n);
}
const rs = (e) => {
  const t = e.props["onUpdate:modelValue"] || !1;
  return M(t) ? (s) => Yt(t, s) : t;
};
function wo(e) {
  e.target.composing = !0;
}
function Bn(e) {
  const t = e.target;
  t.composing && (t.composing = !1, t.dispatchEvent(new Event("input")));
}
const ht = /* @__PURE__ */ Symbol("_assign");
function Wn(e, t, s) {
  return t && (e = e.trim()), s && (e = qs(e)), e;
}
const kn = {
  created(e, { modifiers: { lazy: t, trim: s, number: n } }, i) {
    e[ht] = rs(i);
    const r = n || i.props && i.props.type === "number";
    nt(e, t ? "change" : "input", (o) => {
      o.target.composing || e[ht](Wn(e.value, s, r));
    }), (s || r) && nt(e, "change", () => {
      e.value = Wn(e.value, s, r);
    }), t || (nt(e, "compositionstart", wo), nt(e, "compositionend", Bn), nt(e, "change", Bn));
  },
  // set value on mounted so it's after min/max for type="range"
  mounted(e, { value: t }) {
    e.value = t ?? "";
  },
  beforeUpdate(e, { value: t, oldValue: s, modifiers: { lazy: n, trim: i, number: r } }, o) {
    if (e[ht] = rs(o), e.composing) return;
    const l = (r || e.type === "number") && !/^0\d/.test(e.value) ? qs(e.value) : e.value, f = t ?? "";
    if (l === f)
      return;
    const d = e.getRootNode();
    (d instanceof Document || d instanceof ShadowRoot) && d.activeElement === e && e.type !== "range" && (n && t === s || i && e.value.trim() === f) || (e.value = f);
  }
}, Jn = {
  // #4096 array checkboxes need to be deep traversed
  deep: !0,
  created(e, t, s) {
    e[ht] = rs(s), nt(e, "change", () => {
      const n = e._modelValue, i = Co(e), r = e.checked, o = e[ht];
      if (M(n)) {
        const l = si(n, i), f = l !== -1;
        if (r && !f)
          o(n.concat(i));
        else if (!r && f) {
          const d = [...n];
          d.splice(l, 1), o(d);
        }
      } else if (cs(n)) {
        const l = new Set(n);
        r ? l.add(i) : l.delete(i), o(l);
      } else
        o(er(e, r));
    });
  },
  // set initial checked on mount to wait for true-value/false-value
  mounted: qn,
  beforeUpdate(e, t, s) {
    e[ht] = rs(s), qn(e, t, s);
  }
};
function qn(e, { value: t, oldValue: s }, n) {
  e._modelValue = t;
  let i;
  if (M(t))
    i = si(t, n.props.value) > -1;
  else if (cs(t))
    i = t.has(n.props.value);
  else {
    if (t === s) return;
    i = Vt(t, er(e, !0));
  }
  e.checked !== i && (e.checked = i);
}
function Co(e) {
  return "_value" in e ? e._value : e.value;
}
function er(e, t) {
  const s = t ? "_trueValue" : "_falseValue";
  return s in e ? e[s] : t;
}
const To = /* @__PURE__ */ ee({ patchProp: yo }, so);
let Gn;
function Eo() {
  return Gn || (Gn = Fl(To));
}
const Oo = ((...e) => {
  const t = Eo().createApp(...e), { mount: s } = t;
  return t.mount = (n) => {
    const i = Po(n);
    if (!i) return;
    const r = t._component;
    !F(r) && !r.render && !r.template && (r.template = i.innerHTML), i.nodeType === 1 && (i.textContent = "");
    const o = s(i, !1, Ao(i));
    return i instanceof Element && (i.removeAttribute("v-cloak"), i.setAttribute("data-v-app", "")), o;
  }, t;
});
function Ao(e) {
  if (e instanceof SVGElement)
    return "svg";
  if (typeof MathMLElement == "function" && e instanceof MathMLElement)
    return "mathml";
}
function Po(e) {
  return z(e) ? document.querySelector(e) : e;
}
let st;
function Mo(e) {
  st = e;
}
const Io = {
  "Component folder": "Папка компонента",
  "Not installed": "Не установлено",
  Installed: "Установлено",
  Verified: "Хеш проверен",
  "Not verified": "Хеш не проверен",
  "Experimental version": "Экспериментальная версия",
  Install: "Установить",
  "Install latest (experimental)": "Установить latest (экспериментально)",
  Stream: "Видеопоток",
  "Maximum size (0 = native)": "Максимальный размер (0 = родной)",
  "Maximum FPS": "Максимальная частота кадров",
  "Bit rate": "Битрейт",
  "Settle time (ms)": "Время стабильности (мс)",
  "Settle timeout (ms)": "Ожидание стабильности (мс)",
  "Keep screen awake": "Не гасить экран",
  "Screenshot after action": "Снимок после действия",
  "Idle disconnect (minutes)": "Отключение по простою (минуты)",
  "ADB server port (0 = default)": "Порт сервера ADB (0 = стандартный)",
  Refresh: "Обновить",
  downloading: "скачивание",
  verifying: "проверка хеша",
  extracting: "распаковка",
  probing: "проверка файлов",
  done: "готово",
  failed: "ошибка"
};
function de(e) {
  const t = st == null ? void 0 : st(e);
  return t && t !== e ? t : document.documentElement.lang.startsWith("ru") || (st == null ? void 0 : st("Settings")) === "Настройки" ? Io[e] ?? e : e;
}
const Ro = { class: "android-settings" }, Fo = { class: "and-toolbar" }, Do = { class: "muted" }, jo = ["disabled"], No = { class: "and-card-head" }, Ho = { key: 1 }, Vo = { class: "and-row and-row-wide" }, $o = { class: "and-label" }, Lo = ["onUpdate:modelValue", "placeholder", "disabled"], Uo = {
  key: 0,
  class: "and-folder"
}, Ko = {
  key: 1,
  class: "and-err",
  role: "alert"
}, Bo = { class: "actions" }, Wo = ["disabled", "onClick"], ko = ["disabled", "onClick"], Jo = {
  key: 2,
  class: "and-job",
  "aria-live": "polite"
}, qo = {
  key: 0,
  class: "and-err",
  role: "alert"
}, Go = { class: "and-card" }, Yo = { class: "and-card-head" }, zo = { class: "and-label" }, Xo = ["onUpdate:modelValue", "min", "max"], Zo = { class: "and-checks" }, Qo = { class: "and-check" }, ec = { class: "and-check" }, tc = /* @__PURE__ */ Qr({
  __name: "SettingsPanel",
  props: {
    api: {}
  },
  setup(e, { expose: t }) {
    const s = e, n = ["adb", "scrcpy"], i = /* @__PURE__ */ Ft({ adb_path: "", scrcpy_path: "", adb_server_port: 0, max_size: 1280, max_fps: 30, video_bit_rate: 8e6, stay_awake: !0, screenshot_after_action: !0, settle_ms: 300, settle_timeout_ms: 3e3, idle_disconnect_minutes: 15 }), r = /* @__PURE__ */ Ts("");
    try {
      Object.assign(i, JSON.parse(s.api.getJson() || "{}"));
    } catch (O) {
      r.value = String(O);
    }
    const o = [
      { key: "max_size", label: "Maximum size (0 = native)", min: 0, max: 4096 },
      { key: "max_fps", label: "Maximum FPS", min: 1, max: 120 },
      { key: "video_bit_rate", label: "Bit rate", min: 5e5, max: 1e8 },
      { key: "settle_ms", label: "Settle time (ms)", min: 0, max: 5e3 },
      { key: "settle_timeout_ms", label: "Settle timeout (ms)", min: 0, max: 3e4 },
      { key: "idle_disconnect_minutes", label: "Idle disconnect (minutes)", min: 1, max: 1440 },
      { key: "adb_server_port", label: "ADB server port (0 = default)", min: 0, max: 65535 }
    ], l = /* @__PURE__ */ Ts(), f = /* @__PURE__ */ Ts(!1), d = /* @__PURE__ */ Ft({ adb: !1, scrcpy: !1 });
    let a, p = !1;
    const C = (O) => (O / 1048576).toFixed(1);
    function T(O) {
      var g, L;
      const R = (L = (g = l.value) == null ? void 0 : g[O].job) == null ? void 0 : L.stage;
      return d[O] || !!R && R !== "done" && R !== "failed";
    }
    async function j(O, R = {}) {
      const g = await s.api.invoke("plugin.action", { pluginId: "android", action: O, valueJson: JSON.stringify({ ...i, ...R }) });
      if (!g.ok || !g.resultJson) throw new Error(g.error || "Android action failed");
      return JSON.parse(g.resultJson);
    }
    async function P() {
      if (!(f.value || p)) {
        clearTimeout(a), f.value = !0;
        try {
          l.value = await j("runtimeStatus"), r.value = "";
        } catch (O) {
          r.value = O instanceof Error ? O.message : String(O);
        } finally {
          f.value = !1, !p && n.some(T) && (a = setTimeout(P, 1e3));
        }
      }
    }
    async function G(O, R) {
      d[O] = !0;
      try {
        const g = await j("install", { component: O, channel: R });
        l.value && (l.value[O].job = g), r.value = "";
      } catch (g) {
        r.value = g instanceof Error ? g.message : String(g);
      } finally {
        d[O] = !1, p || (a = setTimeout(P, 1e3));
      }
    }
    function W() {
      return JSON.stringify(i);
    }
    return t({ toJson: W }), Mi(P), rn(() => {
      p = !0, clearTimeout(a);
    }), (O, R) => (ge(), ye("div", Ro, [
      K("div", Fo, [
        K("span", Do, q(oe(de)("Runtime components and video stream configuration.")), 1),
        K("button", {
          type: "button",
          class: "and-btn",
          onClick: P,
          disabled: f.value
        }, "↻ " + q(oe(de)("Refresh")), 9, jo)
      ]),
      (ge(), ye(he, null, xn(n, (g) => {
        var L, fe, ue, be, ze;
        return K("section", {
          key: g,
          class: "and-card"
        }, [
          K("div", No, [
            K("h3", null, q(g === "adb" ? "ADB" : "scrcpy"), 1),
            l.value ? (ge(), ye("span", {
              key: 0,
              class: as(["and-badge", { ok: l.value[g].installed }])
            }, [
              qe(q(oe(de)(l.value[g].installed ? "Installed" : "Not installed")) + " ", 1),
              l.value[g].installed ? (ge(), ye(he, { key: 0 }, [
                qe(" · " + q(l.value[g].version) + " · " + q(l.value[g].channel) + " · " + q(oe(de)(l.value[g].verified ? "Verified" : "Not verified")), 1)
              ], 64)) : Je("", !0),
              l.value[g].experimental ? (ge(), ye("span", Ho, " · " + q(oe(de)("Experimental version")), 1)) : Je("", !0)
            ], 2)) : Je("", !0)
          ]),
          K("label", Vo, [
            K("span", $o, q(oe(de)("Component folder")), 1),
            Gt(K("input", {
              "onUpdate:modelValue": (ve) => i[g + "_path"] = ve,
              placeholder: (L = l.value) == null ? void 0 : L[g].defaultFolder,
              disabled: T(g),
              onChange: P,
              spellcheck: "false"
            }, null, 40, Lo), [
              [kn, i[g + "_path"]]
            ])
          ]),
          (fe = l.value) != null && fe[g].folder ? (ge(), ye("div", Uo, q(l.value[g].folder), 1)) : Je("", !0),
          (ue = l.value) != null && ue[g].error ? (ge(), ye("p", Ko, q(l.value[g].error), 1)) : Je("", !0),
          K("div", Bo, [
            K("button", {
              type: "button",
              class: "and-btn",
              disabled: !l.value || T(g) || !!l.value[g].error,
              onClick: (ve) => G(g, "pinned")
            }, q(oe(de)("Install")) + " " + q((be = l.value) == null ? void 0 : be.pinned[g]), 9, Wo),
            K("button", {
              type: "button",
              class: "and-btn",
              disabled: !l.value || T(g) || !!l.value[g].error,
              onClick: (ve) => G(g, "latest")
            }, q(oe(de)("Install latest (experimental)")), 9, ko)
          ]),
          (ze = l.value) != null && ze[g].job ? (ge(), ye("p", Jo, [
            qe(q(oe(de)(l.value[g].job.stage)) + " · " + q(C(l.value[g].job.bytesDone)) + " MB ", 1),
            l.value[g].job.bytesTotal ? (ge(), ye(he, { key: 0 }, [
              qe(" / " + q(C(l.value[g].job.bytesTotal)) + " MB", 1)
            ], 64)) : Je("", !0),
            qe(" " + q(l.value[g].job.error), 1)
          ])) : Je("", !0)
        ]);
      }), 64)),
      r.value ? (ge(), ye("p", qo, q(r.value), 1)) : Je("", !0),
      K("section", Go, [
        K("div", Yo, [
          K("h3", null, q(oe(de)("Stream")), 1)
        ]),
        (ge(), ye(he, null, xn(o, (g) => K("label", {
          key: g.key,
          class: "and-row"
        }, [
          K("span", zo, q(oe(de)(g.label)), 1),
          Gt(K("input", {
            type: "number",
            "onUpdate:modelValue": (L) => i[g.key] = L,
            min: g.min,
            max: g.max
          }, null, 8, Xo), [
            [
              kn,
              i[g.key],
              void 0,
              { number: !0 }
            ]
          ])
        ])), 64)),
        K("div", Zo, [
          K("label", Qo, [
            Gt(K("input", {
              type: "checkbox",
              "onUpdate:modelValue": R[0] || (R[0] = (g) => i.stay_awake = g)
            }, null, 512), [
              [Jn, i.stay_awake]
            ]),
            R[2] || (R[2] = qe()),
            K("span", null, q(oe(de)("Keep screen awake")), 1)
          ]),
          K("label", ec, [
            Gt(K("input", {
              type: "checkbox",
              "onUpdate:modelValue": R[1] || (R[1] = (g) => i.screenshot_after_action = g)
            }, null, 512), [
              [Jn, i.screenshot_after_action]
            ]),
            R[3] || (R[3] = qe()),
            K("span", null, q(oe(de)("Screenshot after action")), 1)
          ])
        ])
      ])
    ]));
  }
}), sc = (e, t) => {
  const s = e.__vccOpts || e;
  for (const [n, i] of t)
    s[n] = i;
  return s;
}, nc = /* @__PURE__ */ sc(tc, [["__scopeId", "data-v-0819029f"]]);
function rc(e, t) {
  var i;
  Mo((i = t.t) == null ? void 0 : i.bind(t));
  const s = Oo(nc, { api: t }), n = s.mount(e);
  return { save: () => n.toJson(), destroy: () => s.unmount() };
}
export {
  rc as mount
};
