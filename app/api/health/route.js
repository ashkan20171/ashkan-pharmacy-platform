import { NextResponse } from 'next/server';
export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';
const API = (process.env.API_INTERNAL_URL || 'http://localhost:5001').replace(/\/$/, '');
export async function GET() {
  const started = Date.now();
  try {
    const response = await fetch(`${API}/health/ready`, { cache: 'no-store', signal: AbortSignal.timeout(4000) });
    if (!response.ok) return NextResponse.json({ status: 'degraded', api: response.status }, { status: 503, headers: { 'Cache-Control': 'no-store' } });
    return NextResponse.json({ status: 'ready', api: 'available', latencyMs: Date.now() - started }, { headers: { 'Cache-Control': 'no-store' } });
  } catch {
    return NextResponse.json({ status: 'unavailable', api: 'unreachable' }, { status: 503, headers: { 'Cache-Control': 'no-store' } });
  }
}
