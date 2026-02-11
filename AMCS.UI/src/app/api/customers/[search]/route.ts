const API_BASE = process.env.API_URL ?? process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5202';

export async function GET(
  _request: Request,
  { params }: { params: Promise<{ search: string }> }
) {
  const { search } = await params;
  const res = await fetch(`${API_BASE}/customers/${encodeURIComponent(search)}`);
  const text = await res.text();
  if (!res.ok) return new Response(text, { status: res.status });
  return Response.json(JSON.parse(text));
}
