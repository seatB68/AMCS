const API_BASE = process.env.API_URL ?? process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5202';

export async function POST(request: Request) {
  const body = await request.text();
  const res = await fetch(`${API_BASE}/joboffers/accept`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body,
  });
  const text = await res.text();
  if (!res.ok) return new Response(text, { status: res.status });
  return Response.json(JSON.parse(text));
}
