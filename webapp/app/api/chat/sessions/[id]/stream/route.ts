import { NextRequest } from 'next/server';

const BACKEND = process.env.BACKEND_URL ?? 'http://localhost:8080';
const API_KEY = process.env.BACKEND_API_KEY ?? 'dev-key-local';

export async function GET(
  _req: NextRequest,
  { params }: { params: { id: string } },
) {
  try {
    const upstream = await fetch(
      `${BACKEND}/api/chat/sessions/${params.id}/stream`,
      {
        method: 'GET',
        headers: {
          'X-Api-Key': API_KEY,
        },
      },
    );

    if (!upstream.ok || !upstream.body) {
      return new Response(
        JSON.stringify({ error: `Backend returned ${upstream.status}` }),
        { status: 502, headers: { 'Content-Type': 'application/json' } },
      );
    }

    // Pipe the ReadableStream directly — do not buffer
    return new Response(upstream.body, {
      status: 200,
      headers: {
        'Content-Type': 'text/event-stream',
        'Cache-Control': 'no-cache',
        'X-Accel-Buffering': 'no',
        'Connection': 'keep-alive',
      },
    });
  } catch (err) {
    return new Response(
      JSON.stringify({ error: 'Backend unreachable' }),
      { status: 502, headers: { 'Content-Type': 'application/json' } },
    );
  }
}
