import { NextRequest, NextResponse } from 'next/server';

const BACKEND = process.env.BACKEND_URL ?? 'http://localhost:8080';
const API_KEY = process.env.BACKEND_API_KEY ?? 'dev-key-local';

export async function POST(
  req: NextRequest,
  { params }: { params: { id: string } },
) {
  try {
    const contentType = req.headers.get('content-type') ?? '';

    // Forward multipart body without re-encoding; pipe request.body directly
    const upstream = await fetch(
      `${BACKEND}/api/chat/sessions/${params.id}/messages`,
      {
        method: 'POST',
        headers: {
          'X-Api-Key': API_KEY,
          // Forward Content-Type including multipart boundary
          'Content-Type': contentType,
        },
        body: req.body,
        // @ts-expect-error — Node 18+ fetch requires duplex for streaming bodies
        duplex: 'half',
      },
    );

    if (!upstream.ok) {
      const errBody = await upstream.json().catch(() => ({ error: `HTTP ${upstream.status}` }));
      return NextResponse.json(errBody, { status: upstream.status });
    }

    const data = await upstream.json();
    return NextResponse.json(data, { status: upstream.status });
  } catch (err) {
    return NextResponse.json({ error: 'Backend unreachable' }, { status: 502 });
  }
}
