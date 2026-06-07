import { NextRequest, NextResponse } from 'next/server';

const BACKEND = process.env.BACKEND_URL ?? 'http://localhost:8080';
const API_KEY = process.env.BACKEND_API_KEY ?? 'dev-key-local';

export async function GET(req: NextRequest) {
  const count = req.nextUrl.searchParams.get('count') ?? '20';
  try {
    const upstream = await fetch(
      `${BACKEND}/api/chat/sessions?count=${count}`,
      {
        headers: {
          'X-Api-Key': API_KEY,
          'Content-Type': 'application/json',
        },
        cache: 'no-store',
      },
    );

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

export async function POST(req: NextRequest) {
  try {
    const body = await req.json();

    const upstream = await fetch(`${BACKEND}/api/chat/sessions`, {
      method: 'POST',
      headers: {
        'X-Api-Key': API_KEY,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(body),
    });

    if (!upstream.ok) {
      const errBody = await upstream.text();
      return NextResponse.json({ error: errBody }, { status: upstream.status });
    }

    const data = await upstream.json();
    return NextResponse.json(data, { status: upstream.status });
  } catch (err) {
    return NextResponse.json({ error: 'Backend unreachable' }, { status: 502 });
  }
}
