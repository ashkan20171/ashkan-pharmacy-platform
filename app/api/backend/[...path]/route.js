import { cookies } from 'next/headers';
import { NextResponse } from 'next/server';
import { isSameOriginRequest, isCrossSiteFetch, isJwtExpired } from '../../../../lib/session-security.js';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';
const COOKIE = 'ashkan_session';
const API = (process.env.API_INTERNAL_URL || 'http://localhost:5001').replace(/\/$/, '');

async function proxy(request, context) {
  const { path = [] } = await context.params;
  if (!path.length || path.some(part => part === '..')) return NextResponse.json({ message: 'مسیر نامعتبر است.' }, { status: 400 });
  // Auth responses contain the raw JWT; they must never pass through to browser JavaScript.
  if (path[0] === 'api' && path[1] === 'auth') return NextResponse.json({ message: 'از مسیر نشست امن استفاده کنید.' }, { status: 404 });
  const method = request.method.toUpperCase();
  if (!['GET', 'HEAD', 'POST', 'PUT', 'PATCH', 'DELETE'].includes(method)) return NextResponse.json({ message: 'روش پشتیبانی نمی‌شود.' }, { status: 405 });
  if (!['GET', 'HEAD', 'OPTIONS'].includes(method)) {
    if (!isSameOriginRequest(request) || isCrossSiteFetch(request))
      return NextResponse.json({ message: 'درخواست بین‌دامنه‌ای مجاز نیست.' }, { status: 403 });
  }
  const jar = await cookies();
  const token = jar.get(COOKIE)?.value;
  if (token && isJwtExpired(token)) {
    const response = NextResponse.json({ message: 'نشست شما منقضی شده است. دوباره وارد شوید.' }, { status: 401, headers: { 'Cache-Control': 'no-store' } });
    response.cookies.set(COOKIE, '', { httpOnly: true, secure: process.env.NODE_ENV === 'production', sameSite: 'strict', path: '/', maxAge: 0 });
    return response;
  }
  const headers = new Headers({ Accept: request.headers.get('accept') || 'application/json' });
  const contentType = request.headers.get('content-type');
  if (contentType) headers.set('Content-Type', contentType);
  if (token) headers.set('Authorization', `Bearer ${token}`);
  const url = `${API}/${path.map(encodeURIComponent).join('/')}${new URL(request.url).search}`;
  try {
    const upstream = await fetch(url, {
      method, headers,
      body: ['GET', 'HEAD'].includes(method) ? undefined : await request.arrayBuffer(),
      cache: 'no-store', redirect: 'manual'
    });
    const responseHeaders = new Headers();
    for (const name of ['content-type', 'content-disposition', 'www-authenticate']) {
      const value = upstream.headers.get(name); if (value) responseHeaders.set(name, value);
    }
    responseHeaders.set('Cache-Control', 'no-store');
    if (upstream.status === 204 || upstream.status === 304) return new Response(null, { status: upstream.status, headers: responseHeaders });
    return new Response(await upstream.arrayBuffer(), { status: upstream.status, headers: responseHeaders });
  } catch {
    return NextResponse.json({ message: 'ارتباط با سرویس اصلی برقرار نشد.' }, { status: 503 });
  }
}
export const GET = proxy;
export const HEAD = proxy;
export const POST = proxy;
export const PUT = proxy;
export const PATCH = proxy;
export const DELETE = proxy;
