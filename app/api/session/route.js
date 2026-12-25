import { cookies } from 'next/headers';
import { NextResponse } from 'next/server';
import { isJwtExpired, isSameOriginRequest, isCrossSiteFetch, readDisplayRoles } from '../../../lib/session-security.js';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';
const COOKIE = 'ashkan_session';
const API = (process.env.API_INTERNAL_URL || 'http://localhost:5001').replace(/\/$/, '');
const cookieOptions = {
  httpOnly: true,
  secure: process.env.NODE_ENV === 'production',
  sameSite: 'strict',
  path: '/',
};

export async function GET() {
  const jar = await cookies();
  const token = jar.get(COOKIE)?.value;
  if (!token || isJwtExpired(token)) {
    const response = NextResponse.json({ authenticated: false, roles: [] }, { headers: { 'Cache-Control': 'no-store' } });
    if (token) response.cookies.set(COOKIE, '', { ...cookieOptions, maxAge: 0 });
    return response;
  }
  // Roles are returned for UI rendering only. The API remains the authorization authority.
  return NextResponse.json({ authenticated: true, roles: readDisplayRoles(token) }, { headers: { 'Cache-Control': 'no-store' } });
}

export async function POST(request) {
  if (!isSameOriginRequest(request) || isCrossSiteFetch(request))
    return NextResponse.json({ message: 'درخواست بین‌دامنه‌ای مجاز نیست.' }, { status: 403 });
  const body = await request.json().catch(() => null);
  if (!body || !['login', 'register'].includes(body.endpoint) || !body.data)
    return NextResponse.json({ message: 'درخواست ورود نامعتبر است.' }, { status: 400 });
  try {
    const upstream = await fetch(`${API}/api/auth/${body.endpoint}`, {
      method: 'POST', headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
      body: JSON.stringify(body.data), cache: 'no-store', redirect: 'manual'
    });
    const data = await upstream.json().catch(() => ({}));
    if (!upstream.ok) return NextResponse.json(data, { status: upstream.status, headers: { 'Cache-Control': 'no-store' } });
    if (!data.accessToken || !data.expiresAtUtc)
      return NextResponse.json({ message: 'پاسخ احراز هویت معتبر نیست.' }, { status: 502 });
    const expiresAt = new Date(data.expiresAtUtc);
    if (!Number.isFinite(expiresAt.getTime()) || expiresAt <= new Date())
      return NextResponse.json({ message: 'اعتبار نشست دریافتی معتبر نیست.' }, { status: 502 });
    const response = NextResponse.json({ authenticated: true, roles: Array.isArray(data.roles) ? data.roles : [], fullName: data.fullName }, { headers: { 'Cache-Control': 'no-store' } });
    response.cookies.set(COOKIE, data.accessToken, { ...cookieOptions, expires: expiresAt });
    return response;
  } catch {
    return NextResponse.json({ message: 'ارتباط با سرویس احراز هویت برقرار نشد.' }, { status: 503 });
  }
}

export async function DELETE(request) {
  if (!isSameOriginRequest(request) || isCrossSiteFetch(request))
    return NextResponse.json({ message: 'درخواست بین‌دامنه‌ای مجاز نیست.' }, { status: 403 });
  const response = NextResponse.json({ authenticated: false }, { headers: { 'Cache-Control': 'no-store' } });
  response.cookies.set(COOKIE, '', { ...cookieOptions, maxAge: 0 });
  return response;
}
