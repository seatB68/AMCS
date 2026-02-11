const API_BASE = process.env.API_URL ?? process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5202';

export async function GET(request: Request) {
  const { searchParams } = new URL(request.url);
  const url = new URL(`${API_BASE}/contractors`);
  searchParams.forEach((v, k) => url.searchParams.set(k, v));
  const res = await fetch(url.toString());
  const text = await res.text();
  if (!res.ok) return new Response(text, { status: res.status });
  return Response.json(JSON.parse(text));
}

export async function POST(request: Request) {
  const body = await request.text();
  const res = await fetch(`${API_BASE}/contractors`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body,
  });
  const text = await res.text();
  if (!res.ok) return new Response(text, { status: res.status });
  return Response.json(JSON.parse(text));
}
