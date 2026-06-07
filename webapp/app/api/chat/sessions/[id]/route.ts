import { NextRequest, NextResponse } from 'next/server';

const BACKEND = process.env.BACKEND_URL ?? 'http://localhost:8080';
const API_KEY = process.env.BACKEND_API_KEY ?? 'dev-key-local';

export async function GET(
  _req: NextRequest,
  { params }: { params: { id: string } },
) {
  try {
    const upstream = await fetch(
      `${BACKEND}/api/chat/sessions/${params.id}`,
      {
        headers: {
          'X-Api-Key': API_KEY,
          'Content-Type': 'application/json',
        },
        cache: 'no-store',
      },
    );

    if (upstream.status === 404) {
      return NextResponse.json({ error: 'Not found' }, { status: 404 });
    }
    if (upstream.status === 403) {
      return NextResponse.json({ error: 'Forbidden' }, { status: 403 });
    }
    if (!upstream.ok) {
      const body = await upstream.text();
      return NextResponse.json({ error: body }, { status: upstream.status });
    }

    const data = await upstream.json();
    return NextResponse.json(data);
  } catch (err) {
    return NextResponse.json({ error: 'Backend unreachable' }, { status: 502 });
  }
}
