'use client';

import { useCallback, useEffect, useState } from 'react';
import './admin.css';

const API='/api/backend';
const money = n => new Intl.NumberFormat('fa-IR').format(Number(n || 0)) + ' تومان';
const date = d => new Intl.DateTimeFormat('fa-IR', { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(d));
const statusText = { PendingReview:'در انتظار بررسی', Processing:'در حال پردازش', ReadyForDispatch:'آماده ارسال', Shipped:'ارسال‌شده', Completed:'تکمیل‌شده', Cancelled:'لغوشده', Submitted:'در انتظار بررسی', Approved:'تأییدشده', Rejected:'ردشده' };

export default function AdminPage() {
  const [token, setToken] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [section, setSection] = useState('overview');
  const [dashboard, setDashboard] = useState(null);
  const [products, setProducts] = useState([]);
  const [orders, setOrders] = useState([]);
  const [prescriptions, setPrescriptions] = useState([]);
  const [coupons, setCoupons] = useState([]);
  const [warehouses, setWarehouses] = useState([]);
  const [suppliers, setSuppliers] = useState([]);
  const [batches, setBatches] = useState([]);
  const [movements, setMovements] = useState([]);
  const [purchaseOrders, setPurchaseOrders] = useState([]);
  const [alerts, setAlerts] = useState({lowStock:[],expiring:[]});
  const [report, setReport] = useState(null);
  const [financeSummary, setFinanceSummary] = useState(null);
  const [financeAccounts, setFinanceAccounts] = useState([]);
  const [financeEntries, setFinanceEntries] = useState([]);
  const [expenseForm, setExpenseForm] = useState({amount:'',paymentAccountId:'',description:''});
  const [accountForm, setAccountForm] = useState({code:'',name:'',accountType:'Asset'});
  const [settlementForm, setSettlementForm] = useState({type:'SupplierPayment',amount:'',paymentAccountId:'',description:'',reference:''});
  const [warehouseForm, setWarehouseForm] = useState({name:'',code:'',address:''});
  const [supplierForm, setSupplierForm] = useState({name:'',contactName:'',phone:'',email:'',address:'',taxNumber:''});
  const [purchaseForm, setPurchaseForm] = useState({supplierId:'',warehouseId:'',productId:'',quantity:1,unitCost:0,batchNumber:'',expiryDate:''});
  const [couponForm, setCouponForm] = useState({code:'',discountType:'Percent',discountValue:10,maximumDiscount:'',minimumOrderAmount:0,usageLimit:''});
  const [search, setSearch] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);

  const request = useCallback(async (path, options = {}) => {
    const response = await fetch(`${API}${path}`, {
      ...options,
      headers: { ...(options.body ? { 'Content-Type': 'application/json' } : {}),  ...(options.headers || {}) }
    });
    if (!response.ok) {
      const data = await response.json().catch(() => ({}));
      throw new Error(data.message || data.title || `خطا (${response.status})`);
    }
    return response.status === 204 ? null : response.json();
  }, [token]);

  const load = useCallback(async () => {
    if (!token) return;
    setBusy(true);
    try {
      if (section === 'overview') setDashboard(await request('/api/admin/dashboard'));
      if (section === 'products') setProducts(await request(`/api/admin/products?search=${encodeURIComponent(search)}`));
      if (section === 'orders') setOrders(await request('/api/admin/orders'));
      if (section === 'prescriptions') setPrescriptions(await request('/api/admin/prescriptions'));
      if (section === 'coupons') setCoupons(await request('/api/admin/coupons'));
      if (section === 'finance') { const [summary, accounts, entries] = await Promise.all([request('/api/admin/finance/summary'), request('/api/admin/finance/accounts'), request('/api/admin/finance/entries')]); setFinanceSummary(summary); setFinanceAccounts(accounts); setFinanceEntries(entries); }
      if (['warehouses','suppliers','batches','purchases','alerts','reports','movements'].includes(section)) {
        if (section === 'warehouses') setWarehouses(await request('/api/admin/inventory/warehouses'));
        if (section === 'suppliers') setSuppliers(await request('/api/admin/inventory/suppliers'));
        if (section === 'batches') setBatches(await request('/api/admin/inventory/batches'));
        if (section === 'purchases') { const [s,w,p,o] = await Promise.all([request('/api/admin/inventory/suppliers'),request('/api/admin/inventory/warehouses'),request('/api/admin/products'),request('/api/admin/inventory/purchase-orders')]); setSuppliers(s);setWarehouses(w);setProducts(p);setPurchaseOrders(o); }
        if (section === 'alerts') setAlerts(await request('/api/admin/inventory/alerts'));
        if (section === 'reports') setReport(await request('/api/admin/inventory/reports/summary'));
        if (section === 'movements') setMovements(await request('/api/admin/inventory/movements'));
      }
      setNotice('');
    } catch (e) { setNotice(e.message); }
    finally { setBusy(false); }
  }, [token, section, search, request]);

  useEffect(() => { fetch('/api/session').then(r=>r.json()).then(d=>{if(d.authenticated && d.roles?.some(x=>['Admin','Pharmacist'].includes(x)))setToken('authenticated');}); }, []);
  useEffect(() => { if (token) load(); }, [token, section, load]);

  async function login(e) {
    e.preventDefault(); setBusy(true); setNotice('');
    try {
      const r = await fetch('/api/session', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({ endpoint:'login', data:{ email, password } }) });
      const data = await r.json();
      if (!r.ok) throw new Error(data.message || 'ورود ناموفق بود.');
      if (!data.roles?.some(x => ['Admin','Pharmacist'].includes(x))) { await fetch('/api/session',{method:'DELETE'}); throw new Error('این حساب دسترسی مدیریت یا داروساز ندارد.'); }
      setToken('authenticated');
    } catch (e) { setNotice(e.message); }
    finally { setBusy(false); }
  }

  async function updateStock(id, value) {
    try { await request(`/api/admin/products/${id}/inventory`, { method:'PUT', body:JSON.stringify({ stockQuantity:Number(value) }) }); setNotice('موجودی به‌روزرسانی شد.'); await load(); }
    catch (e) { setNotice(e.message); }
  }
  async function updateOrder(id, status) {
    try { await request(`/api/admin/orders/${id}/status`, { method:'PATCH', body:JSON.stringify({ status }) }); setNotice('وضعیت سفارش تغییر کرد.'); await load(); }
    catch (e) { setNotice(e.message); }
  }
  async function review(id, status) {
    const note = window.prompt('یادداشت داروساز (اختیاری):') || '';
    try { await request(`/api/admin/prescriptions/${id}/review`, { method:'PATCH', body:JSON.stringify({ status, note }) }); setNotice('نتیجه بررسی ثبت شد.'); await load(); }
    catch (e) { setNotice(e.message); }
  }

  async function createWarehouse(e) { e.preventDefault(); try { await request('/api/admin/inventory/warehouses',{method:'POST',body:JSON.stringify(warehouseForm)}); setWarehouseForm({name:'',code:'',address:''}); setNotice('انبار جدید ثبت شد.'); await load(); } catch(e) { setNotice(e.message); } }
  async function createSupplier(e) { e.preventDefault(); try { await request('/api/admin/inventory/suppliers',{method:'POST',body:JSON.stringify(supplierForm)}); setSupplierForm({name:'',contactName:'',phone:'',email:'',address:'',taxNumber:''}); setNotice('تأمین‌کننده ثبت شد.'); await load(); } catch(e) { setNotice(e.message); } }
  async function createPurchase(e) { e.preventDefault(); try { await request('/api/admin/inventory/purchase-orders',{method:'POST',body:JSON.stringify({supplierId:Number(purchaseForm.supplierId),warehouseId:Number(purchaseForm.warehouseId),items:[{productId:Number(purchaseForm.productId),quantity:Number(purchaseForm.quantity),unitCost:Number(purchaseForm.unitCost),batchNumber:purchaseForm.batchNumber,expiryDate:purchaseForm.expiryDate||null}]})}); setNotice('پیش‌نویس سفارش خرید ایجاد شد.'); await load(); } catch(e) { setNotice(e.message); } }
  async function receivePurchase(id) { try { await request(`/api/admin/inventory/purchase-orders/${id}/receive`,{method:'POST'}); setNotice('دریافت کالا ثبت و موجودی به‌روزرسانی شد.'); await load(); } catch(e) { setNotice(e.message); } }

  async function createExpense(e) { e.preventDefault(); try { await request('/api/admin/finance/expenses',{method:'POST',body:JSON.stringify({amount:Number(expenseForm.amount),paymentAccountId:Number(expenseForm.paymentAccountId),description:expenseForm.description})}); setExpenseForm({amount:'',paymentAccountId:'',description:''}); setNotice('هزینه و سند حسابداری آن ثبت شد.'); await load(); } catch(e) { setNotice(e.message); } }
  async function createFinanceAccount(e) { e.preventDefault(); try { await request('/api/admin/finance/accounts',{method:'POST',body:JSON.stringify(accountForm)}); setAccountForm({code:'',name:'',accountType:'Asset'}); setNotice('حساب جدید ایجاد شد.'); await load(); } catch(e) { setNotice(e.message); } }
  async function createSettlement(e) { e.preventDefault(); try { await request('/api/admin/finance/settlements',{method:'POST',body:JSON.stringify({...settlementForm,amount:Number(settlementForm.amount),paymentAccountId:Number(settlementForm.paymentAccountId),reference:settlementForm.reference||null})}); setSettlementForm({...settlementForm,amount:'',description:'',reference:''}); setNotice('تسویه ثبت و سند حسابداری ایجاد شد.'); await load(); } catch(e) { setNotice(e.message); } }

  async function createCoupon(e) {
    e.preventDefault();
    try {
      await request('/api/admin/coupons', { method:'POST', body:JSON.stringify({
        ...couponForm, discountValue:Number(couponForm.discountValue), minimumOrderAmount:Number(couponForm.minimumOrderAmount),
        maximumDiscount:couponForm.maximumDiscount===''?null:Number(couponForm.maximumDiscount),
        usageLimit:couponForm.usageLimit===''?null:Number(couponForm.usageLimit), startsAtUtc:null, expiresAtUtc:null
      })});
      setCouponForm({code:'',discountType:'Percent',discountValue:10,maximumDiscount:'',minimumOrderAmount:0,usageLimit:''});
      setNotice('کد تخفیف ایجاد شد.'); await load();
    } catch(e) { setNotice(e.message); }
  }

  async function downloadPrescription(id, name) {
    try {
      const response = await fetch(`${API}/api/admin/prescriptions/${id}/file`, { headers:{  } });
      if (!response.ok) throw new Error('دریافت فایل انجام نشد.');
      const blob = await response.blob(); const url = URL.createObjectURL(blob);
      const a = document.createElement('a'); a.href=url; a.download=name; a.click(); URL.revokeObjectURL(url);
    } catch (e) { setNotice(e.message); }
  }

  const nav = [['overview','نمای کلی','▦'],['products','موجودی محصولات','▤'],['warehouses','انبارها','▥'],['suppliers','تأمین‌کنندگان','♙'],['purchases','خرید و دریافت کالا','⇩'],['batches','سری ساخت و انقضا','◷'],['alerts','هشدارهای انبار','!'],['movements','گردش موجودی','↕'],['reports','گزارش‌های انبار','▧'],['finance','مالی و حسابداری','＄'],['orders','سفارش‌ها','▣'],['prescriptions','نسخه‌ها','✚'],['coupons','کدهای تخفیف','%']];
  if (!token) return <main className="admin-login"><form onSubmit={login} className="login-card"><div className="admin-logo">✚</div><span className="admin-kicker">ASHKAN PHARMACY</span><h1>ورود به مدیریت</h1><p>برای دسترسی به پنل، با حساب مدیر یا داروساز وارد شوید.</p><label>ایمیل<input type="email" required value={email} onChange={e=>setEmail(e.target.value)} placeholder="admin@example.com" /></label><label>گذرواژه<input type="password" required value={password} onChange={e=>setPassword(e.target.value)} placeholder="گذرواژه حساب کاربری" /></label>{notice && <div className="admin-alert">{notice}</div>}<button disabled={busy}>{busy?'در حال ورود…':'ورود امن به پنل'}</button><a href="/">بازگشت به فروشگاه</a></form></main>;

  return <main className="admin-shell" dir="rtl">
    <aside className="admin-sidebar"><a href="/" className="admin-brand"><span>✚</span><b>Ashkan <small>PHARMACY</small></b></a><div className="side-caption">مدیریت فروشگاه</div>{nav.map(([key,label,icon])=><button key={key} className={section===key?'active':''} onClick={()=>setSection(key)}><i>{icon}</i>{label}</button>)}<a className="admin-nav-link" href="/admin/operations">مالیات، حقوق و تطبیق بانکی ↗</a><a className="admin-nav-link" href="/admin/phase8">کنترل FIFO و مرجوعی ↗</a><div className="sidebar-bottom"><a href="/">مشاهده فروشگاه ↗</a><button onClick={()=>{fetch('/api/session',{method:'DELETE'});setToken('');}}>خروج از حساب</button></div></aside>
    <section className="admin-content"><header className="admin-top"><div><span className="admin-kicker">ASHKAN PHARMACY / CONTROL CENTER</span><h1>{nav.find(x=>x[0]===section)?.[1]}</h1></div><div className="admin-user"><span>●</span> پنل امن مدیریت</div></header>
      {notice && <div className="admin-alert">{notice}<button onClick={()=>setNotice('')}>×</button></div>}
      {busy && <div className="admin-loading">در حال دریافت اطلاعات…</div>}
      {section==='overview' && dashboard && <><div className="stat-grid">{[['محصولات فعال',dashboard.products,'▤'],['سفارش‌ها',dashboard.orders,'▣'],['سفارش‌های در جریان',dashboard.pendingOrders,'◷'],['نسخه‌های بررسی‌نشده',dashboard.pendingPrescriptions,'✚'],['موجودی کم',dashboard.lowStock,'!'],['مشتریان',dashboard.customers,'♙']].map(([label,value,icon])=><article className="stat-card" key={label}><span>{icon}</span><small>{label}</small><strong>{Number(value).toLocaleString('fa-IR')}</strong></article>)}</div><article className="admin-panel"><div className="panel-heading"><h2>آخرین سفارش‌ها</h2><button onClick={()=>setSection('orders')}>مشاهده همه ←</button></div><div className="table-wrap"><table><thead><tr><th>شماره سفارش</th><th>گیرنده</th><th>مبلغ</th><th>وضعیت</th><th>تاریخ</th></tr></thead><tbody>{dashboard.recentOrders.map(o=><tr key={o.id}><td>{o.orderNumber}</td><td>{o.recipientName}</td><td>{money(o.total)}</td><td><span className="status">{statusText[o.status]||o.status}</span></td><td>{date(o.createdAtUtc)}</td></tr>)}</tbody></table></div></article><div className="revenue-card"><span>فروش امروز</span><strong>{money(dashboard.todayRevenue)}</strong><small>مجموع سفارش‌های امروز به‌جز سفارش‌های لغوشده</small></div></>}
      {section==='products' && <article className="admin-panel"><div className="panel-heading"><h2>کنترل موجودی</h2><input className="admin-search" value={search} onChange={e=>setSearch(e.target.value)} placeholder="جستجوی محصول…" /></div><div className="table-wrap"><table><thead><tr><th>محصول</th><th>دسته‌بندی</th><th>قیمت</th><th>موجودی فعلی</th><th>ذخیره</th></tr></thead><tbody>{products.map(p=><tr key={p.id}><td><b>{p.name}</b><small className="table-sub">{p.brand}</small></td><td>{p.category}</td><td>{money(p.price)}</td><td><input aria-label={`موجودی ${p.name}`} className="stock-input" type="number" min="0" defaultValue={p.stockQuantity} id={`stock-${p.id}`} /></td><td><button className="small-action" onClick={()=>updateStock(p.id,document.getElementById(`stock-${p.id}`).value)}>ثبت موجودی</button></td></tr>)}</tbody></table></div></article>}
      {section==='orders' && <article className="admin-panel"><div className="panel-heading"><h2>مدیریت سفارش‌ها</h2><button onClick={load}>به‌روزرسانی ↻</button></div><div className="table-wrap"><table><thead><tr><th>شماره</th><th>گیرنده / تماس</th><th>مبلغ</th><th>وضعیت</th><th>تغییر وضعیت</th></tr></thead><tbody>{orders.map(o=><tr key={o.id}><td>{o.orderNumber}<small className="table-sub">{date(o.createdAtUtc)}</small></td><td>{o.recipientName}<small className="table-sub">{o.phoneNumber}</small></td><td>{money(o.total)}</td><td><span className="status">{statusText[o.status]||o.status}</span></td><td><select defaultValue="" onChange={e=>e.target.value&&updateOrder(o.id,e.target.value)}><option value="">انتخاب…</option><option value="Processing">در حال پردازش</option><option value="ReadyForDispatch">آماده ارسال</option><option value="Shipped">ارسال‌شده</option><option value="Completed">تکمیل‌شده</option><option value="Cancelled">لغو سفارش</option></select></td></tr>)}</tbody></table></div></article>}
      {section==='coupons' && <><article className="admin-panel"><div className="panel-heading"><h2>ایجاد کد تخفیف</h2></div><form className="coupon-admin-form" onSubmit={createCoupon}><label>کد تخفیف<input required maxLength="40" value={couponForm.code} onChange={e=>setCouponForm({...couponForm,code:e.target.value.toUpperCase()})}/></label><label>نوع تخفیف<select value={couponForm.discountType} onChange={e=>setCouponForm({...couponForm,discountType:e.target.value})}><option value="Percent">درصدی</option><option value="Fixed">مبلغ ثابت</option></select></label><label>مقدار تخفیف<input type="number" min="1" value={couponForm.discountValue} onChange={e=>setCouponForm({...couponForm,discountValue:e.target.value})}/></label><label>حداکثر تخفیف (اختیاری)<input type="number" min="1" value={couponForm.maximumDiscount} onChange={e=>setCouponForm({...couponForm,maximumDiscount:e.target.value})}/></label><label>حداقل مبلغ سفارش<input type="number" min="0" value={couponForm.minimumOrderAmount} onChange={e=>setCouponForm({...couponForm,minimumOrderAmount:e.target.value})}/></label><label>محدودیت استفاده<input type="number" min="1" value={couponForm.usageLimit} onChange={e=>setCouponForm({...couponForm,usageLimit:e.target.value})}/></label><button className="small-action">ایجاد کد</button></form></article><article className="admin-panel"><div className="panel-heading"><h2>کدهای ثبت‌شده</h2></div><div className="table-wrap"><table><thead><tr><th>کد</th><th>نوع</th><th>مقدار</th><th>استفاده</th><th>وضعیت</th></tr></thead><tbody>{coupons.map(c=><tr key={c.id}><td><b>{c.code}</b></td><td>{c.discountType==='Percent'?'درصدی':'مبلغ ثابت'}</td><td>{c.discountValue}</td><td>{c.usageCount}{c.usageLimit?` / ${c.usageLimit}`:' / نامحدود'}</td><td>{c.isActive?'فعال':'غیرفعال'}</td></tr>)}</tbody></table></div></article></>}

      {section==='warehouses' && <article className="admin-panel"><div className="panel-heading"><h2>تعریف انبار</h2></div><form className="coupon-admin-form" onSubmit={createWarehouse}><label>نام انبار<input required value={warehouseForm.name} onChange={e=>setWarehouseForm({...warehouseForm,name:e.target.value})}/></label><label>کد یکتا<input required value={warehouseForm.code} onChange={e=>setWarehouseForm({...warehouseForm,code:e.target.value.toUpperCase()})}/></label><label>نشانی<input value={warehouseForm.address} onChange={e=>setWarehouseForm({...warehouseForm,address:e.target.value})}/></label><button className="small-action">ثبت انبار</button></form><div className="table-wrap"><table><thead><tr><th>نام</th><th>کد</th><th>نشانی</th><th>وضعیت</th></tr></thead><tbody>{warehouses.map(w=><tr key={w.id}><td>{w.name}</td><td>{w.code}</td><td>{w.address||'—'}</td><td>{w.isActive?'فعال':'غیرفعال'}</td></tr>)}</tbody></table></div></article>}
      {section==='suppliers' && <article className="admin-panel"><div className="panel-heading"><h2>مدیریت تأمین‌کنندگان</h2></div><form className="coupon-admin-form" onSubmit={createSupplier}><label>نام شرکت / تأمین‌کننده<input required value={supplierForm.name} onChange={e=>setSupplierForm({...supplierForm,name:e.target.value})}/></label><label>شخص رابط<input value={supplierForm.contactName} onChange={e=>setSupplierForm({...supplierForm,contactName:e.target.value})}/></label><label>تلفن<input value={supplierForm.phone} onChange={e=>setSupplierForm({...supplierForm,phone:e.target.value})}/></label><label>ایمیل<input type="email" value={supplierForm.email} onChange={e=>setSupplierForm({...supplierForm,email:e.target.value})}/></label><label>شناسه مالیاتی<input value={supplierForm.taxNumber} onChange={e=>setSupplierForm({...supplierForm,taxNumber:e.target.value})}/></label><label>نشانی<input value={supplierForm.address} onChange={e=>setSupplierForm({...supplierForm,address:e.target.value})}/></label><button className="small-action">ثبت تأمین‌کننده</button></form><div className="table-wrap"><table><thead><tr><th>نام</th><th>رابط</th><th>تلفن</th><th>ایمیل</th></tr></thead><tbody>{suppliers.map(x=><tr key={x.id}><td>{x.name}</td><td>{x.contactName||'—'}</td><td>{x.phone||'—'}</td><td>{x.email||'—'}</td></tr>)}</tbody></table></div></article>}
      {section==='purchases' && <><article className="admin-panel"><div className="panel-heading"><h2>ثبت سفارش خرید (یک قلم در هر سفارش)</h2></div><form className="coupon-admin-form" onSubmit={createPurchase}><label>تأمین‌کننده<select required value={purchaseForm.supplierId} onChange={e=>setPurchaseForm({...purchaseForm,supplierId:e.target.value})}><option value="">انتخاب کنید</option>{suppliers.map(x=><option key={x.id} value={x.id}>{x.name}</option>)}</select></label><label>انبار مقصد<select required value={purchaseForm.warehouseId} onChange={e=>setPurchaseForm({...purchaseForm,warehouseId:e.target.value})}><option value="">انتخاب کنید</option>{warehouses.map(x=><option key={x.id} value={x.id}>{x.name}</option>)}</select></label><label>محصول<select required value={purchaseForm.productId} onChange={e=>setPurchaseForm({...purchaseForm,productId:e.target.value})}><option value="">انتخاب کنید</option>{products.map(x=><option key={x.id} value={x.id}>{x.name}</option>)}</select></label><label>تعداد<input type="number" min="1" required value={purchaseForm.quantity} onChange={e=>setPurchaseForm({...purchaseForm,quantity:e.target.value})}/></label><label>بهای واحد<input type="number" min="0" required value={purchaseForm.unitCost} onChange={e=>setPurchaseForm({...purchaseForm,unitCost:e.target.value})}/></label><label>شماره سری ساخت<input required value={purchaseForm.batchNumber} onChange={e=>setPurchaseForm({...purchaseForm,batchNumber:e.target.value})}/></label><label>تاریخ انقضا<input type="date" value={purchaseForm.expiryDate} onChange={e=>setPurchaseForm({...purchaseForm,expiryDate:e.target.value})}/></label><button className="small-action">ایجاد پیش‌نویس خرید</button></form></article><article className="admin-panel"><div className="panel-heading"><h2>سفارش‌های خرید</h2></div><div className="table-wrap"><table><thead><tr><th>شماره</th><th>وضعیت</th><th>مبلغ</th><th>تاریخ</th><th>عملیات</th></tr></thead><tbody>{purchaseOrders.map(o=><tr key={o.id}><td>{o.purchaseNumber}</td><td>{o.status==='Received'?'دریافت‌شده':'پیش‌نویس'}</td><td>{money(o.totalAmount)}</td><td>{date(o.createdAtUtc)}</td><td>{o.status==='Draft'&&<button className="small-action approve" onClick={()=>receivePurchase(o.id)}>ثبت دریافت</button>}</td></tr>)}</tbody></table></div></article></>}
      {section==='batches' && <article className="admin-panel"><div className="panel-heading"><h2>سری ساخت و تاریخ انقضا</h2><button onClick={load}>به‌روزرسانی ↻</button></div><div className="table-wrap"><table><thead><tr><th>محصول</th><th>انبار</th><th>سری ساخت</th><th>انقضا</th><th>تعداد</th><th>بهای واحد</th></tr></thead><tbody>{batches.map(b=><tr key={b.id}><td>{b.productName}</td><td>{b.warehouseName}</td><td>{b.batchNumber}</td><td>{b.expiryDate||'—'}</td><td>{b.quantity}</td><td>{money(b.unitCost)}</td></tr>)}</tbody></table></div></article>}
      {section==='alerts' && <><article className="admin-panel"><div className="panel-heading"><h2>کمبود موجودی</h2></div><div className="table-wrap"><table><thead><tr><th>محصول</th><th>موجودی کل</th><th>وضعیت</th></tr></thead><tbody>{alerts.lowStock.map(x=><tr key={x.id}><td>{x.name}</td><td>{x.stockQuantity}</td><td><span className="status">نیازمند تأمین</span></td></tr>)}</tbody></table></div></article><article className="admin-panel"><div className="panel-heading"><h2>سری‌های نزدیک انقضا یا منقضی</h2></div><div className="table-wrap"><table><thead><tr><th>محصول</th><th>سری ساخت</th><th>تاریخ انقضا</th><th>تعداد</th><th>هشدار</th></tr></thead><tbody>{alerts.expiring.map(x=><tr key={x.id}><td>{x.product}</td><td>{x.batchNumber}</td><td>{x.expiryDate}</td><td>{x.quantity}</td><td><span className="status">{x.expired?'منقضی‌شده':'نزدیک انقضا'}</span></td></tr>)}</tbody></table></div></article></>}
      {section==='movements' && <article className="admin-panel"><div className="panel-heading"><h2>آخرین گردش‌های موجودی</h2><button onClick={load}>به‌روزرسانی ↻</button></div><div className="table-wrap"><table><thead><tr><th>محصول</th><th>انبار</th><th>تغییر</th><th>نوع</th><th>مرجع</th><th>تاریخ</th></tr></thead><tbody>{movements.map(m=><tr key={m.id}><td>{m.product}</td><td>{m.warehouse}</td><td>{m.quantityChange>0?'+':''}{m.quantityChange}</td><td>{m.movementType}</td><td>{m.reference||m.notes||'—'}</td><td>{date(m.createdAtUtc)}</td></tr>)}</tbody></table></div></article>}
      {section==='reports' && report && <><div className="stat-grid">{[['تعداد سفارش',report.orderCount],['فروش',money(report.sales)],['سفارش خرید دریافت‌شده',report.purchaseCount],['هزینه خرید',money(report.purchases)]].map(([label,value])=><article className="stat-card" key={label}><small>{label}</small><strong>{value}</strong></article>)}</div><article className="admin-panel"><div className="panel-heading"><h2>پرفروش‌ترین محصولات</h2><button onClick={()=>window.print()}>چاپ گزارش</button></div><div className="table-wrap"><table><thead><tr><th>محصول</th><th>تعداد فروش</th><th>درآمد</th></tr></thead><tbody>{report.topProducts.map((x,i)=><tr key={i}><td>{x.product}</td><td>{x.quantity}</td><td>{money(x.revenue)}</td></tr>)}</tbody></table></div><p className="table-sub">بازه گزارش: {date(report.from)} تا {date(report.to)} — مبالغ بر اساس سفارش‌های غیرلغوشده محاسبه شده‌اند.</p></article></>}
      {section==='finance' && <>
        {financeSummary && <div className="stat-grid">{[['درآمد ثبت‌شده',money(financeSummary.income)],['هزینه‌ها',money(financeSummary.expenses)],['سود/زیان خالص',money(financeSummary.netProfit)],['تعداد اسناد',financeSummary.entryCount],['دارایی خالص گردش',money(financeSummary.assets)],['بدهی خالص گردش',money(financeSummary.liabilities)]].map(([label,value])=><article className="stat-card" key={label}><small>{label}</small><strong>{value}</strong></article>)}</div>}
        <article className="admin-panel"><div className="panel-heading"><h2>ثبت هزینه</h2></div><form className="coupon-admin-form" onSubmit={createExpense}><label>مبلغ<input type="number" min="1" required value={expenseForm.amount} onChange={e=>setExpenseForm({...expenseForm,amount:e.target.value})}/></label><label>پرداخت از حساب<select required value={expenseForm.paymentAccountId} onChange={e=>setExpenseForm({...expenseForm,paymentAccountId:e.target.value})}><option value="">انتخاب حساب</option>{financeAccounts.filter(a=>a.accountType==='Asset').map(a=><option key={a.id} value={a.id}>{a.name} ({a.code})</option>)}</select></label><label>شرح هزینه<input required maxLength="500" value={expenseForm.description} onChange={e=>setExpenseForm({...expenseForm,description:e.target.value})}/></label><button className="small-action">ثبت هزینه و سند</button></form></article>
        <article className="admin-panel"><div className="panel-heading"><h2>دریافت و پرداخت / تسویه</h2></div><form className="coupon-admin-form" onSubmit={createSettlement}><label>نوع عملیات<select value={settlementForm.type} onChange={e=>setSettlementForm({...settlementForm,type:e.target.value})}><option value="SupplierPayment">پرداخت به تأمین‌کننده</option><option value="CustomerReceipt">دریافت از مشتری</option></select></label><label>مبلغ<input type="number" min="1" required value={settlementForm.amount} onChange={e=>setSettlementForm({...settlementForm,amount:e.target.value})}/></label><label>از/به حساب<select required value={settlementForm.paymentAccountId} onChange={e=>setSettlementForm({...settlementForm,paymentAccountId:e.target.value})}><option value="">انتخاب صندوق یا بانک</option>{financeAccounts.filter(a=>a.accountType==='Asset').map(a=><option key={a.id} value={a.id}>{a.name}</option>)}</select></label><label>شرح<input required value={settlementForm.description} onChange={e=>setSettlementForm({...settlementForm,description:e.target.value})}/></label><label>شماره مرجع (اختیاری)<input value={settlementForm.reference} onChange={e=>setSettlementForm({...settlementForm,reference:e.target.value})}/></label><button className="small-action">ثبت تسویه</button></form></article>
        <article className="admin-panel"><div className="panel-heading"><h2>سرفصل‌های حسابداری</h2></div><form className="coupon-admin-form" onSubmit={createFinanceAccount}><label>کد حساب<input required maxLength="30" value={accountForm.code} onChange={e=>setAccountForm({...accountForm,code:e.target.value.toUpperCase()})}/></label><label>نام حساب<input required maxLength="160" value={accountForm.name} onChange={e=>setAccountForm({...accountForm,name:e.target.value})}/></label><label>ماهیت حساب<select value={accountForm.accountType} onChange={e=>setAccountForm({...accountForm,accountType:e.target.value})}><option value="Asset">دارایی</option><option value="Liability">بدهی</option><option value="Equity">حقوق مالکانه</option><option value="Income">درآمد</option><option value="Expense">هزینه</option></select></label><button className="small-action">افزودن حساب</button></form><div className="table-wrap"><table><thead><tr><th>کد</th><th>حساب</th><th>ماهیت</th><th>مانده گردش</th></tr></thead><tbody>{financeAccounts.map(a=><tr key={a.id}><td>{a.code}</td><td>{a.name}</td><td>{({Asset:'دارایی',Liability:'بدهی',Equity:'حقوق مالکانه',Income:'درآمد',Expense:'هزینه'})[a.accountType]||a.accountType}</td><td>{money(a.balance)}</td></tr>)}</tbody></table></div></article>
        <article className="admin-panel"><div className="panel-heading"><h2>دفتر روزنامه</h2><button onClick={()=>window.print()}>چاپ</button></div><div className="table-wrap"><table><thead><tr><th>شماره سند</th><th>تاریخ</th><th>شرح</th><th>بدهکار</th><th>بستانکار</th><th>منبع</th></tr></thead><tbody>{financeEntries.map(x=><tr key={x.id}><td>{x.entryNumber}</td><td>{date(x.entryDateUtc)}</td><td>{x.description}</td><td>{money(x.debit)}</td><td>{money(x.credit)}</td><td>{x.sourceType}</td></tr>)}</tbody></table></div><p className="table-sub">مانده حساب‌ها بر اساس گردش اسناد ثبت‌شده محاسبه می‌شود. برای گزارش دوره‌ای از بازه پیش‌فرض ۳۰ روز اخیر استفاده شده است.</p></article>
      </>}
      {section==='prescriptions' && <article className="admin-panel"><div className="panel-heading"><h2>بررسی نسخه‌های پزشکی</h2><button onClick={load}>به‌روزرسانی ↻</button></div><div className="table-wrap"><table><thead><tr><th>شناسه</th><th>نام فایل</th><th>حجم</th><th>وضعیت</th><th>تاریخ</th><th>اقدامات</th></tr></thead><tbody>{prescriptions.map(p=><tr key={p.id}><td>#{p.id}</td><td>{p.originalFileName}</td><td>{(p.sizeBytes/1024).toFixed(0)} KB</td><td><span className="status">{statusText[p.status]||p.status}</span></td><td>{date(p.createdAtUtc)}</td><td className="actions-cell"><button className="small-action" onClick={()=>downloadPrescription(p.id,p.originalFileName)}>دریافت</button>{p.status==='Submitted'&&<><button className="small-action approve" onClick={()=>review(p.id,'Approved')}>تأیید</button><button className="small-action reject" onClick={()=>review(p.id,'Rejected')}>رد</button></>}</td></tr>)}</tbody></table></div></article>}
    </section>
  </main>;
}
