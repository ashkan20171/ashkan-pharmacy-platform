'use client';

import { useEffect, useMemo, useState } from 'react';
import { apiGet, mapApiProduct } from '../lib/api';

const products = [
  { id: 1, name: 'قرص استامینوفن ۵۰۰', category: 'داروهای بدون نسخه', brand: 'پارس درمان', detail: 'بسته ۲۰ عددی', price: 15000, oldPrice: 18750, icon: '💊', color: 'blue', description: 'محصول دارویی؛ مصرف مطابق بروشور و نظر متخصص.' },
  { id: 2, name: 'شربت سرماخوردگی', category: 'داروهای بدون نسخه', brand: 'ابوریحان', detail: 'بطری ۱۲۰ میلی‌لیتری', price: 25000, icon: '🧴', color: 'green', description: 'پیش از مصرف، ترکیبات و محدودیت‌های سنی را بررسی کنید.' },
  { id: 3, name: 'دماسنج دیجیتال', category: 'تجهیزات پزشکی', brand: 'اومرون', detail: 'دارای گارانتی یک‌ساله', price: 45000, icon: '🌡️', color: 'purple', description: 'ابزار پایش دمای بدن با نمایشگر دیجیتال.' },
  { id: 4, name: 'چسب زخم ضد آب', category: 'تجهیزات پزشکی', brand: 'مدیک', detail: 'بسته ۵۰ عددی', price: 12000, icon: '🩹', color: 'rose', description: 'برای محافظت سطحی از زخم‌های کوچک.' },
  { id: 5, name: 'ویتامین C', category: 'ویتامین و مکمل', brand: 'نمونه', detail: 'بسته ۳۰ عددی', price: 22000, icon: '🍊', color: 'orange', description: 'مکمل غذایی؛ از مقدار توصیه‌شده تجاوز نکنید.' },
  { id: 6, name: 'کرم مرطوب‌کننده', category: 'سلامت و زیبایی', brand: 'نمونه', detail: 'حجم ۵۰ میلی‌لیتر', price: 39000, icon: '🧴', color: 'pink', description: 'محصول مراقبت روزانه پوست.' },
  { id: 7, name: 'مراقبت کودک', category: 'مراقبت نوزاد', brand: 'نمونه', detail: 'محصول بهداشتی کودک', price: 52000, icon: '🧸', color: 'yellow', description: 'برای انتخاب محصول متناسب با سن کودک، برچسب را بررسی کنید.' },
  { id: 8, name: 'دمنوش گیاهی', category: 'محصولات گیاهی', brand: 'نمونه', detail: 'بسته ۲۰ عددی', price: 28000, icon: '🌿', color: 'green', description: 'محصول گیاهی؛ طبیعی بودن به معنی بی‌خطر بودن برای همه نیست.' },
];
const categories = [
  ['همه محصولات', '✦', 'مشاهده تمام محصولات'], ['داروهای بدون نسخه', '💊', 'محصولات بدون نسخه'], ['تجهیزات پزشکی', '🩺', 'ابزارهای مراقبت سلامت'], ['ویتامین و مکمل', '🍊', 'مکمل‌های غذایی'], ['سلامت و زیبایی', '♡', 'مراقبت پوست و مو'], ['مراقبت نوزاد', '🧸', 'محصولات مادر و کودک'], ['محصولات گیاهی', '🌿', 'محصولات گیاهی'],
];
const money = n => new Intl.NumberFormat('fa-IR').format(n) + ' تومان';

