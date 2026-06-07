import { NextRequest, NextResponse } from 'next/server';

const BACKEND = process.env.BACKEND_URL ?? 'http://localhost:8080';
const API_KEY = process.env.BACKEND_API_KEY ?? 'dev-key-local';

export async function DELETE(
  _req: NextRequest,
  { params }: { params: { name: string } },
) {
  try {
    const upstream = await fetch(`${BACKEND}/api/agent/mcp/servers/${params.name}`, {
      method: 'DELETE',
      headers: { 'X-Api-Key': API_KEY },
    });
    if (!upstream.ok) {
      const err = await upstream.text();
      return NextResponse.json({ error: err }, { status: upstream.status });
    }
    return new NextResponse(null, { status: 204 });
  } catch {
    return NextResponse.json({ error: 'Backend unreachable' }, { status: 502 });
  }
}
