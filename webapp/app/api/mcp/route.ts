import { NextRequest, NextResponse } from 'next/server';

const BACKEND = process.env.BACKEND_URL ?? 'http://localhost:8080';
const API_KEY = process.env.BACKEND_API_KEY ?? 'dev-key-local';

export async function GET() {
  try {
    const upstream = await fetch(`${BACKEND}/api/agent/mcp/servers`, {
      headers: { 'X-Api-Key': API_KEY, 'Content-Type': 'application/json' },
      cache: 'no-store',
    });
    if (!upstream.ok) {
      const body = await upstream.text();
      return NextResponse.json({ error: body }, { status: upstream.status });
    }
    return NextResponse.json(await upstream.json());
  } catch {
    return NextResponse.json({ error: 'Backend unreachable' }, { status: 502 });
  }
}

export async function POST(request: NextRequest) {
  try {
    const body = await request.json();
    const upstream = await fetch(`${BACKEND}/api/agent/mcp/servers`, {
      method: 'POST',
      headers: { 'X-Api-Key': API_KEY, 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    });
    if (!upstream.ok) {
      const err = await upstream.text();
      return NextResponse.json({ error: err }, { status: upstream.status });
    }
    return NextResponse.json(await upstream.json(), { status: 201 });
  } catch {
    return NextResponse.json({ error: 'Backend unreachable' }, { status: 502 });
  }
}
