'use client';
import {useEffect,useState} from 'react';
import './wishlist.css';
const API='/api/backend';
const money=n=>new Intl.NumberFormat('fa-IR').format(Number(n||0))+' تومان';
export default function Wishlist(){const [items,setItems]=useState([]),[message,setMessage]=useState(''),[token,setToken]=useState('');
 useEffect(()=>{fetch('/api/session').then(r=>r.json()).then(d=>{if(!d.authenticated)return;setToken('authenticated');return fetch(`${API}/api/wishlist`).then(r=>r.ok?r.json():Promise.reject()).then(setItems);}).catch(()=>setMessage('دریافت علاقه‌مندی‌ها ناموفق بود.'));},[]);
 async function remove(id){try{const r=await fetch(`${API}/api/wishlist/${id}`,{method:'DELETE',headers:{}});if(!r.ok)throw Error();setItems(v=>v.filter(x=>x.product.id!==id));}catch{setMessage('حذف محصول انجام نشد.');}}
 return <main className="wishlist-page" dir="rtl"><header><a href="/">✚ Ashkan Pharmacy</a><a href="/account">حساب کاربری</a></header><h1>علاقه‌مندی‌های من</h1>{!token?<p>برای مشاهده فهرست علاقه‌مندی‌ها <a href="/account">وارد حساب کاربری</a> شوید.</p>:items.length===0?<p>هنوز محصولی به علاقه‌مندی‌ها اضافه نکرده‌اید.</p>:<div className="wishlist-grid">{items.map(x=><article key={x.id}><div className="wish-icon">♡</div><h2>{x.product.name}</h2><p>{money(x.product.price)}</p><small>{x.product.stockQuantity>0?'موجود':'ناموجود'}</small><button onClick={()=>remove(x.product.id)}>حذف از علاقه‌مندی‌ها</button></article>)}</div>}{message&&<p>{message}</p>}<a className="wishlist-back" href="/">بازگشت به فروشگاه</a></main>;
}
