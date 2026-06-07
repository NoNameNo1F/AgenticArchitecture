import { NextRequest, NextResponse } from 'next/server';

const BACKEND = process.env.BACKEND_URL ?? 'http://localhost:8080';
const API_KEY = process.env.BACKEND_API_KEY ?? 'dev-key-local';

export async function POST(
  _req: NextRequest,
  { params }: { params: { id: string } },
) {
  try {
    const upstream = await fetch(`${BACKEND}/api/providers/${params.id}/set-default`, {
      method: 'POST',
      headers: { 'X-Api-Key': API_KEY },
    });
    if (!upstream.ok) {
      const err = await upstream.text();
      return NextResponse.json({ error: err }, { status: upstream.status });
    }
    return NextResponse.json(await upstream.json());
  } catch {
    return NextResponse.json({ error: 'Backend unreachable' }, { status: 502 });
  }
}