export default function Home() {
  const [catalog, setCatalog] = useState(products);
  const [apiStatus, setApiStatus] = useState('loading');
  const [cart, setCart] = useState([]);
  const [cartOpen, setCartOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [category, setCategory] = useState('همه محصولات');
  const [mobileOpen, setMobileOpen] = useState(false);
  const [file, setFile] = useState(null);
  const [toast, setToast] = useState('');
  const [sort, setSort] = useState('popular');

  useEffect(() => {
    try { const saved = localStorage.getItem('ashkan-pharmacy-cart'); if (saved) setCart(JSON.parse(saved)); } catch {}
    let active = true;
    apiGet('/api/products?page=1&pageSize=50').then(data => { if (active && Array.isArray(data.items)) { setCatalog(data.items.map(mapApiProduct)); setApiStatus('connected'); } }).catch(() => { if (active) setApiStatus('offline'); });
    return () => { active = false; };
  }, []);
  useEffect(() => { try { localStorage.setItem('ashkan-pharmacy-cart', JSON.stringify(cart)); } catch {} }, [cart]);
  useEffect(() => { if (!toast) return; const t = setTimeout(() => setToast(''), 2600); return () => clearTimeout(t); }, [toast]);

  const visibleProducts = useMemo(() => {
    let list = catalog.filter(p => (category === 'همه محصولات' || p.category === category) && `${p.name} ${p.category} ${p.brand}`.includes(query.trim()));
    if (sort === 'cheap') list = [...list].sort((a,b) => a.price-b.price);
    if (sort === 'expensive') list = [...list].sort((a,b) => b.price-a.price);
    return list;
  }, [catalog, category, query, sort]);
  const count = cart.reduce((s, i) => s + i.quantity, 0);
  const total = cart.reduce((s, i) => s + i.price * i.quantity, 0);
  function add(item) { setCart(prev => { const found = prev.find(x => x.id === item.id); return found ? prev.map(x => x.id === item.id ? {...x, quantity:x.quantity+1} : x) : [...prev, {...item, quantity:1}]; }); setToast(`${item.name} به سبد اضافه شد`); }
  function changeQty(id, delta) { setCart(prev => prev.map(x => x.id === id ? {...x, quantity:x.quantity+delta} : x).filter(x => x.quantity > 0)); }
  async function chooseFile(f) {
    if (!f) return;
    const ok = ['image/jpeg','image/png','application/pdf'].includes(f.type);
    if (!ok) { setToast('فقط فایل JPG، PNG یا PDF مجاز است'); return; }
    if (f.size > 5*1024*1024) { setToast('حجم فایل باید کمتر از ۵ مگابایت باشد'); return; }
    const session = await fetch('/api/session').then(r=>r.json());
    if (!session.authenticated) { setToast('برای ارسال نسخه ابتدا وارد حساب کاربری شوید.'); return; }
    const body = new FormData(); body.append('file', f);
    try {
      const response = await fetch('/api/backend/api/prescriptions', { method:'POST', body });
      const data = await response.json();
      if (!response.ok) throw new Error(data.message || 'ارسال نسخه ناموفق بود.');
      setFile(f); setToast(`نسخه با شناسه ${data.id} برای بررسی داروساز ثبت شد.`);
    } catch (error) { setToast(error.message); }
  }
  async function addFavorite(product) {
    const session = await fetch('/api/session').then(r=>r.json());
    if (!session.authenticated) { setToast('برای ذخیره علاقه‌مندی ابتدا وارد حساب کاربری شوید.'); return; }
    try {
      const response = await fetch(`/api/backend/api/wishlist/${product.id}`, { method:'POST' });
      const data = await response.json().catch(()=>({}));
      if (!response.ok) throw new Error(data.message || 'ذخیره علاقه‌مندی انجام نشد.');
      setToast(`${product.name} به علاقه‌مندی‌ها اضافه شد.`);
    } catch(error) { setToast(error.message); }
  }

  return <>
    <div className="announcement">ارسال سفارش پس از تأیید داروساز <span>•</span> پشتیبانی و پاسخ‌گویی در روزهای کاری</div>
    <header className="header"><div className="container nav-wrap">
      <a className="brand" href="#home" aria-label="صفحه اصلی اشکان فارمسی"><span className="brand-mark">✚</span><span><b>Ashkan</b><small>PHARMACY</small></span></a>
      <nav className={mobileOpen ? 'nav-links open' : 'nav-links'} aria-label="منوی اصلی"><a href="#home" onClick={()=>setMobileOpen(false)}>خانه</a><a href="#categories" onClick={()=>setMobileOpen(false)}>دسته‌بندی‌ها</a><a href="#products" onClick={()=>setMobileOpen(false)}>محصولات</a><a href="#prescription" onClick={()=>setMobileOpen(false)}>ارسال نسخه</a><a href="#about" onClick={()=>setMobileOpen(false)}>درباره ما</a><a href="/account" onClick={()=>setMobileOpen(false)}>حساب من</a></nav>
      <div className="nav-actions"><button className="cart-trigger" onClick={()=>setCartOpen(true)} aria-label="مشاهده سبد خرید">سبد خرید <span>{count}</span></button><button className="menu-trigger" onClick={()=>setMobileOpen(!mobileOpen)} aria-label="باز و بسته کردن منو">☰</button></div>
    </div></header>

    <main>
      <section className="hero" id="home"><div className="container hero-grid"><div className="hero-copy"><span className="eyebrow"><i/> مراقبت هوشمندانه از سلامتی</span><h1>سلامتی شما،<br/><em>اولویت همیشگی</em> ماست.</h1><p>محصولات سلامت و تجهیزات پزشکی را با تجربه‌ای ساده، شفاف و مطمئن جستجو کنید. برای داروهای نیازمند نسخه، درخواست خود را جهت بررسی داروساز ثبت کنید.</p><div className="hero-actions"><a className="btn btn-primary" href="#products">مشاهده محصولات <span>←</span></a><a className="btn btn-light" href="#prescription">ارسال نسخه پزشک</a></div><div className="hero-trust"><span>✓ اطلاعات شفاف محصولات</span><span>✓ تجربه خرید آسان</span></div></div><div className="hero-art"><div className="hero-orbit orbit-one"/><div className="hero-orbit orbit-two"/><div className="hero-illustration"><div className="cross-symbol">✚</div><div className="pill pill-one"/><div className="pill pill-two"/><div className="health-card"><span>✦</span><div><b>Care first</b><small>سلامت در اولویت</small></div></div></div><div className="floating-note note-top"><span>✚</span><div><b>مراقبت بهتر</b><small>انتخاب آگاهانه</small></div></div><div className="floating-note note-bottom"><span>♡</span><div><b>همراه سلامتی</b><small>در تمام مسیر</small></div></div></div></div></section>

      <section className="benefits"><div className="container benefit-grid"><div><span className="benefit-icon">♧</span><p><b>انتخاب آگاهانه</b><small>اطلاعات روشن و قابل بررسی</small></p></div><div><span className="benefit-icon">♙</span><p><b>بررسی نسخه</b><small>با تأیید داروساز</small></p></div><div><span className="benefit-icon">⌕</span><p><b>جستجوی آسان</b><small>دسترسی سریع به دسته‌ها</small></p></div><div><span className="benefit-icon">♡</span><p><b>توجه به سلامت</b><small>خرید مسئولانه و مطمئن</small></p></div></div></section>

      <section className="section" id="categories"><div className="container"><div className="section-heading"><div><span className="eyebrow">دسته‌بندی محصولات</span><h2>از کجا شروع کنیم؟</h2><p>دسته موردنظرتان را انتخاب کنید و محصولات مرتبط را ببینید.</p></div><a className="text-link" href="#products">همه محصولات ←</a></div><div className="category-grid">{categories.map(([name,icon,desc])=><button key={name} className={`category-tile ${category===name?'selected':''}`} onClick={()=>{setCategory(name);document.getElementById('products')?.scrollIntoView({behavior:'smooth'});}}><span className="category-icon">{icon}</span><b>{name}</b><small>{desc}</small><span className="tile-arrow">↗</span></button>)}</div></div></section>

      <section className="section products-section" id="products"><div className="container"><div className="section-heading products-heading"><div><span className="eyebrow">ویترین اشکان</span><h2>محصولات منتخب</h2><p>برای مشاهده جزئیات بیشتر، محصول موردنظر را انتخاب کنید.</p></div><div className="product-tools"><label className="search-box"><span>⌕</span><input value={query} onChange={e=>setQuery(e.target.value)} placeholder="جستجوی محصول یا دسته..." aria-label="جستجوی محصولات"/><button onClick={()=>setQuery('')} aria-label="پاک کردن جستجو">×</button></label><select value={sort} onChange={e=>setSort(e.target.value)} aria-label="مرتب‌سازی محصولات"><option value="popular">پیشنهادی</option><option value="cheap">ارزان‌ترین</option><option value="expensive">گران‌ترین</option></select></div></div><div className="active-filter"><span className={`api-status ${apiStatus}`}>{apiStatus === 'connected' ? 'اتصال به کاتالوگ زنده برقرار است' : apiStatus === 'loading' ? 'در حال دریافت محصولات...' : 'نمایش داده‌های نمایشی؛ API در دسترس نیست'}</span>{category !== 'همه محصولات' && <button onClick={()=>setCategory('همه محصولات')}>{category} ×</button>}<span>{new Intl.NumberFormat('fa-IR').format(visibleProducts.length)} محصول</span></div>
        {visibleProducts.length ? <div className="product-grid">{visibleProducts.map(p=><article className="product-card" key={p.id}><div className={`product-visual ${p.color}`}><span className="product-emoji">{p.icon}</span><span className="product-tag">منتخب</span><button className="favorite-trigger" onClick={()=>addFavorite(p)} aria-label={`افزودن ${p.name} به علاقه‌مندی‌ها`}>♡</button></div><div className="product-info"><span className="product-category">{p.category}</span><h3>{p.name}</h3><p>{p.description}</p><div className="product-meta"><span>برند</span><b>{p.brand}</b></div><div className="product-meta"><span>مشخصات</span><b>{p.detail}</b></div><div className="product-buy"><div><b>{money(p.price)}</b>{p.oldPrice && <del>{money(p.oldPrice)}</del>}</div><button onClick={()=>add(p)} aria-label={`افزودن ${p.name} به سبد خرید`}>＋</button></div></div></article>)}</div> : <div className="empty-results"><span>⌕</span><b>محصولی پیدا نشد</b><p>عبارت جستجو یا دسته‌بندی را تغییر دهید.</p><button className="btn btn-light" onClick={()=>{setQuery('');setCategory('همه محصولات')}}>نمایش همه محصولات</button></div>}
      </div></section>

      <section className="prescription-section" id="prescription"><div className="container prescription-grid"><div className="prescription-copy"><span className="eyebrow">خدمات نسخه</span><h2>نسخه پزشک دارید؟<br/><em>بررسی آن را آسان کنید.</em></h2><p>تصویر نسخه را انتخاب کنید تا آماده ثبت درخواست شود. اطلاعات نسخه باید محرمانه بماند و بررسی دارویی فقط توسط داروساز انجام شود.</p><div className="steps"><div><i>۱</i><span><b>انتخاب فایل نسخه</b><small>تصویر واضح یا فایل PDF</small></span></div><div><i>۲</i><span><b>بررسی توسط داروساز</b><small>ارزیابی نسخه و اقلام تجویزشده</small></span></div><div><i>۳</i><span><b>هماهنگی سفارش</b><small>اعلام موجودی و مراحل بعدی</small></span></div></div></div><div className="upload-panel"><div className="upload-icon">⇧</div><h3>بارگذاری نسخه پزشک</h3><p>فایل خود را انتخاب کنید (JPG، PNG یا PDF)</p><label className="upload-drop"><input type="file" accept="image/jpeg,image/png,application/pdf" onChange={e=>chooseFile(e.target.files?.[0])}/><span>انتخاب فایل</span><small>حداکثر حجم مجاز: ۵ مگابایت</small></label>{file && <div className="file-selected">✓ {file.name}</div>}<p className="privacy-note">🔒 فایل پس از ورود به حساب کاربری به‌صورت امن برای بررسی داروساز ارسال می‌شود.</p></div></div></section>

      <section className="section about-section" id="about"><div className="container about-card"><div className="about-symbol">✚</div><div><span className="eyebrow">Ashkan Pharmacy</span><h2>مراقبت از سلامتی، با انتخابی آگاهانه</h2><p>اشکان فارمسی با هدف فراهم‌کردن تجربه‌ای ساده و قابل اعتماد برای آشنایی و انتخاب محصولات سلامت طراحی شده است. اطلاعات و قیمت‌های فعلی نمونه هستند و پیش از بهره‌برداری تجاری باید با داده‌های واقعی داروخانه جایگزین شوند.</p></div><a href="#products" className="btn btn-primary">مرور محصولات</a></div></section>
    </main>

    <footer className="footer"><div className="container footer-grid"><div><a className="brand footer-brand" href="#home"><span className="brand-mark">✚</span><span><b>Ashkan</b><small>PHARMACY</small></span></a><p>همراه شما برای انتخاب آگاهانه محصولات سلامت.</p></div><div><b>دسترسی سریع</b><a href="#categories">دسته‌بندی‌ها</a><a href="#products">محصولات</a><a href="#prescription">ارسال نسخه</a></div><div><b>راهنما</b><a href="#about">درباره ما</a><a href="mailto:info@example.com">ارتباط با ما</a><span>اطلاعات تماس نمونه است</span></div><div className="footer-disclaimer">ارسال نسخه پس از ورود به حساب کاربری برای بررسی داروساز انجام می‌شود. پرداخت آنلاین هنوز فعال نیست و عرضه اقلام دارویی تابع مجوزهای قانونی است.</div></div><div className="container copyright"><span>© {new Date().getFullYear()} Ashkan Pharmacy</span><span>طراحی‌شده با توجه به دسترس‌پذیری و تجربه کاربری</span></div></footer>

    {cartOpen && <div className="drawer-backdrop" onClick={()=>setCartOpen(false)}><aside className="cart-drawer" onClick={e=>e.stopPropagation()} aria-label="سبد خرید"><div className="drawer-head"><div><span className="eyebrow">سفارش شما</span><h2>سبد خرید <small>({count})</small></h2></div><button onClick={()=>setCartOpen(false)} aria-label="بستن سبد">×</button></div>{cart.length===0 ? <div className="cart-empty"><span>🛍️</span><b>سبد خرید خالی است</b><p>با افزودن محصولات، سفارش شما اینجا نمایش داده می‌شود.</p></div> : <><div className="cart-lines">{cart.map(item=><div className="cart-line" key={item.id}><span className="cart-product-icon">{item.icon}</span><div className="cart-line-info"><b>{item.name}</b><small>{money(item.price)}</small><div className="qty-control"><button onClick={()=>changeQty(item.id,-1)} aria-label="کاهش تعداد">−</button><span>{item.quantity}</span><button onClick={()=>changeQty(item.id,1)} aria-label="افزایش تعداد">＋</button></div></div><button className="remove-item" onClick={()=>setCart(prev=>prev.filter(x=>x.id!==item.id))} aria-label="حذف محصول">حذف</button></div>)}</div><div className="cart-summary"><div><span>جمع کل</span><b>{money(total)}</b></div><p>موجودی و مبلغ نهایی هنگام ثبت سفارش در سرور دوباره بررسی می‌شود.</p><a className="btn btn-primary" href="/checkout">ادامه و تکمیل سفارش</a></div></>}</aside></div>}
    {toast && <div className="toast" role="status">✓ {toast}</div>}
  </>;
}

